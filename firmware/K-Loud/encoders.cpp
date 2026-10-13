#include "encoders.h"

#include <util/atomic.h>

#include "config.h"

namespace {

// Macchina a stati full-step (B. Buxton): filtra i rimbalzi e conta uno
// scatto solo al completamento di un ciclo di quadratura valido.
constexpr uint8_t R_START     = 0x0;
constexpr uint8_t R_CW_FINAL  = 0x1;
constexpr uint8_t R_CW_BEGIN  = 0x2;
constexpr uint8_t R_CW_NEXT   = 0x3;
constexpr uint8_t R_CCW_BEGIN = 0x4;
constexpr uint8_t R_CCW_FINAL = 0x5;
constexpr uint8_t R_CCW_NEXT  = 0x6;
constexpr uint8_t DIR_CW      = 0x10;
constexpr uint8_t DIR_CCW     = 0x20;

const uint8_t kTable[7][4] = {
    {R_START,    R_CW_BEGIN,  R_CCW_BEGIN, R_START},            // R_START
    {R_CW_NEXT,  R_START,     R_CW_FINAL,  R_START | DIR_CW},   // R_CW_FINAL
    {R_CW_NEXT,  R_CW_BEGIN,  R_START,     R_START},            // R_CW_BEGIN
    {R_CW_NEXT,  R_CW_BEGIN,  R_CW_FINAL,  R_START},            // R_CW_NEXT
    {R_CCW_NEXT, R_START,     R_CCW_BEGIN, R_START},            // R_CCW_BEGIN
    {R_CCW_NEXT, R_CCW_FINAL, R_START,     R_START | DIR_CCW},  // R_CCW_FINAL
    {R_CCW_NEXT, R_CCW_FINAL, R_CCW_BEGIN, R_START},            // R_CCW_NEXT
};

volatile uint8_t sState[NUM_CHANNELS];
volatile int16_t sDelta[NUM_CHANNELS];
volatile bool sActivity = false;

struct Button {
  bool stablePressed;
  bool lastRaw;
  bool longFired;
  bool ignoreUntilRelease;
  uint32_t changedAt;
  uint32_t pressedAt;
};
Button sButtons[NUM_CHANNELS];

inline void step(uint8_t ch, uint8_t a, uint8_t b) {
  uint8_t s = kTable[sState[ch] & 0x0F][(b << 1) | a];
  sState[ch] = s;
  if (s & DIR_CW) sDelta[ch]++;
  else if (s & DIR_CCW) sDelta[ch]--;
}

}  // namespace

// PORTD: enc 1 (PD2, PD3, SW PD4) ed enc 2 (PD5, PD6, SW PD7)
ISR(PCINT2_vect) {
  uint8_t p = PIND;
  step(0, (p >> 2) & 1, (p >> 3) & 1);
  step(1, (p >> 5) & 1, (p >> 6) & 1);
  sActivity = true;
}

// PORTB: enc 3 (PB2, PB3, SW PB4)
ISR(PCINT0_vect) {
  uint8_t p = PINB;
  step(2, (p >> 2) & 1, (p >> 3) & 1);
  sActivity = true;
}

// PORTC: enc 4 (PC0, PC1, SW PC2)
ISR(PCINT1_vect) {
  uint8_t p = PINC;
  step(3, p & 1, (p >> 1) & 1);
  sActivity = true;
}

namespace Encoders {

void begin() {
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    pinMode(ENC_A_PINS[i], INPUT_PULLUP);
    pinMode(ENC_B_PINS[i], INPUT_PULLUP);
    pinMode(ENC_SW_PINS[i], INPUT_PULLUP);
    sState[i] = R_START;
    sDelta[i] = 0;
    sButtons[i] = Button{false, false, false, false, 0, 0};
  }

  PCMSK2 |= _BV(PCINT18) | _BV(PCINT19) | _BV(PCINT20) |   // D2 D3 D4
            _BV(PCINT21) | _BV(PCINT22) | _BV(PCINT23);    // D5 D6 D7
  PCMSK0 |= _BV(PCINT2) | _BV(PCINT3) | _BV(PCINT4);       // D10 D11 D12
  PCMSK1 |= _BV(PCINT8) | _BV(PCINT9) | _BV(PCINT10);      // A0 A1 A2
  PCIFR  |= _BV(PCIF0) | _BV(PCIF1) | _BV(PCIF2);
  PCICR  |= _BV(PCIE0) | _BV(PCIE1) | _BV(PCIE2);
}

int16_t takeDelta(uint8_t ch) {
  int16_t d;
  ATOMIC_BLOCK(ATOMIC_RESTORESTATE) {
    d = sDelta[ch];
    sDelta[ch] = 0;
  }
  return d;
}

ButtonEvent pollButton(uint8_t ch) {
  Button &b = sButtons[ch];
  uint32_t now = millis();
  bool raw = digitalRead(ENC_SW_PINS[ch]) == LOW;

  if (raw != b.lastRaw) {
    b.lastRaw = raw;
    b.changedAt = now;
  }
  if (now - b.changedAt < BUTTON_DEBOUNCE_MS) return BTN_NONE;

  if (raw != b.stablePressed) {
    b.stablePressed = raw;
    if (raw) {
      b.pressedAt = now;
      b.longFired = false;
    } else {
      bool wasIgnored = b.ignoreUntilRelease;
      b.ignoreUntilRelease = false;
      if (!wasIgnored && !b.longFired) return BTN_SHORT;
    }
    return BTN_NONE;
  }

  if (b.stablePressed && !b.longFired && !b.ignoreUntilRelease &&
      now - b.pressedAt >= BUTTON_LONG_MS) {
    b.longFired = true;
    return BTN_LONG;
  }
  return BTN_NONE;
}

bool takeActivity() {
  bool a;
  ATOMIC_BLOCK(ATOMIC_RESTORESTATE) {
    a = sActivity;
    sActivity = false;
  }
  return a;
}

void discardPending() {
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    takeDelta(i);
    // La pressione che ha risvegliato il device non deve generare eventi.
    if (digitalRead(ENC_SW_PINS[i]) == LOW || sButtons[i].stablePressed) {
      sButtons[i].ignoreUntilRelease = true;
    }
  }
}

}  // namespace Encoders
