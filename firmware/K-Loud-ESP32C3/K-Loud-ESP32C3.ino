// K-Loud — mixer di volume Bluetooth a 4 canali, versione ESP32-C3 SuperMini.
//
// Hardware: ESP32-C3 SuperMini, 4 encoder KY-040 (pulsanti su MCP23017),
// 4 OLED SSD1306 128x32 dietro un TCA9548A, BLE integrato (servizio Nordic
// UART), LiPo 1S + TP4056 + boost a 5 V.
// Vedi docs/assembly/esp32c3.it.md per il cablaggio e docs/technical/protocol.it.md per il protocollo.
//
// Core: esp32 by Espressif (3.x). Librerie richieste: U8g2.

#include <esp_sleep.h>

#include "config.h"
#include "ui_strings.h"
#include "displays.h"
#include "encoders.h"
#include "expander.h"
#include "power.h"
#include "protocol.h"
#include "selftest.h"
#include "settings.h"

enum DeviceState : uint8_t { STATE_ACTIVE, STATE_DIMMED, STATE_DISPLAY_OFF };

DeviceState gState = STATE_ACTIVE;
uint32_t gLastInput = 0;
uint32_t gLastEncoderSend = 0;
uint32_t gLastPowerSample = 0;
uint32_t gLastPowerReport = 0;
bool gLastUsb = false;
bool gLastLink = false;

void wake() {
  if (gState == STATE_ACTIVE) return;
  Displays::setPower(true);
  Displays::setContrast(gSettings.contrast);
  gState = STATE_ACTIVE;
}

void onRemoteVolumeChange() {
  // Volume cambiato dal PC (tastiera, mixer di Windows...): mostralo.
  wake();
  gLastInput = millis();
}

void onConfigChange() {
  if (gState == STATE_ACTIVE) Displays::setContrast(gSettings.contrast);
  gLastInput = millis();
}

// Prototipo esplicito: quello generato da arduino-cli non avrebbe [[noreturn]] e non compilerebbe.
[[noreturn]] void enterDeepSleep();

const Protocol::Handlers kHandlers = {onRemoteVolumeChange, onConfigChange};

bool saverEnabled() { return !Power::usbPresent() || gSettings.usbSaver; }

void reportPower() {
  Protocol::sendPower(Power::batteryMv(), Power::usbPresent(), Power::batteryPercent());
  gLastPowerReport = millis();
}

// Il risveglio (rotazione di un encoder) riavvia la C3 da setup().
[[noreturn]] void enterDeepSleep() {
  Displays::setPower(false);
  Protocol::end();
  Power::deepSleep();
}

void handleCriticalBattery() {
  wake();
  Displays::showMessage(STR_LOW_BATTERY, STR_PLUG_USB);
  Displays::flush();
  delay(LOW_BATTERY_MSG_MS);
  Displays::clearMessage();
  enterDeepSleep();
}

void setup() {
  setCpuFrequencyMhz(80);  // minimo che supporta la radio BLE

  SettingsStore::load();
  Displays::begin(gSettings.contrast);  // inizializza anche il bus I2C
  Expander::begin();
  Power::begin();
  Encoders::begin();
  if (esp_sleep_get_wakeup_cause() == ESP_SLEEP_WAKEUP_GPIO) {
    // Lo scatto che ha risvegliato il device non deve cambiare il volume.
    Encoders::discardPending();
  }
  Displays::setBattery(Power::batteryPercent(), Power::usbPresent());
  Protocol::begin(kHandlers);
  SelfTest::begin();
  gLastUsb = Power::usbPresent();
  gLastInput = millis();
}

void loop() {
  uint32_t now = millis();

  Protocol::poll();
  SelfTest::poll();
  if (SelfTest::active()) {
    // Autotest dall'installer del firmware: display sempre accesi.
    wake();
    gLastInput = now;
  }

  bool link = Protocol::linkUp();
  if (link != gLastLink) {
    gLastLink = link;
    Displays::setLinkUp(link);
    if (link) reportPower();
  }

  // --- Input ---------------------------------------------------------------
  Encoders::pollButtons();
  if (Encoders::takeActivity()) {
    if (gState == STATE_DISPLAY_OFF) {
      // Il primo input con display spenti serve solo a risvegliare.
      wake();
      Encoders::discardPending();
    } else {
      wake();
    }
    gLastInput = now;
  }

  for (uint8_t ch = 0; ch < NUM_CHANNELS; ch++) {
    Encoders::ButtonEvent ev = Encoders::takeButtonEvent(ch);
    if (ev != Encoders::BTN_NONE) {
      Protocol::sendButton(ch, ev == Encoders::BTN_LONG);
      SelfTest::sendButton(ch, ev == Encoders::BTN_LONG);
    }
  }

  if (now - gLastEncoderSend >= ENCODER_SEND_MS) {
    gLastEncoderSend = now;
    for (uint8_t ch = 0; ch < NUM_CHANNELS; ch++) {
      int16_t d = Encoders::takeDelta(ch);
      if (d) {
        Protocol::sendEncoder(ch, d);
        SelfTest::sendEncoder(ch, d);
      }
    }
  }

  // --- Alimentazione -------------------------------------------------------
  if (gLastPowerSample == 0 || now - gLastPowerSample >= POWER_SAMPLE_MS) {
    gLastPowerSample = now;
    Power::sample();
    bool usb = Power::usbPresent();
    Displays::setBattery(Power::batteryPercent(), usb);
    if (usb != gLastUsb) {
      gLastUsb = usb;
      wake();
      gLastInput = now;
      reportPower();
    } else if (now - gLastPowerReport >= POWER_REPORT_MS) {
      reportPower();
    }
    if (Power::batteryCritical()) {
      handleCriticalBattery();
    }
  }

  // --- Energy saver --------------------------------------------------------
  // millis() e non `now`: i callback del protocollo (volume cambiato dal PC)
  // aggiornano gLastInput dopo che `now` è stato letto, e `now - gLastInput`
  // andrebbe sotto zero spegnendo subito i display.
  uint32_t idleMs = millis() - gLastInput;
  if (saverEnabled()) {
    if (gState == STATE_ACTIVE && gSettings.dimSec &&
        idleMs > gSettings.dimSec * 1000UL) {
      Displays::setContrast(DIM_CONTRAST);
      gState = STATE_DIMMED;
    }
    if (gState != STATE_DISPLAY_OFF && gSettings.offSec &&
        idleMs > gSettings.offSec * 1000UL) {
      Displays::setPower(false);
      gState = STATE_DISPLAY_OFF;
    }
    // Deep sleep solo se il PC non è collegato: con il link attivo i display
    // devono poter mostrare i cambi di volume.
    if (gSettings.sleepMin && !link && !Protocol::bleConnected() &&
        idleMs > gSettings.sleepMin * 60000UL) {
      enterDeepSleep();
    }
  } else {
    wake();
  }

  Displays::update();
  Power::idle();
}
