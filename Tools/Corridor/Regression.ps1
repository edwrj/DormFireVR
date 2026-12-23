# PowerShell 7. Tests the Corridor development player with its opt-in probes.
[CmdletBinding()]
param(
    [string]$Player,
    [string]$Results = "$PSScriptRoot/../../Builds/Regression/$(Get-Date -Format yyyyMMdd-HHmmss-fff)",
    [switch]$Quick
)
$ErrorActionPreference = 'Stop'
if (!$Player) {
    $current = & "$PSScriptRoot/Mainline.ps1" -Products -WindowsOnly
    $Player = "$PSScriptRoot/../../$($current.Windows)"
}
$exe = (Resolve-Path -LiteralPath $Player).Path
$folder = (New-Item -ItemType Directory -Path $Results).FullName
$cases = @(
    @('suiteCheck','SUITE',60),
    @('stateProbe','STATE',23),
    @('furnitureCheck','FIXTURE',81),
    @('corridorProbe','HALL',293),
    @('roomsProbe','ROOMTEST',67),
    @('porchStart','HALL',7),
    @('landingStart','HALL',3),
    @('kaiwuEntrance','HALL',6),
    @('bridgeStart','HALL',10),
    @('flightCheck','HALL',30),
    @('axisCheck','HALL',11),
    @('courtStart','HALL',12)
)
$failures = 0
foreach ($case in $cases) {
    $name,$key,$min = $case
    if ($Quick -and $name -ne 'suiteCheck') { continue }
    $log = Join-Path $folder "$name.log"
    $arguments = @('-batchmode','-force-d3d11',"-$name",'-logFile',('"' + $log + '"'))
    if ($name -in 'porchStart','landingStart','kaiwuEntrance','bridgeStart','courtStart') { $arguments += '-corridorProbe' }
    if ($name -eq 'axisCheck') { $arguments += '-corridorProbe','-porchStart' }
    if ($name -eq 'flightCheck') { $arguments += '-corridorProbe','-bridgeStart' }
    $process = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden -PassThru -ArgumentList $arguments
    $done = $process.WaitForExit(300000)
    if (!$done) { $process.Kill(); $process.WaitForExit() }
    $lines = if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log } else { @() }
    $end = @($lines -match "^$key END ")
    $passed = @($lines -match "^$key PASS ").Count
    $valid = $done -and $process.ExitCode -eq 0 -and $end.Count -eq 1 -and
        $end[0] -match "^$key END checks=$passed failures=0( |$)" -and $passed -ge $min -and
        !($lines -match "^$key FAIL |Exception:|^Crash!!!")
    if ($name -eq 'roomsProbe') { $valid = $valid -and $end[0] -match 'anchors=320 entered=320( |$)' }
    $status = if ($valid) { 'PASS' } else { $failures++; 'FAIL' }
    "$status $name exit=$($process.ExitCode) completed=$done $end" | Tee-Object -FilePath "$folder/summary.txt" -Append
}
if ($failures) { throw "$failures suite(s) failed. See $folder" }
