#include "settings.h"

#include <EEPROM.h>

#include "config.h"

Settings gSettings;

namespace {

constexpr uint16_t MAGIC = 0x4B4C;  // "KL"
constexpr uint8_t VERSION = 1;
constexpr int ADDR = 0;

struct Stored {
  uint16_t magic;
  uint8_t version;
  Settings settings;
};

}  // namespace

namespace SettingsStore {

void load() {
  Stored s;
  EEPROM.get(ADDR, s);
  if (s.magic == MAGIC && s.version == VERSION && s.settings.contrast > 0) {
    gSettings = s.settings;
  } else {
    gSettings = Settings{DEFAULT_DIM_SEC, DEFAULT_OFF_SEC, DEFAULT_SLEEP_MIN,
                         DEFAULT_CONTRAST, DEFAULT_USB_SAVER};
  }
}

void save() {
  // EEPROM.put usa update(): scrive solo i byte cambiati (meno usura).
  Stored s{MAGIC, VERSION, gSettings};
  EEPROM.put(ADDR, s);
}

}  // namespace SettingsStore
