using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.MilkTea;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static bool RunMilkTeaFix0aCheck(out string detail)
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog();
            MilkTeaProduct prod = cat.Products[0];
            MilkTeaOption sugar50 = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Sugar && o.Name == "50%");
            MilkTeaOption iceLess = cat.Options.Find(o => o.Group == MilkTeaOptionGroupKind.Ice && o.Name == "Ít đá");

            // 1. Size cũ đang Hết: giữ nguyên (không đổi sang mặc định), chặn Lưu, nêu tên size; đổi sang size còn bán thì bật lại.
            var outSizeChoice = new MilkTeaCupChoice
            {
                Product = prod,
                Size = prod.Sizes.Find(s => s.ProductId == "ITEM-XL"),
                SugarOption = sugar50,
                IceOption = iceLess,
                CupCount = 1m
            };
            var edOutSz = new MilkTeaCupEditor(cat, prod, null, outSizeChoice, "1", 1m);
            bool outSzKept = edOutSz.SelectedSize != null && edOutSz.SelectedSize.ProductId == "ITEM-XL"
                && !edOutSz.CanSubmit && (edOutSz.ValidationError ?? "").Contains("XL")
                && edOutSz.GetSizeStatusBadge(edOutSz.SelectedSize) == "Hết";
            edOutSz.SelectSize("ITEM-M");
            bool outSzRecovered = edOutSz.CanSubmit;

            // 2. Size cũ không còn bán / đã gỡ khỏi món: thêm vào danh sách hiển thị với nhãn "Không còn bán", giữ nguyên, chặn Lưu.
            var removedSizeChoice = new MilkTeaCupChoice
            {
                Product = prod,
                Size = new MilkTeaSize { ProductId = "ITEM-OLD", SizeName = "XXL", ProductName = "Size XXL cũ", Price = 49000m, IsAvailable = false },
                SugarOption = sugar50,
                IceOption = iceLess,
                CupCount = 1m
            };
            var edRemSz = new MilkTeaCupEditor(cat, prod, null, removedSizeChoice, "1", 1m);
            bool remSzKept = edRemSz.SelectedSize != null && edRemSz.SelectedSize.ProductId == "ITEM-OLD"
                && edRemSz.Sizes.Count == 4 && edRemSz.GetSizeStatusBadge(edRemSz.SelectedSize) == "Không còn bán"
                && !edRemSz.CanSubmit && (edRemSz.ValidationError ?? "").Contains("XXL");
            edRemSz.SelectSize("ITEM-L");
            bool remSzRecovered = edRemSz.CanSubmit;

            // 3. Topping cũ đang Hết, topping đã gỡ khỏi món, và topping vượt MaxPerCup (4 > 2): giữ nguyên số phần, không tăng được, giảm được, về hợp lệ thì Lưu bật lại.
            var topChoice = new MilkTeaCupChoice
            {
                Product = prod,
                Size = prod.Sizes[0],
                SugarOption = sugar50,
                IceOption = iceLess,
                Toppings = new List<MilkTeaToppingChoice>
                {
                    new MilkTeaToppingChoice { Topping = cat.Toppings.Find(t => t.ProductId == "TOP-OUT"), Quantity = 2 },
                    new MilkTeaToppingChoice { Topping = new MilkTeaTopping { ProductId = "TOP-GONE", ProductName = "Trân châu đen", Price = 6000m, IsAvailable = false }, Quantity = 1 },
                    new MilkTeaToppingChoice { Topping = cat.Toppings.Find(t => t.ProductId == "TOP-JELLY"), Quantity = 4 }
                },
                CupCount = 1m
            };
            var edTop = new MilkTeaCupEditor(cat, prod, null, topChoice, "1", 1m);
            bool topKept = edTop.GetToppingQuantity("TOP-OUT") == 2
                && edTop.GetToppingQuantity("TOP-GONE") == 1
                && edTop.GetToppingQuantity("TOP-JELLY") == 4
                && !edTop.CanSubmit
                && !edTop.CanIncreaseTopping("TOP-OUT") && !edTop.IncrementTopping("TOP-OUT")
                && !edTop.CanIncreaseTopping("TOP-GONE") && !edTop.IncrementTopping("TOP-GONE")
                && !edTop.CanIncreaseTopping("TOP-JELLY") && !edTop.IncrementTopping("TOP-JELLY")
                && edTop.CanDecreaseTopping("TOP-OUT") && edTop.CanDecreaseTopping("TOP-GONE") && edTop.CanDecreaseTopping("TOP-JELLY");

            bool topDecOk = edTop.DecrementTopping("TOP-OUT") && edTop.GetToppingQuantity("TOP-OUT") == 1
                && edTop.DecrementTopping("TOP-OUT") && edTop.GetToppingQuantity("TOP-OUT") == 0
                && !edTop.CanSubmit && (edTop.ValidationError ?? "").Contains("Trân châu đen")
                && edTop.DecrementTopping("TOP-GONE") && edTop.GetToppingQuantity("TOP-GONE") == 0
                && !edTop.CanSubmit && (edTop.ValidationError ?? "").Contains("Thạch dừa")
                && edTop.DecrementTopping("TOP-JELLY") && edTop.GetToppingQuantity("TOP-JELLY") == 3 && !edTop.CanSubmit
                && edTop.DecrementTopping("TOP-JELLY") && edTop.GetToppingQuantity("TOP-JELLY") == 2 && edTop.CanSubmit;

            // 4. Đường, đá cũ không còn trong danh mục: để trống (không tự lấy mặc định 100% / Đá thường), chặn Lưu; chọn lại thì bật.
            var oldOptChoice = new MilkTeaCupChoice
            {
                Product = prod,
                Size = prod.Sizes[0],
                SugarOption = new MilkTeaOption { Id = "S-OLD", Group = MilkTeaOptionGroupKind.Sugar, Name = "25%" },
                IceOption = new MilkTeaOption { Id = "I-OLD", Group = MilkTeaOptionGroupKind.Ice, Name = "Đá xay" },
                CupCount = 1m
            };
            var edOpt = new MilkTeaCupEditor(cat, prod, null, oldOptChoice, "1", 1m);
            bool oldOptEmpty = edOpt.SelectedSugar == null && edOpt.SelectedIce == null && !edOpt.CanSubmit;
            edOpt.SelectSugar(sugar50.Id);
            edOpt.SelectIce(iceLess.Id);
            bool oldOptRecovered = edOpt.CanSubmit;

            detail = SingleLine("outSz=" + outSzKept + "/" + outSzRecovered + ", remSz=" + remSzKept + "/" + remSzRecovered
                + ", top=" + topKept + "/" + topDecOk + ", opt=" + oldOptEmpty + "/" + oldOptRecovered);
            return outSzKept && outSzRecovered && remSzKept && remSzRecovered && topKept && topDecOk && oldOptEmpty && oldOptRecovered;
        }

        private static bool RunMilkTeaFix0bCheck(string sourceDb, out string detail)
        {
            bool deskOk = false, touchOk = false;
            WithClonedMilkTeaDb(sourceDb, "fix0b", (db, tempDir) =>
            {
                ConfigureOrderTestConfig(db);
                var admin = new UserSession
                {
                    UserId = "st-0b", UserName = "st0b", DisplayName = "Admin 0b",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = admin;
                string storeId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30")));
                string unitId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30")));
                string groupId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null, "SELECT FIRST 1 ID FROM DNHOMMATHANG WHERE STATUS = 30 AND COALESCE(DLOAIDOID, '1') = '1'")));
                string whId = DbHelper.NewId(), areaId = DbHelper.NewId(), tbId = DbHelper.NewId();
                BookingExec(db, "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, CHOPHEPAMKHO, USERCREATEDID, TIMECREATED) VALUES (@I, 'Kho 0b', 30, @S, 30, 'selftest', CURRENT_TIMESTAMP)", "@I", whId, "@S", storeId);
                InsertOrderTestArea(db, areaId, "KV 0b", whId, "1");
                InsertOrderTestTable(db, tbId, "B-0b", areaId);
                string idSzL = DbHelper.NewId();
                InsertOrderTestItem(db, idSzL, unitId, groupId, "1", "F0BL", "Trà sữa L 0b", 38000m, 42000m, 12000m);

                var mtSvc = new MilkTeaService(db, isMilkTeaEnabled: true);
                mtSvc.SaveProduct(new MilkTeaProduct
                {
                    Name = "Trà sữa 0b", UsesSugar = true, UsesIce = true,
                    Sizes = new List<MilkTeaSize> { new MilkTeaSize { ProductId = idSzL, SizeName = "L", IsDefault = true } }
                }, admin);

                var ts = new TableService(admin);
                ServiceOpResult open = ts.OpenTable(tbId);
                ts.AddItem(open.Bill.Id, tbId, idSzL, 2m, 38000m, null, null, "ghi chú cũ 0b");
                ServiceOrderHeader bill = ts.LoadBill(open.Bill.Id);

                // Desktop: LoadCupChoice trả null -> vẫn mở ở chế độ SỬA (nút "Lưu"), size = line.ProductId, SL = 2, note = cũ, đường/đá trống.
                MilkTeaCupEditor capturedDesk = null;
                MilkTeaCupDialog.PromptOverrideForTest = delegate (MilkTeaCupEditor ed) { capturedDesk = ed; return null; };
                try
                {
                    using (var host = new Form { StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000), Size = new Size(1366, 768) })
                    using (var view = new ServiceOrderView(admin) { Dock = DockStyle.Fill, SuppressPopup = true, MilkTeaEnabledOverrideForTest = true })
                    {
                        view.TableMapForTest.StopAutoRefresh();
                        view.LoadCupChoiceOverrideForTest = delegate { return null; };
                        host.Controls.Add(view);
                        host.Show();
                        view.ReloadAll();
                        TableTileButton tile = view.TableMapForTest.FindTileForTest(tbId);
                        if (tile != null) tile.PerformClick();
                        if (view.DetailGridForTest.Rows.Count > 0)
                            view.DetailGridForTest.CurrentCell = view.DetailGridForTest.Rows[0].Cells[0];
                        Application.DoEvents();
                        view.EditSelectedCup();
                        host.Close();
                    }
                }
                finally { MilkTeaCupDialog.PromptOverrideForTest = null; }

                if (capturedDesk != null)
                {
                    using (var dlg = new MilkTeaCupDialog(capturedDesk))
                    {
                        deskOk = capturedDesk.IsEditMode && dlg.ConfirmButtonForTest.Text == "Lưu"
                            && capturedDesk.SelectedSize != null && capturedDesk.SelectedSize.ProductId == idSzL
                            && capturedDesk.CupCount == 2m && capturedDesk.CustomerNote == "ghi chú cũ 0b"
                            && capturedDesk.SelectedSugar == null && capturedDesk.SelectedIce == null
                            && !capturedDesk.CanSubmit;
                    }
                }

                // Touch: LoadCupChoice trả null -> mở ở chế độ SỬA (nút "Lưu"), đúng size, SL, note, đường/đá trống.
                MilkTeaCupEditor capturedTouch = null;
                TouchMilkTeaCupDialog.PromptOverrideForTest = delegate (MilkTeaCupEditor ed) { capturedTouch = ed; return null; };
                try
                {
                    ServiceTableInfo tbl = ts.LoadTables().Find(t => t.Id == tbId);
                    using (var tf = new TouchOrderForm(admin, ts, tbl, bill) { SuppressPopup = true, MilkTeaEnabledOverrideForTest = true })
                    {
                        tf.LoadCupChoiceOverrideForTest = delegate { return null; };
                        tf.WindowState = FormWindowState.Normal;
                        tf.StartPosition = FormStartPosition.Manual;
                        tf.Location = new Point(-32000, -32000);
                        tf.Size = new Size(1366, 768);
                        tf.Show();
                        tf.LineGridForTest.TapItemByIndexForTest(0);
                        Application.DoEvents();
                        tf.EditSelectedCup();
                        tf.Close();
                    }
                }
                finally { TouchMilkTeaCupDialog.PromptOverrideForTest = null; }

                if (capturedTouch != null)
                {
                    using (var tdlg = new TouchMilkTeaCupDialog(capturedTouch))
                    {
                        touchOk = capturedTouch.IsEditMode && tdlg.ConfirmButtonForTest.Text == "Lưu"
                            && capturedTouch.SelectedSize != null && capturedTouch.SelectedSize.ProductId == idSzL
                            && capturedTouch.CupCount == 2m && capturedTouch.CustomerNote == "ghi chú cũ 0b"
                            && capturedTouch.SelectedSugar == null && capturedTouch.SelectedIce == null
                            && !capturedTouch.CanSubmit;
                    }
                }
            });
            detail = SingleLine("desk=" + deskOk + ", touch=" + touchOk);
            return deskOk && touchOk;
        }

        private static bool RunMilkTeaFix0cCheck(out string detail)
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog();
            MilkTeaProduct prod = cat.Products[0];
            bool deskOk, touchOk;
            using (var dlg = new MilkTeaCupDialog(new MilkTeaCupEditor(cat, prod, null, null, "1", 1m), canViewPrice: false))
            {
                string szM = dlg.FindSizeButtonForTest("ITEM-M").Text;
                string szL = dlg.FindSizeButtonForTest("ITEM-L").Text;
                string topP = dlg.FindToppingNameLabelForTest("TOP-PEARL").Text;
                deskOk = szM == "M" && szL == "L" && !topP.Contains("5,000")
                    && !dlg.UnitPriceLabelForTest.Visible && string.IsNullOrEmpty(dlg.UnitPriceLabelForTest.Text)
                    && dlg.ConfirmButtonForTest.Text == "Thêm vào đơn";
            }
            using (var tdlg = new TouchMilkTeaCupDialog(new MilkTeaCupEditor(cat, prod, null, null, "1", 1m), canViewPrice: false))
            {
                string szM = tdlg.FindSizeButtonForTest("ITEM-M").Text;
                string szL = tdlg.FindSizeButtonForTest("ITEM-L").Text;
                string topP = tdlg.FindToppingNameButtonForTest("TOP-PEARL").Text;
                touchOk = szM == "M" && szL == "L" && !topP.Contains("5,000")
                    && !tdlg.UnitPriceLabelForTest.Visible && string.IsNullOrEmpty(tdlg.UnitPriceLabelForTest.Text)
                    && tdlg.ConfirmButtonForTest.Text == "Thêm vào đơn";
            }
            detail = SingleLine("desk=" + deskOk + ", touch=" + touchOk);
            return deskOk && touchOk;
        }

        private static bool RunMilkTeaFix0dCheck(out string detail)
        {
            MilkTeaCatalogSnapshot cat = BuildDialogTestCatalog();
            MilkTeaProduct prod = cat.Products[0];
            bool rowColorChanged, minusColorChanged, qtyColorChanged;
            using (var dlg = new MilkTeaCupDialog(new MilkTeaCupEditor(cat, prod, null, null, "1", 1m)))
            {
                dlg.StartPosition = FormStartPosition.Manual;
                dlg.Location = new Point(-32000, -32000);
                dlg.Show();
                Application.DoEvents();

                Panel rowPnl = dlg.FindToppingRowPanelForTest("TOP-PEARL");
                FlatButton btnMinus = dlg.FindToppingMinusButtonForTest("TOP-PEARL");
                FlatButton btnPlus = dlg.FindToppingPlusButtonForTest("TOP-PEARL");
                Label lblQty = dlg.FindToppingQtyLabelForTest("TOP-PEARL");

                Color rowBefore = rowPnl.BackColor;
                Color minusBefore = btnMinus.FillColor;
                Color qtyBefore = lblQty.ForeColor;

                btnPlus.PerformClick();
                Application.DoEvents();

                ThemeTokens t = ThemeManager.Current;
                rowColorChanged = rowPnl.BackColor != rowBefore && rowPnl.BackColor == Draw.Mix(t.Surface, t.Primary, 0.08f);
                minusColorChanged = btnMinus.Enabled && btnMinus.FillColor != minusBefore && btnMinus.FillColor == t.Neutral;
                qtyColorChanged = lblQty.Text == "1" && lblQty.ForeColor != qtyBefore && lblQty.ForeColor == t.Primary;
                dlg.Close();
            }
            detail = SingleLine("row=" + rowColorChanged + ", minus=" + minusColorChanged + ", qty=" + qtyColorChanged);
            return rowColorChanged && minusColorChanged && qtyColorChanged;
        }
    }
}
