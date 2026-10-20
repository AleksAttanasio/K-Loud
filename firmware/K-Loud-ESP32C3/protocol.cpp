#include "protocol.h"

#include <BLE2902.h>
#include <BLEDevice.h>
#include <BLEServer.h>
#include <BLEUtils.h>

#include "config.h"
#include "displays.h"
#include "settings.h"

namespace {

Protocol::Handlers sHandlers;

BLEServer *sServer = nullptr;
BLECharacteristic *sTx = nullptr;
volatile bool sConnected = false;
volatile bool sJustConnected = false;

// I byte scritti dal PC arrivano nel task dello stack BLE: passano al loop
// tramite questo buffer circolare.
constexpr uint16_t RX_SIZE = 256;
char sRx[RX_SIZE];
volatile uint16_t sRxHead = 0, sRxTail = 0;
portMUX_TYPE sRxMux = portMUX_INITIALIZER_UNLOCKED;

constexpr uint8_t RX_LINE_MAX = 31;
char sLine[RX_LINE_MAX + 1];
uint8_t sLen = 0;
bool sOverflow = false;

bool sLinkUp = false;
uint32_t sLastRx = 0;

void rxPush(char c) {
  portENTER_CRITICAL(&sRxMux);
  uint16_t next = (sRxHead + 1) % RX_SIZE;
  if (next != sRxTail) {  // se pieno, il byte si perde
    sRx[sRxHead] = c;
    sRxHead = next;
  }
  portEXIT_CRITICAL(&sRxMux);
}

bool rxPop(char &c) {
  portENTER_CRITICAL(&sRxMux);
  bool ok = sRxTail != sRxHead;
  if (ok) {
    c = sRx[sRxTail];
    sRxTail = (sRxTail + 1) % RX_SIZE;
  }
  portEXIT_CRITICAL(&sRxMux);
  return ok;
}

class ServerCallbacks : public BLEServerCallbacks {
  void onConnect(BLEServer *) override {
    sConnected = true;
    sJustConnected = true;
  }
  void onDisconnect(BLEServer *server) override {
    sConnected = false;
    server->startAdvertising();  // torna visibile per la riconnessione
  }
};

class RxCallbacks : public BLECharacteristicCallbacks {
  void onWrite(BLECharacteristic *c) override {
    auto value = c->getValue();  // String (core 3.x) o std::string (core 2.x)
    for (size_t i = 0; i < value.length(); i++) rxPush(value[i]);
  }
};

void send(const char *text) {
  if (!sConnected || !sTx) return;
  size_t len = strlen(text);
  for (size_t off = 0; off < len; off += BLE_CHUNK) {
    size_t n = min((size_t)BLE_CHUNK, len - off);
    sTx->setValue((uint8_t *)text + off, n);
    sTx->notify();
  }
}

// "V1:..." -> 0..3, oppure 0xFF se non valido.
uint8_t parseChannel(const char *line) {
  if (line[1] < '1' || line[1] > '0' + NUM_CHANNELS || line[2] != ':') return 0xFF;
  return line[1] - '1';
}

// Legge fino a `count` interi separati da ':' a partire da `p`.
bool parseInts(const char *p, long *out, uint8_t count) {
  for (uint8_t i = 0; i < count; i++) {
    char *end;
    out[i] = strtol(p, &end, 10);
    if (end == p) return false;
    if (i + 1 < count) {
      if (*end != ':') return false;
      p = end + 1;
    } else if (*end != '\0') {
      return false;
    }
  }
  return true;
}

void handleLine(const char *line) {
  if (strcmp(line, "PING") == 0) {
    send("PONG\n");
    return;
  }

  switch (line[0]) {
    case 'N': {
      uint8_t ch = parseChannel(line);
      if (ch == 0xFF) return;
      char name[NAME_MAX_LEN + 1];
      uint8_t n = 0;
      for (const char *p = line + 3; *p && n < NAME_MAX_LEN; p++) {
        if (*p >= 0x20 && *p < 0x7F) name[n++] = *p;
      }
      name[n] = '\0';
      Displays::setName(ch, name);
      break;
    }
    case 'V': {
      uint8_t ch = parseChannel(line);
      long v[2];
      if (ch == 0xFF || !parseInts(line + 3, v, 2)) return;
      if (Displays::setVolume(ch, constrain(v[0], -1, 100), v[1] != 0) &&
          sHandlers.onRemoteVolumeChange) {
        sHandlers.onRemoteVolumeChange();
      }
      break;
    }
    case 'C': {
      long v[5];
      if (line[1] != ':' || !parseInts(line + 2, v, 5)) return;
      gSettings.dimSec = constrain(v[0], 0, 3600);
      gSettings.offSec = constrain(v[1], 0, 3600);
      gSettings.sleepMin = constrain(v[2], 0, 1440);
      gSettings.contrast = constrain(v[3], 1, 255);
      gSettings.usbSaver = v[4] != 0;
      SettingsStore::save();
      if (sHandlers.onConfigChange) sHandlers.onConfigChange();
      break;
    }
  }
}

}  // namespace

