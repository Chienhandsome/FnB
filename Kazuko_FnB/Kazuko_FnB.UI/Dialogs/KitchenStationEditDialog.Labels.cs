using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần cài đặt nhóm "Tem ly" trên <see cref="KitchenStationEditDialog"/> (chỉ hiện trên bản Kivaro Trà Sữa):
    /// Cách ra (Ra phiếu / Ra tem / Cả hai), Khổ tem (50×30 / 40×30), Máy in tem, Hiện giá, nút "In thử tem".
    /// Lưu vào bảng TS_TRAM_TEM trong tệp phụ _TRASUA.FDB qua <see cref="MilkTeaLabelSettingService"/>.
    /// </summary>
    internal sealed partial class KitchenStationEditDialog
    {
        internal static bool? MilkTeaUiOverrideForTest { get; set; }
        internal ICupLabelPrinter LabelPrinterOverrideForTest { get; set; }
        internal Func<StationLabelSetting, string> SaveLabelOverrideForTest { get; set; }
        internal string LastLabelWarningForTest { get; private set; }

        private Panel _pnlLabelDivider;
        private Label _lblLabelSectionTitle;
        private Font _labelSectionFont;
        private ComboBox _cboLabelMode;
        private ComboBox _cboLabelSize;
        private ComboBox _cboLabelPrinter;
        private ThemedCheckBox _chkLabelShowPrice;
        private FlatButton _btnTestLabel;

        private static bool IsMilkTeaLabelsUiEnabled
        {
            get { return MilkTeaUiOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        internal bool HasLabelSectionForTest { get { return _cboLabelMode != null; } }
        internal ComboBox LabelModeComboForTest { get { return _cboLabelMode; } }
        internal ComboBox LabelSizeComboForTest { get { return _cboLabelSize; } }
        internal ComboBox LabelPrinterComboForTest { get { return _cboLabelPrinter; } }
        internal ThemedCheckBox LabelShowPriceCheckForTest { get { return _chkLabelShowPrice; } }
        internal FlatButton TestLabelButtonForTest { get { return _btnTestLabel; } }

        private void BuildLabelFields(IList<string> installedPrinters)
        {
            float s = Dpi;
            int leftPad = (int)(14 * s);
            int labelW = (int)(110 * s);
            int gap = (int)(8 * s);
            int editX = leftPad + labelW + gap;
            int editW = Math.Max((int)(240 * s), Body.ClientSize.Width - editX - leftPad);
            int rowH = (int)(30 * s);
            int step = (int)(38 * s);
            int y = (int)(206 * s);

            _pnlLabelDivider = new Panel
            {
                Bounds = new Rectangle(leftPad, y, Body.ClientSize.Width - leftPad * 2, 1)
            };
            Body.Controls.Add(_pnlLabelDivider);
            y += (int)(6 * s);

            _labelSectionFont = AppFonts.Bold(ThemeManager.BodyFontSize);
            _lblLabelSectionTitle = new Label
            {
                Text = "Tem ly",
                AutoSize = false,
                Font = _labelSectionFont,
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(leftPad, y, Body.ClientSize.Width - leftPad * 2, (int)(22 * s))
            };
            Body.Controls.Add(_lblLabelSectionTitle);
            Disposed += delegate
            {
                if (_labelSectionFont != null)
                {
                    _labelSectionFont.Dispose();
                    _labelSectionFont = null;
                }
            };
            y += (int)(26 * s);

            // Hàng 1: Cách ra + Khổ tem trên cùng một hàng để giữ hộp gọn, vừa 1366x768 không phải cuộn.
            AddLabel("Cách ra", leftPad, y, labelW, rowH);
            _cboLabelMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            _cboLabelMode.Items.Add(StationLabelSetting.OutputModeLabel(CupLabelOutputMode.TicketOnly));
            _cboLabelMode.Items.Add(StationLabelSetting.OutputModeLabel(CupLabelOutputMode.LabelOnly));
            _cboLabelMode.Items.Add(StationLabelSetting.OutputModeLabel(CupLabelOutputMode.Both));
            _cboLabelMode.SelectedIndexChanged += delegate { UpdateLabelFieldsState(); };

            int modeW = (int)(122 * s);
            var modeFrame = new FieldFrame(_cboLabelMode, 0);
            modeFrame.SetBounds(editX, y, modeW, rowH);
            modeFrame.TabIndex = 5;
            _frames.Add(modeFrame);
            Body.Controls.Add(modeFrame);

            int sizeLblX = modeFrame.Right + (int)(10 * s);
            int sizeLblW = (int)(54 * s);
            AddLabel("Khổ tem", sizeLblX, y, sizeLblW, rowH);

            _cboLabelSize = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            _cboLabelSize.Items.Add(StationLabelSetting.LabelSizeLabel(CupLabelSize.Size50x30));
            _cboLabelSize.Items.Add(StationLabelSetting.LabelSizeLabel(CupLabelSize.Size40x30));
            int sizeX = sizeLblX + sizeLblW + (int)(6 * s);
            int sizeW = Math.Max((int)(110 * s), editX + editW - sizeX);
            var sizeFrame = new FieldFrame(_cboLabelSize, 0);
            sizeFrame.SetBounds(sizeX, y, sizeW, rowH);
            sizeFrame.TabIndex = 6;
            _frames.Add(sizeFrame);
            Body.Controls.Add(sizeFrame);
            y += step;

            // Hàng 2: Máy in tem
            AddLabel("Máy in tem", leftPad, y, labelW, rowH);
            _cboLabelPrinter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            _cboLabelPrinter.Items.Add("");
            if (installedPrinters != null)
            {
                for (int i = 0; i < installedPrinters.Count; i++)
                {
                    string p = (installedPrinters[i] ?? "").Trim();
                    if (p.Length > 0 && !ContainsIgnoreCase(_cboLabelPrinter.Items, p, 1))
                        _cboLabelPrinter.Items.Add(p);
                }
            }
            var lpFrame = new FieldFrame(_cboLabelPrinter, 0);
            lpFrame.SetBounds(editX, y, editW, rowH);
            lpFrame.TabIndex = 7;
            _frames.Add(lpFrame);
            Body.Controls.Add(lpFrame);
            y += step;

            // Hàng 3: Hiện giá + nút In thử tem
            int testBtnW = (int)(124 * s);
            int chkW = Math.Max((int)(140 * s), editW - testBtnW - (int)(10 * s));
            _chkLabelShowPrice = new ThemedCheckBox
            {
                Text = "Hiện giá trên tem",
                AutoSize = false,
                CheckAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(editX, y, chkW, rowH),
                TabIndex = 8
            };
            Body.Controls.Add(_chkLabelShowPrice);

            _btnTestLabel = new FlatButton
            {
                Text = "In thử tem",
                Bounds = new Rectangle(editX + editW - testBtnW, y, testBtnW, rowH),
                Radius = (int)(6 * s),
                TabIndex = 9
            };
            _btnTestLabel.Click += delegate { DoTestPrintLabel(); };
            Body.Controls.Add(_btnTestLabel);
        }

        private void BindLabelValues()
        {
            if (_cboLabelMode == null)
                return;

            StationLabelSetting labelSetting = !string.IsNullOrWhiteSpace(_station.Id) && !string.IsNullOrWhiteSpace(_session.DatabasePath)
                ? new MilkTeaLabelSettingService(_session.DatabasePath, true).LoadForStation(_station.Id)
                : StationLabelSetting.CreateDefault(_station.Id);

            int modeIdx = (int)StationLabelSetting.NormalizeOutputMode((int)labelSetting.OutputMode);
            _cboLabelMode.SelectedIndex = modeIdx >= 0 && modeIdx < _cboLabelMode.Items.Count ? modeIdx : 0;

            int sizeIdx = (int)StationLabelSetting.NormalizeLabelSize((int)labelSetting.LabelSize);
            _cboLabelSize.SelectedIndex = sizeIdx >= 0 && sizeIdx < _cboLabelSize.Items.Count ? sizeIdx : 0;

            string prn = (labelSetting.LabelPrinterName ?? "").Trim();
            if (prn.Length > 0 && !ContainsIgnoreCase(_cboLabelPrinter.Items, prn, 1))
                _cboLabelPrinter.Items.Add(prn);
            int selIdx = 0;
            if (prn.Length > 0)
            {
                for (int i = 1; i < _cboLabelPrinter.Items.Count; i++)
                {
                    if (string.Equals(Convert.ToString(_cboLabelPrinter.Items[i]), prn, StringComparison.OrdinalIgnoreCase))
                    {
                        selIdx = i;
                        break;
                    }
                }
            }
            _cboLabelPrinter.SelectedIndex = selIdx;
            _chkLabelShowPrice.Checked = labelSetting.ShowPrice;
            UpdateLabelFieldsState();
        }

        private StationLabelSetting ReadLabelSettingFromUi(string stationId)
        {
            return new StationLabelSetting
            {
                StationId = (stationId ?? "").Trim(),
                OutputMode = StationLabelSetting.NormalizeOutputMode(_cboLabelMode != null ? _cboLabelMode.SelectedIndex : 0),
                LabelSize = StationLabelSetting.NormalizeLabelSize(_cboLabelSize != null ? _cboLabelSize.SelectedIndex : 0),
                LabelPrinterName = _cboLabelPrinter != null && _cboLabelPrinter.SelectedIndex > 0
                    ? (Convert.ToString(_cboLabelPrinter.SelectedItem) ?? "").Trim()
                    : "",
                ShowPrice = _chkLabelShowPrice == null || _chkLabelShowPrice.Checked
            };
        }

        private void UpdateLabelFieldsState()
        {
            if (_cboLabelMode == null)
                return;
            CupLabelOutputMode mode = StationLabelSetting.NormalizeOutputMode(_cboLabelMode.SelectedIndex);
            bool usesLabel = mode == CupLabelOutputMode.LabelOnly || mode == CupLabelOutputMode.Both;
            if (_cboLabelSize != null) _cboLabelSize.Enabled = usesLabel;
            if (_cboLabelPrinter != null) _cboLabelPrinter.Enabled = usesLabel;
            if (_chkLabelShowPrice != null) _chkLabelShowPrice.Enabled = usesLabel;
            if (_btnTestLabel != null)
            {
                _btnTestLabel.Enabled = usesLabel;
                ApplyTestLabelButtonTheme(ThemeManager.Current);
            }
        }

        private void DoTestPrintLabel()
        {
            StationLabelSetting current = ReadLabelSettingFromUi(_station.Id);
            string stationName = (_txtName.Text ?? "").Trim();
            if (stationName.Length == 0)
                stationName = _station.Name ?? "Trạm";

            string err;
            if (!KitchenPrintCoordinator.PrintTestCupLabel(stationName, current, out err, LabelPrinterOverrideForTest))
                Msg.Warning(this, err);
            else
                Msg.Info(this, "Đã gửi tem in thử tới máy in \"" + current.LabelPrinterName + "\".");
        }

        private bool ValidateLabelSettingsBeforeSave()
        {
            if (_cboLabelMode == null)
                return true;
            StationLabelSetting current = ReadLabelSettingFromUi(_station.Id);
            if (current.UsesLabel && string.IsNullOrWhiteSpace(current.LabelPrinterName))
            {
                LastLabelWarningForTest = MilkTeaLabelSettingService.MissingLabelPrinterMessage;
                Msg.Warning(this, MilkTeaLabelSettingService.MissingLabelPrinterMessage);
                if (_cboLabelPrinter != null)
                    _cboLabelPrinter.Focus();
                return false;
            }
            return true;
        }

        private bool SaveLabelSettings(string savedStationId)
        {
            if (_cboLabelMode == null || string.IsNullOrWhiteSpace(savedStationId))
                return true;
            try
            {
                StationLabelSetting toSave = ReadLabelSettingFromUi(savedStationId);
                string err;
                if (SaveLabelOverrideForTest != null)
                {
                    err = SaveLabelOverrideForTest(toSave);
                    if (!string.IsNullOrEmpty(err))
                    {
                        LastLabelWarningForTest = err;
                        Msg.Warning(this, err);
                        return false;
                    }
                    return true;
                }
                var svc = new MilkTeaLabelSettingService(_session.DatabasePath, true);
                if (!svc.Save(toSave, _station.Name, out err, _session))
                {
                    LastLabelWarningForTest = err;
                    Msg.Warning(this, err);
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastLabelWarningForTest = UserError.Text(ex);
                Msg.Error(this, "Không lưu được cấu hình tem ly: " + UserError.Text(ex));
                return false;
            }
        }

        private void ApplyLabelTheme(ThemeTokens t)
        {
            if (_pnlLabelDivider != null)
                _pnlLabelDivider.BackColor = t.Border;
            if (_lblLabelSectionTitle != null)
                _lblLabelSectionTitle.ForeColor = t.Primary;
            ApplyTestLabelButtonTheme(t);
        }

        private void ApplyTestLabelButtonTheme(ThemeTokens t)
        {
            if (_btnTestLabel == null)
                return;
            _btnTestLabel.SurfaceColor = Body.BackColor;
            _btnTestLabel.FillColor = _btnTestLabel.Enabled ? t.Surface : t.Background;
            _btnTestLabel.TextColor = _btnTestLabel.Enabled ? t.Text : t.TextMuted;
            _btnTestLabel.BorderColor = _btnTestLabel.Enabled ? Draw.StrongBorder(t) : t.Border;
            _btnTestLabel.Invalidate();
        }
    }
}
