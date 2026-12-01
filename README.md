# Weby's Antivirus for Windows

This project is open source under GPL-2.0-only; see [`LICENSE`](LICENSE). The
source code is public so recipients can read, share, and modify it under that
license. The Windows packages bundle ClamAV and use its official FreshClam service
for signature updates.

An open-source Windows security-center prototype with bundled ClamAV scanning, signature updates, reports, and light/dark appearance. Scanned files stay on the computer; only ClamAV signature databases are downloaded. It does not launch Microsoft Defender, PowerShell, CHKDSK, SFC, or DISM.

## Current engine scope

- Scans a folder chosen by the user, recursively.
- Streams file contents in small blocks and calculates SHA-256 for detected items.
- Uses the bundled ClamAV engine and official ClamAV signature databases.
- Checks for signature updates before scans when the local database is older than six hours; users can also request an update manually.
- Skips unreadable files and directory links; supports cancellation.
- Does not modify, delete, move, quarantine, or upload files.
- Does not run in the background or provide real-time monitoring. ClamAV can scan supported archives as part of its normal file scan.

This is an on-demand scanner, not a complete antivirus suite. A clean scan does not establish that a computer is malware-free. It does not provide automatic cleanup or real-time protection.

## Security-center areas

The interface has Overview, Scan, Reports, Quarantine, Protection, and Settings sections. Quarantine, real-time protection, and automatic cleanup are not implemented yet. Theme preference and ClamAV signatures are stored under the current user's local application data.

## Windows builds

The project targets .NET 8 for Windows. Release ZIP packages bundle the matching official ClamAV Windows tools and libraries. The app invokes the bundled ClamAV scanner and updater locally; it never sends scanned files to a server. ClamAV signatures are downloaded from the official ClamAV database network.

Build the app with the .NET SDK:

```powershell
dotnet publish .\WebysAntivirus.csproj -c Release -r win-arm64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false -o .\publish\win-arm64
```

Use `win-x86` or `win-x64` for 32-bit or x64 Windows. ARM64 is for Windows on ARM devices such as Snapdragon PCs. A complete release ZIP must include the app EXE and its matching `clamav` folder.

ClamAV is GPL-2.0-only. This repository is released under GPL-2.0-only; see `LICENSE` for the full terms.

