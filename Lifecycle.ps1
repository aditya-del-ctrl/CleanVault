$ErrorActionPreference='Stop'
if($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted'){throw 'Use a disposable GitHub-hosted runner'}
$dir="$env:LOCALAPPDATA\Programs\CleanVault"
$exe="$dir\CleanVault.exe"
$link=Join-Path ([Environment]::GetFolderPath('Programs')) 'CleanVault.lnk'
$desktop=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'CleanVault.lnk'
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CleanVault.Desktop_is1'
$recovery="$env:LOCALAPPDATA\CleanVaultRecovery"
foreach($path in $dir,$link,$desktop,$key,$recovery){if(Test-Path $path){throw "Preexisting $path"}}
function Invoke-CheckedProcess($file,$arguments){
 $p=Start-Process -FilePath $file -ArgumentList $arguments -PassThru
 if(!$p.WaitForExit(90000) -or $p.ExitCode -ne 0){throw "$file failed $($p.ExitCode)"}
}
$quiet='/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-'
$setup=(Resolve-Path Debug/CleanVault-Setup.exe).Path
Invoke-CheckedProcess $setup "$quiet /TASKS=desktopicon"
if(!(Test-Path $desktop)){throw 'Missing desktop shortcut'}
New-Item -ItemType Directory $recovery | Out-Null
Set-Content "$recovery\sentinel" 'safe'
Set-Content "$dir\unrelated.txt" 'keep'
Invoke-CheckedProcess $setup "$quiet /TASKS=desktopicon"
foreach($path in $link,$key,$desktop,"$dir\LICENSE",$exe){if(!(Test-Path $path)){throw "Missing $path"}}
if((Get-FileHash $exe).Hash -ne (Get-FileHash Debug/CleanVault.exe).Hash){throw 'Installed bytes mismatch'}
if((New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -ne $exe){throw 'Invalid shortcut'}
Invoke-CheckedProcess $exe '--test'
Invoke-CheckedProcess $exe '--smoke'
$un=(Get-ItemProperty $key).UninstallString.Trim('"')
if($un -ne "$dir\unins000.exe"){throw "Unexpected uninstaller $un"}
Invoke-CheckedProcess $un $quiet
Start-Sleep -Seconds 3
foreach($path in $link,$desktop,$exe,$key,$un,"$dir\LICENSE","$dir\unins000.dat"){if(Test-Path $path){throw "Left behind $path"}}
if((Get-Content "$recovery\sentinel") -ne 'safe' -or (Get-Content "$dir\unrelated.txt") -ne 'keep'){throw 'Unexpected data loss'}
'Install, reinstall, shortcuts, installed payload, launch, recovery, uninstall and preservation passed.'
