#include "settings.h"

#include <Preferences.h>

#include "config.h"

Settings gSettings;

namespace {

constexpr uint8_t VERSION = 1;
constexpr const char *NAMESPACE = "kloud";
constexpr const char *KEY = "saver";

struct Stored {
  uint8_t version;
  Settings settings;
};

}  // namespace

namespace SettingsStore {

void load() {
  Preferences prefs;
  Stored s{};
  bool ok = prefs.begin(NAMESPACE, true) &&
            prefs.getBytes(KEY, &s, sizeof(s)) == sizeof(s);
  prefs.end();
  if (ok && s.version == VERSION && s.settings.contrast > 0) {
    gSettings = s.settings;
  } else {
    gSettings = Settings{DEFAULT_DIM_SEC, DEFAULT_OFF_SEC, DEFAULT_SLEEP_MIN,
                         DEFAULT_CONTRAST, DEFAULT_USB_SAVER};
  }
}

void save() {
  // Scrive solo se cambiato: la NVS fa wear levelling, ma non serve sprecarla.
  Preferences prefs;
  if (!prefs.begin(NAMESPACE, false)) return;
  // memset: azzera anche il padding, altrimenti memcmp vedrebbe differenze.
  Stored s, old;
  memset(&s, 0, sizeof(s));
  memset(&old, 0, sizeof(old));
  s.version = VERSION;
  s.settings = gSettings;
  if (prefs.getBytes(KEY, &old, sizeof(old)) != sizeof(old) ||
      memcmp(&old, &s, sizeof(s)) != 0) {
    prefs.putBytes(KEY, &s, sizeof(s));
  }
  prefs.end();
}

}  // namespace SettingsStore
