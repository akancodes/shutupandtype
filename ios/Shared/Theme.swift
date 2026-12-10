// The theme's colours for SwiftUI (shutupandtype's iPhone app and keyboard, shutupandtype for Mac, any native Apple screen).
// The same hex values as the window page's tokens (src/ShutUpAndType/ui/index.html): change both together.
//
// Each colour follows the system's light/dark appearance. Type: the system font (SF Pro) unless the app bundles Geist;
// numbers in .monospacedDigit(). Colour only where it carries meaning (a recording, a state): keep the app's own hue
// for that, nothing decorative.

import SwiftUI
#if canImport(UIKit)
import UIKit
#elseif canImport(AppKit)
import AppKit
#endif

public enum Theme {
    public static let ground = pair(0xECEAE7, 0x191918)
    public static let screen = pair(0xF7F6F4, 0x20201F)
    public static let ink = pair(0x2B2A28, 0xD8D6D2)
    public static let ink2 = pair(0x5F5D59, 0xA19F9A)
    public static let ink3 = pair(0x8F8C87, 0x76736F)
    public static let rule = pair(0xDDDAD5, 0x33322F)
    public static let fill = pair(0xE6E4E0, 0x2A2927)
    public static let solid = pair(0x3A3936, 0xCFCCC7)
    public static let onSolid = pair(0xF4F3F0, 0x20201F)

    public static let radiusPanel: CGFloat = 16
    public static let radiusButton: CGFloat = 14
    public static let radiusSmall: CGFloat = 11

    private static func pair(_ light: UInt32, _ dark: UInt32) -> Color {
        #if canImport(UIKit)
        return Color(UIColor { $0.userInterfaceStyle == .dark ? rgb(dark) : rgb(light) })
        #elseif canImport(AppKit)
        return Color(NSColor(name: nil) { $0.bestMatch(from: [.darkAqua, .vibrantDark]) != nil ? rgb(dark) : rgb(light) })
        #endif
    }

    #if canImport(UIKit)
    private static func rgb(_ v: UInt32) -> UIColor {
        UIColor(red: CGFloat((v >> 16) & 0xFF) / 255, green: CGFloat((v >> 8) & 0xFF) / 255, blue: CGFloat(v & 0xFF) / 255, alpha: 1)
    }
    #elseif canImport(AppKit)
    private static func rgb(_ v: UInt32) -> NSColor {
        NSColor(srgbRed: CGFloat((v >> 16) & 0xFF) / 255, green: CGFloat((v >> 8) & 0xFF) / 255, blue: CGFloat(v & 0xFF) / 255, alpha: 1)
    }
    #endif
}
