using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp thoại Thêm / Sửa một Trạm chế biến (docs/specs/tram-che-bien/giao-dien.md §1).
    /// Lưu ghi ngay vào file phụ &lt;CSDL&gt;_TRAM.FDB qua <see cref="KitchenStationService"/>.
    /// </summary>
    internal sealed partial class KitchenStationEditDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly KitchenStationService _service;
        private readonly KitchenStation _station;
        private readonly List<FieldFrame> _frames = new List<FieldFrame>();

        private readonly InputBox _txtName = new InputBox { Placeholder = "VD: Quầy trà sữa, Bếp mì..." };
        private readonly ComboBox _cboPrinter = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat
        };
        private readonly NumberBox _numCopies = new NumberBox
        {
            Minimum = 1,
            Maximum = 5,
            DecimalPlaces = 0,
            ThousandsSeparator = false,
            BorderStyle = BorderStyle.None
        };
        private readonly ComboBox _cboDisplayMode = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat
        };
        private readonly ThemedCheckBox _chkActive = new ThemedCheckBox { Text = "Đang dùng", AutoSize = false };
        private Label _lblCopiesHint;

        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnClose;

        public string SavedId { get; private set; }

        internal InputBox NameBoxForTest { get { return _txtName; } }
        internal ComboBox PrinterComboForTest { get { return _cboPrinter; } }
        internal NumberBox CopiesBoxForTest { get { return _numCopies; } }
        internal ComboBox DisplayModeComboForTest { get { return _cboDisplayMode; } }
        internal ThemedCheckBox ActiveCheckForTest { get { return _chkActive; } }
        internal FlatButton SaveButtonForTest { get { return _btnSave; } }

        public KitchenStationEditDialog(UserSession session, KitchenStation existing, IList<string> installedPrinters = null)
            : base(
                existing == null ? "TRẠM CHẾ BIẾN - THÊM MỚI" : "TRẠM CHẾ BIẾN - SỬA",
                "Lưu ghi ngay vào dữ liệu trạm chế biến",
                460,
                340)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new KitchenStationService(session.DatabasePath);
            _station = existing != null
                ? new KitchenStation
                {
                    Id = existing.Id,
                    Name = existing.Name,
                    PrinterName = existing.PrinterName,
                    Copies = existing.Copies,
                    Active = existing.Active,
                    SortOrder = existing.SortOrder,
                    DisplayMode = existing.DisplayMode
                }
                : new KitchenStation
                {
                    Copies = Math.Max(1, Math.Min(5, SystemConfig.SoLienInCheBien)),
                    Active = true,
                    DisplayMode = KitchenDisplayMode.Paper
                };

            FitBody(IsMilkTeaLabelsUiEnabled ? 480 : 440, IsMilkTeaLabelsUiEnabled ? 364 : 224);
            Body.AutoScroll = false;

            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSave = AddButton("Lưu", "primary", delegate { DoSave(); });
            CancelButton = _btnClose;
            AcceptButton = _btnSave;

            IList<string> printers = installedPrinters ?? KitchenPrintCoordinator.LoadInstalledPrinters();
            BuildFields(printers);
            if (IsMilkTeaLabelsUiEnabled)
                BuildLabelFields(printers);
            BindValues();
            if (IsMilkTeaLabelsUiEnabled)
                BindLabelValues();
            ApplyDialogTheme();

            Shown += delegate
            {
                _txtName.Inner.Focus();
                _txtName.Inner.SelectAll();
            };
        }

        private void BuildFields(IList<string> installedPrinters)
        {
            float s = Dpi;
            int leftPad = (int)(14 * s);
            int labelW = (int)(110 * s);
            int gap = (int)(8 * s);
            int editX = leftPad + labelW + gap;
            int editW = Math.Max((int)(200 * s), Body.ClientSize.Width - editX - leftPad);
            int rowH = (int)(32 * s);
            int step = (int)(40 * s);
            int y = (int)(12 * s);

            // 1. Tên trạm
            AddLabel("Tên trạm *", leftPad, y, labelW, rowH);
            _txtName.SetBounds(editX, y, editW, rowH);
            _txtName.Inner.MaxLength = 200;
            _txtName.TabIndex = 0;
            Body.Controls.Add(_txtName);
            y += step;

            // 2. Máy in (trạm mặc định để trống hiện "Mặc định của Windows")
            AddLabel("Máy in", leftPad, y, labelW, rowH);
            bool isDefault = KitchenStationConstants.IsDefaultStation(_station.Id);
            _cboPrinter.Items.Add(isDefault ? KitchenStationConstants.WindowsDefaultPrinterLabel : "");
            if (installedPrinters != null)
            {
                for (int i = 0; i < installedPrinters.Count; i++)
                {
                    string p = (installedPrinters[i] ?? "").Trim();
                    if (p.Length > 0 && !ContainsIgnoreCase(_cboPrinter.Items, p, 1))
                        _cboPrinter.Items.Add(p);
                }
            }
            string existingPrinter = (_station.PrinterName ?? "").Trim();
            if (existingPrinter.Length > 0 && !ContainsIgnoreCase(_cboPrinter.Items, existingPrinter, 1))
                _cboPrinter.Items.Add(existingPrinter);

            var printerFrame = new FieldFrame(_cboPrinter, 0);
            printerFrame.SetBounds(editX, y, editW, rowH);
            printerFrame.TabIndex = 1;
            _frames.Add(printerFrame);
            Body.Controls.Add(printerFrame);
            y += step;

            // 3. Số liên (1-5)
            AddLabel("Số liên", leftPad, y, labelW, rowH);
            var copiesFrame = new FieldFrame(_numCopies, 0);
            copiesFrame.SetBounds(editX, y, (int)(110 * s), rowH);
            copiesFrame.TabIndex = 2;
            _frames.Add(copiesFrame);
            Body.Controls.Add(copiesFrame);

            _lblCopiesHint = new Label
            {
                Text = "(1 – 5 liên)",
                AutoSize = false,
                Tag = "muted",
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            _lblCopiesHint.SetBounds(copiesFrame.Right + (int)(10 * s), y, Math.Max((int)(120 * s), editX + editW - copiesFrame.Right - (int)(10 * s)), rowH);
            Body.Controls.Add(_lblCopiesHint);
            y += step;

            // 4. Nhận món (In giấy / Màn hình / In + Màn hình)
            // Gói không có màn hình bếp: ẩn hàng này, mọi trạm in giấy; chế độ đã đặt vẫn giữ trong CSDL.
            bool hasScreen = FeatureGate.Has(FeaturePart.Bep);
            if (hasScreen)
                AddLabel("Nhận món", leftPad, y, labelW, rowH);
            _cboDisplayMode.Items.Add(KdsRules.StationModeLabel(KitchenDisplayMode.Paper));
            _cboDisplayMode.Items.Add(KdsRules.StationModeLabel(KitchenDisplayMode.Screen));
            _cboDisplayMode.Items.Add(KdsRules.StationModeLabel(KitchenDisplayMode.PaperAndScreen));
            _cboDisplayMode.SelectedIndexChanged += delegate { UpdatePaperFieldsState(); };

            var modeFrame = new FieldFrame(_cboDisplayMode, 0);
            modeFrame.SetBounds(editX, y, editW, rowH);
            modeFrame.TabIndex = 3;
            _frames.Add(modeFrame);
            modeFrame.Visible = hasScreen;
            Body.Controls.Add(modeFrame);
            if (hasScreen)
                y += step;

            // 5. Đang dùng
            _chkActive.SetBounds(editX, y, editW, (int)(28 * s));
            _chkActive.CheckAlign = ContentAlignment.MiddleLeft;
            _chkActive.TextAlign = ContentAlignment.MiddleLeft;
            _chkActive.TabIndex = 4;
            Body.Controls.Add(_chkActive);
        }

        private void AddLabel(string text, int x, int y, int w, int h)
        {
            var lbl = new Label
            {
                Text = text,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                TabStop = false
            };
            lbl.SetBounds(x, y, w, h);
            Body.Controls.Add(lbl);
        }

        private void BindValues()
        {
            bool isDefault = KitchenStationConstants.IsDefaultStation(_station.Id);
            _txtName.Text = _station.Name ?? "";
            string prn = (_station.PrinterName ?? "").Trim();
            int selIdx = 0;
            if (prn.Length > 0)
            {
                for (int i = 1; i < _cboPrinter.Items.Count; i++)
                {
                    if (string.Equals(Convert.ToString(_cboPrinter.Items[i]), prn, StringComparison.OrdinalIgnoreCase))
                    {
                        selIdx = i;
                        break;
                    }
                }
            }
            _cboPrinter.SelectedIndex = selIdx;
            _numCopies.Value = Math.Max(1, Math.Min(5, _station.Copies));
            int modeIdx = (int)KdsRules.NormalizeDisplayMode((int)_station.DisplayMode);
            _cboDisplayMode.SelectedIndex = modeIdx >= 0 && modeIdx < _cboDisplayMode.Items.Count ? modeIdx : 0;
            _chkActive.Checked = isDefault ? true : _station.Active;
            _chkActive.Enabled = !isDefault;
            UpdatePaperFieldsState();
        }

        private KitchenDisplayMode SelectedDisplayMode()
        {
            return KdsRules.NormalizeDisplayMode(_cboDisplayMode.SelectedIndex);
        }

        private void UpdatePaperFieldsState()
        {
            bool usesPaper = KdsRules.UsesPaper(SelectedDisplayMode()) || !FeatureGate.Has(FeaturePart.Bep);
            _cboPrinter.Enabled = usesPaper;
            _numCopies.Enabled = usesPaper;
            if (_lblCopiesHint != null)
                _lblCopiesHint.Text = usesPaper ? "(1 – 5 liên)" : "(không bắt buộc)";
        }

        private void DoSave()
        {
            bool isDefault = KitchenStationConstants.IsDefaultStation(_station.Id);
            KitchenDisplayMode mode = SelectedDisplayMode();
            _station.Name = (_txtName.Text ?? "").Trim();
            _station.DisplayMode = mode;
            _station.PrinterName = _cboPrinter.SelectedIndex <= 0
                ? ""
                : (Convert.ToString(_cboPrinter.SelectedItem) ?? "").Trim();
            int copies = Convert.ToInt32(_numCopies.Value);
            _station.Copies = mode == KitchenDisplayMode.Screen && (copies < 1 || copies > 5) ? 1 : copies;
            _station.Active = isDefault ? true : _chkActive.Checked;

            if (IsMilkTeaLabelsUiEnabled && !ValidateLabelSettingsBeforeSave())
                return;

            string error;
            string savedId;
            try
            {
                savedId = _service.SaveStation(_station, out error);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được trạm chế biến: " + UserError.Text(ex));
                return;
            }

            if (error != null)
            {
                Msg.Warning(this, error);
                _txtName.Inner.Focus();
                _txtName.Inner.SelectAll();
                return;
            }

            // Lưu trạm xong thì gán lại Id và báo màn cha làm mới ngay, để nếu lưu cấu hình tem lỗi thì lần Lưu sau là cập nhật.
            _station.Id = savedId;
            SavedId = savedId;
            SetTitle("TRẠM CHẾ BIẾN - SỬA");
            RaiseSaved();

            if (IsMilkTeaLabelsUiEnabled && !SaveLabelSettings(savedId))
                return;

            DialogResult = DialogResult.OK;
            Close();
        }

        private static bool ContainsIgnoreCase(ComboBox.ObjectCollection items, string value, int startIndex)
        {
            for (int i = startIndex; i < items.Count; i++)
            {
                if (string.Equals(Convert.ToString(items[i]), value, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            for (int i = 0; i < _frames.Count; i++)
                _frames[i].ApplyTheme(t, Body.BackColor);
            ApplyLabelTheme(t);
        }
    }
}
