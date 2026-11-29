# Weby's Antivirus

Small, visible computer-care helpers branded for Webys Websites. They open
built-in operating-system tools and require the computer owner to choose and
confirm actions. These beta utilities are not replacements for full antivirus
products and do not promise to fix every malware infection or computer issue.

## Windows downloads

The Windows beta includes three self-contained EXE files:

| File | Intended Windows devices |
| --- | --- |
| `WebysAntivirus-win-arm64.exe` | ARM64 Windows PCs, including Snapdragon devices |
| `WebysAntivirus-win-x86.exe` | 32-bit Windows PCs |
| `WebysAntivirus-win-x64.exe` | 64-bit Intel or AMD Windows PCs |

The Windows helper launches Microsoft Defender and built-in Windows repair
tools after the user confirms each action. Drive repair can modify file system
data; back up important files first.

## Mac download

The Mac beta installer is `WebysAntivirus-macOS-universal-beta.pkg`. It installs
a universal app for macOS 13 and later on Apple Silicon and Intel Macs. It opens
Apple's Software Update, Login Items settings, Activity Monitor, and Disk
Utility. The user performs any scan, review, or repair in those Apple tools.
It does not automatically scan for or remove viruses.

The Mac package is unsigned and not notarized because no Apple Developer ID
signing credentials were provided. macOS may show a security warning when
opening it. For public distribution without that warning, sign the package
with a Developer ID Installer certificate and notarize it.

## Build and releases

Windows EXEs are published from `.github/workflows/windows-release.yml`.
The universal macOS installer is built on a macOS GitHub Actions runner from
`macos/WebysAntivirusMac.swift` and published by
`.github/workflows/macos-package.yml`. The Mac workflow can create a separate
prerelease tagged `mac-v1.0.0-beta`.
