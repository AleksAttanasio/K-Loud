#include "protocol.h"

// AltSoftSerial (RX D8, TX D9) usa Timer1 e non i pin-change interrupt,
// che restano liberi per gli encoder (SoftwareSerial li occuperebbe tutti).
#include <AltSoftSerial.h>

#include "config.h"
#include "displays.h"
#include "settings.h"

namespace {

AltSoftSerial sBt;
Protocol::Handlers sHandlers;

constexpr uint8_t LINE_MAX = 31;
char sLine[LINE_MAX + 1];
uint8_t sLen = 0;
bool sOverflow = false;

bool sLinkUp = false;
uint32_t sLastRx = 0;

// "V1:..." -> 0..3, oppure 0xFF se non valido.
uint8_t parseChannel(const char *line) {
  if (line[1] < '1' || line[1] > '0' + NUM_CHANNELS || line[2] != ':') return 0xFF;
  return line[1] - '1';
}

// Legge fino a `count` interi separati da ':' a partire da `p`.
bool parseInts(const char *p, long *out, uint8_t count) {
  for (uint8_t i = 0; i < count; i++) {
    char *end;
    out[i] = strtol(p, &end, 10);
    if (end == p) return false;
    if (i + 1 < count) {
      if (*end != ':') return false;
      p = end + 1;
    } else if (*end != '\0') {
      return false;
    }
  }
  return true;
}

void handleLine(const char *line) {
  if (strcmp(line, "PING") == 0) {
    sBt.print(F("PONG\n"));
    return;
  }

  switch (line[0]) {
    case 'N': {
      uint8_t ch = parseChannel(line);
      if (ch == 0xFF) return;
      char name[NAME_MAX_LEN + 1];
      uint8_t n = 0;
      for (const char *p = line + 3; *p && n < NAME_MAX_LEN; p++) {
        if (*p >= 0x20 && *p < 0x7F) name[n++] = *p;
      }
      name[n] = '\0';
      Displays::setName(ch, name);
      break;
    }
    case 'V': {
      uint8_t ch = parseChannel(line);
      long v[2];
      if (ch == 0xFF || !parseInts(line + 3, v, 2)) return;
      if (Displays::setVolume(ch, constrain(v[0], -1, 100), v[1] != 0) &&
          sHandlers.onRemoteVolumeChange) {
        sHandlers.onRemoteVolumeChange();
      }
      break;
    }
    case 'C': {
      long v[5];
      if (line[1] != ':' || !parseInts(line + 2, v, 5)) return;
      gSettings.dimSec = constrain(v[0], 0, 3600);
      gSettings.offSec = constrain(v[1], 0, 3600);
      gSettings.sleepMin = constrain(v[2], 0, 1440);
      gSettings.contrast = constrain(v[3], 1, 255);
      gSettings.usbSaver = v[4] != 0;
      SettingsStore::save();
      if (sHandlers.onConfigChange) sHandlers.onConfigChange();
      break;
    }
  }
}

}  // namespace

namespace Protocol {

void begin(const Handlers &handlers) {
  sHandlers = handlers;
  sBt.begin(BT_BAUD);
  sLen = 0;
  sOverflow = false;
  sLinkUp = false;
}

void end() {
  sBt.end();
  sLinkUp = false;
}

void poll() {
  while (sBt.available()) {
    char c = sBt.read();
    sLastRx = millis();
    if (!sLinkUp) {
      // Primo messaggio dopo un periodo di silenzio: il PC si è (ri)collegato
      // e deve ricevere HELLO per rinviare tutto lo stato.
      sLinkUp = true;
      sendHello();
    }

    if (c == '\r') continue;
    if (c == '\n') {
      if (!sOverflow && sLen > 0) {
        sLine[sLen] = '\0';
        handleLine(sLine);
      }
      sLen = 0;
      sOverflow = false;
    } else if (sLen < LINE_MAX) {
      sLine[sLen++] = c;
    } else {
      sOverflow = true;
    }
  }

  if (sLinkUp && millis() - sLastRx > LINK_TIMEOUT_MS) sLinkUp = false;
}

bool linkUp() { return sLinkUp; }

void sendHello() { sBt.print(F("HELLO K-Loud " FW_VERSION "\n")); }

void sendEncoder(uint8_t ch, int16_t delta) {
  char buf[12];
  snprintf(buf, sizeof(buf), "E%u:%d\n", ch + 1, delta);
  sBt.print(buf);
}

void sendButton(uint8_t ch, bool longPress) {
  char buf[8];
  snprintf(buf, sizeof(buf), "B%u:%c\n", ch + 1, longPress ? 'L' : 'S');
  sBt.print(buf);
}

void sendPower(uint16_t mv, bool usb, uint8_t percent) {
  char buf[20];
  snprintf(buf, sizeof(buf), "P:%u:%u:%u\n", mv, usb ? 1 : 0, percent);
  sBt.print(buf);
}

}  // namespace Protocol
