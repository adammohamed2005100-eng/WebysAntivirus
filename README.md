# Weby's Antivirus for Windows

This project is open source under GPL-2.0-only; see [`LICENSE`](LICENSE). The
source code is public so recipients can read, share, and modify it under that
license. ClamAV is not integrated yet.

An early Windows security-center prototype with a built-in, local, read-only file scanner and light/dark appearance. It does not launch Microsoft Defender, PowerShell, CHKDSK, SFC, DISM, or any other external repair utility.

## Current engine scope

- Scans a folder chosen by the user, recursively.
- Streams file contents in small blocks and calculates SHA-256 for detected items.
- Detects the standard EICAR antivirus test pattern only.
- Skips unreadable files and directory links; supports cancellation.
- Does not modify, delete, move, quarantine, or upload files.
- Does not run in the background, monitor the filesystem, inspect archives, or download threat signatures.

This is an engine foundation, not a complete antivirus product. A clean scan does not establish that a computer is malware-free. Do not market this beta as providing comprehensive virus detection, automatic cleanup, or real-time protection.

## Security-center areas

The interface has Overview, Scan, Reports, Quarantine, Protection, and Settings sections. Sections clearly mark features that are not implemented yet. Theme preference is stored locally in the current user's application data.

## Windows builds

The project targets .NET 8 for Windows. Build an architecture with the .NET SDK:

```powershell
dotnet publish .\WebysAntivirus.csproj -c Release -r win-arm64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false -o .\publish\win-arm64
```

Use `win-x86` or `win-x64` for 32-bit or x64 Windows. ARM64 is for Windows on ARM devices such as Snapdragon PCs.

