# Runs every logic test on .NET and on Unity's own Mono side by side at low priority, then compares the maps both of them draw.
# The game runs on Mono, which keeps more digits than .NET. Works while a build is running. About three minutes.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$version = (@(Get-Content 'ProjectSettings\ProjectVersion.txt')[0] -split ' ')[1]
$mono = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\MonoBleedingEdge\bin\mono.exe"
$logs = Join-Path $root 'Build\Logs'
$csc = (Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1).FullName
New-Item -ItemType Directory -Force 'Build\Tests', $logs | Out-Null
& $csc -nologo -langversion:9 -optimize+ -warnaserror+ -nowarn:0649 -debug:embedded -utf8output -codepage:65001 -target:exe '-out:Build\Tests\Both.exe' (Get-ChildItem 'Assets\_VanDao\Core\*.cs' | ForEach-Object FullName) 'Assets\_VanDao\Runtime\Puppet.cs' 'Assets\_VanDao\Runtime\Wardrobe.cs' 'Assets\_VanDao\Runtime\Pixel\*.cs' 'Tests\*.cs'
if ($LASTEXITCODE) { throw 'Bien dich that bai.' }
function Start-Side([string]$runtime, [string]$what, [string]$log) {
    $words = "Assets\_VanDao\Data $what"
    $p = if ($runtime -eq 'mono') { Start-Process $mono "Build\Tests\Both.exe $words" -NoNewWindow -PassThru -RedirectStandardOutput "$logs\$log" } else { Start-Process 'Build\Tests\Both.exe' $words -NoNewWindow -PassThru -RedirectStandardOutput "$logs\$log" }
    $null = $p.Handle # keeps the exit code readable
    try { $p.PriorityClass = 'BelowNormal' } catch { }
    $p
}
$bad = 0
$tests = @((Start-Side 'net' '' 'tests-net.txt'), (Start-Side 'mono' '' 'tests-mono.txt'))
foreach ($p in $tests) { $p.WaitForExit(); if ($p.ExitCode) { $bad = 1 } }
foreach ($side in 'net', 'mono') { Write-Output "== $side"; Get-Content "$logs\tests-$side.txt" -Encoding UTF8 | Select-String '^FAIL|^\d+/\d+ ' -Context 0, 2 | ForEach-Object { $_.ToString().Trim() } }
foreach ($p in @((Start-Side 'net' 'maps' 'maps-net.txt'), (Start-Side 'mono' 'maps' 'maps-mono.txt'))) { $p.WaitForExit(); if ($p.ExitCode) { $bad = 1 } }
$maps = @(Get-Content "$logs\maps-net.txt")
$apart = @(Compare-Object $maps @(Get-Content "$logs\maps-mono.txt"))
Write-Output "$($maps.Count) maps, $($apart.Count / 2) differ"
if ($apart.Count) { $apart | Select-Object -First 10 | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }; $bad = 1 }
exit $bad
