import SwiftUI

@main
struct ShutUpAndTypeApp: App {
    @StateObject private var dictator = Dictator()
    @Environment(\.scenePhase) private var scenePhase

    var body: some Scene {
        WindowGroup {
            HomeView()
                .environmentObject(dictator)
                .tint(Theme.ink)
                .onOpenURL { url in
                    guard url.scheme == "shutupandtype" else { return }
                    Task { await dictator.openedFromKeyboard() }
                }
                .onChange(of: scenePhase) { _, phase in
                    if phase == .active { dictator.refreshKeyboard() }
                    if phase == .background { dictator.cameFromKeyboard = false }
                }
        }
    }
}

/// the madeat3am look (Shared/Theme.swift): warm greys that follow light and dark, flat panels, fill as the only
/// emphasis. The hues left are the states (Shared/StateTone.swift).
enum Palette {
    static let red = StateTone.red
    static let blue = StateTone.blue
    static let green = StateTone.green
    static let amber = StateTone.amber
    static let background = Theme.ground
    static let card = Theme.fill
}
