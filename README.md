# CleanVault

Experimental Windows desktop cache reviewer. Pre-release. Automated recovery and window launch tests passed on Windows Server 2022. Normal installation, uninstallation and desktop compatibility tests are pending. Do not use on important data.

Inspect project folders and application storage in read-only mode. The cache view offers manual quarantine of selected old files. Permanent erasure in Recovery cannot be undone.

## Build locally
Use PowerShell 7 on Windows with the .NET Framework 4.x compiler and WPF installed. Run Build.ps1 then Check.ps1. The default build produces unsigned debug binaries. Static checks do not establish runtime safety. Keep Windows security enabled.

## Continuous integration
The Windows workflow builds on pushes to main, pull requests and manual runs. Setup test mode extracts the app to a temporary folder and checks recovery, conflicts, changed and locked files, exclusions and WPF window creation using synthetic data. This does not exercise normal installation or uninstallation. Successful main or manual runs retain unsigned test binaries for seven days. These are not production releases.

## Privacy and licensing
The app keeps scan results, settings and recovery files on your computer. It has no telemetry or cloud upload feature. Only select local folders if you want to avoid network shares.

Distributed under the [MIT License](LICENSE). Include the license and copyright notice when redistributing the software.

## Code signing policy
CleanVault has no signing certificate yet. CI artifacts are unsigned previews. No signing provider has approved this project.

The maintainer [aditya-del-ctrl](https://github.com/aditya-del-ctrl) is the project author, reviewer of external contributions and release approver. External contributions require review. Signing requires maintainer approval and a successful build from reviewed source. Maintainers must use multi-factor authentication for repository and signing access.

[Windows builds and tests](https://github.com/aditya-del-ctrl/CleanVault/actions/workflows/windows.yml)
