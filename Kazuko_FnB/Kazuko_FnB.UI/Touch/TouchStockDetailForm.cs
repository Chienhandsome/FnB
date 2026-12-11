using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Chi tiết tồn kho của một mặt hàng (docs/specs/pos-cam-ung/man-dot-1.md §3): phát sinh theo ngày và tồn lũy kế.</summary>
    internal sealed class TouchStockDetailForm : BaseForm
    {
        private static readonly float[] Weights = { 1.3f, 1.3f, 2.4f, 0.9f, 0.9f, 0.9f };
        private static readonly bool[] RightAlign = { false, false, false, true, true, true };

        private readonly Label _lblTitle = new Label { TextAlign = ContentAlignment.MiddleCenter };
        private readonly TouchPagedGrid _headerGrid = new TouchPagedGrid(1, 1);
        private readonly TouchPagedGrid _grid = new TouchPagedGrid(1, 11);
        private readonly TouchButton _btnClose = new TouchButton { Text = "ĐÓNG" };
        private readonly Font _titleFont;
        private readonly Font _btnFont;
        private readonly bool _built;

        public TouchStockDetailForm(string productName, IList<InventoryLedgerRow> rows)
        {
            Text = "Chi tiết tồn kho";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            DoubleBuffered = true;
            BackColor = TouchPalette.MapBackground;

            _titleFont = TouchPalette.CreateHeadingFont(2f, FontStyle.Bold);
            _btnFont = TouchPalette.CreateHeadingFont(1.5f, FontStyle.Bold);

            _lblTitle.Text = "CHI TIẾT TỒN KHO - " + (productName ?? "").ToUpper(CultureInfo.CurrentCulture);
            _lblTitle.Font = _titleFont;
            _lblTitle.BackColor = TouchPalette.PayHeaderBack;
            _lblTitle.ForeColor = TouchPalette.TextLight;

            foreach (TouchPagedGrid grid in new[] { _headerGrid, _grid })
            {
                grid.SurfaceBackColor = TouchPalette.BillSurface;
                grid.CellGap = 1;
                grid.ColumnWeights = Weights;
                grid.ColumnRightAlign = RightAlign;
            }
            _headerGrid.SetItems(new List<TouchGridTile>
            {
                new TouchGridTile { Cells = new[] { "Ngày", "Số phiếu", "Diễn giải", "Nhập", "Xuất", "Tồn" } }
            }, true);

            _grid.EmptyText = "Mặt hàng chưa có phát sinh nhập xuất.";
            var tiles = new List<TouchGridTile>(rows.Count);
            foreach (InventoryLedgerRow r in rows)
            {
                tiles.Add(new TouchGridTile
                {
                    Cells = new[]
                    {
                        r.Date.HasValue ? r.Date.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "",
                        r.DocumentNo,
                        r.Description,
                        Quantity(r.QtyIn),
                        Quantity(r.QtyOut),
                        Quantity(r.Balance)
                    }
                });
            }
            _grid.SetItems(tiles, true);

            _btnClose.Font = _btnFont;
            _btnClose.FillColor = TouchPalette.NumpadCancelBack;
            _btnClose.ForeColor = TouchPalette.TextLight;
            _btnClose.Click += delegate { Close(); };

            Controls.AddRange(new Control[] { _lblTitle, _headerGrid, _grid, _btnClose });
            _built = true;
            PerformLayout();
        }

        private static string Quantity(decimal value)
        {
            return value.ToString("#,##0.##", CultureInfo.CurrentCulture);
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (!_built)
                return;
            float s = DeviceDpi / 96f;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            int pad = Math.Max(4, (int)(6 * s));
            int titleH = Math.Max(40, (int)(48 * s));
            int captionH = Math.Max(26, (int)(30 * s));
            int buttonH = Math.Max(50, (int)(58 * s));
            int buttonW = Math.Max((int)(160 * s), w / 6);

            _lblTitle.SetBounds(pad, pad, w - pad * 2, titleH);
            _headerGrid.SetBounds(pad, pad * 2 + titleH, w - pad * 2, captionH);
            int y = _headerGrid.Bottom;
            _grid.SetBounds(pad, y, w - pad * 2, Math.Max(60, h - pad * 2 - buttonH - y));
            _btnClose.SetBounds(w - pad - buttonW, h - pad - buttonH, buttonW, buttonH);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _titleFont.Dispose();
                _btnFont.Dispose();
            }
        }
    }
}
