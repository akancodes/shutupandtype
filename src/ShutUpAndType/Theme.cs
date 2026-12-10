// The theme's colours for native Windows drawing (shutupandtype's overlay pill and tray; anything not drawn in a web page).
// The same hex values as the window page's tokens (src/ShutUpAndType/ui/index.html): change both together.
//
// Pick the dark set when Windows apps are in dark mode (HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\
// Personalize AppsUseLightTheme = 0). Type: Segoe UI Variable unless Geist is bundled. Colour only where it carries
// meaning (a recording, a state): keep the app's own hue for that, nothing decorative.

using System.Drawing;

namespace ShutUpAndType.Look;

public sealed record ThemePalette(
    Color Ground, Color Screen, Color Ink, Color Ink2, Color Ink3, Color Rule, Color Fill, Color Solid, Color OnSolid);

public static class ThemeColors
{
    public static readonly ThemePalette Light = new(
        Ground: Hex(0xECEAE7), Screen: Hex(0xF7F6F4), Ink: Hex(0x2B2A28), Ink2: Hex(0x5F5D59), Ink3: Hex(0x8F8C87),
        Rule: Hex(0xDDDAD5), Fill: Hex(0xE6E4E0), Solid: Hex(0x3A3936), OnSolid: Hex(0xF4F3F0));

    public static readonly ThemePalette Dark = new(
        Ground: Hex(0x191918), Screen: Hex(0x20201F), Ink: Hex(0xD8D6D2), Ink2: Hex(0xA19F9A), Ink3: Hex(0x76736F),
        Rule: Hex(0x33322F), Fill: Hex(0x2A2927), Solid: Hex(0xCFCCC7), OnSolid: Hex(0x20201F));

    public static ThemePalette For(bool dark) => dark ? Dark : Light;

    private static Color Hex(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
}
