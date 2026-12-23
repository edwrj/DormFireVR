# Run in PowerShell 7 with Unity CLI and the project editor installed.
[CmdletBinding()]
param([switch]$Quick,[string]$Base)
$ErrorActionPreference = 'Stop'
$null = & "$PSScriptRoot/Mainline.ps1" -Base $Base
$root = (Resolve-Path "$PSScriptRoot/../..").Path
if (!(Test-Path "$root/Packages/com.unity.xr.picoxr/package.json")) { throw 'PICO 3.4.0 required. See README.md' }
$work = (New-Item -ItemType Directory -Path "$root/.utmp/Corridor-$(Get-Date -Format yyyyMMdd-HHmmss-fff)").FullName
Copy-Item -LiteralPath "$root/ProjectSettings","$root/Packages" -Recurse -Destination $work
New-Item -ItemType Directory -Path "$work/Assets" | Out-Null
Get-ChildItem -LiteralPath "$root/Assets" -Exclude '_Recovery','_Recovery.meta' | Copy-Item -Recurse -Destination "$work/Assets"
if (!(Test-Path "$work/Assets/Editor")) { New-Item -ItemType Directory -Path "$work/Assets/Editor" | Out-Null }
Copy-Item -LiteralPath "$PSScriptRoot/CorridorBuild.cs","$PSScriptRoot/WetBuild.cs" -Destination "$work/Assets/Editor"
Copy-Item -LiteralPath "$PSScriptRoot/CorridorProbe.cs","$PSScriptRoot/RoomsProbe.cs","$PSScriptRoot/SuiteCheck.cs","$root/Tools/AllRooms/StateProbe.cs","$root/Tools/AllRooms/SuiteVRCheck.cs","$root/Tools/Room416/FurnitureCheck.cs" -Destination "$work/Assets"
$null = & "$PSScriptRoot/Mainline.ps1" -Base $Base -Copy $work
unity run $work --no-tail --log-file "$work/build.log" -- -buildTarget Win64 -force-d3d11 -job-worker-count 8 -executeMethod CorridorBuild.Build
if ($LASTEXITCODE -or !(Select-String -Path "$work/build.log" -SimpleMatch 'CORRIDOR BUILD Succeeded errors=0' -Quiet)) { throw "Check $work/build.log" }
if (!(Test-Path "$work/Windows/DormBuilding_Data/level0.source")) { throw "Missing build receipt" }
Write-Host "New player: $work/Windows/DormBuilding.exe"
& "$PSScriptRoot/Regression.ps1" -Player "$work/Windows/DormBuilding.exe" -Results "$work/Tests" -Quick:$Quick
