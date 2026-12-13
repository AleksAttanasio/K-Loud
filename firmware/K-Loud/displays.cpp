#include "displays.h"

#include <U8g2lib.h>
#include <Wire.h>

#include "config.h"
#include "ui_strings.h"

namespace {

// Un solo oggetto in "page mode" (buffer da 128 byte) condiviso fra i 4 display:
// prima di ogni operazione si seleziona il canale del multiplexer.
// Quattro framebuffer completi (4 x 512 B) non entrerebbero nei 2 KB del Nano.
U8G2_SSD1306_128X32_UNIVISION_1_HW_I2C sOled(U8G2_R0, U8X8_PIN_NONE);

struct Channel {
  char name[NAME_MAX_LEN + 1];
  int8_t volume;
  bool muted;
};

Channel sChannels[NUM_CHANNELS];
uint8_t sDirty = 0;
bool sLinkUp = false;
bool sOn = true;
uint8_t sBatteryPct = 0;
bool sUsb = false;
const char *sMsg1 = nullptr;
const char *sMsg2 = nullptr;
uint32_t sLastFrame = 0;
bool sTest = false;  // schermata dell'autotest (installer del firmware)

constexpr uint8_t OLED_ADDR = 0x3C;

constexpr uint8_t ALL_DIRTY = (1 << NUM_CHANNELS) - 1;

void selectChannel(uint8_t ch) {
  Wire.beginTransmission(TCA9548A_ADDR);
  Wire.write(1 << ch);
  Wire.endTransmission();
}

void drawCentered(const char *text, uint8_t baseline) {
  int16_t w = sOled.getStrWidth(text);
  sOled.drawStr((128 - w) / 2, baseline, text);
}

void drawBattery(uint8_t x, uint8_t y) {
  // Icona 14x7 con riempimento proporzionale e "+" se in carica.
  sOled.drawFrame(x, y, 12, 7);
  sOled.drawBox(x + 12, y + 2, 2, 3);
  uint8_t fill = (uint16_t)sBatteryPct * 10 / 100;
  if (fill) sOled.drawBox(x + 1, y + 1, fill, 5);
  if (sUsb) {
    sOled.setDrawColor(2);
    sOled.drawHLine(x + 4, y + 3, 5);
    sOled.drawVLine(x + 6, y + 1, 5);
    sOled.setDrawColor(1);
  }
}

// Autotest: cornice lungo il bordo (fa vedere pixel o righe mancanti) e numero del canale.
void drawTest(uint8_t ch) {
  char buf[10];
  sOled.drawFrame(0, 0, 128, 32);
  sOled.setFont(u8g2_font_7x13B_tr);
  snprintf(buf, sizeof(buf), "TEST CH%u", ch + 1);
  drawCentered(buf, 21);
}

void drawChannel(uint8_t ch) {
  const Channel &c = sChannels[ch];

  if (sTest) {
    drawTest(ch);
    return;
  }

  if (sMsg1) {
    sOled.setFont(u8g2_font_7x13B_tr);
    drawCentered(sMsg1, 13);
    sOled.setFont(u8g2_font_6x10_tr);
    if (sMsg2) drawCentered(sMsg2, 29);
    return;
  }

  if (!sLinkUp) {
    char buf[8];
    sOled.setFont(u8g2_font_7x13B_tr);
    sOled.drawStr(0, 12, "K-Loud");
    snprintf(buf, sizeof(buf), "CH%u", ch + 1);
    sOled.setFont(u8g2_font_6x10_tr);
    sOled.drawStr(128 - sOled.getStrWidth(buf), 10, buf);
    sOled.drawStr(0, 29, STR_WAITING_BT);
    drawBattery(112, 21);
    return;
  }

  // Riga superiore: nome applicazione + percentuale a destra.
  char pct[6];
  if (c.volume == Displays::VOLUME_UNAVAILABLE) strcpy(pct, "--");
  else if (c.muted) strcpy(pct, STR_MUTE);
  else snprintf(pct, sizeof(pct), "%d%%", c.volume);

  sOled.setFont(u8g2_font_6x10_tr);
  int16_t pctW = sOled.getStrWidth(pct);
  sOled.drawStr(128 - pctW, 10, pct);

  sOled.setFont(u8g2_font_7x13B_tr);
  char name[NAME_MAX_LEN + 1];
  strncpy(name, c.name[0] ? c.name : "---", sizeof(name));
  name[NAME_MAX_LEN] = '\0';
  // Tronca il nome per non sovrapporlo alla percentuale.
  uint8_t len = strlen(name);
  while (len > 0 && sOled.getStrWidth(name) > 128 - pctW - 4) name[--len] = '\0';
  sOled.drawStr(0, 12, name);

  // Barra del volume.
  constexpr uint8_t BAR_Y = 18, BAR_H = 14;
  sOled.drawFrame(0, BAR_Y, 128, BAR_H);
  if (c.volume == Displays::VOLUME_UNAVAILABLE) {
    sOled.setFont(u8g2_font_6x10_tr);
    drawCentered(STR_INACTIVE, BAR_Y + 11);
    return;
  }
  uint8_t w = (uint16_t)c.volume * 124 / 100;
  if (c.muted) {
    // Barra tratteggiata per il mute: mostra comunque il livello impostato.
    for (uint8_t x = 2; x < 2 + w; x += 3) sOled.drawVLine(x, BAR_Y + 2, BAR_H - 4);
  } else if (w) {
    sOled.drawBox(2, BAR_Y + 2, w, BAR_H - 4);
  }
}

void render(uint8_t ch) {
  selectChannel(ch);
  sOled.firstPage();
  do {
    drawChannel(ch);
  } while (sOled.nextPage());
}

}  // namespace

