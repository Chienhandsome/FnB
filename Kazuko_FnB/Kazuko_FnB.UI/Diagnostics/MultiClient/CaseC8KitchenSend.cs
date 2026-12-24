#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    /// <summary>
    /// C8: nhiều máy bấm gửi bếp cùng bàn. Mỗi món ra giấy đúng số lượng một lần. Một nửa số máy mất quyền giữ
    /// giữa lúc lập kế hoạch và lúc in, như khi hộp gửi bếp để mở quá hạn giữ.
    /// </summary>
    internal static class CaseC8KitchenSend
    {
        private const decimal Quantity = 3m;
        private const string Printer = "MAY IN THU";

        public static void Run(MultiTestOptions options, string workDir, Stopwatch overallTimer, MultiTestReport report)
        {
            string db = options.DatabasePath;
            MultiTestSeeder.ApplyCaseConfig(db, InvoiceCycleMode.ByMonth, false, false, false);
            SeededTables seed = SeededTables.Create(db, "C8", options.Rounds, Quantity);
            if (!KitchenStationStore.TryEnsureDefaultStation(db))
                throw new InvalidOperationException("Không tạo được trạm chế biến mặc định.");
            foreach (string key in new[] { "SuDungChucNangInXuongBep", "InDoAn", "InDoUong", "InDichVu", "InDoKhac", "HeThongChayNhieuMayTram" })
                MultiTestSeeder.SetConfigInt(db, key, 30);
            foreach (string key in new[] { "InPhaCheTheoKhuVuc", "InMoiDoRa1To", "InThem1LienTaiQuay", "InRiengDoAnUong" })
                MultiTestSeeder.SetConfigInt(db, key, 0);
            MultiTestSeeder.SetConfigInt(db, "SoLienInCheBien", 1, 1m);

            var tasksByWorker = new List<List<WorkerRoundTask>>(options.Workers);
            for (int w = 0; w < options.Workers; w++)
            {
                var tasks = new List<WorkerRoundTask>(options.Rounds);
                for (int r = 0; r < options.Rounds; r++)
                    tasks.Add(new WorkerRoundTask
                    {
                        RoundIndex = r,
                        OpKind = MultiTestOpKinds.KitchenSend,
                        Tag = "C8",
                        TableId = seed.Bills[r].TableId,
                        BillId = seed.Bills[r].BillId,
                        // Máy mất quyền giữ chờ lâu hơn một lượt in, để máy khác kịp in xong trước.
                        DelayMs = (w * 37 + r * 13) % 120 + ((w + r) % 2 == 0 ? 1000 : 0),
                        LoseHoldBeforePrint = (w + r) % 2 == 0
                    });
                tasksByWorker.Add(tasks);
            }

            PhaseExecutionSummary phase = seed.RunPhase("C8-GuiBep", options, workDir, overallTimer, tasksByWorker);
            report.RecordPhase(phase);

            var paper = new decimal[options.Rounds];
            foreach (WorkerRoundResult res in phase.Results)
                paper[res.RoundIndex] += res.PrintedQuantity;
            int stalePlans = 0;
            foreach (WorkerRoundResult res in phase.Results)
                if ((res.ErrorMessage ?? "").IndexOf(ServicePrintConstants.KitchenSentElsewhere, StringComparison.Ordinal) >= 0)
                    stalePlans++;
            int missing = 0;
            int twice = 0;
            int wrongRecord = 0;
            for (int r = 0; r < options.Rounds; r++)
            {
                if (paper[r] < Quantity) missing++;
                if (paper[r] > Quantity) twice++;
                decimal recorded = DbHelper.Read(db, conn => DbHelper.Dec(DbHelper.Scalar(conn, null,
                    "SELECT COALESCE(SUM(SOLUONG), 0) FROM TINCHEBIEN WHERE TDONHANGID = @B", "@B", seed.Bills[r].BillId)));
                if (recorded != Quantity) wrongRecord++;
            }
            if (options.Workers > 1)
                report.AddCheck("Số lần chặn in theo kế hoạch cũ (phải xảy ra thì ca thử mới có nghĩa)", "> 0", stalePlans.ToString(CultureInfo.InvariantCulture), stalePlans > 0);
            report.AddIntCheck("Số bàn in thiếu món ra giấy", 0, missing);
            report.AddIntCheck("Số bàn in trùng món ra giấy", 0, twice);
            report.AddIntCheck("Số bàn ghi nhận đã in khác số lượng gọi (CSDL)", 0, wrongRecord);
        }

        /// <summary>Chạy đúng đường in thật tới sát máy in, đếm số lượng món trên giấy thay vì in.</summary>
        public static void SendFromWorker(
            TableService service, UserSession session, WorkerRoundTask task, WorkerRoundResult result, Stopwatch timer)
        {
            // Đang bị máy khác giữ thì bấm lại, để nhiều máy cùng cầm kế hoạch in của một bill.
            KitchenPrintPlan plan;
            do
            {
                plan = service.BuildKitchenPrintPlan(task.BillId, new List<string> { Printer }, Printer);
                if (plan.Ok || plan.NoItemsToPrint)
                    break;
                Thread.Sleep(20);
            }
            while (timer.ElapsedMilliseconds < 5000);
            if (!plan.Ok)
            {
                timer.Stop();
                result.ErrorMessage = plan.ErrorMessage;
                service.UnlockTable(task.TableId);
                return;
            }
            if (task.LoseHoldBeforePrint)
                service.UnlockTable(task.TableId);
            Thread.Sleep(task.DelayMs);

            var paper = new PaperCounter();
            var coordinator = new KitchenPrintCoordinator();
            result.Ok = coordinator.ExecuteBatches(
                null, null, service, session.DatabasePath, session, plan, true, paper, null, null);
            timer.Stop();
            if (paper.Slips > 0)
                foreach (KitchenPrintBatch batch in plan.Batches)
                    foreach (KitchenPendingItem item in batch.Items)
                        result.PrintedQuantity += item.Quantity * paper.Slips;
            if (!result.Ok)
                result.ErrorMessage = string.Join("; ", new List<string>(coordinator.LastErrors).ToArray());
            service.UnlockTable(task.TableId);
        }

        private sealed class PaperCounter : IPrintOutputHandler
        {
            public int Slips { get; private set; }

            public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName) { Slips++; }
            public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title) { }
            public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName) { return null; }
            public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public bool ConfirmOpenFile(IWin32Window owner, string filePath) { return false; }
            public void OpenFile(string filePath) { }
            public void ShowError(IWin32Window owner, string message) { }
            public void ShowInfo(IWin32Window owner, string message) { }
        }
    }
}
#endif
