#include "power.h"

#include <esp_sleep.h>

#include "config.h"
#include "encoders.h"
#include "expander.h"

namespace {

uint16_t sBatteryMv = 0;
bool sUsb = false;

// Curva di scarica approssimata di una LiPo 1S (mV -> %).
const uint16_t kCurveMv[]  = {3300, 3400, 3500, 3600, 3700, 3800, 3900, 4000, 4100, 4200};
const uint8_t  kCurvePct[] = {0,    2,    6,    15,   30,   48,   64,   78,   90,   100};
constexpr uint8_t CURVE_LEN = sizeof(kCurveMv) / sizeof(kCurveMv[0]);

// analogReadMilliVolts() usa la calibrazione di fabbrica dell'ADC: con
// l'attenuazione di default (11 dB) misura fino a ~2,5 V, quindi fino a 5 V
// di batteria con il partitore 1:2.
uint16_t readBatteryMv() {
  uint32_t sum = 0;
  for (uint8_t i = 0; i < 8; i++) sum += analogReadMilliVolts(BAT_SENSE_PIN);
  return sum / 8 * BAT_DIVIDER;
}

}  // namespace

namespace Power {

void begin() {
  analogReadResolution(12);
  sample();
}

void sample() {
  sBatteryMv = readBatteryMv();
  sUsb = Expander::readPortA() & (1 << MCP_USB_BIT);
}

uint16_t batteryMv() { return sBatteryMv; }

uint8_t batteryPercent() {
  if (sBatteryMv <= kCurveMv[0]) return 0;
  for (uint8_t i = 1; i < CURVE_LEN; i++) {
    if (sBatteryMv <= kCurveMv[i]) {
      uint16_t span = kCurveMv[i] - kCurveMv[i - 1];
      uint16_t pos = sBatteryMv - kCurveMv[i - 1];
      return kCurvePct[i - 1] + (uint16_t)(kCurvePct[i] - kCurvePct[i - 1]) * pos / span;
    }
  }
  return 100;
}

bool usbPresent() { return sUsb; }

bool batteryCritical() {
  return !sUsb && sBatteryMv > BAT_MISSING_MV && sBatteryMv < BAT_CRITICAL_MV;
}

void idle() { delay(1); }

void deepSleep() {
  Encoders::armWakeup();
  esp_deep_sleep_start();
}

}  // namespace Power
