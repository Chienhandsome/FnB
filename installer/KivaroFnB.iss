; Bộ cài Kivaro FnB và Kivaro Trà Sữa (Inno Setup 6). Build: installer\Build-Installer.ps1 [-Edition TraSua]
; Nguồn: Kazuko_FnB.UI\bin\Release (đã build x86). Firebird chạy dạng nhúng (fbembed.dll) nên máy người dùng không cần cài Firebird.
; Dữ liệu KHÔNG nằm trong thư mục cài: lần chạy đầu app mở tab "Cơ sở dữ liệu" để người dùng chọn nơi lưu,
; rồi "Tạo dữ liệu mới" chép Data\TEMPLATE.FDB (tài khoản admin, mật khẩu để trống) ra đó.

#ifndef AppVersion
  #error Thieu AppVersion: build bang installer\Build-Installer.ps1
#endif
#ifndef SourceDir
  #define SourceDir "..\Kazuko_FnB\Kazuko_FnB.UI\bin\Release"
#endif

; Tên phải khớp AppBrand (Kazuko_FnB.Domain). DirName không dấu vì đường dẫn đi qua Firebird.
#ifdef TraSua
  #define AppTitle "Kivaro Trà Sữa"
  #define DirName "Kivaro Tra Sua"
  #define ObjectPrefix "KivaroTraSua"
#else
  #define AppTitle "Kivaro FnB"
  #define DirName "Kivaro FnB"
  #define ObjectPrefix "KivaroFnB"
#endif

