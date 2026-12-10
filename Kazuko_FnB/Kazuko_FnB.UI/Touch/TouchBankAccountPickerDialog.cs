using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Hộp chọn tài khoản ngân hàng cảm ứng khi thanh toán bằng Thẻ ATM/Visa.</summary>
    internal sealed class TouchBankAccountPickerDialog : BaseForm
    {
        private readonly bool _built;
        private readonly Panel _header = new Panel();
        private readonly Label _lblTitle = new Label { Text = "CHỌN TÀI KHOẢN NGÂN HÀNG" };
        private readonly TouchPagedGrid _grid = new TouchPagedGrid(1, 5, 1f);
        private readonly TouchButton _btnCancel = new TouchButton { Text = "HỦY BỎ" };
        private readonly Font _titleFont;
        private readonly Font _btnFont;

        public string SelectedAccountId { get; private set; }

        public TouchBankAccountPickerDialog(IList<LookupItem> accounts, string currentId)
        {
            Text = "CHỌN TÀI KHOẢN";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            DoubleBuffered = true;
            BackColor = TouchPalette.PayBackground;

            float s = DeviceDpi / 96f;
            Size = new Size((int)(460 * s), (int)(440 * s));

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            _header.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.Font = _titleFont;
            _lblTitle.ForeColor = TouchPalette.TextLight;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _header.Controls.Add(_lblTitle);

            _grid.SurfaceBackColor = TouchPalette.PayBackground;
            _grid.EmptyText = "Chưa có tài khoản ngân hàng.";
            var tiles = new List<TouchGridTile>();
            if (accounts != null)
            {
                for (int i = 0; i < accounts.Count; i++)
                {
                    LookupItem acc = accounts[i];
                    tiles.Add(new TouchGridTile
                    {
                        Tag = acc,
                        Title = acc.Name ?? "",
                        BackColor = TouchPalette.NumpadKeyBack,
                        ForeColor = TouchPalette.TextLight,
                        IsSelected = string.Equals(acc.Id, currentId, StringComparison.Ordinal)
                    });
                }
            }
            _grid.SetItems(tiles, true);
            _grid.TileTapped += delegate (object sender, TouchTileTapEventArgs e)
            {
                var item = e.Tile != null ? e.Tile.Tag as LookupItem : null;
                if (item == null) return;
                SelectedAccountId = item.Id;
                DialogResult = DialogResult.OK;
                Close();
            };

            _btnCancel.Font = _btnFont;
            _btnCancel.FillColor = TouchPalette.PayCancelBack;
            _btnCancel.ForeColor = TouchPalette.TextLight;
            _btnCancel.CornerRadius = 8;
            _btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { _header, _grid, _btnCancel });
            _built = true;
            PerformLayout();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built || ClientSize.Width < 200 || ClientSize.Height < 200)
                return;
            float s = DeviceDpi / 96f;
            int pad = (int)(10 * s);
            int headerH = (int)(44 * s);
            int btnH = (int)(50 * s);
            _header.SetBounds(pad, pad, ClientSize.Width - pad * 2, headerH);
            _lblTitle.SetBounds(pad, 0, _header.Width - pad * 2, headerH);
            _btnCancel.SetBounds(pad, ClientSize.Height - pad - btnH, ClientSize.Width - pad * 2, btnH);
            _grid.SetBounds(pad, _header.Bottom + pad, ClientSize.Width - pad * 2, Math.Max(80, _btnCancel.Top - _header.Bottom - pad * 2));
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
