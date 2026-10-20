// K-Loud — batteria, rilevamento USB e deep sleep.
#pragma once

#include <Arduino.h>

namespace Power {

void begin();

// Aggiorna le misure di batteria (ADC) e USB (MCP23017).
void sample();

uint16_t batteryMv();
uint8_t batteryPercent();
bool usbPresent();
bool batteryCritical();

// Pausa breve fra un giro di loop e l'altro: lascia lavorare lo stack BLE.
void idle();

// Deep sleep con risveglio da un qualsiasi encoder. Al risveglio la C3
// riparte da setup(): non ritorna. Display e BLE vanno spenti prima.
[[noreturn]] void deepSleep();

}  // namespace Power
