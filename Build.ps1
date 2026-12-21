param([string]$Thumbprint)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$dest=if($Thumbprint){'Candidate'}else{'Debug'}
New-Item -ItemType Directory -Force $dest | Out-Null
function Set-ReleaseSignature($path){
 if(!$Thumbprint){return}
 $cert=Get-Item "Cert:\CurrentUser\My\$Thumbprint"
 if(!$cert.HasPrivateKey -or !$cert.Verify() -or $cert.Subject -match 'Download Manager'){throw 'No authorized trusted certificate'}
 $result=Set-AuthenticodeSignature -FilePath $path -Certificate $cert -HashAlgorithm SHA256 -TimestampServer 'http://timestamp.digicert.com'
 if($result.Status -ne 'Valid' -or !$result.TimeStamperCertificate){throw 'Signature verification failed'}
}
[xml]$ui=Get-Content ui.xaml -Raw
& "$fx\csc.exe" /nologo /target:winexe "/out:$dest\CleanVault.exe" /resource:ui.xaml,ui "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll Vault.cs Features.cs Product.cs
if($LASTEXITCODE){throw 'App build failed'}
Set-ReleaseSignature "$dest\CleanVault.exe"
& "$fx\csc.exe" /nologo /target:winexe "/out:$dest\CleanVault-Setup.exe" "/resource:$dest\CleanVault.exe,payload" Setup.cs Product.cs
if($LASTEXITCODE){throw 'Installer build failed'}
Set-ReleaseSignature "$dest\CleanVault-Setup.exe"
if(!$Thumbprint){Write-Warning 'Compile only. Unsigned. No release.';return}
$proc=Start-Process ".\$dest\CleanVault-Setup.exe" -ArgumentList '--test' -WindowStyle Hidden -PassThru
if(!$proc.WaitForExit(30000) -or $proc.ExitCode -ne 0){throw 'Test failure or timeout'}
Write-Output 'Self-test passed. Manual installation and compatibility tests still required.'

