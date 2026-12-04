# Weby's Antivirus

An open-source, on-demand ClamAV scanner for Windows and macOS. The Windows security center also includes a local password manager. Scanned files stay on the device; only ClamAV signature databases are downloaded.

- Windows packages: ARM64 (including Snapdragon), x86, and x64.
- macOS package: universal Intel and Apple Silicon build.
- Windows password manager: locally encrypted sign-in vault protected by the current Windows user's DPAPI profile; no sync, autofill, breach database checks, or recovery.
- No background service, real-time monitoring, or automatic cleanup. A clean scan cannot guarantee a computer is malware-free.

Download the packages from [GitHub Releases](https://github.com/trAMTAT-Offical/WebysAntivirus/releases). The macOS installer is ad-hoc signed and not notarized, so Gatekeeper may ask for approval.

## Password Manager

The Windows app includes a local vault. It can store and search sign-ins, generate passwords, flag short or reused passwords locally, and copy credentials to the clipboard. Password copies are cleared after 25 seconds when possible. The vault is encrypted for the current Windows user and cannot be recovered if that Windows profile is lost. It does not sync or autofill.

This project is GPL-2.0-only; see [LICENSE](LICENSE) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
