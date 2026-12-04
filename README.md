# Weby's Antivirus

An open-source, on-demand ClamAV scanner for Windows and macOS, with a local password manager on both platforms. Scanned files stay on the device; only ClamAV signature databases are downloaded.

- Windows packages: ARM64 (including Snapdragon), x86, and x64.
- macOS package: universal Intel and Apple Silicon build.
- Windows password vault: protected for the current Windows user with DPAPI.
- Mac password vault: stored in the macOS Keychain and available while the Mac is unlocked.
- Password tools can save and search sign-ins, generate passwords, flag short or reused passwords locally, and copy credentials to the clipboard.
- No background service, real-time monitoring, or automatic cleanup. A clean scan cannot guarantee a computer is malware-free.

Download packages from [GitHub Releases](https://github.com/trAMTAT-Offical/WebysAntivirus/releases). The macOS installer is ad-hoc signed and not notarized, so Gatekeeper may ask for approval.

## Password Manager

The Windows and Mac password managers store credentials locally. Passwords are not synced or sent to a breach database, and browser autofill is not included. Windows entries are encrypted to the current Windows user profile; Mac entries are stored in the device-only Keychain and accessible while unlocked. Password copies are cleared from the clipboard after 25 seconds when possible. Keep your computer account protected.

This project is GPL-2.0-only; see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
