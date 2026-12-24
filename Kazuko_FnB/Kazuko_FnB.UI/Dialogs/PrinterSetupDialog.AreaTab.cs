using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Tab 1 của <see cref="PrinterSetupDialog"/>: Hóa đơn khách — theo khu vực.
    /// Lưu cục bộ trên máy này (<see cref="IKitchenPrinterStore"/>, khóa <see cref="KitchenPrintRules.AreaInvoicePrinterKey"/>).
    /// Ghi ngay mỗi khi đổi máy in của một dòng (Q3a).
    /// </summary>
    internal sealed partial class PrinterSetupDialog
    {
        private const string AreaIntroText =
            "Bàn thuộc khu vực nào thì hóa đơn tính tiền in ra máy in đó. Chỉ áp dụng cho máy tính này; để trống thì dùng máy in mặc định của Windows.";
        private const string AreaDisabledWarningText =
            "Lưu ý: cấu hình \"In hóa đơn theo khu vực\" đang tắt nên hóa đơn dùng máy in mặc định; bật cấu hình này để áp dụng bảng dưới.";

        private readonly Label _lblAreaIntro = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly Panel _pnlAreaWarningOuter = new Panel { Dock = DockStyle.Top };
        private readonly Panel _pnlAreaWarning = new Panel { Dock = DockStyle.Fill };
        private readonly Label _lblAreaWarning = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        private readonly FlatButton _btnOpenConfig = new FlatButton { Text = "Mở cấu hình", Dock = DockStyle.Right };
        private readonly Label _lblNoPrinter = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            Text = "Chưa tìm thấy máy in nào được cài trên máy này.",
            TextAlign = ContentAlignment.MiddleLeft,
            Visible = false
        };
        private readonly DataGridView _areaGrid = new DataGridView { Dock = DockStyle.Fill };
        private bool _loadingAreas;

        private void BuildAreaTab(float s)
        {
            _tabArea.Padding = new Padding((int)(10 * s), (int)(8 * s), (int)(10 * s), (int)(8 * s));

            _lblAreaIntro.Font = _bodyFont;
            _lblAreaIntro.Height = (int)(44 * s);
            _lblAreaIntro.Padding = new Padding(0, 0, 0, (int)(4 * s));
            _lblAreaIntro.Text = AreaIntroText;

            _pnlAreaWarningOuter.Height = (int)(52 * s);
            _pnlAreaWarningOuter.Padding = new Padding(0, 0, 0, (int)(6 * s));
            _pnlAreaWarning.Padding = new Padding((int)(8 * s), (int)(5 * s), (int)(8 * s), (int)(5 * s));

            _lblAreaWarning.Font = _smallFont;
            _lblAreaWarning.Text = AreaDisabledWarningText;
            _lblAreaWarning.Padding = new Padding(0, 0, (int)(8 * s), 0);

            int btnW = Math.Max((int)(112 * s), TextRenderer.MeasureText(_btnOpenConfig.Text, _bodyFont).Width + (int)(26 * s));
            _btnOpenConfig.Width = btnW;
            _btnOpenConfig.Radius = (int)(6 * s);
            _btnOpenConfig.Click += delegate { OpenInvoicePrintConfig(); };

            _pnlAreaWarning.Controls.Add(_lblAreaWarning);
            _pnlAreaWarning.Controls.Add(_btnOpenConfig);
            _lblAreaWarning.BringToFront();
            _pnlAreaWarningOuter.Controls.Add(_pnlAreaWarning);

            _lblNoPrinter.Font = _smallFont;
            _lblNoPrinter.Height = (int)(22 * s);

            _areaGrid.AllowUserToAddRows = false;
            _areaGrid.AllowUserToDeleteRows = false;
            _areaGrid.AllowUserToResizeRows = false;
            _areaGrid.RowHeadersVisible = false;
            _areaGrid.AutoGenerateColumns = false;
            _areaGrid.EditMode = DataGridViewEditMode.EditOnEnter;
            _areaGrid.Font = _bodyFont;
            _areaGrid.RowTemplate.Height = Math.Max((int)(34 * s), 32);
            _areaGrid.ColumnHeadersHeight = (int)(32 * s);
            _areaGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _areaGrid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _areaGrid.CurrentCellDirtyStateChanged += OnAreaGridCurrentCellDirtyStateChanged;
            _areaGrid.CellValueChanged += OnAreaGridCellValueChanged;

            _areaGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colArea",
                HeaderText = "Khu vực",
                ReadOnly = true,
                Width = (int)(260 * s),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _areaGrid.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "colPrinter",
                HeaderText = "Máy in hóa đơn",
                FlatStyle = FlatStyle.Flat,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });

            // Thứ tự Dock: Fill trước rồi BringToFront; Top thêm từ dưới lên trên (thêm sau cùng nằm trên cùng).
            _tabArea.Controls.Add(_areaGrid);
            _tabArea.Controls.Add(_lblNoPrinter);
            _tabArea.Controls.Add(_pnlAreaWarningOuter);
            _tabArea.Controls.Add(_lblAreaIntro);
            _areaGrid.BringToFront();
        }

        private void LoadAreaRows()
        {
            _loadingAreas = true;
            try
            {
                var printerCol = (DataGridViewComboBoxColumn)_areaGrid.Columns["colPrinter"];
                printerCol.Items.Clear();
                printerCol.Items.Add(""); // trống = máy in mặc định của Windows
                List<string> installed = _store.GetInstalledPrinters();
                for (int i = 0; i < installed.Count; i++)
                    printerCol.Items.Add(installed[i]);

                _areaGrid.Rows.Clear();
                for (int i = 0; i < _areas.Count; i++)
                {
                    string saved = _store.GetConfiguredPrinter(KitchenPrintRules.AreaInvoicePrinterKey(_areas[i].Id)) ?? "";
                    int idx = _areaGrid.Rows.Add(_areas[i].Name ?? "", "");
                    _areaGrid.Rows[idx].Cells["colPrinter"].Value = printerCol.Items.Contains(saved) ? saved : "";
                }

                _lblNoPrinter.Visible = installed.Count == 0;
                UpdateAreaWarningBanner();
            }
            finally
            {
                _loadingAreas = false;
            }
        }

        private void UpdateAreaWarningBanner()
        {
            _pnlAreaWarningOuter.Visible = SystemConfig.InHoaDonTheoKhuVuc == 0;
        }

        private void OnAreaGridCurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (!_loadingAreas && _areaGrid.IsCurrentCellDirty)
                _areaGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void OnAreaGridCellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_loadingAreas || e.RowIndex < 0 || e.RowIndex >= _areas.Count)
                return;
            DataGridViewColumn col = _areaGrid.Columns["colPrinter"];
            if (col == null || e.ColumnIndex != col.Index)
                return;
            SaveAreaPrinterRow(e.RowIndex);
        }

        private void SaveAreaPrinterRow(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _areaGrid.Rows.Count || rowIndex >= _areas.Count)
                return;
            string val = (Convert.ToString(_areaGrid.Rows[rowIndex].Cells["colPrinter"].Value) ?? "").Trim();
            try
            {
                _store.SetConfiguredPrinter(KitchenPrintRules.AreaInvoicePrinterKey(_areas[rowIndex].Id), val);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được máy in cho khu vực \"" + (_areas[rowIndex].Name ?? "") + "\": " + UserError.Text(ex));
            }
        }

        private void OpenInvoicePrintConfig()
        {
            if (Owner is ConfigDialog)
            {
                Close();
                return;
            }
            using (var dlg = new ConfigDialog(_session))
            {
                dlg.SelectGroupByName(ConfigViewModel.InvoicePrintGroupName);
                if (IsTouchScaled)
                    dlg.UseTouchLayout();
                dlg.ShowDialog(this);
            }
            UpdateAreaWarningBanner();
        }

        private void ApplyAreaTabTheme(ThemeTokens t)
        {
            _tabArea.BackColor = t.Background;
            _tabArea.ForeColor = t.Text;
            _lblAreaIntro.ForeColor = t.Text;
            _pnlAreaWarningOuter.BackColor = t.Background;
            _pnlAreaWarning.BackColor = Draw.Mix(t.Surface, t.Warning, 0.16f);
            _lblAreaWarning.ForeColor = t.Text;
            _btnOpenConfig.SurfaceColor = _pnlAreaWarning.BackColor;
            _btnOpenConfig.Invalidate();
            _lblNoPrinter.ForeColor = t.TextMuted;
            ThemeApplier.ApplyGrid(_areaGrid, t);
        }
    }
}
