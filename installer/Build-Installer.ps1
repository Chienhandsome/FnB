# Build bộ cài Kivaro FnB: MSBuild Release (x86 qua Prefer32Bit) rồi Inno Setup.
# Cách dùng: .\installer\Build-Installer.ps1 [-SkipBuild]
# Kết quả: installer\Output\KivaroFnB-Setup-<phiên bản>.exe
# Số phiên bản lấy từ tệp exe vừa build; muốn đổi thì sửa AppVersion.Number trong Kazuko_FnB.UI\Properties\AssemblyInfo.cs.
param(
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

# Đóng gói từ một bản chép: dọn mã app gốc trong TEMPLATE.FDB, không đụng thư mục build.
$release = Join-Path $root "Kazuko_FnB\Kazuko_FnB.UI\bin\Release"
$Version = (Get-Item -LiteralPath (Join-Path $release "Kazuko_FnB.exe")).VersionInfo.ProductVersion
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Số phiên bản trong Kazuko_FnB.exe không đúng dạng a.b.c: '$Version'." }
$stage = Join-Path $PSScriptRoot "Output\stage"
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item -Path (Join-Path $release "*") -Destination $stage -Recurse -Force -Exclude "*.pdb", "*.log", "*.dat", "*.gbk"
& (Join-Path $root "tools\release\Clear-TemplateCode.ps1") -Database (Join-Path $stage "Data\TEMPLATE.FDB") -AppDir $stage
if ($LASTEXITCODE -ne 0) { throw "Dọn TEMPLATE.FDB thất bại." }
# Làm rối mã của mình. Giữ bảng đổi tên theo từng phiên bản để đọc log lỗi khách gửi về.
& (Join-Path $root "tools\release\Protect-Release.ps1") -Stage $stage `
    -MapFile (Join-Path $PSScriptRoot "Output\symbols-$Version.map")

$iscc = @(
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe"),
    (Join-Path ${env:ProgramFiles(x86)} "Inno Setup 6\ISCC.exe"),
    (Join-Path $env:ProgramFiles "Inno Setup 6\ISCC.exe")
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Chưa cài Inno Setup 6 (winget install JRSoftware.InnoSetup)." }

& $iscc "/DAppVersion=$Version" "/DSourceDir=$stage" (Join-Path $PSScriptRoot "KivaroFnB.iss")
if ($LASTEXITCODE -ne 0) { throw "Inno Setup thất bại." }
Get-ChildItem (Join-Path $PSScriptRoot "Output\KivaroFnB-Setup-$Version.exe") | Select-Object FullName, Length
