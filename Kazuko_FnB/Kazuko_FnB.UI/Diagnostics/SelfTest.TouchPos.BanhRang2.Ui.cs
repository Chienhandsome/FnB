using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần selftest Nghiệm thu 2..5 cho "banh-rang-2":
    /// cập nhật/lưu/mở lại + màu thật trên bitmap + đổi tab TouchStatsForm + Thoát/chặn ẩn hết cột + cô lập lưới + quyền xem giá.
    /// </summary>
    public static partial class SelfTest
    {
        private static void BanhRang2UpdatePersistAndTabsTests(string db, UserSession admin, TouchBanhRang2Fixture fx)
        {
            var svc = new TableService(admin);
            Color customGreen = Color.FromArgb(0x00, 0xC0, 0x00);
            Color customYellow = Color.FromArgb(0xFF, 0xFF, 0xC0);
            Color customBlue = Color.FromArgb(0x00, 0x00, 0xFF);

            // 1. Đang mở (touch.openBills): mở bánh răng không chọn ô, Cập nhật đổi ngay & màu nền thật, tắt mở lại vẫn giữ, chạm ô vẫn chọn bàn
            bool openUpdateOk = false;
            bool openPersistOk = false;
            using (var dlg = new TouchOpenBillsDialog(svc))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.ColumnCount = 3;
                        next.RowCount = 4;
                        next.ShowHeader = true;
                        next.CellBackColorArgb = customGreen.ToArgb();
                        return next;
                    };
                    dlg.BillGridForTest.TapSettingsForTest();
                    Application.DoEvents();

                    int idx = dlg.FindBillIndexByTableIdForTest(fx.Table1Id);
                    bool notTriggeredTap = !dlg.IsDisposed && dlg.Visible && dlg.SelectedTable == null;
                    bool appliedNow = dlg.BillGridForTest.Columns == 3 && dlg.BillGridForTest.Rows == 4
                        && TouchGridDefaults.HasCustomColumns(dlg.BillGridForTest.GridConfig)
                        && dlg.BillGridForTest.GetRenderedBackColorForTest(idx) == customGreen;
                    bool paintedGreen = GridSlotHasColorOnBitmap(dlg.BillGridForTest, idx, customGreen, 14);
                    openUpdateOk = notTriggeredTap && appliedNow && paintedGreen;
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    if (!dlg.IsDisposed) dlg.Close();
                }
            }
            using (var dlg2 = new TouchOpenBillsDialog(svc))
            {
                dlg2.SuppressPopup = true;
                ShowFormOffscreen(dlg2, new Size(1366, 768));
                try
                {
                    int idx = dlg2.FindBillIndexByTableIdForTest(fx.Table1Id);
                    bool kept = dlg2.BillGridForTest.Columns == 3 && dlg2.BillGridForTest.Rows == 4
                        && dlg2.BillGridForTest.GetRenderedBackColorForTest(idx) == customGreen;
                    dlg2.BillGridForTest.TapItemByIndexForTest(idx);
                    Application.DoEvents();
                    bool tapStillWorks = dlg2.DialogResult == DialogResult.OK
                        && dlg2.SelectedTable != null && dlg2.SelectedTable.Id == fx.Table1Id;
                    openPersistOk = kept && tapStillWorks;
                }
                finally { if (!dlg2.IsDisposed) dlg2.Close(); }
            }

            // 2. Thống kê (touch.statsBills & touch.statsLines): đổi ngay, màu chọn/khuyến mại giữ nguyên trên bitmap, đổi tab không lẫn, mở lại giữ
            bool statsUpdateOk = false;
            bool statsTabsOk = false;
            bool statsLinesColorOk = false;
            bool statsPersistOk = false;
            using (var form = new TouchStatsForm(admin))
            {
                form.SuppressPopup = true;
                ShowFormOffscreen(form, new Size(1366, 768));
                try
                {
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.ColumnCount = 3;
                        next.RowCount = 4;
                        next.ShowHeader = true;
                        next.CellBackColorArgb = customGreen.ToArgb();
                        return next;
                    };
                    form.ListGridForTest.TapSettingsForTest();
                    Application.DoEvents();

                    bool noTapOnGear = form.SelectedBillForTest == null;
                    int b1 = form.FindBillIndexByIdForTest(fx.PaidBill1Id);
                    int b2 = form.FindBillIndexByIdForTest(fx.PaidBill2Id);
                    form.ListGridForTest.TapItemByIndexForTest(b1);
                    Application.DoEvents();

                    // Hóa đơn chọn giữ StatsBillSelectedBack; hóa đơn không chọn dùng customGreen
                    Color cSel = form.ListGridForTest.GetRenderedBackColorForTest(b1);
                    Color cNorm = form.ListGridForTest.GetRenderedBackColorForTest(b2);
                    bool bmpSelOk = GridSlotHasColorOnBitmap(form.ListGridForTest, b1, TouchPalette.StatsBillSelectedBack, 14);
                    bool bmpNormOk = GridSlotHasColorOnBitmap(form.ListGridForTest, b2, customGreen, 14);
                    statsUpdateOk = noTapOnGear && form.ListGridForTest.Columns == 3 && form.ListGridForTest.Rows == 4
                        && cSel == TouchPalette.StatsBillSelectedBack && cNorm == customGreen
                        && bmpSelOk && bmpNormOk && form.DetailTotalLabelForTest.Text == "63.000";

                    // Đổi tab qua lại: Thu chi & Mặt hàng luôn 1x8, ẩn bánh răng, không bị dính 3x4 hay GridConfig; về Hóa đơn khôi phục 3x4
                    form.CashFlowTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool cfClean = form.ListGridForTest.Columns == 1 && form.ListGridForTest.Rows == TouchStatsForm.TableGridRows
                        && !form.ListGridForTest.ShowSettingsButton && form.ListGridForTest.GearRectForTest.IsEmpty
                        && form.ListGridForTest.GridConfig == null;

                    form.ItemsTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool itClean = form.ListGridForTest.Columns == 1 && form.ListGridForTest.Rows == TouchStatsForm.TableGridRows
                        && !form.ListGridForTest.ShowSettingsButton && form.ListGridForTest.GearRectForTest.IsEmpty
                        && form.ListGridForTest.GridConfig == null;

                    form.BillsTabButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool backClean = form.ListGridForTest.Columns == 3 && form.ListGridForTest.Rows == 4
                        && form.ListGridForTest.ShowSettingsButton && !form.ListGridForTest.GearRectForTest.IsEmpty
                        && form.ListGridForTest.GridConfig != null;
                    statsTabsOk = cfClean && itClean && backClean;

                    // Cấu hình lưới dòng hóa đơn (touch.statsLines): nền vàng nhạt + chữ xanh dương -> dòng thường xanh dương, dòng khuyến mại giữ PromoFore xanh lá
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.ColumnCount = 2;
                        next.RowCount = 5;
                        next.ShowHeader = true;
                        next.CellBackColorArgb = customYellow.ToArgb();
                        for (int i = 0; i < next.Columns.Count; i++)
                            next.Columns[i].ForeColorArgb = customBlue.ToArgb();
                        return next;
                    };
                    form.DetailLineGridForTest.TapSettingsForTest();
                    Application.DoEvents();

                    bool lineDimsOk = form.DetailLineGridForTest.Columns == 2 && form.DetailLineGridForTest.Rows == 5
                        && form.DetailLineGridForTest.GetRenderedBackColorForTest(0) == customYellow
                        && form.DetailLineGridForTest.GetRenderedBackColorForTest(1) == customYellow;
                    bool lineNormalHasBlue = GridSlotHasBlueDominantText(form.DetailLineGridForTest, 0);
                    bool linePromoKeepsGreen = GridSlotHasGreenDominantText(form.DetailLineGridForTest, 1)
                        && !GridSlotHasBlueDominantText(form.DetailLineGridForTest, 1);
                    statsLinesColorOk = lineDimsOk && lineNormalHasBlue && linePromoKeepsGreen;
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    form.Close();
                }
            }
            using (var form2 = new TouchStatsForm(admin))
            {
                form2.SuppressPopup = true;
                ShowFormOffscreen(form2, new Size(1366, 768));
                try
                {
                    statsPersistOk = form2.ListGridForTest.Columns == 3 && form2.ListGridForTest.Rows == 4
                        && form2.DetailLineGridForTest.Columns == 2 && form2.DetailLineGridForTest.Rows == 5
                        && string.IsNullOrEmpty(FindClippedControls(form2)) && !HasWindowsScrollBar(form2);
                }
                finally { form2.Close(); }
            }

            // 3. Tìm món (touch.searchItem): mở bánh răng không chọn món, Cập nhật đổi ngay, giữ màu MAUSAC & món tạm khóa, mở lại giữ
            List<ServiceMenuItem> allItems = svc.LoadMenuItems();
            bool searchUpdateOk = false;
            bool searchPersistOk = false;
            using (var sd = new TouchSearchItemDialog(allItems, "1", true))
            {
                sd.SuppressPopup = true;
                ShowFormOffscreen(sd, new Size(1366, 768));
                try
                {
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.ColumnCount = 3;
                        next.RowCount = 4;
                        next.ShowHeader = true;
                        next.CellBackColorArgb = customGreen.ToArgb();
                        return next;
                    };
                    sd.ResultGridForTest.TapSettingsForTest();
                    Application.DoEvents();

                    int iDef = sd.FindResultIndexForTest(fx.ProdDefaultId);
                    int iCol = sd.FindResultIndexForTest(fx.ProdColorId);
                    int iLock = sd.FindResultIndexForTest(fx.ProdLockedId);
                    bool noTap = !sd.IsDisposed && sd.Visible && sd.SelectedItem == null;
                    bool colorsOk = sd.ResultGridForTest.Columns == 3 && sd.ResultGridForTest.Rows == 4
                        && sd.ResultGridForTest.GetRenderedBackColorForTest(iDef) == customGreen
                        && sd.ResultGridForTest.GetRenderedBackColorForTest(iCol) == Color.FromArgb(fx.ProdColorArgb)
                        && sd.ResultGridForTest.GetRenderedBackColorForTest(iLock) == TouchPalette.TempLockedItemBack;
                    bool bmpOk = GridSlotHasColorOnBitmap(sd.ResultGridForTest, iDef, customGreen, 14)
                        && GridSlotHasColorOnBitmap(sd.ResultGridForTest, iCol, Color.FromArgb(fx.ProdColorArgb), 14)
                        && GridSlotHasColorOnBitmap(sd.ResultGridForTest, iLock, TouchPalette.TempLockedItemBack, 14);
                    searchUpdateOk = noTap && colorsOk && bmpOk;
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    if (!sd.IsDisposed) sd.Close();
                }
            }
            using (var sd2 = new TouchSearchItemDialog(allItems, "1", true))
            {
                sd2.SuppressPopup = true;
                ShowFormOffscreen(sd2, new Size(1366, 768));
                try
                {
                    int iDef = sd2.FindResultIndexForTest(fx.ProdDefaultId);
                    bool kept = sd2.ResultGridForTest.Columns == 3 && sd2.ResultGridForTest.Rows == 4
                        && sd2.ResultGridForTest.GetRenderedBackColorForTest(iDef) == customGreen
                        && string.IsNullOrEmpty(FindClippedControls(sd2)) && !HasWindowsScrollBar(sd2);
                    sd2.ResultGridForTest.TapItemByIndexForTest(iDef);
                    Application.DoEvents();
                    bool pickWorks = sd2.DialogResult == DialogResult.OK
                        && sd2.SelectedItem != null && sd2.SelectedItem.Id == fx.ProdDefaultId;
                    searchPersistOk = kept && pickWorks;
                }
                finally { if (!sd2.IsDisposed) sd2.Close(); }
            }

            Check("Bánh răng 2 (Nghiệm thu 2): Đổi dòng/cột/định dạng/màu 4 lưới cập nhật ngay, mở lại giữ, giữ màu trạng thái/món/KM và đổi tab Thống kê không lẫn",
                openUpdateOk && openPersistOk && statsUpdateOk && statsTabsOk && statsLinesColorOk && statsPersistOk
                && searchUpdateOk && searchPersistOk,
                "open=" + openUpdateOk + "/" + openPersistOk + ", stats=" + statsUpdateOk + "/" + statsTabsOk
                + "/" + statsLinesColorOk + "/" + statsPersistOk + ", search=" + searchUpdateOk + "/" + searchPersistOk);
        }

        private static void BanhRang2CancelAndEmptyBlockTests(string db, UserSession admin, TouchBanhRang2Fixture fx)
        {
            // Kiểm trực tiếp trên TouchColumnChooserForm thật: xóa hết cột bị chặn, Thoát không đổi gì
            bool emptyBlockedOk = false;
            bool exitCancelOk = false;
            using (var chooser = new TouchColumnChooserForm(
                "Hóa đơn",
                TouchGridDefaults.CreateStatsBillsDefault(),
                TouchGridCellRenderer.CreateOrderLinePreviewSampleTile(),
                false))
            {
                chooser.SuppressPopup = true;
                ShowFormOffscreen(chooser, new Size(1366, 768));
                try
                {
                    TouchButton btnRemoveAll = FindTouchButtonByText(chooser, "<< XÓA HẾT");
                    TouchButton btnUpdate = FindTouchButtonByText(chooser, "CẬP NHẬT");
                    TouchButton btnExit = FindTouchButtonByText(chooser, "THOÁT");
                    if (btnRemoveAll != null && btnUpdate != null && btnExit != null)
                    {
                        btnRemoveAll.PerformClick();
                        btnUpdate.PerformClick();
                        emptyBlockedOk = !chooser.IsDisposed && chooser.Visible
                            && chooser.LastWarningForTest == "MỜI BẠN CHỌN CỘT HIỂN THỊ";

                        btnExit.PerformClick();
                        exitCancelOk = chooser.DialogResult == DialogResult.Cancel && chooser.ResultConfig == null;
                    }
                }
                finally { if (!chooser.IsDisposed) chooser.Close(); }
            }

            // Thoát hộp thiết lập trên lưới không đổi cấu hình và không ghi đè file
            var svc = new TableService(admin);
            string xmlBefore = File.Exists(TouchGridSettingsStore.FilePath) ? File.ReadAllText(TouchGridSettingsStore.FilePath) : "";
            bool cancelNoChangeOk = false;
            using (var dlg = new TouchOpenBillsDialog(svc))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    int colsBefore = dlg.BillGridForTest.Columns;
                    int rowsBefore = dlg.BillGridForTest.Rows;
                    TouchColumnChooserForm.PromptOverrideForTest = cur => null;
                    dlg.BillGridForTest.TapSettingsForTest();
                    string xmlAfter = File.Exists(TouchGridSettingsStore.FilePath) ? File.ReadAllText(TouchGridSettingsStore.FilePath) : "";
                    cancelNoChangeOk = dlg.BillGridForTest.Columns == colsBefore
                        && dlg.BillGridForTest.Rows == rowsBefore
                        && xmlAfter == xmlBefore;
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    dlg.Close();
                }
            }

            Check("Bánh răng 2 (Nghiệm thu 3): Ẩn hết cột bị chặn đúng thông báo; bấm Thoát không đổi lưới và không ghi file",
                emptyBlockedOk && exitCancelOk && cancelNoChangeOk,
                "block=" + emptyBlockedOk + ", exit=" + exitCancelOk + ", unchanged=" + cancelNoChangeOk);
        }

        private static void BanhRang2IsolationAndNoPricePermTests(
            string db, UserSession admin, UserSession noPriceUser, TouchBanhRang2Fixture fx)
        {
            // Nghiệm thu 4: Đổi riêng touch.openBills -> 3 lưới mới còn lại và lưới cũ touch.item vẫn giữ nguyên
            TouchGridConfig modOpen = TouchGridSettingsStore.Load(
                TouchGridDefaults.KeyOpenBills, TouchGridDefaults.CreateOpenBillsDefault());
            modOpen.ColumnCount = 4;
            modOpen.RowCount = 7;
            TouchGridSettingsStore.Save(modOpen);

            TouchGridConfig afterOpen = TouchGridSettingsStore.Load(TouchGridDefaults.KeyOpenBills, TouchGridDefaults.CreateOpenBillsDefault());
            TouchGridConfig afterStatsBills = TouchGridSettingsStore.Load(TouchGridDefaults.KeyStatsBills, TouchGridDefaults.CreateStatsBillsDefault());
            TouchGridConfig afterStatsLines = TouchGridSettingsStore.Load(TouchGridDefaults.KeyStatsLines, TouchGridDefaults.CreateStatsLinesDefault());
            TouchGridConfig afterSearch = TouchGridSettingsStore.Load(TouchGridDefaults.KeySearchItem, TouchGridDefaults.CreateSearchItemDefault());
            TouchGridConfig afterLegacyItem = TouchGridSettingsStore.Load(TouchGridDefaults.KeyItem, TouchGridDefaults.CreateItemDefault());

            bool isolationOk = afterOpen != null && afterOpen.ColumnCount == 4 && afterOpen.RowCount == 7
                && afterStatsBills != null && afterStatsBills.ColumnCount == 3 && afterStatsBills.RowCount == 4
                && afterStatsLines != null && afterStatsLines.ColumnCount == 2 && afterStatsLines.RowCount == 5
                && afterSearch != null && afterSearch.ColumnCount == 3 && afterSearch.RowCount == 4
                && afterLegacyItem != null && afterLegacyItem.ColumnCount == 3 && afterLegacyItem.RowCount == 6;

            Check("Bánh răng 2 (Nghiệm thu 4): Đổi thiết lập một lưới không ảnh hưởng ba lưới mới khác và giữ nguyên thiết lập lưới cũ",
                isolationOk,
                "iso=" + isolationOk);

            // Nghiệm thu 5: User không có quyền xem giá -> cả 4 lưới không hiện tiền kể cả khi các cột tiền đang chọn + ShowHeader=true
            var npTableSvc = new TableService(noPriceUser);
            bool npOpenOk = false;
            using (var dlg = new TouchOpenBillsDialog(npTableSvc))
            {
                dlg.SuppressPopup = true;
                ShowFormOffscreen(dlg, new Size(1366, 768));
                try
                {
                    int idx = dlg.FindBillIndexByTableIdForTest(fx.Table1Id);
                    TouchGridTile t = dlg.BillGridForTest.GetItemAt(idx);
                    npOpenOk = idx >= 0 && t != null
                        && string.IsNullOrEmpty(t.RightTopText)
                        && string.IsNullOrEmpty(GetTileColVal(t, TouchGridDefaults.FieldTongTien));
                }
                finally { dlg.Close(); }
            }

            bool npStatsOk = false;
            using (var sf = new TouchStatsForm(noPriceUser))
            {
                sf.SuppressPopup = true;
                ShowFormOffscreen(sf, new Size(1366, 768));
                try
                {
                    int bIdx = sf.FindBillIndexByIdForTest(fx.PaidBill1Id);
                    TouchGridTile bt = sf.ListGridForTest.GetItemAt(bIdx);
                    sf.ListGridForTest.TapItemByIndexForTest(bIdx);
                    Application.DoEvents();
                    TouchGridTile lt = sf.DetailLineGridForTest.GetItemAt(0);
                    npStatsOk = bIdx >= 0 && bt != null
                        && string.IsNullOrEmpty(bt.RightTopText)
                        && string.IsNullOrEmpty(GetTileColVal(bt, TouchGridDefaults.FieldTongCong))
                        && lt != null
                        && string.IsNullOrEmpty(lt.RightTopText)
                        && string.IsNullOrEmpty(lt.RightBottomText)
                        && string.IsNullOrEmpty(GetTileColVal(lt, TouchGridDefaults.FieldDonGia))
                        && string.IsNullOrEmpty(GetTileColVal(lt, TouchGridDefaults.FieldTiLeGiamGia))
                        && string.IsNullOrEmpty(GetTileColVal(lt, TouchGridDefaults.FieldThanhTien));
                }
                finally { sf.Close(); }
            }

            bool npSearchOk = false;
            List<ServiceMenuItem> items = npTableSvc.LoadMenuItems();
            using (var sd = new TouchSearchItemDialog(items, "1", false))
            {
                sd.SuppressPopup = true;
                ShowFormOffscreen(sd, new Size(1366, 768));
                try
                {
                    int iDef = sd.FindResultIndexForTest(fx.ProdDefaultId);
                    int iLock = sd.FindResultIndexForTest(fx.ProdLockedId);
                    TouchGridTile tDef = sd.ResultGridForTest.GetItemAt(iDef);
                    TouchGridTile tLock = sd.ResultGridForTest.GetItemAt(iLock);
                    npSearchOk = iDef >= 0 && tDef != null
                        && string.IsNullOrEmpty(tDef.RightTopText)
                        && string.IsNullOrEmpty(GetTileColVal(tDef, TouchGridDefaults.FieldGiaBan))
                        && iLock >= 0 && tLock != null && GetTileColVal(tLock, TouchGridDefaults.FieldGiaBan) == "Tạm khóa";
                }
                finally { sd.Close(); }
            }

            Check("Bánh răng 2 (Nghiệm thu 5): Không có quyền xem giá thì cả 4 lưới không hiện tiền kể cả khi đã chọn cột tiền",
                npOpenOk && npStatsOk && npSearchOk,
                "open=" + npOpenOk + ", stats=" + npStatsOk + ", search=" + npSearchOk);
        }

        private static string GetTileColVal(TouchGridTile tile, string field)
        {
            if (tile == null || tile.ColumnValues == null)
                return "";
            string val;
            return tile.ColumnValues.TryGetValue(field, out val) ? (val ?? "") : "";
        }

        private static TouchButton FindTouchButtonByText(Control root, string text)
        {
            if (root == null)
                return null;
            for (int i = 0; i < root.Controls.Count; i++)
            {
                Control c = root.Controls[i];
                var btn = c as TouchButton;
                if (btn != null && string.Equals(btn.Text, text, StringComparison.Ordinal))
                    return btn;
                TouchButton nested = FindTouchButtonByText(c, text);
                if (nested != null)
                    return nested;
            }
            return null;
        }

        private static bool GridSlotHasColorOnBitmap(TouchPagedGrid grid, int itemIndex, Color target, int tolerance)
        {
            if (grid == null || grid.Width < 10 || grid.Height < 10 || itemIndex < 0)
                return false;
            grid.EnsureItemVisible(itemIndex);
            Rectangle[] slots = grid.GetVisibleSlotBoundsForTest();
            int slotIdx = itemIndex - grid.PageIndex * grid.PageSize;
            if (slotIdx < 0 || slotIdx >= slots.Length)
                return false;
            Rectangle r = Rectangle.Intersect(slots[slotIdx], new Rectangle(0, 0, grid.Width, grid.Height));
            if (r.Width < 4 || r.Height < 4)
                return false;
            using (var bmp = new Bitmap(grid.Width, grid.Height))
            {
                grid.DrawToBitmap(bmp, new Rectangle(0, 0, grid.Width, grid.Height));
                for (int y = r.Top + 2; y < r.Bottom - 2; y += 2)
                {
                    for (int x = r.Left + 2; x < r.Right - 2; x += 2)
                    {
                        Color px = bmp.GetPixel(x, y);
                        if (Math.Abs(px.R - target.R) <= tolerance
                            && Math.Abs(px.G - target.G) <= tolerance
                            && Math.Abs(px.B - target.B) <= tolerance)
                            return true;
                    }
                }
            }
            return false;
        }

        private static bool GridSlotHasBlueDominantText(TouchPagedGrid grid, int itemIndex)
        {
            return GridSlotHasColorPredicate(grid, itemIndex, px => px.B > px.R + 40 && px.B > px.G + 40);
        }

        private static bool GridSlotHasGreenDominantText(TouchPagedGrid grid, int itemIndex)
        {
            return GridSlotHasColorPredicate(grid, itemIndex, px => px.G > px.R + 25 && px.G > px.B + 15);
        }

        private static bool GridSlotHasColorPredicate(TouchPagedGrid grid, int itemIndex, Func<Color, bool> match)
        {
            if (grid == null || grid.Width < 10 || grid.Height < 10 || itemIndex < 0)
                return false;
            grid.EnsureItemVisible(itemIndex);
            Rectangle[] slots = grid.GetVisibleSlotBoundsForTest();
            int slotIdx = itemIndex - grid.PageIndex * grid.PageSize;
            if (slotIdx < 0 || slotIdx >= slots.Length)
                return false;
            Rectangle r = Rectangle.Intersect(slots[slotIdx], new Rectangle(0, 0, grid.Width, grid.Height));
            if (r.Width < 4 || r.Height < 4)
                return false;
            using (var bmp = new Bitmap(grid.Width, grid.Height))
            {
                grid.DrawToBitmap(bmp, new Rectangle(0, 0, grid.Width, grid.Height));
                for (int y = r.Top + 2; y < r.Bottom - 2; y++)
                {
                    for (int x = r.Left + 2; x < r.Right - 2; x++)
                    {
                        if (match(bmp.GetPixel(x, y)))
                            return true;
                    }
                }
            }
            return false;
        }
    }
}
