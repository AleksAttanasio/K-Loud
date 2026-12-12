// K-Loud — protocollo a righe di testo su BLE (servizio Nordic UART).
// Stessi messaggi della versione HC-05: vedi docs/technical/protocol.it.md.
#pragma once

#include <Arduino.h>

namespace Protocol {

struct Handlers {
  void (*onRemoteVolumeChange)();  // il PC ha cambiato un volume
  void (*onConfigChange)();        // ricevuto il comando C
};

// Avvia lo stack BLE e l'advertising come "K-Loud".
void begin(const Handlers &handlers);
// Smette di fare advertising e chiude la connessione (prima del deep sleep).
void end();

// Esegue i comandi completi ricevuti dal PC.
void poll();

// true se il PC ha inviato qualcosa negli ultimi LINK_TIMEOUT_MS.
bool linkUp();

// true se un PC è connesso via BLE (anche se non ha ancora scritto nulla).
bool bleConnected();

void sendHello();
void sendEncoder(uint8_t ch, int16_t delta);
void sendButton(uint8_t ch, bool longPress);
void sendPower(uint16_t mv, bool usb, uint8_t percent);

}  // namespace Protocol
