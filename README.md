# Weby's Antivirus beta

This repo contains visible, user-controlled computer-care utilities. The Android
beta includes an original local file scanning engine. None of these beta tools
can promise to find or fix every malware infection or computer problem.

## Windows downloads

The Windows beta includes three self-contained EXE files:

| File | Intended Windows devices |
| --- | --- |
| `WebysAntivirus-win-arm64.exe` | ARM64 Windows PCs, including Snapdragon devices |
| `WebysAntivirus-win-x86.exe` | 32-bit Windows PCs |
| `WebysAntivirus-win-x64.exe` | 64-bit Intel or AMD Windows PCs |

The current Windows helper uses Microsoft Defender and built-in Windows repair
tools after the user confirms each action. Drive repair can change file-system
data; back up important files first.

## macOS download

`WebysAntivirus-macOS-universal-beta.pkg` installs a universal app for macOS 13+
on Apple Silicon and Intel Macs. This current Mac helper opens Apple's system
maintenance tools; it does not include its own virus scanner yet.

The Mac package is unsigned and not notarized because no Apple Developer ID
signing credentials were provided. macOS may show a security warning when it is
opened. Apple recommends a Developer ID installer signature for independent
distribution.

## Android beta

`WebysAntivirus-android-beta-debug.apk` is a debug-signed preview for direct
device installation. `WebysAntivirus-android-beta-unsigned.aab` is the Android
App Bundle format used for new Google Play listings, but it is unsigned and
cannot be uploaded to Play until the publisher signs it with their upload key.

The original local scanner checks one file selected by the user, up to 25 MB,
for the harmless EICAR test signature and a small set of suspicious script
patterns. It uses no built-in antivirus engine, sends no file data over the
network, and does not scan all apps or storage. A warning is not proof of
malware; a clean result is not proof of safety.

## Build workflows

- Windows packages: `.github/workflows/windows-release.yml`
- macOS installer: `.github/workflows/macos-package.yml`
- Android APK and AAB: `.github/workflows/android-package.yml`

Android builds target API 36. The Android workflow can attach its APK and AAB to
an existing beta release. A new personal Play Console account must complete
Google's required closed test before it can publish to production.
