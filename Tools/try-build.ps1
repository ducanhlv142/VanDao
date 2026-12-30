# Runs the built game by itself, without a window: every area with and without the graphics card, three new lives through their own story, the title and every board by a mouse and keys of its own, and copies of old saves. Two to four minutes.
# Usage: Tools\try-build.ps1 [-Aside]   -Only Story runs that one. -Aside takes Build\Next instead of Build\Windows. The player's own save is only ever copied.
param([switch]$Aside, [string]$Only)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$game = Join-Path $root ("Build\{0}\VanDao.exe" -f $(if ($Aside) { 'Next' } else { 'Windows' }))
$logs = Join-Path $root 'Build\Logs'
$runs = @(@{ Name = 'Start'; Mode = 'start'; Gpu = $false }, @{ Name = 'StartGpu'; Mode = 'start'; Gpu = $true }, @{ Name = 'Story'; Mode = 'story'; Gpu = $false }, @{ Name = 'Menu'; Mode = 'menu'; Gpu = $true })
$saves = @(@(Get-ChildItem (Join-Path $root 'Tests\Fixtures\save-v*.json') | Sort-Object { [int]($_.BaseName -replace '\D') } | Select-Object -Last 1).FullName)
$own = Join-Path $env:USERPROFILE 'AppData\LocalLow\KUVKO\VanDao\slot1.json'
if (Test-Path $own) { $saves += $own }
foreach ($save in $saves) {
    $name = if ($save -eq $own) { 'LoadOwn' } else { 'LoadLast' }
    New-Item -ItemType Directory -Force (Join-Path $root "Build\$name\check-save") | Out-Null
    Copy-Item $save (Join-Path $root "Build\$name\check-save\slot1.json") -Force
    $runs += @{ Name = $name; Mode = 'load'; Gpu = $false }
}
if ($Only) { $runs = @($runs | Where-Object { $_.Name -eq $Only }) }
foreach ($r in $runs) {
    $folder = Join-Path $root "Build\$($r.Name)"
    New-Item -ItemType Directory -Force $folder | Out-Null
    $r.Report = Join-Path $folder "$($r.Mode).txt"
    $r.Log = Join-Path $logs "run-$($r.Name).log"
    if (Test-Path $r.Report) { Remove-Item $r.Report }
    $words = @('-batchmode'); if (-not $r.Gpu) { $words += '-nographics' }
    $r.Process = Start-Process $game -ArgumentList ($words + "-vd$($r.Mode)", "`"$folder`"", '-logFile', "`"$($r.Log)`"") -PassThru
    $null = $r.Process.Handle
}
$bad = 0
foreach ($r in $runs) {
    if ($r.Process.WaitForExit(480000)) { $said = "exit $($r.Process.ExitCode)"; if ($r.Process.ExitCode) { $bad = 1 } } else { $r.Process.Kill(); $said = 'TIMEOUT'; $bad = 1 }
    $lines = @(if (Test-Path $r.Report) { Get-Content $r.Report -Encoding UTF8 })
    Write-Output "== $($r.Name): $said, $(@($lines -match '^PASS').Count) pass"
    $lines | Where-Object { $_ -and $_ -notmatch '^PASS' } | Select-Object -First 30
    Select-String $r.Log -Pattern 'Exception|Error|missing' | Select-Object -First 10 -ExpandProperty Line
}
exit $bad
