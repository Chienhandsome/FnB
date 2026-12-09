using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Phần hiển thị chế độ gửi KDS của <see cref="KitchenPrintDialog"/> (docs/specs/kds/giao-dien.md §1):
    /// cột "Gửi tới" (Máy in / Màn hình / Cả hai), định dạng dòng trạm Màn hình không cảnh báo thiếu máy in,
    /// và cho phép bấm gửi khi có trạm nhận bằng màn hình kể cả khi trạm In + Màn hình thiếu máy in.
    /// </summary>
    internal sealed partial class KitchenPrintDialog
    {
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
            bool usesPaper = KdsRules.UsesPaper(batch.DisplayMode);
            string targetText = KdsRules.SendTargetLabel(batch.DisplayMode);
            string printerText = usesPaper
                ? (string.IsNullOrWhiteSpace(batch.PrinterName) ? "(chưa chọn)" : batch.PrinterName)
                : "—";
            string copiesText = usesPaper ? batch.Copies.ToString() : "—";
            string statusText = usesPaper && batch.PrinterMissing ? "Thiếu máy in" : "Sẵn sàng";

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
            if (!usesPaper && usesScreen)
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

        private static bool HasSendableBatch(IList<KitchenPrintBatch> batches)
        {
            if (batches == null)
                return false;
            for (int i = 0; i < batches.Count; i++)
            {
                KitchenPrintBatch b = batches[i];
                if (b != null && (!b.PrinterMissing || KdsRules.UsesScreen(b.DisplayMode)))
                    return true;
            }
            return false;
        }

        private static bool ShouldWarnStationRow(KitchenPrintBatch batch)
        {
            return batch != null && batch.PrinterMissing && KdsRules.UsesPaper(batch.DisplayMode);
        }
    }
}
