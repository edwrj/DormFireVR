#requires -Version 7.0
# Checks the archived version and both original receipts. -Rehearse creates a
# new sibling project only. The checkout and its Mainline.json remain read-only.
[CmdletBinding()]
param([switch]$Rehearse)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Resolve-Path -LiteralPath "$PSScriptRoot/../..").Path
$vault=Join-Path (Split-Path -Parent $root) 'DormFireVR-Backups'
$archive=(Resolve-Path -LiteralPath "$vault/BuildingNatural606-before-Campus").Path
$natural='D751BFB8C652A5C3D35DFE1981F6E39B68F11819618FD4AE05DC0AA2B60A63EA'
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
if((Get-RoomTreeHash $saved) -ne $natural){throw 'Archive has diverged'}
foreach($p in 'Builds/Windows/BuildingNatural606/DormBuilding_Data/level0','Builds/Android/BuildingNatural606-Neo3.apk'){
    $receipt=Get-Content -LiteralPath "$root/$p.source"
    if($receipt[0] -ne $natural -or $receipt[1] -ne (Get-RoomFileHash "$root/$p")){throw "Check $p"}
}
Write-Host "Verified $($saved.Count) original assets and both BuildingNatural606 releases."
if(!$Rehearse){return}
$out=Join-Path $vault ('BuildingNatural606-Rehearsal-'+(Get-Date -Format yyyyMMdd-HHmmss-fff))
New-Item -ItemType Directory -Path "$out/Assets" | Out-Null
Copy-Item -LiteralPath "$archive/Assets/DormFire","$archive/Assets/DormFire.meta" -Recurse -Destination "$out/Assets"
foreach($name in 'Assets/Samples','Assets/Resources','Assets/XR','Assets/XRI',
        'Assets/Samples.meta','Assets/Resources.meta','Assets/XR.meta','Assets/XRI.meta','Packages','ProjectSettings'){
    Copy-Item -LiteralPath "$root/$name" -Recurse -Destination "$out/$name"
}
if((Get-RoomTreeHash (Get-RoomInventory $out)) -ne $natural){throw "Incomplete copy at $out"}
Write-Host 'Verified independent Unity rehearsal'
$out
