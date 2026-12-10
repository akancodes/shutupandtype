// swift-tools-version:5.9
import PackageDescription

var targets: [Target] = [
    // Plain Foundation: the hotkey logic, settings, API client, WAV, history and stats. Tested on any OS.
    .target(name: "ShutUpAndTypeCore"),
    .testTarget(name: "ShutUpAndTypeCoreTests", dependencies: ["ShutUpAndTypeCore"]),
]

#if os(macOS)
// The menu-bar app around the core: AppKit, CoreGraphics event tap, AVAudioEngine, WKWebView.
targets.append(.executableTarget(name: "shutupandtype", dependencies: ["ShutUpAndTypeCore"]))
#endif

let package = Package(
    name: "shutupandtype",
    platforms: [.macOS(.v13), .iOS(.v17)],
    // The iPhone app (ios/) links the core as a library.
    products: [.library(name: "ShutUpAndTypeCore", targets: ["ShutUpAndTypeCore"])],
    targets: targets
)
