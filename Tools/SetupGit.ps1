# 配置本仓库的 Git（SmartMerge + 身份检查）
# 用法： pwsh -File Tools/SetupGit.ps1
[CmdletBinding()]
param(
    [string]$UnityYamlMerge = 'D:\edit\6000.3.21f1\Editor\Data\Tools\UnityYAMLMerge.exe',
    [string]$UserName,
    [string]$UserEmail
)

$ErrorActionPreference = 'Stop'
$git = 'D:\Tools\git\cmd\git.exe'
if (-not (Test-Path $git)) { $git = (Get-Command git).Source }
$repo = Split-Path -Parent $PSScriptRoot

Push-Location $repo
try {
    # 1) Unity SmartMerge：解决 *.unity / *.prefab / *.asset 的合并冲突
    if (Test-Path $UnityYamlMerge) {
        $exe = $UnityYamlMerge -replace '\\', '/'
        & $git config merge.unityyamlmerge.name 'Unity SmartMerge'
        & $git config merge.unityyamlmerge.driver "`"$exe`" merge -p %O %B %A %P"
        Write-Host "[git] unityyamlmerge -> $UnityYamlMerge" -ForegroundColor Green
    } else {
        Write-Warning "找不到 UnityYAMLMerge：$UnityYamlMerge（*.unity 冲突需手工解）"
    }

    # 2) 仓库级身份（全局没配时用）
    $name = & $git config --get user.name
    if (-not $name) {
        $name = if ($UserName) { $UserName } else { $env:USERNAME }
        & $git config user.name $name
        Write-Host "[git] user.name = $name" -ForegroundColor Yellow
    }
    $email = & $git config --get user.email
    if (-not $email) {
        $email = if ($UserEmail) { $UserEmail } else { "$env:USERNAME@users.noreply.github.com" }
        & $git config user.email $email
        Write-Host "[git] user.email = $email" -ForegroundColor Yellow
    }

    # 3) 常用设置（与全局一致，仓库内可覆盖）
    & $git config core.autocrlf false
    & $git config core.longpaths true
    & $git config core.quotepath false

    Write-Host ""
    & $git config --local --list
} finally {
    Pop-Location
}
