$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
[xml]$doc=Get-Content ui.xaml -Raw
$names=@($doc.SelectNodes('//@*[local-name()="Name"]') | ForEach-Object {$_.Value})
$src=(Get-Content Vault.cs,Features.cs -Raw) -join [Environment]::NewLine
$required=@([regex]::Matches($src,'(?:btn|FindName)\("(\w+)"\)') | ForEach-Object {$_.Groups[1].Value})
$required+=@($doc.SelectNodes('//@*[local-name()="TargetName"]') | ForEach-Object {$_.Value})
foreach($n in $required){if($n -notin $names){throw "Missing UI target $n"}}
foreach($field in $doc.SelectNodes('//@Binding')){if($field.Value -match 'Binding (\w+)' -and !$src.Contains("string "+$Matches[1]+"{get;")){throw "Missing property $field"}}
if($src.Contains('Directory.Delete(d,true)') -or $src.Contains('File.Delete(p);') -and !$src.Contains('if(File.ReadAllText(p)!="new")throw new Exception();File.Delete(p);')){throw 'Review deletion paths'}
foreach($file in 'Debug\CleanVault.exe','Debug\CleanVault-Setup.exe'){if(!(Test-Path $file)){throw 'Missing output'}}
$a=[IO.File]::ReadAllBytes((Resolve-Path 'Debug\CleanVault.exe'))
$b=[IO.File]::ReadAllBytes((Resolve-Path 'Debug\CleanVault-Setup.exe'))
if(![Convert]::ToHexString($b).Contains([Convert]::ToHexString($a))){throw 'Embedded app mismatch'}
"Verified $($required.Count) UI references, column bindings and exact embedded executable bytes. Static checks only."
