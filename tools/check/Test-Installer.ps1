<#
Kiểm quy trình cài/gỡ của bộ cài Inno Setup: chụp trạng thái máy trước, sau cài, sau gỡ; so sánh.
Dùng: tools\check\Test-Installer.ps1 -Installer <Setup.exe> [-InstallDir <thư mục thử>] [-Watch <thư mục dữ liệu cần theo dõi>]
Kết quả: ĐẠT khi sau khi gỡ không còn gì khác trạng thái trước (trừ mục khai báo -Allow).
Chạy khi tài khoản Windows này chưa có CSDL: có CSDL thì trình gỡ hỏi tài khoản quản trị và chờ người bấm.
Chạy trên máy thật: bộ cài thay đổi registry/tường lửa; dữ liệu thật nên sao lưu trước.
#>
param(
    [Parameter(Mandatory)][string]$Installer,
    [string]$InstallDir = 'D:\Working\fnb-agy-work\installer-test',
    [string[]]$Watch = @(("Kivaro FnB", "Kivaro Tra Sua" | ForEach-Object { "$env:ProgramData\$_"; "$env:LOCALAPPDATA\$_"; "$env:APPDATA\$_" })),
    [string[]]$Allow = @(),
    [string]$OutDir = (Join-Path ([IO.Path]::GetTempPath()) 'installer-test')
)
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $OutDir | Out-Null

function Get-Snapshot([string]$path) {
    $r = New-Object System.Collections.Generic.List[string]
    foreach ($p in 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall',
                   'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall',
                   'HKCU:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall') {
        if (Test-Path $p) { Get-ChildItem $p | ForEach-Object { $x = Get-ItemProperty $_.PSPath; $r.Add("REG $($_.PSChildName) | $($x.DisplayName) | $($x.DisplayVersion)") } }
    }
    foreach ($d in 'C:\Program Files', 'C:\Program Files (x86)', $env:ProgramData, $env:LOCALAPPDATA, "$env:LOCALAPPDATA\Programs", $env:APPDATA,
                   'C:\Users\Public\Desktop', "$env:USERPROFILE\Desktop", "$env:ProgramData\Microsoft\Windows\Start Menu\Programs",
                   "$env:APPDATA\Microsoft\Windows\Start Menu\Programs") {
        if (Test-Path $d) { Get-ChildItem $d -Force -ErrorAction SilentlyContinue | ForEach-Object { $r.Add("DIR $($_.FullName)") } }
    }
    Get-Service | ForEach-Object { $r.Add("SVC $($_.Name)") }
    Get-ScheduledTask | ForEach-Object { $r.Add("TASK $($_.TaskPath)$($_.TaskName)") }
    Get-NetFirewallRule -ErrorAction SilentlyContinue | ForEach-Object { $r.Add("FW $($_.DisplayName) | $($_.Direction)") }
    foreach ($w in $Watch) {   # dữ liệu cần theo dõi: tên + kích thước + giờ sửa từng file
        if (Test-Path $w) { Get-ChildItem $w -Recurse -File -Force -ErrorAction SilentlyContinue | ForEach-Object { $r.Add("WATCH $($_.FullName) | $($_.Length) | $($_.LastWriteTimeUtc.Ticks)") } }
    }
    $r | Sort-Object | Set-Content $path -Encoding utf8
}
function Show-Diff($a, $b) {
    Compare-Object (Get-Content $a) (Get-Content $b) | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }
}

if (-not (Test-Path $Installer)) { throw "Không thấy bộ cài: $Installer" }
Write-Host "Bộ cài: $Installer"
Write-Host ("SHA-256: " + (Get-FileHash $Installer).Hash)
Write-Host ("Chữ ký số: " + (Get-AuthenticodeSignature $Installer).Status)

Get-Snapshot "$OutDir\1-truoc.txt"
$p = Start-Process $Installer -PassThru -Wait -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=$OutDir\cai.log", "/DIR=$InstallDir"
Write-Host "Cài: mã thoát $($p.ExitCode)"
if ($p.ExitCode -ne 0) { throw "Cài lỗi, xem $OutDir\cai.log" }
Get-Snapshot "$OutDir\2-sau-cai.txt"
Write-Host "--- Thay đổi do CÀI ---"; Show-Diff "$OutDir\1-truoc.txt" "$OutDir\2-sau-cai.txt"

$un = Join-Path $InstallDir 'unins000.exe'
if (-not (Test-Path $un)) { throw "Không thấy $un sau khi cài" }
$p = Start-Process $un -PassThru -Wait -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=$OutDir\go.log"
Write-Host "Gỡ: mã thoát $($p.ExitCode)"
Start-Sleep 5
Get-Snapshot "$OutDir\3-sau-go.txt"
$left = Show-Diff "$OutDir\1-truoc.txt" "$OutDir\3-sau-go.txt" | Where-Object { $l = $_; -not ($Allow | Where-Object { $l -like "*$_*" }) }
if (Test-Path $InstallDir) { $left += "+ còn thư mục cài đặt $InstallDir" }
Write-Host "--- Còn sót / thay đổi sau GỠ ---"
if ($left) { $left; Write-Host "KẾT QUẢ: KHÔNG ĐẠT"; exit 1 } else { Write-Host "(không có)"; Write-Host "KẾT QUẢ: ĐẠT" }
Write-Host "Log: $OutDir"
