# Runs the Unity project setup and player build without opening the editor.
# Usage: Tools\unity.ps1 -Setup   settings, sprites and scene
#        Tools\unity.ps1 -Build   Windows player into Build\Windows
#        Tools\unity.ps1 -Build -Aside   the same into Build\Next, for while somebody is playing the last one
#        Tools\unity.ps1 -Check   plays the built game by itself and writes screenshots to Build\Check
#        Tools\unity.ps1 -Bench   frame times of the built game into Build\Bench, about seven minutes
param([switch]$Setup, [switch]$Build, [switch]$Aside, [switch]$Check, [switch]$Bench)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$version = (@(Get-Content (Join-Path $root 'ProjectSettings\ProjectVersion.txt'))[0] -split ' ')[1]
$unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
$game = Join-Path $root 'Build\Windows\VanDao.exe'
$logs = Join-Path $root 'Build\Logs'
$env:VANDAO_BUILD = if ($Aside) { 'Next' } else { 'Windows' }
if ($Aside) { $game = Join-Path $root 'Build\Next\VanDao.exe' }
New-Item -ItemType Directory -Force $logs | Out-Null

function Invoke-Editor([string]$method, [string]$name) {
    if (-not (Test-Path $unity)) { throw "Khong tim thay Unity $version." }
    $log = Join-Path $logs "$name.log"
    $p = Start-Process $unity -ArgumentList '-batchmode', '-quit', '-projectPath', "`"$root`"", '-executeMethod', "VanDao.EditorTools.ProjectSetup.$method", '-logFile', "`"$log`"" -PassThru -Wait
    if ($p.ExitCode) { Select-String $log -Pattern 'error CS|Exception|Error building|Build failed' | Select-Object -First 25 -ExpandProperty Line; throw "Unity dung voi ma $($p.ExitCode). Xem $log" }
    Write-Output "Xong $method"
}

function Invoke-Game([string]$mode, [string]$folder, [int]$minutes) {
    if (-not (Test-Path $game)) { throw 'Chua co ban build. Chay -Build truoc.' }
    New-Item -ItemType Directory -Force $folder | Out-Null
    $p = Start-Process $game -ArgumentList $mode, "`"$folder`"", '-logFile', "`"$logs\player$mode.log`"" -PassThru
    $null = $p.Handle # keeps the exit code readable
    if (-not $p.WaitForExit($minutes * 60000)) { $p.Kill(); throw "Ban chay khong ket thuc sau $minutes phut. Xem $logs\player$mode.log" }
    Get-Content (Join-Path $folder ($mode.Substring(3) + '.txt')) -Encoding UTF8
    if ($p.ExitCode) { throw "Ban chay dung voi ma $($p.ExitCode)." }
}

if ($Setup -and $Build) { Invoke-Editor 'SetupAndBuild' 'setup-build' }
elseif ($Setup) { Invoke-Editor 'All' 'setup' }
elseif ($Build) { Invoke-Editor 'Build' 'build' }
if ($Check) { Invoke-Game '-vdcheck' (Join-Path $root 'Build\Check') 3; Invoke-Game '-vdresume' (Join-Path $root 'Build\Check') 1 }
if ($Bench) { Invoke-Game '-vdbench' (Join-Path $root 'Build\Bench') 12 }
