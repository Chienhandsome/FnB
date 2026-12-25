using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần hiển thị chế độ gửi KDS và tem ly của <see cref="KitchenPrintDialog"/>:
    /// cột "Gửi tới" (Máy in / Màn hình / Cả hai / Ra tem), nạp kế hoạch tem một lần mỗi lần vẽ qua <see cref="CupLabelBuilder"/>,
    /// trạm chỉ ra tem mà mọi món đều ra tem thì hiện "Ra tem: &lt;tên máy in tem&gt;", "Sẵn sàng" và không tô đỏ.
    /// </summary>
    internal sealed partial class KitchenPrintDialog
    {
        private CupLabelPlan _currentLabelPlan;

        internal static bool? MilkTeaLabelsUiOverrideForTest { get; set; }

        private static bool IsMilkTeaLabelsUiEnabled
        {
            get { return MilkTeaLabelsUiOverrideForTest ?? MilkTeaService.IsMilkTeaEdition; }
        }

        private void LoadLabelPlanForCurrentPlan()
        {
            _currentLabelPlan = null;
            if (!IsMilkTeaLabelsUiEnabled || _currentPlan == null || !_currentPlan.Ok
                || _session == null || string.IsNullOrWhiteSpace(_session.DatabasePath))
                return;

            Dictionary<string, StationLabelSetting> settings = new MilkTeaLabelSettingService(_session.DatabasePath, true).LoadAll();
            bool anyUsesLabel = false;
            foreach (StationLabelSetting st in settings.Values)
            {
                if (st != null && st.UsesLabel)
                {
                    anyUsesLabel = true;
                    break;
                }
            }
            if (!anyUsesLabel)
                return;

            MilkTeaCatalogSnapshot catalog = new MilkTeaService(_session.DatabasePath, true).LoadCatalog(forSale: false);
            _currentLabelPlan = CupLabelBuilder.Build(_currentPlan, catalog, settings, ServerClock.Now);
        }

        private CupLabelBatchPlan FindLabelBatch(KitchenPrintBatch batch)
        {
            if (_currentLabelPlan == null || batch == null || string.IsNullOrWhiteSpace(batch.StationId))
                return null;
            CupLabelBatchPlan found;
            return _currentLabelPlan.ByStationId.TryGetValue(batch.StationId.Trim(), out found) ? found : null;
        }

        private bool IsAllItemsLabelOnly(KitchenPrintBatch batch, out string labelPrinterName)
        {
            labelPrinterName = "";
            CupLabelBatchPlan bp = FindLabelBatch(batch);
            if (bp == null || bp.Setting == null || !bp.Setting.UsesLabel)
                return false;
            if (bp.Labels.Count == 0 || bp.PaperItems.Count > 0)
                return false;
            labelPrinterName = string.IsNullOrWhiteSpace(bp.Setting.LabelPrinterName)
                ? "(chưa chọn)"
                : bp.Setting.LabelPrinterName.Trim();
            return true;
        }

        private void AddSendTargetColumn(float s)
        {
            _stationGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colTarget",
                HeaderText = "Gửi tới",
                Width = (int)(78 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private int AddStationBatchRow(KitchenPrintBatch batch, ThemeTokens t)
        {
            string labelPrinter;
            bool allLabelOnly = IsAllItemsLabelOnly(batch, out labelPrinter);
            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            bool usesScreen = KdsRules.UsesScreen(batch.DisplayMode);

            string targetText;
            string printerText;
            string copiesText;
            string statusText;

            if (allLabelOnly)
            {
                targetText = usesScreen ? "Tem + MH" : "Ra tem";
                printerText = "Ra tem: " + labelPrinter;
                copiesText = "—";
                statusText = "Sẵn sàng";
            }
            else
            {
                targetText = KdsRules.SendTargetLabel(batch.DisplayMode);
                printerText = usesPaper
                    ? (string.IsNullOrWhiteSpace(batch.PrinterName) ? "(chưa chọn)" : batch.PrinterName)
                    : "—";
                copiesText = usesPaper ? batch.Copies.ToString() : "—";
                statusText = usesPaper && batch.PrinterMissing ? "Thiếu máy in" : "Sẵn sàng";
            }

            int rowIdx = _stationGrid.Rows.Add(
                batch.Caption,
                targetText,
                printerText,
                copiesText,
                batch.Items.Count.ToString(),
                statusText);
            _stationGrid.Rows[rowIdx].Tag = batch;
            StyleStationRow(_stationGrid.Rows[rowIdx], batch, t);
            return rowIdx;
        }

        private Label CreateBatchHeaderLabel(float s, KitchenPrintBatch batch, ThemeTokens t)
        {
            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            bool usesScreen = KdsRules.UsesScreen(batch.DisplayMode);
            string printerText = string.IsNullOrWhiteSpace(batch.PrinterName) ? "(chưa chọn)" : batch.PrinterName;

            string text;
            Color foreColor;
            string labelPrinter;
            if (IsAllItemsLabelOnly(batch, out labelPrinter))
            {
                text = "Ra tem: " + labelPrinter + (usesScreen ? "  •  + Màn hình bếp" : "");
                foreColor = t.Primary;
            }
            else if (!usesPaper && usesScreen)
            {
                text = "Gửi tới: Màn hình bếp (KDS)";
                foreColor = t.Primary;
            }
            else if (batch.PrinterMissing)
            {
                string baseErr = batch.ErrorMessage ?? ("Thiếu máy in: " + printerText);
                text = usesScreen ? (baseErr + "  •  Vẫn gửi lên màn hình") : baseErr;
                foreColor = t.Danger;
            }
            else
            {
                text = "Máy in: " + printerText + "  •  " + batch.Copies + " liên"
                    + (usesScreen ? "  •  + Màn hình bếp" : "");
                foreColor = t.Primary;
            }

            return new Label
            {
                Dock = DockStyle.Top,
                Height = (int)(26 * s),
                Font = _boldFont,
                ForeColor = foreColor,
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
        }

        private bool HasSendableBatch(IList<KitchenPrintBatch> batches)
        {
            if (batches == null)
                return false;
            for (int i = 0; i < batches.Count; i++)
            {
                KitchenPrintBatch b = batches[i];
                if (b == null)
                    continue;
                CupLabelBatchPlan bp = FindLabelBatch(b);
                bool hasLabels = bp != null && bp.Setting != null && bp.Setting.UsesLabel && bp.Labels.Count > 0;
                if (!b.PrinterMissing || KdsRules.UsesScreen(b.DisplayMode) || hasLabels)
                    return true;
            }
            return false;
        }

        private bool ShouldWarnStationRow(KitchenPrintBatch batch)
        {
            string ignored;
            if (IsAllItemsLabelOnly(batch, out ignored))
                return false;
            return batch != null && batch.PrinterMissing && KdsRules.UsesPaper(batch.DisplayMode);
        }
    }
}
