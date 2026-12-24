using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Mật khẩu giảm đồ ở tầng Services (docs/specs/mat-khau-giam-do/nghiem-thu.md §1).</summary>
    public static partial class SelfTest
    {
        private static void ReducePasswordDbTests(string db, ConfigRepository configRepo, UserSession adminSession)
        {
            const string password = "Ab 1";
            string oldPassword = SystemConfig.PasswordGiamDo;
            bool oldRequired = SystemConfig.NhapMatKhauGiamDo;
            bool oldAllowAfterTemp = SystemConfig.ChoPhepThayDoiHoaDonSauKhiInTamTinh;
            ServiceOrderTestFixture fx = SeedServiceOrderFixture(db, adminSession);
            try
            {
                var svc = new TableService(adminSession);
                ServiceOrderHeader bill = svc.OpenTable(fx.TableEmptyId).Bill;
                fx.CreatedBillIds.Add(bill.Id);
                bill = svc.AddItem(bill.Id, fx.TableEmptyId, fx.ProdNormalId, 5m).Bill;
                string lineId = bill.Lines[0].Id;

                SaveReducePasswordConfig(db, configRepo, true, password, false);
                Check("MKGD §2 So y nguyên: đúng thì qua, null/khác hoa thường/thiếu khoảng trắng thì không",
                    TableService.IsReducePasswordAccepted(password) && !TableService.IsReducePasswordAccepted(null)
                    && !TableService.IsReducePasswordAccepted("ab 1") && !TableService.IsReducePasswordAccepted("Ab1")
                    && !TableService.IsReducePasswordAccepted(password + " "));

                ServiceOpResult noReduce = svc.ReduceLineQty(bill.Id, fx.TableEmptyId, lineId, 1m, true);
                ServiceOpResult badSet = svc.SetLineQty(bill.Id, fx.TableEmptyId, lineId, 2m, null, "sai");
                ServiceOpResult badDel = svc.DeleteLine(bill.Id, fx.TableEmptyId, lineId, "test", null, "");
                TableTransferResult badMove = svc.TransferItem(new TransferItemRequest
                {
                    SourceBillId = bill.Id, SourceTableId = fx.TableEmptyId, TargetTableId = fx.TableInUseId, LineId = lineId, TransferQty = 1m
                });
                Check("MKGD §4 Thiếu hoặc sai mật khẩu: giảm, đặt SL nhỏ hơn, xóa, chuyển món đều không ghi",
                    noReduce.ErrorMessage == ServiceOrderConstants.WrongReducePassword
                    && badSet.ErrorMessage == ServiceOrderConstants.WrongReducePassword
                    && badDel.ErrorMessage == ServiceOrderConstants.WrongReducePassword
                    && badMove.ErrorMessage == ServiceOrderConstants.WrongReducePassword
                    && ReducePasswordLineQty(db, lineId) == 5m);

                ServiceOpResult up = svc.SetLineQty(bill.Id, fx.TableEmptyId, lineId, 6m);
                ServiceOpResult plus = svc.IncreaseLineQty(bill.Id, fx.TableEmptyId, lineId, 1m);
                Check("MKGD §1 Đặt SL lớn hơn và nút + không cần mật khẩu", up.Ok && plus.Ok && ReducePasswordLineQty(db, lineId) == 7m);

                ServiceOpResult okReduce = svc.ReduceLineQty(bill.Id, fx.TableEmptyId, lineId, 1m, true, null, password);
                ServiceOpResult okSet = svc.SetLineQty(bill.Id, fx.TableEmptyId, lineId, 4m, null, password);
                TableTransferResult okMove = svc.TransferItem(new TransferItemRequest
                {
                    SourceBillId = bill.Id, SourceTableId = fx.TableEmptyId, TargetTableId = fx.TableInUseId, LineId = lineId,
                    TransferQty = 1m, ReducePassword = password
                });
                Check("MKGD §1 Đúng mật khẩu: giảm, đặt SL, chuyển món làm được",
                    okReduce.Ok && okSet.Ok && okMove.Ok && ReducePasswordLineQty(db, lineId) == 3m,
                    okReduce.ErrorMessage + " | " + okSet.ErrorMessage + " | " + okMove.ErrorMessage);

                var staffPerms = new FunctionPermissions(false);
                staffPerms.Add(ServiceOrderConstants.FuncXoaGiamMon, "Xóa giảm món", RoleModes.View);
                var staffSvc = new TableService(new UserSession { UserId = "u-mkgd", UserName = "mkgd", IsAdmin = false, DatabasePath = db, Permissions = staffPerms });
                BookingExec(db, "UPDATE TDONHANG SET SOLANINTAMTINH = 1 WHERE ID = @I", "@I", bill.Id);
                // Tài khoản khác vào bàn: máy trước phải nhả bàn (may-chu-may-con/nghiep-vu.md §3).
                svc.UnlockTable(fx.TableEmptyId);
                ServiceOpResult tmpReduce = staffSvc.ReduceLineQty(bill.Id, fx.TableEmptyId, lineId, 1m, true, null, password);
                ServiceOpResult tmpSet = staffSvc.SetLineQty(bill.Id, fx.TableEmptyId, lineId, 2m, null, password);
                ServiceOpResult tmpDel = staffSvc.DeleteLine(bill.Id, fx.TableEmptyId, lineId, "test", null, password);
                Check("MKGD §3 Phiếu đã in tạm tính: Xóa được nhờ mật khẩu, giảm và đặt SL vẫn chặn",
                    tmpReduce.ErrorMessage == ServiceOrderConstants.CannotReduceTempPrinted
                    && tmpSet.ErrorMessage == ServiceOrderConstants.CannotSetQtyTempPrinted && tmpDel.Ok,
                    tmpDel.ErrorMessage);
            }
            finally
            {
                CleanupServiceOrderFixture(db, fx);
                SaveReducePasswordConfig(db, configRepo, oldRequired, oldPassword, oldAllowAfterTemp);
            }
        }

        private static void SaveReducePasswordConfig(string db, ConfigRepository configRepo, bool required, string password, bool allowAfterTemp)
        {
            configRepo.Save(new[]
            {
                new ConfigChange { Name = "NhapMatKhauGiamDo", DataType = 3, IntValue = required ? 30 : 0 },
                new ConfigChange { Name = "PasswordGiamDo", DataType = 1, TextValue = password },
                new ConfigChange { Name = "ChoPhepThayDoiHoaDonSauKhiInTamTinh", DataType = 3, IntValue = allowAfterTemp ? 30 : 0 }
            }, "selftest");
            SystemConfig.Reload(db);
        }

        private static decimal ReducePasswordLineQty(string db, string lineId)
        {
            return DbHelper.Read(db, conn => DbHelper.Dec(DbHelper.Scalar(conn, null,
                "SELECT SLXUATCHUAQUYDOI FROM TDONHANGCHITIET WHERE ID = @I", "@I", lineId)));
        }
    }
}