[Setup]
; Không bao giờ đổi AppId: đổi là khách cài đè sẽ thành hai bản.
#ifdef TraSua
AppId={{42347E49-CDF8-4534-8952-F5CE66927B06}
#else
AppId={{E83A74E9-DEBF-410D-82B4-066C77D5E242}
#endif
AppName={#AppTitle}
AppVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
AppPublisher=KIVARO
DefaultDirName={autopf}\{#DirName}
DefaultGroupName={#AppTitle}
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename={#ObjectPrefix}-Setup-{#AppVersion}
SetupIconFile=..\Kazuko_FnB\Kazuko_FnB.UI\Assets\app.ico
UninstallDisplayIcon={app}\Kazuko_FnB.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; Luôn cài cho riêng người dùng hiện tại: không cần quyền quản trị, không hỏi chế độ cài,
; thư mục cài ghi được (Firebird nhúng ghi firebird.log cạnh exe).
PrivilegesRequired=lowest
; App 32-bit (fbembed.dll 32-bit): không dùng chế độ 64-bit.
ArchitecturesAllowed=x86compatible
MinVersion=6.1sp1
; App đang chạy (đang bán hàng) thì yêu cầu tự đóng, không tắt ngang. Tên phải khớp SingleInstance.RunningName.
AppMutex={#ObjectPrefix}-dang-chay
CloseApplications=no

[Languages]
; Mọi chữ của trình cài và trình gỡ nằm trong Vietnamese.isl.
Name: "vietnamese"; MessagesFile: "Vietnamese.isl"

[CustomMessages]
vietnamese.DesktopIcon=Tạo thư mục {#AppTitle} ngoài màn hình (Desktop)
vietnamese.LaunchApp=Mở {#AppTitle} ngay
vietnamese.DirNotWritable=Không ghi được vào thư mục:%n%1%n%nThư mục này cần quyền quản trị (ví dụ C:\Program Files). Chương trình cần ghi tệp cấu hình cạnh tệp chạy, nên hãy chọn thư mục khác, ví dụ:%n%2
vietnamese.NeedNet48=Chương trình cần .NET Framework 4.8. Máy này chưa có.%n%nWindows 10 (bản 1903 trở lên) và Windows 11 đã có sẵn. Với Windows cũ hơn, hãy cài .NET Framework 4.8 từ trang Microsoft rồi chạy lại bộ cài.

vietnamese.BackupNotRun=Chưa gỡ vì không chạy được bước sao lưu dữ liệu.
vietnamese.UninstallStopped=Đã dừng gỡ. Phần mềm và dữ liệu vẫn còn nguyên.

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Không đóng gói tệp gỡ lỗi (.pdb) và nhật ký Firebird.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,firebird.log,*.vshost.*"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\{#AppTitle}"; Filename: "{app}\Kazuko_FnB.exe"
Name: "{group}\{#AppTitle} Cảm ứng"; Filename: "{app}\Kazuko_FnB.exe"; Parameters: "--cam-ung"
Name: "{group}\Gỡ cài đặt {#AppTitle}"; Filename: "{uninstallexe}"
; Thư mục riêng ngoài Desktop: bản desktop, bản cảm ứng (cùng exe, tham số --cam-ung), gỡ cài đặt.
Name: "{autodesktop}\{#AppTitle}\{#AppTitle}"; Filename: "{app}\Kazuko_FnB.exe"; Tasks: desktopicon
Name: "{autodesktop}\{#AppTitle}\{#AppTitle} Cảm ứng"; Filename: "{app}\Kazuko_FnB.exe"; Parameters: "--cam-ung"; Tasks: desktopicon
Name: "{autodesktop}\{#AppTitle}\Gỡ cài đặt {#AppTitle}"; Filename: "{uninstallexe}"; Tasks: desktopicon

[UninstallDelete]
; Nhật ký Firebird nhúng ghi cạnh exe lúc chạy.
Type: files; Name: "{app}\firebird.log"
Type: dirifempty; Name: "{autodesktop}\{#AppTitle}"

[Run]
Filename: "{app}\Kazuko_FnB.exe"; Description: "{cm:LaunchApp}"; Flags: nowait postinstall skipifsilent

[Code]
// .NET Framework 4.8 = giá trị Release >= 528040.
function IsNet48Installed(): Boolean;
var
  release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', release)
            and (release >= 528040);
end;

// Bộ cài chạy không quyền quản trị (PrivilegesRequired=lowest): thư mục như Program Files không ghi được.
// Thử tạo thư mục và ghi một tệp nhỏ; thư mục do phép thử tạo ra thì xóa lại (chưa bấm Cài đặt).
function IsDirWritable(const Dir: String): Boolean;
var
  probe, created: String;
begin
  Result := False;
  created := '';
  if not DirExists(Dir) then
  begin
    if not ForceDirectories(Dir) then
      Exit;
    created := Dir;
  end;
  probe := AddBackslash(Dir) + '~kivaro-ghi-thu.tmp';
  Result := SaveStringToFile(probe, 'x', False);
  if Result then
    DeleteFile(probe);
  if created <> '' then
    RemoveDir(created);
end;

function DirNotWritableMessage(const Dir: String): String;
begin
  Result := FmtMessage(CustomMessage('DirNotWritable'), [Dir, ExpandConstant('{localappdata}\Programs\{#DirName}')]);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if (CurPageID = wpSelectDir) and not IsDirWritable(WizardDirValue) then
  begin
    MsgBox(DirNotWritableMessage(WizardDirValue), mbError, MB_OK);
    Result := False;
  end;
end;

// Cài im lặng (/DIR=...) bỏ qua trang chọn thư mục: kiểm lại ở đây để không vỡ giữa chừng.
function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not IsDirWritable(ExpandConstant('{app}')) then
    Result := DirNotWritableMessage(ExpandConstant('{app}'));
end;

// Trước khi gỡ: app hỏi tài khoản quản trị và sao lưu (kể cả gỡ im lặng). Mã thoát khác 0 thì dừng gỡ.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  exe: String;
  code: Integer;
begin
  if CurUninstallStep <> usUninstall then
    Exit;
  exe := ExpandConstant('{app}\Kazuko_FnB.exe');
  if not FileExists(exe) then
    Exit;
  if not Exec(exe, '--truoc-khi-go', ExpandConstant('{app}'), SW_SHOWNORMAL, ewWaitUntilTerminated, code) then
  begin
    SuppressibleMsgBox(CustomMessage('BackupNotRun'), mbError, MB_OK, IDOK);
    Abort;
  end;
  if code <> 0 then
  begin
    SuppressibleMsgBox(CustomMessage('UninstallStopped'), mbInformation, MB_OK, IDOK);
    Abort;
  end;
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not IsNet48Installed() then
  begin
    MsgBox(CustomMessage('NeedNet48'), mbError, MB_OK);
    Result := False;
  end;
end;
