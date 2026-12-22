param([string]$binary='Debug/CleanVault.exe')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
[xml]$doc=Get-Content ui.xaml -Raw
$names=@($doc.SelectNodes('//@*[local-name()="Name"]') | ForEach-Object {$_.Value})
$src=(Get-Content Vault.cs,Features.cs,Dashboard.cs,Review.cs,Workspace.cs,Summary.cs,VaultField.cs,Glass.cs,Chrome.cs -Raw) -join [Environment]::NewLine
$required=@([regex]::Matches($src,'(?:btn|FindName|label)\("(\w+)"\)') | ForEach-Object {$_.Groups[1].Value})
$required+=@($doc.SelectNodes('//@*[local-name()="TargetName"]') | ForEach-Object {$_.Value})
foreach($n in $required){if($n -notin $names){throw "Missing UI target $n"}}
foreach($field in $doc.SelectNodes('//@Binding')){if($field.Value -notmatch "RelativeSource" -and $field.Value -match 'Binding (\w+)' -and !$src.Contains("string "+$Matches[1]+"{get;")){throw "Missing property $field"}}
if($src.Contains('Directory.Delete(d,true)') -or $src.Contains('File.Delete(p);') -and !$src.Contains('if(File.ReadAllText(p)!="new")throw new Exception();File.Delete(p);')){throw 'Review deletion paths'}
if(!(Test-Path $binary)){throw "Missing app"}; "Verified $($required.Count) UI references and bindings."
