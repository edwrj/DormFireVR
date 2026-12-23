#requires -Version 7
# Prepare the two source projections for WestGate.Install in a verified Win64 copy.
# The original stays outside Assets, only individual surface samples ship.
param([Parameter(Mandatory)][string]$Panorama,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$source=(Resolve-Path -LiteralPath $Panorama).Path
$work=(New-Item -ItemType Directory -Force -Path $Output).FullName
$env:WEST_WORK=$work
# Wrap the equirectangular source around the vertical axis. Keep the entrance centered.
& ffmpeg -loglevel error -i $source -vf 'v360=e:flat:yaw=3.45:h_fov=120:v_fov=81.786:w=8640:h=4320:interp=lanczos,crop=8640:2400:0:720' -frames:v 1 -y "$work/face.png"
if($LASTEXITCODE){throw 'West facade projection failed'}
& ffmpeg -loglevel error -i $source -vf 'v360=e:flat:yaw=3.45:pitch=-90:h_fov=135:v_fov=135:w=1440:h=1440:interp=lanczos' -q:v 1 -frames:v 1 -y "$work/paving.jpg"
if($LASTEXITCODE){throw 'Ground projection failed'}
Write-Host "WEST_WORK=$work"
