// K-Loud — 4 OLED SSD1306 128x32 dietro un multiplexer I2C TCA9548A.
#pragma once

#include <Arduino.h>

namespace Displays {

constexpr int8_t VOLUME_UNAVAILABLE = -1;

void begin(uint8_t contrast);

void setName(uint8_t ch, const char *name);
// Restituisce true se il valore mostrato è cambiato.
bool setVolume(uint8_t ch, int8_t volume, bool muted);
void setLinkUp(bool up);
void setBattery(uint8_t percent, bool usb);

void setContrast(uint8_t contrast);
void setPower(bool on);
bool isOn();

// Autotest dall'installer del firmware: schermata "TEST CHn" su tutti i display
// e verifica che multiplexer e display rispondano sul bus I2C.
void setTestMode(bool on);
bool probeMux();
bool probe(uint8_t ch);

// Mostra un messaggio su tutti i display (es. batteria scarica), sovrapposto
// al contenuto normale finché non viene chiamato clearMessage().
void showMessage(const char *line1, const char *line2);
void clearMessage();

// Ridisegna i display marcati come modificati (con limite di frame rate).
void update();
// Ridisegna subito, ignorando il limite di frame rate.
void flush();

}  // namespace Displays
