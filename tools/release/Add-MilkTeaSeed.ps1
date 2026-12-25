# Thêm dữ liệu mẫu quán trà sữa vào một bản CHÉP của TEMPLATE.FDB lúc đóng bộ cài Kivaro Trà Sữa
# (docs/specs/kivaro-tra-sua/tach-vo.md). Chỉ thêm dòng và ẩn menu, không đổi cấu trúc. Chạy lại không thêm trùng.
param(
    [Parameter(Mandatory = $true)][string]$Database,
    [Parameter(Mandatory = $true)][string]$AppDir   # thư mục có fbembed.dll và FirebirdClient
)
$ErrorActionPreference = "Stop"
$Database = (Resolve-Path -LiteralPath $Database).Path
$AppDir = (Resolve-Path -LiteralPath $AppDir).Path

# fbembed.dll là 32-bit.
if ([IntPtr]::Size -eq 8) {
    & "$env:WINDIR\SysWOW64\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass `
        -File $PSCommandPath -Database $Database -AppDir $AppDir
    exit $LASTEXITCODE
}
if ($Database -like "*\POS TAP\*") { throw "Không sửa DB gốc trong POS TAP. Hãy chép ra chỗ khác." }

$env:PATH = "$AppDir;$env:PATH"
[Environment]::CurrentDirectory = $AppDir
Add-Type -Path (Join-Path $AppDir "FirebirdSql.Data.FirebirdClient.dll")

$connection = New-Object FirebirdSql.Data.FirebirdClient.FbConnection("ServerType=1;User=SYSDBA;Password=masterkey;Charset=UTF8;Pooling=false;Database=$Database;ClientLibrary=$(Join-Path $AppDir 'fbembed.dll')")
$connection.Open()
$transaction = $connection.BeginTransaction()

function Invoke-Sql([string]$sql, [hashtable]$values = @{}, [switch]$Scalar) {
    $command = $connection.CreateCommand()
    $command.Transaction = $transaction
    $command.CommandText = $sql
    foreach ($key in $values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $values[$key]) }
    if ($Scalar) { return $command.ExecuteScalar() }
    return $command.ExecuteNonQuery()
}
function Add-Row([string]$table, [hashtable]$row) {
    if ([int](Invoke-Sql "SELECT COUNT(*) FROM $table WHERE ID = @ID" @{ ID = $row.ID } -Scalar) -gt 0) { return }
    $row.STATUS = 30
    $row.USERCREATEDID = $userId
    $row.TIMECREATED = $now
    $columns = @($row.Keys)
    [void](Invoke-Sql "INSERT INTO $table ($($columns -join ', ')) VALUES ($(($columns | ForEach-Object { "@$_" }) -join ', '))" $row)
}
function Get-SeedId([int]$group, [int]$number) { "7ea50000-{0:x4}-4000-8000-{1:x12}" -f $group, $number }

try {
    $now = Get-Date -Format "yyyy-MM-dd HH:mm:ss" | Get-Date
    $cup = Invoke-Sql "SELECT FIRST 1 ID FROM DDONVITINH WHERE NAME = 'ly' AND STATUS = 30" -Scalar
    if (-not $cup) { throw "TEMPLATE.FDB không có đơn vị tính 'ly'." }
    $userId = Invoke-Sql "SELECT USERCREATEDID FROM DDONVITINH WHERE ID = @ID" @{ ID = $cup } -Scalar

    # Bàn ẩn cho đơn bán tại quầy: 30 đơn chờ cùng lúc (nghiep-vu.md).
    $area = Get-SeedId 1 1
    Add-Row "DKHUVUC" @{ ID = $area; NAME = "Tại quầy"; PARENTID = ""; PARENTDIR = ""; AUTOID = 1; SORTORDER = "ZZZZ"; DGIAMATHANGID = "0"; TIENMOBAN = 0; DONGIA = 0; CACHTINHGIO = 0 }
    foreach ($i in 1..30) {
        Add-Row "DBAN" @{ ID = (Get-SeedId 2 $i); NAME = ("Quầy {0:00}" -f $i); DKHUVUCID = $area; DONGIA = 0; CACHTINHGIO = 0; TIENMOBAN = 0 }
    }

    $groups = "Trà sữa", "Trà trái cây", "Topping"
    foreach ($i in 1..$groups.Count) {
        Add-Row "DNHOMMATHANG" @{ ID = (Get-SeedId 3 $i); NAME = $groups[$i - 1]; CODE = ""; DLOAIDOID = "1"; PARENTID = ""; PARENTDIR = ""; SORTORDER = "ZZZZ"; AUTOID = $i }
    }

    # Mỗi size là một mặt hàng. Giá chỉ là ví dụ để quán sửa lại.
    $products = @(
        @(1, "Trà sữa truyền thống M", 25000), @(1, "Trà sữa truyền thống L", 32000),
        @(1, "Trà sữa ô long M", 28000), @(1, "Trà sữa ô long L", 35000),
        @(2, "Trà đào cam sả M", 30000), @(2, "Trà đào cam sả L", 37000),
        @(3, "Trân châu đen", 5000), @(3, "Trân châu trắng", 7000), @(3, "Thạch dừa", 5000), @(3, "Pudding trứng", 8000)
    )
    foreach ($i in 1..$products.Count) {
        $group, $name, $price = $products[$i - 1]
        Add-Row "DMATHANG" @{
            ID = (Get-SeedId 4 $i); CODE = ("TS{0:00}" -f $i); NAME = $name; DNHOMMATHANGID = (Get-SeedId 3 $group); DDONVITINHID = $cup
            GIANHAP = 0; GIAVON = 0; GIABAN = $price; GIABAN2 = $price; GIABAN3 = $price; GIABAN4 = $price
            TONTOITHIEU = 0; QUYDOI = 0; THEOCAN = 0; DLOAIMATHANGID = "1"; TAMKHOA = 0; GIATHEOTHOIGIA = 0
        }
    }

    # Quán trà sữa không dùng: đặt bàn, báo giá, khách đặt hàng (Chiến duyệt 25/12, Q2).
    foreach ($menu in "Theo dõi đặt phòng", "Báo giá bán hàng", "Khách đặt hàng") {
        if ((Invoke-Sql "UPDATE SMENU SET STATUS = 0 WHERE NAME = @NAME" @{ NAME = $menu }) -ne 1) { throw "Không thấy đúng một menu '$menu'." }
    }
    $transaction.Commit()
}
catch { $transaction.Rollback(); throw }
finally { $connection.Dispose() }
"Đã thêm dữ liệu mẫu trà sữa vào $Database"
