import CoreAudio
import Foundation

/// Volume di un'applicazione tramite i process tap di Core Audio (macOS 14.2+).
///
/// Il tap cattura l'audio dei processi dell'app e lo silenzia all'origine
/// (`mutedWhenTapped`); un aggregate device privato (uscita predefinita + tap)
/// lo riproduce sull'uscita moltiplicato per il guadagno. Tap e aggregate sono
/// privati del processo K-Loud: se l'app termina, macOS li rimuove e l'audio
/// torna normale.
final class ProcessTap {
    let objects: [AudioObjectID]
    let outputDevice: AudioObjectID

    private var tapID = AudioObjectID(kAudioObjectUnknown)
    private var aggregateID = AudioObjectID(kAudioObjectUnknown)
    private var procID: AudioDeviceIOProcID?
    private let queue = DispatchQueue(label: "k-loud.tap", qos: .userInteractive)

    /// Letti dal thread audio: valori Float allineati, una lettura parziale non è possibile.
    private let target = UnsafeMutablePointer<Float>.allocate(capacity: 1)
    private let current = UnsafeMutablePointer<Float>.allocate(capacity: 1)

    init?(name: String, objects: [AudioObjectID], outputDevice: AudioObjectID, gain: Float) {
        self.objects = objects
        self.outputDevice = outputDevice
        target.pointee = gain
        current.pointee = gain

        guard let outputUID = CA.readString(outputDevice, CA.address(kAudioDevicePropertyDeviceUID)) else {
            release()
            return nil
        }

        let description = CATapDescription(stereoMixdownOfProcesses: objects)
        description.uuid = UUID()
        description.name = "K-Loud \(name)"
        description.isPrivate = true
        description.muteBehavior = .mutedWhenTapped

        var tap = AudioObjectID(kAudioObjectUnknown)
        var status = AudioHardwareCreateProcessTap(description, &tap)
        guard status == noErr else {
            NSLog("K-Loud: process tap per %@ non creato (%d): permesso di registrazione audio negato?", name, status)
            release()
            return nil
        }
        tapID = tap

        let aggregate: [String: Any] = [
            kAudioAggregateDeviceNameKey: "K-Loud \(name)",
            kAudioAggregateDeviceUIDKey: "k-loud-\(UUID().uuidString)",
            kAudioAggregateDeviceMainSubDeviceKey: outputUID,
            kAudioAggregateDeviceIsPrivateKey: true,
            kAudioAggregateDeviceIsStackedKey: false,
            kAudioAggregateDeviceTapAutoStartKey: true,
            kAudioAggregateDeviceSubDeviceListKey: [[kAudioSubDeviceUIDKey: outputUID]],
            kAudioAggregateDeviceTapListKey: [[
                kAudioSubTapDriftCompensationKey: true,
                kAudioSubTapUIDKey: description.uuid.uuidString,
            ]],
        ]
        var aggregateDevice = AudioObjectID(kAudioObjectUnknown)
        status = AudioHardwareCreateAggregateDevice(aggregate as CFDictionary, &aggregateDevice)
        guard status == noErr else {
            NSLog("K-Loud: aggregate device per %@ non creato (%d)", name, status)
            release()
            return nil
        }
        aggregateID = aggregateDevice

        // Se l'uscita ha anche ingressi (es. cuffie con microfono) i loro canali
        // precedono quelli del tap nell'input dell'aggregate: vanno saltati.
        let skip = ProcessTap.inputChannelCount(outputDevice)
        let target = self.target
        let current = self.current
        var proc: AudioDeviceIOProcID?
        status = AudioDeviceCreateIOProcIDWithBlock(&proc, aggregateDevice, queue) { _, input, _, output, _ in
            ProcessTap.render(input: input, output: output, skip: skip, target: target, current: current)
        }
        guard status == noErr, let proc else {
            release()
            return nil
        }
        procID = proc

        status = AudioDeviceStart(aggregateDevice, proc)
        guard status == noErr else {
            NSLog("K-Loud: avvio del tap per %@ fallito (%d)", name, status)
            release()
            return nil
        }
    }

