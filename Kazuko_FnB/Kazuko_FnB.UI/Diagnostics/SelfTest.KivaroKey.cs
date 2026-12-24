using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest đợt 1 chuyển sang Kivaro FnB (docs/specs/theo-kivaro: nghiep-vu.md §1, §2, §5; bo-cai.md §1):
    /// khóa thử và key mẫu chỉ đặt tại file này (lấy từ KV §11), mọi ca ghi tệp dùng thư mục tạm riêng,
    /// tuyệt đối không đụng ProgramData hay registry thật.
    /// </summary>
    public static partial class SelfTest
    {
        private const string KivaroTestGuid = "11111111-2222-3333-4444-555555555555";
        private const string KivaroTestVol = "1A2B3C4D";
        private const string KivaroTestMachine = "KVR-EF50-BGX4-TR82-5FWC";
        private const string KivaroTestPublicKey =
            "<RSAKeyValue><Modulus>wWQjnh9Q8WdgwysFX1TqQFjJwx/A3avhA9Y0VlMx+Rld8yEgipuG72mGhuUdWzwmYruXPf1dvS6npbA5V4EXJua5ovmIiugmwA6TDioc//A94zDC7J+7MvbWVmmVXDJwXHh67QtN2614+pErr+A8q3TEehTPmfxGUhBb5dFR/35kr2uFJq5uuJERZ9tQkizcGP5Zu8uGRQSbk3UrAWR+oZIW1K5TnisbXA51NxwGHTMPPQI2T6uqEaesyW2iop49ZNYpkCXc5yrwcNMLjjZDJIcjrYluOoTQAA1JpHlN7pZgaDvdZoUNoLijR/TNszUd1QIsRLbFIlTGAdaBQ4w/OQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";
        private const string KivaroSampleKey =
            "KIVARO-LICENSE-1\n" +
            "cHJvZHVjdD1LSVZBUk8tS0FSQU9LRQppZD1LVlItTTEKY3VzdG9tZXI9S2FyYW9rZSBUaHUgTmdoaWVtCmVkaXRpb249UFJPCmlzc3VlZD0yMDI2LTEyLTI0VDAwOjAwOjAwWgpleHBpcmVzPTIwMjctMTItMjRUMTY6NTk6NTlaCm1hY2hpbmU9S1ZSLUVGNTAtQkdYNC1UUjgyLTVGV0MKbW9kZT1PTkxJTkUKb2ZmbGluZT0zMA==\n" +
            "u75bLS/nzj40mgVLl8L8BtUCWTGnwPZC9Ru+YZNoMYYZd2sRIoIoTkYCkGO4XjXugIe7Xy5u/+ahcSii7N+juCWjvtKJFbyysSempXHJdKJAacABao+TGkkqkAltG+hhuW0t85vII0O36S3sn18N/HlMPIbVJK9nTqRKRWtK64wNLBiXtmMHIECW9Q/CamhSqfiogo9wY/v03WWxGcWNAAAQuK2wYugwkPUEtLnTbOEkoMdYoBizN0pp9qOxsclsun7uzlF/o7dvIh3uXm+nFBkV0TQRqjTK4DgGbWJA69BlYavtI1d2I1tCSTsgQP538wqApFFWlcYBzxnMjzZsQQ==\n";

        private static void KivaroKeyTests(string db)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string dbDir = Path.GetDirectoryName(Path.GetFullPath(db)) ?? ".";
            string tempDir = Path.Combine(dbDir, "st-kivaro-" + tag);

            try
            {
                Directory.CreateDirectory(tempDir);

                KivaroKey_TestAc1ToAc4AndJson(tempDir);
                KivaroKey_TestLicenseGateDecisionAndCache();
                KivaroKey_TestTrialDaysLeftAndRollback();
                KivaroKey_TestTrialMergeAndFaultTolerance(tempDir);
                KivaroKey_TestSconfigAndAc19(db, tempDir);
                KivaroKey_TestPathsAndAboutRows();
            }
            catch (Exception ex)
            {
                Check("KivaroKey: ngoại lệ không mong đợi", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                LicenseGate.Configure(null, null);
                TryDeleteDirectoryRecursive(tempDir);
            }
        }

        private static void KivaroKey_TestAc1ToAc4AndJson(string tempDir)
        {
            // AC1: tính mã máy khớp số liệu KV §11
            string mc = KivaroKey.MachineCodeOf(KivaroTestGuid, KivaroTestVol);
            Check("Kivaro AC1: mã máy từ guid và serial ổ khớp KV §11",
                mc == KivaroTestMachine,
                SingleLine("got=" + mc));

            string keyDir = Path.Combine(tempDir, "key-ac");
            var karaokeKey = new KivaroKey("KIVARO-KARAOKE", "Kivaro Karaoke", "1.0.0", keyDir);

            // AC2: key mẫu hợp lệ ngày 25/12/2026 và Locked ngày 03/02/2027
            KeyInfo validDec25 = karaokeKey.Verify(
                KivaroSampleKey,
                new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc),
                false,
                KivaroTestMachine,
                KivaroTestPublicKey);
            KeyInfo lockedFeb03 = karaokeKey.Verify(
                KivaroSampleKey,
                new DateTime(2027, 2, 3, 12, 0, 0, DateTimeKind.Utc),
                false,
                KivaroTestMachine,
                KivaroTestPublicKey);
            DateTime expectedExp = new DateTime(2027, 12, 24, 16, 59, 59, DateTimeKind.Utc);
            Check("Kivaro AC2: key mẫu hợp lệ 25/12/2026 và Locked 03/02/2027",
                validDec25.Valid && !validDec25.Locked
                && validDec25.Customer == "Karaoke Thu Nghiem"
                && validDec25.ExpiresUtc == expectedExp
                && !lockedFeb03.Valid && lockedFeb03.Locked,
                SingleLine("dec25=" + validDec25.Valid + ", cust=" + validDec25.Customer + ", feb03Locked=" + lockedFeb03.Locked + ", reason=" + lockedFeb03.Reason));

            // AC3: đổi 1 ký tự trong thân hoặc chữ ký của key mẫu đều bị từ chối
            string[] lines = KivaroSampleKey.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string badBody = lines[0] + "\n" + FlipChar(lines[1], 10) + "\n" + lines[2] + "\n";
            string badSig = lines[0] + "\n" + lines[1] + "\n" + FlipChar(lines[2], 10) + "\n";
            KeyInfo rBody = karaokeKey.Verify(badBody, new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc), false, KivaroTestMachine, KivaroTestPublicKey);
            KeyInfo rSig = karaokeKey.Verify(badSig, new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc), false, KivaroTestMachine, KivaroTestPublicKey);
            Check("Kivaro AC3: đổi 1 ký tự trong key mẫu bị từ chối",
                !rBody.Valid && !rBody.Locked && !rSig.Valid && !rSig.Locked,
                SingleLine("body=" + rBody.Reason + "; sig=" + rSig.Reason));

            // AC4: key Karaoke đưa vào KIVARO-FNB bị từ chối
            var fnbKey = new KivaroKey("KIVARO-FNB", "Kivaro FnB", "1.0.0", Path.Combine(tempDir, "key-fnb"));
            KeyInfo wrongProd = fnbKey.Verify(
                KivaroSampleKey,
                new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc),
                false,
                KivaroTestMachine,
                KivaroTestPublicKey);
            Check("Kivaro AC4: key Karaoke đưa vào KIVARO-FNB bị từ chối",
                !wrongProd.Valid && !wrongProd.Locked && wrongProd.Reason.IndexOf("Kivaro FnB", StringComparison.Ordinal) >= 0,
                SingleLine("reason=" + wrongProd.Reason));

            // Current() trên thư mục trống & Install() với key sai không tạo tệp
            KeyInfo emptyCur = fnbKey.Current();
            KeyInfo badInstall = fnbKey.Install("KIVARO-LICENSE-1\nAAA\nBBB\n");
            bool noLicFile = !File.Exists(Path.Combine(tempDir, "key-fnb", "kivaro.lic"));
            Check("KivaroKey tệp tạm: thư mục trống báo chưa có key; Install sai không ghi kivaro.lic",
                !emptyCur.Valid && !emptyCur.Locked && emptyCur.Reason == "Chưa có key."
                && !badInstall.Valid && noLicFile,
                SingleLine("cur=" + emptyCur.Reason + ", noFile=" + noLicFile));

            // Newtonsoft DateParseHandling.None và từ chối HTML/không phải JSON object
            Dictionary<string, string> htmlRes = KivaroKey.ParseJsonObject("<html><body>Wi-Fi Portal</body></html>");
            Dictionary<string, string> arrRes = KivaroKey.ParseJsonObject("[\"ACTIVE\"]");
            Dictionary<string, string> strRes = KivaroKey.ParseJsonObject("\"ACTIVE\"");
            Dictionary<string, string> okObj = KivaroKey.ParseJsonObject("{\"status\":\"ACTIVE\",\"issued\":\"2026-12-24T00:00:00Z\"}");
            string issuedRaw = okObj != null && okObj.ContainsKey("issued") ? okObj["issued"] : "";
            Check("KivaroKey JSON: HTML/mảng/chuỗi trả null; DateParseHandling.None giữ nguyên chuỗi ngày giờ",
                htmlRes == null && arrRes == null && strRes == null
                && okObj != null && okObj["status"] == "ACTIVE" && issuedRaw == "2026-12-24T00:00:00Z",
                SingleLine("issued=" + issuedRaw));
        }

        private static void KivaroKey_TestLicenseGateDecisionAndCache()
        {
            // Bảng quyết định nghiep-vu.md §2 đủ 4 dòng
            DateTime expUtc = new DateTime(2027, 12, 24, 16, 59, 59, DateTimeKind.Utc);
            string expectedLocalDate = expUtc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            var validKey = new KeyInfo { Valid = true, Customer = "Quán A", ExpiresUtc = expUtc };
            var lockedKey = new KeyInfo { Valid = false, Locked = true, Reason = "Key trên máy này đã bị khóa." };
            var noKey = new KeyInfo { Valid = false, Locked = false, Reason = "Chưa có key." };
            var expiredKey = new KeyInfo { Valid = false, Locked = false, Reason = "Key đã hết hạn." };

            AppLicenseState s1 = LicenseGate.Evaluate(validKey, 0);
            AppLicenseState s2 = LicenseGate.Evaluate(lockedKey, 5);
            AppLicenseState s3 = LicenseGate.Evaluate(noKey, 4);
            AppLicenseState s4 = LicenseGate.Evaluate(noKey, 0);

            string st1 = LicenseGate.FormatStatusText(validKey, 0);
            string st2 = LicenseGate.FormatStatusText(lockedKey, 5);
            string st3 = LicenseGate.FormatStatusText(noKey, 4);
            string st4 = LicenseGate.FormatStatusText(noKey, 0);

            string r1 = LicenseGate.ResolveBlockReason(validKey, 0);
            string r2 = LicenseGate.ResolveBlockReason(lockedKey, 5);
            string r3 = LicenseGate.ResolveBlockReason(noKey, 4);
            string r4NoKey = LicenseGate.ResolveBlockReason(noKey, 0);
            string r4ExpKey = LicenseGate.ResolveBlockReason(expiredKey, 0);

            Check("LicenseGate §2 bảng 4 dòng: Valid->dùng, Locked dù còn ngày thử->khóa, còn thử->dùng, hết thử->khóa",
                s1 == AppLicenseState.Licensed
                && s2 == AppLicenseState.Blocked
                && s3 == AppLicenseState.Trial
                && s4 == AppLicenseState.Blocked
                && st1 == "Đã kích hoạt, hạn " + expectedLocalDate
                && st2 == "Đã khóa"
                && st3 == "Dùng thử, còn 4 ngày"
                && st4 == "Đã khóa"
                && r1 == ""
                && r2 == lockedKey.Reason
                && r3 == ""
                && r4NoKey == "Đã hết 7 ngày dùng thử."
                && r4ExpKey == "Key đã hết hạn.",
                SingleLine("s=" + s1 + "/" + s2 + "/" + s3 + "/" + s4 + ", st1=" + st1 + ", r4=" + r4NoKey + "/" + r4ExpKey));

            // Nhớ kết quả trong ngày, Refresh() đọc lại, sang ngày mới tự đọc lại, chưa Configure không khóa
            int keyCalls = 0;
            int trialCalls = 0;
            DateTime fakeDay = new DateTime(2026, 12, 24);
            KeyInfo currentKey = noKey;
            int currentDays = 5;

            LicenseGate.Configure(
                delegate { keyCalls++; return currentKey; },
                delegate { trialCalls++; return currentDays; },
                delegate { return fakeDay; });

            AppLicenseState first = LicenseGate.State;
            string secondStatus = LicenseGate.StatusText();
            int callsAfterTwo = keyCalls;
            int trialAfterTwo = trialCalls;

            currentKey = validKey;
            LicenseGate.Refresh();
            AppLicenseState afterRefresh = LicenseGate.State;
            int callsAfterRefresh = keyCalls;

            fakeDay = new DateTime(2026, 12, 25);
            currentKey = lockedKey;
            AppLicenseState afterNextDay = LicenseGate.State;
            int callsAfterNextDay = keyCalls;

            LicenseGate.Configure(null, null);
            bool unconfiguredNotBlocked = !LicenseGate.IsBlocked;

            Check("LicenseGate nhớ kết quả trong ngày, Refresh đọc lại, sang ngày mới tự đọc lại, chưa Configure không khóa",
                first == AppLicenseState.Trial
                && secondStatus == "Dùng thử, còn 5 ngày"
                && callsAfterTwo == 1 && trialAfterTwo == 1
                && afterRefresh == AppLicenseState.Licensed && callsAfterRefresh == 2
                && afterNextDay == AppLicenseState.Blocked && callsAfterNextDay == 3
                && unconfiguredNotBlocked,
                SingleLine("calls=" + callsAfterTwo + "/" + callsAfterRefresh + "/" + callsAfterNextDay));
        }

        private static void KivaroKey_TestTrialDaysLeftAndRollback()
        {
            DateTime start = new DateTime(2026, 12, 24);
            int d0 = TrialRules.DaysLeft(start, start);
            int d1 = TrialRules.DaysLeft(start, start.AddDays(1));
            int d6 = TrialRules.DaysLeft(start, start.AddDays(6));
            int d7 = TrialRules.DaysLeft(start, start.AddDays(7));
            int d10 = TrialRules.DaysLeft(start, start.AddDays(10));
            int dBeforeLogin = TrialRules.DaysLeft((TrialStamp)null, start);

            // Lùi ngày máy: bắt đầu 20/12, dùng gần nhất 25/12, ngày máy bị chỉnh về 21/12 -> vẫn còn 2 ngày
            var stamp = new TrialStamp { StartDate = new DateTime(2026, 12, 20), LastUsedDate = new DateTime(2026, 12, 25) };
            int dRollback = TrialRules.DaysLeft(stamp, new DateTime(2026, 12, 21));

            Check("TrialRules DaysLeft: TrialDays=7, ngày 0/1/6/7 ra 7/6/1/0, trước đăng nhập 7, lùi ngày không tăng",
                TrialRules.TrialDays == 7
                && d0 == 7 && d1 == 6 && d6 == 1 && d7 == 0 && d10 == 0
                && dBeforeLogin == 7
                && dRollback == 2,
                SingleLine("d=" + d0 + "/" + d1 + "/" + d6 + "/" + d7 + "/" + d10 + ", rollback=" + dRollback));
        }

        private static void KivaroKey_TestTrialMergeAndFaultTolerance(string tempDir)
        {
            // 1. Thiếu 1 nơi -> hợp nhất và ghi bù nơi thiếu/cũ
            string sFile = "2026-12-20|2026-12-22";
            string sReg = null;
            string sDb = "2026-12-20|2026-12-22";
            TrialStamp mMissing = TrialStore.Sync(
                new DateTime(2026, 12, 23),
                true,
                new TrialStoreSlot(() => sFile, v => sFile = v),
                new TrialStoreSlot(() => sReg, v => sReg = v),
                new TrialStoreSlot(() => sDb, v => sDb = v));
            Check("TrialRules hợp nhất khi thiếu 1 nơi: ghi bù đủ 3 nơi",
                mMissing != null
                && mMissing.StartDate == new DateTime(2026, 12, 20)
                && mMissing.LastUsedDate == new DateTime(2026, 12, 23)
                && sFile == "2026-12-20|2026-12-23"
                && sReg == "2026-12-20|2026-12-23"
                && sDb == "2026-12-20|2026-12-23",
                SingleLine("file=" + sFile + ", reg=" + sReg + ", db=" + sDb));

            // 2. 3 nơi khác nhau -> bắt đầu sớm nhất (20/12), dùng gần nhất trễ nhất (24/12)
            string dFile = "2026-12-22|2026-12-23";
            string dReg = "2026-12-20|2026-12-24";
            string dDb = "2026-12-21|2026-12-22";
            int regWrites = 0;
            TrialStamp mDiff = TrialStore.Sync(
                new DateTime(2026, 12, 24),
                true,
                new TrialStoreSlot(() => dFile, v => dFile = v),
                new TrialStoreSlot(() => dReg, v => { regWrites++; dReg = v; }),
                new TrialStoreSlot(() => dDb, v => dDb = v));
            Check("TrialRules hợp nhất 3 nơi khác nhau: lấy bắt đầu sớm nhất, dùng gần nhất trễ nhất, chỉ ghi nơi khác",
                mDiff != null
                && mDiff.StartDate == new DateTime(2026, 12, 20)
                && mDiff.LastUsedDate == new DateTime(2026, 12, 24)
                && TrialRules.DaysLeft(mDiff, new DateTime(2026, 12, 24)) == 3
                && dFile == "2026-12-20|2026-12-24"
                && dDb == "2026-12-20|2026-12-24"
                && regWrites == 0,
                SingleLine("file=" + dFile + ", db=" + dDb + ", regWrites=" + regWrites));

            // 3. Lùi ngày máy: ngày máy 21/12 nhưng mốc dùng gần nhất 25/12 -> hôm nay hiệu lực 25/12, còn 2 ngày
            string rFile = "2026-12-20|2026-12-25";
            string rReg = "2026-12-20|2026-12-25";
            string rDb = "2026-12-20|2026-12-25";
            TrialStamp mRoll = TrialStore.Sync(
                new DateTime(2026, 12, 21),
                true,
                new TrialStoreSlot(() => rFile, v => rFile = v),
                new TrialStoreSlot(() => rReg, v => rReg = v),
                new TrialStoreSlot(() => rDb, v => rDb = v));
            Check("TrialRules hợp nhất khi lùi ngày máy: giữ nguyên dùng gần nhất 25/12, còn 2 ngày",
                mRoll != null
                && mRoll.StartDate == new DateTime(2026, 12, 20)
                && mRoll.LastUsedDate == new DateTime(2026, 12, 25)
                && TrialRules.DaysLeft(mRoll, new DateTime(2026, 12, 21)) == 2,
                SingleLine("last=" + (mRoll == null ? "null" : mRoll.LastUsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))));

            // 4. Nơi lỗi đọc/ghi hoặc dữ liệu hỏng -> không văng lỗi, ghi bù nơi hỏng
            string corrupt = "not-a-valid-stamp";
            string good = "2026-12-20|2026-12-22";
            TrialStamp mFault = TrialStore.Sync(
                new DateTime(2026, 12, 23),
                true,
                new TrialStoreSlot(
                    delegate { throw new UnauthorizedAccessException("denied"); },
                    delegate { throw new UnauthorizedAccessException("denied"); }),
                new TrialStoreSlot(() => corrupt, v => corrupt = v),
                new TrialStoreSlot(() => good, v => good = v));
            Check("TrialStore bỏ qua nơi hỏng/cấm quyền, không văng lỗi và sửa nơi hỏng",
                mFault != null && corrupt == "2026-12-20|2026-12-23" && good == "2026-12-20|2026-12-23",
                SingleLine("corrupt=" + corrupt + ", good=" + good));

            // 5. Trước lần đăng nhập đầu (ReadOnly): không tạo tệp tạm
            string preDir = Path.Combine(tempDir, "pre-login");
            TrialStamp pre = TrialStore.ReadOnly(new DateTime(2026, 12, 24), TrialStore.FileSlot(preDir));
            bool noPreFile = !File.Exists(Path.Combine(preDir, TrialStore.DefaultFileName));
            Check("TrialStore trước đăng nhập đầu: ReadOnly trả null, không ghi tệp, còn 7 ngày",
                pre == null && noPreFile && TrialRules.DaysLeft(pre, new DateTime(2026, 12, 24)) == 7,
                SingleLine("noPreFile=" + noPreFile));
        }

        private static void KivaroKey_TestSconfigAndAc19(string db, string tempDir)
        {
            var repo = new ConfigRepository(db);
            bool existed = BookingCount(db, "SELECT COUNT(*) FROM SCONFIG WHERE NAME = 'KivaroTrial'") > 0;
            string oldVal = existed ? repo.LoadTrialMarker() : null;

            try
            {
                // Xóa sạch dòng cũ để kiểm nhánh INSERT và kiểm ẩn khỏi LoadItems
                BookingExec(db, "DELETE FROM SCONFIG WHERE NAME = 'KivaroTrial'");
                string before = repo.LoadTrialMarker();
                repo.SaveTrialMarker("2026-12-20|2026-12-22", "selftest");
                string afterInsert = repo.LoadTrialMarker();
                List<ConfigItem> visibleItems = repo.LoadItems();
                bool hiddenInLoadItems = !visibleItems.Exists(i => string.Equals(i.Name, ConfigRepository.KivaroTrialConfigName, StringComparison.OrdinalIgnoreCase));

                // Ghi lần hai -> nhánh UPDATE, chỉ đúng 1 dòng
                repo.SaveTrialMarker("2026-12-20|2026-12-24", "selftest");
                string afterUpdate = repo.LoadTrialMarker();
                int rowCount = BookingCount(db, "SELECT COUNT(*) FROM SCONFIG WHERE NAME = 'KivaroTrial'");

                Check("SCONFIG KivaroTrial: INSERT, UPDATE, đọc lại đúng, không hiện trong LoadItems",
                    before == null
                    && afterInsert == "2026-12-20|2026-12-22"
                    && afterUpdate == "2026-12-20|2026-12-24"
                    && rowCount == 1
                    && hiddenInLoadItems,
                    SingleLine("ins=" + afterInsert + ", upd=" + afterUpdate + ", rows=" + rowCount + ", hidden=" + hiddenInLoadItems));

                // AC19: CSDL mới (chưa có KivaroTrial) khi máy còn 2 ngày -> vẫn còn 2 ngày và CSDL mới được ghi bù
                BookingExec(db, "DELETE FROM SCONFIG WHERE NAME = 'KivaroTrial'");
                string ac19Dir = Path.Combine(tempDir, "ac19-machine");
                TrialStoreSlot fileSlot = TrialStore.FileSlot(ac19Dir);
                fileSlot.Write("2026-12-20|2026-12-25");
                string fakeReg = "2026-12-20|2026-12-25";
                var regSlot = new TrialStoreSlot(() => fakeReg, v => fakeReg = v);

                DateTime today = new DateTime(2026, 12, 25);
                TrialStamp ac19 = TrialStore.Sync(today, true, fileSlot, regSlot, TrialStore.DatabaseSlot(db, "selftest"));
                int ac19Days = TrialRules.DaysLeft(ac19, today);
                string dbBackfilled = repo.LoadTrialMarker();

                Check("Kivaro AC19: CSDL mới khi máy còn 2 ngày vẫn còn 2 ngày và CSDL mới được ghi mốc",
                    ac19Days == 2 && dbBackfilled == "2026-12-20|2026-12-25",
                    SingleLine("days=" + ac19Days + ", db=" + dbBackfilled));
            }
            finally
            {
                if (existed)
                    repo.SaveTrialMarker(oldVal ?? "", "selftest");
                else
                    BookingExec(db, "DELETE FROM SCONFIG WHERE NAME = 'KivaroTrial'");
            }
        }

        private static void KivaroKey_TestPathsAndAboutRows()
        {
            string expectedRoot = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Kivaro FnB");
            string expectedAppData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Kivaro FnB");
            Check("Thư mục mới bo-cai.md §1: AppPaths.DefaultRoot và AppSettings trỏ sang Kivaro FnB",
                string.Equals(AppPaths.DefaultRoot, expectedRoot, StringComparison.OrdinalIgnoreCase)
                && string.Equals(AppSettings.SettingsDirectory, expectedAppData, StringComparison.OrdinalIgnoreCase),
                SingleLine("root=" + AppPaths.DefaultRoot));

            LicenseGate.Configure(null, null);
            List<string[]> rows = AboutDialog.InfoRows();
            bool hasShop = rows.Exists(r => r[0] == "Cửa hàng");
            bool hasExpiry = rows.Exists(r => r[0] == "Hạn dùng");
            bool hasStatus = rows.Exists(r => r[0] == "Trạng thái");
            bool noWarranty = !rows.Exists(r => r[0] == "Bảo hành");
            bool noPermanent = !rows.Exists(r => r[1] != null && r[1].IndexOf("vĩnh viễn", StringComparison.OrdinalIgnoreCase) >= 0);
            Check("AboutDialog.InfoRows: có Cửa hàng/Hạn dùng/Trạng thái; bỏ Bảo hành và Bản quyền vĩnh viễn",
                hasShop && hasExpiry && hasStatus && noWarranty && noPermanent,
                SingleLine("shop=" + hasShop + ", exp=" + hasExpiry + ", status=" + hasStatus));
        }

        private static string FlipChar(string s, int index)
        {
            char[] c = s.ToCharArray();
            c[index] = c[index] == 'A' ? 'B' : 'A';
            return new string(c);
        }
    }
}
