param([switch]$AppOnly,[switch]$Studio)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
if($Studio -and !$AppOnly){throw "Use -AppOnly with -Studio"};$dest=if($Studio){"Debug/Stream"}else{"Debug"}
New-Item -ItemType Directory -Force $dest | Out-Null
$writer=[Resources.ResourceWriter]::new((Join-Path $PWD "$dest/CleanVault.g.resources"))
try {
 foreach($item in 'Fonts/Lato-Regular.ttf','Fonts/Lato-Bold.ttf','Fonts/OFL.txt','VaultStream.gif'){
   $writer.AddResource($item.ToLowerInvariant(),[IO.MemoryStream]::new([IO.File]::ReadAllBytes((Resolve-Path $item))),$true)
 }
} finally {$writer.Dispose()}
[xml]$ui=Get-Content ui.xaml -Raw
& "$fx\csc.exe" /nologo /target:winexe "/out:$dest\CleanVault.exe" /resource:ui.xaml,ui "/resource:$dest\CleanVault.g.resources,CleanVault.g.resources" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:$fx\WPF\WindowsBase.dll" /r:System.Xaml.dll Vault.cs Features.cs Dashboard.cs Review.cs Workspace.cs Summary.cs VaultField.cs Glass.cs Chrome.cs Product.cs
if($LASTEXITCODE){throw 'App build failed'}
if($AppOnly){return}
$compiler=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'
if(!(Test-Path $compiler)){throw 'Install Inno Setup 6 or use -AppOnly'}
& $compiler /Q Installer.iss
if($LASTEXITCODE){throw 'Installer build failed'}
