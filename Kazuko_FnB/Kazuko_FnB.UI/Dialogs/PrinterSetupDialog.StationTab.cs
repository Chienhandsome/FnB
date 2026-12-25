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
    /// Tab 2 của <see cref="PrinterSetupDialog"/>: Phiếu chế biến — theo trạm.
    /// Dời nguyên danh sách và các thao tác Thêm / Sửa / Xóa / Lên / Xuống / In thử từ ConfigDialog.Stations.cs.
    /// Mọi thao tác ghi ngay vào file phụ &lt;CSDL&gt;_TRAM.FDB (lưu vết giữ nguyên chức năng "Trạm chế biến").
    /// </summary>
    internal sealed partial class PrinterSetupDialog
    {
        private const string StationIntroText =
            "Món thuộc nhóm hàng gán cho trạm nào thì phiếu làm món in ra máy in của trạm đó. Dùng chung cho mọi máy; các máy order phải có máy in cùng tên.";
        private const string StationScreenIntroText = " Trạm nhận bằng màn hình: mở trang KDS trên TV/máy tính bảng của bếp.";
        private const string StationAssignHintText =
            "Gán trạm cho nhóm hàng ở Danh mục nhóm mặt hàng ▸ Sửa nhóm.";
        private const string StationPrinterHintText =
            "Máy in lưu theo tên; các máy order phải có máy in cùng tên.";

        private readonly Label _lblStationIntro = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly DataGridView _stationsGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly FlowLayoutPanel _stationBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        private readonly Label _lblStationAssignHint = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            Tag = "muted",
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Label _lblStationPrinterHint = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            Tag = "muted",
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };

        private List<KitchenStation> _stationsData = new List<KitchenStation>();
        private FlatButton _btnStationAdd;
        private FlatButton _btnStationEdit;
        private FlatButton _btnStationDelete;
        private FlatButton _btnStationUp;
        private FlatButton _btnStationDown;
        private FlatButton _btnStationTest;
        private FlatButton _btnStationKds;

        private static bool IsMilkTeaLabelsUiEnabled
        {
            get { return KitchenStationEditDialog.MilkTeaUiOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        private void BuildStationTab(float s)
        {
            _tabStations.Padding = new Padding((int)(10 * s), (int)(8 * s), (int)(10 * s), (int)(8 * s));

            _lblStationIntro.Font = _bodyFont;
            _lblStationIntro.Height = (int)(58 * s);
            _lblStationIntro.Padding = new Padding(0, 0, 0, (int)(4 * s));
            _lblStationIntro.Text = StationIntroText + (FeatureGate.Has(FeaturePart.Bep) ? StationScreenIntroText : "");

            _lblStationAssignHint.Font = _smallFont;
            _lblStationAssignHint.Height = (int)(20 * s);
            _lblStationAssignHint.Text = StationAssignHintText;

            _lblStationPrinterHint.Font = _smallFont;
            _lblStationPrinterHint.Height = (int)(20 * s);
            _lblStationPrinterHint.Text = StationPrinterHintText;

            _stationBar.Height = (int)(44 * s);
            _stationBar.Padding = new Padding(0, (int)(6 * s), 0, (int)(4 * s));

            _btnStationAdd = MakeStationButton("Thêm", "primary", s, delegate { AddStation(); });
            _btnStationEdit = MakeStationButton("Sửa", null, s, delegate { EditSelectedStation(); });
            _btnStationDelete = MakeStationButton("Xóa", "danger", s, delegate { DeleteSelectedStation(); });
            _btnStationUp = MakeStationButton("Lên", null, s, delegate { MoveSelectedStation(-1); });
            _btnStationDown = MakeStationButton("Xuống", null, s, delegate { MoveSelectedStation(1); });
            _btnStationTest = MakeStationButton("In thử", null, s, delegate { TestPrintSelectedStation(); });
            _btnStationKds = MakeStationButton("Màn hình bếp…", null, s, delegate { OpenKdsScreenDialog(); });
            _btnStationKds.Visible = FeatureGate.Has(FeaturePart.Bep);

            _stationBar.Controls.AddRange(new Control[]
            {
                _btnStationAdd, _btnStationEdit, _btnStationDelete,
                _btnStationUp, _btnStationDown, _btnStationTest, _btnStationKds
            });

            _stationsGrid.ReadOnly = true;
            _stationsGrid.AllowUserToAddRows = false;
            _stationsGrid.AllowUserToDeleteRows = false;
            _stationsGrid.AllowUserToResizeRows = false;
            _stationsGrid.MultiSelect = false;
            _stationsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _stationsGrid.RowHeadersVisible = false;
            _stationsGrid.AutoGenerateColumns = false;
            _stationsGrid.Font = _bodyFont;
            _stationsGrid.RowTemplate.Height = Math.Max((int)(32 * s), 30);
            _stationsGrid.ColumnHeadersHeight = (int)(30 * s);
            _stationsGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _stationsGrid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _stationsGrid.SelectionChanged += delegate { UpdateStationButtons(); };
            _stationsGrid.CurrentCellChanged += delegate { UpdateStationButtons(); }; // chọn bằng code: SelectionChanged chạy trước khi CurrentRow đổi
            _stationsGrid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    EditSelectedStation();
            };

            _stationsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStationName",
                HeaderText = "Tên trạm",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _stationsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStationMode",
                HeaderText = "Nhận món",
                Width = (int)((IsMilkTeaLabelsUiEnabled ? 168 : 112) * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _stationsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStationPrinter",
                HeaderText = "Máy in",
                Width = (int)(160 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colCopies = new DataGridViewTextBoxColumn
            {
                Name = "colStationCopies",
                HeaderText = "Số liên",
                Width = (int)(58 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colCopies.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _stationsGrid.Columns.Add(colCopies);

            var colActive = new DataGridViewTextBoxColumn
            {
                Name = "colStationActive",
                HeaderText = "Đang dùng",
                Width = (int)(84 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colActive.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _stationsGrid.Columns.Add(colActive);

            // Thứ tự Dock: Fill ở chỉ số 0 (BringToFront); Bottom thêm từ gần lưới ra sát đáy; Top trên cùng.
            _tabStations.Controls.Add(_stationsGrid);
            _tabStations.Controls.Add(_stationBar);
            _tabStations.Controls.Add(_lblStationAssignHint);
            _tabStations.Controls.Add(_lblStationPrinterHint);
            _tabStations.Controls.Add(_lblStationIntro);
            _stationsGrid.BringToFront();
        }

        private FlatButton MakeStationButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)(64 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)(24 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Size = new Size(w, (int)(34 * s)),
                Margin = new Padding(0, 0, (int)(6 * s), 0),
                Radius = (int)(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private void ReloadStationsGrid(string selectId)
        {
            if (_stationsGrid == null || _stationsGrid.IsDisposed)
                return;
            if (string.IsNullOrWhiteSpace(_session.DatabasePath))
            {
                _stationsData = new List<KitchenStation>();
            }
            else
            {
                try
                {
                    _stationsData = new KitchenStationService(_session.DatabasePath).LoadStations();
                }
                catch (Exception ex)
                {
                    _stationsData = new List<KitchenStation>();
                    Msg.Error(this, "Không đọc được danh sách trạm chế biến: " + UserError.Text(ex));
                }
            }

            Dictionary<string, StationLabelSetting> labelMap = null;
            bool showMilkTeaLabels = IsMilkTeaLabelsUiEnabled;
            if (showMilkTeaLabels && !string.IsNullOrWhiteSpace(_session.DatabasePath))
            {
                try
                {
                    labelMap = new MilkTeaLabelSettingService(_session.DatabasePath, true).LoadAll();
                }
                catch
                {
                    labelMap = null;
                }
            }

            _stationsGrid.Rows.Clear();
            int targetRow = -1;
            for (int i = 0; i < _stationsData.Count; i++)
            {
                KitchenStation st = _stationsData[i];
                bool hasScreen = FeatureGate.Has(FeaturePart.Bep);
                KitchenDisplayMode shownMode = hasScreen ? st.DisplayMode : KitchenDisplayMode.Paper;
                bool usesPaper = KdsRules.UsesPaper(shownMode);
                StationLabelSetting lblCfg = null;
                if (labelMap != null && !string.IsNullOrEmpty(st.Id))
                    labelMap.TryGetValue(st.Id, out lblCfg);

                string modeText = KdsRules.StationModeLabel(shownMode);
                if (showMilkTeaLabels)
                {
                    CupLabelOutputMode outMode = lblCfg != null ? lblCfg.OutputMode : CupLabelOutputMode.TicketOnly;
                    modeText = modeText + " · " + StationLabelSetting.OutputModeLabel(outMode);
                }

                string printerText = !usesPaper
                    ? "—"
                    : (string.IsNullOrWhiteSpace(st.PrinterName)
                        && (KitchenStationConstants.IsDefaultStation(st.Id) || (!hasScreen && KdsRules.UsesScreen(st.DisplayMode)))
                        ? KitchenStationConstants.WindowsDefaultPrinterLabel
                        : st.PrinterName);
                if (showMilkTeaLabels && lblCfg != null && lblCfg.OutputMode == CupLabelOutputMode.LabelOnly
                    && !string.IsNullOrWhiteSpace(lblCfg.LabelPrinterName) && string.IsNullOrWhiteSpace(st.PrinterName))
                {
                    printerText = "Tem: " + lblCfg.LabelPrinterName;
                }

                int idx = _stationsGrid.Rows.Add(
                    st.Name,
                    modeText,
                    printerText,
                    usesPaper ? st.Copies.ToString() : "—",
                    st.Active ? "Có" : "Ngừng");
                _stationsGrid.Rows[idx].Tag = st;
                if (!st.Active)
                    _stationsGrid.Rows[idx].DefaultCellStyle.ForeColor = ThemeManager.Current.TextMuted;
                if (!string.IsNullOrEmpty(selectId) && string.Equals(st.Id, selectId, StringComparison.Ordinal))
                    targetRow = idx;
            }

            if (targetRow >= 0)
                SelectStationRow(targetRow);
            else if (_stationsGrid.Rows.Count > 0)
                SelectStationRow(0);
            UpdateStationButtons();
        }

        private void SelectStationRow(int index)
        {
            if (_stationsGrid == null || index < 0 || index >= _stationsGrid.Rows.Count)
                return;
            _stationsGrid.ClearSelection();
            _stationsGrid.Rows[index].Selected = true;
            _stationsGrid.CurrentCell = _stationsGrid.Rows[index].Cells[0];
        }

        private KitchenStation CurrentStation()
        {
            if (_stationsGrid == null || _stationsGrid.CurrentRow == null)
                return null;
            return _stationsGrid.CurrentRow.Tag as KitchenStation;
        }

        private void UpdateStationButtons()
        {
            int count = _stationsGrid != null ? _stationsGrid.Rows.Count : 0;
            int idx = _stationsGrid != null && _stationsGrid.CurrentRow != null ? _stationsGrid.CurrentRow.Index : -1;
            bool has = idx >= 0 && idx < count;
            KitchenStation current = CurrentStation();
            bool isDefault = current != null && KitchenStationConstants.IsDefaultStation(current.Id);
            bool canTestPrint = has && (current == null || KdsRules.UsesPaper(current.DisplayMode) || !FeatureGate.Has(FeaturePart.Bep));
            if (_btnStationEdit != null) _btnStationEdit.Enabled = has;
            if (_btnStationDelete != null) _btnStationDelete.Enabled = has && !isDefault;
            if (_btnStationUp != null) _btnStationUp.Enabled = has && idx > 0;
            if (_btnStationDown != null) _btnStationDown.Enabled = has && idx < count - 1;
            if (_btnStationTest != null) _btnStationTest.Enabled = canTestPrint;
        }

        private void AddStation()
        {
            using (var dlg = new KitchenStationEditDialog(_session, null))
            {
                ScaleChild(dlg);
                dlg.Saved += delegate { ReloadStationsGrid(dlg.SavedId); };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    ReloadStationsGrid(dlg.SavedId);
            }
        }

        private void EditSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            using (var dlg = new KitchenStationEditDialog(_session, st))
            {
                ScaleChild(dlg);
                dlg.Saved += delegate { ReloadStationsGrid(dlg.SavedId); };
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    ReloadStationsGrid(dlg.SavedId);
            }
        }

        private void DeleteSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null || KitchenStationConstants.IsDefaultStation(st.Id))
                return;
            if (!Msg.Confirm(this, "Bạn có chắc chắn muốn xóa trạm \"" + st.Name + "\" không?"))
                return;
            string err;
            try
            {
                err = new KitchenStationService(_session.DatabasePath).DeleteStation(st.Id);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không xóa được trạm chế biến: " + UserError.Text(ex));
                return;
            }
            if (err != null)
            {
                Msg.Warning(this, err);
                return;
            }
            if (IsMilkTeaLabelsUiEnabled)
            {
                try { new MilkTeaLabelSettingService(_session.DatabasePath, true).DeleteForStation(st.Id, _session); }
                catch { }
            }
            ReloadStationsGrid(null);
        }

        private void MoveSelectedStation(int delta)
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            try
            {
                if (new KitchenStationService(_session.DatabasePath).MoveStation(st.Id, delta))
                    ReloadStationsGrid(st.Id);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đổi được thứ tự trạm: " + UserError.Text(ex));
            }
        }

        private void TestPrintSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            string usedPrinter;
            string err;
            if (!KitchenPrintCoordinator.PrintTestStation(this, _session.DatabasePath, _session, st, out usedPrinter, out err))
                Msg.Warning(this, err);
            else
                Msg.Info(this, "Đã gửi phiếu in thử tới máy in \"" + usedPrinter + "\".");
        }

        private void OpenKdsScreenDialog()
        {
            using (var dlg = new KdsScreenDialog(_session))
            {
                ScaleChild(dlg);
                dlg.ShowDialog(this);
            }
        }

        private void ApplyStationTabTheme(ThemeTokens t)
        {
            _tabStations.BackColor = t.Background;
            _tabStations.ForeColor = t.Text;
            _lblStationIntro.ForeColor = t.Text;
            _lblStationAssignHint.ForeColor = t.TextMuted;
            _lblStationPrinterHint.ForeColor = t.TextMuted;
            _stationBar.BackColor = t.Background;
            foreach (Control c in _stationBar.Controls)
            {
                var fb = c as FlatButton;
                if (fb != null)
                {
                    fb.SurfaceColor = _stationBar.BackColor;
                    fb.Invalidate();
                }
            }
            ThemeApplier.ApplyGrid(_stationsGrid, t);
            for (int i = 0; i < _stationsGrid.Rows.Count; i++)
            {
                var st = _stationsGrid.Rows[i].Tag as KitchenStation;
                _stationsGrid.Rows[i].DefaultCellStyle.ForeColor = (st != null && !st.Active) ? t.TextMuted : Color.Empty;
            }
        }
    }
}
