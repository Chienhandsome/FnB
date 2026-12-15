; Bộ cài KAZUKO F&B (Inno Setup 6). Build: installer\Build-Installer.ps1
; Nguồn: Kazuko_FnB.UI\bin\Release (đã build x86). Firebird chạy dạng nhúng (fbembed.dll) nên máy người dùng không cần cài Firebird.
; Dữ liệu KHÔNG nằm trong thư mục cài: lần chạy đầu app mở tab "Cơ sở dữ liệu" để người dùng chọn nơi lưu,
; rồi "Tạo dữ liệu mới" chép Data\TEMPLATE.FDB (tài khoản admin, mật khẩu để trống) ra đó.

#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\Kazuko_FnB\Kazuko_FnB.UI\bin\Release"
#endif

[Setup]
AppId={{6C1D3B0E-5A47-4E0B-9F2A-4B7E1F0C8A21}
AppName=KAZUKO F&B
AppVersion={#AppVersion}
AppPublisher=KAZUKO
DefaultDirName={autopf}\KAZUKO FnB
DefaultGroupName=KAZUKO F&B
DisableProgramGroupPage=yes
OutputDir=Output
OutputBaseFilename=KazukoFnB-Setup-{#AppVersion}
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
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Messages]
SetupAppTitle=Cài đặt
SetupWindowTitle=Cài đặt - %1
UninstallAppTitle=Gỡ cài đặt
UninstallAppFullTitle=Gỡ cài đặt %1
ButtonBack=< Quay lại
ButtonNext=Tiếp tục >
ButtonInstall=Cài đặt
ButtonOK=Đồng ý
ButtonCancel=Hủy
ButtonYes=Có
ButtonNo=Không
ButtonFinish=Hoàn tất
ButtonBrowse=Chọn...
WelcomeLabel1=Cài đặt [name]
WelcomeLabel2=Chương trình sẽ được cài vào máy này.%n%nKhông cần cài thêm Firebird hay phần mềm nào khác. Lần chạy đầu tiên, chương trình sẽ hỏi bạn muốn lưu dữ liệu ở đâu.
SelectDirDesc=Chọn nơi cài đặt chương trình.
SelectDirLabel3=Chương trình sẽ được cài vào thư mục sau.
SelectDirBrowseLabel=Bấm Tiếp tục để dùng thư mục này, hoặc bấm Chọn để đổi thư mục khác.
SelectTasksDesc=Chọn các việc cần làm thêm.
SelectTasksLabel2=Chọn các việc muốn làm khi cài [name], rồi bấm Tiếp tục.
ReadyLabel1=Sẵn sàng cài đặt.
ReadyLabel2a=Bấm Cài đặt để bắt đầu.
InstallingLabel=Vui lòng chờ trong khi [name] được cài vào máy.
FinishedHeadingLabel=Đã cài xong [name]
FinishedLabelNoIcons=Đã cài xong [name].
FinishedLabel=Đã cài xong [name]. Bạn có thể mở chương trình từ biểu tượng vừa tạo.
ClickFinish=Bấm Hoàn tất để thoát.
ConfirmUninstall=Bạn có chắc muốn gỡ %1 và các thành phần của nó?%n%nDữ liệu bán hàng của bạn (tệp .FDB) sẽ được giữ nguyên.
UninstalledAll=Đã gỡ %1 khỏi máy. Dữ liệu của bạn vẫn được giữ nguyên.

[CustomMessages]
english.DesktopIcon=Tạo thư mục Kazuko FnB ngoài màn hình (Desktop)
english.LaunchApp=Mở KAZUKO F&B ngay
english.DirNotWritable=Không ghi được vào thư mục:%n%1%n%nThư mục này cần quyền quản trị (ví dụ C:\Program Files). Chương trình cần ghi tệp cấu hình cạnh tệp chạy, nên hãy chọn thư mục khác, ví dụ:%n%2
english.NeedNet48=Chương trình cần .NET Framework 4.8. Máy này chưa có.%n%nWindows 10 (bản 1903 trở lên) và Windows 11 đã có sẵn. Với Windows cũ hơn, hãy cài .NET Framework 4.8 từ trang Microsoft rồi chạy lại bộ cài.

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Không đóng gói tệp gỡ lỗi (.pdb) và nhật ký Firebird.
Source: "{#SourceDir}\*"; DestDir: "{app}"; Excludes: "*.pdb,firebird.log,*.vshost.*"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\KAZUKO F&B"; Filename: "{app}\Kazuko_FnB.exe"
Name: "{group}\KAZUKO F&B Cảm ứng"; Filename: "{app}\Kazuko_FnB.exe"; Parameters: "--cam-ung"
Name: "{group}\Gỡ cài đặt KAZUKO F&B"; Filename: "{uninstallexe}"
; Thư mục "Kazuko FnB" ngoài Desktop: bản desktop, bản cảm ứng (cùng exe, tham số --cam-ung), gỡ cài đặt.
Name: "{autodesktop}\Kazuko FnB\KAZUKO F&B"; Filename: "{app}\Kazuko_FnB.exe"; Tasks: desktopicon
Name: "{autodesktop}\Kazuko FnB\KAZUKO F&B Cảm ứng"; Filename: "{app}\Kazuko_FnB.exe"; Parameters: "--cam-ung"; Tasks: desktopicon
Name: "{autodesktop}\Kazuko FnB\Gỡ cài đặt KAZUKO F&B"; Filename: "{uninstallexe}"; Tasks: desktopicon

[UninstallDelete]
Type: dirifempty; Name: "{autodesktop}\Kazuko FnB"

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
  probe := AddBackslash(Dir) + '~kazuko-ghi-thu.tmp';
  Result := SaveStringToFile(probe, 'x', False);
  if Result then
    DeleteFile(probe);
  if created <> '' then
    RemoveDir(created);
end;

function DirNotWritableMessage(const Dir: String): String;
begin
  Result := FmtMessage(CustomMessage('DirNotWritable'), [Dir, ExpandConstant('{localappdata}\Programs\KAZUKO FnB')]);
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

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not IsNet48Installed() then
  begin
    MsgBox(CustomMessage('NeedNet48'), mbError, MB_OK);
    Result := False;
  end;
end;
