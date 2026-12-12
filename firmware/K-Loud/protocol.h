// K-Loud — protocollo seriale su Bluetooth (vedi docs/technical/protocol.it.md).
#pragma once

#include <Arduino.h>

namespace Protocol {

struct Handlers {
  void (*onRemoteVolumeChange)();  // il PC ha cambiato un volume
  void (*onConfigChange)();        // ricevuto il comando C
};

void begin(const Handlers &handlers);
void end();

// Legge i byte ricevuti ed esegue i comandi completi.
void poll();

// true se il PC ha inviato qualcosa negli ultimi LINK_TIMEOUT_MS.
bool linkUp();

void sendHello();
void sendEncoder(uint8_t ch, int16_t delta);
void sendButton(uint8_t ch, bool longPress);
void sendPower(uint16_t mv, bool usb, uint8_t percent);

}  // namespace Protocol
