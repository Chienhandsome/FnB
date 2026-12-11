using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng "khach-hang-tru-diem" (docs/specs/pos-cam-ung/khach-hang-tru-diem.md §6.1–§6.3):
    /// chọn/tìm không dấu/gắn/bỏ chọn/thoát/giữ khách, bánh răng lưới touch.customers,
    /// thêm/sửa khách, kiểm trùng, cấu hình ẩn/hiện, quyền Thêm/Sửa.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchPosCustomerPointsTests(string db)
        {
            var cfgRepo = new ConfigRepository(db);
            bool oldUsePts = SystemConfig.SuDungDiemTichLuyDeThanhToan;
            decimal oldPtRate = SystemConfig.QuyDoi1DiemSangTien;
            int oldPtMode = SystemConfig.CachTinhDiem;
            int oldRevPerPt = SystemConfig.DoanhSoTuongUngVoi1Diem;
            bool oldDupName = SystemConfig.ChoPhepTrungTenKhachHang;
            bool oldPriceByCust = SystemConfig.SuDungGiaTheoKhach;
            bool oldPrepaid = SystemConfig.SuDungTheTraTruoc;
            bool oldAudit = SystemConfig.KichHoatLuuVetHoatDong;
            bool oldAutoUpgrade = SystemConfig.TuDongNangCapThanhVienKhiDatHanMuc;
            bool oldUsd = SystemConfig.GiaBanLeUsd;
            bool oldMustPrint = SystemConfig.BatBuocInKhiThanhToan;

            string tag = DbHelper.NewId().Substring(0, 6);
            string prevGridDir = TouchGridSettingsStore.DirectoryOverride;
            string tempGridDir = Path.Combine(Path.GetTempPath(), "kazuko-st-khdiem-" + tag);
            TouchCustPointsFixture fx = SeedTouchCustPointsFixture(db, tag);

            UserSession admin = MakeStatsSession(db, fx.UserId, "khd_admin", "Quản trị KHD", true, new FunctionPermissions(true));
            var noCustPerms = new FunctionPermissions(false);
            noCustPerms.Add(ServiceOrderConstants.FuncXemDonGia, "Xem đơn giá", RoleModes.View);
            UserSession userNoPerm = MakeStatsSession(db, fx.UserId, "khd_noperm", "Không quyền KH", false, noCustPerms);

            var addOnlyPerms = new FunctionPermissions(false);
            addOnlyPerms.Add(CustomerText.FunctionId, CustomerText.FunctionName, RoleModes.View | RoleModes.Add);
            UserSession userAddOnly = MakeStatsSession(db, fx.UserId, "khd_add", "Quyền thêm KH", false, addOnlyPerms);

            var editOnlyPerms = new FunctionPermissions(false);
            editOnlyPerms.Add(CustomerText.FunctionId, CustomerText.FunctionName, RoleModes.View | RoleModes.Edit);
            UserSession userEditOnly = MakeStatsSession(db, fx.UserId, "khd_edit", "Quyền sửa KH", false, editOnlyPerms);

            try
            {
                TouchGridSettingsStore.DirectoryOverride = tempGridDir;
                SetCpConfigInt(db, cfgRepo, fx, "GiaBanLeUsd", 0);
                SetCpConfigInt(db, cfgRepo, fx, "BatBuocInKhiThanhToan", 0);
                SetCpConfigInt(db, cfgRepo, fx, "ChoPhepTrungTenKhachHang", 0);
                SetCpConfigInt(db, cfgRepo, fx, "KichHoatLuuVetHoatDong", 30);
                SetCpConfigInt(db, cfgRepo, fx, "TuDongNangCapThanhVienKhiDatHanMuc", 0);
                SetCpConfigInt(db, cfgRepo, fx, "CachTinhDiem", 1);
                SetCpConfigInt(db, cfgRepo, fx, "DoanhSoTuongUngVoi1Diem", 20000);
                SetCpConfigDec(db, cfgRepo, fx, "QuyDoi1DiemSangTien", 1000m);

                TouchCustSearchAttachClearAndGearTests(db, admin, fx);
                TouchCustFormPermissionsAndSaveTests(db, cfgRepo, admin, userNoPerm, userAddOnly, userEditOnly, fx);
                TouchRedeemPointsUiAndParityTests(db, cfgRepo, admin, fx);
            }
            finally
            {
                TouchCustomerSearchDialog.PromptOverrideForTest = null;
                TouchCustomerEditDialog.PromptOverrideForTest = null;
                TouchRedeemPointsDialog.PromptOverrideForTest = null;
                TouchColumnChooserForm.PromptOverrideForTest = null;
                TouchLookupPickerDialog.PromptOverrideForTest = null;
                TouchNumpadDialog.PromptOverrideForTest = null;
                TouchDatePickerDialog.PromptOverrideForTest = null;
                TouchTextPromptDialog.PromptOverrideForTest = null;

                TouchGridSettingsStore.DirectoryOverride = prevGridDir;
                try { if (Directory.Exists(tempGridDir)) Directory.Delete(tempGridDir, true); } catch { }

                CleanupTouchCustPointsFixture(db, fx);

                cfgRepo.Save(new[]
                {
                    new ConfigChange { Name = "SuDungDiemTichLuyDeThanhToan", DataType = 3, IntValue = oldUsePts ? 30 : 0 },
                    new ConfigChange { Name = "QuyDoi1DiemSangTien", DataType = 2, IntValue = (int)oldPtRate, DecimalValue = oldPtRate },
                    new ConfigChange { Name = "CachTinhDiem", DataType = 2, IntValue = oldPtMode, DecimalValue = oldPtMode },
                    new ConfigChange { Name = "DoanhSoTuongUngVoi1Diem", DataType = 2, IntValue = oldRevPerPt, DecimalValue = oldRevPerPt },
                    new ConfigChange { Name = "ChoPhepTrungTenKhachHang", DataType = 3, IntValue = oldDupName ? 30 : 0 },
                    new ConfigChange { Name = "SuDungGiaTheoKhach", DataType = 3, IntValue = oldPriceByCust ? 30 : 0 },
                    new ConfigChange { Name = "SuDungTheTraTruoc", DataType = 3, IntValue = oldPrepaid ? 30 : 0 },
                    new ConfigChange { Name = "KichHoatLuuVetHoatDong", DataType = 3, IntValue = oldAudit ? 30 : 0 },
                    new ConfigChange { Name = "TuDongNangCapThanhVienKhiDatHanMuc", DataType = 3, IntValue = oldAutoUpgrade ? 30 : 0 },
                    new ConfigChange { Name = "GiaBanLeUsd", DataType = 3, IntValue = oldUsd ? 30 : 0 },
                    new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = oldMustPrint ? 30 : 0 }
                }, "selftest");
                SystemConfig.Reload(db);
            }
        }

        private static void TouchCustSearchAttachClearAndGearTests(string db, UserSession admin, TouchCustPointsFixture fx)
        {
            var svc = new TableService(admin);
            ServiceOpResult opened = svc.OpenTable(fx.TableOrderId, true);
            ServiceOrderHeader bill = opened.Bill;
            fx.CreatedBillIds.Add(bill.Id);

            // Thêm món 20k, giảm giá tay 5%, đặt số khách = 4 & ghi chú; gắn khách VIP (đồ uống 15%) áp giảm theo nhóm nhưng giữ số khách & ghi chú.
            bill = svc.AddItem(bill.Id, fx.TableOrderId, fx.Prod20kId, 1m).Bill;
            bill = svc.ChangeLineDiscount(bill.Id, fx.TableOrderId, bill.Lines[0].Id, 5m, 0m, false).Bill;
            bill = svc.UpdateBillMeta(bill.Id, fx.TableOrderId, null, 4, "Bàn góc cửa sổ").Bill;
            ServiceTableInfo table = svc.LoadTables(fx.AreaId).Find(t => t.Id == fx.TableOrderId);

            bool searchFilterOk = false;
            bool gearColorPersistOk = false;
            Color customTileColor = Color.FromArgb(0x00, 0x80, 0x00);

            using (var searchDlg = new TouchCustomerSearchDialog(admin, svc, null))
            {
                searchDlg.SuppressPopup = true;
                ShowFormOffscreen(searchDlg, new Size(1366, 768));
                try
                {
                    bool init4x4 = searchDlg.ResultGridForTest.Columns == 4
                        && searchDlg.ResultGridForTest.Rows == 4
                        && searchDlg.ResultGridForTest.ShowSettingsButton
                        && !searchDlg.ResultGridForTest.GearRectForTest.IsEmpty
                        && searchDlg.FindCustomerIndexForTest(fx.CustInactiveId) < 0
                        && !searchDlg.EditButtonForTest.Enabled;

                    searchDlg.SearchBoxForTest.Text = "nguyen van anh " + fx.Tag;
                    Application.DoEvents();
                    bool byName = searchDlg.FilteredCustomersForTest.Count == 1
                        && searchDlg.FilteredCustomersForTest[0].Id == fx.CustActive1Id;

                    searchDlg.SearchBoxForTest.Text = fx.CustActive2Code.ToLowerInvariant();
                    Application.DoEvents();
                    bool byCode = searchDlg.FilteredCustomersForTest.Count == 1
                        && searchDlg.FilteredCustomersForTest[0].Id == fx.CustActive2Id;

                    searchDlg.SearchBoxForTest.Text = "0988777";
                    Application.DoEvents();
                    bool byPhone = searchDlg.FindCustomerIndexForTest(fx.CustActive2Id) >= 0
                        && searchDlg.FindCustomerIndexForTest(fx.CustActive1Id) < 0;

                    searchDlg.ClearQueryButtonForTest.PerformClick();
                    Application.DoEvents();
                    int idx1 = searchDlg.FindCustomerIndexForTest(fx.CustActive1Id);
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.RowCount = 3;
                        next.ColumnCount = 3;
                        next.CellBackColorArgb = customTileColor.ToArgb();
                        return next;
                    };
                    searchDlg.ResultGridForTest.TapSettingsForTest();
                    Application.DoEvents();
                    bool afterGear = searchDlg.ResultGridForTest.Rows == 3
                        && searchDlg.ResultGridForTest.Columns == 3
                        && idx1 >= 0
                        && searchDlg.ResultGridForTest.GetRenderedBackColorForTest(idx1) == customTileColor;

                    searchDlg.ResultGridForTest.TapItemByIndexForTest(idx1);
                    Application.DoEvents();
                    bool tappedOk = searchDlg.DialogResult == DialogResult.OK
                        && searchDlg.Result != null
                        && searchDlg.Result.Action == TouchCustomerPickAction.Select
                        && searchDlg.Result.CustomerId == fx.CustActive1Id;

                    searchFilterOk = init4x4 && byName && byCode && byPhone && tappedOk;
                    gearColorPersistOk = afterGear;
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    if (!searchDlg.IsDisposed) searchDlg.Close();
                }
            }

            using (var searchDlg2 = new TouchCustomerSearchDialog(admin, svc, fx.CustActive1Id))
            {
                searchDlg2.SuppressPopup = true;
                ShowFormOffscreen(searchDlg2, new Size(1366, 768));
                try
                {
                    int idx1 = searchDlg2.FindCustomerIndexForTest(fx.CustActive1Id);
                    gearColorPersistOk = gearColorPersistOk
                        && searchDlg2.ResultGridForTest.Rows == 3
                        && searchDlg2.ResultGridForTest.Columns == 3
                        && idx1 >= 0
                        && searchDlg2.ResultGridForTest.GetRenderedBackColorForTest(idx1) == customTileColor;
                }
                finally { searchDlg2.Close(); }
            }

            bool attachPreservesMetaAndDiscountOk = false;
            bool exitUnchangedOk = false;
            bool reopenKeepsCustomerOk = false;
            bool clearCustomerOk = false;
            bool paidBillBlockedOk = false;

            using (var orderForm = new TouchOrderForm(admin, svc, table, bill))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    TouchCustomerSearchDialog.PromptOverrideForTest = curId => new TouchCustomerPickResult
                    {
                        Action = TouchCustomerPickAction.Select,
                        CustomerId = fx.CustActive1Id
                    };
                    InvokeRealClickForTest(orderForm.CustomerValLabelForTest);
                    Application.DoEvents();
                    ServiceOrderHeader afterAttach = orderForm.CurrentBillForTest;
                    attachPreservesMetaAndDiscountOk = afterAttach != null
                        && afterAttach.CustomerId == fx.CustActive1Id
                        && orderForm.CustomerValLabelForTest.Text == fx.CustActive1Name
                        && afterAttach.GuestCount == 4
                        && afterAttach.Note == "Bàn góc cửa sổ"
                        && afterAttach.Lines.Count == 1
                        && afterAttach.Lines[0].DiscountRate == 15m;

                    TouchCustomerSearchDialog.PromptOverrideForTest = curId => new TouchCustomerPickResult
                    {
                        Action = TouchCustomerPickAction.Cancel
                    };
                    InvokeRealClickForTest(orderForm.CustomerCapLabelForTest);
                    Application.DoEvents();
                    exitUnchangedOk = orderForm.CurrentBillForTest.CustomerId == fx.CustActive1Id
                        && orderForm.CustomerValLabelForTest.Text == fx.CustActive1Name;
                }
                finally
                {
                    TouchCustomerSearchDialog.PromptOverrideForTest = null;
                    orderForm.Close();
                }
            }

            ServiceOrderHeader reloadedBill = svc.SelectTable(fx.TableOrderId).Bill;
            using (var orderForm2 = new TouchOrderForm(admin, svc, table, reloadedBill))
            {
                orderForm2.SuppressPopup = true;
                ShowFormOffscreen(orderForm2, new Size(1366, 768));
                try
                {
                    reopenKeepsCustomerOk = orderForm2.CurrentBillForTest != null
                        && orderForm2.CurrentBillForTest.CustomerId == fx.CustActive1Id
                        && orderForm2.CustomerValLabelForTest.Text == fx.CustActive1Name
                        && orderForm2.CurrentBillForTest.GuestCount == 4
                        && orderForm2.CurrentBillForTest.Note == "Bàn góc cửa sổ";

                    TouchCustomerSearchDialog.PromptOverrideForTest = curId => new TouchCustomerPickResult
                    {
                        Action = TouchCustomerPickAction.Clear
                    };
                    InvokeRealClickForTest(orderForm2.CustomerValLabelForTest);
                    Application.DoEvents();
                    ServiceOrderHeader afterClear = orderForm2.CurrentBillForTest;
                    clearCustomerOk = afterClear != null
                        && string.IsNullOrEmpty(afterClear.CustomerId)
                        && orderForm2.CustomerValLabelForTest.Text == "Khách lẻ"
                        && afterClear.GuestCount == 4
                        && afterClear.Note == "Bàn góc cửa sổ";

                    BookingExec(db, "UPDATE TDONHANG SET DATHANHTOAN = 30 WHERE ID = @I", "@I", bill.Id);
                    TouchCustomerSearchDialog.PromptOverrideForTest = curId => new TouchCustomerPickResult
                    {
                        Action = TouchCustomerPickAction.Select,
                        CustomerId = fx.CustActive1Id
                    };
                    InvokeRealClickForTest(orderForm2.CustomerValLabelForTest);
                    Application.DoEvents();
                    paidBillBlockedOk = orderForm2.LastWarningForTest == ServiceOrderConstants.BillAlreadyPaid;
                }
                finally
                {
                    TouchCustomerSearchDialog.PromptOverrideForTest = null;
                    orderForm2.Close();
                }
            }

            Check("KH Trừ điểm (§6.1 chọn khách & bánh răng touch.customers): lọc không dấu theo tên/mã/SĐT, bỏ khách ẩn, lưới 4x4 & lưu màu thật, chạm gắn khách giữ số khách/ghi chú/giảm giá",
                searchFilterOk && gearColorPersistOk && attachPreservesMetaAndDiscountOk,
                "search=" + searchFilterOk + ", gear=" + gearColorPersistOk + ", attach=" + attachPreservesMetaAndDiscountOk);

            Check("KH Trừ điểm (§6.2 Xóa trống, Thoát, mở lại bàn, chặn bill đã thanh toán): Thoát giữ nguyên, mở lại bàn giữ khách, Xóa trống về Khách lẻ, bill đã trả bị chặn",
                exitUnchangedOk && reopenKeepsCustomerOk && clearCustomerOk && paidBillBlockedOk,
                "exit=" + exitUnchangedOk + ", reopen=" + reopenKeepsCustomerOk + ", clear=" + clearCustomerOk + ", paidBlock=" + paidBillBlockedOk);
        }

        private static void TouchCustFormPermissionsAndSaveTests(
            string db, ConfigRepository cfgRepo, UserSession admin,
            UserSession userNoPerm, UserSession userAddOnly, UserSession userEditOnly, TouchCustPointsFixture fx)
        {
            var svc = new TableService(admin);

            bool permsOk = false;
            using (var dNo = new TouchCustomerSearchDialog(userNoPerm, svc, fx.CustActive1Id))
            using (var dAdd = new TouchCustomerSearchDialog(userAddOnly, svc, fx.CustActive1Id))
            using (var dEditNoCust = new TouchCustomerSearchDialog(userEditOnly, svc, null))
            using (var dEditWithCust = new TouchCustomerSearchDialog(userEditOnly, svc, fx.CustActive1Id))
            {
                permsOk = !dNo.AddButtonForTest.Enabled && !dNo.EditButtonForTest.Enabled
                    && dAdd.AddButtonForTest.Enabled && !dAdd.EditButtonForTest.Enabled
                    && !dEditNoCust.AddButtonForTest.Enabled && !dEditNoCust.EditButtonForTest.Enabled
                    && !dEditWithCust.AddButtonForTest.Enabled && dEditWithCust.EditButtonForTest.Enabled;
            }

            SetCpConfigInt(db, cfgRepo, fx, "SuDungGiaTheoKhach", 0);
            SetCpConfigInt(db, cfgRepo, fx, "SuDungTheTraTruoc", 0);

            bool formConfigAndValidateOk = false;
            string newlyCreatedId = null;
            string expectedNewName = "Lê Minh Tâm " + fx.Tag;
            using (var editDlg = new TouchCustomerEditDialog(admin, null))
            {
                editDlg.SuppressPopup = true;
                ShowFormOffscreen(editDlg, new Size(1366, 768));
                try
                {
                    bool autoCodeOk = !string.IsNullOrEmpty(editDlg.CodeBoxForTest.Text)
                        && editDlg.CodeBoxForTest.Text.StartsWith("KH", StringComparison.OrdinalIgnoreCase);
                    bool disabledByCfg = !editDlg.PriceTypePickButtonForTest.Enabled
                        && !editDlg.PrepaidCardPickButtonForTest.Enabled;
                    bool layoutClean = string.IsNullOrEmpty(FindClippedControls(editDlg));

                    editDlg.NameBoxForTest.Text = "";
                    editDlg.SaveCloseButtonForTest.PerformClick();
                    bool emptyBlocked = editDlg.LastErrorForTest == CustomerText.NameEmpty && !editDlg.IsDisposed;

                    editDlg.NameBoxForTest.Text = fx.CustActive1Name;
                    editDlg.SaveCloseButtonForTest.PerformClick();
                    bool dupNameBlocked = editDlg.LastErrorForTest == CustomerText.NameDuplicate(fx.CustActive1Name);

                    editDlg.NameBoxForTest.Text = expectedNewName;
                    editDlg.PhoneBoxForTest.Text = "0977111222";
                    editDlg.PointsBoxForTest.Text = "10";
                    editDlg.NoteBoxForTest.Text = "Khách mới POS";
                    editDlg.SaveCloseButtonForTest.PerformClick();
                    Application.DoEvents();
                    newlyCreatedId = editDlg.SavedId;
                    formConfigAndValidateOk = autoCodeOk && disabledByCfg && layoutClean
                        && emptyBlocked && dupNameBlocked
                        && editDlg.DialogResult == DialogResult.OK && !string.IsNullOrEmpty(newlyCreatedId);
                }
                finally { if (!editDlg.IsDisposed) editDlg.Close(); }
            }
            if (!string.IsNullOrEmpty(newlyCreatedId))
                fx.CreatedCustomerIds.Add(newlyCreatedId);

            SetCpConfigInt(db, cfgRepo, fx, "SuDungGiaTheoKhach", 30);
            SetCpConfigInt(db, cfgRepo, fx, "SuDungTheTraTruoc", 30);
            bool enabledByCfgOk = false;
            using (var cfgOnDlg = new TouchCustomerEditDialog(admin, null))
            {
                enabledByCfgOk = cfgOnDlg.PriceTypePickButtonForTest.Enabled
                    && cfgOnDlg.PrepaidCardPickButtonForTest.Enabled;
            }
            SetCpConfigInt(db, cfgRepo, fx, "SuDungGiaTheoKhach", 0);
            SetCpConfigInt(db, cfgRepo, fx, "SuDungTheTraTruoc", 0);

            int auditCount = string.IsNullOrEmpty(newlyCreatedId) ? 0 : DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM TLUUVET WHERE SODONHANG = @I", "@I", newlyCreatedId)));

            bool addAutoAttachOk = false;
            using (var searchForAdd = new TouchCustomerSearchDialog(admin, svc, null))
            {
                searchForAdd.SuppressPopup = true;
                ShowFormOffscreen(searchForAdd, new Size(1366, 768));
                try
                {
                    TouchCustomerEditDialog.PromptOverrideForTest = cid => newlyCreatedId;
                    searchForAdd.AddButtonForTest.PerformClick();
                    Application.DoEvents();
                    addAutoAttachOk = searchForAdd.DialogResult == DialogResult.OK
                        && searchForAdd.Result != null
                        && searchForAdd.Result.Action == TouchCustomerPickAction.Select
                        && searchForAdd.Result.CustomerId == newlyCreatedId;
                }
                finally
                {
                    TouchCustomerEditDialog.PromptOverrideForTest = null;
                    if (!searchForAdd.IsDisposed) searchForAdd.Close();
                }
            }

            bool editSaveOk = false;
            string editedName = "Lê Minh Tâm Đã Sửa " + fx.Tag;
            if (!string.IsNullOrEmpty(newlyCreatedId))
            {
                using (var editExist = new TouchCustomerEditDialog(admin, newlyCreatedId))
                {
                    editExist.SuppressPopup = true;
                    ShowFormOffscreen(editExist, new Size(1366, 768));
                    try
                    {
                        editExist.NameBoxForTest.Text = editedName;
                        editExist.PhoneBoxForTest.Text = "0977999888";
                        editExist.SaveCloseButtonForTest.PerformClick();
                        Application.DoEvents();
                        CustomerRow reloaded = new CustomerRepository(db).LoadCustomer(newlyCreatedId);
                        editSaveOk = editExist.DialogResult == DialogResult.OK
                            && reloaded != null
                            && reloaded.Name == editedName
                            && reloaded.Phone == "0977999888"
                            && reloaded.InitialPoints == 10
                            && reloaded.ModifiedById == admin.UserId;
                    }
                    finally { if (!editExist.IsDisposed) editExist.Close(); }
                }
            }

            Check("KH Trừ điểm (§6.3 Thêm mới, Chỉnh sửa, cấu hình, lưu vết & quyền): thiếu quyền nút mờ, mã tự sinh/kiểm trùng/cấu hình đúng desktop, lưu mới gắn hóa đơn, sửa cập nhật DB",
                permsOk && formConfigAndValidateOk && enabledByCfgOk && auditCount > 0 && addAutoAttachOk && editSaveOk,
                "perms=" + permsOk + ", form=" + formConfigAndValidateOk + ", cfgOn=" + enabledByCfgOk
                + ", audit=" + auditCount + ", autoAttach=" + addAutoAttachOk + ", edit=" + editSaveOk);
        }
    }
}
