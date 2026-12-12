// Genera K-Loud.iconset (da convertire con iconutil) disegnando il logo di
// docs/assets/logo.svg: quattro cursori di un mixer su fondo scuro arrotondato.
// Uso: swift make-icon.swift <cartella.iconset>
import AppKit

let out = URL(fileURLWithPath: CommandLine.arguments.count > 1 ? CommandLine.arguments[1] : "K-Loud.iconset")
try FileManager.default.createDirectory(at: out, withIntermediateDirectories: true)

func render(_ pixels: Int) -> Data {
    let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: pixels, pixelsHigh: pixels, bitsPerSample: 8,
                               samplesPerPixel: 4, hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB,
                               bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = NSGraphicsContext(bitmapImageRep: rep)
    let size = CGFloat(pixels)
    // Margine come le icone di macOS: il logo (32×32) occupa l'80% centrale.
    let inset = size * 0.1
    let unit = (size - 2 * inset) / 32
    func r(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat) -> NSRect {
        // Coordinate SVG (origine in alto) → AppKit (origine in basso).
        NSRect(x: inset + x * unit, y: size - inset - (y + h) * unit, width: w * unit, height: h * unit)
    }

    NSColor(srgbRed: 0x16 / 255, green: 0x16 / 255, blue: 0x16 / 255, alpha: 1).setFill()
    NSBezierPath(roundedRect: r(0, 0, 32, 32), xRadius: 7 * unit, yRadius: 7 * unit).fill()

    NSColor(srgbRed: 0x5A / 255, green: 0x5A / 255, blue: 0x5A / 255, alpha: 1).setStroke()
    for x in [7.0, 13, 19, 25] {
        let line = NSBezierPath()
        line.move(to: NSPoint(x: inset + x * unit, y: size - inset - 6 * unit))
        line.line(to: NSPoint(x: inset + x * unit, y: size - inset - 26 * unit))
        line.lineWidth = 2 * unit
        line.lineCapStyle = .round
        line.stroke()
    }

    NSColor(srgbRed: 1, green: 0x6B / 255, blue: 0, alpha: 1).setFill()
    for (x, y) in [(5.0, 18.0), (11, 9), (17, 14), (23, 6)] {
        NSBezierPath(roundedRect: r(x, y, 5, 4), xRadius: unit, yRadius: unit).fill()
    }
    NSGraphicsContext.restoreGraphicsState()
    return rep.representation(using: .png, properties: [:])!
}

for base in [16, 32, 128, 256, 512] {
    try render(base).write(to: out.appendingPathComponent("icon_\(base)x\(base).png"))
    try render(base * 2).write(to: out.appendingPathComponent("icon_\(base)x\(base)@2x.png"))
}
