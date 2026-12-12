import CoreAudio
import Foundation

/// Accesso tipizzato alle proprietà degli oggetti Core Audio.
enum CA {
    static func address(_ selector: AudioObjectPropertySelector,
                        _ scope: AudioObjectPropertyScope = kAudioObjectPropertyScopeGlobal,
                        _ element: AudioObjectPropertyElement = kAudioObjectPropertyElementMain) -> AudioObjectPropertyAddress {
        AudioObjectPropertyAddress(mSelector: selector, mScope: scope, mElement: element)
    }

    static func has(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress) -> Bool {
        var a = address
        return AudioObjectHasProperty(id, &a)
    }

    static func isSettable(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress) -> Bool {
        var a = address
        var settable: DarwinBoolean = false
        guard AudioObjectHasProperty(id, &a),
              AudioObjectIsPropertySettable(id, &a, &settable) == noErr else { return false }
        return settable.boolValue
    }

    static func read<T>(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress, _ initial: T) -> T? {
        var a = address
        guard AudioObjectHasProperty(id, &a) else { return nil }
        var value = initial
        var size = UInt32(MemoryLayout<T>.size)
        let status = withUnsafeMutablePointer(to: &value) {
            AudioObjectGetPropertyData(id, &a, 0, nil, &size, $0)
        }
        return status == noErr ? value : nil
    }

    @discardableResult
    static func write<T>(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress, _ value: T) -> Bool {
        var a = address
        var v = value
        let size = UInt32(MemoryLayout<T>.size)
        let status = withUnsafePointer(to: &v) {
            AudioObjectSetPropertyData(id, &a, 0, nil, size, $0)
        }
        return status == noErr
    }

    static func readArray<T>(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress, _ zero: T) -> [T] {
        var a = address
        var size: UInt32 = 0
        guard AudioObjectHasProperty(id, &a),
              AudioObjectGetPropertyDataSize(id, &a, 0, nil, &size) == noErr, size > 0 else { return [] }
        var items = [T](repeating: zero, count: Int(size) / MemoryLayout<T>.stride)
        let status = items.withUnsafeMutableBytes {
            AudioObjectGetPropertyData(id, &a, 0, nil, &size, $0.baseAddress!)
        }
        guard status == noErr else { return [] }
        return Array(items.prefix(Int(size) / MemoryLayout<T>.stride))
    }

    static func readString(_ id: AudioObjectID, _ address: AudioObjectPropertyAddress) -> String? {
        var a = address
        guard AudioObjectHasProperty(id, &a) else { return nil }
        var ref: Unmanaged<CFString>?
        var size = UInt32(MemoryLayout<Unmanaged<CFString>?>.size)
        let status = withUnsafeMutablePointer(to: &ref) {
            AudioObjectGetPropertyData(id, &a, 0, nil, &size, $0)
        }
        guard status == noErr, let ref else { return nil }
        return ref.takeRetainedValue() as String
    }

    static func defaultDevice(input: Bool) -> AudioObjectID? {
        let selector = input ? kAudioHardwarePropertyDefaultInputDevice : kAudioHardwarePropertyDefaultOutputDevice
        let id = read(AudioObjectID(kAudioObjectSystemObject), address(selector), AudioObjectID(kAudioObjectUnknown))
        guard let id, id != kAudioObjectUnknown else { return nil }
        return id
    }
}

/// Volume e mute di un dispositivo: elemento principale se esiste, altrimenti i canali 1 e 2.
enum DeviceVolume {
    private static func scope(_ input: Bool) -> AudioObjectPropertyScope {
        input ? kAudioDevicePropertyScopeInput : kAudioDevicePropertyScopeOutput
    }

    private static func volumeElements(_ device: AudioObjectID, _ input: Bool) -> [AudioObjectPropertyElement] {
        let main = CA.address(kAudioDevicePropertyVolumeScalar, scope(input), kAudioObjectPropertyElementMain)
        if CA.has(device, main) { return [kAudioObjectPropertyElementMain] }
        return [1, 2].filter { CA.has(device, CA.address(kAudioDevicePropertyVolumeScalar, scope(input), $0)) }
    }

    private static func muteElements(_ device: AudioObjectID, _ input: Bool) -> [AudioObjectPropertyElement] {
        let main = CA.address(kAudioDevicePropertyMute, scope(input), kAudioObjectPropertyElementMain)
        if CA.has(device, main) { return [kAudioObjectPropertyElementMain] }
        return [1, 2].filter { CA.has(device, CA.address(kAudioDevicePropertyMute, scope(input), $0)) }
    }

    /// nil se il dispositivo non ha un controllo del volume (es. uscita digitale).
    static func get(_ device: AudioObjectID, input: Bool) -> (volume: Float, muted: Bool)? {
        let values = volumeElements(device, input).compactMap {
            CA.read(device, CA.address(kAudioDevicePropertyVolumeScalar, scope(input), $0), Float32(0))
        }
        guard !values.isEmpty else { return nil }
        let volume = values.reduce(0, +) / Float(values.count)
        let muted = muteElements(device, input).first.flatMap {
            CA.read(device, CA.address(kAudioDevicePropertyMute, scope(input), $0), UInt32(0))
        } ?? 0
        return (volume, muted != 0)
    }

    static func setVolume(_ device: AudioObjectID, input: Bool, _ volume: Float) {
        let v = Float32(min(max(volume, 0), 1))
        for element in volumeElements(device, input) {
            CA.write(device, CA.address(kAudioDevicePropertyVolumeScalar, scope(input), element), v)
        }
    }

    static func setMute(_ device: AudioObjectID, input: Bool, _ muted: Bool) {
        for element in muteElements(device, input) {
            CA.write(device, CA.address(kAudioDevicePropertyMute, scope(input), element), UInt32(muted ? 1 : 0))
        }
    }
}
