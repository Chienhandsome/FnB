# Build bộ cài KAZUKO F&B: MSBuild Release (x86 qua Prefer32Bit) rồi Inno Setup.
# Cách dùng: .\installer\Build-Installer.ps1 [-Version 1.0.0] [-SkipBuild]
# Kết quả: installer\Output\KazukoFnB-Setup-<Version>.exe
param(
    [string]$Version = "1.0.0",
    [switch]$SkipBuild
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

# Tắt app đang chạy từ thư mục build, nếu không DLL bị khóa.
Get-Process Kazuko_FnB -ErrorAction SilentlyContinue |
    Where-Object { $_.Path -like "$root\Kazuko_FnB\*" } | Stop-Process -Force

if (-not $SkipBuild) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    $msbuild = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
    if (-not $msbuild) { throw "Không tìm thấy MSBuild (cài Visual Studio)." }
    & $msbuild (Join-Path $root "Kazuko_FnB\Kazuko_FnB.UI\Kazuko_FnB.UI.csproj") `
        -p:Configuration=Release -p:Platform=AnyCPU -restore -v:m -nologo
    if ($LASTEXITCODE -ne 0) { throw "Build thất bại." }
}

$iscc = @(
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Chưa cài Inno Setup 6 (winget install JRSoftware.InnoSetup)." }

& $iscc "/DAppVersion=$Version" (Join-Path $PSScriptRoot "KazukoFnB.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup thất bại." }
Get-ChildItem (Join-Path $PSScriptRoot "Output\KazukoFnB-Setup-$Version.exe") | Select-Object FullName, Length
