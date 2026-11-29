# Weby's Antivirus for Windows

A small, visible Windows repair helper branded for Webys Websites. It launches
Microsoft Defender and built-in Windows repair tools only after the user picks
an action and confirms it. Repairs requiring elevation trigger Windows UAC.

This is a starter utility, not a replacement for a full antivirus product. It
does not promise to find or fix every malware infection or computer problem.
The Defender quick scan can quarantine threats according to the computer's
existing Windows Security settings. Drive repair can modify file system data;
back up important files first.

## Windows downloads

The GitHub Releases page will provide three self-contained EXE files:

| File | Intended Windows devices |
| --- | --- |
| `WebysAntivirus-win-arm64.exe` | ARM64 Windows PCs, including Snapdragon devices |
| `WebysAntivirus-win-x86.exe` | 32-bit Windows PCs |
| `WebysAntivirus-win-x64.exe` | 64-bit Intel or AMD Windows PCs |

The ARM64 build is not for 32-bit ARM Windows. Choose the package matching
Windows' system type in Settings → System → About.

## Build

Requires the .NET 8 SDK. To publish one architecture:

```powershell
dotnet publish .\WebysAntivirus.csproj -c Release -r win-arm64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false -o .\publish\win-arm64
```

Use `win-x86` or `win-x64` in place of `win-arm64` for the other builds.

## Releases

Pushing a version tag such as `v1.0.0` runs the Windows build matrix and
publishes all three EXEs as assets on that GitHub Release. A manual workflow
run can build artifacts alone, or you can supply an existing `release_tag` to
attach the packages to that GitHub Release.