namespace Displays {

void begin(uint8_t contrast) {
  Wire.begin();
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    sChannels[i] = Channel{"", VOLUME_UNAVAILABLE, false};
    selectChannel(i);
    sOled.setBusClock(I2C_CLOCK);  // va impostato prima di begin()
    sOled.begin();
    sOled.setContrast(contrast);
  }
  sDirty = ALL_DIRTY;
  flush();
}

void setName(uint8_t ch, const char *name) {
  if (ch >= NUM_CHANNELS) return;
  if (strncmp(sChannels[ch].name, name, NAME_MAX_LEN) == 0) return;
  strncpy(sChannels[ch].name, name, NAME_MAX_LEN);
  sChannels[ch].name[NAME_MAX_LEN] = '\0';
  sDirty |= 1 << ch;
}

bool setVolume(uint8_t ch, int8_t volume, bool muted) {
  if (ch >= NUM_CHANNELS) return false;
  if (volume > 100) volume = 100;
  if (volume < VOLUME_UNAVAILABLE) volume = VOLUME_UNAVAILABLE;
  Channel &c = sChannels[ch];
  if (c.volume == volume && c.muted == muted) return false;
  c.volume = volume;
  c.muted = muted;
  sDirty |= 1 << ch;
  return true;
}

void setLinkUp(bool up) {
  if (sLinkUp == up) return;
  sLinkUp = up;
  sDirty = ALL_DIRTY;
}

void setBattery(uint8_t percent, bool usb) {
  if (sBatteryPct == percent && sUsb == usb) return;
  sBatteryPct = percent;
  sUsb = usb;
  if (!sLinkUp) sDirty = ALL_DIRTY;
}

void setContrast(uint8_t contrast) {
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    selectChannel(i);
    sOled.setContrast(contrast);
  }
}

void setPower(bool on) {
  if (sOn == on) return;
  sOn = on;
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    selectChannel(i);
    sOled.setPowerSave(on ? 0 : 1);
  }
  if (on) {
    // Mentre erano spenti i display non sono stati ridisegnati.
    sDirty = ALL_DIRTY;
  }
}

bool isOn() { return sOn; }

void setTestMode(bool on) {
  if (sTest == on) return;
  sTest = on;
  sDirty = ALL_DIRTY;
}

bool probeMux() {
  Wire.beginTransmission(TCA9548A_ADDR);
  return Wire.endTransmission() == 0;
}

bool probe(uint8_t ch) {
  if (ch >= NUM_CHANNELS) return false;
  selectChannel(ch);
  Wire.beginTransmission(OLED_ADDR);
  return Wire.endTransmission() == 0;
}

void showMessage(const char *line1, const char *line2) {
  sMsg1 = line1;
  sMsg2 = line2;
  sDirty = ALL_DIRTY;
}

void clearMessage() {
  if (!sMsg1) return;
  sMsg1 = sMsg2 = nullptr;
  sDirty = ALL_DIRTY;
}

void update() {
  if (!sOn || !sDirty) return;
  if (millis() - sLastFrame < DISPLAY_FRAME_MS) return;
  flush();
}

void flush() {
  sLastFrame = millis();
  if (!sOn) return;
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    if (sDirty & (1 << i)) render(i);
  }
  sDirty = 0;
}

}  // namespace Displays
