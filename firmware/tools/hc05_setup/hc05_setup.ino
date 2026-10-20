// K-Loud — configurazione una tantum dell'HC-05 tramite comandi AT.
//
// 1. Carica questo sketch sul Nano già cablato (HC-05 su D8/D9, alimentazione su D13).
// 2. Collega il pin EN/KEY dell'HC-05 a 3,3 V (o tieni premuto il pulsantino
//    del modulo) e premi RESET sul Nano: l'HC-05 si accende in modalità AT
//    (LED che lampeggia lento, ~2 s).
// 3. Apri il Serial Monitor a 115200 baud, terminatore "Both NL & CR".
//    Lo sketch invia da solo i comandi di configurazione; puoi poi digitarne altri.
// 4. Scollega EN/KEY e ricarica il firmware K-Loud.
//
// In modalità AT l'HC-05 comunica sempre a 38400 baud.

#include <AltSoftSerial.h>

AltSoftSerial bt;  // RX = D8, TX = D9

const char *const kCommands[] = {
    "AT",
    "AT+ORGL",              // ripristina i default di fabbrica
    "AT+NAME=K-Loud",
    "AT+PSWD=1234",         // alcuni firmware richiedono AT+PSWD="1234"
    "AT+ROLE=0",            // slave
    "AT+UART=38400,0,0",    // baud usato dal firmware K-Loud
    "AT+NAME?",
    "AT+UART?",
};

void sendCommand(const char *cmd) {
  Serial.print(F("> "));
  Serial.println(cmd);
  bt.print(cmd);
  bt.print("\r\n");
  uint32_t start = millis();
  while (millis() - start < 1000) {
    while (bt.available()) Serial.write(bt.read());
  }
}

void setup() {
  pinMode(13, OUTPUT);
  digitalWrite(13, HIGH);  // alimenta l'HC-05 (vedi BT_POWER_PIN)
  Serial.begin(115200);
  bt.begin(38400);
  delay(1500);

  Serial.println(F("K-Loud HC-05 setup"));
  for (const char *cmd : kCommands) sendCommand(cmd);
  Serial.println(F("Fatto. Ora puoi digitare altri comandi AT."));
}

void loop() {
  while (Serial.available()) bt.write(Serial.read());
  while (bt.available()) Serial.write(bt.read());
}
