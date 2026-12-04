// SPDX-License-Identifier: GPL-2.0-only
import AppKit
import SwiftUI

@MainActor
private final class PasswordManagerModel: ObservableObject {
    @Published var entries: [PasswordEntry] = []
    @Published var message = ""

    init() { reload() }

    func reload() {
        do { entries = try PasswordKeychain.load().sorted { $0.title.localizedCaseInsensitiveCompare($1.title) == .orderedAscending }; message = "" }
        catch { message = "Could not open the Mac Keychain: \(error.localizedDescription)" }
    }

    func save(_ entry: PasswordEntry) {
        do { try PasswordKeychain.save(entry); reload() }
        catch { message = "Could not save this sign-in: \(error.localizedDescription)" }
    }

    func delete(_ entry: PasswordEntry) {
        do { try PasswordKeychain.delete(entry); reload() }
        catch { message = "Could not delete this sign-in: \(error.localizedDescription)" }
    }
}

struct PasswordManagerView: View {
    @StateObject private var model = PasswordManagerModel()
    @State private var search = ""
    @State private var showEditor = false
    @State private var editingEntry: PasswordEntry?
    @State private var deleteTarget: PasswordEntry?

    private var filtered: [PasswordEntry] {
        let query = search.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !query.isEmpty else { return model.entries }
        return model.entries.filter {
            $0.title.localizedCaseInsensitiveContains(query) ||
            $0.website.localizedCaseInsensitiveContains(query) ||
            $0.username.localizedCaseInsensitiveContains(query)
        }
    }

    private var repeatedPasswords: Set<String> {
        Set(Dictionary(grouping: model.entries.filter { !$0.password.isEmpty }, by: \.password)
            .filter { $0.value.count > 1 }.keys)
    }

    private var shortCount: Int { model.entries.filter { $0.password.count < 12 }.count }
    private var reusedCount: Int { model.entries.filter { repeatedPasswords.contains($0.password) }.count }

    var body: some View {
        VStack(alignment: .leading, spacing: 18) {
            HStack {
                VStack(alignment: .leading, spacing: 5) {
                    Text("Password Manager").font(.largeTitle.bold())
                    Text("Saved in this Mac’s Keychain. Your entries stay on this device.")
                        .foregroundStyle(.secondary)
                }
                Spacer()
                Button("Add sign-in", systemImage: "plus") {
                    editingEntry = nil
                    showEditor = true
                }.buttonStyle(.borderedProminent)
            }

            HStack(spacing: 16) {
                Label("\(model.entries.count) saved", systemImage: "key.horizontal")
                Label("\(shortCount) short", systemImage: "exclamationmark.circle")
                Label("\(reusedCount) reused", systemImage: "arrow.triangle.2.circlepath")
            }
            .font(.subheadline)
            .foregroundStyle(.secondary)

            TextField("Search accounts, websites, or usernames", text: $search)
                .textFieldStyle(.roundedBorder)

            if !model.message.isEmpty {
                Label(model.message, systemImage: "exclamationmark.triangle.fill")
                    .foregroundStyle(.orange)
                    .textSelection(.enabled)
            }

            if filtered.isEmpty {
                VStack(spacing: 10) {
                    Image(systemName: "key.horizontal").font(.largeTitle).foregroundStyle(.secondary)
                    Text(search.isEmpty ? "No saved sign-ins" : "No matches").font(.headline)
                    Text(search.isEmpty ? "Add a sign-in to save it in the Mac Keychain." : "Try a different search.")
                        .foregroundStyle(.secondary)
                    Spacer()
                }.frame(maxWidth: .infinity, maxHeight: .infinity)
            } else {
                ScrollView {
                    LazyVStack(spacing: 10) {
                        ForEach(filtered) { entry in
                            entryRow(entry)
                        }
                    }
                }
            }

            Label {
                Text("Passwords are stored in the macOS Keychain, available only while the Mac is unlocked, and marked for this device only. The local check flags short or reused passwords; it does not check breach databases or autofill browsers.")
                    .fixedSize(horizontal: false, vertical: true)
            } icon: {
                Image(systemName: "lock.shield.fill").foregroundStyle(.tint)
            }
            .font(.caption)
            .foregroundStyle(.secondary)
        }
        .padding(26)
        .frame(minWidth: 680, minHeight: 560)
        .background(Color(nsColor: .windowBackgroundColor))
        .sheet(isPresented: $showEditor) {
            PasswordEntryEditor(entry: editingEntry) { model.save($0) }
        }
        .confirmationDialog("Delete this saved sign-in?", isPresented: Binding(
            get: { deleteTarget != nil },
            set: { if !$0 { deleteTarget = nil } }
        ), titleVisibility: .visible) {
            Button("Delete sign-in", role: .destructive) {
                if let entry = deleteTarget { model.delete(entry) }
                deleteTarget = nil
            }
        } message: {
            Text("This permanently removes the entry from this Mac’s Keychain.")
        }
    }

