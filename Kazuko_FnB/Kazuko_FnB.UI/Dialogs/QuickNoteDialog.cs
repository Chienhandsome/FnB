using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại modal "GHI CHÚ NHANH" (docs/specs/ghi-chu-nhanh.md):
    /// soạn ghi chú cá nhân có định dạng RTF, tự lưu khi chuyển trang hoặc đóng (không hỏi),
    /// tạo ghi chú mới bằng mũi tên "sau" ở ghi chú cuối khi không rỗng.
    /// </summary>
    internal sealed partial class QuickNoteDialog : ThemedDialog
    {
        private readonly string _userId;
        private readonly string _userName;
        private readonly QuickNoteService _service;

        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Font _defaultNoteFont = new Font(QuickNoteConstants.DefaultFontName, QuickNoteConstants.DefaultFontSize);
        private readonly Font _btnFontRegular = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Regular);
        private readonly Font _btnFontBold = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Bold);
        private readonly Font _btnFontItalic = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Italic);
        private readonly Font _btnFontUnderline = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Underline);
        private readonly Font _btnFontStrikeout = new Font(ThemeManager.BodyFontName, ThemeManager.SmallFontSize, FontStyle.Strikeout);
        private readonly Font _pageLabelFont = new Font(ThemeManager.HeadingFontName, ThemeManager.BodyFontSize);

        private readonly Panel _toolbarFrame = new Panel { Dock = DockStyle.Top };
        private readonly Panel _toolbarPanel = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Panel _rowNav = new Panel { Dock = DockStyle.Top, Tag = "surface" };
        private readonly Panel _rowFormat = new Panel { Dock = DockStyle.Top, Tag = "surface" };
        private readonly Panel[] _separators;

        private readonly FlatButton _btnDelete;
        private readonly FlatButton _btnPrev;
        private readonly Label _lblPage;
        private readonly FlatButton _btnNext;
        private readonly ComboBox _cboFont;
        private readonly ComboBox _cboSize;
        private readonly FlatButton _btnInsertTime;
        private readonly FlatButton _btnInsertRule;

        private readonly FlatButton _btnBold;
        private readonly FlatButton _btnItalic;
        private readonly FlatButton _btnUnderline;
        private readonly FlatButton _btnStrikeout;
        private readonly FlatButton _btnAlignLeft;
        private readonly FlatButton _btnAlignCenter;
        private readonly FlatButton _btnAlignRight;
        private readonly FlatButton _btnBullet;
        private readonly FlatButton _btnOutdent;
        private readonly FlatButton _btnIndent;

        private readonly RichTextBox _editor;
        private readonly FlatButton _btnClose;

        private QuickNoteRecord _currentNote;
        private int _currentIndex = -1;
        private int _totalCount;
        private string _loadedRtf = "";
        private bool _isDirty;
        private bool _suppressChanges;
        private bool _suppressFormatEvents;

        /// <summary>Hook cho selftest điều khiển kết quả xác nhận xóa (null = gọi Msg.Confirm thật).</summary>
        internal Func<string, bool> DeleteConfirmForTest { get; set; }

        /// <summary>Hook cho selftest cung cấp giờ cố định khi bấm nút Chèn giờ.</summary>
        internal Func<DateTime> NowProviderForTest { get; set; }

        internal RichTextBox EditorForTest { get { return _editor; } }
        internal Label PageLabelForTest { get { return _lblPage; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }
        internal FlatButton PrevButtonForTest { get { return _btnPrev; } }
        internal FlatButton NextButtonForTest { get { return _btnNext; } }
        internal ComboBox FontComboForTest { get { return _cboFont; } }
        internal ComboBox SizeComboForTest { get { return _cboSize; } }
        internal FlatButton BoldButtonForTest { get { return _btnBold; } }
        internal FlatButton ItalicButtonForTest { get { return _btnItalic; } }
        internal FlatButton UnderlineButtonForTest { get { return _btnUnderline; } }
        internal FlatButton StrikeoutButtonForTest { get { return _btnStrikeout; } }
        internal FlatButton AlignLeftButtonForTest { get { return _btnAlignLeft; } }
        internal FlatButton AlignCenterButtonForTest { get { return _btnAlignCenter; } }
        internal FlatButton AlignRightButtonForTest { get { return _btnAlignRight; } }
        internal FlatButton BulletButtonForTest { get { return _btnBullet; } }
        internal FlatButton OutdentButtonForTest { get { return _btnOutdent; } }
        internal FlatButton IndentButtonForTest { get { return _btnIndent; } }
        internal FlatButton InsertTimeButtonForTest { get { return _btnInsertTime; } }
        internal FlatButton InsertRuleButtonForTest { get { return _btnInsertRule; } }
        internal FlatButton CloseButtonForTest { get { return _btnClose; } }
        internal string CurrentNoteIdForTest { get { return _currentNote == null ? null : _currentNote.Id; } }

        public QuickNoteDialog(UserSession session)
            : base("GHI CHÚ NHANH", BuildSubtitle(session), 720, 470)
        {
            _userId = session != null && !string.IsNullOrEmpty(session.UserId) ? session.UserId : "";
            _userName = session != null && !string.IsNullOrEmpty(session.UserName) ? session.UserName : "";
            _service = session != null && !string.IsNullOrEmpty(session.DatabasePath)
                ? new QuickNoteService(session.DatabasePath)
                : null;

            float s = Dpi;
            int rowH = S(36, s);
            int btnH = S(30, s);

            _btnDelete = MakeToolButton("Xóa", "danger", S(56, s), btnH, "Xóa ghi chú hiện tại", OnDeleteClick);
            _btnPrev = MakeToolButton("←", null, S(34, s), btnH, "Ghi chú trước", OnPrevClick);
            _lblPage = new Label
            {
                Text = "1/1",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = _pageLabelFont,
                Size = new Size(S(58, s), btnH)
            };
            _btnNext = MakeToolButton("→", null, S(34, s), btnH, "Ghi chú sau / Tạo ghi chú mới", OnNextClick);

            _cboFont = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = _btnFontRegular,
                Width = S(174, s),
                MaxDropDownItems = 14
            };
            _toolTip.SetToolTip(_cboFont, "Phông chữ");
            PopulateFontFamilies();
            _cboFont.SelectedIndexChanged += OnFontFamilyChanged;

            _cboSize = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = _btnFontRegular,
                Width = S(58, s),
                MaxDropDownItems = 14
            };
            _toolTip.SetToolTip(_cboSize, "Cỡ chữ");
            PopulateFontSizes();
            _cboSize.SelectedIndexChanged += OnFontSizeChanged;

            _btnInsertTime = MakeToolButton("Chèn giờ", null, S(86, s), btnH, "Chèn tên người dùng và ngày giờ hiện tại", OnInsertTimeClick);
            _btnInsertRule = MakeToolButton("Kẻ ngang", null, S(90, s), btnH, "Chèn đường kẻ ngang", OnInsertRuleClick);

            _btnBold = MakeToolButton("B", null, S(36, s), btnH, "In đậm (Ctrl+B)", OnBoldClick);
            _btnItalic = MakeToolButton("I", null, S(36, s), btnH, "In nghiêng (Ctrl+I)", OnItalicClick);
            _btnUnderline = MakeToolButton("U", null, S(36, s), btnH, "Gạch chân (Ctrl+U)", OnUnderlineClick);
            _btnStrikeout = MakeToolButton("S", null, S(36, s), btnH, "Gạch ngang", OnStrikeoutClick);
            _btnAlignLeft = MakeToolButton("Trái", null, S(52, s), btnH, "Căn trái", OnAlignLeftClick);
            _btnAlignCenter = MakeToolButton("Giữa", null, S(54, s), btnH, "Căn giữa", OnAlignCenterClick);
            _btnAlignRight = MakeToolButton("Phải", null, S(52, s), btnH, "Căn phải", OnAlignRightClick);
            _btnBullet = MakeToolButton("• DS", null, S(56, s), btnH, "Gạch đầu dòng", OnBulletClick);
            _btnOutdent = MakeToolButton("← Lề", null, S(58, s), btnH, "Giảm thụt lề", OnOutdentClick);
            _btnIndent = MakeToolButton("→ Lề", null, S(58, s), btnH, "Tăng thụt lề", OnIndentClick);

            var sep1 = MakeSeparator(btnH, s);
            var sep2 = MakeSeparator(btnH, s);
            var sep3 = MakeSeparator(btnH, s);
            var sep4 = MakeSeparator(btnH, s);
            _separators = new[] { sep1, sep2, sep3, sep4 };

            _rowNav.Height = rowH;
            _rowFormat.Height = rowH;
            LayoutRow(_rowNav, s,
                _btnDelete, _btnPrev, _lblPage, _btnNext, sep1, _cboFont, _cboSize, sep2, _btnInsertTime, _btnInsertRule);
            LayoutRow(_rowFormat, s,
                _btnBold, _btnItalic, _btnUnderline, _btnStrikeout, sep3,
                _btnAlignLeft, _btnAlignCenter, _btnAlignRight, sep4,
                _btnBullet, _btnOutdent, _btnIndent);

            _toolbarPanel.Padding = new Padding(0, S(4, s), 0, S(4, s));
            _toolbarPanel.Controls.Add(_rowFormat);
            _toolbarPanel.Controls.Add(_rowNav);

            _toolbarFrame.Padding = new Padding(1);
            _toolbarFrame.Height = rowH * 2 + S(10, s);
            _toolbarFrame.Controls.Add(_toolbarPanel);

            _editor = new RichTextBox
            {
                Dock = DockStyle.Fill,
                AcceptsTab = true,
                HideSelection = false,
                DetectUrls = false,
                Font = _defaultNoteFont
            };
            _editor.TextChanged += OnEditorTextChanged;
            _editor.SelectionChanged += OnEditorSelectionChanged;
            _editor.KeyDown += OnEditorKeyDown;

            var gap = new Panel { Dock = DockStyle.Top, Height = S(8, s) };
            Body.Controls.Add(_editor);
            Body.Controls.Add(gap);
            Body.Controls.Add(_toolbarFrame);

            _btnClose = AddButton("Đóng", "primary", delegate { Close(); });
            CancelButton = _btnClose;

            // Đăng ký Load sau ThemedDialog để ApplyDialogTheme chạy trước rồi mới nạp dữ liệu.
            Load += delegate { InitializeNotes(); };
        }

        private static string BuildSubtitle(UserSession session)
        {
            string user = session != null && !string.IsNullOrEmpty(session.UserName) ? session.UserName : "";
            return string.IsNullOrEmpty(user)
                ? "Ghi chú cá nhân — tự lưu khi chuyển trang hoặc đóng"
                : "Ghi chú cá nhân (" + user + ") — tự lưu khi chuyển trang hoặc đóng";
        }

        private static int S(int pxAt96, float dpiScale)
        {
            return Math.Max(1, (int)Math.Round(pxAt96 * dpiScale));
        }

        private FlatButton MakeToolButton(string text, string tag, int width, int height, string tip, EventHandler onClick)
        {
            float s = Dpi;
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Font = _btnFontRegular,
                Size = new Size(width, height),
                Radius = S(6, s),
                BorderWidth = 1.4f
            };
            if (onClick != null)
                btn.Click += onClick;
            if (!string.IsNullOrEmpty(tip))
                _toolTip.SetToolTip(btn, tip);
            return btn;
        }

        private static Panel MakeSeparator(int height, float s)
        {
            return new Panel { Size = new Size(1, Math.Max(8, height - S(8, s))) };
        }

        private static void LayoutRow(Panel row, float s, params Control[] items)
        {
            int x = S(8, s);
            int gap = S(4, s);
            int sepGap = S(6, s);
            for (int i = 0; i < items.Length; i++)
            {
                Control c = items[i];
                bool isSep = c is Panel && c.Width == 1;
                if (i > 0)
                    x += isSep ? sepGap : gap;
                int y = (row.Height - c.Height) / 2;
                c.Location = new Point(x, Math.Max(0, y));
                row.Controls.Add(c);
                x += c.Width + (isSep ? sepGap : 0);
            }
        }

        protected override void ApplyDialogTheme()
        {
            bool prevSuppress = _suppressChanges;
            _suppressChanges = true;
            try
            {
                base.ApplyDialogTheme();
                ThemeTokens t = ThemeManager.Current;
                _toolbarFrame.BackColor = Draw.FieldBorder(t);
                foreach (Panel sep in _separators)
                    sep.BackColor = t.Border;
                ApplyFormatButtonFonts();
                SyncToolbarStates();
                if (!_isDirty && _editor != null && _editor.IsHandleCreated)
                {
                    _editor.Modified = false;
                    _loadedRtf = _editor.Rtf;
                }
            }
            finally
            {
                _suppressChanges = prevSuppress;
            }
        }

        private void ApplyFormatButtonFonts()
        {
            _btnBold.Font = _btnFontBold;
            _btnItalic.Font = _btnFontItalic;
            _btnUnderline.Font = _btnFontUnderline;
            _btnStrikeout.Font = _btnFontStrikeout;
        }

        private void InitializeNotes()
        {
            if (_service == null || string.IsNullOrEmpty(_userId))
            {
                _currentNote = null;
                _currentIndex = 0;
                _totalCount = 1;
                LoadRecordIntoEditor(null);
                UpdateNavigationUi();
                SyncToolbarStates();
                return;
            }

            try
            {
                int total;
                QuickNoteRecord first = _service.OpenInitial(_userId, CreateEmptyRtfBytes(), out total);
                _totalCount = total;
                _currentIndex = total > 0 ? 0 : -1;
                LoadRecordIntoEditor(first);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không nạp được ghi chú: " + UserError.Text(ex));
                _currentNote = null;
                _totalCount = 0;
                _currentIndex = -1;
                LoadRecordIntoEditor(null);
            }
            UpdateNavigationUi();
            SyncToolbarStates();
        }

        private void LoadRecordIntoEditor(QuickNoteRecord record)
        {
            _currentNote = record;
            _suppressChanges = true;
            try
            {
                ImportRtfBytes(_editor, record == null ? null : record.NoteData, _defaultNoteFont);
                _editor.SelectionStart = _editor.TextLength;
                _editor.SelectionLength = 0;
                _editor.Modified = false;
                _isDirty = false;
                _loadedRtf = _editor.Rtf;
            }
            finally
            {
                _suppressChanges = false;
            }
        }

        private bool HasUnsavedChanges()
        {
            if (_isDirty || _editor.Modified)
                return true;
            return !string.Equals(_editor.Rtf, _loadedRtf, StringComparison.Ordinal);
        }

        private void SaveCurrentIfDirty()
        {
            if (_service == null || string.IsNullOrEmpty(_userId) || !HasUnsavedChanges())
                return;

            try
            {
                byte[] bytes = ExportRtfBytes(_editor);
                if (_currentNote == null)
                {
                    if (IsCurrentNoteEmpty())
                        return;
                    _currentNote = _service.Create(_userId, bytes, AuditText.ExtractQuickNoteTitle(_editor.Text));
                    _totalCount = _service.Count(_userId);
                    _currentIndex = _totalCount - 1;
                }
                else
                {
                    _service.Save(_currentNote.Id, bytes, _userId, AuditText.ExtractQuickNoteTitle(_editor.Text));
                    _currentNote.NoteData = bytes;
                }
                _loadedRtf = _editor.Rtf;
                _editor.Modified = false;
                _isDirty = false;
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được ghi chú: " + UserError.Text(ex));
            }
        }

        private void UpdateNavigationUi()
        {
            bool empty = IsCurrentNoteEmpty();
            _lblPage.Text = QuickNoteRules.FormatPageIndicator(_currentIndex, _totalCount);
            _btnDelete.Enabled = _currentNote != null;
            _btnPrev.Enabled = QuickNoteRules.CanGoPrevious(_currentIndex);
            _btnNext.Enabled = QuickNoteRules.CanGoNext(_currentIndex, _totalCount, empty);
        }

        private void OnPrevClick(object sender, EventArgs e)
        {
            if (_service == null || !QuickNoteRules.CanGoPrevious(_currentIndex))
                return;
            SaveCurrentIfDirty();
            _currentIndex--;
            _totalCount = _service.Count(_userId);
            if (_currentIndex >= _totalCount)
                _currentIndex = _totalCount - 1;
            LoadRecordIntoEditor(_service.LoadAt(_userId, _currentIndex));
            UpdateNavigationUi();
            SyncToolbarStates();
            _editor.Focus();
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_service == null || _totalCount <= 0)
                return;
            bool isEmpty = IsCurrentNoteEmpty();
            if (!QuickNoteRules.CanGoNext(_currentIndex, _totalCount, isEmpty))
                return;

            SaveCurrentIfDirty();
            if (_currentIndex < _totalCount - 1)
            {
                _currentIndex++;
                LoadRecordIntoEditor(_service.LoadAt(_userId, _currentIndex));
            }
            else
            {
                QuickNoteRecord created = _service.Create(_userId, CreateEmptyRtfBytes());
                _totalCount++;
                _currentIndex = _totalCount - 1;
                LoadRecordIntoEditor(created);
            }
            UpdateNavigationUi();
            SyncToolbarStates();
            _editor.Focus();
        }

        private void OnDeleteClick(object sender, EventArgs e)
        {
            if (_service == null || _currentNote == null)
                return;
            if (!ConfirmDelete())
                return;

            try
            {
                _service.Delete(_currentNote.Id, AuditText.ExtractQuickNoteTitle(_editor.Text));
                _isDirty = false;
                _editor.Modified = false;
                _totalCount = _service.Count(_userId);
                _currentIndex = QuickNoteRules.IndexAfterDelete(_currentIndex, _totalCount);
                QuickNoteRecord next = _currentIndex >= 0 ? _service.LoadAt(_userId, _currentIndex) : null;
                LoadRecordIntoEditor(next);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không xóa được ghi chú: " + UserError.Text(ex));
            }
            UpdateNavigationUi();
            SyncToolbarStates();
            _editor.Focus();
        }

        private bool ConfirmDelete()
        {
            const string msg = QuickNoteConstants.DeleteConfirmMessage;
            if (DeleteConfirmForTest != null)
                return DeleteConfirmForTest(msg);
            return Msg.Confirm(this, msg);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveCurrentIfDirty();
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _toolTip.Dispose();
            base.Dispose(disposing);
            if (disposing)
            {
                _defaultNoteFont.Dispose();
                _btnFontRegular.Dispose();
                _btnFontBold.Dispose();
                _btnFontItalic.Dispose();
                _btnFontUnderline.Dispose();
                _btnFontStrikeout.Dispose();
                _pageLabelFont.Dispose();
            }
        }
    }
}
