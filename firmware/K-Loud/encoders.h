// K-Loud — lettura encoder in quadratura (pin-change interrupt) e pulsanti.
#pragma once

#include <Arduino.h>

namespace Encoders {

enum ButtonEvent : uint8_t { BTN_NONE, BTN_SHORT, BTN_LONG };

void begin();

// Restituisce e azzera gli scatti accumulati dal canale (positivo = orario).
int16_t takeDelta(uint8_t ch);

// Da chiamare a ogni loop: debounce e rilevamento pressione breve/lunga.
ButtonEvent pollButton(uint8_t ch);

// true se c'è stato un qualsiasi cambio sui pin di encoder/pulsanti
// dall'ultima chiamata (usato per l'energy saver).
bool takeActivity();

// Scarta scatti accumulati e la pressione in corso: usato quando il primo
// input serve solo a risvegliare il device.
void discardPending();

}  // namespace Encoders
