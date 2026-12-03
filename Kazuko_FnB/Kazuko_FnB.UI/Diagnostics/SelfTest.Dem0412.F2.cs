using System;
using System.Collections.Generic;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest tiêu chí F4–F6 cho Cập nhật nhanh mặt hàng từ Excel (vòng 2):
    /// F4: đổi Giá nhập + Quy đổi vật tư và ca riêng chỉ đổi Quy đổi đều tính lại đúng giá nhập mặt hàng cha theo số tính tay;
    /// F5: mặt hàng có định lượng khi cấu hình tự cập nhật bật thì giá khác gây lỗi dòng & chặn Chấp nhận, cấu hình tắt ghi bình thường;
    /// F6: đổi Loại mặt hàng sang loại Combo bị lỗi dòng và chặn Chấp nhận.
    /// </summary>
    public static partial class SelfTest
    {
        private const string CfgAutoBuyKey = "TuDongCapNhatGiaNhapCuaMatHangDinhLuong";
        private const string CfgAutoCostKey = "TuDongCapNhatGiaVonCuaMatHangDinhLuong";

        private static void Dem0412_TestF4_F5_F6_QuickUpdate(string db, string tag, string tempRoot)
        {
            UserSession savedSession = AppSession.Current;
            var cfgRepo = new ConfigRepository(db);
            int origAutoBuy = SystemConfig.GetInt(CfgAutoBuyKey);
            int origAutoCost = SystemConfig.GetInt(CfgAutoCostKey);

            string groupId = DbHelper.NewId();
            string unitId = DbHelper.NewId();
            string bigUnitId = DbHelper.NewId();
            string matAId = DbHelper.NewId();
            string matBId = DbHelper.NewId();
            string parentId = DbHelper.NewId();
            string brewF5Id = DbHelper.NewId();
            string prodF6Id = DbHelper.NewId();
            string recP1Id = DbHelper.NewId();
            string recP2Id = DbHelper.NewId();
            string recF5Id = DbHelper.NewId();

            string matAName = "MATA_F4_" + tag;
            string matBName = "MATB_F4_" + tag;
            string parentName = "PARENT_F4_" + tag;
            string brewF5Name = "BREW_F5_" + tag;
            string prodF6Name = "PROD_F6_" + tag;

            try
            {
                var adminSession = new UserSession
                {
                    UserId = "selftest_f2", UserName = "selftest_f2", DisplayName = "Admin F2",
                    IsAdmin = true, DatabasePath = db, Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSession;

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = CfgAutoBuyKey, DataType = 3, IntValue = 30 },
                    new ConfigChange { Name = CfgAutoCostKey, DataType = 3, IntValue = 30 }
                }, "selftest");
                SystemConfig.Reload(db);

                BookingExec(db, "INSERT INTO DNHOMMATHANG (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", groupId, "@N", "Nhom F2 " + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", unitId, "@N", "LyF2_" + tag);
                BookingExec(db, "INSERT INTO DDONVITINH (ID, NAME, STATUS, USERCREATEDID, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE) VALUES (@I, @N, 30, 'selftest', 'ZZZZ', '', '', 0)",
                    "@I", bigUnitId, "@N", "ThungF2_" + tag);

                // MatA: GIANHAP=100000, QUYDOI=10, DDONVITINHCHANID=bigUnit (đơn giá lẻ=10000), GIAVON=9000.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DDONVITINHCHANID, QUYDOI, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, @BU, 10, '2', 0, 100000, 9000, 30, 'selftest')",
                    "@I", matAId, "@C", "MA4" + tag, "@N", matAName, "@G", groupId, "@U", unitId, "@BU", bigUnitId);
                // MatB: GIANHAP=60000, QUYDOI=6, DDONVITINHCHANID=bigUnit (đơn giá lẻ=10000), GIAVON=8000.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DDONVITINHCHANID, QUYDOI, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, @BU, 6, '2', 0, 60000, 8000, 30, 'selftest')",
                    "@I", matBId, "@C", "MB4" + tag, "@N", matBName, "@G", groupId, "@U", unitId, "@BU", bigUnitId);
                // ParentP: loại '1', chứa 2*MatA + 3*MatB.
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '1', 180000, 50000, 42000, 30, 'selftest')",
                    "@I", parentId, "@C", "PF4" + tag, "@N", parentName, "@G", groupId, "@U", unitId);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 2, @M)",
                    "@I", recP1Id, "@T", DbHelper.Now(), "@P", parentId, "@M", matAId);
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 3, @M)",
                    "@I", recP2Id, "@T", DbHelper.Now(), "@P", parentId, "@M", matBId);

                // BrewF5: loại '1', GIANHAP=50000, GIAVON=40000 (gắn dòng định lượng sau khi F4 chạy xong để F4 không tự tính lại BrewF5).
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, NOTE, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, 'OldF5', @G, @U, '1', 90000, 50000, 40000, 30, 'selftest')",
                    "@I", brewF5Id, "@C", "BF5" + tag, "@N", brewF5Name, "@G", groupId, "@U", unitId);

                // ProdF6: loại '0' (kiêm vật tư).
                BookingExec(db,
                    "INSERT INTO DMATHANG (ID, CODE, NAME, DNHOMMATHANGID, DDONVITINHID, DLOAIMATHANGID, GIABAN, GIANHAP, GIAVON, STATUS, USERCREATEDID) " +
                    "VALUES (@I, @C, @N, @G, @U, '0', 30000, 10000, 10000, 30, 'selftest')",
                    "@I", prodF6Id, "@C", "PF6" + tag, "@N", prodF6Name, "@G", groupId, "@U", unitId);

                var prodRepo = new ProductRepository(db);

                // ---- F4 bước 1: đổi Giá nhập (200000) + Quy đổi (5) của MatA -> ParentP = 2*(200000/5) + 3*(60000/6) = 80000 + 30000 = 110000.
                string f4aPath = Path.Combine(tempRoot, "f4-buy-quydoi.xls");
                WriteRawXls(f4aPath, new[] { "Tên mặt hàng", "Giá nhập", "Quy đổi" }, new[]
                {
                    new object[] { matAName, 200000, 5 }
                });
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f4aPath, null);
                    dlg.ConfirmSaveOverrideForTest = msg => true;
                    dlg.AcceptButtonForTest.PerformClick();
                }
                ProductRow parentAfter1 = prodRepo.LoadProduct(parentId);
                bool f4Step1Ok = parentAfter1 != null && parentAfter1.BuyPrice == 110000m;

                // ---- F4 bước 2: chỉ đổi Quy đổi (12) của MatB -> ParentP = 2*(200000/5) + 3*(60000/12) = 80000 + 15000 = 95000.
                string f4bPath = Path.Combine(tempRoot, "f4-quydoi-only.xls");
                WriteRawXls(f4bPath, new[] { "Tên mặt hàng", "Quy đổi" }, new[]
                {
                    new object[] { matBName, 12 }
                });
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f4bPath, null);
                    dlg.ConfirmSaveOverrideForTest = msg => true;
                    dlg.AcceptButtonForTest.PerformClick();
                }
                ProductRow parentAfter2 = prodRepo.LoadProduct(parentId);
                bool f4Step2Ok = parentAfter2 != null && parentAfter2.BuyPrice == 95000m;

                Check("F4 Cập nhật nhanh: đổi Giá nhập+Quy đổi (cha=110000) và chỉ đổi Quy đổi (cha=95000) đều tính lại đúng giá nhập mặt hàng cha",
                    f4Step1Ok && f4Step2Ok,
                    SingleLine("p1=" + (parentAfter1 == null ? "null" : parentAfter1.BuyPrice.ToString())
                        + ", p2=" + (parentAfter2 == null ? "null" : parentAfter2.BuyPrice.ToString())));

                // ---- F5: gắn định lượng cho BrewF5 (để không bị F4 tính lại trước đó), cấu hình tự cập nhật bật -> giá khác bị lỗi dòng & chặn Chấp nhận; giá bằng đang lưu không lỗi; tắt cấu hình ghi được.
                BookingExec(db,
                    "INSERT INTO DDINHLUONG (ID, STATUS, USERCREATEDID, TIMECREATED, DMATHANGID, SOLUONG, DVATTUID) VALUES (@I, 30, 'selftest', @T, @P, 1, @M)",
                    "@I", recF5Id, "@T", DbHelper.Now(), "@P", brewF5Id, "@M", matAId);
                string f5BuyDiffPath = Path.Combine(tempRoot, "f5-buy-diff.xls");
                WriteRawXls(f5BuyDiffPath, new[] { "Tên mặt hàng", "Giá nhập" }, new[]
                {
                    new object[] { brewF5Name, 77000 }
                });
                bool f5BuyBlocked = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f5BuyDiffPath, null);
                    string errText = dlg.LastValidationForTest.Rows.Count > 0 ? dlg.LastValidationForTest.Rows[0].ErrorText : "";
                    f5BuyBlocked = dlg.LastValidationForTest.HasErrors
                        && !dlg.AcceptButtonForTest.Enabled
                        && errText.IndexOf("định lượng", StringComparison.OrdinalIgnoreCase) >= 0;
                }

                string f5CostDiffPath = Path.Combine(tempRoot, "f5-cost-diff.xls");
                WriteRawXls(f5CostDiffPath, new[] { "Tên mặt hàng", "Giá vốn" }, new[]
                {
                    new object[] { brewF5Name, 66000 }
                });
                bool f5CostBlocked = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f5CostDiffPath, null);
                    string errText = dlg.LastValidationForTest.Rows.Count > 0 ? dlg.LastValidationForTest.Rows[0].ErrorText : "";
                    f5CostBlocked = dlg.LastValidationForTest.HasErrors
                        && !dlg.AcceptButtonForTest.Enabled
                        && errText.IndexOf("định lượng", StringComparison.OrdinalIgnoreCase) >= 0;
                }

                string f5SamePricePath = Path.Combine(tempRoot, "f5-same-price.xls");
                WriteRawXls(f5SamePricePath, new[] { "Tên mặt hàng", "Giá nhập", "Ghi chú" }, new[]
                {
                    new object[] { brewF5Name, 50000, "SamePriceOk_" + tag }
                });
                bool f5SamePriceAllowed = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f5SamePricePath, null);
                    f5SamePriceAllowed = !dlg.LastValidationForTest.HasErrors
                        && dlg.AcceptButtonForTest.Enabled
                        && !dlg.LastValidationForTest.EffectiveFieldNames.Contains("Giá nhập");
                }

                // Tắt cả hai cấu hình tự cập nhật -> ghi được cả Giá nhập lẫn Giá vốn.
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = CfgAutoBuyKey, DataType = 3, IntValue = 0 },
                    new ConfigChange { Name = CfgAutoCostKey, DataType = 3, IntValue = 0 }
                }, "selftest");
                SystemConfig.Reload(db);

                string f5OffPath = Path.Combine(tempRoot, "f5-cfg-off.xls");
                WriteRawXls(f5OffPath, new[] { "Tên mặt hàng", "Giá nhập", "Giá vốn" }, new[]
                {
                    new object[] { brewF5Name, 77000, 66000 }
                });
                bool f5OffCanSave = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f5OffPath, null);
                    f5OffCanSave = !dlg.LastValidationForTest.HasErrors && dlg.AcceptButtonForTest.Enabled;
                    dlg.ConfirmSaveOverrideForTest = msg => true;
                    dlg.AcceptButtonForTest.PerformClick();
                }
                ProductRow brewBack = prodRepo.LoadProduct(brewF5Id);
                bool f5OffDbOk = brewBack != null && brewBack.BuyPrice == 77000m && brewBack.CostPrice == 66000m;

                Check("F5 Cập nhật nhanh mặt hàng có định lượng: cấu hình bật chặn giá khác & cho qua giá bằng đang lưu; cấu hình tắt ghi được 77000/66000",
                    f5BuyBlocked && f5CostBlocked && f5SamePriceAllowed && f5OffCanSave && f5OffDbOk,
                    SingleLine("buyBlk=" + f5BuyBlocked + ", costBlk=" + f5CostBlocked + ", sameOk=" + f5SamePriceAllowed
                        + ", offSave=" + f5OffCanSave + ", db=" + (brewBack == null ? "null" : brewBack.BuyPrice + "/" + brewBack.CostPrice)));

                // ---- F6: đổi Loại mặt hàng sang Combo ('4') -> lỗi dòng & chặn Chấp nhận.
                List<ProductTypeInfo> types = prodRepo.LoadTypes();
                ProductTypeInfo comboType = types.Find(t => t.Id == ProductTypeIds.Combo);
                string comboName = comboType != null && !string.IsNullOrEmpty(comboType.Name) ? comboType.Name : "Combo";
                string f6Path = Path.Combine(tempRoot, "f6-combo.xls");
                WriteRawXls(f6Path, new[] { "Tên mặt hàng", "Loại mặt hàng" }, new[]
                {
                    new object[] { prodF6Name, comboName }
                });
                bool f6Blocked = false;
                using (var dlg = new ProductQuickUpdateDialog(adminSession) { SuppressPopup = true })
                {
                    ShowDialogOffscreen(dlg);
                    dlg.LoadExcelForTest(f6Path, null);
                    f6Blocked = dlg.LastValidationForTest.HasErrors && !dlg.AcceptButtonForTest.Enabled;
                }
                ProductRow f6Back = prodRepo.LoadProduct(prodF6Id);
                Check("F6 Cập nhật nhanh: đổi Loại mặt hàng sang Combo gây lỗi dòng và chặn Chấp nhận",
                    comboType != null && f6Blocked && f6Back != null && f6Back.EffectiveTypeId == ProductTypeIds.Dual,
                    SingleLine("combo=" + comboName + ", blocked=" + f6Blocked + ", dbType=" + (f6Back == null ? "null" : f6Back.EffectiveTypeId)));
            }
            finally
            {
                AppSession.Current = savedSession;
                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = CfgAutoBuyKey, DataType = 3, IntValue = origAutoBuy },
                    new ConfigChange { Name = CfgAutoCostKey, DataType = 3, IntValue = origAutoCost }
                }, "selftest");
                SystemConfig.Reload(db);

                BookingExec(db, "DELETE FROM TLUUVET WHERE USERCREATEDID = 'selftest_f2'");
                BookingExec(db, "DELETE FROM DDINHLUONG WHERE ID IN (@A, @B, @C)", "@A", recP1Id, "@B", recP2Id, "@C", recF5Id);
                BookingExec(db, "DELETE FROM DMATHANG WHERE ID IN (@A, @B, @C, @D, @E)",
                    "@A", parentId, "@B", brewF5Id, "@C", prodF6Id, "@D", matAId, "@E", matBId);
                BookingExec(db, "DELETE FROM DDONVITINH WHERE ID IN (@A, @B)", "@A", unitId, "@B", bigUnitId);
                BookingExec(db, "DELETE FROM DNHOMMATHANG WHERE ID = @I", "@I", groupId);
            }
        }
    }
}
