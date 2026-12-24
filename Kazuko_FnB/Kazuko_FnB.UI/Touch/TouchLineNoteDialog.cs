using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Hộp toàn màn hình "CHỌN GHI CHÚ PHA CHẾ" bản cảm ứng (docs/specs/pos-cam-ung/ghi-chu.md §1–§2):
    /// - Tiêu đề đỏ sẫm "CHỌN GHI CHÚ PHA CHẾ".
    /// - Lưới ghi chú mẫu phẳng (TouchPagedGrid, mặc định 4 cột x 5 dòng, khóa touch.lineNote, có nút bánh răng).
    /// - Chạm một ô là nhận ngay tên đó và đóng hộp.
    /// - Đáy: "GHI CHÚ KHÁC", "Danh mục ghi chú" (chỉ hiện với quản trị), bên phải "Hủy bỏ".
    /// Giữ chữ ký TouchLineNoteDialog.Ask (null = hủy, chuỗi = ghi chú mới, rỗng = xóa).
    /// Hỗ trợ IScreenPreview cho id "cam-ung-ghi-chu" và hook không chặn cho selftest.
    /// </summary>
    internal sealed class TouchLineNoteDialog : BaseForm, IScreenPreview
    {
        public const int DefaultColumns = 4;
        public const int DefaultRows = 5;
        internal const string ScreenTitle = "CHỌN GHI CHÚ PHA CHẾ";
        internal const string OtherNoteTitle = "NHẬP GHI CHÚ";

        internal static Func<string, string, string> PromptOverrideForTest { get; set; }

        private readonly string _databasePath;
        private readonly UserSession _actor;
        private readonly bool _canManage;
        private readonly string _itemName;
        private readonly bool _built;

        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = ScreenTitle };
        private readonly TouchPagedGrid _noteGrid = new TouchPagedGrid(DefaultColumns, DefaultRows, 0.5f);
        private readonly TouchButton _btnOther = new TouchButton { Text = "GHI CHÚ KHÁC" };
        private readonly TouchButton _btnCatalog = new TouchButton { Text = "Danh mục ghi chú" };
        private readonly TouchButton _btnCancel = new TouchButton { Text = "Hủy bỏ" };

        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private readonly List<LineNoteNode> _presets = new List<LineNoteNode>();

        public string Result { get; private set; }
        internal bool SuppressPopup { get; set; }
        internal string LastWarningForTest { get; private set; }
        internal Action CatalogOverrideForTest { get; set; }

        internal Label TitleLabelForTest { get { return _lblTitle; } }
        internal TouchPagedGrid PresetGridForTest { get { return _noteGrid; } }
        internal TouchButton OtherButtonForTest { get { return _btnOther; } }
        internal TouchButton CatalogButtonForTest { get { return _btnCatalog; } }
        internal TouchButton CancelButtonForTest { get { return _btnCancel; } }
        internal void PressEscapeForTest() { OnKeyDown(new KeyEventArgs(Keys.Escape)); }

        public TouchLineNoteDialog(string itemName, string initial, IList<LineNoteNode> nodes)
            : this(null, AppSession.Current, itemName, initial, nodes)
        {
        }

        public TouchLineNoteDialog(
            string databasePath,
            UserSession actor,
            string itemName,
            string initial,
            IList<LineNoteNode> nodes)
        {
            _databasePath = databasePath;
            _actor = actor;
            _canManage = LineNoteService.CanManage(actor);
            _itemName = itemName ?? "";

            Text = ScreenTitle;
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            KeyPreview = true;
            BackColor = TouchPalette.OrderBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            if (nodes != null)
                _presets.AddRange(nodes);

            BuildControls();
            ApplySavedGridConfig();
            _built = true;
            PopulatePresets();
            PerformLayout();
        }

        public static string Ask(IWin32Window owner, string databasePath, string itemName, string initial, bool suppressPopup = false)
        {
            if (PromptOverrideForTest != null)
                return PromptOverrideForTest(itemName, initial);
            if (suppressPopup)
                return null;
            List<LineNoteNode> nodes = LoadPresetNodesSafe(databasePath);
            using (var dlg = new TouchLineNoteDialog(databasePath, AppSession.Current, itemName, initial, nodes))
            {
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Result : null;
            }
        }

        public static TouchLineNoteDialog CreateForPreview(UserSession session)
        {
            string dbPath = session != null ? session.DatabasePath : null;
            List<LineNoteNode> nodes = !string.IsNullOrEmpty(dbPath) ? LoadPresetNodesSafe(dbPath) : null;
            if (nodes == null || nodes.Count == 0)
                nodes = CreatePreviewSampleNodes();
            var dlg = new TouchLineNoteDialog(dbPath, session, "Trà đào cam sả", "Ít đường", nodes);
            dlg.SuppressPopup = true;
            dlg.WindowState = FormWindowState.Normal;
            dlg.Size = new Size(1366, 768);
            return dlg;
        }

        internal static TouchTextPromptDialog CreateOtherNoteDialog(string itemName)
        {
            return new TouchTextPromptDialog(OtherNoteTitle, BuildOtherNotePrompt(itemName), "", false);
        }

        internal static List<LineNoteNode> CreatePreviewSampleNodes()
        {
            return new List<LineNoteNode>
            {
                new LineNoteNode { Id = "1", ParentId = "", Name = "Đường" },
                new LineNoteNode { Id = "2", ParentId = "1", Name = "Ít đường" },
                new LineNoteNode { Id = "3", ParentId = "1", Name = "Không đường" },
                new LineNoteNode { Id = "4", ParentId = "", Name = "Đá" },
                new LineNoteNode { Id = "5", ParentId = "4", Name = "Ít đá" },
                new LineNoteNode { Id = "6", ParentId = "4", Name = "Đá riêng" },
                new LineNoteNode { Id = "7", ParentId = "", Name = "Không hành" },
                new LineNoteNode { Id = "8", ParentId = "", Name = "Mang đi" }
            };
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

        public void ReloadPresets()
        {
            if (string.IsNullOrEmpty(_databasePath))
                return;
            _presets.Clear();
            _presets.AddRange(LoadPresetNodesSafe(_databasePath));
            PopulatePresets();
        }

        internal int FindPresetIndexForTest(string noteId)
        {
            for (int i = 0; i < _noteGrid.ItemCount; i++)
            {
                TouchGridTile tile = _noteGrid.GetItemAt(i);
                var nd = tile != null ? tile.Tag as LineNoteNode : null;
                if (nd != null && string.Equals(nd.Id, noteId, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private static List<LineNoteNode> LoadPresetNodesSafe(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                return new List<LineNoteNode>();
            try
            {
                return new LineNoteService(databasePath).LoadAll();
            }
            catch (Exception)
            {
                return new List<LineNoteNode>();
            }
        }

        private static string BuildOtherNotePrompt(string itemName)
        {
            return string.IsNullOrWhiteSpace(itemName)
                ? "Để trống và bấm Đồng ý để xóa ghi chú"
                : (itemName.Trim() + " — để trống để xóa ghi chú");
        }

        private void BuildControls()
        {
            _header.BackColor = TouchPalette.OrderBackground;
            _header.Paint += PaintHeaderBanner;

            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.DarkRedBannerBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.AutoEllipsis = true;
            _header.Controls.Add(_lblTitle);

            _noteGrid.SurfaceBackColor = TouchPalette.OrderBackground;
            _noteGrid.CellGap = 6;
            _noteGrid.EmptyText = "Chưa có ghi chú mẫu.";
            _noteGrid.ShowSettingsButton = true;
            _noteGrid.TileTapped += OnNoteTileTapped;
            _noteGrid.SettingsRequested += delegate { OpenGridSettings(); };

            SetupBottomButton(_btnOther, TouchPalette.LineEditPlusBack);
            _btnOther.Click += delegate { DoEnterOtherNote(); };

            SetupBottomButton(_btnCatalog, TouchPalette.LineEditTransferBack);
            _btnCatalog.Visible = _canManage;
            _btnCatalog.Click += delegate { DoOpenCatalog(); };

            SetupBottomButton(_btnCancel, TouchPalette.OpenBillCloseBack);
            _btnCancel.Click += delegate
            {
                Result = null;
                DialogResult = DialogResult.Cancel;
                Close();
            };

            Controls.AddRange(new Control[]
            {
                _header, _noteGrid, _btnOther, _btnCatalog, _btnCancel
            });
        }

        private void SetupBottomButton(TouchButton btn, Color fill)
        {
            btn.Font = _btnFont;
            btn.FillColor = fill;
            btn.ForeColor = TouchPalette.TextLight;
        }

        private void PaintHeaderBanner(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = DeviceDpi / 96f;
            var rf = new RectangleF(1f, 1f, Math.Max(2f, _header.ClientSize.Width - 2.5f), Math.Max(2f, _header.ClientSize.Height - 2.5f));
            using (GraphicsPath path = Draw.Rounded(rf, 6f * s))
            {
                using (var br = new SolidBrush(TouchPalette.DarkRedBannerBack))
                    g.FillPath(br, path);
                using (var pen = new Pen(TouchPalette.ButtonLightBorder, 1.2f * s))
                    g.DrawPath(pen, path);
            }
        }

        private void ApplySavedGridConfig()
        {
            TouchGridConfig saved = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyLineNote,
                TouchGridDefaults.CreateLineNoteDefault());
            if (saved != null)
                _noteGrid.ApplyGridConfig(saved);
        }

        private void OpenGridSettings()
        {
            TouchGridConfig defaultTemplate = TouchGridDefaults.CreateLineNoteDefault();
            TouchGridConfig current = _noteGrid.GridConfig != null
                ? _noteGrid.GridConfig.Clone()
                : defaultTemplate.Clone();
            current.GridKey = TouchGridDefaults.KeyLineNote;

            TouchGridConfig updated = TouchColumnChooserForm.Ask(
                this,
                "Ghi chú",
                current,
                BuildSampleTile(),
                SuppressPopup);
            if (updated == null)
                return;
            updated.GridKey = TouchGridDefaults.KeyLineNote;
            try
            {
                TouchGridSettingsStore.Save(updated);
            }
            catch (IOException ex)
            {
                ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowWarning("Không lưu được thiết lập lưới: " + UserError.Text(ex));
            }
            _noteGrid.ApplyGridConfig(updated);
        }

        private TouchGridTile BuildSampleTile()
        {
            string sampleName = _presets.Count > 0 && !string.IsNullOrWhiteSpace(_presets[0].Name)
                ? _presets[0].Name.Trim()
                : "Ít đường";
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            values[TouchGridDefaults.FieldName] = sampleName;
            return new TouchGridTile
            {
                Title = sampleName,
                BackColor = TouchPalette.NotePresetBack,
                ForeColor = TouchPalette.TextLight,
                ColumnValues = values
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
                string name = node.Name.Trim();
                var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                values[TouchGridDefaults.FieldName] = name;
                tiles.Add(new TouchGridTile
                {
                    Tag = node,
                    Title = name,
                    BackColor = TouchPalette.NotePresetBack,
                    ForeColor = TouchPalette.TextLight,
                    ColumnValues = values
                });
            }
            _noteGrid.SetItems(tiles, true);
        }

        private void OnNoteTileTapped(object sender, TouchTileTapEventArgs e)
        {
            var node = e.Tile != null ? e.Tile.Tag as LineNoteNode : null;
            if (node == null)
                return;
            Result = (node.Name ?? "").Trim();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoEnterOtherNote()
        {
            string prompt = BuildOtherNotePrompt(_itemName);
            string entered = TouchTextPromptDialog.Ask(this, OtherNoteTitle, prompt, "", false, SuppressPopup);
            if (entered == null)
                return;
            Result = entered;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DoOpenCatalog()
        {
            if (!_canManage)
                return;
            if (CatalogOverrideForTest != null)
            {
                CatalogOverrideForTest();
                ReloadPresets();
                return;
            }
            if (string.IsNullOrEmpty(_databasePath) || SuppressPopup)
                return;
            using (var dlg = new TouchLineNoteCatalogForm(_databasePath, _actor))
            {
                dlg.ShowDialog(this);
            }
            ReloadPresets();
        }

        private void ShowWarning(string message)
        {
            LastWarningForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                Result = null;
                DialogResult = DialogResult.Cancel;
                Close();
            }
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (!_built || w < 300 || h < 240)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(6, (int)(8 * s));
            int gap = Math.Max(6, (int)(8 * s));
            int innerW = Math.Max(160, w - pad * 2);

            int headerH = Math.Max(40, Math.Min((int)(52 * s), h * 7 / 100));
            _header.SetBounds(pad, pad, innerW, headerH);
            int insetY = Math.Max(3, (int)(3 * s));
            _lblTitle.SetBounds(pad, insetY, Math.Max(60, innerW - pad * 2), Math.Max(20, headerH - insetY * 2));

            int btnH = Math.Max(48, Math.Min((int)(58 * s), h * 8 / 100));
            int btnY = h - pad - btnH;

            int otherW = Math.Max((int)(200 * s), w * 18 / 100);
            int catalogW = _canManage ? Math.Max((int)(220 * s), w * 20 / 100) : 0;
            int cancelW = Math.Max((int)(160 * s), w * 14 / 100);
            int minTotal = otherW + catalogW + cancelW + gap * (_canManage ? 2 : 1);
            if (minTotal > innerW && minTotal > 0)
            {
                float ratio = (innerW - gap * (_canManage ? 2 : 1)) / (float)(otherW + catalogW + cancelW);
                otherW = Math.Max(90, (int)(otherW * ratio));
                catalogW = _canManage ? Math.Max(90, (int)(catalogW * ratio)) : 0;
                cancelW = Math.Max(80, innerW - otherW - catalogW - gap * (_canManage ? 2 : 1));
            }

            _btnOther.SetBounds(pad, btnY, otherW, btnH);
            if (_canManage)
                _btnCatalog.SetBounds(pad + otherW + gap, btnY, catalogW, btnH);
            _btnCancel.SetBounds(w - pad - cancelW, btnY, cancelW, btnH);

            int gridY = _header.Bottom + gap;
            int gridH = Math.Max(100, btnY - gridY - gap);
            _noteGrid.SetBounds(pad, gridY, innerW, gridH);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
