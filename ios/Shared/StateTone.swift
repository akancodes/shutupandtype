import SwiftUI
import UIKit

/// shutupandtype's state colours beside the theme's greys (Theme.swift): the only hues left, because they mean something.
/// The same values as the window page (src/ShutUpAndType/ui/index.html, --live/--free/--work/--warn/--ok), softened to sit on
/// warm greys; each follows light and dark.
enum StateTone {
    /// Listening / recording.
    static let red = pair(0xC4524E, 0xD9746D)
    /// Writing it down.
    static let blue = pair(0x5274AD, 0x829FD2)
    /// Needs a look.
    static let amber = pair(0xAD8A2F, 0xCDAE60)
    /// The microphone is on, a step is done.
    static let green = pair(0x5A8C66, 0x84B38F)
    /// Text and marks drawn on a state colour.
    static let onState = pair(0xF7F6F4, 0x20201F)

    static func uiPair(_ light: UInt32, _ dark: UInt32) -> UIColor {
        UIColor { $0.userInterfaceStyle == .dark ? rgb(dark) : rgb(light) }
    }

    private static func pair(_ light: UInt32, _ dark: UInt32) -> Color { Color(uiPair(light, dark)) }

    static func rgb(_ v: UInt32) -> UIColor {
        UIColor(red: CGFloat((v >> 16) & 0xFF) / 255, green: CGFloat((v >> 8) & 0xFF) / 255, blue: CGFloat(v & 0xFF) / 255, alpha: 1)
    }
}
