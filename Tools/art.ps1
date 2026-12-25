# Repaints every placeholder sprite into Assets/_VanDao/Art/Placeholder. Same input, same pixels.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Khong tim thay csc.exe cua Visual Studio Build Tools.' }
$out = Join-Path $root 'Build\Tools'
New-Item -ItemType Directory -Force $out | Out-Null
& $csc.FullName -nologo -langversion:9 -optimize+ -warnaserror+ -utf8output -codepage:65001 -target:exe "-out:$out\ArtGen.exe" -r:System.Drawing.dll (Join-Path $root 'Tools\ArtGen\ArtGen.cs')
if ($LASTEXITCODE) { throw 'Bien dich that bai.' }
& "$out\ArtGen.exe" (Join-Path $root 'Assets\_VanDao\Art\Placeholder')
exit $LASTEXITCODE
