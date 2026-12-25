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
    /// Hộp thoại Hệ thống ▸ Cơ sở dữ liệu... ▸ Phục hồi cơ sở dữ liệu ("sys.db.restore").
    /// Chặn khôi phục đè CSDL đang mở; hỏi xác nhận (mặc định Không) nếu tệp đích đã tồn tại.
    /// </summary>
    internal sealed class RestoreDatabaseDialog : ThemedDialog, IScreenPreview, IBusyForm
    {
        private readonly UserSession _session;
        private readonly DatabaseMaintenanceService _service;
        private readonly Font _bodyFont;
        private readonly Font _warningFont;

        private readonly Label _lblDesc = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly Label _lblWarning = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _lblSource = new Label { AutoSize = false, UseMnemonic = false };
        private readonly TextBox _txtSource = new TextBox { ReadOnly = true };
        private readonly FlatButton _btnPickSource = new FlatButton { Text = "..." };
        private readonly Label _lblTarget = new Label { AutoSize = false, UseMnemonic = false };
        private readonly TextBox _txtTarget = new TextBox { ReadOnly = true };
        private readonly FlatButton _btnPickTarget = new FlatButton { Text = "..." };
        private readonly Label _lblStatus = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly FlatButton _btnClose;
        private readonly FlatButton _btnExecute;

        private volatile bool _busy;

        internal bool SuppressPopup { get; set; }
        internal Func<string> PickSourceBackupForTest { get; set; }
        internal Func<string> PickTargetDatabaseForTest { get; set; }
        internal Func<string, bool> ConfirmOverwriteForTest { get; set; }
        public bool IsBusy { get { return _busy; } }
        internal TextBox SourceBoxForTest { get { return _txtSource; } }
        internal TextBox TargetBoxForTest { get { return _txtTarget; } }
        internal FlatButton PickSourceButtonForTest { get { return _btnPickSource; } }
        internal FlatButton PickTargetButtonForTest { get { return _btnPickTarget; } }
        internal FlatButton ExecuteButtonForTest { get { return _btnExecute; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }
        internal Label WarningLabelForTest { get { return _lblWarning; } }
        internal string LastPopupTitleForTest { get; private set; }
        internal string LastPopupMessageForTest { get; private set; }
        internal bool? LastPopupSucceededForTest { get; private set; }
        internal string LastConfirmMessageForTest { get; private set; }

        public RestoreDatabaseDialog(UserSession session)
            : this(session, new DatabaseMaintenanceService())
        {
        }

        public RestoreDatabaseDialog(UserSession session, DatabaseMaintenanceService service)
            : base("Khôi phục CSDL", "Khôi phục cơ sở dữ liệu từ tệp sao lưu (.gbk)", 580, 316)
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

            _txtSource.TextChanged += delegate { UpdateExecuteState(); };
            _txtTarget.TextChanged += delegate { UpdateExecuteState(); };
            _btnPickSource.Click += delegate { DoPickSourceFile(); };
            _btnPickTarget.Click += delegate { DoPickTargetFile(); };

            UpdateExecuteState();
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            int outer = (int)(12 * s);
            int innerW = ClientSize.Width - outer * 2;
            int y = (int)(10 * s);

            _lblDesc.Text = "Chọn tệp sao lưu (.gbk) và tệp cơ sở dữ liệu đích (.fdb) để khôi phục.";
            _lblDesc.Font = _bodyFont;
            _lblDesc.SetBounds(outer, y, innerW, (int)(24 * s));
            _lblDesc.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblDesc);

            y += (int)(28 * s);
            _lblWarning.Text = DatabaseMaintenanceService.RestoreWarningText;
            _lblWarning.Font = _warningFont;
            _lblWarning.SetBounds(outer, y, innerW, (int)(26 * s));
            _lblWarning.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblWarning);

            y += (int)(36 * s);
            int labelW = (int)(140 * s);
            int browseW = (int)(42 * s);
            int gap = (int)(8 * s);
            int boxW = Math.Max((int)(180 * s), innerW - labelW - browseW - gap * 2);

            AddFileRow(_lblSource, "Tệp sao lưu", _txtSource, _btnPickSource, outer, y, labelW, boxW, browseW, gap, s);
            y += (int)(40 * s);
            AddFileRow(_lblTarget, "Tệp khôi phục", _txtTarget, _btnPickTarget, outer, y, labelW, boxW, browseW, gap, s);

            y += (int)(42 * s);
            _lblStatus.Text = "";
            _lblStatus.Font = _bodyFont;
            _lblStatus.SetBounds(outer, y, innerW, (int)(24 * s));
            _lblStatus.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(_lblStatus);
        }

        private void AddFileRow(
            Label label,
            string text,
            TextBox box,
            FlatButton btn,
            int left,
            int top,
            int labelW,
            int boxW,
            int browseW,
            int gap,
            float s)
        {
            label.Text = text;
            label.Font = _bodyFont;
            label.SetBounds(left, top, labelW, (int)(30 * s));
            label.TextAlign = ContentAlignment.MiddleLeft;
            Body.Controls.Add(label);

            box.Font = _bodyFont;
            box.SetBounds(left + labelW + gap, top + (int)(2 * s), boxW, (int)(28 * s));
            Body.Controls.Add(box);

            btn.Font = _bodyFont;
            btn.Radius = (int)(6 * s);
            btn.SetBounds(box.Right + gap, box.Top, browseW, Math.Max((int)(28 * s), box.Height));
            Body.Controls.Add(btn);
        }

        private void UpdateExecuteState()
        {
            _btnExecute.Enabled = !_busy
                && !string.IsNullOrWhiteSpace(_txtSource.Text)
                && !string.IsNullOrWhiteSpace(_txtTarget.Text);
        }

        private void DoPickSourceFile()
        {
            if (_busy)
                return;

            string chosen;
            if (PickSourceBackupForTest != null)
            {
                chosen = PickSourceBackupForTest();
            }
            else
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Title = "Chọn tệp sao lưu (.gbk)";
                    dlg.Filter = DatabaseMaintenanceService.BackupFileFilter;
                    dlg.CheckFileExists = true;
                    string cur = _txtSource.Text.Trim();
                    if (cur.Length > 0)
                    {
                        string dir = Path.GetDirectoryName(cur);
                        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                            dlg.InitialDirectory = dir;
                    }
                    if (dlg.ShowDialog(this) != DialogResult.OK)
                        return;
                    chosen = dlg.FileName;
                }
            }

            if (!string.IsNullOrWhiteSpace(chosen))
                _txtSource.Text = chosen.Trim();
        }

        private void DoPickTargetFile()
        {
            if (_busy)
                return;

            string chosen;
            if (PickTargetDatabaseForTest != null)
            {
                chosen = PickTargetDatabaseForTest();
            }
            else
            {
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Title = "Chọn tệp cơ sở dữ liệu khôi phục (.fdb)";
                    dlg.Filter = DatabaseMaintenanceService.DatabaseFileFilter;
                    dlg.DefaultExt = "fdb";
                    dlg.AddExtension = true;
                    // Tự hỏi ghi đè bằng câu tiếng Việt chuẩn khi bấm Thực hiện (sau khi chặn đích trùng CSDL đang mở).
                    dlg.OverwritePrompt = false;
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

            if (!string.IsNullOrWhiteSpace(chosen))
                _txtTarget.Text = DatabaseMaintenanceService.EnsureExtension(chosen, ".fdb");
        }

        private void DoExecute()
        {
            if (_busy || string.IsNullOrWhiteSpace(_txtSource.Text) || string.IsNullOrWhiteSpace(_txtTarget.Text))
                return;

            LastPopupTitleForTest = null;
            LastPopupMessageForTest = null;
            LastPopupSucceededForTest = null;
            LastConfirmMessageForTest = null;

            string activeDb = _session != null ? _session.DatabasePath : null;
            string sourceFile = _txtSource.Text.Trim();
            string normalizedTarget;
            bool targetExists;
            string validationError = _service.ValidateRestoreTarget(_txtTarget.Text, activeDb, out normalizedTarget, out targetExists);
            if (validationError != null)
            {
                LastPopupTitleForTest = "Cảnh báo";
                LastPopupMessageForTest = validationError;
                LastPopupSucceededForTest = false;
                if (!SuppressPopup)
                    Msg.Warning(this, validationError);
                return;
            }

            if (targetExists)
            {
                string confirmMsg = DatabaseMaintenanceService.RestoreOverwriteConfirmMessage;
                LastConfirmMessageForTest = confirmMsg;
                bool confirmed = ConfirmOverwriteForTest != null
                    ? ConfirmOverwriteForTest(confirmMsg)
                    : !SuppressPopup && Msg.Confirm(this, confirmMsg);
                if (!confirmed)
                    return;
            }

            bool? move = SuppressPopup ? false : SharedShopUi.AskMoveAfterRestore(this, _session);
            if (move == null)
                return;

            _busy = true;
            SetBusyUi(true, "Đang khôi phục cơ sở dữ liệu...");

            Task.Run(delegate { return _service.Restore(sourceFile, normalizedTarget, activeDb, targetExists, move.Value); })
                .ContinueWith(delegate (Task<DatabaseOperationResult> t)
                {
                    DatabaseOperationResult res = t.IsFaulted
                        ? DatabaseOperationResult.Fail(DatabaseMaintenanceService.ShortErrorMessage("Khôi phục cơ sở dữ liệu không thành công", t.Exception))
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
                            if (move.Value)
                                SharedShopUi.SwitchTo(res.OutputPath);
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
            _btnPickSource.Enabled = !busy;
            _btnPickTarget.Enabled = !busy;
            _btnClose.Enabled = !busy;
            _btnExecute.Enabled = !busy
                && !string.IsNullOrWhiteSpace(_txtSource.Text)
                && !string.IsNullOrWhiteSpace(_txtTarget.Text);
            _lblStatus.Text = statusText ?? "";
            Refresh();
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            if (option.StartsWith("source=", StringComparison.Ordinal))
                _txtSource.Text = option.Substring(7);
            else if (option.StartsWith("target=", StringComparison.Ordinal))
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
