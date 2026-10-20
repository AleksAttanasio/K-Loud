// K-Loud — expander I2C MCP23017: pulsanti degli encoder e rilevamento USB.
#pragma once

#include <Arduino.h>

namespace Expander {

// Configura la porta A come ingressi (pull-up sui pulsanti). Wire deve essere
// già inizializzato. Restituisce false se il chip non risponde.
bool begin();

// Legge la porta A; in caso di errore I2C restituisce l'ultimo valore valido.
uint8_t readPortA();

}  // namespace Expander
