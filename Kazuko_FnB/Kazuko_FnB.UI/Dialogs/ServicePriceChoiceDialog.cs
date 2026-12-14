using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp chọn mức giá khi khu vực đặt DGIAMATHANGID = '0' (HIENTHILUACHON) và bật giá 2/3/4 (spec fb1412-giao-dien G1).
    /// Nút xếp lưới 1–3 cột căn giữa hai chiều, tự co kích thước hộp, phím 1..n chọn nhanh, Esc đóng.
    /// </summary>
    internal sealed class ServicePriceChoiceDialog : ThemedDialog, IScreenPreview
    {
        private const int Gap96 = 12;
        private const int PadX96 = 18;
        private const int PadY96 = 18;
        private const int MinBtnW96 = 148;
        private const int MaxBtnW96 = 220;
        private const int BtnH96 = 68;
        private const int MinBodyW96 = 280;

        private readonly List<PriceChoiceButton> _choiceButtons = new List<PriceChoiceButton>();
        private int _cols = 1;
        private int _btnW96 = MinBtnW96;
        private int _defaultIndex;

        public decimal SelectedPrice { get; private set; }
        internal IList<PriceChoiceButton> ChoiceButtonsForTest { get { return _choiceButtons; } }

        public ServicePriceChoiceDialog(ServiceMenuItem item)
            : this(item, null)
        {
        }

        public ServicePriceChoiceDialog(ServiceMenuItem item, decimal? defaultPrice)
            : this(
                item != null ? item.Name : "",
                ServiceOrderItemRules.BuildPriceChoices(item),
                ResolveDefaultIndex(ServiceOrderItemRules.BuildPriceChoices(item), defaultPrice))
        {
        }

        internal ServicePriceChoiceDialog(string itemName, IList<ServicePriceOption> choices, int defaultIndex)
            : base(BuildDialogTitle(itemName), BuildShortcutHint(choices != null ? choices.Count : 0), 360, 220)
        {
            CancelButton = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            Body.Padding = Padding.Empty;
            Body.Resize += delegate { LayoutChoiceButtons(); };
            RebuildChoices(choices, defaultIndex);
        }

        internal static ServicePriceChoiceDialog CreateForPreview(int count = 3)
        {
            return new ServicePriceChoiceDialog("Trà sữa trân châu đường đen", BuildPreviewChoices(count), 0);
        }

        public void Preview(string option)
        {
            if (string.IsNullOrEmpty(option))
                return;
            if (option.StartsWith("count=", StringComparison.OrdinalIgnoreCase))
            {
                int n;
                if (int.TryParse(option.Substring(6), out n) && n >= 1 && n <= 9)
                {
                    RebuildChoices(BuildPreviewChoices(n), 0);
                    SubtitleText = BuildShortcutHint(n);
                    ApplyDialogTheme();
                }
            }
        }

        internal static int CalcGridColumns(int count)
        {
            if (count <= 1)
                return 1;
            if (count <= 3)
                return count;
            if (count == 4)
                return 2;
            return 3;
        }

        private static string BuildDialogTitle(string itemName)
        {
            string trimmed = (itemName ?? "").Trim();
            return trimmed.Length > 0 ? "CHỌN LOẠI GIÁ — " + trimmed : "CHỌN LOẠI GIÁ";
        }

        private static string BuildShortcutHint(int count)
        {
            int maxKey = Math.Min(9, count);
            if (maxKey <= 0)
                return "(Esc đóng)";
            if (maxKey == 1)
                return "(Phím 1 chọn nhanh, Esc đóng)";
            return "(Phím 1–" + maxKey + " chọn nhanh, Esc đóng)";
        }

        private static int ResolveDefaultIndex(IList<ServicePriceOption> choices, decimal? defaultPrice)
        {
            if (choices == null || choices.Count == 0)
                return -1;
            if (defaultPrice.HasValue)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    if (choices[i] != null && choices[i].Price == defaultPrice.Value)
                        return i;
                }
            }
            return 0;
        }

        private static List<ServicePriceOption> BuildPreviewChoices(int count)
        {
            var sample = new[]
            {
                new ServicePriceOption { Label = "Giá chung", Price = 35000m },
                new ServicePriceOption { Label = "Giá mang về", Price = 32000m },
                new ServicePriceOption { Label = "Giá phòng VIP", Price = 45000m },
                new ServicePriceOption { Label = "Giá giao hàng", Price = 42000m },
                new ServicePriceOption { Label = "Giá sỉ đại lý", Price = 29000m }
            };
            var list = new List<ServicePriceOption>();
            for (int i = 0; i < count; i++)
            {
                if (i < sample.Length)
                    list.Add(sample[i]);
                else
                    list.Add(new ServicePriceOption { Label = "Giá " + (i + 1), Price = 30000m + i * 5000m });
            }
            return list;
        }

        private void RebuildChoices(IList<ServicePriceOption> choices, int defaultIndex)
        {
            for (int i = 0; i < _choiceButtons.Count; i++)
            {
                Body.Controls.Remove(_choiceButtons[i]);
                _choiceButtons[i].Dispose();
            }
            _choiceButtons.Clear();

            int count = choices != null ? choices.Count : 0;
            _defaultIndex = count > 0 ? Math.Max(0, Math.Min(defaultIndex, count - 1)) : -1;
            _cols = CalcGridColumns(count);

            int maxPrefW96 = MinBtnW96;
            for (int i = 0; i < count; i++)
            {
                ServicePriceOption opt = choices[i];
                if (opt == null)
                    continue;
                string label = string.IsNullOrWhiteSpace(opt.Label) ? "Giá " + (i + 1) : opt.Label.Trim();
                string priceText = NumberInput.FormatForDisplay(opt.Price, 2, true);
                decimal capturedPrice = opt.Price;
                var btn = new PriceChoiceButton
                {
                    PriceLabel = label,
                    PriceText = priceText,
                    PriceValue = capturedPrice,
                    Text = label + " — " + priceText,
                    ShortcutNumber = i < 9 ? i + 1 : 0,
                    IsDefaultChoice = i == _defaultIndex
                };
                btn.Click += delegate
                {
                    SelectedPrice = capturedPrice;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                int prefW = btn.MeasurePreferredWidth96(Dpi);
                if (prefW > maxPrefW96)
                    maxPrefW96 = prefW;
                _choiceButtons.Add(btn);
                Body.Controls.Add(btn);
            }

            _btnW96 = Math.Min(MaxBtnW96, Math.Max(MinBtnW96, maxPrefW96));
            int n = _choiceButtons.Count;
            int rows = Math.Max(1, (n + _cols - 1) / _cols);
            int gridW96 = _cols * _btnW96 + Math.Max(0, _cols - 1) * Gap96;
            int gridH96 = rows * BtnH96 + Math.Max(0, rows - 1) * Gap96;
            int bodyW96 = Math.Max(MinBodyW96, gridW96 + PadX96 * 2);
            int bodyH96 = gridH96 + PadY96 * 2;
            FitBody(bodyW96, bodyH96);
            LayoutChoiceButtons();
        }

        private void LayoutChoiceButtons()
        {
            int n = _choiceButtons.Count;
            if (n == 0)
                return;

            float s = Dpi;
            int gap = (int)Math.Round(Gap96 * s);
            int padX = (int)Math.Round(PadX96 * s);
            int btnH = Math.Max((int)Math.Round(44 * s), (int)Math.Round(BtnH96 * s));
            int availW = Math.Max(1, Body.ClientSize.Width);
            int availH = Math.Max(1, Body.ClientSize.Height);

            int maxBtnW = Math.Max(60, (availW - padX * 2 - Math.Max(0, _cols - 1) * gap) / _cols);
            int btnW = Math.Min((int)Math.Round(_btnW96 * s), maxBtnW);
            int rows = (n + _cols - 1) / _cols;
            int totalH = rows * btnH + Math.Max(0, rows - 1) * gap;
            int startY = Math.Max(0, (availH - totalH) / 2);

            for (int r = 0; r < rows; r++)
            {
                int rowStart = r * _cols;
                int rowCount = Math.Min(_cols, n - rowStart);
                int rowW = rowCount * btnW + Math.Max(0, rowCount - 1) * gap;
                int startX = Math.Max(0, (availW - rowW) / 2);
                int y = startY + r * (btnH + gap);
                for (int c = 0; c < rowCount; c++)
                {
                    int x = startX + c * (btnW + gap);
                    _choiceButtons[rowStart + c].SetBounds(x, y, btnW, btnH);
                }
            }
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            for (int i = 0; i < _choiceButtons.Count; i++)
                _choiceButtons[i].ApplyChoiceTheme(t, t.Surface);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_defaultIndex >= 0 && _defaultIndex < _choiceButtons.Count)
                _choiceButtons[_defaultIndex].Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return true;
            }
            if ((keyData & Keys.Modifiers) == Keys.None)
            {
                int idx = -1;
                if (keyData >= Keys.D1 && keyData <= Keys.D9)
                    idx = keyData - Keys.D1;
                else if (keyData >= Keys.NumPad1 && keyData <= Keys.NumPad9)
                    idx = keyData - Keys.NumPad1;

                if (idx >= 0 && idx < _choiceButtons.Count)
                {
                    _choiceButtons[idx].PerformClick();
                    return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
