# Weby's Antivirus

An open-source, on-demand scanner for Windows and macOS using ClamAV. The scanner updates signatures from ClamAV's official database service and keeps selected files on the device.

- User-selected folder scans; no file upload, deletion, movement, or quarantine.
- Windows packages support ARM64 (including Snapdragon), x86, and x64.
- macOS package supports Intel and Apple Silicon and follows system light/dark appearance.
- No background service, real-time monitoring, or automatic cleanup. A clean scan cannot guarantee a computer is malware-free.

Download packages from [GitHub Releases](https://github.com/trAMTAT-Offical/WebysAntivirus/releases). The macOS installer is ad-hoc signed and not notarized; Gatekeeper may require the user to approve it.

The project is GPL-2.0-only; see [LICENSE](LICENSE). ClamAV's corresponding source and notices are linked in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
