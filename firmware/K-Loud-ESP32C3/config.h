// K-Loud (ESP32-C3 SuperMini) — configurazione hardware e costanti del firmware.
#pragma once
// Guardia classica in più: su Windows il core ESP32 include config.h con percorsi scritti in modo
// diverso (\ e /) e #pragma once da solo non basta.
#ifndef KLOUD_CONFIG_H
#define KLOUD_CONFIG_H

#include <Arduino.h>

#define FW_VERSION "1.1.0-c3"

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
// Encoder (KY-040, alimentati a 3,3 V!). I pin A (CLK) sono tutti fra GPIO0 e
// GPIO5, gli unici che possono risvegliare la C3 dal deep sleep.
//   Enc 1: A=GPIO0  B=GPIO6
//   Enc 2: A=GPIO1  B=GPIO7
//   Enc 3: A=GPIO3  B=GPIO10
//   Enc 4: A=GPIO5  B=GPIO20
// I pulsanti (SW) sono sull'expander MCP23017, GPA0..GPA3.
// ---------------------------------------------------------------------------
constexpr uint8_t ENC_A_PINS[NUM_CHANNELS] = {0, 1, 3, 5};
constexpr uint8_t ENC_B_PINS[NUM_CHANNELS] = {6, 7, 10, 20};

// ---------------------------------------------------------------------------
// I2C: SDA = GPIO21, SCL = GPIO9. Sul bus principale: TCA9548A (0x70) e
// MCP23017 (0x20). OLED SSD1306 128x32 sui canali 0..3 del TCA9548A.
// GPIO2 e GPIO8 (strapping, LED su GPIO8) restano liberi.
// ---------------------------------------------------------------------------
constexpr uint8_t I2C_SDA_PIN   = 21;
constexpr uint8_t I2C_SCL_PIN   = 9;
constexpr uint8_t TCA9548A_ADDR = 0x70;
constexpr uint8_t MCP23017_ADDR = 0x20;
constexpr uint32_t I2C_CLOCK    = 400000;

// Bit della porta A del MCP23017.
constexpr uint8_t MCP_SW_BITS[NUM_CHANNELS] = {0, 1, 2, 3};
constexpr uint8_t MCP_USB_BIT = 4;  // partitore 10k/15k da IN+ del TP4056

// ---------------------------------------------------------------------------
// Alimentazione
// ---------------------------------------------------------------------------
constexpr uint8_t  BAT_SENSE_PIN   = 4;    // ADC1_CH4, partitore 100k/100k
constexpr uint8_t  BAT_DIVIDER     = 2;
constexpr uint16_t BAT_CRITICAL_MV = 3400; // sotto: avviso e deep sleep
constexpr uint16_t BAT_MISSING_MV  = 2500; // sotto: lettura non valida, ignorata

// ---------------------------------------------------------------------------
// Bluetooth Low Energy: servizio "Nordic UART" (NUS), righe di testo come
// nella versione con HC-05 (vedi docs/technical/protocol.it.md).
// ---------------------------------------------------------------------------
#define BLE_DEVICE_NAME "K-Loud"
#define NUS_SERVICE_UUID "6E400001-B5A3-F393-E0A9-E50E24DCCA9E"
#define NUS_RX_UUID      "6E400002-B5A3-F393-E0A9-E50E24DCCA9E"  // PC -> device (write)
#define NUS_TX_UUID      "6E400003-B5A3-F393-E0A9-E50E24DCCA9E"  // device -> PC (notify)
constexpr uint8_t BLE_CHUNK = 20;  // payload massimo con l'MTU di default (23)

// ---------------------------------------------------------------------------
// Tempi (ms)
// ---------------------------------------------------------------------------
constexpr uint16_t BUTTON_DEBOUNCE_MS   = 25;
constexpr uint16_t BUTTON_LONG_MS       = 600;
constexpr uint8_t  BUTTON_POLL_MS       = 5;      // lettura del MCP23017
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

#endif  // KLOUD_CONFIG_H
