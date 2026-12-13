#include "selftest.h"

#include <Wire.h>

#include "config.h"
#include "displays.h"
#include "power.h"

namespace {

constexpr uint32_t USB_BAUD = 115200;
constexpr uint8_t LINE_MAX = 15;

char sLine[LINE_MAX + 1];
uint8_t sLen = 0;
bool sOverflow = false;
bool sActive = false;

void printResult(const __FlashStringHelper *key, bool ok) {
  Serial.print(F("T:"));
  Serial.print(key);
  Serial.println(ok ? F(":OK") : F(":FAIL"));
}

// Resoconto dei controlli automatici: una riga "T:..." per voce, poi "T:END".
void report() {
  // Un bus I2C bloccato (SDA o SCL a massa) non deve fermare il test.
  Wire.setWireTimeout(25000, true);

  Serial.print(F("T:FW:" FW_VERSION ":nano"));
  Serial.println(KLOUD_LANG == KLOUD_LANG_IT ? F(":it") : F(":en"));

  printResult(F("MUX"), Displays::probeMux());
  for (uint8_t ch = 0; ch < NUM_CHANNELS; ch++) {
    Serial.print(F("T:OLED"));
    Serial.print(ch + 1);
    Serial.println(Displays::probe(ch) ? F(":OK") : F(":FAIL"));
  }

  // HC-05: alimentazione comandata da D13 e pin STATE. In modalità dati il
  // modulo non risponde ai comandi AT, quindi la verifica è solo indicativa.
  Serial.print(F("T:BT:"));
  Serial.print(digitalRead(BT_POWER_PIN) == HIGH ? 1 : 0);
  Serial.print(':');
  Serial.println(digitalRead(BT_STATE_PIN) == HIGH ? 1 : 0);

  Power::sample();
  Serial.print(F("T:PWR:"));
  Serial.print(Power::batteryMv());
  Serial.print(':');
  Serial.println(Power::usbPresent() ? 1 : 0);

  Serial.println(F("T:END"));
}

void handleLine() {
  if (strcmp(sLine, "TEST") == 0) {
    sActive = true;
    Displays::setTestMode(true);
    report();
  } else if (strcmp(sLine, "TEST:END") == 0) {
    sActive = false;
    Displays::setTestMode(false);
    Serial.println(F("T:BYE"));
  }
}

}  // namespace

namespace SelfTest {

void begin() {
  Serial.begin(USB_BAUD);
  sLen = 0;
  sOverflow = false;
}

void end() { Serial.end(); }

void poll() {
  while (Serial.available() > 0) {
    char c = (char)Serial.read();
    if (c == '\r') continue;
    if (c == '\n') {
      if (!sOverflow) {
        sLine[sLen] = '\0';
        handleLine();
      }
      sLen = 0;
      sOverflow = false;
    } else if (sLen < LINE_MAX) {
      sLine[sLen++] = c;
    } else {
      sOverflow = true;
    }
  }
}

bool active() { return sActive; }

void sendEncoder(uint8_t ch, int16_t delta) {
  if (!sActive) return;
  Serial.print('E');
  Serial.print(ch + 1);
  Serial.print(':');
  Serial.println(delta);
}

void sendButton(uint8_t ch, bool longPress) {
  if (!sActive) return;
  Serial.print('B');
  Serial.print(ch + 1);
  Serial.println(longPress ? F(":L") : F(":S"));
}

}  // namespace SelfTest
