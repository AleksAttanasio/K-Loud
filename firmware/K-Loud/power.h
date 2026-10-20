// K-Loud — batteria, rilevamento USB, sleep e alimentazione HC-05.
#pragma once

#include <Arduino.h>

namespace Power {

void begin();

// Aggiorna le misure (ADC acceso solo durante la lettura).
void sample();

uint16_t batteryMv();
uint8_t batteryPercent();
bool usbPresent();
bool batteryCritical();

void setBluetoothPower(bool on);

// Sleep leggero: la CPU si ferma fino al prossimo interrupt (Timer0 ogni 1 ms,
// seriale, encoder). Le periferiche restano attive.
void idle();

// Power-down: tutto fermo fino a un pin-change su encoder/pulsanti.
// HC-05 e display devono essere già stati spenti dal chiamante.
void deepSleep();

}  // namespace Power
