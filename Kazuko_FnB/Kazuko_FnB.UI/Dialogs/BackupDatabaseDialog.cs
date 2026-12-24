using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại Hệ thống ▸ Cơ sở dữ liệu... ▸ Sao lưu cơ sở dữ liệu ("sys.db.backup").
    /// Giữ dòng chữ đỏ theo app gốc nhưng vẫn cho phép sao lưu trên máy quầy (Firebird embedded).
    /// </summary>
    internal sealed class BackupDatabaseDialog : ThemedDialog, IScreenPreview, IBusyForm
    {
        private readonly UserSession _session;
        private readonly DatabaseMaintenanceService _service;
        private readonly Font _bodyFont;
        private readonly Font _warningFont;

        private readonly Label _lblDesc = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly Label _lblWarning = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _lblTarget = new Label { AutoSize = false, UseMnemonic = false };
        private readonly TextBox _txtTarget = new TextBox { ReadOnly = true };
        private readonly FlatButton _btnBrowse = new FlatButton { Text = "..." };
        private readonly Label _lblStatus = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly FlatButton _btnClose;
        private readonly FlatButton _btnExecute;

        private volatile bool _busy;

        internal bool SuppressPopup { get; set; }
        internal Func<string> PickBackupFileForTest { get; set; }
        public bool IsBusy { get { return _busy; } }
        internal TextBox TargetBoxForTest { get { return _txtTarget; } }
        internal FlatButton BrowseButtonForTest { get { return _btnBrowse; } }
        internal FlatButton ExecuteButtonForTest { get { return _btnExecute; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }
        internal Label WarningLabelForTest { get { return _lblWarning; } }
        internal string LastPopupTitleForTest { get; private set; }
        internal string LastPopupMessageForTest { get; private set; }
        internal bool? LastPopupSucceededForTest { get; private set; }

        public BackupDatabaseDialog(UserSession session)
            : this(session, new DatabaseMaintenanceService())
        {
        }

        public BackupDatabaseDialog(UserSession session, DatabaseMaintenanceService service)
            : base("Sao lưu CSDL", "Sao lưu cơ sở dữ liệu đang sử dụng ra tệp dự phòng (.gbk)", 560, 268)
        {
            _session = session;
            _service = service ?? new DatabaseMaintenanceService();
            _bodyFont = new Font(ThemeManager.BodyFontName, ThemeManager.BodyFontSize);
            _warningFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize, FontStyle.Bold);

            _btnClose = AddButton("Đóng", null, delegate { Close(); });
            _btnExecute = AddButton("Thực hiện", "primary", delegate { DoExecute(); });
            CancelButton = _btnClose;
            AcceptButton = _btnExecute;

            BuildBody(Dpi);

            _txtTarget.TextChanged += delegate { UpdateExecuteState(); };
            _btnBrowse.Click += delegate { DoPickTargetFile(); };

            UpdateExecuteState();
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            int outer = (int)(12 * s);
            int innerW = ClientSize.Width - outer * 2;
            int y = (int)(10 * s);

            _lblDesc.Text = "Chọn tệp đích (.gbk) để sao lưu cơ sở dữ liệu hiện tại.";
            _lblDesc.Font = _bodyFont;
            _lblDesc.SetBounds(outer, y, innerW, (int)(24 * s));
            _lblDesc.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblDesc);

            y += (int)(28 * s);
            _lblWarning.Text = DatabaseMaintenanceService.BackupWarningText;
            _lblWarning.Font = _warningFont;
            _lblWarning.SetBounds(outer, y, innerW, (int)(26 * s));
            _lblWarning.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblWarning);

            y += (int)(36 * s);
            int labelW = (int)(106 * s);
            int browseW = (int)(42 * s);
            int gap = (int)(8 * s);
            int boxW = Math.Max((int)(180 * s), innerW - labelW - browseW - gap * 2);

            _lblTarget.Text = "Sao lưu tới";
            _lblTarget.Font = _bodyFont;
            _lblTarget.SetBounds(outer, y, labelW, (int)(30 * s));
            _lblTarget.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblTarget);

            _txtTarget.Font = _bodyFont;
            _txtTarget.SetBounds(outer + labelW + gap, y + (int)(2 * s), boxW, (int)(28 * s));
            Body.Controls.Add(_txtTarget);

            _btnBrowse.Font = _bodyFont;
            _btnBrowse.Radius = (int)(6 * s);
            _btnBrowse.SetBounds(_txtTarget.Right + gap, _txtTarget.Top, browseW, Math.Max((int)(28 * s), _txtTarget.Height));
            Body.Controls.Add(_btnBrowse);

            y += (int)(40 * s);
            _lblStatus.Text = "";
            _lblStatus.Font = _bodyFont;
            _lblStatus.SetBounds(outer, y, innerW, (int)(24 * s));
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblStatus);
        }

        private void UpdateExecuteState()
        {
            _btnExecute.Enabled = !_busy && !string.IsNullOrWhiteSpace(_txtTarget.Text);
        }

        private void DoPickTargetFile()
        {
            if (_busy)
                return;

            string chosen;
            if (PickBackupFileForTest != null)
            {
                chosen = PickBackupFileForTest();
            }
            else
            {
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Title = "Chọn tệp sao lưu cơ sở dữ liệu";
                    dlg.Filter = DatabaseMaintenanceService.BackupFileFilter;
                    dlg.DefaultExt = "gbk";
                    dlg.AddExtension = true;
                    dlg.OverwritePrompt = true;
                    string cur = _txtTarget.Text.Trim();
                    if (cur.Length > 0)
                    {
                        string dir = Path.GetDirectoryName(cur);
                        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                            dlg.InitialDirectory = dir;
                        dlg.FileName = Path.GetFileName(cur);
                    }
                    if (dlg.ShowDialog(this) != DialogResult.OK)
                        return;
                    chosen = dlg.FileName;
                }
            }

            if (string.IsNullOrWhiteSpace(chosen))
                return;
            _txtTarget.Text = DatabaseMaintenanceService.EnsureExtension(chosen, ".gbk");
        }

        private void DoExecute()
        {
            if (_busy || string.IsNullOrWhiteSpace(_txtTarget.Text))
                return;

            LastPopupTitleForTest = null;
            LastPopupMessageForTest = null;
            LastPopupSucceededForTest = null;

            string sourceDb = _session != null ? _session.DatabasePath : null;
            string targetFile = _txtTarget.Text;

            _busy = true;
            SetBusyUi(true, "Đang sao lưu cơ sở dữ liệu...");

            Task.Run(delegate { return _service.Backup(sourceDb, targetFile); })
                .ContinueWith(delegate (Task<DatabaseOperationResult> t)
                {
                    DatabaseOperationResult res = t.IsFaulted
                        ? DatabaseOperationResult.Fail(DatabaseMaintenanceService.ShortErrorMessage("Sao lưu cơ sở dữ liệu không thành công", t.Exception))
                        : t.Result;

                    Action finish = delegate
                    {
                        if (IsDisposed)
                        {
                            _busy = false;
                            return;
                        }
                        SetBusyUi(false, "");
                        if (res.Success)
                        {
                            LastPopupTitleForTest = "Thông báo";
                            LastPopupMessageForTest = res.Message;
                            LastPopupSucceededForTest = true;
                            _busy = false;
                            UpdateExecuteState();
                            if (!SuppressPopup)
                                Msg.Info(this, res.Message);
                        }
                        else
                        {
                            LastPopupTitleForTest = "Lỗi";
                            LastPopupMessageForTest = res.Message;
                            LastPopupSucceededForTest = false;
                            _busy = false;
                            UpdateExecuteState();
                            if (!SuppressPopup)
                                Msg.Error(this, res.Message);
                        }
                    };

                    if (IsHandleCreated && !IsDisposed)
                    {
                        try { BeginInvoke(finish); }
                        catch (ObjectDisposedException) { _busy = false; }
                        catch (InvalidOperationException) { _busy = false; }
                    }
                    else
                    {
                        finish();
                    }
                });
        }

        private void SetBusyUi(bool busy, string statusText)
        {
            UseWaitCursor = busy;
            _btnBrowse.Enabled = !busy;
            _btnClose.Enabled = !busy;
            _btnExecute.Enabled = !busy && !string.IsNullOrWhiteSpace(_txtTarget.Text);
            _lblStatus.Text = statusText ?? "";
            Refresh();
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            if (option.StartsWith("target=", StringComparison.Ordinal))
                _txtTarget.Text = option.Substring(7);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_busy && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            _lblWarning.ForeColor = ThemeManager.Current.Danger;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _bodyFont.Dispose();
                _warningFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
