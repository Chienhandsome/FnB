using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Kiểm thử tự động Kivaro Trà Sữa đợt 2C: MilkTeaCupEditor, MilkTeaMenuBuilder,
        /// hai hộp chọn ly (desktop và cảm ứng, tiêu chí B1, nhóm bắt buộc, chiều cao nút cảm ứng),
        /// chặn gọi từ điện thoại order, xem trước màn hình và gắn vào màn bán.
        /// </summary>
        private static void MilkTeaDialogTests(string sourceDb)
        {
            MilkTeaCupEditorUnitTests();
            MilkTeaMenuBuilderUnitTests();
            MilkTeaCupDialogsUiTests();
            MilkTeaPreviewAndRemoteTests(sourceDb);
            MilkTeaDialogFixChecks(sourceDb);
        }

        private static void MilkTeaDialogFixChecks(string sourceDb)
        {
            string d0a, d0b, d0c, d0d;
            Check("Trà sữa [0a Sửa ly giữ lựa chọn cũ]: size/topping hết, ngừng bán, vượt tối đa và đường/đá cũ không bị âm thầm đổi; giảm về hợp lệ thì Lưu bật lại",
                RunMilkTeaFix0aCheck(out d0a), d0a);
            Check("Trà sữa [0b Sửa ly khi LoadCupChoice null]: desktop và cảm ứng vẫn mở chế độ Sửa (nút Lưu), đúng size/SL/ghi chú, đường đá để trống bắt chọn",
                RunMilkTeaFix0bCheck(sourceDb, out d0b), d0b);
            Check("Trà sữa [0c Ẩn giá thiếu quyền]: canViewPrice=false không hiện số tiền ở nút size, topping, Một ly và nút Thêm vào đơn trên cả 2 hộp",
                RunMilkTeaFix0cCheck(out d0c), d0c);
            Check("Trà sữa [0d Màu dòng topping]: bấm + cập nhật ngay màu nền dòng, màu nút trừ và màu chữ số phần theo theme",
                RunMilkTeaFix0dCheck(out d0d), d0d);
        }

        private static MilkTeaCatalogSnapshot BuildDialogTestCatalog(bool sugarHasDefault = true, bool defaultSizeOutOfStock = false, int extraToppings = 0)
        {
            var szM = new MilkTeaSize { Id = "SZ-M", MilkTeaProductId = "MT-1", ProductId = "ITEM-M", ProductCode = "TSM", ProductName = "Trà sữa truyền thống (M)", SizeName = "M", Price = 30000m, Price2 = 34000m, SortOrder = 1, IsDefault = true, IsAvailable = true, IsOutOfStock = defaultSizeOutOfStock };
            var szL = new MilkTeaSize { Id = "SZ-L", MilkTeaProductId = "MT-1", ProductId = "ITEM-L", ProductCode = "TSL", ProductName = "Trà sữa truyền thống (L)", SizeName = "L", Price = 38000m, Price2 = 42000m, SortOrder = 2, IsDefault = false, IsAvailable = true, IsOutOfStock = false };
            var szOut = new MilkTeaSize { Id = "SZ-XL", MilkTeaProductId = "MT-1", ProductId = "ITEM-XL", ProductCode = "TSXL", ProductName = "Trà sữa truyền thống (XL)", SizeName = "XL", Price = 45000m, Price2 = 49000m, SortOrder = 3, IsDefault = false, IsAvailable = true, IsOutOfStock = true };
            var tPearl = new MilkTeaTopping { ProductId = "TOP-PEARL", ProductCode = "TP1", ProductName = "Trân châu", Price = 5000m, Price2 = 6000m, SortOrder = 1, MaxPerCup = 3, IsAvailable = true };
            var tJelly = new MilkTeaTopping { ProductId = "TOP-JELLY", ProductCode = "TP2", ProductName = "Thạch dừa", Price = 5000m, Price2 = 6000m, SortOrder = 2, MaxPerCup = 2, IsAvailable = true };
            var tOut = new MilkTeaTopping { ProductId = "TOP-OUT", ProductCode = "TP3", ProductName = "Kem cheese", Price = 8000m, Price2 = 9000m, SortOrder = 3, MaxPerCup = 3, IsAvailable = true, IsOutOfStock = true };

            var toppings = new List<MilkTeaTopping> { tPearl, tJelly, tOut };
            var topIds = new List<string> { tPearl.ProductId, tJelly.ProductId, tOut.ProductId };
            for (int i = 0; i < extraToppings; i++)
            {
                string id = "TOP-EX-" + i;
                toppings.Add(new MilkTeaTopping { ProductId = id, ProductCode = "TPE" + i, ProductName = "Topping thêm " + (i + 1), Price = 6000m, Price2 = 7000m, SortOrder = 10 + i, MaxPerCup = 3, IsAvailable = true });
                topIds.Add(id);
            }

            List<MilkTeaOption> opts = MilkTeaStore.BuildDefaultOptions();
            if (!sugarHasDefault)
            {
                for (int i = 0; i < opts.Count; i++)
                    if (opts[i].Group == MilkTeaOptionGroupKind.Sugar) opts[i].IsDefault = false;
            }

            var prod = new MilkTeaProduct
            {
                Id = "MT-1", Name = "Trà sữa truyền thống", SortOrder = 1, IsActive = true, UsesSugar = true, UsesIce = true,
                Sizes = new List<MilkTeaSize> { szM, szL, szOut }, ToppingProductIds = topIds
            };
            return new MilkTeaCatalogSnapshot
            {
                Products = new List<MilkTeaProduct> { prod }, OptionGroups = MilkTeaStore.BuildDefaultOptionGroups(), Options = opts, Toppings = toppings
            };
        }

        private static void MilkTeaCupEditorUnitTests()
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog(sugarHasDefault: true, defaultSizeOutOfStock: false);
            MilkTeaProduct prod = cat.Products[0];

            // Chọn sẵn size/đường/đá mặc định; mức giá khu vực 2 khớp OrderCalculator.ResolveAreaPrice.
            var ed1 = new MilkTeaCupEditor(cat, prod, null, null, "1", 1m);
            var ed2 = new MilkTeaCupEditor(cat, prod, null, null, "2", 1m);
            bool preselectOk = ed1.SelectedSize != null && ed1.SelectedSize.ProductId == "ITEM-M"
                && ed1.SelectedSugar != null && ed1.SelectedSugar.Name == "100%"
                && ed1.SelectedIce != null && ed1.SelectedIce.Name == "Đá thường"
                && ed1.CanSubmit && ed1.UnitPrice == 30000m
                && ed2.UnitPrice == 34000m;

            // Mặc định đang hết thì chọn mức còn bán đầu tiên.
            MilkTeaCatalogSnapshot catDefOut = BuildDialogTestCatalog(sugarHasDefault: true, defaultSizeOutOfStock: true);
            var edFallback = new MilkTeaCupEditor(catDefOut, catDefOut.Products[0], null, null, "1", 1m);
            bool fallbackOk = edFallback.SelectedSize != null && edFallback.SelectedSize.ProductId == "ITEM-L";

            // Thiếu nhóm bắt buộc (Đường chưa có mặc định).
            MilkTeaCatalogSnapshot catNoSugar = BuildDialogTestCatalog(sugarHasDefault: false, defaultSizeOutOfStock: false);
            var edMissing = new MilkTeaCupEditor(catNoSugar, catNoSugar.Products[0], null, null, "1", 1m);
            bool missingOk = !edMissing.CanSubmit
                && edMissing.IsMissingRequired(MilkTeaRequiredGroup.Sugar)
                && !edMissing.IsMissingRequired(MilkTeaRequiredGroup.Size);

            // Cộng, trừ, đặt số phần topping: chặn quá MaxPerCup, chặn topping hết, chặn size hết; giá khu vực 2 cho cả size + topping.
            ed2.SelectSize("ITEM-L"); // 42,000
            bool sizeOutBlocked = !ed2.SelectSize("ITEM-XL");
            bool topOutBlocked = !ed2.IncrementTopping("TOP-OUT") && !ed2.SetToppingQuantity("TOP-OUT", 1);
            bool maxOk = ed2.SetToppingQuantity("TOP-JELLY", 2)
                && !ed2.IncrementTopping("TOP-JELLY")
                && !ed2.SetToppingQuantity("TOP-JELLY", 3)
                && ed2.DecrementTopping("TOP-JELLY")
                && ed2.GetToppingQuantity("TOP-JELLY") == 1;
            ed2.SetToppingQuantity("TOP-JELLY", 0);
            ed2.SetToppingQuantity("TOP-PEARL", 2); // 6,000 * 2 = 12,000 -> 54,000/ly
            ed2.SetCupCount(2m); // 108,000
            bool areaPriceOk = ed2.UnitPrice == 54000m && ed2.LineTotal == 108000m;

            Check("Trà sữa [MilkTeaCupEditor]: chọn sẵn mặc định, đổi mức còn bán khi mặc định hết, thiếu nhóm bắt buộc, chặn MaxPerCup/món hết và đúng giá khu vực",
                preselectOk && fallbackOk && missingOk && sizeOutBlocked && topOutBlocked && maxOk && areaPriceOk,
                SingleLine("pre=" + preselectOk + ", fb=" + fallbackOk + ", miss=" + missingOk
                    + ", outSz=" + sizeOutBlocked + ", outTop=" + topOutBlocked + ", max=" + maxOk + ", area2=" + ed2.UnitPrice + "/" + ed2.LineTotal));
        }

        private static void MilkTeaMenuBuilderUnitTests()
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog();
            var raw = new List<ServiceMenuItem>
            {
                new ServiceMenuItem { Id = "ITEM-M", Code = "TSM", Name = "Trà sữa truyền thống (M)", GroupId = "G-TS", SellPrice = 30000m, SellPrice2 = 34000m, Status = 30 },
                new ServiceMenuItem { Id = "ITEM-L", Code = "TSL", Name = "Trà sữa truyền thống (L)", GroupId = "G-OTHER", SellPrice = 38000m, SellPrice2 = 34000m, Status = 30 },
                new ServiceMenuItem { Id = "TOP-PEARL", Code = "TP1", Name = "Trân châu", GroupId = "G-TOP", SellPrice = 5000m, SellPrice2 = 6000m, Status = 30 },
                new ServiceMenuItem { Id = "CAKE-1", Code = "BQ1", Name = "Bánh quy", GroupId = "G-FOOD", SellPrice = 20000m, SellPrice2 = 22000m, Status = 30 }
            };

            // Catalog rỗng trả nguyên danh sách cũ.
            List<ServiceMenuItem> unchanged = MilkTeaMenuBuilder.Build(raw, new MilkTeaCatalogSnapshot());
            bool emptyOk = unchanged.Count == raw.Count && unchanged.Exists(x => x.Id == "ITEM-M") && unchanged.Exists(x => x.Id == "TOP-PEARL");

            // Bỏ size & topping, giữ món thường, thêm món gốc (nhóm của size mặc định, giá thấp nhất từng mức).
            List<ServiceMenuItem> built = MilkTeaMenuBuilder.Build(raw, cat);
            ServiceMenuItem mtItem = built.Find(x => x.IsMilkTeaProduct && x.MilkTeaProductId == "MT-1");
            bool hiddenOk = built.Count == 2
                && !built.Exists(x => x.Id == "ITEM-M" || x.Id == "ITEM-L" || x.Id == "TOP-PEARL")
                && built.Exists(x => x.Id == "CAKE-1")
                && mtItem != null && mtItem.GroupId == "G-TS"
                && mtItem.SellPrice == 30000m && mtItem.SellPrice2 == 34000m;

            // Giá hiện "từ 30,000" khi các size khác giá; cùng giá ở mức 2 hiện "34,000".
            string priceL1 = MilkTeaMenuBuilder.FormatPriceText(mtItem, "1", 0);
            string priceL2 = MilkTeaMenuBuilder.FormatPriceText(mtItem, "2", 0);

            // Tìm theo tên món gốc, tên size, mã size đều ra món gốc; khớp đúng mã size trả đúng ProductId size.
            List<ServiceMenuItem> findByParent = ServiceOrderItemRules.FilterItems(built, null, "", "truyen thong");
            List<ServiceMenuItem> findBySizeCode = ServiceOrderItemRules.FilterItems(built, null, "", "TSL");
            string exactL = MilkTeaMenuBuilder.MatchExactSizeProductId(mtItem, "tsl");
            string partial = MilkTeaMenuBuilder.MatchExactSizeProductId(mtItem, "TS");

            Check("Trà sữa [MilkTeaMenuBuilder]: ẩn size và topping, gom món gốc đúng nhóm/giá 'từ 30,000', tìm theo mã size ra đúng size, catalog rỗng giữ nguyên",
                emptyOk && hiddenOk && priceL1 == "từ 30,000" && priceL2 == "34,000"
                && findByParent.Count == 1 && findBySizeCode.Count == 1
                && exactL == "ITEM-L" && partial == null,
                SingleLine("built=" + built.Count + ", p1=" + priceL1 + ", p2=" + priceL2 + ", exact=" + (exactL ?? "")));
        }

        private static void MilkTeaCupDialogsUiTests()
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog(sugarHasDefault: true, defaultSizeOutOfStock: false, extraToppings: 10);
            MilkTeaProduct prod = cat.Products[0];
            MilkTeaOption sugar50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
            MilkTeaOption iceLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

            // [B1] Hai hộp Desktop và Cảm ứng thao tác thật cùng lựa chọn (Size L 38k + 50% đường + Ít đá + Trân châu x2 + 3 ly) ra cùng số tiền 48,000 / 144,000.
            decimal desktopUnit = 0m, desktopTotal = 0m, touchUnit = 0m, touchTotal = 0m;
            string desktopConfirmText = "", touchConfirmText = "";
            bool desktopOutAndMaxOk = false, desktopLayoutOk = false;
            bool touchOutAndMaxOk = false, touchMinHeightOk = false;
            int minMeasuredTouchH = int.MaxValue;
            int expectedMinTouchH = 48;

            var dEditor = new MilkTeaCupEditor(cat, prod, null, null, "1", 1m);
            using (var dlg = new MilkTeaCupDialog(dEditor))
            {
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.Location = new Point(-32000, -32000);
                dlg.Show();
                Application.DoEvents();

                FlatButton szOutBtn = dlg.FindSizeButtonForTest("ITEM-XL");
                FlatButton topOutPlus = dlg.FindToppingPlusButtonForTest("TOP-OUT");
                Label topOutName = dlg.FindToppingNameLabelForTest("TOP-OUT");
                FlatButton jellyPlus = dlg.FindToppingPlusButtonForTest("TOP-JELLY");
                jellyPlus.PerformClick();
                jellyPlus.PerformClick();
                bool jellyDisabledAtMax = !jellyPlus.Enabled;
                dlg.FindToppingMinusButtonForTest("TOP-JELLY").PerformClick();
                dlg.FindToppingMinusButtonForTest("TOP-JELLY").PerformClick();

                desktopOutAndMaxOk = szOutBtn != null && !szOutBtn.Enabled && szOutBtn.Text.Contains("Hết")
                    && topOutPlus != null && !topOutPlus.Enabled
                    && topOutName != null && topOutName.Text.Contains("Hết")
                    && jellyDisabledAtMax;

                dlg.FindSizeButtonForTest("ITEM-L").PerformClick();
                dlg.FindSugarButtonForTest(sugar50.Id).PerformClick();
                dlg.FindIceButtonForTest(iceLess.Id).PerformClick();
                dlg.FindToppingPlusButtonForTest("TOP-PEARL").PerformClick();
                dlg.FindToppingPlusButtonForTest("TOP-PEARL").PerformClick();
                dlg.QtyBoxForTest.Value = 3m;
                Application.DoEvents();

                desktopUnit = dlg.EditorForTest.UnitPrice;
                desktopTotal = dlg.EditorForTest.LineTotal;
                desktopConfirmText = dlg.ConfirmButtonForTest.Text;
                desktopLayoutOk = dlg.Height <= 728
                    && dlg.ToppingsScrollPanelForTest.AutoScroll
                    && dlg.FooterForTest.Bottom <= dlg.ClientSize.Height;
                dlg.Close();
            }

            var tEditor = new MilkTeaCupEditor(cat, prod, null, null, "1", 1m);
            using (var tdlg = new TouchMilkTeaCupDialog(tEditor))
            {
                tdlg.SuppressPopup = true;
                tdlg.WindowState = FormWindowState.Normal;
                tdlg.StartPosition = FormStartPosition.Manual;
                tdlg.Size = new Size(1366, 768);
                tdlg.Location = new Point(-32000, -32000);
                tdlg.Show();
                Application.DoEvents();

                expectedMinTouchH = (int)Math.Floor(48f * tdlg.DeviceDpi / 96f);
                List<TouchButton> allTouchBtns = tdlg.CollectVisibleButtonsForTest();
                touchMinHeightOk = allTouchBtns.Count > 0;
                for (int i = 0; i < allTouchBtns.Count; i++)
                {
                    if (allTouchBtns[i].Height < minMeasuredTouchH)
                        minMeasuredTouchH = allTouchBtns[i].Height;
                    if (allTouchBtns[i].Height < expectedMinTouchH)
                        touchMinHeightOk = false;
                }

                TouchButton tSzOut = tdlg.FindSizeButtonForTest("ITEM-XL");
                TouchButton tTopOutPlus = tdlg.FindToppingPlusButtonForTest("TOP-OUT");
                TouchButton tTopOutName = tdlg.FindToppingNameButtonForTest("TOP-OUT");
                TouchButton tJellyPlus = tdlg.FindToppingPlusButtonForTest("TOP-JELLY");
                tJellyPlus.PerformClick();
                tJellyPlus.PerformClick();
                bool tJellyMax = !tJellyPlus.Enabled;
                tdlg.FindToppingMinusButtonForTest("TOP-JELLY").PerformClick();
                tdlg.FindToppingMinusButtonForTest("TOP-JELLY").PerformClick();
                touchOutAndMaxOk = tSzOut != null && !tSzOut.Enabled && tSzOut.Text.Contains("Hết")
                    && tTopOutPlus != null && !tTopOutPlus.Enabled
                    && tTopOutName != null && tTopOutName.Text.Contains("Hết")
                    && tJellyMax;

                tdlg.FindSizeButtonForTest("ITEM-L").PerformClick();
                tdlg.FindSugarButtonForTest(sugar50.Id).PerformClick();
                tdlg.FindIceButtonForTest(iceLess.Id).PerformClick();
                tdlg.FindToppingPlusButtonForTest("TOP-PEARL").PerformClick();
                tdlg.FindToppingPlusButtonForTest("TOP-PEARL").PerformClick();
                TouchNumpadDialog.PromptOverrideForTest = delegate { return 3m; };
                try { tdlg.QtyButtonForTest.PerformClick(); }
                finally { TouchNumpadDialog.PromptOverrideForTest = null; }
                Application.DoEvents();

                touchUnit = tdlg.EditorForTest.UnitPrice;
                touchTotal = tdlg.EditorForTest.LineTotal;
                touchConfirmText = tdlg.ConfirmButtonForTest.Text;
                tdlg.Close();
            }

            Check("Trà sữa [B1 / Hai hộp chọn ly]: desktop và cảm ứng cùng lựa chọn ra cùng tiền (48,000 / 144,000), nhãn nút Thêm đúng, chặn Hết và MaxPerCup",
                desktopUnit == 48000m && touchUnit == 48000m
                && desktopTotal == 144000m && touchTotal == 144000m
                && desktopConfirmText == "Thêm vào đơn 144,000" && touchConfirmText == "Thêm vào đơn 144,000"
                && desktopOutAndMaxOk && touchOutAndMaxOk && desktopLayoutOk,
                SingleLine("desk=" + desktopUnit + "/" + desktopTotal + " [" + desktopConfirmText + "], touch=" + touchUnit + "/" + touchTotal));

            Check("Trà sữa [Chiều cao nút cảm ứng]: mọi TouchButton trên hộp chọn ly cảm ứng cao >= 48px nhân theo DPI",
                touchMinHeightOk, SingleLine("minH=" + minMeasuredTouchH + ", req=" + expectedMinTouchH));

            // Thiếu nhóm bắt buộc: nút Thêm mờ và viền nhóm Đường bật; chọn Đường xong thì bật lại; chế độ sửa ghi "Lưu".
            MilkTeaCatalogSnapshot catMiss = BuildDialogTestCatalog(sugarHasDefault: false);
            bool desktopMissingOk, touchMissingOk, editButtonTextOk;
            using (var dlg = new MilkTeaCupDialog(new MilkTeaCupEditor(catMiss, catMiss.Products[0], null, null, "1", 1m)))
            {
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.Location = new Point(-32000, -32000);
                dlg.Show();
                Application.DoEvents();
                bool beforeDis = !dlg.ConfirmButtonForTest.Enabled && dlg.IsSugarGroupHighlightedForTest;
                dlg.FindSugarButtonForTest(sugar50.Id).PerformClick();
                Application.DoEvents();
                bool afterEn = dlg.ConfirmButtonForTest.Enabled && !dlg.IsSugarGroupHighlightedForTest;
                desktopMissingOk = beforeDis && afterEn;
                dlg.Close();
            }
            using (var tdlg = new TouchMilkTeaCupDialog(new MilkTeaCupEditor(catMiss, catMiss.Products[0], null, null, "1", 1m)))
            {
                tdlg.SuppressPopup = true;
                tdlg.WindowState = FormWindowState.Normal;
                tdlg.Size = new Size(1366, 768);
                tdlg.StartPosition = FormStartPosition.Manual;
                tdlg.Location = new Point(-32000, -32000);
                tdlg.Show();
                Application.DoEvents();
                bool beforeDis = !tdlg.ConfirmButtonForTest.Enabled && tdlg.IsSugarGroupHighlightedForTest;
                tdlg.FindSugarButtonForTest(sugar50.Id).PerformClick();
                Application.DoEvents();
                bool afterEn = tdlg.ConfirmButtonForTest.Enabled && !tdlg.IsSugarGroupHighlightedForTest;
                touchMissingOk = beforeDis && afterEn;
                tdlg.Close();
            }
            var editChoice = new MilkTeaCupChoice
            {
                Product = prod, Size = prod.Sizes[0], SugarOption = sugar50, IceOption = iceLess, CupCount = 1m
            };
            using (var edDesk = new MilkTeaCupDialog(new MilkTeaCupEditor(cat, prod, null, editChoice, "1", 1m)))
            using (var edTouch = new TouchMilkTeaCupDialog(new MilkTeaCupEditor(cat, prod, null, editChoice, "1", 1m)))
            {
                editButtonTextOk = edDesk.ConfirmButtonForTest.Text == "Lưu" && edTouch.ConfirmButtonForTest.Text == "Lưu";
            }

            Check("Trà sữa [Nhóm bắt buộc & Sửa ly]: thiếu Đường thì nút Thêm mờ và tô viền nhóm trên cả 2 hộp, chọn xong bật lại; khi sửa nút ghi 'Lưu'",
                desktopMissingOk && touchMissingOk && editButtonTextOk,
                SingleLine("desk=" + desktopMissingOk + ", touch=" + touchMissingOk + ", editLbl=" + editButtonTextOk));
        }

        private static void MilkTeaPreviewAndRemoteTests(string sourceDb)
        {
            WithClonedMilkTeaDb(sourceDb, "dialogs", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                var admin = new UserSession
                {
                    UserId = "selftest-mtd-admin",
                    UserName = "mtd_admin",
                    DisplayName = "Admin MTD",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;

                // 1. Đăng ký xem trước màn hình trên DB chưa có _TRASUA.FDB -> dựng đủ 3 hộp bằng dữ liệu mẫu, không tạo tệp phụ.
                bool previewOk;
                using (Form f1 = ScreenFactory.Create("tra-sua-chon-ly", admin))
                using (Form f2 = ScreenFactory.Create("cam-ung-chon-ly", admin))
                using (Form f3 = ScreenFactory.Create("tra-sua-khai-bao", admin))
                {
                    previewOk = f1 is MilkTeaCupDialog && f2 is TouchMilkTeaCupDialog && f3 is MilkTeaConfigDialog
                        && !MilkTeaStore.Exists(db);
                }
                Check("Trà sữa [Preview]: đăng ký tra-sua-chon-ly, cam-ung-chon-ly, tra-sua-khai-bao dựng được bằng dữ liệu mẫu khi CSDL chưa khai báo",
                    previewOk, SingleLine("exists=" + MilkTeaStore.Exists(db)));

                // 2. Tạo món trà sữa, kiểm chặn gọi từ điện thoại order và tích hợp trên ServiceOrderView (ẩn topping con, tắt sửa/xóa món gốc).
                string tag = "MTD-" + Guid.NewGuid().ToString("N").Substring(0, 6);
                string storeId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string groupId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));
                string whId = DbHelper.NewId();
                string areaId = DbHelper.NewId();
                string tbId = DbHelper.NewId();
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)",
                    "@I", whId, "@N", "Kho " + tag, "@S", storeId);
                InsertOrderTestArea(db, areaId, "KV " + tag, whId, "1");
                InsertOrderTestTable(db, tbId, "B-" + tag, areaId);

                string idSzM = DbHelper.NewId();
                string idSzL = DbHelper.NewId();
                string idTop = DbHelper.NewId();
                string idCombo = DbHelper.NewId();
                string idNormal = DbHelper.NewId();
                InsertOrderTestItem(db, idSzM, unitId, groupId, "1", tag + "-M", "Trà sữa M " + tag, 30000m, 34000m, 10000m);
                InsertOrderTestItem(db, idSzL, unitId, groupId, "1", tag + "-L", "Trà sữa L " + tag, 38000m, 42000m, 12000m);
                InsertOrderTestItem(db, idTop, unitId, groupId, "0", tag + "-TC", "Trân châu " + tag, 5000m, 6000m, 1500m);
                InsertOrderTestItem(db, idCombo, unitId, groupId, "4", tag + "-CB", "Combo " + tag, 45000m, 45000m, 12000m);
                InsertOrderTestItem(db, idNormal, unitId, groupId, "0", tag + "-NM", "Bánh " + tag, 20000m, 20000m, 8000m);
                InsertOrderTestRecipe(db, idCombo, idNormal, 1m);

                var mtSvc = new MilkTeaService(db, isMilkTeaEnabled: true);
                string topErr;
                mtSvc.SaveToppings(new List<MilkTeaTopping> { new MilkTeaTopping { ProductId = idTop, MaxPerCup = 3 } }, out topErr, admin);
                MilkTeaProductSaveResult savedProd = mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa gốc " + tag,
                    UsesSugar = true,
                    UsesIce = true,
                    Sizes = new List<MilkTeaSize>
                    {
                        new MilkTeaSize { ProductId = idSzM, SizeName = "M", IsDefault = true },
                        new MilkTeaSize { ProductId = idSzL, SizeName = "L" }
                    },
                    ToppingProductIds = new List<string> { idTop }
                }, admin);

                string remoteBlocked = MilkTeaMenuBuilder.CheckRemoteOrderProductBlocked(db, idSzM, isMilkTeaEnabled: true);
                string remoteNormal = MilkTeaMenuBuilder.CheckRemoteOrderProductBlocked(db, idNormal, isMilkTeaEnabled: true);
                string remoteFnb = MilkTeaMenuBuilder.CheckRemoteOrderProductBlocked(db, idSzM, isMilkTeaEnabled: false);
                Check("Trà sữa [Remote Q1]: điện thoại order chặn món là size trà sữa với câu 'Món này gọi tại quầy', món thường và bản FnB không bị chặn",
                    remoteBlocked == "Món này gọi tại quầy" && remoteNormal == null && remoteFnb == null,
                    SingleLine("size=" + (remoteBlocked ?? "null") + ", normal=" + (remoteNormal ?? "null") + ", fnb=" + (remoteFnb ?? "null")));

                // 3. Màn bán Desktop: nạp món ẩn size/topping, tắt sửa/xóa món gốc ở menu chuột phải, lưới đơn ẩn topping con nhưng giữ con combo thường.
                var ts = new TableService(admin);
                ServiceOpResult opened = ts.OpenTable(tbId);
                MilkTeaCatalogSnapshot cat = mtSvc.LoadCatalog(forSale: true);
                MilkTeaProduct mtProd = cat.Products.Find(p => p.Id == savedProd.SavedId);
                MilkTeaOption s50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
                MilkTeaOption iLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");
                ts.AddCup(opened.Bill.Id, tbId, new MilkTeaCupChoice
                {
                    Product = mtProd,
                    Size = mtProd.Sizes.Find(s => s.ProductId == idSzL),
                    SugarOption = s50,
                    IceOption = iLess,
                    Toppings = new List<MilkTeaToppingChoice> { new MilkTeaToppingChoice { Topping = cat.Toppings[0], Quantity = 2 } },
                    CupCount = 1m
                });
                ts.AddItem(opened.Bill.Id, tbId, idCombo, 1m);

                using (var host = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), Size = new Size(1366, 768) })
                using (var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true, MilkTeaEnabledOverrideForTest = true })
                {
                    view.TableMapForTest.StopAutoRefresh();
                    host.Controls.Add(view);
                    host.Show();
                    view.ReloadAll();
                    TableTileButton tile = view.TableMapForTest.FindTileForTest(tbId);
                    if (tile != null)
                        tile.PerformClick();
                    view.MenuPickerForTest.SelectProductById(savedProd.SavedId);
                    Application.DoEvents();

                    ServiceMenuItem pickedParent = view.MenuPickerForTest.SelectedItem;
                    bool menuHasParent = pickedParent != null && pickedParent.IsMilkTeaProduct;

                    bool editDisabled = false, recycleDisabled = false, permDelDisabled = false;
                    ThemedContextMenu pm = view.ProductMenuForTest;
                    pm.Show(view.MenuPickerForTest.ProductGridForTest, new Point(4, 4));
                    Application.DoEvents();
                    foreach (ToolStripItem mi in pm.Items)
                    {
                        if (mi.Text == "Chỉnh sửa") editDisabled = !mi.Enabled;
                        else if (mi.Text == "Chuyển thùng rác") recycleDisabled = !mi.Enabled;
                        else if (mi.Text == "Xóa khỏi hệ thống") permDelDisabled = !mi.Enabled;
                    }
                    pm.Close();

                    // Lưới đơn thật: 1 ly (cha, không hiện dòng topping con riêng) + 1 combo thường (cha + 1 dòng con) = đúng 3 dòng.
                    DataGridView dg = view.DetailGridForTest;
                    int gridRows = dg.Rows.Count;
                    string cupName = gridRows > 0 ? Convert.ToString(dg.Rows[0].Cells["colItemName"].Value ?? "") : "";
                    string cupNote = gridRows > 0 ? Convert.ToString(dg.Rows[0].Cells["colNote"].Value ?? "") : "";
                    bool hasComboChildRow = gridRows == 3 && Convert.ToString(dg.Rows[2].Cells["colItemName"].Value ?? "").Contains("↳");

                    Check("Trà sữa [Màn bán Desktop]: nạp món gốc, tắt sửa/xóa mặt hàng trên món gốc ở menu chuột phải, lưới đơn ẩn topping con và giữ con combo thường",
                        menuHasParent && editDisabled && recycleDisabled && permDelDisabled
                        && gridRows == 3 && cupName.Contains("Trà sữa L") && cupNote.Contains("Trân châu") && hasComboChildRow,
                        SingleLine("parent=" + menuHasParent + ", dis=" + editDisabled + "/" + recycleDisabled + "/" + permDelDisabled
                            + ", rows=" + gridRows + ", cup=" + cupName + ", note=" + cupNote + ", comboChild=" + hasComboChildRow
                            + ", r1=" + (gridRows > 1 ? Convert.ToString(dg.Rows[1].Cells["colItemName"].Value) : "") + ", r2=" + (gridRows > 2 ? Convert.ToString(dg.Rows[2].Cells["colItemName"].Value) : "")));
                    host.Close();
                }
            });
        }
    }
}
