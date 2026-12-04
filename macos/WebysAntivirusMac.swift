// SPDX-License-Identifier: GPL-2.0-only
import AppKit
import SwiftUI

@main struct WebysAntivirusMacApp: App {
    var body: some Scene {
        WindowGroup {
            TabView {
                AntivirusView()
                    .tabItem { Label("Scan", systemImage: "magnifyingglass") }
                PasswordManagerView()
                    .tabItem { Label("Passwords", systemImage: "key.horizontal") }
            }
            .frame(minWidth: 680, minHeight: 640)
        }
    }
}
struct Finding: Identifiable { let id = UUID(); let path: String; let signature: String }
@MainActor final class Scanner: ObservableObject {
    @Published var folder: URL?
    @Published var status = "Choose a folder to scan. The first scan downloads ClamAV signatures."
    @Published var findings: [Finding] = []
    @Published var busy = false
    func choose() {
        let p = NSOpenPanel(); p.canChooseFiles = false; p.canChooseDirectories = true
        p.allowsMultipleSelection = false; p.message = "The selected folder is scanned locally."
        if p.runModal() == .OK { folder = p.url; status = p.url?.path ?? "Folder selected." }
    }
    func scan() {
        guard !busy else { return }
        guard let folder else { status = "Choose a folder first."; return }
        busy = true; findings = []; status = "Updating signatures and scanning locally…"
        Task.detached(priority: .userInitiated) {
            do {
                let result = try Self.performScan(folder)
                await MainActor.run { self.findings = result.0; self.status = result.1; self.busy = false }
            } catch {
                await MainActor.run { self.status = "Scan failed: \(error.localizedDescription)"; self.busy = false }
            }
        }
    }
    nonisolated private static func performScan(_ folder: URL) throws -> ([Finding], String) {
        let fm = FileManager.default
        guard let resources = Bundle.main.resourceURL else { throw NSError(domain: "WebysAntivirus", code: 1, userInfo: [NSLocalizedDescriptionKey: "App resources are missing."]) }
        let root = resources.appendingPathComponent("clamav")
        let db = fm.homeDirectoryForCurrentUser.appendingPathComponent("Library/Application Support/WebysAntivirus/ClamAV")
        try fm.createDirectory(at: db, withIntermediateDirectories: true)
        let conf = db.appendingPathComponent("freshclam.conf")
        try "DatabaseDirectory \"\(db.path)\"\nDatabaseMirror database.clamav.net\nConnectTimeout 30\nReceiveTimeout 60\nTestDatabases yes\n".write(to: conf, atomically: true, encoding: .utf8)
        let stamp = db.appendingPathComponent("freshclam.dat")
        if !fm.fileExists(atPath: stamp.path) || Date().timeIntervalSince((try? stamp.resourceValues(forKeys: [.contentModificationDateKey]).contentModificationDate) ?? .distantPast) > 21600 {
            let update = try run(root.appendingPathComponent("bin/freshclam"), ["--config-file=\(conf.path)"], libs: root)
            guard update.1 == 0 else { throw NSError(domain: "ClamAV", code: Int(update.1), userInfo: [NSLocalizedDescriptionKey: update.0]) }
            try Data().write(to: stamp)
        }
        let result = try run(root.appendingPathComponent("bin/clamscan"), ["--database=\(db.path)", "--recursive", "--infected", "--stdout", folder.path], libs: root)
        guard result.1 == 0 || result.1 == 1 else { throw NSError(domain: "ClamAV", code: Int(result.1), userInfo: [NSLocalizedDescriptionKey: result.0]) }
        let found = result.0.split(whereSeparator: \.isNewline).compactMap { line -> Finding? in
            guard line.hasSuffix(" FOUND"), let sep = line.range(of: ": ", options: .backwards) else { return nil }
            return Finding(path: String(line[..<sep.lowerBound]), signature: String(line[sep.upperBound...].dropLast(6)))
        }
        let count = result.0.split(whereSeparator: \.isNewline).first(where: { $0.hasPrefix("Scanned files: ") }).map { $0.dropFirst(15) } ?? "unknown"
        return (found, "Scan complete · \(count) files · \(found.count) detection(s).")
    }
    nonisolated private static func run(_ url: URL, _ args: [String], libs: URL) throws -> (String, Int32) {
        let p = Process(); let pipe = Pipe(); p.executableURL = url; p.arguments = args
        p.standardOutput = pipe; p.standardError = pipe
        var env = ProcessInfo.processInfo.environment
        env["DYLD_LIBRARY_PATH"] = libs.appendingPathComponent("lib").path
        env["DYLD_FALLBACK_LIBRARY_PATH"] = libs.appendingPathComponent("lib").path
        p.environment = env
        try p.run(); let data = pipe.fileHandleForReading.readDataToEndOfFile(); p.waitUntilExit()
        return (String(decoding: data, as: UTF8.self), p.terminationStatus)
    }
}
struct AntivirusView: View {
    @StateObject private var scanner = Scanner()
    var body: some View {
        VStack(alignment: .leading, spacing: 18) {
            Text("WEBY'S ANTIVIRUS").font(.caption.bold()).foregroundStyle(.tint)
            Text("Security Center").font(.largeTitle.bold())
            Text("ClamAV on-demand folder scanner for macOS.").foregroundStyle(.secondary)
            GroupBox {
                Text("Real-time monitoring is not included. Only folders you select are scanned.")
                    .font(.callout)
                    .frame(maxWidth: .infinity, alignment: .leading)
            } label: {
                Text("Protection status").font(.headline)
            }
            HStack { Button("Choose folder…") { scanner.choose() }; if let folder = scanner.folder { Text(folder.path).lineLimit(1).foregroundStyle(.secondary) } }
            HStack {
                Button("Scan now") { scanner.scan() }.buttonStyle(.borderedProminent).disabled(scanner.busy || scanner.folder == nil)
                if scanner.busy { ProgressView().controlSize(.small) }
            }
            Text(scanner.status).textSelection(.enabled)
            if !scanner.findings.isEmpty {
                Text("Detections").font(.headline)
                List(scanner.findings) { f in VStack(alignment: .leading) { Text(f.signature).bold(); Text(f.path).font(.caption).textSelection(.enabled) } }
            }
            Spacer()
            Text("Files are scanned locally and never uploaded or changed. No real-time monitoring or automatic quarantine. GPL-2.0-only.")
                .font(.caption).foregroundStyle(.secondary)
        }.padding(28).background(Color(nsColor: .windowBackgroundColor))
    }
}
