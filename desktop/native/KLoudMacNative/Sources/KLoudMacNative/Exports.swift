import AppKit
import ApplicationServices
import CoreAudio

// API C della libreria, usata dall'app .NET (KLoud.Platform.Mac/Native.cs).
// Le stringhe restituite sono allocate con malloc: vanno liberate con kl_free.

private func cString(_ value: String?) -> UnsafeMutablePointer<CChar>? {
    value.flatMap { strdup($0) }
}

private func string(_ pointer: UnsafePointer<CChar>?) -> String {
    pointer.map { String(cString: $0) } ?? ""
}

@_cdecl("kl_free")
public func kl_free(_ pointer: UnsafeMutableRawPointer?) {
    free(pointer)
}

// MARK: Inizializzazione (thread principale)

private final class Foreground {
    static let shared = Foreground()
    private let lock = NSLock()
    private var key: String?
    private var observer: NSObjectProtocol?

    func start() {
        guard observer == nil else { return }
        update(NSWorkspace.shared.frontmostApplication)
        observer = NSWorkspace.shared.notificationCenter.addObserver(
            forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: nil) { [weak self] note in
            self?.update(note.userInfo?[NSWorkspace.applicationUserInfoKey] as? NSRunningApplication)
        }
    }

    var current: String? {
        lock.lock()
        defer { lock.unlock() }
        return key
    }

    private func update(_ app: NSRunningApplication?) {
        let owner = app.flatMap { AppResolver.owner(of: $0) }
        lock.lock()
        key = owner?.key
        lock.unlock()
    }
}

/// Da chiamare sul thread principale all'avvio (osservatore dell'app in primo piano).
@_cdecl("kl_init")
public func kl_init() {
    Foreground.shared.start()
}

// MARK: Audio (thread del mixer)

@_cdecl("kl_audio_refresh")
public func kl_audio_refresh() {
    AudioEngine.shared.refresh()
}

/// target: 0 = uscita, 1 = ingresso, 2 = avvisi. 1 se disponibile.
@_cdecl("kl_audio_get")
public func kl_audio_get(_ target: Int32, _ volume: UnsafeMutablePointer<Float>, _ muted: UnsafeMutablePointer<Int32>) -> Int32 {
    let engine = AudioEngine.shared
    let state: (Float, Bool)?
    switch target {
    case 0: state = engine.output.flatMap { DeviceVolume.get($0, input: false) }.map { ($0.volume, $0.muted) }
    case 1: state = engine.input.flatMap { DeviceVolume.get($0, input: true) }.map { ($0.volume, $0.muted) }
    case 2: state = AlertVolume.shared.get()
    default: state = nil
    }
    guard let state else { return 0 }
    volume.pointee = state.0
    muted.pointee = state.1 ? 1 : 0
    return 1
}

@_cdecl("kl_audio_set_volume")
public func kl_audio_set_volume(_ target: Int32, _ volume: Float) {
    let engine = AudioEngine.shared
    switch target {
    case 0: if let d = engine.output { DeviceVolume.setVolume(d, input: false, volume) }
    case 1: if let d = engine.input { DeviceVolume.setVolume(d, input: true, volume) }
    case 2: AlertVolume.shared.setVolume(volume)
    default: break
    }
}

@_cdecl("kl_audio_set_mute")
public func kl_audio_set_mute(_ target: Int32, _ muted: Int32) {
    let engine = AudioEngine.shared
    switch target {
    case 0: if let d = engine.output { DeviceVolume.setMute(d, input: false, muted != 0) }
    case 1: if let d = engine.input { DeviceVolume.setMute(d, input: true, muted != 0) }
    case 2: AlertVolume.shared.setMute(muted != 0)
    default: break
    }
}

/// JSON: [{"name","display","path","running"}], applicazioni con un client audio.
@_cdecl("kl_audio_apps")
public func kl_audio_apps() -> UnsafeMutablePointer<CChar>? {
    cString(AudioEngine.shared.appsJSON())
}

@_cdecl("kl_app_get")
public func kl_app_get(_ name: UnsafePointer<CChar>?, _ volume: UnsafeMutablePointer<Float>,
                       _ muted: UnsafeMutablePointer<Int32>) -> Int32 {
    guard let state = AudioEngine.shared.appVolume(string(name)) else { return 0 }
    volume.pointee = state.0
    muted.pointee = state.1 ? 1 : 0
    return 1
}

@_cdecl("kl_app_set_volume")
public func kl_app_set_volume(_ name: UnsafePointer<CChar>?, _ volume: Float) {
    AudioEngine.shared.setAppVolume(string(name), volume)
}

