# Microsoft Store packaging

The Store package is generated on demand by the GitHub Actions workflow **Build Microsoft Store MSIX packages**. It produces one unsigned MSIX each for ARM64 (including Snapdragon), x64, and x86. These are Partner Center upload packages, not direct-download installers, and are not attached to GitHub Releases.

## What you need first

1. Register a free Microsoft Store developer account and complete any account checks in Partner Center.
2. Reserve the app name and open **Product identity**.
3. Copy the exact **Package/Identity Name**, **Publisher**, and **Publisher display name** values. The Store requires these values to match the manifest.
4. In GitHub, open **Actions → Build Microsoft Store MSIX packages → Run workflow**, paste those three values, and run it.
5. Download all three architecture artifacts from the completed run and upload the `.msix` files together in Partner Center. Fill in the Store listing, privacy/support links, screenshots, age rating, and pricing there.

The workflow does not sign packages with a developer certificate. Microsoft accepts unsigned MSIX packages for Store submission and signs approved packages for Store delivery. Do not distribute these workflow artifacts directly; customers should install from Microsoft Store after approval and publication.

The app currently provides on-demand ClamAV scans of folders the user selects. It does not include real-time monitoring, automatic cleanup, or automatic quarantine. Store listing text must describe those limits accurately.

Official guidance:
- [Get started with Microsoft Store](https://learn.microsoft.com/en-us/windows/apps/publish/get-started)
- [Upload MSIX app packages](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/upload-app-packages)
- [Store readiness checklist](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)
