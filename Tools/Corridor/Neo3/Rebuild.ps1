# Run with PowerShell 7 from the local DormFireVR checkout. No device changes.
param([string]$Base)
$ErrorActionPreference='Stop'
$null = & "$PSScriptRoot/../Mainline.ps1" -Base $Base
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/../../..").Path
if(!(Test-Path -LiteralPath "$root/Assets/DormFire/Scenes/DormBuilding_Corridor.unity")){throw 'Expected Tools/Corridor/Neo3 inside DormFireVR'}
$target=New-Item -ItemType Directory -Path "$root/.utmp/Neo3-$(Get-Date -Format yyyyMMdd-HHmmss)"
$d=$target.FullName
$commit='b316cb8b53e8b6d602af90e7bcc00b316eda60e1'
$src="$d/Source"
git clone --quiet --depth 1 --branch release_2.5.0 https://github.com/Pico-Developer/PICO-Unity-Integration-SDK.git $src
if($LASTEXITCODE -ne 0 -or (git -C $src rev-parse HEAD) -ne $commit){throw 'Unexpected SDK revision'}
$pkg=New-Item -ItemType Directory -Path "$d/Packages/com.unity.xr.picoxr"
Get-ChildItem -LiteralPath $src | Copy-Item -Destination $pkg.FullName -Recurse
Copy-Item -LiteralPath "$root/Packages/manifest.json","$root/Packages/packages-lock.json" -Destination "$d/Packages"
Copy-Item -LiteralPath "$root/Assets","$root/ProjectSettings" -Destination $d -Recurse
New-Item -ItemType Directory -Path "$d/Tools/keys" | Out-Null
Copy-Item -LiteralPath "$root/Tools/keys/dormfire-dev.keystore" -Destination "$d/Tools/keys"
if(!(Test-Path -LiteralPath "$d/Assets/Editor")){New-Item -ItemType Directory -Path "$d/Assets/Editor" | Out-Null}
Copy-Item -LiteralPath "$PSScriptRoot/Neo3Startup.cs" -Destination "$d/Assets"
Copy-Item -LiteralPath "$PSScriptRoot/CorridorAndroidBuild.cs" -Destination "$d/Assets/Editor"
Copy-Item -LiteralPath "$PSScriptRoot/../WetBuild.cs","$PSScriptRoot/../CorridorBuild.cs" -Destination "$d/Assets/Editor"
$hold=New-Item -ItemType Directory "$d/ExcludedDebugUI"
foreach($name in 'PXR_DebuggerPanel.prefab','PXR_PICODebugger.prefab','PXR_PicoDebuggerSO.asset'){
 foreach($ext in '','.meta'){
 $src=(Resolve-Path -LiteralPath "$d/Assets/Resources/$name$ext").Path
 if(!$src.StartsWith($d+'\Assets\Resources\') -or !$hold.FullName.StartsWith($d+'\') -or !(Test-Path -LiteralPath $src -PathType Leaf)){throw $src}
 Move-Item -LiteralPath $src -Destination $hold.FullName
 }
}

$hands='Packages/com.unity.xr.picoxr/Assets/Resources/Hand/Models'
foreach($file in 'Hand_L.fbx','Hand_R.fbx'){
 if((Get-FileHash -LiteralPath "$root/$hands/$file.meta").Hash -ne (Get-FileHash -LiteralPath "$d/$hands/$file.meta").Hash){throw 'Hand GUID changed'}
 Copy-Item -LiteralPath "$root/$hands/$file" -Destination "$d/$hands/$file"
}

$null = & "$PSScriptRoot/../Mainline.ps1" -Base $Base -Copy $d
unity run $d --no-tail --log-file "$d/compat.log" -- -buildTarget Android -nographics -job-worker-count 8 -executeMethod CorridorAndroidBuild.Build
if($LASTEXITCODE -ne 0 -or !(Select-String -Path "$d/compat.log" -SimpleMatch 'CORRIDOR APK Succeeded errors=0')){throw "See $d/compat.log"}
if(!(Test-Path "$d/Candidate-Neo3.apk.source")){throw "Missing build receipt"}
Get-FileHash -LiteralPath "$d/Candidate-Neo3.apk"




