using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>
    /// Phần dựng thanh nút trên và bố cục chế độ "Bán tại quầy" của <see cref="TouchOrderForm"/>.
    /// </summary>
    internal sealed partial class TouchOrderForm
    {
        private void WireCounterEvents()
        {
            // _itemGrid.SetBounds là dòng cuối cùng trong TouchOrderForm.OnLayout: bắt SizeChanged chạy sau khi
            // OnLayout đã đặt xong cả 4 cột và các con bên trong, tránh bị OnLayout ghi đè ngược lại y=0.
            _itemGrid.SizeChanged += delegate { AdjustCounterLayoutIfCounterMode(); };
            SizeChanged += delegate { AdjustCounterLayoutIfCounterMode(); };
            Shown += delegate { AdjustCounterLayoutIfCounterMode(); };
            Disposed += delegate { DisposeCounterResources(); };
        }

        private void DisposeCounterResources()
        {
            if (_counterBarFont != null)
            {
                _counterBarFont.Dispose();
                _counterBarFont = null;
            }
        }

        private void EnsureCounterTopBarBuilt()
        {
            if (_counterTopBar != null)
                return;

            _counterBarFont = TouchPalette.CreateHeadingFont(0f, FontStyle.Bold);
            _counterTopBar = new Panel { BackColor = TouchPalette.MenuHeaderBack, Visible = false };
            _btnCounterNew = new TouchButton { Text = "Đơn mới", Font = _counterBarFont, FillColor = TouchPalette.SuccessButtonBack, ForeColor = TouchPalette.TextLight };
            _btnCounterNew.Click += delegate { ClearLineSelection(); EnterCounterMode(); };

            _btnCounterWaiting = new TouchButton { Text = "Đơn đang chờ (0)", Font = _counterBarFont, FillColor = TouchPalette.PrimaryButtonBack, ForeColor = TouchPalette.TextLight };
            _btnCounterWaiting.Click += delegate { ClearLineSelection(); OpenCounterWaitingOrders(); };

            _btnCounterTableMap = new TouchButton { Text = "Sơ đồ bàn", Font = _counterBarFont, FillColor = TouchPalette.OrderMoveBack, ForeColor = TouchPalette.TextLight };
            _btnCounterTableMap.Click += delegate { SwitchCounterToTableMap(); };

            _lblCounterTitle = new Label
            {
                Font = _counterBarFont,
                ForeColor = TouchPalette.TextLight,
                BackColor = TouchPalette.MenuHeaderBack,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                UseMnemonic = false
            };

            _counterTopBar.Controls.AddRange(new Control[] { _btnCounterNew, _btnCounterWaiting, _btnCounterTableMap, _lblCounterTitle });
            Controls.Add(_counterTopBar);
            _counterTopBar.BringToFront();
        }

        private void UpdateCounterHeaderDisplay()
        {
            if (!IsMilkTeaEnabled)
                return;

            if (IsCurrentOrderCounter())
            {
                if (_bill == null)
                {
                    _lblBillNo.Text = "Đơn mới";
                    _lblTable.Text = "TẠI QUẦY";
                    if (_lblCounterTitle != null)
                        _lblCounterTitle.Text = "BÁN TẠI QUẦY  •  Đơn mới";
                    return;
                }

                string orderTitle = TableService.FormatCounterOrderTitle(_bill.Name);
                _lblBillNo.Text = orderTitle;
                _lblTable.Text = orderTitle;
                if (_lblCounterTitle != null)
                    _lblCounterTitle.Text = "BÁN TẠI QUẦY  •  " + orderTitle;
                return;
            }

            if (_counterSession && _lblCounterTitle != null)
            {
                string tableName = _bill != null && !string.IsNullOrEmpty(_bill.TableName)
                    ? _bill.TableName
                    : (_table != null ? (_table.Name ?? "") : "");
                _lblCounterTitle.Text = string.IsNullOrEmpty(tableName)
                    ? "BÁN TẠI QUẦY"
                    : "BÁN TẠI QUẦY  •  " + tableName;
            }
        }

        private void AdjustCounterLayoutIfCounterMode()
        {
            if (_adjustingCounterLayout || !_counterSession || _counterTopBar == null)
                return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w < 400 || h < 300)
                return;

            float s = DeviceDpi / 96f;
            int pad = Math.Max(3, (int)(4 * s));
            int gap = Math.Max(3, (int)(4 * s));
            int topBarH = Math.Max(56, (int)(58 * s));
            int bodyH = Math.Max(200, h - topBarH);

            _adjustingCounterLayout = true;
            try
            {
                _counterTopBar.SetBounds(0, 0, w, topBarH);
                int btnH = Math.Max(48, topBarH - pad * 2);
                int x = pad;
                int wNew = Math.Max(130, (int)(145 * s));
                int wWait = Math.Max(180, (int)(205 * s));
                int wMap = Math.Max(130, (int)(145 * s));
                _btnCounterNew.SetBounds(x, pad, wNew, btnH);
                x += wNew + gap;
                _btnCounterWaiting.SetBounds(x, pad, wWait, btnH);
                x += wWait + gap;
                _btnCounterTableMap.SetBounds(x, pad, wMap, btnH);
                x += wMap + gap;
                _lblCounterTitle.SetBounds(x, pad, Math.Max(80, w - x - pad), btnH);

                int leftW = Math.Max((int)(92 * s), w * 7 / 100);
                int billW = Math.Max((int)(280 * s), w * 22 / 100);
                int groupW = Math.Max((int)(116 * s), w * 9 / 100);
                int itemW = Math.Max(200, w - leftW - billW - groupW);

                _leftCol.SetBounds(0, topBarH, leftW, bodyH);
                _billCol.SetBounds(leftW, topBarH, billW, bodyH);
                _groupCol.SetBounds(leftW + billW, topBarH, groupW, bodyH);
                _itemCol.SetBounds(leftW + billW + groupW, topBarH, itemW, bodyH);

                LayoutLeftButtons(leftW, bodyH, pad, gap, s);
                LayoutBillColumn(billW, bodyH, pad, gap, s);
                LayoutGroupColumn(groupW, bodyH, pad, gap, s);
                _itemGrid.SetBounds(pad, pad, Math.Max(60, itemW - pad * 2), Math.Max(60, bodyH - pad * 2));
                _counterTopBar.BringToFront();
            }
            finally
            {
                _adjustingCounterLayout = false;
            }
        }
    }
}
