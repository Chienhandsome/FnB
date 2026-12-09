using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Luật thuần của HĐĐT tự động (docs/specs/hddt-tu-dong/nghiep-vu.md §1, §6, §7; nghiem-thu AC2, AC8–AC13, AC16).
    /// Không gọi CSDL, không gọi mạng; đồng hồ truyền vào.
    /// </summary>
    public static partial class SelfTest
    {
        private static readonly DateTime AutoNow = new DateTime(2026, 12, 9, 10, 0, 0);

        private static void EInvoiceAutoTests()
        {
            EInvoiceAutoRetryScheduleTests();
            EInvoiceAutoEvaluateTests();
            EInvoiceAutoDecideTests();
            EInvoiceAutoModeTests();
            EInvoiceAutoMiscTests();
        }

        // AC12: 2/5/15/30/60 rồi mỗi 60 phút; tối đa 8 lần rồi Cần xuất tay.
        private static void EInvoiceAutoRetryScheduleTests()
        {
            var delays = new List<int>();
            for (int n = 1; n <= 7; n++)
                delays.Add(EInvoiceAutoRules.GetRetryDelayMinutes(n));
            Check("HĐĐT tự động: lịch chờ 2,5,15,30,60,60,60 phút",
                string.Join(",", delays) == "2,5,15,30,60,60,60", string.Join(",", delays));

            var unknown = new EInvoiceRecord { Id = "R1", Status = EInvoiceStatus.Unknown };
            int attempts = 0, waits = 0;
            DateTime now = AutoNow;
            EInvoiceAutoOutcome o = null;
            var gaps = new List<double>();
            for (int i = 0; i < 20; i++)
            {
                o = EInvoiceAutoRules.EvaluateResult(EInvoiceAutoRules.StepCheckAgain, unknown, attempts, now);
                attempts = o.NextAttempts;
                if (o.NextState != EInvoiceAutoState.Waiting)
                    break;
                waits++;
                gaps.Add((o.NextRetryAt.Value - now).TotalMinutes);
                now = o.NextRetryAt.Value;
            }
            Check("HĐĐT tự động: Chưa rõ liên tục → 7 lần hẹn, lần thứ 8 thành Cần xuất tay",
                waits == 7 && o.NextState == EInvoiceAutoState.NeedsManual && o.NextAttempts == EInvoiceAutoRules.MaxAttempts,
                "waits=" + waits + ", state=" + o.NextState + ", attempts=" + o.NextAttempts);
            Check("HĐĐT tự động: giờ hẹn thực tế cách nhau 2,5,15,30,60,60,60 phút",
                string.Join(",", gaps) == "2,5,15,30,60,60,60", string.Join(",", gaps));
            Check("HĐĐT tự động: Cần xuất tay do quá số lần không còn giờ hẹn",
                o.NextRetryAt == null && !string.IsNullOrEmpty(o.Reason));
        }

        // Bảng §6 sau khi gọi nhà cung cấp.
        private static void EInvoiceAutoEvaluateTests()
        {
            Func<string, EInvoiceStatus, string, EInvoiceAutoOutcome> eval = (step, st, err) =>
                EInvoiceAutoRules.EvaluateResult(step, new EInvoiceRecord { Id = "R", Status = st, LastError = err }, 2, AutoNow);

            EInvoiceAutoOutcome ok = eval(EInvoiceAutoRules.StepIssue, EInvoiceStatus.Succeeded, null);
            Check("HĐĐT tự động: Thành công → Xong, không tăng số lần",
                ok.NextState == EInvoiceAutoState.Done && ok.NextAttempts == 2 && ok.NextRetryAt == null);

            EInvoiceAutoOutcome created = eval(EInvoiceAutoRules.StepIssue, EInvoiceStatus.Created, null);
            Check("HĐĐT tự động (AC11): Đã tạo sau Xuất → gọi Gửi tiếp ngay",
                created.CallSendPendingNow && created.NextState == EInvoiceAutoState.Waiting);
            EInvoiceAutoOutcome createdAgain = eval(EInvoiceAutoRules.StepSendPending, EInvoiceStatus.Created, null);
            Check("HĐĐT tự động: Gửi tiếp vẫn Đã tạo → hẹn lại, không gọi lặp ngay",
                !createdAgain.CallSendPendingNow && createdAgain.NextState == EInvoiceAutoState.Waiting
                && createdAgain.NextAttempts == 3 && createdAgain.NextRetryAt == AutoNow.AddMinutes(15),
                "attempts=" + createdAgain.NextAttempts + ", at=" + createdAgain.NextRetryAt);

            EInvoiceAutoOutcome unk = eval(EInvoiceAutoRules.StepIssue, EInvoiceStatus.Unknown, null);
            Check("HĐĐT tự động (AC8): Chưa rõ → hẹn Kiểm tra lại và tạm dừng cửa hàng trong vòng",
                unk.NextState == EInvoiceAutoState.Waiting && unk.PauseStoreThisRound && !unk.CallSendPendingNow);

            EInvoiceAutoOutcome failCheck = eval(EInvoiceAutoRules.StepCheckAgain, EInvoiceStatus.Failed, null);
            Check("HĐĐT tự động (AC9): Lỗi sau Kiểm tra lại (không có) → hẹn xuất lại",
                failCheck.NextState == EInvoiceAutoState.Waiting && failCheck.NextAttempts == 3);

            EInvoiceAutoOutcome failIssue = eval(EInvoiceAutoRules.StepIssue, EInvoiceStatus.Failed, "Sai MST người bán");
            Check("HĐĐT tự động (AC10): Lỗi chắc chắn từ Xuất → Cần xuất tay, lý do là lỗi nhà cung cấp",
                failIssue.NextState == EInvoiceAutoState.NeedsManual && failIssue.Reason == "Sai MST người bán"
                && failIssue.NextRetryAt == null);
            EInvoiceAutoOutcome failSend = eval(EInvoiceAutoRules.StepSendPending, EInvoiceStatus.Failed, "x");
            Check("HĐĐT tự động: Lỗi từ Gửi tiếp → Cần xuất tay (không xuất lại)",
                failSend.NextState == EInvoiceAutoState.NeedsManual);

            EInvoiceAutoOutcome rej = eval(EInvoiceAutoRules.StepSendPending, EInvoiceStatus.Rejected, null);
            Check("HĐĐT tự động: Bị từ chối → Cần xuất tay", rej.NextState == EInvoiceAutoState.NeedsManual);

            EInvoiceAutoOutcome none = EInvoiceAutoRules.EvaluateResult(EInvoiceAutoRules.StepIssue, null, 0, AutoNow);
            Check("HĐĐT tự động: không đọc được kết quả → coi như Chưa rõ, hẹn lại",
                none.NextState == EInvoiceAutoState.Waiting && none.PauseStoreThisRound && none.NextAttempts == 1);
        }

        // Trước khi gọi: không bao giờ xuất khi đã có dòng giữ bill.
        private static void EInvoiceAutoDecideTests()
        {
            Func<EInvoiceStatus, string, string, EInvoiceRecord> rec = (st, id, by) =>
                new EInvoiceRecord { Id = id, Status = st, CreatedBy = by };
            var mine = new EInvoiceAutoItem { BillId = "B", RecordId = "R1", State = EInvoiceAutoState.Waiting };
            var fresh = new EInvoiceAutoItem { BillId = "B", State = EInvoiceAutoState.Waiting };

            Check("HĐĐT tự động (AC8): dòng giữ bill Chưa rõ của hàng đợi → Kiểm tra lại, không Xuất",
                EInvoiceAutoRules.DecideBeforeCall(mine, rec(EInvoiceStatus.Unknown, "R1", "a (tự động)"), null).Action
                == EInvoiceAutoAction.CallCheckAgain);
            Check("HĐĐT tự động (AC11): dòng giữ bill Đã tạo → Gửi tiếp",
                EInvoiceAutoRules.DecideBeforeCall(mine, rec(EInvoiceStatus.Created, "R1", null), null).Action
                == EInvoiceAutoAction.CallSendPending);
            Check("HĐĐT tự động: dòng giữ bill Đang gửi → chờ, không gọi",
                EInvoiceAutoRules.DecideBeforeCall(mine, rec(EInvoiceStatus.Sending, "R1", null), null).Action
                == EInvoiceAutoAction.WaitWithoutCall);
            Check("HĐĐT tự động (AC13): bill đã xuất thành công → Xong",
                EInvoiceAutoRules.DecideBeforeCall(fresh, rec(EInvoiceStatus.Succeeded, "R9", "thungan"), null).Action
                == EInvoiceAutoAction.MarkDone);

            EInvoiceAutoDecision manual = EInvoiceAutoRules.DecideBeforeCall(
                fresh, rec(EInvoiceStatus.Unknown, "R9", "thungan"), null);
            Check("HĐĐT tự động (AC13): thu ngân đang xuất tay (Chưa rõ) → hàng đợi rút lui, không gọi gì",
                manual.Action == EInvoiceAutoAction.MarkDone, manual.Action.ToString());
            Check("HĐĐT tự động: dòng giữ bill do hàng đợi tạo nhưng chưa ghi RecordId vẫn nhận là của mình",
                EInvoiceAutoRules.DecideBeforeCall(fresh, rec(EInvoiceStatus.Unknown, "R9", "thungan (tự động)"), null).Action
                == EInvoiceAutoAction.CallCheckAgain);

            var failed = new EInvoiceRecord { Id = "R2", Status = EInvoiceStatus.Failed, LastError = "lỗi NCC" };
            var afterIssue = new EInvoiceAutoItem { BillId = "B", LastStep = EInvoiceAutoRules.StepIssue };
            var afterCheck = new EInvoiceAutoItem { BillId = "B", LastStep = EInvoiceAutoRules.StepCheckAgain };
            EInvoiceAutoDecision d1 = EInvoiceAutoRules.DecideBeforeCall(afterIssue, null, failed);
            Check("HĐĐT tự động (AC10): dòng Lỗi từ Xuất, không giữ bill → Cần xuất tay, không xuất lại",
                d1.Action == EInvoiceAutoAction.MarkNeedsManual && d1.Reason == "lỗi NCC");
            Check("HĐĐT tự động (AC9): dòng Lỗi sau Kiểm tra lại → được Xuất lại",
                EInvoiceAutoRules.DecideBeforeCall(afterCheck, null, failed).Action == EInvoiceAutoAction.CallIssue);
            Check("HĐĐT tự động: bill chưa có hóa đơn → Xuất",
                EInvoiceAutoRules.DecideBeforeCall(fresh, null, null).Action == EInvoiceAutoAction.CallIssue);

            EInvoiceAutoDecision buyer = EInvoiceAutoRules.DecideBeforeIssue(null, "Thiếu địa chỉ");
            Check("HĐĐT tự động (AC7): người mua thiếu thông tin → Cần xuất tay, không gọi nhà cung cấp",
                buyer.Action == EInvoiceAutoAction.MarkNeedsManual && buyer.Reason.Contains("Thiếu địa chỉ"));
            Check("HĐĐT tự động: bill hết đủ điều kiện → Xong, không gọi",
                EInvoiceAutoRules.DecideBeforeIssue("đã hủy", null).Action == EInvoiceAutoAction.MarkDone);
        }

        // AC2: luật đổi chế độ, mốc MOCTUDONG, chặn MobiFone.
        private static void EInvoiceAutoModeTests()
        {
            IEInvoiceProvider sim = new SimulatedEInvoiceProvider();
            IEInvoiceProvider mobi = new MobifoneEInvoiceProvider();
            DateTime old = AutoNow.AddDays(-3);
            bool changed;

            Check("HĐĐT tự động (AC2): chưa Đang dùng thì không bật Tự động",
                EInvoiceAutoRules.CheckAutoAllowed(false, sim) != null);
            Check("HĐĐT tự động (Q2): MobiFone bị chặn Tự động",
                EInvoiceAutoRules.CheckAutoAllowed(true, mobi) != null);
            Check("HĐĐT tự động: nhà cung cấp chưa hỗ trợ bị chặn Tự động",
                EInvoiceAutoRules.CheckAutoAllowed(true, "x", false, "X") != null);
            Check("HĐĐT tự động: Giả lập đang dùng được bật Tự động",
                EInvoiceAutoRules.CheckAutoAllowed(true, sim) == null);

            var manualOld = new EInvoiceConnection { IsActive = true, Mode = EInvoiceIssueMode.Manual, AutoSince = old };
            var toAuto = new EInvoiceConnection { IsActive = true, Mode = EInvoiceIssueMode.Auto, AutoSince = old };
            string err = EInvoiceAutoRules.ApplyModeRules(manualOld, toAuto, sim, AutoNow, out changed);
            Check("HĐĐT tự động (AC6): Thủ công → Tự động đặt mốc = lúc bật, bill cũ không vào hàng đợi",
                err == null && changed && toAuto.AutoSince == AutoNow, "since=" + toAuto.AutoSince);

            var autoOld = new EInvoiceConnection { IsActive = true, Mode = EInvoiceIssueMode.Auto, AutoSince = old };
            var keepAuto = new EInvoiceConnection { IsActive = true, Mode = EInvoiceIssueMode.Auto };
            EInvoiceAutoRules.ApplyModeRules(autoOld, keepAuto, sim, AutoNow, out changed);
            Check("HĐĐT tự động: lưu lại khi vẫn Tự động giữ nguyên mốc cũ",
                !changed && keepAuto.AutoSince == old);

            var off = new EInvoiceConnection { IsActive = false, Mode = EInvoiceIssueMode.Auto };
            EInvoiceAutoRules.ApplyModeRules(autoOld, off, sim, AutoNow, out changed);
            Check("HĐĐT tự động (AC2): bỏ Đang dùng → về Thủ công, giữ mốc",
                changed && off.Mode == EInvoiceIssueMode.Manual && off.AutoSince == old);

            var mobiAuto = new EInvoiceConnection { IsActive = true, Mode = EInvoiceIssueMode.Auto };
            Check("HĐĐT tự động: lưu MobiFone ở Tự động bị từ chối",
                EInvoiceAutoRules.ApplyModeRules(null, mobiAuto, mobi, AutoNow, out changed) != null);

            Check("HĐĐT tự động: Tự động chưa có mốc thì không chạy",
                !EInvoiceAutoRules.IsConnectionAutoEnabled(new EInvoiceConnection
                {
                    IsActive = true, Mode = EInvoiceIssueMode.Auto, ProviderCode = VnptEInvoiceProvider.ProviderCode
                }));
            Check("HĐĐT tự động: kết nối MobiFone cũ lỡ lưu Tự động vẫn không chạy",
                !EInvoiceAutoRules.IsConnectionAutoEnabled(new EInvoiceConnection
                {
                    IsActive = true, Mode = EInvoiceIssueMode.Auto, AutoSince = old,
                    ProviderCode = MobifoneEInvoiceProvider.ProviderCode
                }));

            var conns = new List<EInvoiceConnection>
            {
                new EInvoiceConnection { Id = "G", StoreId = "", IsActive = true, Mode = EInvoiceIssueMode.Auto },
                new EInvoiceConnection { Id = "S1", StoreId = "S1", IsActive = true, Mode = EInvoiceIssueMode.Manual }
            };
            EInvoiceConnection c1 = EInvoiceAutoRules.ResolveActiveConnection(conns, "S1");
            EInvoiceConnection c2 = EInvoiceAutoRules.ResolveActiveConnection(conns, "S2");
            Check("HĐĐT tự động (AC6): cửa hàng có kết nối riêng Thủ công không theo kết nối chung Tự động",
                c1 != null && c1.Id == "S1" && c2 != null && c2.Id == "G");
        }

        private static void EInvoiceAutoMiscTests()
        {
            var nm = new EInvoiceAutoItem { State = EInvoiceAutoState.NeedsManual };
            Check("HĐĐT tự động: Thử tự động lại bật với Cần xuất tay + Lỗi",
                EInvoiceAutoRules.CanRetryAuto(nm, new EInvoiceRecord { Status = EInvoiceStatus.Failed }));
            Check("HĐĐT tự động: Thử tự động lại tắt với Chưa rõ",
                !EInvoiceAutoRules.CanRetryAuto(nm, new EInvoiceRecord { Status = EInvoiceStatus.Unknown }));
            Check("HĐĐT tự động: Thử tự động lại tắt với Thành công / Bị từ chối",
                !EInvoiceAutoRules.CanRetryAuto(nm, new EInvoiceRecord { Status = EInvoiceStatus.Succeeded })
                && !EInvoiceAutoRules.CanRetryAuto(nm, new EInvoiceRecord { Status = EInvoiceStatus.Rejected }));
            Check("HĐĐT tự động: Thử tự động lại tắt với dòng đang Chờ",
                !EInvoiceAutoRules.CanRetryAuto(new EInvoiceAutoItem { State = EInvoiceAutoState.Waiting }, null));

            UserSession a = EInvoiceAutoRules.AutoActor(new UserSession { UserName = "thungan" });
            UserSession b = EInvoiceAutoRules.AutoActor(a);
            Check("HĐĐT tự động (AC16): người thực hiện ghi \"(tự động)\", không lặp hậu tố",
                a.UserName == "thungan (tự động)" && b.UserName == a.UserName && EInvoiceAutoRules.IsAutoActor(a)
                && !EInvoiceAutoRules.IsAutoUserName("thungan"), a.UserName + " / " + b.UserName);
        }
    }
}
