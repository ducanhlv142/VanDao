# Compiles the engine-independent core with its tests and runs them. Needs no Unity and installs nothing.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Khong tim thay csc.exe cua Visual Studio Build Tools.' }
$out = Join-Path $root 'Build\Tests'
New-Item -ItemType Directory -Force $out | Out-Null
$core = Get-ChildItem (Join-Path $root 'Assets\_VanDao\Core\*.cs') | ForEach-Object FullName
& $csc.FullName -nologo -langversion:9 -optimize+ -warnaserror+ -nowarn:0649 -debug:embedded -utf8output -codepage:65001 -target:exe "-out:$out\VanDao.Tests.exe" $core (Join-Path $root 'Assets\_VanDao\Runtime\Puppet.cs') (Join-Path $root 'Assets\_VanDao\Runtime\Wardrobe.cs') (Join-Path $root 'Assets\_VanDao\Runtime\Pixel\*.cs') (Join-Path $root 'Tests\*.cs')
if ($LASTEXITCODE) { throw 'Bien dich that bai.' }
& "$out\VanDao.Tests.exe" (Join-Path $root 'Assets\_VanDao\Data') @args
exit $LASTEXITCODE
