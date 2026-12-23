<#
.SYNOPSIS
  DormFireVR — 用 PowerShell 7 调 Unity 6 批量模式构建 PICO Neo 3 的 Android APK。

.DESCRIPTION
  只做一件事：把 Unity 的构建入口（DormFire.EditorTools.BuildScript.Build）以批处理方式跑起来，
  并把 Unity 日志落到 Logs/。构建参数与产物路径见 BUILDING_SPEC.md。

.EXAMPLE
  pwsh -File Tools/Build.ps1
  pwsh -File Tools/Build.ps1 -Setup          # 先跑一遍工程配置再构建
  pwsh -File Tools/Build.ps1 -ApkPath D:\tmp\test.apk
#>
[CmdletBinding()]
param(
    [string]$UnityExe = 'D:\edit\6000.3.21f1\Editor\Unity.exe',
    [string]$ProjectPath = (Split-Path -Parent $PSScriptRoot),
    [string]$ApkPath,
    [switch]$Setup
)

$ErrorActionPreference = 'Stop'

if ($PSVersionTable.PSVersion.Major -lt 7) {
    throw "需要 PowerShell 7+（当前 $($PSVersionTable.PSVersion)）"
}
if (-not (Test-Path $UnityExe)) { throw "找不到 Unity: $UnityExe" }

$ProjectPath = (Resolve-Path $ProjectPath).Path
$logDir = Join-Path $ProjectPath 'Logs'
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'

function Invoke-Unity {
    param([string]$Method, [string]$LogName)

    $log = Join-Path $logDir $LogName
    $unityArgs = @(
        '-batchmode', '-quit', '-nographics',
        '-projectPath', $ProjectPath,
        '-buildTarget', 'Android',
        '-executeMethod', $Method,
        '-logFile', $log
    )
    if ($ApkPath) { $env:DORMFIRE_APK = $ApkPath }

    Write-Host "[DormFire] $Method -> $log" -ForegroundColor Cyan
    # Unity.exe 是 GUI 子系统程序，用 `&` 拿不到可靠的 $LASTEXITCODE，改用 Start-Process -Wait 取 ExitCode
    $proc = Start-Process -FilePath $UnityExe -ArgumentList $unityArgs -PassThru -Wait
    $code = $proc.ExitCode
    Remove-Item Env:\DORMFIRE_APK -ErrorAction SilentlyContinue
    Write-Host "[DormFire] exit=$code log=$log"

    $errs = if (Test-Path $log) { Select-String -Path $log -Pattern 'error CS|BUILD_FAILED|BuildFailedException' } else { @() }
    if ($code -ne 0 -or $errs) {
        if ($errs) { $errs | Select-Object -First 15 | ForEach-Object { Write-Host "  $($_.Line.Trim())" -ForegroundColor Red } }
        throw "Unity 执行失败（exit=$code），详见 $log"
    }
    return $code
}

if ($Setup) { Invoke-Unity -Method 'DormFire.EditorTools.DormFireSetup.Run' -LogName "setup-$stamp.log" | Out-Null }
Invoke-Unity -Method 'DormFire.EditorTools.BuildScript.Build' -LogName "build-$stamp.log" | Out-Null

Get-ChildItem (Join-Path $ProjectPath 'Builds\Android') -Filter *.apk -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1 |
    ForEach-Object { Write-Host "[DormFire] APK: $($_.FullName) ($([math]::Round($_.Length/1MB,1)) MB)" -ForegroundColor Green }