@_cdecl("kl_app_set_mute")
public func kl_app_set_mute(_ name: UnsafePointer<CChar>?, _ muted: Int32) {
    AudioEngine.shared.setAppMute(string(name), muted != 0)
}

// MARK: Sistema

/// Chiave (eseguibile in minuscolo) dell'app in primo piano, o NULL.
@_cdecl("kl_frontmost_app")
public func kl_frontmost_app() -> UnsafeMutablePointer<CChar>? {
    cString(Foreground.shared.current)
}

/// key: 16 = Play/Pausa, 17 = traccia successiva, 18 = precedente (NX_KEYTYPE_*).
/// Serve il permesso Accessibilità.
@_cdecl("kl_media_key")
public func kl_media_key(_ key: Int32) {
    for down in [true, false] {
        let state: Int32 = down ? 0xA : 0xB
        let event = NSEvent.otherEvent(
            with: .systemDefined, location: .zero,
            modifierFlags: NSEvent.ModifierFlags(rawValue: UInt(state) << 8),
            timestamp: 0, windowNumber: 0, context: nil,
            subtype: 8, data1: Int((key << 16) | (state << 8)), data2: -1)
        event?.cgEvent?.post(tap: .cghidEventTap)
    }
}

/// 1 se l'app ha il permesso Accessibilità; con prompt != 0 macOS chiede di concederlo.
@_cdecl("kl_accessibility_trusted")
public func kl_accessibility_trusted(_ prompt: Int32) -> Int32 {
    let options = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: prompt != 0] as CFDictionary
    return AXIsProcessTrustedWithOptions(options) ? 1 : 0
}

/// Icona del file o bundle in PNG quadrato di `size` pixel. Thread principale.
@_cdecl("kl_icon_png")
public func kl_icon_png(_ path: UnsafePointer<CChar>?, _ size: Int32, _ length: UnsafeMutablePointer<Int32>) -> UnsafeMutableRawPointer? {
    length.pointee = 0
    let file = string(path)
    guard !file.isEmpty, FileManager.default.fileExists(atPath: file), size > 0 else { return nil }
    let icon = NSWorkspace.shared.icon(forFile: file)
    let pixels = Int(size)
    guard let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: pixels, pixelsHigh: pixels,
                                     bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                     colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0) else { return nil }
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    icon.draw(in: NSRect(x: 0, y: 0, width: pixels, height: pixels))
    NSGraphicsContext.restoreGraphicsState()
    guard let png = rep.representation(using: .png, properties: [:]), let buffer = malloc(png.count) else { return nil }
    png.copyBytes(to: buffer.assumingMemoryBound(to: UInt8.self), count: png.count)
    length.pointee = Int32(png.count)
    return buffer
}

/// Icona nel Dock visibile (finestra aperta) o nascosta (solo barra dei menu). Thread principale.
@_cdecl("kl_set_dock_visible")
public func kl_set_dock_visible(_ visible: Int32) {
    let app = NSApplication.shared
    _ = app.setActivationPolicy(visible != 0 ? .regular : .accessory)
    if visible != 0 { app.activate(ignoringOtherApps: true) }
}

// MARK: Bluetooth LE

@_cdecl("kl_ble_start")
public func kl_ble_start(_ callback: BleCallback?) {
    guard let callback else { return }
    BleCentral.shared.start(callback)
}

/// CBManagerState: 5 = acceso; -1 = non avviato.
@_cdecl("kl_ble_state")
public func kl_ble_state() -> Int32 {
    BleCentral.shared.state
}

@_cdecl("kl_ble_scan")
public func kl_ble_scan(_ on: Int32) {
    BleCentral.shared.scan(on != 0)
}

@_cdecl("kl_ble_connect")
public func kl_ble_connect(_ id: UnsafePointer<CChar>?) {
    BleCentral.shared.connect(string(id))
}

@_cdecl("kl_ble_disconnect")
public func kl_ble_disconnect() {
    BleCentral.shared.disconnect()
}

@_cdecl("kl_ble_write")
public func kl_ble_write(_ data: UnsafePointer<UInt8>?, _ length: Int32) {
    guard let data, length > 0 else { return }
    BleCentral.shared.write(Data(bytes: data, count: Int(length)))
}

// MARK: Display

/// Numero di display attivi. Con lo schermo spento (es. avvio al login a coperchio chiuso)
/// è 0 e il render timer di Avalonia non può partire: l'app attende prima di avviare la UI.
@_cdecl("kl_active_display_count")
public func kl_active_display_count() -> Int32 {
    var count: UInt32 = 0
    return CGGetActiveDisplayList(0, nil, &count) == .success ? Int32(count) : 0
}
