using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-b (docs/specs/hddt-appfood-kzpos §2.5, §4 Q1, AC5):
    /// ẩn/hiện nút Xuất HĐĐT trên hộp Thanh toán desktop và cảm ứng, luồng khách đủ/thiếu thông tin,
    /// bill không gắn khách + hộp người mua nhỏ, hàng đợi NGUON=1 ở chế độ Thủ công, hồi quy NGUON=0,
    /// nâng schema file HĐĐT 4→5, chịu lỗi khi đưa vào hàng đợi và 5 bảng màu.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class HddtKzposBEnv
        {
            public string TempDir;
            public string TempDb;
            public string StoreId;
            public string WarehouseId;
            public string AreaId;
            public string UnitId;
            public string GroupId;
            public string ProdId;
            public string CustValidId;
            public string CustMissingAddrId;
            public string CustMissingAddrName;
            public UserSession Session;
            public TableService TableService;
        }

        private static void HddtKzposBTests(string sourceDb)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-hddt-kzpos-b-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            bool oldSim = EInvoiceProviderRegistry.SimulatorEnabled;
            ThemeTokens oldTheme = ThemeManager.Current;
            try
            {
                EInvoiceProviderRegistry.SimulatorEnabled = true;

                HddtKzposBSchemaUpgrade4To5Test(Path.Combine(tempDir, "UPGRADE45.FDB"));

                HddtKzposBEnv env = HddtKzposBCreateEnv(sourceDb, tempDir);
                HddtKzposBVisibilityTests(env);
                HddtKzposBAc5bManualSuccessTests(env);
                HddtKzposBAc5cMissingBuyerInfoTests(env);
                HddtKzposBWalkInBuyerTests(env);
                HddtKzposBSource0RegressionTest(env);
                HddtKzposBEnqueueErrorAndThemeTests(env);
            }
            catch (Exception ex)
            {
                Check("hddt-kzpos-b selftest không văng lỗi", false, SingleLine(ex.Message));
            }
            finally
            {
                EInvoiceProviderRegistry.SimulatorEnabled = oldSim;
                ThemeManager.Apply(oldTheme);
                try { SystemConfig.Reload(sourceDb); } catch { }
                try
                {
                    FbConnection.ClearAllPools();
                    if (Directory.Exists(tempDir))
                        Directory.Delete(tempDir, true);
                }
                catch
                {
                }
            }
        }

        private static HddtKzposBEnv HddtKzposBCreateEnv(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_B.FDB");
            File.Copy(sourceDb, tempDb, true);

            var cfgRepo = new ConfigRepository(tempDb);
            cfgRepo.Save(new[]
            {
                new ConfigChange { Name = "BatBuocInKhiThanhToan", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "BatBuocNhapNhanVienBanHang", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "BatChucNangKiemSoatOrder", DataType = 3, IntValue = 0 },
                new ConfigChange { Name = "CachChonNgayGiaoDich", DataType = 3, IntValue = 1 },
                new ConfigChange { Name = "ChoPhepKhachNo", DataType = 3, IntValue = 0 }
            }, "selftest-b");
            SystemConfig.Reload(tempDb);

            var env = new HddtKzposBEnv { TempDir = tempDir, TempDb = tempDb };
            string tag = DbHelper.NewId().Substring(0, 6);
            DateTime now = new InvoiceNumberRepository(tempDb).GetServerTimestamp();

            DbHelper.InTransaction(tempDb, (conn, tx) =>
            {
                env.StoreId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DCUAHANG WHERE STATUS = 30 ORDER BY NAME")) ?? "";
                env.UnitId = DbHelper.Str(DbHelper.Scalar(conn, tx, "SELECT FIRST 1 ID FROM DDONVITINH WHERE STATUS = 30 ORDER BY NAME"));

                env.WarehouseId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHOHANG (ID, NAME, STATUS, DCUAHANGID, USERCREATEDID, TIMECREATED) VALUES (@I, @N, 30, @S, 'selftest', @T)",
                    "@I", env.WarehouseId, "@N", "KHO B " + tag, "@S", env.StoreId, "@T", now);

                env.AreaId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHUVUC (ID, NAME, DKHOHANGID, DGIAMATHANGID, CACHTINHGIO, TABHIENTHI, STATUS, PARENTID, PARENTDIR, SORTORDER, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, @W, '1', 1, 0, 30, '', '', 'ZZHB1', 'selftest', @T)",
                    "@I", env.AreaId, "@N", "KV B " + tag, "@W", env.WarehouseId, "@T", now);

                env.GroupId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DNHOMMATHANG (ID, NAME, CODE, DLOAIDOID, PARENTID, PARENTDIR, SORTORDER, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, '', '1', '', '', 'ZZHB1', 30, 'selftest', @T)",
                    "@I", env.GroupId, "@N", "Nhom B " + tag, "@T", now);

                env.ProdId = InsertTouchProduct(conn, tx, "Ca Phe B " + tag, env.GroupId, env.UnitId, "0", 45000m, 45000m, 0, 0, null, now);

                string stockOrderId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO TDONHANG (ID, NAME, LOAI, STATUS, DATHANHTOAN, NGAY, DKHONHAPID, DCUAHANGID, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @N, 97, 30, 0, @D, @W, @S, 'selftest', @T)",
                    "@I", stockOrderId, "@N", "TON-B-" + tag, "@D", now.Date, "@W", env.WarehouseId, "@S", env.StoreId, "@T", now);
                InsertOpeningStockLine(conn, tx, stockOrderId, env.ProdId, env.UnitId, env.WarehouseId, 500m, now);

                env.CustValidId = DbHelper.NewId();
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, EMAIL, DIENTHOAI, MASOTHUE, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, @DC, @EM, '0909000111', '', 0, 0, 30, 'selftest', @T)",
                    "@I", env.CustValidId, "@M", "KHOK-" + tag, "@N", "Nguyen Van Hop Le " + tag,
                    "@DC", "12 Le Loi, Q1", "@EM", "hople@example.com", "@T", now);

                env.CustMissingAddrId = DbHelper.NewId();
                env.CustMissingAddrName = "Cty Thieu Dia Chi " + tag;
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DKHACHHANG (ID, MAKHACH, NAME, DIACHI, EMAIL, DIENTHOAI, MASOTHUE, DIEMTICHLUYBANDAU, GIABAN, STATUS, USERCREATEDID, TIMECREATED) " +
                    "VALUES (@I, @M, @N, '', 'thieudc@example.com', '0909000222', '0101234567', 0, 0, 30, 'selftest', @T)",
                    "@I", env.CustMissingAddrId, "@M", "KHMST-" + tag, "@N", env.CustMissingAddrName, "@T", now);
            });

            env.Session = new UserSession
            {
                UserId = "selftest-b-admin",
                UserName = "admin_b",
                DisplayName = "Admin B",
                RoleText = "Quản trị viên",
                IsAdmin = true,
                DatabasePath = tempDb,
                CurrentStore = new StoreRecord { Id = env.StoreId, Name = "Cửa hàng B" },
                Stores = new List<StoreRecord> { new StoreRecord { Id = env.StoreId, Name = "Cửa hàng B" } },
                Permissions = new FunctionPermissions(true)
            };
            env.TableService = new TableService(env.Session);
            return env;
        }

        private static ServiceOrderHeader HddtKzposBOpenBill(HddtKzposBEnv env, string suffix, string customerId)
        {
            DateTime now = new InvoiceNumberRepository(env.TempDb).GetServerTimestamp();
            string tableId = null;
            DbHelper.InTransaction(env.TempDb, (conn, tx) =>
            {
                tableId = InsertTestTable(conn, tx, "B-" + suffix + "-" + DbHelper.NewId().Substring(0, 4), env.AreaId, 0, now);
            });
            ServiceOpResult open = env.TableService.OpenTable(tableId, true);
            if (!open.Ok || open.Bill == null)
                throw new InvalidOperationException("OpenTable failed: " + open.ErrorMessage);
            ServiceOpResult add = env.TableService.AddItem(open.Bill.Id, tableId, env.ProdId, 2m);
            if (!add.Ok || add.Bill == null)
                throw new InvalidOperationException("AddItem failed: " + add.ErrorMessage);
            if (!string.IsNullOrEmpty(customerId))
            {
                DbHelper.InTransaction(env.TempDb, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx, "UPDATE TDONHANG SET DKHACHHANGID = @C WHERE ID = @I",
                        "@C", customerId, "@I", add.Bill.Id);
                });
            }
            return add.Bill;
        }

        private static void HddtKzposBSaveConnection(HddtKzposBEnv env, string providerCode, bool isActive, EInvoiceIssueMode mode)
        {
            string hddtPath = EInvoiceStore.EnsureCreated(env.TempDb);
            var repo = new EInvoiceRepository(hddtPath);
            var conn = new EInvoiceConnection
            {
                StoreId = env.StoreId,
                ProviderCode = providerCode,
                SymbolId = "sim-1",
                Symbol = SimulatedEInvoiceProvider.SimSymbol,
                TemplateCode = "1",
                DefaultTaxCode = "8",
                IsActive = isActive,
                Mode = mode,
                AutoSince = mode == EInvoiceIssueMode.Auto ? (DateTime?)DateTime.Now.AddMinutes(-5) : null,
                LastTestAt = DateTime.Now,
                LastTestOk = true,
                LastTestMessage = "OK",
                ModifiedBy = "admin_b"
            };
            conn.Settings[UnsupportedEInvoiceProvider.KeyTaxCode] = "0123456789";
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(providerCode);
            conn.TestedHash = EInvoiceConfigRules.ComputeCredentialsHash(conn, p);
            repo.SaveConnection(conn, EInvoiceSettingsCodec.Encode(conn.Settings), "");
        }

        private static bool HddtKzposBIsBillPaid(string dbPath, string billId)
        {
            return DbHelper.Read(dbPath, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(DATHANHTOAN, 0) FROM TDONHANG WHERE ID = @I", "@I", billId)) == 30);
        }

        private static void HddtKzposBSchemaUpgrade4To5Test(string fakeMainDbPath)
        {
            string hddtPath = EInvoiceStore.EnsureCreated(fakeMainDbPath);
            DateTime oldTime = new DateTime(2026, 12, 10, 9, 30, 0);
            using (FbConnection conn = KazukoConnection.Open(hddtPath))
            {
                string[] downTo4 =
                {
                    "ALTER TABLE HDDT_TUDONG DROP NGUON",
                    "ALTER TABLE HDDT_TUDONG DROP NGUOIMUA",
                    "UPDATE HDDT_PHIENBAN SET PHIENBAN = 4"
                };
                foreach (string sql in downTo4)
                {
                    using (FbTransaction tx = conn.BeginTransaction())
                    {
                        DbHelper.Exec(conn, tx, sql);
                        tx.Commit();
                    }
                }
                using (FbTransaction tx = conn.BeginTransaction())
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO HDDT_TUDONG (TDONHANGID, DCUAHANGID, TRANGTHAI, SOLANTHU, LANTHUKE, LYDO, GIOTAO, GIOSUA) " +
                        "VALUES ('OLD-AUTO-1', 'S1', 0, 2, @T, 'Cho thu lai', @T, @T)",
                        "@T", oldTime);
                    tx.Commit();
                }
            }

            EInvoiceStore.EnsureCreated(fakeMainDbPath);
            int ver;
            bool hasCols;
            using (FbConnection conn = KazukoConnection.Open(hddtPath))
            {
                ver = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM HDDT_PHIENBAN"));
                DataTable cols = DbHelper.Table(conn, null,
                    "SELECT TRIM(RDB$FIELD_NAME) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = 'HDDT_TUDONG'");
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow r in cols.Rows)
                    names.Add(Convert.ToString(r[0]).Trim());
                hasCols = names.Contains("NGUON") && names.Contains("NGUOIMUA");
            }

            EInvoiceAutoItem kept = new EInvoiceAutoRepository(hddtPath).GetByBillId("OLD-AUTO-1");
            bool keptOk = kept != null && kept.StoreId == "S1" && kept.State == EInvoiceAutoState.Waiting
                && kept.Attempts == 2 && kept.Reason == "Cho thu lai"
                && kept.Source == EInvoiceAutoSource.Auto && kept.BuyerData == null;

            Check("hddt-kzpos-b schema 4->5: nâng lên phiên bản 5 đủ cột NGUON/NGUOIMUA, giữ dữ liệu HDDT_TUDONG cũ (NGUON NULL = 0)",
                ver == 5 && hasCols && keptOk,
                "ver=" + ver + ", cols=" + hasCols + ", kept=" + keptOk);
        }

        private static void HddtKzposBVisibilityTests(HddtKzposBEnv env)
        {
            ServiceOrderHeader bill = HddtKzposBOpenBill(env, "VIS", env.CustValidId);
            PaymentDialogContext ctx = env.TableService.PreparePayment(bill.Id, bill.TableId);

            // AC5a-1: chưa có file _HDDT.FDB -> ẩn trên cả desktop và cảm ứng, và không tự tạo file _HDDT.FDB
            string einvPath = EInvoiceStore.PathFor(env.TempDb);
            bool noFileBefore = !File.Exists(einvPath);
            bool dtHiddenNoFile, tcHiddenNoFile;
            HddtKzposBCheckToggleVisible(env, ctx, out dtHiddenNoFile, out tcHiddenNoFile);
            bool noFileAfter = !File.Exists(einvPath);

            // AC5a-2: có kết nối nhưng chưa Bật phát hành (IsActive=false) -> ẩn
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, false, EInvoiceIssueMode.Manual);
            bool dtHiddenInactive, tcHiddenInactive;
            HddtKzposBCheckToggleVisible(env, ctx, out dtHiddenInactive, out tcHiddenInactive);

            // AC5a-3: nhà cung cấp chưa hỗ trợ (misa) dù IsActive=true -> ẩn
            HddtKzposBSaveConnection(env, "misa", true, EInvoiceIssueMode.Manual);
            bool dtHiddenUnsupported, tcHiddenUnsupported;
            HddtKzposBCheckToggleVisible(env, ctx, out dtHiddenUnsupported, out tcHiddenUnsupported);

            Check("hddt-kzpos-b AC5a: cửa hàng chưa bật phát hành (chưa cấu hình / tắt / chưa hỗ trợ) → nút Xuất HĐĐT không Visible (desktop & cảm ứng)",
                noFileBefore && noFileAfter
                && !dtHiddenNoFile && !tcHiddenNoFile
                && !dtHiddenInactive && !tcHiddenInactive
                && !dtHiddenUnsupported && !tcHiddenUnsupported,
                "noFile=" + noFileAfter + ", dt=" + dtHiddenNoFile + "/" + dtHiddenInactive + "/" + dtHiddenUnsupported
                + ", tc=" + tcHiddenNoFile + "/" + tcHiddenInactive + "/" + tcHiddenUnsupported);

            // Chế độ Tự động -> ẩn trên cả desktop và cảm ứng
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Auto);
            bool dtHiddenAuto, tcHiddenAuto;
            HddtKzposBCheckToggleVisible(env, ctx, out dtHiddenAuto, out tcHiddenAuto);
            Check("hddt-kzpos-b chế độ Tự động: nút Xuất HĐĐT ẩn trên cả hộp Thanh toán desktop và cảm ứng",
                !dtHiddenAuto && !tcHiddenAuto,
                "dtAuto=" + dtHiddenAuto + ", tcAuto=" + tcHiddenAuto);
        }

        private static void HddtKzposBCheckToggleVisible(
            HddtKzposBEnv env,
            PaymentDialogContext ctx,
            out bool desktopVisible,
            out bool touchVisible)
        {
            using (var dt = new PaymentDialog(env.TableService, env.Session, ctx) { SuppressPopup = true })
            {
                ShowFormOffscreen(dt, dt.Size);
                try { desktopVisible = dt.EInvoiceCheckForTest.Visible; }
                finally { dt.Close(); }
            }
            using (var tc = new TouchPaymentDialog(env.TableService, env.Session, ctx, false) { SuppressPopup = true })
            {
                ShowFormOffscreen(tc, new Size(1366, 768));
                try { touchVisible = tc.EInvoiceToggleForTest.Visible; }
                finally { tc.Close(); }
            }
        }

        private static void HddtKzposBSource0RegressionTest(HddtKzposBEnv env)
        {
            HddtKzposBSaveConnection(env, SimulatedEInvoiceProvider.ProviderCode, true, EInvoiceIssueMode.Manual);

            ServiceOrderHeader b0 = HddtKzposBOpenBill(env, "R0", env.CustValidId);
            ServiceOrderHeader b1 = HddtKzposBOpenBill(env, "R1", env.CustValidId);
            PaymentExecutionResult pay0 = env.TableService.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = b0.Id,
                PrimaryTableId = b0.TableId,
                CustomerId = env.CustValidId,
                CashTendered = b0.TongCong,
                ConfirmDateTransfer = true
            });
            PaymentExecutionResult pay1 = env.TableService.ExecutePayment(new PaymentRequest
            {
                PrimaryBillId = b1.Id,
                PrimaryTableId = b1.TableId,
                CustomerId = env.CustValidId,
                CashTendered = b1.TongCong,
                ConfirmDateTransfer = true
            });

            string hddtPath = EInvoiceStore.EnsureCreated(env.TempDb);
            var autoRepo = new EInvoiceAutoRepository(hddtPath);
            DateTime now = DbHelper.Now();
            autoRepo.InsertIfMissing(new EInvoiceAutoItem
            {
                BillId = b0.Id,
                StoreId = env.StoreId,
                State = EInvoiceAutoState.Waiting,
                Attempts = 0,
                NextRetryAt = now.AddMinutes(-1),
                CreatedAt = now.AddMinutes(-1),
                ModifiedAt = now.AddMinutes(-1),
                Source = EInvoiceAutoSource.Auto
            });
            autoRepo.InsertIfMissing(new EInvoiceAutoItem
            {
                BillId = b1.Id,
                StoreId = env.StoreId,
                State = EInvoiceAutoState.Waiting,
                Attempts = 0,
                NextRetryAt = now.AddMinutes(-1),
                CreatedAt = now,
                ModifiedAt = now,
                Source = EInvoiceAutoSource.PaymentDialog
            });

            var queue = new EInvoiceAutoQueue();
            queue.RunOnceFor(env.TempDb, env.Session, now.AddSeconds(5));

            EInvoiceAutoItem after0 = autoRepo.GetByBillId(b0.Id);
            EInvoiceAutoItem after1 = autoRepo.GetByBillId(b1.Id);
            EInvoiceRecord rec0 = EInvoiceService.FindHoldingRecord(env.TempDb, b0.Id);
            EInvoiceRecord rec1 = EInvoiceService.FindHoldingRecord(env.TempDb, b1.Id);

            bool ok = pay0.Ok && pay1.Ok
                && after0 != null && after0.Source == EInvoiceAutoSource.Auto && after0.State == EInvoiceAutoState.Waiting && rec0 == null
                && after1 != null && after1.Source == EInvoiceAutoSource.PaymentDialog && after1.State == EInvoiceAutoState.Done
                && rec1 != null && rec1.Status == EInvoiceStatus.Succeeded;

            Check("hddt-kzpos-b hồi quy: dòng NGUON=0 ở cửa hàng Thủ công KHÔNG bị xử lý, dòng NGUON=1 cùng cửa hàng vẫn xuất Thành công",
                ok,
                "b0=" + (after0 == null ? "null" : after0.State.ToString()) + "/rec0=" + (rec0 != null)
                + ", b1=" + (after1 == null ? "null" : after1.State.ToString()) + "/rec1=" + (rec1 == null ? "null" : rec1.Status.ToString()));
        }
    }
}
