// K-Loud — impostazioni energy saver persistenti nella NVS (flash).
#pragma once

#include <Arduino.h>

struct Settings {
  uint16_t dimSec;    // 0 = mai
  uint16_t offSec;    // 0 = mai
  uint16_t sleepMin;  // 0 = mai
  uint8_t contrast;
  bool usbSaver;      // applica i timeout anche con USB collegato
};

extern Settings gSettings;

namespace SettingsStore {
void load();
void save();
}  // namespace SettingsStore
