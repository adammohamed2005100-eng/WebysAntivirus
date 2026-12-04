// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace WebysAntivirus
{
    internal sealed class PasswordEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = "";
        public string Website { get; set; } = "";
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
        public string Notes { get; set; } = "";
        public DateTime ModifiedUtc { get; set; } = DateTime.UtcNow;
    }

    internal sealed class PasswordVault
    {
        private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WebysAntivirus.PasswordVault.v1");
        private readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WebysAntivirus", "password-vault.dat");

        public List<PasswordEntry> Load()
        {
            if (!File.Exists(path)) return new List<PasswordEntry>();
            byte[] clear = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.CurrentUser);
            try { return JsonSerializer.Deserialize<List<PasswordEntry>>(clear) ?? new List<PasswordEntry>(); }
            finally { CryptographicOperations.ZeroMemory(clear); }
        }

        public void Save(List<PasswordEntry> entries)
        {
            byte[] clear = JsonSerializer.SerializeToUtf8Bytes(entries);
            byte[] encrypted;
            try { encrypted = ProtectedData.Protect(clear, Entropy, DataProtectionScope.CurrentUser); }
            finally { CryptographicOperations.ZeroMemory(clear); }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            try
            {
                File.WriteAllBytes(temp, encrypted);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(encrypted);
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        public static string GeneratePassword(int length = 20)
        {
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string digits = "23456789";
            const string symbols = "!@#$%^&*()-_=+[]{}?";
            string alphabet = lower + upper + digits + symbols;
            if (length < 16 || length > 128) throw new ArgumentOutOfRangeException(nameof(length));
            char[] chars = new char[length];
            chars[0] = Pick(lower); chars[1] = Pick(upper); chars[2] = Pick(digits); chars[3] = Pick(symbols);
            for (int i = 4; i < chars.Length; i++) chars[i] = Pick(alphabet);
            for (int i = chars.Length - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }
            return new string(chars);
        }

        private static char Pick(string alphabet) => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
    }
}
