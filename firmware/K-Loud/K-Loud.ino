// K-Loud — mixer di volume Bluetooth a 4 canali.
//
// Hardware: Arduino Nano, 4 encoder KY-040, 4 OLED SSD1306 128x32 dietro un
// TCA9548A, HC-05 su AltSoftSerial, LiPo 1S + TP4056 + boost a 5 V.
// Vedi docs/assembly/nano.it.md per il cablaggio e docs/technical/protocol.it.md per il protocollo.
//
// Librerie richieste: U8g2, AltSoftSerial.
// La seriale USB (D0/D1) serve solo all'autotest dell'installer (selftest.h).

#include "config.h"
#include "ui_strings.h"
#include "displays.h"
#include "encoders.h"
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
bool gLastBtState = false;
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

const Protocol::Handlers kHandlers = {onRemoteVolumeChange, onConfigChange};

bool saverEnabled() { return !Power::usbPresent() || gSettings.usbSaver; }

void reportPower() {
  Protocol::sendPower(Power::batteryMv(), Power::usbPresent(), Power::batteryPercent());
  gLastPowerReport = millis();
}

void enterDeepSleep() {
  Displays::setPower(false);
  Protocol::end();
  SelfTest::end();
  Power::setBluetoothPower(false);

  Power::deepSleep();

  // Risveglio da encoder o pulsante.
  Power::setBluetoothPower(true);
  Protocol::begin(kHandlers);
  SelfTest::begin();
  Encoders::discardPending();
  Encoders::takeActivity();
  gLastLink = false;
  Displays::setLinkUp(false);
  Displays::setPower(true);
  Displays::setContrast(gSettings.contrast);
  gState = STATE_ACTIVE;
  gLastInput = millis();
  gLastPowerSample = 0;  // ricontrolla subito la batteria
  Power::sample();
  Displays::setBattery(Power::batteryPercent(), Power::usbPresent());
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
  SettingsStore::load();
  Power::begin();
  Encoders::begin();
  Displays::begin(gSettings.contrast);
  Displays::setBattery(Power::batteryPercent(), Power::usbPresent());
  Protocol::begin(kHandlers);
  Protocol::sendHello();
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

  // Fronte di salita del pin STATE dell'HC-05: nuova connessione BT.
  bool bt = digitalRead(BT_STATE_PIN) == HIGH;
  if (bt && !gLastBtState) Protocol::sendHello();
  gLastBtState = bt;

  // --- Input ---------------------------------------------------------------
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
    Encoders::ButtonEvent ev = Encoders::pollButton(ch);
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
      return;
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
    if (gSettings.sleepMin && !link && idleMs > gSettings.sleepMin * 60000UL) {
      enterDeepSleep();
      return;
    }
  } else {
    wake();
  }

  Displays::update();
  Power::idle();
}
