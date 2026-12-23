#requires -Version 7.0
# Checks the archived version and both original receipts. -Rehearse creates a
# new sibling project only. The checkout and its Mainline.json remain read-only.
[CmdletBinding()]
param([switch]$Rehearse)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/../..").Path
$vault=Join-Path (Split-Path -Parent $root) 'DormFireVR-Backups'
$archive=(Resolve-Path -LiteralPath "$vault/BuildingFlightStick-before-Natural606").Path
$stick='957A30D13FDDDA0841E93CF446518967B229C24C94046C6BB03FD07E4D808EC9'
$natural='D751BFB8C652A5C3D35DFE1981F6E39B68F11819618FD4AE05DC0AA2B60A63EA'
$scene='Assets/DormFire/Scenes/DormBuilding_Corridor.unity'
function Get-RoomFileHash([string]$File) {
    (Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash
}
function Get-RoomInventory([string]$Directory) {
    $h=@{}
    foreach($file in [IO.Directory]::EnumerateFiles("$Directory/Assets/DormFire",'*','AllDirectories')){
        $name=[IO.Path]::GetRelativePath($Directory,$file).Replace('\','/')
        $h.Add($name,(Get-RoomFileHash $file))
    }
    $h
}
function Get-RoomTreeHash([hashtable]$Inventory) {
    [string[]]$names=$Inventory.Keys
    [Array]::Sort($names,[StringComparer]::Ordinal)
    $text=[Text.StringBuilder]::new()
    foreach($name in $names) {
        [void]$text.Append($name).Append(' ').Append($Inventory[$name]).Append([char]10)
    }
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($text.ToString())))
}
$saved=Get-RoomInventory $archive
if((Get-RoomTreeHash $saved) -ne $stick){throw 'Archived assets do not match BuildingFlightStick.'}
foreach($p in 'Builds/Windows/BuildingFlightStick/DormBuilding_Data/level0','Builds/Android/BuildingFlightStick-Neo3.apk'){
    $receipt=Get-Content -LiteralPath "$root/$p.source"
    if($receipt.Count -ne 2 -or $receipt[0] -ne $stick -or $receipt[1] -ne (Get-RoomFileHash "$root/$p")){
        throw "Original receipt mismatch for $p"
    }
}
$tools=@{
    'SuiteCheck.cs'='FCAB06620CD28309CE3D66A5E884A506224FCE533328D128224D149BA4D563F6'
    'RoomsProbe.cs'='74EE7D07BF9AA2BDCBEF71A6CD1C43C1615E5A998FFE88BB0710B49EDF5E52EB'
}
foreach($file in $tools.Keys){
    if((Get-RoomFileHash "$archive/$file") -ne $tools[$file]){throw "Changed archive: $file"}
}
Write-Host "BuildingFlightStick   $($saved.Count) files   $stick"
Write-Host 'Verified archived assets, probes and original Windows level0 / Neo3 APK receipts.'
$live=Get-RoomInventory $root
if((Get-RoomTreeHash $live) -ne $natural){
    throw 'Work has moved on. Compare new changes before preparing a rollback.'
}
# Demonstrate that only the scene and the new asset folder differ. A rehearsal
# reads every other file from the current checkout, including both flight scripts.
$plan=@{}
foreach($k in $live.Keys) {
    if($k.StartsWith('Assets/DormFire/Natural606/') -or $k -eq 'Assets/DormFire/Natural606.meta'){continue}
    $plan[$k]=if($k -eq $scene){$saved[$k]}else{$live[$k]}
}
if((Get-RoomTreeHash $plan) -ne $stick){throw 'Unexpected differences between builds.'}
Write-Host "Verified reverse change: original scene plus $($live.Count-$plan.Count) omitted files."
if(!$Rehearse){return}
$out=Join-Path $vault ('BuildingFlightStick-Rehearsal-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
New-Item -ItemType Directory -Path $out | Out-Null
foreach($k in $plan.Keys){
    $from=if($k -eq $scene){$archive}else{$root}
    $dst=Join-Path $out $k
    [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dst))
    [IO.File]::Copy((Join-Path $from $k),$dst,$false)
}
foreach($name in 'Assets/DormFire.meta','Assets/Samples','Assets/Resources','Assets/XR','Assets/XRI',
        'Assets/Samples.meta','Assets/Resources.meta','Assets/XR.meta','Assets/XRI.meta','Packages','ProjectSettings'){
    Copy-Item -LiteralPath "$root/$name" -Recurse -Destination "$out/$name"
}
New-Item -ItemType Directory -Path "$out/Tools/Corridor" | Out-Null
foreach($file in $tools.Keys){Copy-Item -LiteralPath "$archive/$file" -Destination "$out/Tools/Corridor"}
$rebuilt=Get-RoomInventory $out
if((Get-RoomTreeHash $rebuilt) -ne $stick){throw "Incomplete copy at $out"}
Write-Host "Restored and verified $($rebuilt.Count) files in an independent Unity project."
$out
