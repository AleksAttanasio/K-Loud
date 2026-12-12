// swift-tools-version:5.9
// Libreria nativa dell'app K-Loud per macOS: audio (Core Audio, process tap),
// Bluetooth LE (CoreBluetooth) e integrazione con il sistema (AppKit).
// Espone una API C (@_cdecl) usata dall'app .NET tramite P/Invoke.
import PackageDescription

let package = Package(
    name: "KLoudMacNative",
    platforms: [.macOS("14.2")],
    products: [
        .library(name: "KLoudMacNative", type: .dynamic, targets: ["KLoudMacNative"]),
    ],
    targets: [
        .target(
            name: "KLoudMacNative",
            linkerSettings: [
                .linkedFramework("AppKit"),
                .linkedFramework("CoreAudio"),
                .linkedFramework("CoreBluetooth"),
                .linkedFramework("ApplicationServices"),
            ]
        ),
    ],
    swiftLanguageVersions: [.v5]
)
