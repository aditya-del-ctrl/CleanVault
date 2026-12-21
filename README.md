# CleanVault

Experimental Windows desktop cache reviewer. Pre-release. Runtime, recovery and installer tests are pending. Do not use on important data.

Inspect project folders and application storage in read-only mode. The cache view offers manual quarantine of selected old files. Permanent erasure in Recovery cannot be undone.

## Build locally
Use PowerShell 7 on Windows with the .NET Framework 4.x compiler and WPF installed. Run Build.ps1 then Check.ps1. The default build produces unsigned debug binaries. Static checks do not establish runtime safety. Keep Windows security enabled.
