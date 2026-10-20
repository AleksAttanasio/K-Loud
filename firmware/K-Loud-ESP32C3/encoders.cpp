#include "encoders.h"

#include <esp_sleep.h>
#include <soc/gpio_reg.h>

#include "config.h"
#include "expander.h"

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

// DRAM_ATTR: l'ISR può girare mentre la cache della flash è disattivata (es.
// scrittura NVS), quindi tutto ciò che legge deve stare in RAM.
DRAM_ATTR const uint8_t kTable[7][4] = {
    {R_START,    R_CW_BEGIN,  R_CCW_BEGIN, R_START},            // R_START
    {R_CW_NEXT,  R_START,     R_CW_FINAL,  R_START | DIR_CW},   // R_CW_FINAL
    {R_CW_NEXT,  R_CW_BEGIN,  R_START,     R_START},            // R_CW_BEGIN
    {R_CW_NEXT,  R_CW_BEGIN,  R_CW_FINAL,  R_START},            // R_CW_NEXT
    {R_CCW_NEXT, R_START,     R_CCW_BEGIN, R_START},            // R_CCW_BEGIN
    {R_CCW_NEXT, R_CCW_FINAL, R_START,     R_START | DIR_CCW},  // R_CCW_FINAL
    {R_CCW_NEXT, R_CCW_FINAL, R_CCW_BEGIN, R_START},            // R_CCW_NEXT
};

DRAM_ATTR const uint8_t kPinA[NUM_CHANNELS] = {ENC_A_PINS[0], ENC_A_PINS[1], ENC_A_PINS[2], ENC_A_PINS[3]};
DRAM_ATTR const uint8_t kPinB[NUM_CHANNELS] = {ENC_B_PINS[0], ENC_B_PINS[1], ENC_B_PINS[2], ENC_B_PINS[3]};

portMUX_TYPE sMux = portMUX_INITIALIZER_UNLOCKED;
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
  Encoders::ButtonEvent pending;
};
Button sButtons[NUM_CHANNELS];
uint32_t sLastPoll = 0;
uint8_t sLastPort = 0xFF;

// Un solo ISR per tutti i pin: legge i livelli direttamente dal registro di
// ingresso (tutti i GPIO della C3 stanno in GPIO_IN_REG) e aggiorna il canale.
void IRAM_ATTR onEncoderEdge(void *arg) {
  uint8_t ch = (uint8_t)(uintptr_t)arg;
  uint32_t in = REG_READ(GPIO_IN_REG);
  uint8_t a = (in >> kPinA[ch]) & 1;
  uint8_t b = (in >> kPinB[ch]) & 1;
  portENTER_CRITICAL_ISR(&sMux);
  uint8_t s = kTable[sState[ch] & 0x0F][(b << 1) | a];
  sState[ch] = s;
  if (s & DIR_CW) sDelta[ch]++;
  else if (s & DIR_CCW) sDelta[ch]--;
  sActivity = true;
  portEXIT_CRITICAL_ISR(&sMux);
}

Encoders::ButtonEvent debounce(Button &b, bool raw, uint32_t now) {
  if (raw != b.lastRaw) {
    b.lastRaw = raw;
    b.changedAt = now;
  }
  if (now - b.changedAt < BUTTON_DEBOUNCE_MS) return Encoders::BTN_NONE;

  if (raw != b.stablePressed) {
    b.stablePressed = raw;
    if (raw) {
      b.pressedAt = now;
      b.longFired = false;
    } else {
      bool wasIgnored = b.ignoreUntilRelease;
      b.ignoreUntilRelease = false;
      if (!wasIgnored && !b.longFired) return Encoders::BTN_SHORT;
    }
    return Encoders::BTN_NONE;
  }

  if (b.stablePressed && !b.longFired && !b.ignoreUntilRelease &&
      now - b.pressedAt >= BUTTON_LONG_MS) {
    b.longFired = true;
    return Encoders::BTN_LONG;
  }
  return Encoders::BTN_NONE;
}

}  // namespace

namespace Encoders {

void begin() {
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    pinMode(ENC_A_PINS[i], INPUT_PULLUP);
    pinMode(ENC_B_PINS[i], INPUT_PULLUP);
    sState[i] = R_START;
    sDelta[i] = 0;
    sButtons[i] = Button{false, false, false, false, 0, 0, BTN_NONE};
    attachInterruptArg(ENC_A_PINS[i], onEncoderEdge, (void *)(uintptr_t)i, CHANGE);
    attachInterruptArg(ENC_B_PINS[i], onEncoderEdge, (void *)(uintptr_t)i, CHANGE);
  }
}

int16_t takeDelta(uint8_t ch) {
  portENTER_CRITICAL(&sMux);
  int16_t d = sDelta[ch];
  sDelta[ch] = 0;
  portEXIT_CRITICAL(&sMux);
  return d;
}

void pollButtons() {
  uint32_t now = millis();
  if (now - sLastPoll < BUTTON_POLL_MS) return;
  sLastPoll = now;

  uint8_t port = Expander::readPortA();
  uint8_t swMask = 0;
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) swMask |= 1 << MCP_SW_BITS[i];
  if ((port ^ sLastPort) & swMask) sActivity = true;
  sLastPort = port;

  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    bool raw = !(port & (1 << MCP_SW_BITS[i]));  // premuto = LOW
    ButtonEvent ev = debounce(sButtons[i], raw, now);
    if (ev != BTN_NONE) sButtons[i].pending = ev;
  }
}

ButtonEvent takeButtonEvent(uint8_t ch) {
  ButtonEvent ev = sButtons[ch].pending;
  sButtons[ch].pending = BTN_NONE;
  return ev;
}

bool takeActivity() {
  portENTER_CRITICAL(&sMux);
  bool a = sActivity;
  sActivity = false;
  portEXIT_CRITICAL(&sMux);
  return a;
}

void discardPending() {
  uint8_t port = Expander::readPortA();
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    takeDelta(i);
    sButtons[i].pending = BTN_NONE;
    // La pressione che ha risvegliato il device non deve generare eventi.
    if (!(port & (1 << MCP_SW_BITS[i])) || sButtons[i].stablePressed) {
      sButtons[i].ignoreUntilRelease = true;
    }
  }
}

void armWakeup() {
  for (uint8_t i = 0; i < NUM_CHANNELS; i++) {
    uint8_t pin = ENC_A_PINS[i];
    esp_deepsleep_gpio_wake_up_mode_t mode =
        digitalRead(pin) ? ESP_GPIO_WAKEUP_GPIO_LOW : ESP_GPIO_WAKEUP_GPIO_HIGH;
    esp_deep_sleep_enable_gpio_wakeup(1ULL << pin, mode);
  }
}

}  // namespace Encoders
