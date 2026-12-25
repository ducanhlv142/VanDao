# Repaints every placeholder sprite into Assets/_VanDao/Art/Placeholder. Same input, same pixels.
# With -Sheet <file.png> it only draws one character sheet for people to look at.
# With -Bar it repaints only the globes and skill icons, which takes seconds.
# With -Hud <file.png> it draws the globes and skill icons on one sheet instead.
# With -Self <file.png> it draws the choices for the player instead.
param([string]$Sheet, [string]$Self, [string]$Hud, [switch]$Bar)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Khong tim thay csc.exe cua Visual Studio Build Tools.' }
$out = Join-Path $root 'Build\Tools'
New-Item -ItemType Directory -Force $out | Out-Null
& $csc.FullName -nologo -langversion:9 -optimize+ -warnaserror+ -nowarn:0649 -utf8output -codepage:65001 -target:exe "-out:$out\ArtGen.exe" -r:System.Drawing.dll (Join-Path $root 'Tools\ArtGen\*.cs') (Join-Path $root 'Assets\_VanDao\Runtime\Puppet.cs') (Join-Path $root 'Assets\_VanDao\Runtime\Wardrobe.cs') (Join-Path $root 'Assets\_VanDao\Core\*.cs')
if ($LASTEXITCODE) { throw 'Bien dich that bai.' }
if ($Bar) { & "$out\ArtGen.exe" bar (Join-Path $root 'Assets\_VanDao\Art\Placeholder'); exit $LASTEXITCODE }
if ($Hud) { & "$out\ArtGen.exe" hud $Hud; exit $LASTEXITCODE }
if ($Self) { & "$out\ArtGen.exe" sheet $Self (Join-Path $root 'Tools\ArtGen\Source') self; exit $LASTEXITCODE }
if ($Sheet) { & "$out\ArtGen.exe" sheet $Sheet (Join-Path $root 'Tools\ArtGen\Source'); exit $LASTEXITCODE }
& "$out\ArtGen.exe" (Join-Path $root 'Assets\_VanDao\Art\Placeholder') (Join-Path $root 'Tools\ArtGen\Source')
exit $LASTEXITCODE
