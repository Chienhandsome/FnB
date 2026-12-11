# Làm rối 5 file của mình trong thư mục đóng gói bằng ConfuserEx (docs/briefs/chong-dich-nguoc.md).
# Công cụ không nằm trong repo: tải ConfuserEx-CLI.zip v1.6.0 (github.com/mkaring/ConfuserEx/releases),
# giải nén vào tools\release\bin\confuserex\cli.
param(
    [Parameter(Mandatory = $true)][string]$Stage,
    [string]$MapFile   # nơi giữ bảng đổi tên để đọc log lỗi của khách
)
$ErrorActionPreference = "Stop"
$Stage = (Resolve-Path -LiteralPath $Stage).Path
$cli = Join-Path $PSScriptRoot "bin\confuserex\cli\Confuser.CLI.exe"
$zip = Join-Path $PSScriptRoot "bin\confuserex\ConfuserEx-CLI.zip"
if (-not (Test-Path -LiteralPath $cli)) { throw "Chưa có ConfuserEx (xem đầu file này)." }
if ((Test-Path -LiteralPath $zip) -and
    (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne "A00DE7CDDC740F7EDB1BAAB4C6C9073553DCC88F7E873D15B7FD34DDD33753D7") {
    throw "ConfuserEx-CLI.zip không đúng bản đã dùng."
}

$out = "$Stage.obf"
if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Recurse -Force }
$project = "$Stage.crproj"
$text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "obfuscate.crproj"), [Text.Encoding]::UTF8)
[IO.File]::WriteAllText($project, $text.Replace("{STAGE}", $Stage).Replace("{OUT}", $out), (New-Object Text.UTF8Encoding($false)))

$log = & $cli -n $project
if ($LASTEXITCODE -ne 0) { $log | Select-Object -Last 25; throw "ConfuserEx thất bại." }
foreach ($name in "Kazuko_FnB.exe", "Kazuko_FnB.Services.dll", "Kazuko_FnB.Data.dll", "Kazuko_FnB.Domain.dll", "Kazuko_FnB.Infrastructure.dll") {
    Copy-Item -LiteralPath (Join-Path $out $name) -Destination (Join-Path $Stage $name) -Force
}
$map = Join-Path $out "symbols.map"
if ($MapFile -and (Test-Path -LiteralPath $map)) { Copy-Item -LiteralPath $map -Destination $MapFile -Force }
Remove-Item -LiteralPath $out -Recurse -Force
Remove-Item -LiteralPath $project
"Đã làm rối"
