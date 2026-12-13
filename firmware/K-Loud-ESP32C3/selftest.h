// K-Loud — autotest sulla seriale USB, usato dall'installer del firmware.
// Comandi (una riga, terminata da \n): TEST avvia il test e invia il resoconto,
// TEST:END lo chiude. Vedi docs/technical/protocol.md, "Self-test over USB".
// Il protocollo Bluetooth non cambia: la seriale USB serve solo a questo.
#pragma once

#include <Arduino.h>

namespace SelfTest {

void begin();
void end();

// Legge i comandi ricevuti sulla seriale USB.
void poll();

// true fra TEST e TEST:END: il risparmio energetico resta sospeso.
bool active();

// In modalità test gli eventi di encoder e pulsanti sono inoltrati anche su USB.
void sendEncoder(uint8_t ch, int16_t delta);
void sendButton(uint8_t ch, bool longPress);

}  // namespace SelfTest
