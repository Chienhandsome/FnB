using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-a (docs/specs/hddt-appfood-kzpos §2.1–§2.4, §3.1; AC1–AC4):
    /// ba lớp an toàn, kiểm tra kết nối giả lập, tự chọn dải ký hiệu, tự tắt khi đổi thông tin + nhật ký,
    /// cổng chờ MISA/FPT, Bkav/MobiFone, nâng schema 3→4, Placeholder ô bí mật HĐĐT và AppFood.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HddtKzposATests()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "kazuko-hddt-kzpos-a-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            bool oldSim = EInvoiceProviderRegistry.SimulatorEnabled;
            ThemeTokens oldTheme = ThemeManager.Current;
            try
            {
                string tempDb = Path.Combine(tempDir, "TEST.FDB");
                EInvoiceProviderRegistry.SimulatorEnabled = true;

                // Màn cấu hình đọc sẵn mã số thuế từ CSDL chính (theo-kivaro §7) nên phải có tệp thật.
                HddtKzposACreateMainDb(tempDb);
                HddtKzposACreateMainDb(Path.Combine(tempDir, "APPFOOD.FDB"));

                HddtKzposASchemaUpgradeTest(Path.Combine(tempDir, "UPGRADE.FDB"));
                HddtKzposAConfigUiTests(tempDb);
                HddtKzposAAppFoodSecretTest(Path.Combine(tempDir, "APPFOOD.FDB"));
                HddtKzposAThemeAndColorsTest();
            }
            catch (Exception ex)
            {
                Check("hddt-kzpos-a selftest không văng lỗi", false, SingleLine(ex.Message));
            }
            finally
            {
                EInvoiceProviderRegistry.SimulatorEnabled = oldSim;
                ThemeManager.Apply(oldTheme);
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

        private static void HddtKzposACreateMainDb(string path)
        {
            File.Copy(new DatabaseService().TemplatePath, path, true);
            File.SetAttributes(path, FileAttributes.Normal);
        }

        private static void HddtKzposASchemaUpgradeTest(string fakeMainDbPath)
        {
            string hddtPath = EInvoiceStore.EnsureCreated(fakeMainDbPath);
            using (FbConnection conn = KazukoConnection.Open(hddtPath))
            {
                // Đưa file HĐĐT về đúng trạng thái schema 3 cũ và chèn dữ liệu trước khi nâng cấp.
                string[] dropTo3 =
                {
                    "ALTER TABLE HDDT_KETNOI DROP GIOKIEM",
                    "ALTER TABLE HDDT_KETNOI DROP KETQUAKIEM",
                    "ALTER TABLE HDDT_KETNOI DROP LOIKIEM",
                    "ALTER TABLE HDDT_KETNOI DROP BAMKIEM",
                    "UPDATE HDDT_PHIENBAN SET PHIENBAN = 3"
                };
                foreach (string sql in dropTo3)
                {
                    using (FbTransaction tx = conn.BeginTransaction())
                    {
                        DbHelper.Exec(conn, tx, sql);
                        tx.Commit();
                    }
                }
                using (FbTransaction tx = conn.BeginTransaction())
                {
                    string encodedCfg = EInvoiceSettingsCodec.Encode(new Dictionary<string, string>
                    {
                        { UnsupportedEInvoiceProvider.KeyTaxCode, "0123456789" }
                    });
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO HDDT_KETNOI (ID, DCUAHANGID, NHACUNGCAP, MOITRUONG, CAUHINH, BIMAT, KYHIEUID, KYHIEU, MAUSO, THUESUAT, DANGDUNG, CHEDO, NGUOISUA, GIOSUA) " +
                        "VALUES ('K-OLD-1', '', 'gialap', 1, @C, '', 'sim-1', '1C26MGL', '1', '8', 1, 0, 'admin', @G)",
                        "@C", encodedCfg,
                        "@G", DateTime.Now);
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO HDDT_HOADON (ID, TDONHANGID, SOHD, NGAYBILL, DCUAHANGID, NHACUNGCAP, KHOA, LAN, KHOAHIEULUC, TRANGTHAI, TONGTIEN) " +
                        "VALUES ('HD-OLD-1', 'BILL-1', 'HD001', @G, '', 'gialap', 'K-OLD-HD', 1, 'BILL-1', 40, 100000)",
                        "@G", DateTime.Now);
                    tx.Commit();
                }
            }

            // Mở lại qua EInvoiceStore.EnsureCreated -> phải tự nâng 3 → 4 và giữ nguyên dữ liệu cũ.
            EInvoiceStore.EnsureCreated(fakeMainDbPath);
            int version;
            bool hasCols;
            int oldBillCount;
            using (FbConnection conn = KazukoConnection.Open(hddtPath))
            {
                version = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT MAX(PHIENBAN) FROM HDDT_PHIENBAN"));
                DataTable cols = DbHelper.Table(conn, null,
                    "SELECT TRIM(RDB$FIELD_NAME) FROM RDB$RELATION_FIELDS WHERE RDB$RELATION_NAME = 'HDDT_KETNOI'");
                var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (DataRow r in cols.Rows)
                    names.Add(Convert.ToString(r[0]).Trim());
                hasCols = names.Contains("GIOKIEM") && names.Contains("KETQUAKIEM")
                    && names.Contains("LOIKIEM") && names.Contains("BAMKIEM");
                oldBillCount = DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM HDDT_HOADON WHERE ID = 'HD-OLD-1'"));
            }

            var svc = new EInvoiceService(fakeMainDbPath);
            List<EInvoiceConnection> conns = svc.LoadConnections();
            bool connKept = conns.Count == 1 && conns[0].Id == "K-OLD-1" && conns[0].IsActive
                && conns[0].Get("taxCode") == "0123456789" && conns[0].Symbol == "1C26MGL";

            Check("hddt-kzpos-a schema 3->4: nâng lên phiên bản 4 đủ 4 cột mới và giữ nguyên dữ liệu cũ",
                version >= 4 && hasCols && connKept && oldBillCount == 1,
                "ver=" + version + ", cols=" + hasCols + ", conn=" + connKept + ", bills=" + oldBillCount);
        }

        private static void HddtKzposAConfigUiTests(string tempDbPath)
        {
            bool oldAutoInstall = WindowsFormsSynchronizationContext.AutoInstall;
            SynchronizationContext oldSyncContext = SynchronizationContext.Current;
            WindowsFormsSynchronizationContext testSyncContext = null;
            try
            {
                WindowsFormsSynchronizationContext.AutoInstall = false;
                testSyncContext = new WindowsFormsSynchronizationContext();
                SynchronizationContext.SetSynchronizationContext(testSyncContext);

                var session = new UserSession
                {
                    UserId = "admin-test",
                    UserName = "admin-test",
                    DisplayName = "Admin Test",
                    IsAdmin = true,
                    DatabasePath = tempDbPath,
                    Stores = new List<StoreRecord>(),
                    Permissions = new FunctionPermissions(true)
                };

                using (var host = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    ShowInTaskbar = false,
                    Location = new Point(-20000, -20000),
                    ClientSize = new Size(1340, 720)
                })
                {
                    var view = new EInvoiceConfigView(session) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    try
                    {
                    var svc = new EInvoiceService(tempDbPath);

                    // Chọn nhà cung cấp Giả lập
                    bool selectedSim = view.SelectProviderByCodeForTest(SimulatedEInvoiceProvider.ProviderCode);
                    Application.DoEvents();
                    var item0 = view.StoresForTest.Items[0] as EInvoiceStoreItem;
                    InputBox userBox = view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyUser);
                    InputBox passBox = view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyPassword);
                    InputBox taxBox = view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyTaxCode);

                    bool initialPlaceholderOk = passBox != null
                        && passBox.Text == ""
                        && passBox.Placeholder == EInvoiceConfigRules.SecretEmptyPlaceholder
                        && view.TemplateCodeBoxForTest.Placeholder == EInvoiceConfigRules.SymbolNotConnectedPlaceholder
                        && view.SymbolBoxForTest.Placeholder == EInvoiceConfigRules.SymbolNotConnectedPlaceholder
                        && item0 != null && item0.State == EInvoiceConfigState.Pending && item0.StateText == "Chờ cấu hình";

                    // AC1: lưu thông tin giả không kiểm -> lưu được, trạng thái "Đã lưu, chưa kiểm", Bật phát hành Enabled=false
                    userBox.Text = "user-sim";
                    passBox.Text = "MatKhauBanDau#1";
                    taxBox.Text = "0123456789";
                    Application.DoEvents();
                    bool disabledBeforeSave = view.ActiveCheckForTest.Text == "Bật phát hành" && !view.ActiveCheckForTest.Enabled;
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();

                    item0 = view.StoresForTest.Items[0] as EInvoiceStoreItem;
                    List<EInvoiceConnection> afterAc1 = svc.LoadConnections();
                    bool ac1Ok = selectedSim && disabledBeforeSave
                        && afterAc1.Count == 1 && !afterAc1[0].IsActive
                        && item0 != null && item0.State == EInvoiceConfigState.SavedUntested
                        && item0.StateText == "Đã lưu, chưa kiểm"
                        && !view.ActiveCheckForTest.Enabled;
                    Check("hddt-kzpos-a AC1: lưu thông tin giả không kiểm → lưu được, trạng thái Đã lưu chưa kiểm, Bật phát hành mờ",
                        ac1Ok,
                        "state=" + (item0 == null ? "null" : item0.StateText) + ", activeEn=" + view.ActiveCheckForTest.Enabled);

                    // §3.1: ô bí mật HĐĐT đã lưu để trống với Placeholder chuẩn, chưa lưu đúng chữ, để trống giữ cũ
                    bool secretSavedPhOk = passBox.Text == "" && passBox.Placeholder == EInvoiceConfigRules.SecretSavedPlaceholder;
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    string keptPass = svc.LoadConnections()[0].Get(UnsupportedEInvoiceProvider.KeyPassword);
                    Check("hddt-kzpos-a §3.1 HĐĐT: Placeholder ô bí mật chưa lưu / đã lưu đúng chữ và để trống khi lưu giữ mật khẩu cũ",
                        initialPlaceholderOk && secretSavedPhOk && keptPass == "MatKhauBanDau#1",
                        "init=" + initialPlaceholderOk + ", savedPh=" + passBox.Placeholder + ", kept=" + (keptPass == "MatKhauBanDau#1"));

                    // AC2a: kiểm tra giả lập lỗi -> Label kết quả hiện câu lỗi bền, không MessageBox, cửa hàng -> Lỗi kết nối + tooltip
                    taxBox.Text = SimulatedEInvoiceProvider.TaxFail;
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    int msgBeforeTest = Msg.CallsForTest;
                    view.TestButtonForTest.PerformClick();
                    WaitWhileBusy(view);
                    item0 = view.StoresForTest.Items[0] as EInvoiceStoreItem;
                    bool ac2FailOk = Msg.CallsForTest == msgBeforeTest
                        && view.TestResultLabelForTest.Visible
                        && view.TestResultLabelForTest.Text.IndexOf(SimulatedEInvoiceProvider.TaxFail, StringComparison.Ordinal) >= 0
                        && view.TestResultLabelForTest.ForeColor == ThemeManager.Current.Danger
                        && !view.ActiveCheckForTest.Enabled
                        && item0 != null && item0.State == EInvoiceConfigState.TestError
                        && item0.StateText == "Lỗi kết nối"
                        && view.StoresForTest.GetItemTooltip(0).IndexOf(SimulatedEInvoiceProvider.TaxFail, StringComparison.Ordinal) >= 0;

                    // AC2b: kiểm tra giả lập thành công -> tự lấy & chọn sẵn 1 dải, Bật phát hành bấm được
                    taxBox.Text = "0123456789";
                    Application.DoEvents();
                    view.TestButtonForTest.PerformClick();
                    WaitWhileBusy(view);
                    bool ac2OkOk = view.TestResultLabelForTest.Visible
                        && view.TestResultLabelForTest.ForeColor == ThemeManager.Current.Success
                        && view.TestResultLabelForTest.Text.IndexOf("0123456789", StringComparison.Ordinal) >= 0
                        && view.SymbolComboForTest.Items.Count == 1
                        && view.SymbolComboForTest.SelectedIndex == 0
                        && view.TemplateCodeBoxForTest.Text == "1"
                        && view.SymbolBoxForTest.Text == SimulatedEInvoiceProvider.SimSymbol
                        && view.ActiveCheckForTest.Enabled;

                    // Lưu chưa bật -> trạng thái Kết nối được, chưa bật phát hành
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    item0 = view.StoresForTest.Items[0] as EInvoiceStoreItem;
                    bool testedNotActiveOk = item0 != null
                        && item0.State == EInvoiceConfigState.TestedNotActive
                        && item0.StateText == "Kết nối được, chưa bật phát hành"
                        && view.ActiveCheckForTest.Enabled;

                    Check("hddt-kzpos-a AC2: kiểm tra lỗi hiện Label lỗi (không hộp thoại) & Lỗi kết nối; thành công tự chọn 1 dải & mở Bật phát hành",
                        ac2FailOk && ac2OkOk && testedNotActiveOk,
                        "fail=" + ac2FailOk + ", ok=" + ac2OkOk + ", blue=" + testedNotActiveOk + ", lbl=" + SingleLine(view.TestResultLabelForTest.Text));

                    // AC3: bật phát hành + lưu -> DANGDUNG=1; đổi mật khẩu + Lưu -> DANGDUNG=0 và nhật ký có "Tắt do đổi thông tin"
                    view.ActiveCheckForTest.Checked = true;
                    Application.DoEvents();
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    EInvoiceConnection activeConn = svc.LoadConnections()[0];
                    item0 = view.StoresForTest.Items[0] as EInvoiceStoreItem;
                    bool activeSavedOk = activeConn.IsActive && item0 != null
                        && item0.State == EInvoiceConfigState.Active
                        && item0.StateText == "Đang phát hành · Thủ công";

                    passBox.Text = "MatKhauMoi#2";
                    Application.DoEvents();
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    EInvoiceConnection afterPwdChange = svc.LoadConnections()[0];
                    List<EInvoiceLogEntry> logs = svc.GetConnectionLogs();
                    bool hasDisableLog = logs.Any(l => l.Message != null && l.Message.IndexOf(EInvoiceConfigRules.AutoDisableLogReason, StringComparison.Ordinal) >= 0);
                    Check("hddt-kzpos-a AC3: đã bật rồi đổi mật khẩu + Lưu → DANGDUNG về 0 và nhật ký ghi Tắt do đổi thông tin",
                        activeSavedOk && !afterPwdChange.IsActive && hasDisableLog,
                        "wasActive=" + activeSavedOk + ", nowActive=" + afterPwdChange.IsActive + ", log=" + hasDisableLog);

                    // AC4: chọn MISA, FPT -> nhãn Cổng chờ sẵn, chỉ thấy câu cổng chờ, nút Lưu không Visible
                    bool comboHasPlaceholderLabels = false;
                    bool comboHasOldLabel = false;
                    foreach (object obj in view.ProviderComboForTest.Items)
                    {
                        string t = obj.ToString();
                        if (t.IndexOf("MISA", StringComparison.Ordinal) >= 0 && t.IndexOf(EInvoiceConfigRules.PlaceholderTagText, StringComparison.Ordinal) >= 0)
                            comboHasPlaceholderLabels = true;
                        if (t.IndexOf("chưa hỗ trợ", StringComparison.OrdinalIgnoreCase) >= 0)
                            comboHasOldLabel = true;
                    }
                    view.SelectProviderByCodeForTest("misa");
                    Application.DoEvents();
                    bool misaOk = view.PlaceholderNoticeForTest.Visible
                        && view.PlaceholderNoticeForTest.Text == EInvoiceConfigRules.PlaceholderNotice("MISA")
                        && !view.SaveButtonForTest.Visible
                        && !view.RevertButtonForTest.Visible
                        && !view.TestButtonForTest.Visible
                        && !view.ActiveCheckForTest.Visible;
                    view.SelectProviderByCodeForTest("fpt");
                    Application.DoEvents();
                    bool fptOk = view.PlaceholderNoticeForTest.Visible
                        && view.PlaceholderNoticeForTest.Text == EInvoiceConfigRules.PlaceholderNotice("FPT")
                        && !view.SaveButtonForTest.Visible;
                    Check("hddt-kzpos-a AC4: chọn MISA/FPT hiện nhãn Cổng chờ sẵn, chỉ hiện câu cổng chờ, ẩn ô và nút Lưu",
                        comboHasPlaceholderLabels && !comboHasOldLabel && misaOk && fptOk,
                        "lbl=" + comboHasPlaceholderLabels + ", old=" + comboHasOldLabel + ", misa=" + misaOk + ", fpt=" + fptOk);

                    // §2.2 & §2.3 Bkav: dòng chỉ đọc "Mẫu số, ký hiệu: Bkav tự cấp", 2 nút Tạo hóa đơn / Tạo & ký HSM lưu đúng khóa autoSign
                    view.SelectProviderByCodeForTest(BkavEInvoiceProvider.ProviderCode);
                    Application.DoEvents();
                    bool bkavUiOk = view.BkavSymbolNoteForTest.Visible
                        && view.BkavSymbolNoteForTest.Text == EInvoiceConfigRules.BkavAutoSymbolText
                        && !view.TemplateCodeBoxForTest.Visible
                        && !view.SymbolBoxForTest.Visible
                        && !view.GetSymbolsButtonForTest.Visible
                        && view.BkavCreateOnlyForTest.Visible && view.BkavCreateOnlyForTest.Text == "Tạo hóa đơn"
                        && view.BkavCreateSignHsmForTest.Visible && view.BkavCreateSignHsmForTest.Text == "Tạo & ký HSM";
                    view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyPartnerGuid).Text = "guid-bkav-test";
                    view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyPartnerToken).Text = "token-bkav-test";
                    view.FindFieldBoxForTest(UnsupportedEInvoiceProvider.KeyTaxCode).Text = "0100109106";
                    view.BkavCreateOnlyForTest.Checked = true;
                    Application.DoEvents();
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    string bkavCreateVal = svc.LoadConnections()[0].Get(BkavEInvoiceProvider.KeyAutoSign);
                    view.BkavCreateSignHsmForTest.Checked = true;
                    Application.DoEvents();
                    view.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    string bkavHsmVal = svc.LoadConnections()[0].Get(BkavEInvoiceProvider.KeyAutoSign);
                    Check("hddt-kzpos-a §2.2/§2.3 Bkav: dòng Bkav tự cấp, 2 nút Tạo hóa đơn (có) / Tạo & ký HSM (không) lưu đúng khóa cũ",
                        bkavUiOk && bkavCreateVal == "có" && bkavHsmVal == "không",
                        "ui=" + bkavUiOk + ", create=" + bkavCreateVal + ", hsm=" + bkavHsmVal);

                    // §2.3 MobiFone Q5 + giải thích Thủ công / Tự động + bố cục không tràn
                    view.SelectProviderByCodeForTest(MobifoneEInvoiceProvider.ProviderCode);
                    Application.DoEvents();
                    bool mobiOk = view.MobifoneTypeLabelForTest.Visible
                        && view.MobifoneTypeLabelForTest.Text == EInvoiceConfigRules.MobifoneInvoiceTypeText
                        && !view.ModeAutoForTest.Enabled
                        && view.ModeManualNoteForTest.Visible && !string.IsNullOrWhiteSpace(view.ModeManualNoteForTest.Text)
                        && view.ModeAutoNoteForTest.Visible && !string.IsNullOrWhiteSpace(view.ModeAutoNoteForTest.Text);
                    Check("hddt-kzpos-a §2.3/Q5 MobiFone & giải thích chế độ: hiện dòng máy tính tiền chỉ đọc, chặn Tự động, đủ giải thích 2 chế độ",
                        mobiOk,
                        "type=" + SingleLine(view.MobifoneTypeLabelForTest.Text) + ", autoEn=" + view.ModeAutoForTest.Enabled);

                    // Kiểm bố cục 125% DPI ở 1366x768 (chiều cao nội dung <= 728px)
                    view.SelectProviderByCodeForTest(VnptEInvoiceProvider.ProviderCode);
                    Application.DoEvents();
                    int maxAllowedH = (int)Math.Ceiling(680 * (view.DeviceDpi / 96f));
                    Check("hddt-kzpos-a bố cục: nhà cung cấp nhiều ô nhất (VNPT) gọn trong khung không tràn dọc",
                        view.ContentBottomForTest > 0 && view.ContentBottomForTest <= maxAllowedH,
                        "bottom=" + view.ContentBottomForTest + ", limit=" + maxAllowedH + ", dpi=" + view.DeviceDpi);
                    }
                    finally
                    {
                        host.Close();
                    }
                }
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(oldSyncContext);
                WindowsFormsSynchronizationContext.AutoInstall = oldAutoInstall;
                if (testSyncContext != null)
                    testSyncContext.Dispose();
            }
        }

        private static void HddtKzposAAppFoodSecretTest(string tempDbPath)
        {
            var session = new UserSession
            {
                UserId = "admin-af",
                UserName = "admin-af",
                DisplayName = "Admin AF",
                IsAdmin = true,
                DatabasePath = tempDbPath,
                Stores = new List<StoreRecord>(),
                Permissions = new FunctionPermissions(true)
            };
            var svc = new AppFoodService(session);
            using (var host = new Form
            {
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                Location = new Point(-20000, -20000),
                ClientSize = new Size(1280, 720)
            })
            {
                var panel = new AppFoodConfigPanel(session, svc) { Dock = DockStyle.Fill };
                host.Controls.Add(panel);
                host.Show();
                Application.DoEvents();
                try
                {
                    bool unsavedOk = panel.ClientSecretBoxForTest.Text == ""
                        && panel.ClientSecretBoxForTest.Placeholder == EInvoiceConfigRules.SecretEmptyPlaceholder;
                    panel.ClientSecretBoxForTest.Text = "af-secret-01";
                    Application.DoEvents();
                    panel.SaveButtonForTest.PerformClick();
                    Application.DoEvents();

                    bool savedOk = panel.ClientSecretBoxForTest.Text == ""
                        && panel.ClientSecretBoxForTest.Placeholder == EInvoiceConfigRules.SecretSavedPlaceholder;

                    // Lưu lại khi ô trống -> phải giữ nguyên secret cũ
                    panel.SaveButtonForTest.PerformClick();
                    Application.DoEvents();
                    AppFoodConnection reloaded = svc.LoadConnections("").FirstOrDefault();
                    bool keptOk = reloaded != null && reloaded.ClientSecret == "af-secret-01";

                    Check("hddt-kzpos-a §3.1 AppFood: Placeholder Client Secret chưa lưu / đã lưu đúng chữ và trống = giữ cũ",
                        unsavedOk && savedOk && keptOk,
                        "unsaved=" + unsavedOk + ", savedPh=" + panel.ClientSecretBoxForTest.Placeholder + ", kept=" + keptOk);
                }
                finally
                {
                    host.Close();
                }
            }
        }

        private static void HddtKzposAThemeAndColorsTest()
        {
            bool allThemesOk = true;
            foreach (ThemeTokens t in BuiltInThemes.All())
            {
                ThemeManager.Apply(t);
                bool dotsOk = EInvoiceStoreListBox.DotColor(EInvoiceConfigState.Pending, t) == t.TextMuted
                    && EInvoiceStoreListBox.DotColor(EInvoiceConfigState.SavedUntested, t) == t.Warning
                    && EInvoiceStoreListBox.DotColor(EInvoiceConfigState.TestedNotActive, t) == t.Info
                    && EInvoiceStoreListBox.DotColor(EInvoiceConfigState.Active, t) == t.Success
                    && EInvoiceStoreListBox.DotColor(EInvoiceConfigState.TestError, t) == t.Danger;
                if (!dotsOk)
                    allThemesOk = false;
            }
            Check("hddt-kzpos-a màu 5 mức trạng thái theo ThemeTokens trên đủ 5 bảng màu", allThemesOk);
        }

        private static void WaitWhileBusy(EInvoiceConfigView view)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(5);
            while (view.IsBusyForTest && DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
            Application.DoEvents();
        }
    }
}
