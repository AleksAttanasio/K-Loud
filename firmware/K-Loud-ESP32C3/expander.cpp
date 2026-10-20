#include "expander.h"

#include <Wire.h>

#include "config.h"

namespace {

// Registri con IOCON.BANK = 0 (default all'accensione).
constexpr uint8_t REG_IODIRA = 0x00;
constexpr uint8_t REG_IODIRB = 0x01;
constexpr uint8_t REG_GPPUA  = 0x0C;
constexpr uint8_t REG_GPPUB  = 0x0D;
constexpr uint8_t REG_GPIOA  = 0x12;

// Pull-up interni (100 kΩ) su tutti i pin tranne quello del partitore USB, che
// altrimenti ne sposterebbe la tensione. Anche i pin non usati restano in
// pull-up per non lasciare ingressi flottanti.
constexpr uint8_t PULLUPS_A = 0xFF & ~(1 << MCP_USB_BIT);

uint8_t sLast = 0xFF;  // pulsanti rilasciati

bool writeReg(uint8_t reg, uint8_t value) {
  Wire.beginTransmission(MCP23017_ADDR);
  Wire.write(reg);
  Wire.write(value);
  return Wire.endTransmission() == 0;
}

}  // namespace

namespace Expander {

bool begin() {
  bool ok = writeReg(REG_IODIRA, 0xFF) && writeReg(REG_IODIRB, 0xFF) &&
            writeReg(REG_GPPUA, PULLUPS_A) && writeReg(REG_GPPUB, 0xFF);
  if (ok) readPortA();
  return ok;
}

uint8_t readPortA() {
  Wire.beginTransmission(MCP23017_ADDR);
  Wire.write(REG_GPIOA);
  if (Wire.endTransmission(false) != 0) return sLast;
  if (Wire.requestFrom(MCP23017_ADDR, (uint8_t)1) != 1) return sLast;
  sLast = Wire.read();
  return sLast;
}

}  // namespace Expander
