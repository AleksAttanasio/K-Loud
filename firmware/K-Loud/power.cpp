#include "power.h"

#include <avr/power.h>
#include <avr/sleep.h>

#include "config.h"

namespace {

uint16_t sBatteryMv = 0;
uint16_t sVccMv = 5000;
bool sUsb = false;

// Curva di scarica approssimata di una LiPo 1S (mV -> %).
const uint16_t kCurveMv[]  = {3300, 3400, 3500, 3600, 3700, 3800, 3900, 4000, 4100, 4200};
const uint8_t  kCurvePct[] = {0,    2,    6,    15,   30,   48,   64,   78,   90,   100};
constexpr uint8_t CURVE_LEN = sizeof(kCurveMv) / sizeof(kCurveMv[0]);

void adcOn() {
  power_adc_enable();
  ADCSRA |= _BV(ADEN);
}

void adcOff() {
  ADCSRA &= ~_BV(ADEN);
  power_adc_disable();
}

// Misura Vcc confrontandola con il riferimento interno a 1.1 V, così le
// letture restano corrette anche se il boost non eroga esattamente 5.00 V.
uint16_t readVccMv() {
  ADMUX = _BV(REFS0) | _BV(MUX3) | _BV(MUX2) | _BV(MUX1);
  delay(2);
  ADCSRA |= _BV(ADSC);
  while (ADCSRA & _BV(ADSC)) {}
  uint16_t adc = ADC;
  if (adc == 0) return 5000;
  return 1125300UL / adc;  // 1.1 V * 1023 * 1000
}

uint16_t readPinMv(uint8_t pin, uint8_t divider) {
  analogRead(pin);  // la prima lettura dopo il cambio di canale è scartata
  uint32_t sum = 0;
  for (uint8_t i = 0; i < 4; i++) sum += analogRead(pin);
  return (uint32_t)(sum / 4) * sVccMv / 1023 * divider;
}

}  // namespace

namespace Power {

void begin() {
  pinMode(BT_POWER_PIN, OUTPUT);
  setBluetoothPower(true);
  pinMode(BT_STATE_PIN, INPUT);

  // Periferiche non usate: SPI, Timer2, comparatore analogico.
  power_spi_disable();
  power_timer2_disable();
  ACSR |= _BV(ACD);

  sample();
}

void sample() {
  adcOn();
  sVccMv = readVccMv();
  sBatteryMv = readPinMv(BAT_SENSE_PIN, BAT_DIVIDER);
  sUsb = readPinMv(USB_SENSE_PIN, USB_DIVIDER) > USB_PRESENT_MV;
  adcOff();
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

void setBluetoothPower(bool on) { digitalWrite(BT_POWER_PIN, on ? HIGH : LOW); }

void idle() {
  set_sleep_mode(SLEEP_MODE_IDLE);
  sleep_mode();
}

void deepSleep() {
  // TX verso l'HC-05 in alta impedenza: evita di alimentarlo attraverso il pin.
  pinMode(9, INPUT);

  set_sleep_mode(SLEEP_MODE_PWR_DOWN);
  cli();
  sleep_enable();
#if defined(sleep_bod_disable)
  sleep_bod_disable();
#endif
  sei();
  sleep_cpu();  // risveglio tramite PCINT degli encoder
  sleep_disable();
}

}  // namespace Power