    @ViewBuilder
    private func entryRow(_ entry: PasswordEntry) -> some View {
        let isReused = repeatedPasswords.contains(entry.password)
        let isShort = entry.password.count < 12
        HStack(spacing: 14) {
            Image(systemName: "key.fill")
                .font(.title3)
                .foregroundStyle(isReused || isShort ? Color.orange : Color.accentColor)
                .frame(width: 28)
            VStack(alignment: .leading, spacing: 4) {
                Text(entry.title).font(.headline)
                Text([entry.website, entry.username].filter { !$0.isEmpty }.joined(separator: "  •  "))
                    .font(.subheadline).foregroundStyle(.secondary).lineLimit(1)
                if isReused || isShort {
                    Text(isReused ? "Password reused" : "Password shorter than 12 characters")
                        .font(.caption).foregroundStyle(.orange)
                }
            }
            Spacer(minLength: 8)
            Button("Copy user") { copy(entry.username, clearAfter: false) }
                .disabled(entry.username.isEmpty)
            Button("Copy password") { copy(entry.password, clearAfter: true) }
                .disabled(entry.password.isEmpty)
            Button { editingEntry = entry; showEditor = true } label: { Image(systemName: "pencil") }
                .help("Edit sign-in")
            Button { deleteTarget = entry } label: { Image(systemName: "trash") }
                .help("Delete sign-in")
        }
        .padding(14)
        .background(.regularMaterial, in: RoundedRectangle(cornerRadius: 12))
    }

    private func copy(_ value: String, clearAfter: Bool) {
        guard !value.isEmpty else { return }
        let board = NSPasteboard.general
        board.clearContents()
        board.setString(value, forType: .string)
        guard clearAfter else { return }
        DispatchQueue.main.asyncAfter(deadline: .now() + 25) {
            if NSPasteboard.general.string(forType: .string) == value {
                NSPasteboard.general.clearContents()
            }
        }
    }
}

private struct PasswordEntryEditor: View {
    @Environment(\.dismiss) private var dismiss
    let original: PasswordEntry?
    let onSave: (PasswordEntry) -> Void
    @State private var title: String
    @State private var website: String
    @State private var username: String
    @State private var password: String
    @State private var notes: String
    @State private var showPassword = false
    @State private var error = ""

    init(entry: PasswordEntry?, onSave: @escaping (PasswordEntry) -> Void) {
        original = entry
        self.onSave = onSave
        _title = State(initialValue: entry?.title ?? "")
        _website = State(initialValue: entry?.website ?? "")
        _username = State(initialValue: entry?.username ?? "")
        _password = State(initialValue: entry?.password ?? "")
        _notes = State(initialValue: entry?.notes ?? "")
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text(original == nil ? "Add sign-in" : "Edit sign-in").font(.title2.bold())
            TextField("Account name", text: $title)
                .textFieldStyle(.roundedBorder)
            TextField("Website or app", text: $website)
                .textFieldStyle(.roundedBorder)
            TextField("Username or email", text: $username)
                .textFieldStyle(.roundedBorder)
            HStack {
                Group {
                    if showPassword { TextField("Password", text: $password) }
                    else { SecureField("Password", text: $password) }
                }
                .textFieldStyle(.roundedBorder)
                Toggle("Show", isOn: $showPassword).toggleStyle(.checkbox).fixedSize()
            }
            HStack {
                Button("Generate strong password") { password = PasswordKeychain.generatePassword() }
                Spacer()
                Text("Generated on this Mac").font(.caption).foregroundStyle(.secondary)
            }
            TextField("Notes (optional)", text: $notes, axis: .vertical)
                .textFieldStyle(.roundedBorder)
                .lineLimit(3...5)
            if !error.isEmpty { Text(error).font(.caption).foregroundStyle(.red) }
            HStack {
                Spacer()
                Button("Cancel", role: .cancel) { dismiss() }
                Button("Save in Keychain") {
                    guard !title.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty, !password.isEmpty else {
                        error = "Enter an account name and password."
                        return
                    }
                    var entry = original ?? PasswordEntry(title: "", website: "", username: "", password: "", notes: "")
                    entry.title = title.trimmingCharacters(in: .whitespacesAndNewlines)
                    entry.website = website.trimmingCharacters(in: .whitespacesAndNewlines)
                    entry.username = username.trimmingCharacters(in: .whitespacesAndNewlines)
                    entry.password = password
                    entry.notes = notes
                    entry.modifiedAt = Date()
                    onSave(entry)
                    dismiss()
                }
                .buttonStyle(.borderedProminent)
            }
        }
        .padding(24)
        .frame(width: 510)
    }
}
