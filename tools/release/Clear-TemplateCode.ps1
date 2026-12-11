# Xóa mã nguồn app gốc trong một bản CHÉP của TEMPLATE.FDB trước khi đóng bộ cài (docs/briefs/chong-dich-nguoc.md).
# Chỉ xóa nội dung cột, không đổi cấu trúc; backup rồi restore để dữ liệu cũ không còn sót trong file.
# Không chạy trên DB đang dùng chung với app gốc: app gốc cần các cột này.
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

$columns = @{
    SFORM      = "CODE", "CLIENTCODE", "SERVERCODE", "TSCODE", "DESIGNCODE", "TSDESIGNCODE"
    STABLEDESC = "CODE", "CLIENTCODE", "SERVERCODE", "TSCODE", "DESIGNCODE", "TSDESIGNCODE"
    SREPORT    = "CODE", "CLIENTCODE", "SERVERCODE", "SQL"
}
function Get-ConnectionString([string]$path) {
    "ServerType=1;User=SYSDBA;Password=masterkey;Charset=UTF8;Pooling=false;Database=$path;ClientLibrary=$(Join-Path $AppDir 'fbembed.dll')"
}
function Invoke-Sql([string]$path, [string]$sql, [switch]$Scalar) {
    $connection = New-Object FirebirdSql.Data.FirebirdClient.FbConnection(Get-ConnectionString $path)
    $connection.Open()
    try {
        $command = $connection.CreateCommand()
        $command.CommandText = $sql
        if ($Scalar) { return $command.ExecuteScalar() }
        [void]$command.ExecuteNonQuery()
    }
    finally { $connection.Dispose() }
}

foreach ($table in $columns.Keys) {
    $set = ($columns[$table] | ForEach-Object { "$_ = NULL" }) -join ", "
    Invoke-Sql $Database "UPDATE $table SET $set"
}
# Mã dùng chung của các form app gốc.
Invoke-Sql $Database "UPDATE SCONFIG SET BLOBVALUE = NULL WHERE NAME = 'SharedCode'"

$backup = "$Database.fbk"
$restored = "$Database.new"
Remove-Item -LiteralPath $backup, $restored -ErrorAction SilentlyContinue
try {
    $service = New-Object FirebirdSql.Data.Services.FbBackup
    $service.ConnectionString = Get-ConnectionString $Database
    # Verbose: Execute chờ đến khi dịch vụ chạy xong (không bật thì restore chạy khi backup còn dở).
    $service.Verbose = $true
    $service.BackupFiles.Add((New-Object FirebirdSql.Data.Services.FbBackupFile($backup, 2048)))
    $service.Execute()
    $service = New-Object FirebirdSql.Data.Services.FbRestore
    $service.ConnectionString = Get-ConnectionString $restored
    $service.BackupFiles.Add((New-Object FirebirdSql.Data.Services.FbBackupFile($backup, 2048)))
    $service.Options = [FirebirdSql.Data.Services.FbRestoreFlags]::Create
    $service.Verbose = $true
    $log = New-Object System.Collections.ArrayList
    $handler = [FirebirdSql.Data.Services.ServiceOutputEventHandler] { param($s, $e) [void]$log.Add($e.Message) }
    $service.add_ServiceOutput($handler)
    $service.Execute()
    if (-not (Test-Path -LiteralPath $restored)) { throw ("Restore không tạo được file: " + (($log | Select-Object -Last 6) -join ' | ')) }
    Move-Item -LiteralPath $restored -Destination $Database -Force
}
finally { Remove-Item -LiteralPath $backup, $restored -ErrorAction SilentlyContinue }

# Kiểm lại: cột đã trống và file không còn chuỗi đặc trưng của mã app gốc.
foreach ($table in $columns.Keys) {
    foreach ($column in $columns[$table]) {
        $left = Invoke-Sql $Database "SELECT COUNT(*) FROM $table WHERE OCTET_LENGTH($column) > 0" -Scalar
        if ($left -ne 0) { throw "$table.$column còn $left dòng." }
    }
}
# Quét mọi cột chữ: không còn mã app gốc ở đâu ngoài mẫu in (mẫu in có đoạn script FastReport mà app cần để in).
$columnsSql = @"
SELECT TRIM(f.RDB`$RELATION_NAME) || '.' || TRIM(f.RDB`$FIELD_NAME)
FROM RDB`$RELATION_FIELDS f
JOIN RDB`$FIELDS d ON d.RDB`$FIELD_NAME = f.RDB`$FIELD_SOURCE
JOIN RDB`$RELATIONS r ON r.RDB`$RELATION_NAME = f.RDB`$RELATION_NAME
WHERE COALESCE(r.RDB`$SYSTEM_FLAG, 0) = 0 AND r.RDB`$VIEW_BLR IS NULL AND d.RDB`$FIELD_TYPE IN (14, 37, 261)
  AND f.RDB`$RELATION_NAME NOT IN ('STEMPLATE', 'SREPORTTEMPLATE')
"@
$connection = New-Object FirebirdSql.Data.FirebirdClient.FbConnection((Get-ConnectionString $Database).Replace("UTF8", "NONE"))
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandText = $columnsSql
    $names = New-Object System.Collections.ArrayList
    $reader = $command.ExecuteReader()
    while ($reader.Read()) { [void]$names.Add($reader.GetString(0).Trim()) }
    $reader.Close()
    foreach ($name in $names) {
        $table, $column = $name.Split('.')
        $command.CommandText = "SELECT COUNT(*) FROM $table WHERE $column CONTAINING 'using No1Lib' OR $column CONTAINING 'using System;'"
        if ([int]$command.ExecuteScalar() -gt 0) { throw "Còn mã nguồn ở $name." }
    }
}
finally { $connection.Dispose() }
"Đã dọn mã trong $Database"
