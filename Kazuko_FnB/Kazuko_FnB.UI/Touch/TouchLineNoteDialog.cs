using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp sửa ghi chú dòng món bản cảm ứng:
    /// - Ô nhập (tối đa 255 ký tự) kèm nút Xóa nhanh.
    /// - Lưới ghi chú mẫu đọc từ DGHICHUPHACHE (giống LineNoteDialog; bảng rỗng thì ẩn lưới mẫu).
    /// - Bàn phím QWERTY tự vẽ trong app, nút Đồng ý / Hủy bỏ.
    /// Hỗ trợ IScreenPreview cho id "cam-ung-ghi-chu" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchLineNoteDialog : BaseForm, IScreenPreview
    {
        internal static Func<string, string, string> PromptOverrideForTest { get; set; }

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label();
        private readonly Label _lblSubtitle = new Label();
        private readonly TextBox _txtNote = new TextBox { MaxLength = LineNoteService.MaxNameLength };
        private readonly TouchButton _btnClear = new TouchButton { Text = "Xóa" };
        private readonly TouchPagedGrid _presetGrid = new TouchPagedGrid(3, 2, -0.5f);
        private readonly TouchQwertyKeyboard _keyboard = new TouchQwertyKeyboard();
        private readonly TouchButton _btnOk = new TouchButton { Text = "Đồng ý" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _subFont;
        private readonly Font _inputFont;
        private readonly Font _btnFont;
        private readonly List<LineNoteNode> _presets = new List<LineNoteNode>();

        public string Result { get; private set; }

        internal TextBox NoteBoxForTest { get { return _txtNote; } }
        internal TouchPagedGrid PresetGridForTest { get { return _presetGrid; } }
        internal TouchQwertyKeyboard KeyboardForTest { get { return _keyboard; } }
        internal TouchButton ClearButtonForTest { get { return _btnClear; } }
        internal TouchButton OkButtonForTest { get { return _btnOk; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }

        public TouchLineNoteDialog(string itemName, string initial, IList<LineNoteNode> nodes)
        {
            Text = "GHI CHÚ DÒNG";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.DialogBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(840 * s), (int)(560 * s));

            _titleFont = TouchPalette.CreateHeadingFont(3f, FontStyle.Bold);
            _subFont = TouchPalette.CreateBodyFont(0.5f, FontStyle.Regular);
            _inputFont = TouchPalette.CreateHeadingFont(2.5f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);

            if (nodes != null)
                _presets.AddRange(nodes);

            BuildControls(itemName ?? "", initial ?? "");
            PopulatePresets();
        }

        public static string Ask(IWin32Window owner, string databasePath, string itemName, string initial, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(itemName, initial);
            if (suppressPopup)
                return null;
            List<LineNoteNode> nodes = LoadPresetNodesSafe(databasePath);
            using (var dlg = new TouchLineNoteDialog(itemName, initial, nodes))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchLineNoteDialog CreateForPreview(UserSession session)
        {
            List<LineNoteNode> nodes = session != null && !string.IsNullOrEmpty(session.DatabasePath)
                ? LoadPresetNodesSafe(session.DatabasePath)
                : null;
            if (nodes == null || nodes.Count == 0)
            {
                nodes = new List<LineNoteNode>
                {
                    new LineNoteNode { Id = "1", ParentId = "", Name = "Ít đường" },
                    new LineNoteNode { Id = "2", ParentId = "", Name = "Không đường" },
                    new LineNoteNode { Id = "3", ParentId = "", Name = "Ít đá" },
                    new LineNoteNode { Id = "4", ParentId = "", Name = "Đá riêng" },
                    new LineNoteNode { Id = "5", ParentId = "", Name = "Không hành" },
                    new LineNoteNode { Id = "6", ParentId = "", Name = "Mang đi" }
                };
            }
            return new TouchLineNoteDialog("Trà đào cam sả", "Ít đường", nodes);
        }

        public void Preview(string option)
        {
            Size sz;
            if (TouchModeRunner.ParsePreviewSize(option, out sz))
            {
                WindowState = FormWindowState.Normal;
                Size = sz;
                PerformLayout();
            }
        }

        private static List<LineNoteNode> LoadPresetNodesSafe(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                return new List<LineNoteNode>();
            try
            {
                return new LineNoteRepository(databasePath).LoadAll();
            }
            catch (Exception)
            {
                return new List<LineNoteNode>();
            }
        }

        private void BuildControls(string itemName, string initial)
        {
            _header.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.Text = "GHI CHÚ DÒNG";
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblTitle.AutoEllipsis = true;

            _lblSubtitle.Text = itemName;
            _lblSubtitle.Font = _subFont;
            _lblSubtitle.ForeColor = TouchPalette.TextLight;
            _lblSubtitle.BackColor = TouchPalette.DialogHeaderBackground;
            _lblSubtitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblSubtitle.AutoEllipsis = true;

            _header.Controls.Add(_lblTitle);
            _header.Controls.Add(_lblSubtitle);

            _txtNote.Text = initial;
            _txtNote.Font = _inputFont;
            _txtNote.BackColor = TouchPalette.InputSurface;
            _txtNote.ForeColor = TouchPalette.TextDark;

            _btnClear.Font = _btnFont;
            _btnClear.FillColor = TouchPalette.WarningButtonBack;
            _btnClear.ForeColor = TouchPalette.TextLight;
            _btnClear.PreventFocus = true;
            _btnClear.Click += delegate
            {
                _txtNote.Text = "";
                _txtNote.Focus();
            };

            _presetGrid.SurfaceBackColor = TouchPalette.DialogBackground;
            _presetGrid.CellGap = 5;
            _presetGrid.TileTapped += OnPresetTapped;

            _keyboard.AttachTarget(() => _txtNote);
            _keyboard.CloseRequested += delegate { DialogResult = DialogResult.Cancel; Close(); };

            _btnOk.Font = _btnFont;
            _btnOk.FillColor = TouchPalette.SuccessButtonBack;
            _btnOk.ForeColor = TouchPalette.TextLight;
            _btnOk.Click += delegate { ConfirmAndClose(); };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.DangerButtonBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[]
            {
                _header, _txtNote, _btnClear, _presetGrid, _keyboard, _btnOk, _btnCancel
            });

            Shown += delegate
            {
                _txtNote.Focus();
                _txtNote.SelectAll();
            };
        }

        private void PopulatePresets()
        {
            var tiles = new List<TouchGridTile>(_presets.Count);
            for (int i = 0; i < _presets.Count; i++)
            {
                LineNoteNode node = _presets[i];
                if (node == null || string.IsNullOrWhiteSpace(node.Name))
                    continue;
                tiles.Add(new TouchGridTile
                {
                    Tag = node,
                    Title = node.Name,
                    BackColor = TouchPalette.NotePresetBack,
                    ForeColor = TouchPalette.TextLight
                });
            }
            _presetGrid.Visible = tiles.Count > 0;
            _presetGrid.SetItems(tiles, true);
        }

        private void OnPresetTapped(object sender, TouchTileTapEventArgs e)
        {
            var node = e.Tile != null ? e.Tile.Tag as LineNoteNode : null;
            if (node == null)
                return;
            // Giống LineNoteDialog: chạm một ghi chú mẫu điền nội dung vào ô nhập.
            _txtNote.Text = node.Name ?? "";
            _txtNote.SelectionStart = _txtNote.Text.Length;
            _txtNote.SelectionLength = 0;
        }

        private void ConfirmAndClose()
        {
            Result = (_txtNote.Text ?? "").Trim();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
            else if (e.KeyCode == Keys.Enter)
            {
                ConfirmAndClose();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 300 || h < 240)
                return;

            int pad = (int)(12 * s);
            int gap = (int)(8 * s);
            int headerH = (int)(58 * s);
            _header.SetBounds(0, 0, w, headerH);
            _lblTitle.SetBounds(pad, (int)(6 * s), w - pad * 2, (int)(26 * s));
            _lblSubtitle.SetBounds(pad, (int)(32 * s), w - pad * 2, (int)(22 * s));

            int y = headerH + pad;
            int cw = w - pad * 2;
            int inputH = (int)(42 * s);
            int clearW = (int)(92 * s);
            _txtNote.SetBounds(pad, y + (int)(2 * s), Math.Max(100, cw - clearW - gap), inputH);
            _btnClear.SetBounds(pad + cw - clearW, y, clearW, inputH);
            y += inputH + gap;

            int bottomH = (int)(52 * s);
            int availH = Math.Max(160, h - y - bottomH - pad * 2);

            if (_presets.Count > 0)
            {
                int presetH = Math.Max((int)(110 * s), availH * 38 / 100);
                _presetGrid.SetBounds(pad, y, cw, presetH);
                int kbY = y + presetH + gap;
                _keyboard.SetBounds(pad, kbY, cw, Math.Max(120, h - kbY - bottomH - pad * 2));
            }
            else
            {
                _keyboard.SetBounds(pad, y, cw, availH);
            }

            int by = h - pad - bottomH;
            int bw = (cw - gap) / 2;
            _btnOk.SetBounds(pad, by, bw, bottomH);
            _btnCancel.SetBounds(pad + bw + gap, by, cw - bw - gap, bottomH);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(TouchPalette.DialogHeaderBackground, 2f))
                e.Graphics.DrawRectangle(pen, 1, 1, ClientSize.Width - 2, ClientSize.Height - 2);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _subFont.Dispose();
                _inputFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
