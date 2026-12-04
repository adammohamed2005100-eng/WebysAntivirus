// SPDX-License-Identifier: GPL-2.0-only
import Foundation
import Security

struct PasswordEntry: Identifiable, Codable, Equatable {
    var id: UUID = UUID()
    var title: String
    var website: String
    var username: String
    var password: String
    var notes: String
    var modifiedAt: Date = Date()
}

enum PasswordKeychain {
    private static let service = "com.webyswebsites.webysantivirus.passwords"

    static func load() throws -> [PasswordEntry] {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecMatchLimit as String: kSecMatchLimitAll,
            kSecReturnData as String: true
        ]
        var result: CFTypeRef?
        let status = SecItemCopyMatching(query as CFDictionary, &result)
        if status == errSecItemNotFound { return [] }
        guard status == errSecSuccess else { throw KeychainError.status(status) }
        guard let rows = result as? [Data] else { return [] }
        return try rows.map { try JSONDecoder().decode(PasswordEntry.self, from: $0) }
    }

    static func save(_ entry: PasswordEntry) throws {
        let account = entry.id.uuidString
        let data = try JSONEncoder().encode(entry)
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: account
        ]
        let changes: [String: Any] = [kSecValueData as String: data]
        let status = SecItemUpdate(query as CFDictionary, changes as CFDictionary)
        if status == errSecItemNotFound {
            var item = query
            item[kSecValueData as String] = data
            item[kSecAttrAccessible as String] = kSecAttrAccessibleWhenUnlockedThisDeviceOnly
            let addStatus = SecItemAdd(item as CFDictionary, nil)
            guard addStatus == errSecSuccess else { throw KeychainError.status(addStatus) }
        } else if status != errSecSuccess {
            throw KeychainError.status(status)
        }
    }

    static func delete(_ entry: PasswordEntry) throws {
        let query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: service,
            kSecAttrAccount as String: entry.id.uuidString
        ]
        let status = SecItemDelete(query as CFDictionary)
        guard status == errSecSuccess || status == errSecItemNotFound else { throw KeychainError.status(status) }
    }

    static func generatePassword(length: Int = 20) -> String {
        let lower = Array("abcdefghijkmnopqrstuvwxyz")
        let upper = Array("ABCDEFGHJKLMNPQRSTUVWXYZ")
        let digits = Array("23456789")
        let symbols = Array("!@#$%^&*()-_=+[]{}?")
        let alphabet = lower + upper + digits + symbols
        var random = SystemRandomNumberGenerator()
        var chars = [lower.randomElement(using: &random)!, upper.randomElement(using: &random)!,
                     digits.randomElement(using: &random)!, symbols.randomElement(using: &random)!]
        while chars.count < max(16, min(length, 128)) { chars.append(alphabet.randomElement(using: &random)!) }
        return String(chars.shuffled(using: &random))
    }

    private enum KeychainError: LocalizedError {
        case status(OSStatus)
        var errorDescription: String? {
            guard case let .status(value) = self else { return "Unknown Keychain error." }
            return (SecCopyErrorMessageString(value, nil) as String?) ?? "Keychain error \(value)."
        }
    }
}