namespace Protocol {

void begin(const Handlers &handlers) {
  sHandlers = handlers;
  sLen = 0;
  sOverflow = false;
  sLinkUp = false;

  BLEDevice::init(BLE_DEVICE_NAME);
  sServer = BLEDevice::createServer();
  sServer->setCallbacks(new ServerCallbacks());

  BLEService *service = sServer->createService(NUS_SERVICE_UUID);
  sTx = service->createCharacteristic(NUS_TX_UUID, BLECharacteristic::PROPERTY_NOTIFY);
  sTx->addDescriptor(new BLE2902());
  BLECharacteristic *rx = service->createCharacteristic(
      NUS_RX_UUID, BLECharacteristic::PROPERTY_WRITE | BLECharacteristic::PROPERTY_WRITE_NR);
  rx->setCallbacks(new RxCallbacks());
  service->start();

  BLEAdvertising *adv = BLEDevice::getAdvertising();
  adv->addServiceUUID(NUS_SERVICE_UUID);
  adv->setScanResponse(true);
  BLEDevice::startAdvertising();
}

void end() {
  BLEDevice::getAdvertising()->stop();
  if (sServer && sConnected) sServer->disconnect(sServer->getConnId());
  sLinkUp = false;
}

void poll() {
  if (sJustConnected) {
    // Nuova connessione: il primo messaggio del PC farà partire HELLO anche se
    // l'ultima riga ricevuta è recente (riconnessione veloce).
    sJustConnected = false;
    sLinkUp = false;
  }

  char c;
  while (rxPop(c)) {
    sLastRx = millis();
    if (!sLinkUp) {
      // Primo messaggio dopo un periodo di silenzio: il PC si è (ri)collegato
      // e deve ricevere HELLO per rinviare tutto lo stato.
      sLinkUp = true;
      sendHello();
    }

    if (c == '\r') continue;
    if (c == '\n') {
      if (!sOverflow && sLen > 0) {
        sLine[sLen] = '\0';
        handleLine(sLine);
      }
      sLen = 0;
      sOverflow = false;
    } else if (sLen < RX_LINE_MAX) {
      sLine[sLen++] = c;
    } else {
      sOverflow = true;
    }
  }

  if (sLinkUp && (!sConnected || millis() - sLastRx > LINK_TIMEOUT_MS)) sLinkUp = false;
}

bool linkUp() { return sLinkUp; }

bool bleConnected() { return sConnected; }

void sendHello() { send("HELLO K-Loud " FW_VERSION "\n"); }

void sendEncoder(uint8_t ch, int16_t delta) {
  char buf[12];
  snprintf(buf, sizeof(buf), "E%u:%d\n", ch + 1, delta);
  send(buf);
}

void sendButton(uint8_t ch, bool longPress) {
  char buf[8];
  snprintf(buf, sizeof(buf), "B%u:%c\n", ch + 1, longPress ? 'L' : 'S');
  send(buf);
}

void sendPower(uint16_t mv, bool usb, uint8_t percent) {
  char buf[20];
  snprintf(buf, sizeof(buf), "P:%u:%u:%u\n", mv, usb ? 1 : 0, percent);
  send(buf);
}

}  // namespace Protocol
