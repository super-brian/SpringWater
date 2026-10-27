import AppKit
import SwiftUI

enum Theme {
    static let paneColors: [Color] = [
        Color(hex: 0xF3FDEE),
        Color(hex: 0xEAFBFD),
        Color(hex: 0xFDF1E1),
        Color(hex: 0xFEEFFC),
    ]
    static let currentFill = Color(hex: 0xFFEFB0)
    static let currentBorder = Color(hex: 0xC48A00)
    static let selectFill = Color(hex: 0xD6E4F0)
    static let selectBorder = Color(hex: 0x2F5496)
    static let groupFill = Color(hex: 0xE8D2F6)
    static let groupBorder = Color(hex: 0x7A3A96)
    static let heading = Color(hex: 0x1E4678)
    static let verseNumber = Color(hex: 0x1A3A8A)
    static let paper = Color(hex: 0xF7F6E4)
    static let location = Color(hex: 0x3E3A32)
    static let termColors: [Color] = [
        Color(hex: 0xB22222),
        Color(hex: 0x1E90FF),
        Color(hex: 0x9932CC),
    ]
    static let nsPaper = NSColor(srgbRed: 247.0 / 255, green: 246.0 / 255, blue: 228.0 / 255, alpha: 1)
    static let nsHeading = NSColor(srgbRed: 30.0 / 255, green: 70.0 / 255, blue: 120.0 / 255, alpha: 1)
    static let nsNumber = NSColor(srgbRed: 26.0 / 255, green: 58.0 / 255, blue: 138.0 / 255, alpha: 1)

    static func resolvedFontName(_ requested: String) -> String {
        let mapped: String
        switch requested {
        case "Gulim":
            mapped = "AppleGothic"
        case "Batang":
            mapped = "AppleMyungjo"
        case "Malgun Gothic":
            mapped = "Apple SD Gothic Neo"
        default:
            mapped = requested.isEmpty ? "Apple SD Gothic Neo" : requested
        }
        if NSFont(name: mapped, size: 12) != nil {
            return mapped
        }
        if NSFont(name: requested, size: 12) != nil {
            return requested
        }
        return "Apple SD Gothic Neo"
    }

    static func font(_ requested: String, size: Double) -> Font {
        .custom(resolvedFontName(requested), size: CGFloat(size))
    }

    static func nsFont(_ requested: String, size: Double, weight: NSFont.Weight = .regular) -> NSFont {
        let base = NSFont(name: resolvedFontName(requested), size: CGFloat(size)) ?? NSFont.systemFont(ofSize: CGFloat(size))
        return NSFontManager.shared.convert(base, toHaveTrait: weight == .bold || weight == .semibold ? .boldFontMask : .unboldFontMask)
    }
}

extension Color {
    init(hex: UInt32) {
        let red = Double((hex >> 16) & 0xFF) / 255
        let green = Double((hex >> 8) & 0xFF) / 255
        let blue = Double(hex & 0xFF) / 255
        self.init(red: red, green: green, blue: blue)
    }
}

struct WrapLayout: Layout {
    var spacing: CGFloat = 8

    func sizeThatFits(proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) -> CGSize {
        let maxWidth = proposal.width ?? 800
        var x: CGFloat = 0
        var y: CGFloat = 0
        var rowHeight: CGFloat = 0
        for subview in subviews {
            let size = subview.sizeThatFits(.unspecified)
            if x > 0, x + size.width > maxWidth {
                x = 0
                y += rowHeight + spacing
                rowHeight = 0
            }
            rowHeight = max(rowHeight, size.height)
            x += size.width + spacing
        }
        return CGSize(width: maxWidth, height: y + rowHeight)
    }

    func placeSubviews(in bounds: CGRect, proposal: ProposedViewSize, subviews: Subviews, cache: inout ()) {
        var x = bounds.minX
        var y = bounds.minY
        var rowHeight: CGFloat = 0
        for subview in subviews {
            let size = subview.sizeThatFits(.unspecified)
            if x > bounds.minX, x + size.width > bounds.maxX {
                x = bounds.minX
                y += rowHeight + spacing
                rowHeight = 0
            }
            subview.place(at: CGPoint(x: x, y: y), proposal: ProposedViewSize(width: size.width, height: size.height))
            rowHeight = max(rowHeight, size.height)
            x += size.width + spacing
        }
    }
}
