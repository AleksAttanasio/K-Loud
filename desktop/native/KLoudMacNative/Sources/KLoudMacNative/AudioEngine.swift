import AppKit
import CoreAudio

/// Stato audio del sistema visto dall'app: dispositivi predefiniti, applicazioni con
/// audio (raggruppate per app proprietaria) e volume per-app tramite process tap.
/// Usata sempre dallo stesso thread (il thread del mixer dell'app .NET).
final class AudioEngine {
    static let shared = AudioEngine()

    struct AppGroup {
        let owner: AppOwner
        var objects: [AudioObjectID]
        var running: Bool
    }

    private struct AppVolume {
        var gain: Float = 1
        var muted = false
        var needsTap: Bool { muted || gain < 0.999 }
        var effective: Float { muted ? 0 : gain }
    }

    private(set) var output: AudioObjectID?
    private(set) var input: AudioObjectID?
    private(set) var apps: [String: AppGroup] = [:]

    private var owners: [pid_t: AppOwner?] = [:]
    private var volumes: [String: AppVolume] = [:]
    private var taps: [String: ProcessTap] = [:]
    /// Ultimo tentativo fallito (es. permesso negato): non si riprova a ogni tick.
    private var failures: [String: Date] = [:]

    func refresh() {
        output = CA.defaultDevice(input: false)
        input = CA.defaultDevice(input: true)
        scanProcesses()
        syncTaps()
    }

    // MARK: Applicazioni

    func appVolume(_ key: String) -> (Float, Bool)? {
        guard apps[key] != nil else { return nil }
        let v = volumes[key] ?? AppVolume()
        return (v.gain, v.muted)
    }

    func setAppVolume(_ key: String, _ gain: Float) {
        var v = volumes[key] ?? AppVolume()
        v.gain = min(max(gain, 0), 1)
        volumes[key] = v
        syncTap(key)
    }

    func setAppMute(_ key: String, _ muted: Bool) {
        var v = volumes[key] ?? AppVolume()
        v.muted = muted
        volumes[key] = v
        syncTap(key)
    }

    private func scanProcesses() {
        let system = AudioObjectID(kAudioObjectSystemObject)
        let objects = CA.readArray(system, CA.address(kAudioHardwarePropertyProcessObjectList), AudioObjectID(0))

        var groups: [String: AppGroup] = [:]
        var seen = Set<pid_t>()
        for object in objects {
            guard let pid = CA.read(object, CA.address(kAudioProcessPropertyPID), pid_t(-1)), pid > 0 else { continue }
            seen.insert(pid)
            let owner: AppOwner?
            if let cached = owners[pid] {
                owner = cached
            } else {
                owner = AppResolver.owner(of: pid)
                owners[pid] = owner
            }
            guard let owner else { continue }
            let running = (CA.read(object, CA.address(kAudioProcessPropertyIsRunningOutput), UInt32(0)) ?? 0) != 0
            if var group = groups[owner.key] {
                group.objects.append(object)
                group.running = group.running || running
                groups[owner.key] = group
            } else {
                groups[owner.key] = AppGroup(owner: owner, objects: [object], running: running)
            }
        }
        // I PID terminati possono essere riutilizzati da altri processi.
        owners = owners.filter { seen.contains($0.key) }
        for key in groups.keys { groups[key]!.objects.sort() }
        apps = groups
    }

    // MARK: Process tap

    private func syncTaps() {
        for key in Set(taps.keys).union(volumes.keys) { syncTap(key) }
    }

    private func syncTap(_ key: String) {
        let volume = volumes[key] ?? AppVolume()
        guard volume.needsTap, let group = apps[key], let output else {
            taps[key] = nil
            return
        }
        if let tap = taps[key], tap.objects == group.objects, tap.outputDevice == output {
            tap.setGain(volume.effective)
            return
        }
        if let failed = failures[key], Date().timeIntervalSince(failed) < 5 { return }
        // Processi dell'app cambiati o nuova uscita predefinita: si ricrea il tap.
        taps[key] = nil
        let tap = ProcessTap(name: group.owner.displayName, objects: group.objects,
                             outputDevice: output, gain: volume.effective)
        taps[key] = tap
        failures[key] = tap == nil ? Date() : nil
    }

    // MARK: Elenco per l'app

    func appsJSON() -> String {
        let items: [[String: Any]] = apps.values.map {
            [
                "name": $0.owner.key,
                "display": $0.owner.displayName,
                "path": $0.owner.bundlePath,
                "running": $0.running,
            ]
        }
        guard let data = try? JSONSerialization.data(withJSONObject: items),
              let json = String(data: data, encoding: .utf8) else { return "[]" }
        return json
    }
}

/// Volume degli avvisi ("suoni di sistema"). macOS non ha un mute dedicato:
/// il mute porta il volume a 0 e ricorda quello precedente.
final class AlertVolume {
    static let shared = AlertVolume()

    private var muted = false
    private var saved: Float = 1
    private var cached: Float?
    private var cachedAt = Date.distantPast

    func get() -> (Float, Bool) {
        muted ? (saved, true) : (read(), false)
    }

    func setVolume(_ volume: Float) {
        let v = min(max(volume, 0), 1)
        if muted {
            saved = v
        } else {
            apply(v)
        }
    }

    func setMute(_ mute: Bool) {
        guard mute != muted else { return }
        if mute {
            saved = read()
            muted = true
            apply(0)
        } else {
            muted = false
            apply(saved)
        }
    }

    private func read() -> Float {
        // Valore appena impostato da noi: le preferenze potrebbero non essere ancora aggiornate.
        if let cached, Date().timeIntervalSince(cachedAt) < 2 { return cached }
        CFPreferencesAppSynchronize(kCFPreferencesAnyApplication)
        let value = CFPreferencesCopyAppValue("com.apple.sound.beep.volume" as CFString, kCFPreferencesAnyApplication)
        let volume = (value as? NSNumber)?.floatValue ?? 1
        cached = volume
        cachedAt = Date()
        return volume
    }

    private func apply(_ volume: Float) {
        let percent = Int((volume * 100).rounded())
        var error: NSDictionary?
        NSAppleScript(source: "set volume alert volume \(percent)")?.executeAndReturnError(&error)
        if let error { NSLog("K-Loud: volume avvisi non impostato: %@", error) }
        cached = volume
        cachedAt = Date()
    }
}
