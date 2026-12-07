using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void EmployeeTreeTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            try
            {
                var adminSess = new UserSession
                {
                    UserId = "selftest_nvcay",
                    UserName = "selftest_nvcay",
                    DisplayName = "Selftest NhanVienCay",
                    IsAdmin = true,
                    DatabasePath = db,
                    Permissions = new FunctionPermissions(true)
                };
                AppSession.Current = adminSess;

                EmployeeTreeRepoAndServiceTests(db, adminSess);
                EmployeeTreeUiTests(db, adminSess);
            }
            finally
            {
                AppSession.Current = savedSession;
            }
        }

        private static void EmployeeTreeRepoAndServiceTests(string db, UserSession adminSess)
        {
            var cfgRepo = new ConfigRepository(db);
            var cfgBackups = BackupOpeningConfigs(db, new[] { EmployeeText.ConfigUseTimekeeperKey, ActivityConstants.ConfigKey });
            var svc = new EmployeeService(adminSess);
            var repo = new EmployeeRepository(db);

            string tag = DbHelper.NewId().Substring(0, 8);
            string shiftId = DbHelper.NewId();
            string refVoucherId = DbHelper.NewId();
            string periodId = null;
            var createdIds = new List<string>();

            try
            {
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, ActivityConstants.ConfigKey, 30);
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 0);

                BookingExec(db,
                    "INSERT INTO DCALAMVIEC (ID, NAME, TILELUONG, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 100, 30, 'selftest_nvcay', @T)",
                    "@I", shiftId, "@N", "Ca Cay " + tag, "@T", DbHelper.Now());

                int maxAutoBefore = BookingCount(db, "SELECT COALESCE(MAX(AUTOID), 0) FROM DNHANVIEN");

                // §5 #1: Thêm thư mục gốc, thư mục con, phân cách, nhân viên trong thư mục con -> kiểm ITEMTYPE, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS.
                EmployeeRow folderRoot = EmployeeRow.NewFolder(null);
                folderRoot.Name = "Phòng Pha Chế " + tag;
                EmployeeSaveResult rFolder1 = svc.SaveFolder(folderRoot);
                if (rFolder1.Ok) createdIds.Add(rFolder1.SavedId);
                EmployeeRow f1 = rFolder1.Ok ? repo.LoadById(rFolder1.SavedId) : null;

                EmployeeRow folderSub = EmployeeRow.NewFolder(rFolder1.SavedId);
                folderSub.Name = "Ca Sáng " + tag;
                EmployeeSaveResult rFolder2 = svc.SaveFolder(folderSub);
                if (rFolder2.Ok) createdIds.Add(rFolder2.SavedId);
                EmployeeRow f2 = rFolder2.Ok ? repo.LoadById(rFolder2.SavedId) : null;

                EmployeeSaveResult rSep = svc.AddSeparator(rFolder1.SavedId);
                if (rSep.Ok) createdIds.Add(rSep.SavedId);
                EmployeeRow sep = rSep.Ok ? repo.LoadById(rSep.SavedId) : null;

                EmployeeRow empInSub = EmployeeRow.NewDefault();
                empInSub.Name = "NV Cây Con " + tag;
                empInSub.Code = "NVC01_" + tag;
                empInSub.ParentId = rFolder2.SavedId;
                empInSub.ShiftSalary = 210000m;
                EmployeeSaveResult rEmpSub = svc.Save(empInSub);
                if (rEmpSub.Ok) createdIds.Add(rEmpSub.SavedId);
                EmployeeRow eSub = rEmpSub.Ok ? repo.LoadById(rEmpSub.SavedId) : null;

                EmployeeRow empRoot = EmployeeRow.NewDefault();
                empRoot.Name = "NV Cây Gốc " + tag;
                empRoot.ParentId = "";
                EmployeeSaveResult rEmpRoot = svc.Save(empRoot);
                if (rEmpRoot.Ok) createdIds.Add(rEmpRoot.SavedId);
                EmployeeRow eRoot = rEmpRoot.Ok ? repo.LoadById(rEmpRoot.SavedId) : null;

                string expectedF2Dir = f1 == null ? "" : f1.AutoId.ToString(CultureInfo.InvariantCulture) + ":";
                string expectedSubEmpDir = f2 == null ? "" : expectedF2Dir + f2.AutoId.ToString(CultureInfo.InvariantCulture) + ":";
                bool c1Ok = rFolder1.Ok && f1 != null && f1.ItemType == 1 && f1.ParentId == "" && f1.ParentDir == ""
                    && f1.AutoId == maxAutoBefore + 1 && f1.Status == 30 && !string.IsNullOrEmpty(f1.SortOrder)
                    && rFolder2.Ok && f2 != null && f2.ItemType == 1 && f2.ParentId == f1.Id && f2.ParentDir == expectedF2Dir
                    && f2.AutoId == f1.AutoId + 1 && f2.Status == 30
                    && rSep.Ok && sep != null && sep.ItemType == 2 && sep.Name == EmployeeText.SeparatorName
                    && sep.ParentId == f1.Id && sep.ParentDir == expectedF2Dir && sep.AutoId == f2.AutoId + 1
                    && string.CompareOrdinal(sep.SortOrder, f2.SortOrder) > 0 && sep.Status == 30
                    && rEmpSub.Ok && eSub != null && !eSub.ItemType.HasValue && eSub.ParentId == f2.Id
                    && eSub.ParentDir == expectedSubEmpDir && eSub.AutoId == sep.AutoId + 1 && eSub.Status == 30
                    && rEmpRoot.Ok && eRoot != null && !eRoot.ItemType.HasValue && eRoot.ParentId == "" && eRoot.ParentDir == ""
                    && string.CompareOrdinal(eRoot.SortOrder, f1.SortOrder) > 0;

                Check("Nhân sự cây §5 #1 (thêm thư mục, thư mục con, phân cách, NV trong thư mục): đúng ITEMTYPE, PARENTID, PARENTDIR, SORTORDER, AUTOID, STATUS=30",
                    c1Ok,
                    SingleLine("f1=" + (f1 == null ? "null" : f1.ItemType + "/" + f1.AutoId + "/" + f1.SortOrder)
                        + ", f2=" + (f2 == null ? "null" : f2.ParentDir + "/" + f2.SortOrder)
                        + ", sep=" + (sep == null ? "null" : sep.ItemType + "/" + sep.SortOrder)
                        + ", eSub=" + (eSub == null ? "null" : (eSub.ItemType.HasValue ? eSub.ItemType.ToString() : "NULL") + "/" + eSub.ParentDir)));

                // §5 #4: Xóa hẳn: NV đang được dùng bị chặn và còn nguyên; thư mục không rỗng bị chặn đúng số lượng.
                EmployeeRow empUsed = EmployeeRow.NewDefault();
                empUsed.Name = "NV Đang Dùng " + tag;
                empUsed.Code = "NVUSED_" + tag;
                empUsed.ParentId = f1.Id;
                empUsed.ShiftSalary = 300000m;
                EmployeeSaveResult rEmpUsed = svc.Save(empUsed);
                if (rEmpUsed.Ok) createdIds.Add(rEmpUsed.SavedId);
                InsertWarehouseRefRow(db, "TTHUCHI", "DNHANVIENID", refVoucherId, rEmpUsed.SavedId, "TC-CAY-" + tag);

                EmployeeDeleteResult rDelUsed = svc.Delete(rEmpUsed.SavedId);
                bool usedKept = !rDelUsed.Ok && repo.LoadById(rEmpUsed.SavedId) != null
                    && (rDelUsed.ErrorMessage ?? "").IndexOf("1 phiếu thu chi", StringComparison.Ordinal) >= 0;

                // Thư mục f1 còn f2, sep, eSub, empUsed -> chặn xóa nêu rõ số mục bên trong (4 mục).
                EmployeeDeleteResult rDelNonEmpty = svc.Delete(f1.Id);
                bool blockedMsgOk = !rDelNonEmpty.Ok && rDelNonEmpty.ReferenceCount == 4
                    && (rDelNonEmpty.ErrorMessage ?? "").IndexOf("Thư mục còn 4 mục bên trong", StringComparison.Ordinal) >= 0;

                // NV STATUS = 0 (Thùng rác của app gốc) để kiểm §5 #3 và #6.
                EmployeeRow empHidden = EmployeeRow.NewDefault();
                empHidden.Name = "NV Đã Ẩn " + tag;
                empHidden.Code = "NVHID_" + tag;
                EmployeeSaveResult rHidden = svc.Save(empHidden);
                if (rHidden.Ok) createdIds.Add(rHidden.SavedId);
                BookingExec(db, "UPDATE DNHANVIEN SET STATUS = 0 WHERE ID = @I", "@I", rHidden.SavedId);

                // Phân cách và thư mục rỗng xóa hẳn được.
                EmployeeSaveResult rSep2 = svc.AddSeparator(null);
                if (rSep2.Ok) createdIds.Add(rSep2.SavedId);
                EmployeeRow emptyFolder = EmployeeRow.NewFolder(null);
                emptyFolder.Name = "Thư Mục Rỗng " + tag;
                EmployeeSaveResult rEmpty = svc.SaveFolder(emptyFolder);
                if (rEmpty.Ok) createdIds.Add(rEmpty.SavedId);
                EmployeeDeleteResult rDelSep = svc.Delete(rSep2.SavedId);
                EmployeeDeleteResult rDelEmpty = svc.Delete(rEmpty.SavedId);

                Check("Nhân sự cây §5 #4 (xóa hẳn): NV đang dùng bị chặn, thư mục không rỗng bị chặn đúng số lượng, phân cách & thư mục rỗng xóa được",
                    usedKept && blockedMsgOk && rDelSep.Ok && repo.LoadById(rSep2.SavedId) == null
                    && rDelEmpty.Ok && repo.LoadById(rEmpty.SavedId) == null,
                    SingleLine("used=" + usedKept + ", blk=" + blockedMsgOk + ", msg=" + rDelNonEmpty.ErrorMessage));
                // §5 #3: Mọi truy vấn chọn/lọc nhân viên ở nơi khác KHÔNG trả thư mục, phân cách, NV STATUS=0.
                periodId = CheckAllOtherEmployeeLookups(db, adminSess, eSub.Id, f1.Id, sep.Id, rHidden.SavedId, tag);

                // §5 #6: Trùng Tên/Mã không tính NV STATUS = 0; trùng tên thư mục anh em bị chặn (không phân biệt hoa thường/dấu), khác cha cho phép.
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 30);
                EmployeeRow dupOfHidden = EmployeeRow.NewDefault();
                dupOfHidden.Name = "nv da an " + tag; // trùng không dấu với empHidden đang ở STATUS = 0
                dupOfHidden.Code = "nvhid_" + tag;    // trùng mã với empHidden đang ở STATUS = 0
                dupOfHidden.ShiftId = shiftId;
                EmployeeSaveResult rReuseHidden = svc.Save(dupOfHidden);
                if (rReuseHidden.Ok) createdIds.Add(rReuseHidden.SavedId);

