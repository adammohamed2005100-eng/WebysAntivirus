# Weby's Antivirus for Windows

An open-source, on-demand scanner for Windows using ClamAV. It updates signatures from ClamAV's official database service and keeps scanned files on the computer.

- Scans folders selected by the user.
- Supports Windows ARM64 (including Snapdragon PCs), x86, and x64.
- Scanned files are not uploaded, deleted, moved, or quarantined.
- No background service, real-time monitoring, or automatic cleanup. A clean scan cannot guarantee a computer is malware-free.

Download the Windows ZIP packages from [GitHub Releases](https://github.com/trAMTAT-Offical/WebysAntivirus/releases). This project is GPL-2.0-only; see [LICENSE](LICENSE). ClamAV source and notices are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

## Password Manager

The Windows app includes a local password vault. Entries are encrypted with Windows DPAPI for the current Windows user and stored under that user's Local AppData. The manager can generate strong passwords, search entries, flag short or reused passwords locally, and copy sign-ins to the clipboard (password copies are cleared after 25 seconds when possible).

The vault does not sync across devices, autofill browsers, check breach databases, or provide account recovery. Back up the encrypted vault file if you need to preserve it; it can only be decrypted by the same Windows user profile. Treat an unlocked Windows session as access to the vault.
