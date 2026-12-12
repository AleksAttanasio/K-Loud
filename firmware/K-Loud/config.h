// K-Loud — configurazione hardware e costanti del firmware.
#pragma once

#include <Arduino.h>

#define FW_VERSION "1.0.0"

// ---------------------------------------------------------------------------
// Display language / Lingua dei display
//   KLOUD_LANG_EN = English (default), KLOUD_LANG_IT = Italiano.
// Arduino IDE: change the #define below. arduino-cli: add
//   --build-property "compiler.cpp.extra_flags=-DKLOUD_LANG=2"   (2 = Italiano)
// ---------------------------------------------------------------------------
#define KLOUD_LANG_EN 1
#define KLOUD_LANG_IT 2
#ifndef KLOUD_LANG
#define KLOUD_LANG KLOUD_LANG_EN
#endif

constexpr uint8_t NUM_CHANNELS = 4;

// ---------------------------------------------------------------------------
// Encoder (KY-040). Le ISR in encoders.cpp leggono direttamente i registri
// PIND/PINB/PINC: se cambi questi pin aggiorna anche le ISR.
//   Enc 1: A=D2  B=D3  SW=D4   (PORTD)
//   Enc 2: A=D5  B=D6  SW=D7   (PORTD)
//   Enc 3: A=D10 B=D11 SW=D12  (PORTB)
//   Enc 4: A=A0  B=A1  SW=A2   (PORTC)
// ---------------------------------------------------------------------------
constexpr uint8_t ENC_A_PINS[NUM_CHANNELS]  = {2, 5, 10, A0};
constexpr uint8_t ENC_B_PINS[NUM_CHANNELS]  = {3, 6, 11, A1};
constexpr uint8_t ENC_SW_PINS[NUM_CHANNELS] = {4, 7, 12, A2};

// ---------------------------------------------------------------------------
// Bluetooth HC-05 su AltSoftSerial: RX = D8, TX = D9 (pin fissi della libreria)
// ---------------------------------------------------------------------------
constexpr uint32_t BT_BAUD      = 38400;
constexpr uint8_t  BT_STATE_PIN = A3;   // HIGH quando l'HC-05 è connesso
constexpr uint8_t  BT_POWER_PIN = 13;   // HIGH = HC-05 alimentato (via NPN + P-MOSFET)

// ---------------------------------------------------------------------------
// I2C: SDA = A4, SCL = A5. Multiplexer TCA9548A, OLED SSD1306 128x32 su canali 0..3
// ---------------------------------------------------------------------------
constexpr uint8_t TCA9548A_ADDR = 0x70;
// 100 kHz: più tollerante ai disturbi dell'HC-05 sui cavi I2C (a 400 kHz gli
// OLED si spegnevano per un istante durante la trasmissione Bluetooth).
constexpr uint32_t I2C_CLOCK    = 100000;

// ---------------------------------------------------------------------------
// Alimentazione
// ---------------------------------------------------------------------------
constexpr uint8_t  BAT_SENSE_PIN   = A6;   // partitore 100k/100k dal + batteria
constexpr uint8_t  USB_SENSE_PIN   = A7;   // partitore 10k/10k da IN+ del TP4056
constexpr uint8_t  BAT_DIVIDER     = 2;
constexpr uint8_t  USB_DIVIDER     = 2;
constexpr uint16_t USB_PRESENT_MV  = 4000; // sopra questa tensione l'USB è collegato
constexpr uint16_t BAT_CRITICAL_MV = 3400; // sotto: avviso e deep sleep
constexpr uint16_t BAT_MISSING_MV  = 2500; // sotto: lettura non valida, ignorata

// ---------------------------------------------------------------------------
// Tempi (ms)
// ---------------------------------------------------------------------------
constexpr uint16_t BUTTON_DEBOUNCE_MS   = 25;
constexpr uint16_t BUTTON_LONG_MS       = 600;
constexpr uint8_t  ENCODER_SEND_MS      = 20;     // aggregazione scatti
constexpr uint8_t  DISPLAY_FRAME_MS     = 33;     // ~30 fps max
constexpr uint16_t POWER_SAMPLE_MS      = 2000;
constexpr uint16_t POWER_REPORT_MS      = 30000;
constexpr uint16_t LINK_TIMEOUT_MS      = 12000;  // il PC invia PING ogni 5 s
constexpr uint16_t LOW_BATTERY_MSG_MS   = 3000;

// ---------------------------------------------------------------------------
// Energy saver: valori di default (sovrascrivibili dal PC con il comando C)
// ---------------------------------------------------------------------------
constexpr uint16_t DEFAULT_DIM_SEC    = 15;
constexpr uint16_t DEFAULT_OFF_SEC    = 60;
constexpr uint16_t DEFAULT_SLEEP_MIN  = 10;
constexpr uint8_t  DEFAULT_CONTRAST   = 200;
constexpr bool     DEFAULT_USB_SAVER  = false;
constexpr uint8_t  DIM_CONTRAST       = 0;

constexpr uint8_t NAME_MAX_LEN = 16;
