import AppKit
import Darwin

/// Applicazione a cui appartiene un processo audio. Il nome processo usato in
/// configurazione è l'eseguibile del bundle .app in minuscolo ("Spotify" → "spotify"),
/// equivalente al nome processo senza ".exe" della versione Windows.
struct AppOwner: Equatable {
    let key: String
    let displayName: String
    let bundlePath: String
}

enum AppResolver {
    private typealias ResponsibleFn = @convention(c) (pid_t) -> pid_t

    /// API privata ma stabile di libsystem: il processo "responsabile" (es. Safari per
    /// il processo GPU di WebKit, Chrome per i suoi helper). Assente → nil.
    private static let responsible: ResponsibleFn? = {
        guard let sym = dlsym(UnsafeMutableRawPointer(bitPattern: -2), "responsibility_get_pid_responsible_for_pid") else {
            return nil
        }
        return unsafeBitCast(sym, to: ResponsibleFn.self)
    }()

    private static let ownBundlePath = Bundle.main.bundlePath

    static func owner(of pid: pid_t) -> AppOwner? {
        var candidates: [pid_t] = []
        if let responsible, case let r = responsible(pid), r > 0, r != pid { candidates.append(r) }
        candidates.append(pid)

        for p in candidates {
            if p == getpid() { return nil }
            if let app = NSRunningApplication(processIdentifier: p), let url = app.bundleURL,
               url.pathExtension == "app", let owner = owner(bundlePath: url.path, localizedName: app.localizedName) {
                return owner
            }
            if let path = executablePath(p), let bundle = outermostApp(path),
               let owner = owner(bundlePath: bundle, localizedName: nil) {
                return owner
            }
        }
        return nil
    }

    /// Applicazione in primo piano, con la stessa chiave dei processi audio.
    static func owner(of app: NSRunningApplication) -> AppOwner? {
        guard let url = app.bundleURL, url.pathExtension == "app" else {
            guard let name = app.executableURL?.lastPathComponent ?? app.localizedName else { return nil }
            return AppOwner(key: name.lowercased(), displayName: app.localizedName ?? name, bundlePath: "")
        }
        return owner(bundlePath: url.path, localizedName: app.localizedName)
    }

    static func owner(bundlePath: String, localizedName: String?) -> AppOwner? {
        // Servizi di sistema con audio (Centro di Controllo, PowerChime...): non sono app da controllare.
        if bundlePath == ownBundlePath || bundlePath.hasPrefix("/System/Library/") { return nil }
        let bundle = Bundle(path: bundlePath)
        let executable = bundle?.object(forInfoDictionaryKey: "CFBundleExecutable") as? String
            ?? (bundlePath as NSString).lastPathComponent.replacingOccurrences(of: ".app", with: "")
        let display = localizedName
            ?? bundle?.object(forInfoDictionaryKey: "CFBundleDisplayName") as? String
            ?? bundle?.object(forInfoDictionaryKey: "CFBundleName") as? String
            ?? executable
        return AppOwner(key: executable.lowercased(), displayName: display, bundlePath: bundlePath)
    }

    static func executablePath(_ pid: pid_t) -> String? {
        var buffer = [CChar](repeating: 0, count: Int(MAXPATHLEN) * 4)
        let length = proc_pidpath(pid, &buffer, UInt32(buffer.count))
        return length > 0 ? String(cString: buffer) : nil
    }

    /// "/Applications/Google Chrome.app/Contents/Frameworks/.../Helper.app/..." → "/Applications/Google Chrome.app".
    static func outermostApp(_ path: String) -> String? {
        let parts = path.split(separator: "/", omittingEmptySubsequences: false)
        guard let index = parts.firstIndex(where: { $0.hasSuffix(".app") }) else { return nil }
        return parts[...index].joined(separator: "/")
    }
}
