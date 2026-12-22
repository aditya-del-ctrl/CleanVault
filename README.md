# CleanVault

The Windows build embeds [Lato](https://github.com/google/fonts/tree/main/ofl/lato) with its [SIL Open Font License](Fonts/OFL.txt). The header plays a bundled GIF of files flowing into the vault. It pauses when inactive or when motion is disabled. No system font installation is required.

CleanVault is a Windows desktop app for reviewing storage and moving selected old files to local recovery. It runs without administrator rights. This preview is unsigned. Windows may block it. Keep your security settings enabled.

## Installation and removal
Download CleanVault-Setup.exe from [Releases](https://github.com/aditya-del-ctrl/CleanVault/releases). Verify its SHA-256 against SHA256SUMS.txt. The installer adds a Start menu entry and offers a desktop shortcut. Remove CleanVault through Windows Settings → Apps → Installed apps. Restore needed files before uninstalling. Settings and recovery copies remain in %LOCALAPPDATA%\CleanVaultSettings and %LOCALAPPDATA%\CleanVaultRecovery.

## What the app can change
- Scan caches lists eligible npm debug logs, pip version-check files and selected .tmp filenames directly under the local Temp folder. Files must be at least 30 days old and at most 64 MiB. Review every path before moving. Age alone cannot prove a file is unused.
- Moving files to Recovery uses the same disk. Only permanent erasure frees space. Erasure requires confirmation and cannot be undone. Restoration refuses to overwrite a new file.
- Daily review is off by default. When enabled, it checks once per day while the app is active and moves only eligible npm logs and pip version checks to Recovery. It never automatically erases files.
- Inspect folder measures dependency directories and lists files of 100 MiB or more. Hover over paths for nearby dependency manifests. Modification timestamps do not establish whether a project is active.
- Apps reports folder sizes for common developer tools, browsers, crash dumps and Docker where detected. These and project results are read-only. Shared packages, browser data and virtual environments may still be needed. Totals are logical file sizes and can include active files or hard links.
- Settings controls motion, theme and protected folders. History records actions locally.

## Build and verification
Use PowerShell 7, the Windows .NET Framework 4.x compiler with WPF and Inno Setup 6. Run Build.ps1 then Check.ps1. Use Build.ps1 -AppOnly to skip packaging. The Windows Server 2022 workflow checks installation, reinstallation, shortcut targets, installed bytes, app launch, synthetic recovery cases, exclusion rules, schedule scope, project sizing and uninstallation with preservation checks. Desktop Windows 10/11 and interactive wizard testing are still pending.

## Privacy and licensing
The app keeps scan results, settings and recovery files on your computer. It has no telemetry or cloud upload feature. Only select local folders if you want to avoid network shares.

Distributed under the [MIT License](LICENSE). Include the license and copyright notice when redistributing the software.

## Code signing policy
CleanVault has no signing certificate yet. CI artifacts are unsigned previews. No signing provider has approved this project.

The maintainer [aditya-del-ctrl](https://github.com/aditya-del-ctrl) is the project author, reviewer of external contributions and release approver. External contributions require review. Signing requires maintainer approval and a successful build from reviewed source. Maintainers must use multi-factor authentication for repository and signing access.

[Windows builds and tests](https://github.com/aditya-del-ctrl/CleanVault/actions/workflows/windows.yml)
