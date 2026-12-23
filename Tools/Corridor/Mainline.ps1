#requires -Version 7.0
# Run from the checkout, never from a copied Unity project. Read-only unless -Advance is given.
[CmdletBinding()]
param(
    [switch]$Products,
    [switch]$WindowsOnly,
    [string]$Copy,
    [string]$Base,
    [ValidatePattern('^Building[A-Za-z0-9_-]+$')][string]$Advance
)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
$root=(Resolve-Path "$PSScriptRoot/../..").Path
$manifest="$root/Documentation/Mainline.json"
$scene='Assets/DormFire/Scenes/DormBuilding_Corridor.unity'
if(!(Test-Path "$root/.git") -or $root -match '[\\/]\.utmp[\\/]'){throw 'Run from the DormFireVR checkout.'}
function Get-DormDigest([string]$path) {
    $stream=[IO.File]::OpenRead($path)
    try { return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
    finally { $stream.Dispose() }
}
function Get-DormTree([string]$dir,[string]$folder) {
    [string[]]$names=foreach($f in [IO.Directory]::EnumerateFiles("$dir/$folder",'*','AllDirectories')){
        [IO.Path]::GetRelativePath($dir,$f).Replace('\','/')
    }
    [Array]::Sort($names,[StringComparer]::Ordinal)
    $text=[Text.StringBuilder]::new()
    foreach($name in $names){
        [void]$text.Append($name).Append(' ').Append((Get-DormDigest "$dir/$name")).Append([char]10)
    }
    return [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($text.ToString())))
}
function Test-DormReceipt([string]$path,[string]$expected) {
    $lines=[IO.File]::ReadAllLines("$path.source")
    if($lines.Length -ne 2 -or $lines[0] -ne $expected -or $lines[1] -ne (Get-DormDigest $path)){
        throw "Different build inputs or changed product: $path"
    }
}
$before=Get-DormDigest $manifest
$current=Get-Content -LiteralPath $manifest -Raw -Encoding utf8 | ConvertFrom-Json
if($current.Scene -ne $scene){throw 'Scene differs from the build entry point.'}
if($Base -and $Base -ne $current.Source){throw 'Mainline advanced. Reconcile your changes on the new version first.'}
$source=Get-DormTree $root 'Assets/DormFire'
if($source -ne $current.Source -and !$Base){
    throw "Source drift. Inspect local changes before building. Expected $($current.Source), found $source."
}
if($Copy -and (Get-DormTree (Resolve-Path -LiteralPath $Copy).Path 'Assets/DormFire') -ne $source){
    throw "Stale Unity copy: $Copy"
}
if($WindowsOnly -and !$Advance -and !$Products){throw 'Use -WindowsOnly with -Advance or -Products.'}
if($Advance -or $Products){
    $checkApk = !$WindowsOnly -and ($Advance -or $null -ne $current.Android -or $null -ne $current.ApkSHA256)
    $version=if($Advance){$Advance}else{$current.Version}
    $win="Builds/Windows/$version"
    $apk="Builds/Android/$version-Neo3.apk"
    $level="$win/DormBuilding_Data/level0"
    Test-DormReceipt "$root/$level" $source
    if($checkApk){Test-DormReceipt "$root/$apk" $source}
    if(!(Test-Path -LiteralPath "$root/$win/DormBuilding.exe")){throw 'Missing player.'}
    $next=[ordered]@{
        Version=$version
        Scene=$scene
        SceneSHA256=Get-DormDigest "$root/$scene"
        Source=$source
        Windows="$win/DormBuilding.exe"
        WindowsDataSHA256=Get-DormTree "$root/$win" 'DormBuilding_Data'
        ExeSHA256=Get-DormDigest "$root/$win/DormBuilding.exe"
        Android=if($checkApk){$apk}else{$null}
        ApkSHA256=if($checkApk){Get-DormDigest "$root/$apk"}else{$null}
    }
    if($Advance){
        if(!$Base -or $version -eq $current.Version){throw 'Use the original -Base fingerprint and a new version name.'}
        $lock=[IO.File]::Open("$root/.utmp/mainline.lock",'OpenOrCreate','ReadWrite','None')
        try {
            if((Get-DormDigest $manifest) -ne $before -or (Get-DormTree $root 'Assets/DormFire') -ne $source){
                throw 'Mainline changed during verification.'
            }
            $next | ConvertTo-Json | Set-Content -LiteralPath "$manifest.new" -Encoding utf8
            [IO.File]::Move("$manifest.new",$manifest,$true)
            $current=[pscustomobject]$next
        } finally { $lock.Dispose() }
    } else {
        foreach($key in $next.Keys){
            if($WindowsOnly -and $key -in 'Android','ApkSHA256'){continue}
            if($next[$key] -ne $current.$key){throw "Product drift: $key"}}
    }
}
if(!$Base -and $current.SceneSHA256 -ne (Get-DormDigest "$root/$scene")){throw 'Incorrect scene.'}
if($source -ne $current.Source){Write-Host "Candidate source $source based on $($current.Version)"}
$current