EmployeeRow dupSiblingFolder = EmployeeRow.NewFolder(null);
                dupSiblingFolder.Name = "phong pha che " + tag; // trùng anh em cùng gốc với f1
                EmployeeSaveResult rDupSib = svc.SaveFolder(dupSiblingFolder);

                EmployeeRow sameNameOtherParent = EmployeeRow.NewFolder(f1.Id);
                sameNameOtherParent.Name = "Phòng Pha Chế " + tag; // khác cha -> cho phép
                EmployeeSaveResult rOtherParent = svc.SaveFolder(sameNameOtherParent);
                if (rOtherParent.Ok) createdIds.Add(rOtherParent.SavedId);

                Check("Nhân sự cây §5 #6 (trùng Tên/Mã bỏ qua STATUS=0 & chặn trùng tên thư mục anh em): đạt",
                    rReuseHidden.Ok && !rDupSib.Ok && rOtherParent.Ok,
                    SingleLine("reuse=" + rReuseHidden.Ok + ", dupSib=" + rDupSib.Ok + ", otherP=" + rOtherParent.Ok));

                // §5 #5: không có quyền Xóa thì chặn.
                SetOpeningConfigInt(db, cfgRepo, cfgBackups, EmployeeText.ConfigUseTimekeeperKey, 0);
                var permsReadOnly = new FunctionPermissions(false);
                permsReadOnly.Add("", EmployeeText.FunctionName, RoleModes.View);
                var svcRo = new EmployeeService(new UserSession
                {
                    UserId = "u_cay_ro", IsAdmin = false, DatabasePath = db, Permissions = permsReadOnly
                });
                EmployeeDeleteResult rDelNoPerm = svcRo.Delete(rEmpSub.SavedId);

                Check("Nhân sự cây §5 #5 (không có quyền Xóa thì bị chặn): đạt",
                    !rDelNoPerm.Ok && rDelNoPerm.ErrorMessage == EmployeeText.NoPermission
                    && repo.LoadById(rEmpSub.SavedId) != null,
                    SingleLine("msg=" + rDelNoPerm.ErrorMessage));
            }
            finally
            {
                SafeDeleteById(db, "TTHUCHI", refVoucherId);
                if (!string.IsNullOrEmpty(periodId))
                {
                    BookingExec(db, "DELETE FROM TBANGLUONGCHITIET WHERE TBANGLUONGID = @I", "@I", periodId);
                    BookingExec(db, "DELETE FROM TBANGLUONGTONGHOP WHERE TBANGLUONGID = @I", "@I", periodId);
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", periodId);
                    SafeDeleteById(db, "TBANGLUONG", periodId);
                }
                foreach (string eid in createdIds)
                {
                    BookingExec(db, "DELETE FROM TLUUVET WHERE SODONHANG = @I", "@I", eid);
                    SafeDeleteById(db, "DNHANVIEN", eid);
                }
                SafeDeleteById(db, "DCALAMVIEC", shiftId);
                RestoreOpeningConfigs(db, cfgRepo, cfgBackups);
            }
        }

        private static string CheckAllOtherEmployeeLookups(
            string db, UserSession adminSess, string activeEmpId, string folderId, string sepId, string hiddenEmpId, string tag)
        {
            Func<IEnumerable<string>, bool> onlyValid = ids =>
            {
                bool hasActive = false;
                foreach (string id in ids)
                {
                    if (id == folderId || id == sepId || id == hiddenEmpId)
                        return false;
                    if (id == activeEmpId)
                        hasActive = true;
                }
                return hasActive;
            };

            bool okEmpRepo = onlyValid(new EmployeeRepository(db).LoadAll().ConvertAll(x => x.Id));
            bool okFormRepo = onlyValid(new FormRepository(db).LoadAll("DNHANVIEN").ConvertAll(x => x.Id));
            bool okRp = onlyValid(new RewardPenaltyRepository(db).LoadActiveEmployees().ConvertAll(x => x.Id));
            bool okAdv = onlyValid(new SalaryAdvanceRepository(db).LoadActiveEmployees().ConvertAll(x => x.Id));
            bool okRn = onlyValid(new RepairNoticeRepository(db).LoadActiveEmployees().ConvertAll(x => x.Id));
            bool okSp = onlyValid(new ServicePaymentRepository(db).LoadEmployees().ConvertAll(x => x.Id));
            bool okUsr = onlyValid(new UserAdminRepository(db).LoadEmployees().ConvertAll(x => x.Key));

            string empTableId = new CatalogRepository(db).FindIdByTable(EmployeeText.TableName);
            bool okCfg = string.IsNullOrEmpty(empTableId)
                || onlyValid(new ConfigRepository(db).LoadLookup(empTableId, null).ConvertAll(x => x.Key));

            // Kiểm tra PayrollRepository (Tính lương & Chấm công) cũng không trả thư mục/phân cách/NV STATUS=0.
            var payrollSvc = new PayrollService(adminSess, PayrollMode.Payroll);
            PayrollCreateResult pr = payrollSvc.CreatePeriod(2, 2099, "Selftest cây " + tag);
            string periodId = pr.Ok && pr.Created != null ? pr.Created.Id : null;
            bool okPayroll = true;
            if (!string.IsNullOrEmpty(periodId))
            {
                var pRepo = new PayrollRepository(db);
                PayrollSheetData shPay = pRepo.LoadSheetForPayroll(periodId);
                PayrollSheetData shAtt = pRepo.LoadSheetForAttendance(periodId);
                okPayroll = shPay != null && onlyValid(shPay.Employees.ConvertAll(x => x.EmployeeId))
                    && shAtt != null && onlyValid(shAtt.Employees.ConvertAll(x => x.EmployeeId));
            }

            // Kiểm tra các hàm EmployeeExistsIn / LoadActiveEmployeeNameIn chặn thư mục, phân cách, NV STATUS=0.
            bool okValidateRefs = true;
            DbHelper.Read(db, conn =>
            {
                okValidateRefs = RewardPenaltyRepository.EmployeeExistsIn(conn, null, activeEmpId)
                    && !RewardPenaltyRepository.EmployeeExistsIn(conn, null, folderId)
                    && !RewardPenaltyRepository.EmployeeExistsIn(conn, null, sepId)
                    && !RewardPenaltyRepository.EmployeeExistsIn(conn, null, hiddenEmpId)
                    && SalaryAdvanceRepository.LoadActiveEmployeeNameIn(conn, null, activeEmpId) != null
                    && SalaryAdvanceRepository.LoadActiveEmployeeNameIn(conn, null, folderId) == null
                    && SalaryAdvanceRepository.LoadActiveEmployeeNameIn(conn, null, sepId) == null
                    && SalaryAdvanceRepository.LoadActiveEmployeeNameIn(conn, null, hiddenEmpId) == null;
                return 0;
            });

            Check("Nhân sự cây §5 #3 (mọi truy vấn chọn/lọc NV ở nơi khác không trả thư mục, phân cách, NV STATUS=0): đạt trên 9 nguồn",
                okEmpRepo && okFormRepo && okRp && okAdv && okRn && okSp && okUsr && okCfg && okPayroll && okValidateRefs,
                SingleLine("emp=" + okEmpRepo + ", form=" + okFormRepo + ", rp=" + okRp + ", adv=" + okAdv
                    + ", rn=" + okRn + ", sp=" + okSp + ", usr=" + okUsr + ", cfg=" + okCfg
                    + ", pay=" + okPayroll + ", ref=" + okValidateRefs));

            return periodId;
        }
    }
}
