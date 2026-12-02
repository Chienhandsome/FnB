using System;
using System.Collections.Generic;
using System.Data;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        // ------------------------------------------------------------------ Tiêu chí 3 (§3.3 #3): nhóm/đơn vị mới + rollback 1 giao dịch

        private static void ProductQuickAddCriterion3Tests(string db, UserSession adminSession, ProductQuickAddFixture fx)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string newGrp = "Nhóm Mới PQA " + tag;
            string newGrpVariant = "NHÓM MỚI PQA " + tag.ToLowerInvariant();
            string newUnit = "Ly Mới PQA " + tag;
            string newUnitVariant = "LY MỚI PQA " + tag;
            string newBigUnit = "Thùng Mới PQA " + tag;

            string file = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Đơn vị tính chẵn", "Quy đổi", "Giá bán", "Loại mặt hàng" },
                new[]
                {
                    new object[] { "Món Mới 1 PQA " + tag, newGrp, newUnit, newBigUnit, 12, 30000, fx.Type0Name },
                    new object[] { "Món Mới 2 PQA " + tag, newGrpVariant, newUnitVariant, "", "", 35000, fx.Type0Name }
                });

            int grpBefore = BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"");
            int unitBefore = BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"");
            int prodBefore = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");

            // 1. Hủy bỏ: không ghi nhóm, đơn vị hay mặt hàng nào.
            bool cancelClean = false;
            using (var dlgCancel = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlgCancel.LoadExcelFile(file, false);
                    dlgCancel.CancelButtonForTest.PerformClick();
                    Application.DoEvents();
                    cancelClean = BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"") == grpBefore
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"") == unitBefore
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"") == prodBefore;
                }
                finally { dlgCancel.Close(); }
            }

            // 2. Bấm Chấp nhận nhưng từ chối xác nhận tạo mới -> không ghi gì.
            bool confirmAsked = false;
            bool declineClean = false;
            using (var dlgDecline = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlgDecline.LoadExcelFile(file, false);
                    dlgDecline.ConfirmCreateMissingOverrideForTest = msg =>
                    {
                        confirmAsked = !string.IsNullOrEmpty(msg)
                            && msg.IndexOf(newGrp, StringComparison.Ordinal) >= 0
                            && msg.IndexOf(newUnit, StringComparison.Ordinal) >= 0;
                        return false;
                    };
                    dlgDecline.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    declineClean = confirmAsked
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"") == grpBefore
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"") == unitBefore
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"") == prodBefore;
                }
                finally { dlgDecline.Close(); }
            }

            // 3. Bấm Chấp nhận + đồng ý xác nhận -> tạo đúng 1 nhóm, 2 ĐVT (mỗi tên đúng 1 lần), 2 mặt hàng trỏ đúng ID.
            bool acceptOnceOk = false;
            string acceptDetail = "";
            using (var dlgAccept = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlgAccept.LoadExcelFile(file, false);
                    dlgAccept.ConfirmCreateMissingOverrideForTest = msg => true;
                    dlgAccept.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    TrackPqaSaved(fx, dlgAccept.SaveResult);

                    var prodRepo = new ProductRepository(db);
                    ProductRow p1 = dlgAccept.SaveResult != null && dlgAccept.SaveResult.SavedProductIds.Count == 2
                        ? prodRepo.LoadProduct(dlgAccept.SaveResult.SavedProductIds[0]) : null;
                    ProductRow p2 = dlgAccept.SaveResult != null && dlgAccept.SaveResult.SavedProductIds.Count == 2
                        ? prodRepo.LoadProduct(dlgAccept.SaveResult.SavedProductIds[1]) : null;

                    acceptOnceOk = dlgAccept.SaveResult != null && dlgAccept.SaveResult.Ok
                        && dlgAccept.SaveResult.CreatedGroupIds.Count == 1
                        && dlgAccept.SaveResult.CreatedUnitIds.Count == 2
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"") == grpBefore + 1
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"") == unitBefore + 2
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"") == prodBefore + 2
                        && p1 != null && p2 != null
                        && p1.GroupId == dlgAccept.SaveResult.CreatedGroupIds[0]
                        && p2.GroupId == p1.GroupId
                        && p1.UnitId == p2.UnitId
                        && !string.IsNullOrEmpty(p1.BigUnitId) && p1.QuyDoi == 12m
                        && p2.BigUnitId == null && p2.QuyDoi == null;
                    acceptDetail = "g=" + (dlgAccept.SaveResult == null ? -1 : dlgAccept.SaveResult.CreatedGroupIds.Count)
                        + ", u=" + (dlgAccept.SaveResult == null ? -1 : dlgAccept.SaveResult.CreatedUnitIds.Count);
                }
                finally { dlgAccept.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 3): nhóm/đơn vị mới Hủy hoặc từ chối không đổi DB; Chấp nhận tạo đúng 1 lần trong 1 giao dịch",
                cancelClean && declineClean && acceptOnceOk, PqaSingleLine("cancel=" + cancelClean + ", decline=" + declineClean + ", " + acceptDetail));

            // 4. Ép lỗi giữa transaction sau khi đã tạo nhóm mới, ĐVT mới và mặt hàng đầu -> rollback toàn bộ.
            string rbGrp = "Nhóm Rollback PQA " + tag;
            string rbUnit = "ĐVT Rollback PQA " + tag;
            string rbFile = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng" },
                new[]
                {
                    new object[] { "Món RB 1 " + tag, rbGrp, rbUnit, 10000, fx.Type0Name },
                    new object[] { "Món RB 2 " + tag, rbGrp, rbUnit, 20000, fx.Type0Name }
                });

            int grpBeforeRb = BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"");
            int unitBeforeRb = BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"");
            int prodBeforeRb = BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"");
            bool faultTriggered = false;
            bool rollbackOk = false;

            using (var dlgRb = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlgRb.LoadExcelFile(rbFile, false);
                    dlgRb.ConfirmCreateMissingOverrideForTest = msg => true;
                    dlgRb.FaultAfterProductIndexForTest = idx =>
                    {
                        if (idx == 0)
                        {
                            faultTriggered = true;
                            throw new ProductQuickAddRollbackException("Ép lỗi giữa chừng kiểm rollback");
                        }
                    };
                    dlgRb.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();

                    rollbackOk = faultTriggered && dlgRb.SaveResult == null
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DNHOMMATHANG\"") == grpBeforeRb
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DDONVITINH\"") == unitBeforeRb
                        && BookingCount(db, "SELECT COUNT(*) FROM \"DMATHANG\"") == prodBeforeRb;
                }
                finally { dlgRb.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 3, rollback 1 giao dịch): ép lỗi sau khi ghi nhóm/ĐVT/mặt hàng đầu → rollback sạch không còn gì trong DB",
                rollbackOk, PqaSingleLine("fault=" + faultTriggered));
        }

        // ------------------------------------------------------------------ Tiêu chí 4 (§3.3 #4): đúng file + thuộc tính chung + so từng cột DB với thêm tay + sinh mã

        private static void ProductQuickAddCriterion4Tests(string db, UserSession adminSession, ConfigRepository configRepo, ProductQuickAddFixture fx)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            string nameFromFile = "Món Đủ Cột PQA " + tag;
            string nameFromCommon = "Món Chung PQA " + tag;

            string file = CreatePqaTempExcel(fx, ".xlsx",
                new[]
                {
                    "Ghi chú", "Tên mặt hàng", "Nhóm mặt hàng", "Giá bán", "Đơn vị tính", "Giá nhập",
                    "Tồn tối thiểu", "Tồn tối đa", "Hoa hồng", "Giá vốn", "Đơn vị tính chẵn", "Quy đổi",
                    "Giá bán chẵn", "Đối tác ký gửi", "Mặc định giảm giá", "Mặc định giảm tiền",
                    "Tạm khóa", "Loại mặt hàng", "Giá theo thời giá"
                },
                new[]
                {
                    new object[]
                    {
                        "Ghi chú PQA", nameFromFile, fx.GroupName, "45.500", fx.UnitName, "20,000",
                        5, 50, 1500, 19000, fx.BigUnitName, 12,
                        500000, fx.HasConsignmentTable ? fx.ConsignmentName : "", 10, 2000,
                        "Có", fx.Type0Name, "Không"
                    },
                    new object[]
                    {
                        "", nameFromCommon, "", "", "", "",
                        "", "", "", "", "", "",
                        "", "", "", "",
                        "", "", ""
                    }
                });

            bool fileAndCommonOk = false;
            string detail4 = "";

            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(file, false);

                    // Đặt thuộc tính chung qua các control thật ở Tab 2 cho dòng để trống.
                    dlg.TabsForTest.SelectedIndex = 1;
                    dlg.CommonGroupCheckForTest.Checked = true;
                    dlg.CommonGroupComboForTest.SelectId(fx.GroupId);
                    dlg.CommonTypeCheckForTest.Checked = true;
                    dlg.CommonTypeComboForTest.SelectId("2");
                    dlg.CommonUnitCheckForTest.Checked = true;
                    dlg.CommonUnitComboForTest.SelectId(fx.UnitId);
                    dlg.CommonSellPriceCheckForTest.Checked = true;
                    dlg.CommonSellPriceBoxForTest.Value = 19500m;
                    dlg.CommonBuyPriceCheckForTest.Checked = true;
                    dlg.CommonBuyPriceBoxForTest.Value = 8500m;
                    dlg.CommonTempLockedCheckForTest.Checked = true;
                    dlg.CommonTempLockedComboForTest.SelectedIndex = 0;
                    dlg.CommonPriceByTimeCheckForTest.Checked = true;
                    dlg.CommonPriceByTimeComboForTest.SelectedIndex = 1;
                    Application.DoEvents();

                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    TrackPqaSaved(fx, dlg.SaveResult);

                    if (dlg.SaveResult != null && dlg.SaveResult.Ok && dlg.SaveResult.SavedProductIds.Count == 2)
                    {
                        var prodRepo = new ProductRepository(db);
                        ProductRow r0 = prodRepo.LoadProduct(dlg.SaveResult.SavedProductIds[0]);
                        ProductRow r1 = prodRepo.LoadProduct(dlg.SaveResult.SavedProductIds[1]);

                        bool r0Ok = r0 != null
                            && r0.Name == nameFromFile && r0.Note == "Ghi chú PQA"
                            && r0.GroupId == fx.GroupId && r0.UnitId == fx.UnitId && r0.TypeId == "0"
                            && r0.SellPrice == 45500m && r0.BuyPrice == 20000m && r0.CostPrice == 19000m
                            && r0.MinStock == 5m && r0.MaxStock == 50m && r0.Commission == 1500m
                            && r0.BigUnitId == fx.BigUnitId && r0.QuyDoi == 12m && r0.BigSellPrice == 500000m
                            && (!fx.HasConsignmentTable || r0.ConsignmentId == fx.ConsignmentId)
                            && r0.DefaultDiscountRate == 10m && r0.DefaultDiscountAmount == 2000m
                            && r0.TempLocked && !r0.PriceByTime;

                        bool r1Ok = r1 != null
                            && r1.Name == nameFromCommon && r1.Note == null
                            && r1.GroupId == fx.GroupId && r1.UnitId == fx.UnitId && r1.TypeId == "2"
                            && r1.SellPrice == 19500m && r1.BuyPrice == 8500m
                            && !r1.TempLocked && r1.PriceByTime;

                        fileAndCommonOk = r0Ok && r1Ok;
                        detail4 = "r0=" + r0Ok + ", r1=" + r1Ok;
                    }
                    else
                    {
                        detail4 = "warn=" + (dlg.LastWarningForTest ?? "null");
                    }
                }
                finally { dlg.Close(); }
            }

            Check("Thêm nhanh mặt hàng Excel (§3.3 tiêu chí 4): mặt hàng đã lưu có giá, đơn vị, nhóm, loại và thuộc tính phụ đúng file và thuộc tính chung",
                fileAndCommonOk, PqaSingleLine(detail4));

            // So từng cột đọc thẳng từ bảng DMATHANG giữa mặt hàng tạo tay (ProductRepository.SaveProduct) và mặt hàng tạo từ Excel.
            CompareExcelWithManualInsert(db, adminSession, configRepo, fx, tag);
        }

        private static void CompareExcelWithManualInsert(
            string db,
            UserSession adminSession,
            ConfigRepository configRepo,
            ProductQuickAddFixture fx,
            string tag)
        {
            var prodRepo = new ProductRepository(db);
            ProductRow manual = ProductRow.NewDefault();
            manual.Name = "Món So Tay PQA " + tag;
            manual.GroupId = fx.GroupId;
            manual.UnitId = fx.UnitId;
            manual.BigUnitId = fx.BigUnitId;
            manual.QuyDoi = 24m;
            manual.TypeId = "0";
            manual.SellPrice = 32000m;
            manual.BuyPrice = 18000m;
            manual.MinStock = 4m;
            manual.TempLocked = true;
            manual.PriceByTime = true;

            ProductSaveResult manualSaved = prodRepo.SaveProduct(manual, new List<RecipeLine>(), adminSession.UserId,
                new ProductSaveOptions { AllowDuplicateName = false, CodeRequired = false });
            if (manualSaved.Ok && !string.IsNullOrEmpty(manualSaved.SavedId))
                fx.CreatedProductIds.Add(manualSaved.SavedId);

            string excelName = "Món So Excel PQA " + tag;
            string cmpFile = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Loại mặt hàng", "Đơn vị tính", "Đơn vị tính chẵn", "Quy đổi", "Giá bán", "Giá nhập", "Tồn tối thiểu", "Tạm khóa", "Giá theo thời giá" },
                new[]
                {
                    new object[] { excelName, fx.GroupName, fx.Type0Name, fx.UnitName, fx.BigUnitName, 24, 32000, 18000, 4, "Có", "Có" }
                });

            string excelId = null;
            using (var dlg = OpenOffscreenPqaDialog(adminSession))
            {
                try
                {
                    dlg.LoadExcelFile(cmpFile, false);
                    dlg.AcceptButtonForTest.PerformClick();
                    Application.DoEvents();
                    TrackPqaSaved(fx, dlg.SaveResult);
                    if (dlg.SaveResult != null && dlg.SaveResult.Ok && dlg.SaveResult.SavedProductIds.Count == 1)
                        excelId = dlg.SaveResult.SavedProductIds[0];
                }
                finally { dlg.Close(); }
            }

            string diffCols = "";
            bool columnsEqual = false;
            if (manualSaved.Ok && !string.IsNullOrEmpty(manualSaved.SavedId) && !string.IsNullOrEmpty(excelId))
            {
                DataRow mRow = LoadRawProductRow(db, manualSaved.SavedId);
                DataRow eRow = LoadRawProductRow(db, excelId);
                if (mRow != null && eRow != null)
                {
                    columnsEqual = true;
                    foreach (DataColumn col in mRow.Table.Columns)
                    {
                        string colName = col.ColumnName.ToUpperInvariant();
                        if (colName == "ID" || colName == "NAME" || colName == "TIMECREATED")
                            continue;
                        if (!eRow.Table.Columns.Contains(col.ColumnName))
                        {
                            columnsEqual = false;
                            diffCols += colName + "(missing) ";
                            continue;
                        }
                        object mv = mRow[col.ColumnName];
                        object ev = eRow[col.ColumnName];
                        bool same = (mv is DBNull && ev is DBNull) || Equals(mv, ev);
                        if (!same)
                        {
                            columnsEqual = false;
                            diffCols += colName + "(" + mv + "!=" + ev + ") ";
                        }
                    }
                }
            }

            Check("Thêm nhanh mặt hàng Excel (so từng cột DB với thêm tay): mọi cột DMATHANG khớp hoàn toàn (kể cả NULL và giá trị mặc định)",
                columnsEqual, PqaSingleLine(diffCols));

            // Kiểm tự sinh mã hàng khi bật TuDongSinhMaVach = 30.
            SavePqaConfig(configRepo, db, false, false, true, true);
            string autoCodeFile = CreatePqaTempExcel(fx, ".xlsx",
                new[] { "Tên mặt hàng", "Nhóm mặt hàng", "Đơn vị tính", "Giá bán", "Loại mặt hàng" },
                new[] { new object[] { "Món Tự Sinh Mã " + tag, fx.GroupName, fx.UnitName, 15000, fx.Type0Name } });
            bool autoCodeOk = false;
            string genCode = "";
            try
            {
                using (var dlgAuto = OpenOffscreenPqaDialog(adminSession))
                {
                    try
                    {
                        dlgAuto.LoadExcelFile(autoCodeFile, false);
                        dlgAuto.AcceptButtonForTest.PerformClick();
                        Application.DoEvents();
                        TrackPqaSaved(fx, dlgAuto.SaveResult);
                        if (dlgAuto.SaveResult != null && dlgAuto.SaveResult.Ok && dlgAuto.SaveResult.SavedProductIds.Count == 1)
                        {
                            ProductRow back = prodRepo.LoadProduct(dlgAuto.SaveResult.SavedProductIds[0]);
                            genCode = back == null ? "" : (back.Code ?? "");
                            autoCodeOk = genCode.StartsWith(fx.GroupCode, StringComparison.Ordinal)
                                && genCode.Length >= SystemConfig.ChieuDaiMaVach;
                        }
                    }
                    finally { dlgAuto.Close(); }
                }
            }
            finally
            {
                SavePqaConfig(configRepo, db, false, false, false, true);
            }

            Check("Thêm nhanh mặt hàng Excel (tự sinh mã): bật TuDongSinhMaVach=30 tự sinh mã theo tiền tố nhóm giống hộp MẶT HÀNG - THÊM",
                autoCodeOk, PqaSingleLine("code=" + genCode));
        }

        private static DataRow LoadRawProductRow(string db, string id)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null, "SELECT * FROM \"DMATHANG\" WHERE \"ID\" = @I", "@I", id);
                return dt.Rows.Count == 0 ? null : dt.Rows[0];
            });
        }
    }
}
