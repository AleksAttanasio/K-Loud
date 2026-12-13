// K-Loud — testi mostrati sui display, in inglese o in italiano.
// La lingua si sceglie con KLOUD_LANG in config.h (default: inglese).
#pragma once

#include "config.h"

#if KLOUD_LANG == KLOUD_LANG_IT
#define STR_WAITING_BT  "Attesa BT..."
#define STR_INACTIVE    "non attivo"
#define STR_LOW_BATTERY "Batteria scarica"
#define STR_PLUG_USB    "Collega l'USB"
#elif KLOUD_LANG == KLOUD_LANG_EN
#define STR_WAITING_BT  "Waiting for BT"
#define STR_INACTIVE    "inactive"
#define STR_LOW_BATTERY "Low battery"
#define STR_PLUG_USB    "Plug in USB"
#else
#error "KLOUD_LANG must be KLOUD_LANG_EN or KLOUD_LANG_IT"
#endif

#define STR_MUTE "MUTE"