    deinit {
        release()
        target.deallocate()
        current.deallocate()
    }

    func setGain(_ gain: Float) {
        target.pointee = min(max(gain, 0), 1)
    }

    private static func inputChannelCount(_ device: AudioObjectID) -> Int {
        var address = CA.address(kAudioDevicePropertyStreamConfiguration, kAudioDevicePropertyScopeInput)
        var size: UInt32 = 0
        guard AudioObjectGetPropertyDataSize(device, &address, 0, nil, &size) == noErr, size > 0 else { return 0 }
        let raw = UnsafeMutableRawPointer.allocate(byteCount: Int(size), alignment: MemoryLayout<AudioBufferList>.alignment)
        defer { raw.deallocate() }
        guard AudioObjectGetPropertyData(device, &address, 0, nil, &size, raw) == noErr else { return 0 }
        let list = UnsafeMutableAudioBufferListPointer(raw.assumingMemoryBound(to: AudioBufferList.self))
        return list.reduce(0) { $0 + Int($1.mNumberChannels) }
    }

    private func release() {
        if aggregateID != kAudioObjectUnknown, let procID {
            AudioDeviceStop(aggregateID, procID)
            AudioDeviceDestroyIOProcID(aggregateID, procID)
        }
        procID = nil
        if aggregateID != kAudioObjectUnknown {
            AudioHardwareDestroyAggregateDevice(aggregateID)
            aggregateID = AudioObjectID(kAudioObjectUnknown)
        }
        if tapID != kAudioObjectUnknown {
            AudioHardwareDestroyProcessTap(tapID)
            tapID = AudioObjectID(kAudioObjectUnknown)
        }
    }

    /// Thread audio in tempo reale: niente allocazioni né lock.
    /// Copia i canali del tap (input) su quelli dell'uscita con una rampa di guadagno.
    private static func render(input: UnsafePointer<AudioBufferList>,
                               output: UnsafeMutablePointer<AudioBufferList>,
                               skip: Int,
                               target: UnsafeMutablePointer<Float>,
                               current: UnsafeMutablePointer<Float>) {
        let inList = UnsafeMutableAudioBufferListPointer(UnsafeMutablePointer(mutating: input))
        let outList = UnsafeMutableAudioBufferListPointer(output)

        var totalChannels = 0
        for buffer in inList where buffer.mData != nil { totalChannels += Int(buffer.mNumberChannels) }
        let inChannels = totalChannels - skip

        let goal = target.pointee
        let start = current.pointee
        var outChannelBase = 0

        for outBuffer in outList {
            guard let outData = outBuffer.mData?.assumingMemoryBound(to: Float.self) else { continue }
            let outCh = max(Int(outBuffer.mNumberChannels), 1)
            let frames = Int(outBuffer.mDataByteSize) / (MemoryLayout<Float>.size * outCh)

            if inChannels <= 0 || frames == 0 {
                memset(outBuffer.mData, 0, Int(outBuffer.mDataByteSize))
                outChannelBase += outCh
                continue
            }

            let step = frames > 0 ? (goal - start) / Float(frames) : 0
            for c in 0..<outCh {
                // Canale d'ingresso corrispondente (il tap è stereo: L, R).
                var wanted = skip + (outChannelBase + c) % inChannels
                var source: UnsafeMutablePointer<Float>?
                var sourceChannels = 1
                var sourceFrames = 0
                for inBuffer in inList {
                    guard let data = inBuffer.mData else { continue }
                    let n = Int(inBuffer.mNumberChannels)
                    if wanted < n {
                        source = data.assumingMemoryBound(to: Float.self) + wanted
                        sourceChannels = n
                        sourceFrames = Int(inBuffer.mDataByteSize) / (MemoryLayout<Float>.size * max(n, 1))
                        break
                    }
                    wanted -= n
                }

                var gain = start
                for f in 0..<frames {
                    gain += step
                    let sample: Float = (source != nil && f < sourceFrames) ? source![f * sourceChannels] : 0
                    outData[f * outCh + c] = sample * gain
                }
            }
            outChannelBase += outCh
        }
        current.pointee = goal
    }
}
