import AppKit
import SwiftUI

@main
struct WebysAntivirusMacApp: App {
    var body: some Scene {
        WindowGroup {
            CareView()
                .frame(minWidth: 520, minHeight: 560)
        }
        .windowResizability(.contentSize)
    }
}

struct CareView: View {
    private let ink = Color(red: 0.12, green: 0.20, blue: 0.29)
    private let blue = Color(red: 0.10, green: 0.39, blue: 0.55)

    var body: some View {
        VStack(alignment: .leading, spacing: 20) {
            VStack(alignment: .leading, spacing: 8) {
                Text("WEBY'S ANTIVIRUS")
                    .font(.caption.weight(.bold))
                    .tracking(1.5)
                    .foregroundStyle(blue)
                Text("Mac Care")
                    .font(.largeTitle.bold())
                    .foregroundStyle(ink)
                Text("Shortcuts to Apple’s built-in maintenance and security tools. You choose what to do in each tool.")
                    .font(.body)
                    .foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
            }

            ToolButton(
                title: "Check for macOS updates",
                detail: "Open Software Update to review and install available system updates.",
                symbol: "arrow.down.circle",
                action: { openSettings("com.apple.Software-Update") }
            )
            ToolButton(
                title: "Review login items",
                detail: "Open System Settings so you can inspect apps that start when you sign in.",
                symbol: "rectangle.stack.badge.person.crop",
                action: { openSettings("com.apple.LoginItems-Settings.extension") }
            )
            ToolButton(
                title: "Open Activity Monitor",
                detail: "Review running apps and processes. This app does not stop or remove them.",
                symbol: "waveform.path.ecg",
                action: { openApplication("/System/Applications/Utilities/Activity Monitor.app") }
            )
            ToolButton(
                title: "Open Disk Utility",
                detail: "Use First Aid to check a disk. Review Disk Utility’s prompts before making changes.",
                symbol: "internaldrive",
                action: { openApplication("/System/Applications/Utilities/Disk Utility.app") }
            )

            Divider()

            Label {
                Text("This beta does not scan for or remove viruses automatically. macOS protections run separately in the background.")
                    .fixedSize(horizontal: false, vertical: true)
            } icon: {
                Image(systemName: "info.circle.fill")
                    .foregroundStyle(blue)
            }
            .font(.callout)
            .foregroundStyle(.secondary)

            Spacer(minLength: 0)

            Text("Weby's Websites  •  Opens Apple tools only  •  No background service")
                .font(.caption)
                .foregroundStyle(.tertiary)
        }
        .padding(28)
        .background(Color(nsColor: .windowBackgroundColor))
    }

    private func openSettings(_ pane: String) {
        let url = URL(string: "x-apple.systempreferences:\(pane)")!
        NSWorkspace.shared.open(url)
    }

    private func openApplication(_ path: String) {
        let url = URL(fileURLWithPath: path)
        if !NSWorkspace.shared.open(url) {
            NSWorkspace.shared.open(URL(fileURLWithPath: "/System/Applications/System Settings.app"))
        }
    }
}

struct ToolButton: View {
    let title: String
    let detail: String
    let symbol: String
    let action: () -> Void

    var body: some View {
        Button(action: action) {
            HStack(alignment: .top, spacing: 14) {
                Image(systemName: symbol)
                    .font(.title2)
                    .frame(width: 30)
                    .foregroundStyle(Color(red: 0.10, green: 0.39, blue: 0.55))
                VStack(alignment: .leading, spacing: 4) {
                    Text(title).font(.headline)
                    Text(detail)
                        .font(.subheadline)
                        .foregroundStyle(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                }
                Spacer()
                Image(systemName: "arrow.up.forward")
                    .font(.caption.weight(.semibold))
                    .foregroundStyle(.tertiary)
            }
            .contentShape(Rectangle())
            .padding(14)
            .background(.white.opacity(0.72), in: RoundedRectangle(cornerRadius: 12))
            .overlay(RoundedRectangle(cornerRadius: 12).stroke(.black.opacity(0.08)))
        }
        .buttonStyle(.plain)
    }
}
