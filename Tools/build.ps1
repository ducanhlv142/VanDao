# Builds the logic tests and the placeholder playtest window with the C# compiler from
# Visual Studio Build Tools. Installs nothing. Usage: .\Tools\build.ps1 [-Test] [-Run]
param([switch]$Test, [switch]$Run)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Khong tim thay csc.exe cua Visual Studio Build Tools.' }
$out = Join-Path $root 'Build\Playtest'
New-Item -ItemType Directory -Force $out | Out-Null
$core = Get-ChildItem (Join-Path $root 'Assets\_VanDao\Core\*.cs') | ForEach-Object FullName
$common = '-nologo', '-langversion:9', '-optimize+', '-warnaserror+', '-utf8output', '-codepage:65001'

& $csc.FullName @common '-target:exe' "-out:$out\VanDao.Tests.exe" $core (Join-Path $root 'Tests\CoreTests.cs')
if ($LASTEXITCODE) { throw 'Bien dich test that bai.' }
$play = Get-ChildItem (Join-Path $root 'Tools\Playtest\*.cs') | ForEach-Object FullName
if ($play) {
    & $csc.FullName @common '-target:winexe' '-platform:x64' "-win32manifest:$(Join-Path $root 'Tools\Playtest\app.manifest')" "-out:$out\VanDao.Playtest.exe" '-r:System.Windows.Forms.dll' '-r:System.Drawing.dll' $core $play
    if ($LASTEXITCODE) { throw 'Bien dich ban choi thu that bai.' }
}
$data = Join-Path $out 'Data'
New-Item -ItemType Directory -Force $data | Out-Null
Copy-Item (Join-Path $root 'Assets\_VanDao\Data\*.json') $data -Force
Write-Output "Da build vao $out"
if ($Test) { & "$out\VanDao.Tests.exe" $data; if ($LASTEXITCODE) { throw 'Co test khong dat.' } }
if ($Run) { Start-Process "$out\VanDao.Playtest.exe" -WorkingDirectory $out }
