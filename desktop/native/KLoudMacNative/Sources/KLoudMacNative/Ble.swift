import CoreBluetooth
import Foundation

/// Callback verso l'app .NET. `kind`: vedi `BleEvent`; `id` è l'identificatore
/// CoreBluetooth del device (UUID), `data` i byte ricevuti o lo stato della radio.
public typealias BleCallback = @convention(c) (Int32, UnsafePointer<CChar>?, UnsafePointer<UInt8>?, Int32) -> Void

enum BleEvent: Int32 {
    /// Advertising di un K-Loud (servizio Nordic UART o nome).
    case discovered = 1
    /// Collegato: servizio e caratteristiche trovati, notifiche abilitate.
    case ready = 2
    /// Collegamento fallito o perso.
    case disconnected = 3
    /// Notifica ricevuta dalla caratteristica TX.
    case data = 4
    /// Stato della radio (`CBManagerState.rawValue` in data[0]).
    case power = 5
}

/// Client BLE del servizio Nordic UART. Un solo device alla volta; tutto gira sulla coda `queue`.
final class BleCentral: NSObject, CBCentralManagerDelegate, CBPeripheralDelegate {
    static let shared = BleCentral()

    static let service = CBUUID(string: "6E400001-B5A3-F393-E0A9-E50E24DCCA9E")
    static let rxUUID = CBUUID(string: "6E400002-B5A3-F393-E0A9-E50E24DCCA9E")
    static let txUUID = CBUUID(string: "6E400003-B5A3-F393-E0A9-E50E24DCCA9E")
    static let deviceName = "K-Loud"

    private let queue = DispatchQueue(label: "k-loud.ble")
    private var central: CBCentralManager?
    private var callback: BleCallback?
    private var known: [UUID: CBPeripheral] = [:]
    private var current: CBPeripheral?
    private var rx: CBCharacteristic?
    private var tx: CBCharacteristic?
    private var wantScan = false

    func start(_ callback: BleCallback) {
        queue.sync {
            self.callback = callback
            if central == nil { central = CBCentralManager(delegate: self, queue: queue) }
        }
    }

    /// Stato della radio, -1 se il client non è avviato.
    var state: Int32 {
        queue.sync { central.map { Int32($0.state.rawValue) } ?? -1 }
    }

    func scan(_ on: Bool) {
        queue.async { [self] in
            wantScan = on
            guard let central else { return }
            if on, central.state == .poweredOn {
                central.scanForPeripherals(withServices: nil, options: [CBCentralManagerScanOptionAllowDuplicatesKey: false])
            } else if central.isScanning {
                central.stopScan()
            }
        }
    }

    func connect(_ id: String) {
        queue.async { [self] in
            guard let central, central.state == .poweredOn, let uuid = UUID(uuidString: id),
                  let peripheral = known[uuid] ?? central.retrievePeripherals(withIdentifiers: [uuid]).first else {
                emit(.disconnected, id: id)
                return
            }
            disconnectCurrent()
            current = peripheral
            peripheral.delegate = self
            central.connect(peripheral)
        }
    }

    func disconnect() {
        queue.async { [self] in disconnectCurrent() }
    }

    func write(_ bytes: Data) {
        queue.async { [self] in
            guard let current, let rx, current.state == .connected else { return }
            let type: CBCharacteristicWriteType = rx.properties.contains(.writeWithoutResponse) ? .withoutResponse : .withResponse
            current.writeValue(bytes, for: rx, type: type)
        }
    }

    private func disconnectCurrent() {
        if let current { central?.cancelPeripheralConnection(current) }
        current = nil
        rx = nil
        tx = nil
    }

    private func emit(_ event: BleEvent, id: String? = nil, data: Data? = nil) {
        guard let callback else { return }
        let body = data ?? Data()
        (id ?? "").withCString { idPtr in
            body.withUnsafeBytes { raw in
                callback(event.rawValue, idPtr, raw.bindMemory(to: UInt8.self).baseAddress, Int32(body.count))
            }
        }
    }

    private func fail(_ peripheral: CBPeripheral) {
        guard peripheral == current else { return }
        disconnectCurrent()
        emit(.disconnected, id: peripheral.identifier.uuidString)
    }

    // MARK: CBCentralManagerDelegate

    func centralManagerDidUpdateState(_ central: CBCentralManager) {
        emit(.power, data: Data([UInt8(truncatingIfNeeded: central.state.rawValue)]))
        if central.state == .poweredOn {
            if wantScan { scan(true) }
        } else if let current {
            self.current = nil
            emit(.disconnected, id: current.identifier.uuidString)
        }
    }

    func centralManager(_ central: CBCentralManager, didDiscover peripheral: CBPeripheral,
                        advertisementData: [String: Any], rssi RSSI: NSNumber) {
        let services = advertisementData[CBAdvertisementDataServiceUUIDsKey] as? [CBUUID] ?? []
        let name = (advertisementData[CBAdvertisementDataLocalNameKey] as? String ?? peripheral.name)?
            .trimmingCharacters(in: .whitespaces)
        guard services.contains(Self.service) || name == Self.deviceName else { return }
        known[peripheral.identifier] = peripheral
        emit(.discovered, id: peripheral.identifier.uuidString)
    }

    func centralManager(_ central: CBCentralManager, didConnect peripheral: CBPeripheral) {
        guard peripheral == current else { return }
        peripheral.discoverServices([Self.service])
    }

    func centralManager(_ central: CBCentralManager, didFailToConnect peripheral: CBPeripheral, error: Error?) {
        fail(peripheral)
    }

    func centralManager(_ central: CBCentralManager, didDisconnectPeripheral peripheral: CBPeripheral, error: Error?) {
        fail(peripheral)
    }

    // MARK: CBPeripheralDelegate

    func peripheral(_ peripheral: CBPeripheral, didDiscoverServices error: Error?) {
        guard let service = peripheral.services?.first(where: { $0.uuid == Self.service }) else {
            fail(peripheral)
            return
        }
        peripheral.discoverCharacteristics([Self.rxUUID, Self.txUUID], for: service)
    }

    func peripheral(_ peripheral: CBPeripheral, didDiscoverCharacteristicsFor service: CBService, error: Error?) {
        rx = service.characteristics?.first { $0.uuid == Self.rxUUID }
        tx = service.characteristics?.first { $0.uuid == Self.txUUID }
        guard let tx, rx != nil else {
            fail(peripheral)
            return
        }
        peripheral.setNotifyValue(true, for: tx)
    }

    func peripheral(_ peripheral: CBPeripheral, didUpdateNotificationStateFor characteristic: CBCharacteristic, error: Error?) {
        guard characteristic.uuid == Self.txUUID else { return }
        if error == nil, characteristic.isNotifying {
            emit(.ready, id: peripheral.identifier.uuidString)
        } else {
            fail(peripheral)
        }
    }

    func peripheral(_ peripheral: CBPeripheral, didUpdateValueFor characteristic: CBCharacteristic, error: Error?) {
        guard characteristic.uuid == Self.txUUID, let value = characteristic.value, !value.isEmpty else { return }
        emit(.data, id: peripheral.identifier.uuidString, data: value)
    }
}
