using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Hộp Thêm / Sửa TV quảng cáo (docs/specs/tv-quang-cao/giao-dien.md §1 Tab 1):
    /// Tên TV (≤ 40), Khu vực (DKHUVUC + "(Không)"), Danh sách phát, Chữ chạy (≤ 180 + đếm ký tự),
    /// Âm lượng (0–100 thanh trượt), Hiệu ứng chuyển (Không / Mờ dần).
    /// </summary>
    internal sealed class TvDeviceEditDialog : ThemedDialog
    {
        private sealed class OptionItem
        {
            public string Id;
            public string Text;
            public override string ToString() { return Text ?? ""; }
        }

        private readonly TvConfig _config;
        private readonly TvDevice _source;
        private readonly IList<AreaRow> _initialAreas;
        private readonly Font _font;
        private readonly Font _smallFont;
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();

        private readonly InputBox _txtName = new InputBox();
        private readonly LookupCombo _cboArea = new LookupCombo { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly ComboBox _cboPlaylist = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        private readonly InputBox _txtTicker = new InputBox();
        private readonly Label _lblTickerCount = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight, Tag = "muted", UseMnemonic = false };
        private readonly TrackBar _trkVolume = new TrackBar { Minimum = TvDevice.MinVolume, Maximum = TvDevice.MaxVolume, TickFrequency = 10, SmallChange = 5, LargeChange = 10, AutoSize = false };
        private readonly Label _lblVolumeValue = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false };
        private readonly ComboBox _cboTransition = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };

        public TvDevice Result { get; private set; }
        internal ComboBox AreaComboForTest { get { return _cboArea; } }

        public TvDeviceEditDialog(TvConfig config, TvDevice existing, IList<AreaRow> areas)
            : base(
                existing == null ? "THÊM TV QUẢNG CÁO" : "SỬA TV QUẢNG CÁO",
                "Cấu hình tên, khu vực, danh sách phát, chữ chạy và âm lượng cho TV",
                560,
                390)
        {
            _config = config ?? TvConfig.CreateDefault();
            _source = existing != null ? existing.Clone() : new TvDevice();
            _initialAreas = areas;

            _font = TvUiHelpers.MakeFont(ThemeManager.BodyFontSize, false);
            _smallFont = TvUiHelpers.MakeFont(ThemeManager.SmallFontSize, false);

            CancelButton = AddButton("Hủy", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            FlatButton ok = AddButton("Đồng ý", "primary", delegate { OnOkClick(); });
            AcceptButton = ok;

            BuildBody(Dpi, areas);
            FitBody(560, 306);
            LoadValues();
            ApplyDialogTheme();
            Shown += delegate { _txtName.Focus(); };
        }

        private void BuildBody(float s, IList<AreaRow> areas)
        {
            var table = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7
            };
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(136 * s)));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int rowH = (int)Math.Round(42 * s);
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 0 Tên TV
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 1 Khu vực
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 2 Danh sách phát
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 3 Chữ chạy
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, (int)Math.Round(22 * s))); // 4 Đếm ký tự
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 5 Âm lượng
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, rowH));                 // 6 Hiệu ứng chuyển

            _txtName.Inner.Font = _font;
            _txtName.Inner.MaxLength = TvDevice.MaxNameLength;
            _txtName.Placeholder = "Ví dụ: TV Sân vườn, TV Tầng 1…";
            _txtName.Dock = DockStyle.Fill;
            _txtName.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            AddLabeledRow(table, 0, "Tên TV *", _txtName);

            _cboArea.Font = _font;
            _cboArea.SetItems(BuildAreaItems(areas));
            _cboArea.CatalogLink = CatalogLinks.ForFilter(CatalogLinks.Areas(AppSession.Current, LoadAreaFilterItems));
            AddLabeledRow(table, 1, "Khu vực", WrapCombo(_cboArea, s));

            _cboPlaylist.Font = _font;
            for (int i = 0; i < _config.Playlists.Count; i++)
            {
                TvPlaylist pl = _config.Playlists[i];
                _cboPlaylist.Items.Add(new OptionItem { Id = pl.Id, Text = pl.Name });
            }
            AddLabeledRow(table, 2, "Danh sách phát", WrapCombo(_cboPlaylist, s));

            _txtTicker.Inner.Font = _font;
            _txtTicker.Inner.MaxLength = TvDevice.MaxTickerLength;
            _txtTicker.Placeholder = "Để trống nếu không hiện chữ chạy ở đáy màn hình";
            _txtTicker.Dock = DockStyle.Fill;
            _txtTicker.Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s));
            _txtTicker.TextChanged += delegate { UpdateTickerCount(); };
            AddLabeledRow(table, 3, "Chữ chạy", _txtTicker);

            _lblTickerCount.Font = _smallFont;
            _lblTickerCount.Dock = DockStyle.Fill;
            table.Controls.Add(_lblTickerCount, 1, 4);

            var volPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            volPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            volPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, (int)Math.Round(54 * s)));
            volPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            _trkVolume.Dock = DockStyle.Fill;
            _trkVolume.ValueChanged += delegate { UpdateVolumeLabel(); };
            _lblVolumeValue.Font = _font;
            _lblVolumeValue.Dock = DockStyle.Fill;
            volPanel.Controls.Add(_trkVolume, 0, 0);
            volPanel.Controls.Add(_lblVolumeValue, 1, 0);
            AddLabeledRow(table, 5, "Âm lượng", volPanel);

            _cboTransition.Font = _font;
            _cboTransition.Items.Add(new OptionItem { Id = "1", Text = "Mờ dần" });
            _cboTransition.Items.Add(new OptionItem { Id = "0", Text = "Không" });
            AddLabeledRow(table, 6, "Hiệu ứng chuyển", WrapCombo(_cboTransition, s));

            Body.Controls.Add(table);
        }

        private void AddLabeledRow(TableLayoutPanel table, int row, string caption, Control field)
        {
            var lbl = new Label
            {
                Text = caption,
                Font = _font,
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            table.Controls.Add(lbl, 0, row);
            table.Controls.Add(field, 1, row);
        }

        private FieldFrame WrapCombo(ComboBox combo, float s)
        {
            var frame = new FieldFrame(combo, 0)
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, (int)(3 * s), 0, (int)(3 * s))
            };
            _frames.Add(frame);
            return frame;
        }

        private void LoadValues()
        {
            _txtName.Text = _source.Name ?? "";
            SelectOption(_cboArea, _source.AreaId ?? "");
            SelectOption(_cboPlaylist, string.IsNullOrEmpty(_source.PlaylistId) ? TvConfig.DefaultPlaylistId : _source.PlaylistId);
            _txtTicker.Text = _source.Ticker ?? "";
            _trkVolume.Value = TvDevice.ClampVolume(_source.Volume);
            SelectOption(_cboTransition, _source.Transition == TvTransition.None ? "0" : "1");
            UpdateTickerCount();
            UpdateVolumeLabel();
        }

        private IList<LookupItem> LoadAreaFilterItems()
        {
            UserSession session = AppSession.Current;
            if (session == null || string.IsNullOrEmpty(session.DatabasePath))
                return BuildAreaItems(_initialAreas);
            try
            {
                return BuildAreaItems(new AreaRepository(session.DatabasePath).LoadAll());
            }
            catch (DataAccessException)
            {
                return BuildAreaItems(_initialAreas);
            }
        }

        private static IList<LookupItem> BuildAreaItems(IList<AreaRow> areas)
        {
            var items = new List<LookupItem> { new LookupItem { Id = "", Name = "(Không)" } };
            if (areas != null)
            {
                for (int i = 0; i < areas.Count; i++)
                {
                    AreaRow a = areas[i];
                    if (a != null && !string.IsNullOrWhiteSpace(a.Id))
                        items.Add(new LookupItem { Id = a.Id, Name = a.Name ?? "" });
                }
            }
            return items;
        }

        private static void SelectOption(ComboBox combo, string id)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var li = combo.Items[i] as LookupItem;
                string itemId = li != null
                    ? (li.Id ?? "")
                    : (combo.Items[i] is OptionItem ? (((OptionItem)combo.Items[i]).Id ?? "") : null);
                if (itemId != null && string.Equals(itemId, id ?? "", StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0)
                combo.SelectedIndex = 0;
        }

        private void UpdateTickerCount()
        {
            int len = (_txtTicker.Text ?? "").Length;
            _lblTickerCount.Text = len + "/" + TvDevice.MaxTickerLength + " ký tự";
        }

        private void UpdateVolumeLabel()
        {
            _lblVolumeValue.Text = _trkVolume.Value + "%";
        }

        private void OnOkClick()
        {
            var area = _cboArea.SelectedItem as LookupItem;
            var pl = _cboPlaylist.SelectedItem as OptionItem;
            var tr = _cboTransition.SelectedItem as OptionItem;

            TvDevice candidate = _source.Clone();
            candidate.Name = (_txtName.Text ?? "").Trim();
            candidate.AreaId = area != null && !string.IsNullOrEmpty(area.Id) ? area.Id : null;
            candidate.PlaylistId = pl != null && !string.IsNullOrEmpty(pl.Id) ? pl.Id : TvConfig.DefaultPlaylistId;
            candidate.Ticker = (_txtTicker.Text ?? "").Trim();
            candidate.Volume = _trkVolume.Value;
            candidate.Transition = tr != null && tr.Id == "0" ? TvTransition.None : TvTransition.Fade;

            string err;
            if (!TvService.ValidateDevice(_config, candidate, out err))
            {
                Msg.Warning(this, err);
                _txtName.Focus();
                return;
            }

            Result = candidate.Clone();
            DialogResult = DialogResult.OK;
            Close();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            foreach (FieldFrame f in _frames)
                f.ApplyTheme(t, t.Background);
            _trkVolume.BackColor = t.Background;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _font.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
