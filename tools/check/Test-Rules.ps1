<#
.SYNOPSIS
  Kiểm các luật của repo mà máy kiểm được. Chỉ đọc, không sửa file. Có vi phạm thì thoát mã 1.
.DESCRIPTION
  1. Không có file CSDL (.fdb, .fbk) được git theo dõi hoặc đã staged.
  2. Không SQL hay FbCommand trong Kazuko_FnB.UI (trừ Diagnostics/).
  3. Không new Button() / new ContextMenuStrip() trong UI (trừ Diagnostics/).
  4. File .cs đã đổi: không được vượt 500 dòng nếu trước đó chưa quá (file cũ đã quá thì chỉ báo).
  5. Dòng MỚI THÊM trong UI (trừ Theme/, Controls/, Diagnostics/) không hard-code màu, tên font.
  Luật 2, 3 soát cả cây; luật 4, 5 chỉ soát phần đổi so với -Base (gồm cả file chưa track).
  Luật 2 không bắt được câu SQL mà từ khóa nằm khác dòng với dấu mở chuỗi.
.EXAMPLE
  .\tools\check\Test-Rules.ps1
.EXAMPLE
  .\tools\check\Test-Rules.ps1 -Base origin/main
#>
param(
    [string]$Root = (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent),
    [string]$Base = 'HEAD'
)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

function Get-GitLines {
    param([string[]]$GitArgs)
    $out = & git -C $Root -c core.quotepath=false -c core.safecrlf=false -c core.autocrlf=true @GitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($GitArgs -join ' ') lỗi (mã $LASTEXITCODE)." }
    @($out | Where-Object { $_ })
}

$maxLines = 500
$ui = 'Kazuko_FnB/Kazuko_FnB.UI/'
$problems = @()
$notes = @()

# 1. File CSDL
foreach ($f in @(Get-GitLines @('ls-files', '--cached') | Where-Object { $_ -match '\.(fdb|fbk)$' })) {
    $problems += "File CSDL trong git: $f"
}

# 2, 3. Soát cả cây UI
$all = Get-GitLines @('ls-files', '--cached', '--others', '--exclude-standard', '--', "$ui*.cs")
foreach ($f in $all) {
    if ($f.StartsWith("${ui}Diagnostics/")) { continue }
    $path = Join-Path $Root $f
    if (-not (Test-Path -LiteralPath $path)) { continue }
    $n = 0
    foreach ($line in @(Get-Content -LiteralPath $path -Encoding UTF8)) {
        $n++
        if ($line -match '^\s*//') { continue }
        if ($line -cmatch '\bFbCommand\b|"\s*(SELECT|INSERT INTO|UPDATE|DELETE FROM)\s') { $problems += "SQL trong UI: ${f}:$n" }
        # Ngoại lệ có chủ ý: ghi "// rule-ok: <lý do>" cuối dòng.
        if ($line -notmatch '//\s*rule-ok:\s*\S' -and $line -cmatch '\bnew\s+(System\.Windows\.Forms\.)?(Button|ContextMenuStrip)\b\s*([\(\{]|$)') {
            $problems += "Dùng FlatButton / ThemedContextMenu: ${f}:$n"
        }
    }
}

# 4, 5. Phần đổi so với $Base
$changed = Get-GitLines @('diff', '--name-only', '--diff-filter=AMR', $Base, '--', 'Kazuko_FnB')
$untracked = Get-GitLines @('ls-files', '--others', '--exclude-standard', '--', 'Kazuko_FnB')
$inBase = Get-GitLines @('ls-tree', '-r', '--name-only', $Base, '--', 'Kazuko_FnB')
$colorPattern = '\bColor\.From(Argb|Name|KnownColor)\b|(?<![\w.])(System\.Drawing\.)?Color\.(?!(Empty|Transparent|From)\b)[A-Z]\w+\b|new\s+Font\s*\(\s*"'

foreach ($f in @($changed + $untracked | Where-Object { $_ -like '*.cs' -and $_ -notlike '*.Designer.cs' } | Sort-Object -Unique)) {
    $path = Join-Path $Root $f
    if (-not (Test-Path -LiteralPath $path)) { continue }
    $content = @(Get-Content -LiteralPath $path -Encoding UTF8)

    if ($content.Count -gt $maxLines) {
        $old = 0
        if ($inBase -ccontains $f) { $old = @(& git -C $Root show "${Base}:$f").Count }
        if ($old -le $maxLines) { $problems += "File quá $maxLines dòng: $f ($old -> $($content.Count))" }
        elseif ($content.Count -gt $old) { $notes += "File cũ đã quá $maxLines dòng và dài thêm: $f ($old -> $($content.Count))" }
    }

    if (-not $f.StartsWith($ui) -or $f -match '/(Theme|Controls|Diagnostics)/') { continue }
    if ($untracked -ccontains $f) {
        $added = $content
    } else {
        $added = @(Get-GitLines @('diff', '-U0', $Base, '--', $f) |
            Where-Object { $_.StartsWith('+') -and -not $_.StartsWith('+++') } | ForEach-Object { $_.Substring(1) })
    }
    foreach ($line in $added) {
        if ($line -notmatch '^\s*//' -and $line -cmatch $colorPattern) { $problems += "Màu/font cứng (dòng mới): $f : $($line.Trim())" }
    }
}

foreach ($n in $notes) { Write-Output "[cảnh báo] $n" }
if ($problems.Count -gt 0) {
    foreach ($p in $problems) { Write-Output "[LỖI] $p" }
    Write-Output "KHÔNG ĐẠT: $($problems.Count) vi phạm."
    exit 1
}
Write-Output 'ĐẠT: không có vi phạm.'
exit 0
