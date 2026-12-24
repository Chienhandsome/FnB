using System;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.CustomerDisplay;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Nút "Màn hình phụ…" cạnh "Cấu hình máy in…" và cập nhật lại màn hình phụ ngay sau khi Ghi cấu hình.
    /// </summary>
    internal sealed partial class ConfigDialog
    {
        private FlatButton _btnCustomerDisplay;

        private void AttachCustomerDisplayButton(Panel row, int full, float s)
        {
            if (row == null || _btnPrinterSetup == null || !FeatureGate.Has(FeaturePart.ManPhu))
                return;

            int gap = (int)(8 * s);
            int w = Math.Max((int)(136 * s), TextRenderer.MeasureText("Màn hình phụ…", Font).Width + (int)(26 * s));
            _btnCustomerDisplay = new FlatButton
            {
                Text = "Màn hình phụ…",
                Left = _btnPrinterSetup.Right + gap,
                Top = _btnPrinterSetup.Top,
                Width = w,
                Height = _btnPrinterSetup.Height,
                Radius = _btnPrinterSetup.Radius
            };
            _btnCustomerDisplay.Click += delegate
            {
                using (var dlg = new CustomerDisplayDialog(_session))
                {
                    ScaleSubDialog(dlg);
                    dlg.ShowDialog(this);
                }
            };
            row.Controls.Add(_btnCustomerDisplay);

            // Dịch nhãn mô tả sang phải nút Màn hình phụ để không bị đè lên nhau.
            int labelLeft = _btnCustomerDisplay.Right + (int)(10 * s);
            foreach (Control c in row.Controls)
            {
                var lbl = c as Label;
                if (lbl != null)
                {
                    lbl.Left = labelLeft;
                    lbl.Width = Math.Max(0, full - labelLeft - (int)(4 * s));
                }
            }
        }

        private void NotifyCustomerDisplayConfigSaved()
        {
            try
            {
                CustomerDisplayScreenManager.Instance.RefreshFromConfig(_session);
            }
            catch
            {
            }
        }
    }
}
