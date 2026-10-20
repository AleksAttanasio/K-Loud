// K-Loud — lettura encoder in quadratura (interrupt GPIO) e pulsanti (MCP23017).
#pragma once

#include <Arduino.h>

namespace Encoders {

enum ButtonEvent : uint8_t { BTN_NONE, BTN_SHORT, BTN_LONG };

void begin();

// Restituisce e azzera gli scatti accumulati dal canale (positivo = orario).
int16_t takeDelta(uint8_t ch);

// Da chiamare a ogni loop: legge i pulsanti dall'expander (al massimo ogni
// BUTTON_POLL_MS) con debounce e pressione breve/lunga.
void pollButtons();
ButtonEvent takeButtonEvent(uint8_t ch);

// true se c'è stato un qualsiasi cambio su encoder/pulsanti dall'ultima
// chiamata (usato per l'energy saver).
bool takeActivity();

// Scarta scatti accumulati e la pressione in corso: usato quando il primo
// input serve solo a risvegliare il device.
void discardPending();

// Configura i pin A come sorgente di risveglio dal deep sleep (livello opposto
// a quello attuale, così basta il primo mezzo scatto).
void armWakeup();

}  // namespace Encoders
