# Repaints every sprite into Assets/_VanDao/Art/Placeholder. Same input, same pixels. People are not among them: the game paints them itself.
# With -Sheet <file.png> it only draws everybody on one sheet for people to look at, by the very code the game runs.
# With -Self <file.png> it draws choices for the player, with -Moves <file.png> walking and blows.
# With -Gear <weapons, robes, small or sets> and -Out <file.png> it dresses the player in what can be found.
# With -Scene landing, boat or forest and -Out <file.png> it puts a place together.
# With -Plain <landmark, all or map> and -Out <file.png> it shows the land outside the dike.
# With -Coast <landmark, all or map>, -Tide <low, half, high or spring> and -Out <file.png> it shows the flats at the river mouth.
# With -Town <landmark, all or map>, -Hour <day, dusk or night> and -Out <file.png> it shows the town that keeps the watches.
# With -Soul <file.png> it shows a soul out over the plain, its cord and what comes for the body.
# With -Spells <file.png> it shows a fight on the plain with most of the spells down.
# With -Beasts <file.png> it shows a walk over the plain with the young beasts.
# With -Riders <file.png> it shows the ten kinds and somebody on four of them.
# With -Feud <fight, blade, cup, maker or map> and -Out <file.png> it shows five flags round an eye, a camp, the cart, or the map with them on it.
# With -Mount <landmark, night, all or map>, -Hour night for the dark, and -Out <file.png> it shows the mountain.
# With -Nether <landmark, crowd, kids, ford, all or map> and -Out <file.png> it shows the far bank.
# With -Sky <landmark, entry, all or map> and -Out <file.png> it shows the islands over the clouds.
# With -Title <file.png> it shows the picture behind the title.
param([string]$Title, [string]$Sheet, [string]$Self, [string]$Moves, [string]$Gear, [string]$Scene, [string]$Plain, [string]$Coast, [string]$Tide = 'low', [string]$Town, [string]$Hour = 'day', [string]$Sky, [string]$Feud, [string]$Soul, [string]$Spells, [string]$Beasts, [string]$Riders, [string]$Mount, [string]$Nether, [string]$Out)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\*\*\MSBuild\Current\Bin\Roslyn\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $csc) { throw 'Khong tim thay csc.exe cua Visual Studio Build Tools.' }
$bin = Join-Path $root 'Build\Tools'
New-Item -ItemType Directory -Force $bin | Out-Null
$runtime = Join-Path $root 'Assets\_VanDao\Runtime'
& $csc.FullName -nologo -langversion:9 -optimize+ -warnaserror+ -nowarn:0649 -utf8output -codepage:65001 -target:exe "-out:$bin\ArtGen.exe" (Join-Path $root 'Tools\ArtGen\*.cs') "$runtime\Puppet.cs" "$runtime\Wardrobe.cs" "$runtime\Pixel\*.cs" (Join-Path $root 'Assets\_VanDao\Core\*.cs')
if ($LASTEXITCODE) { throw 'Bien dich that bai.' }
if ($Scene) { if (-not $Out) { throw '-Scene can -Out <file.png>.' }; & "$bin\ArtGen.exe" scene $Scene $Out; exit $LASTEXITCODE }
if ($Plain) { if (-not $Out) { throw '-Plain can -Out <file.png>.' }; Push-Location $root; if ($Plain -eq 'map') { & "$bin\ArtGen.exe" map xem $Out } else { & "$bin\ArtGen.exe" plain xem $Plain $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Coast) { if (-not $Out) { throw '-Coast can -Out <file.png>.' }; Push-Location $root; if ($Coast -eq 'map') { & "$bin\ArtGen.exe" map xem $Out coast } else { & "$bin\ArtGen.exe" coast xem $Coast $Tide $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Town) { if (-not $Out) { throw '-Town can -Out <file.png>.' }; Push-Location $root; if ($Town -eq 'map') { & "$bin\ArtGen.exe" map xem $Out town } else { & "$bin\ArtGen.exe" town xem $Town $Hour $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Mount) { if (-not $Out) { throw '-Mount can -Out <file.png>.' }; Push-Location $root; if ($Mount -eq 'map') { & "$bin\ArtGen.exe" map xem $Out mount } else { & "$bin\ArtGen.exe" mount xem $Mount $Hour $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Nether) { if (-not $Out) { throw '-Nether can -Out <file.png>.' }; Push-Location $root; if ($Nether -eq 'map') { & "$bin\ArtGen.exe" map xem $Out nether } else { & "$bin\ArtGen.exe" nether xem $Nether $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Sky) { if (-not $Out) { throw '-Sky can -Out <file.png>.' }; Push-Location $root; if ($Sky -eq 'map') { & "$bin\ArtGen.exe" map xem $Out sky } else { & "$bin\ArtGen.exe" sky xem $Sky $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Feud) { if (-not $Out) { throw '-Feud can -Out <file.png>.' }; Push-Location $root; if ($Feud -eq 'map') { & "$bin\ArtGen.exe" map xem $Out feud } else { & "$bin\ArtGen.exe" feud xem $Feud $Out }; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Soul) { Push-Location $root; & "$bin\ArtGen.exe" soul xem $Soul; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Spells) { Push-Location $root; & "$bin\ArtGen.exe" fight xem $Spells; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Beasts) { Push-Location $root; & "$bin\ArtGen.exe" walk xem $Beasts; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Title) { & "$bin\ArtGen.exe" title $Title; exit $LASTEXITCODE }
if ($Riders) { Push-Location $root; & "$bin\ArtGen.exe" ride xem $Riders; $code = $LASTEXITCODE; Pop-Location; exit $code }
if ($Gear) { if (-not $Out) { throw '-Gear can -Out <file.png>.' }; & "$bin\ArtGen.exe" gear $Gear $Out; exit $LASTEXITCODE }
if ($Moves) { & "$bin\ArtGen.exe" moves $Moves; exit $LASTEXITCODE }
if ($Self) { & "$bin\ArtGen.exe" self $Self; exit $LASTEXITCODE }
if ($Sheet) { & "$bin\ArtGen.exe" sheet $Sheet; exit $LASTEXITCODE }
& "$bin\ArtGen.exe" (Join-Path $root 'Assets\_VanDao\Art\Placeholder')
exit $LASTEXITCODE
