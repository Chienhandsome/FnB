#if DEBUG
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using FirebirdSql.Data.FirebirdClient;
using Newtonsoft.Json;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal static class MultiTestWorker
    {
        public static int RunCommand(string[] args)
        {
            if (args == null || args.Length < 4)
            {
                Console.Error.WriteLine("Cú pháp tiến trình con: --multi-test-worker <db> <file việc> <file kết quả con>");
                return 2;
            }

            string fullDb;
            string safetyErr;
            if (!MultiTestSafety.ValidateDatabasePath(args[1], out fullDb, out safetyErr))
            {
                Console.Error.WriteLine(safetyErr);
                return 2;
            }

            string jobFile = args[2];
            string resultFile = args[3];

            try
            {
                if (!File.Exists(jobFile))
                {
                    Console.Error.WriteLine("Không tìm thấy tệp việc: " + jobFile);
                    return 2;
                }

                string json = File.ReadAllText(jobFile, Encoding.UTF8);
                WorkerJobSpec job = JsonConvert.DeserializeObject<WorkerJobSpec>(json);
                if (job == null || string.IsNullOrEmpty(job.RunId) || string.IsNullOrEmpty(job.SlotTag))
                {
                    Console.Error.WriteLine("Tệp việc không hợp lệ.");
                    return 2;
                }

                return RunWorkerLoop(MultiTestSafety.JoinIfAsked(fullDb), job, resultFile);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Lỗi tiến trình con: " + ex);
                return 2;
            }
        }

        private static int RunWorkerLoop(string fullDb, WorkerJobSpec job, string resultFile)
        {
            AppCulture.ApplyToProcess();
            Msg.SilentForTest = true;

            UserSession session = MultiTestSessionFactory.Create(
                fullDb,
                job.UserId,
                job.UserName,
                job.StoreId,
                job.StoreName,
                job.WarehouseId);
            AppSession.Current = session;

            // SystemConfig là cache tĩnh từng tiến trình: bắt buộc nạp lại SAU khi điều phối đã ghi cấu hình và TRƯỚC khi báo sẵn sàng.
            SystemConfig.Reload(fullDb);
            // Reload nuốt lỗi đọc và để mọi khóa về 0: kiểm một khóa mà điều phối luôn đặt khác 0.
            if (SystemConfig.LamTronTien != 1000m)
                throw new InvalidOperationException("Tiến trình con không đọc được cấu hình ca thử.");

            Process parentProc = TryOpenParentProcess(job.CoordinatorPid);
            EventWaitHandle readyEvent = null;
            EventWaitHandle goEvent = null;
            EventWaitHandle doneEvent = null;
            EventWaitHandle stopEvent = null;

            try
            {
                string prefix = "Local\\KazukoMT_" + job.RunId + "_";
                readyEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + job.SlotTag + "_READY");
                goEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + job.SlotTag + "_GO");
                doneEvent = new EventWaitHandle(false, EventResetMode.AutoReset, prefix + job.SlotTag + "_DONE");
                stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset, prefix + "STOP");

                string resDir = Path.GetDirectoryName(resultFile);
                if (!string.IsNullOrEmpty(resDir) && !Directory.Exists(resDir))
                    Directory.CreateDirectory(resDir);

                using (var fs = new FileStream(resultFile, FileMode.Create, FileAccess.Write, FileShare.Read))
                using (var writer = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true })
                {
                    var tableService = new TableService(session) { HolderMachine = CaseC7HoldTable.MachineName(job.WorkerIndex) };
                    var voucherService = new VoucherService(session);
                    var purchaseService = new PurchaseService(session);
                    var stockExportService = new StockDocumentService(session, StockDocumentKind.Export);

                    readyEvent.Set();

                    WaitHandle[] waitHandles = { goEvent, stopEvent };
                    int startIdx = Math.Max(0, job.StartRound);
                    for (int i = startIdx; i < job.Rounds.Count; i++)
                    {
                        if (!WaitForGoOrExit(waitHandles, parentProc))
                            break;

                        WorkerRoundTask task = job.Rounds[i];
                        WorkerRoundResult res = ExecuteTask(
                            job.WorkerIndex,
                            task,
                            tableService,
                            voucherService,
                            purchaseService,
                            stockExportService,
                            session);

                        writer.WriteLine(JsonConvert.SerializeObject(res));
                        writer.Flush();

                        doneEvent.Set();
                    }
                }
                return 0;
            }
            finally
            {
                if (readyEvent != null) readyEvent.Dispose();
                if (goEvent != null) goEvent.Dispose();
                if (doneEvent != null) doneEvent.Dispose();
                if (stopEvent != null) stopEvent.Dispose();
                if (parentProc != null) parentProc.Dispose();
            }
        }

        /// <summary>Mã lỗi Firebird gốc: câu cho người dùng gộp nhiều nguyên nhân khác nhau.</summary>
        private static string FirebirdCode(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var fb = e as FbException;
                if (fb != null)
                    return " isc " + fb.ErrorCode;
            }
            return "";
        }

        private static bool WaitForGoOrExit(WaitHandle[] waitHandles, Process parentProc)
        {
            while (true)
            {
                int idx = WaitHandle.WaitAny(waitHandles, 500);
                if (idx == 0)
                    return true;
                if (idx == 1)
                    return false;
                if (IsParentExited(parentProc))
                    return false;
            }
        }

        private static Process TryOpenParentProcess(int pid)
        {
            if (pid <= 0)
                return null;
            try
            {
                return Process.GetProcessById(pid);
            }
            catch
            {
                return null;
            }
        }

        private static bool IsParentExited(Process parentProc)
        {
            if (parentProc == null)
                return true;
            try
            {
                return parentProc.HasExited;
            }
            catch
            {
                return true;
            }
        }

        private static WorkerRoundResult ExecuteTask(
            int workerIndex,
            WorkerRoundTask task,
            TableService tableService,
            VoucherService voucherService,
            PurchaseService purchaseService,
            StockDocumentService stockExportService,
            UserSession session)
        {
            var result = new WorkerRoundResult
            {
                WorkerIndex = workerIndex,
                RoundIndex = task.RoundIndex,
                OpKind = task.OpKind,
                Tag = task.Tag,
                TargetId = !string.IsNullOrEmpty(task.BillId) ? task.BillId : task.TableId
            };

            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                switch (task.OpKind)
                {
                    case MultiTestOpKinds.OpenTable:
                        ServiceOpResult open = tableService.OpenTable(task.TableId, true);
                        sw.Stop();
                        result.Ok = open.Ok;
                        result.ErrorMessage = open.ErrorMessage;
                        if (open.Bill != null)
                        {
                            result.CreatedId = open.Bill.Id;
                            result.CreatedNumber = open.Bill.Name;
                        }
                        break;

                    case MultiTestOpKinds.PayBill:
                        PaymentExecutionResult pay = tableService.ExecutePayment(new PaymentRequest
                        {
                            PrimaryBillId = task.BillId,
                            PrimaryTableId = task.TableId,
                            CustomerId = task.CustomerId,
                            Voucher = task.VoucherAmount,
                            VoucherId = task.VoucherId,
                            PrepaidCard = task.PrepaidCardAmount,
                            PrepaidCardId = task.PrepaidCardId,
                            PointsMoney = task.PointsMoney,
                            CashTendered = task.CashTendered,
                            ConfirmDateTransfer = true,
                            ConfirmDebt = false
                        });
                        sw.Stop();
                        result.Ok = pay.Ok;
                        result.ErrorMessage = pay.ErrorMessage;
                        result.CreatedId = pay.PrimaryBillId;
                        result.CreatedNumber = pay.PaidBillNames;
                        break;

                    case MultiTestOpKinds.SelectTable:
                        ServiceOpResult select = tableService.SelectTable(task.TableId, task.PreviousTableId);
                        sw.Stop();
                        result.Ok = select.Ok;
                        result.ErrorMessage = select.ErrorMessage;
                        result.CreatedId = select.Bill != null ? select.Bill.Id : null;
                        break;

                    case MultiTestOpKinds.KitchenSend:
                        CaseC8KitchenSend.SendFromWorker(tableService, session, task, result, sw);
                        break;

                    case MultiTestOpKinds.MixedLoop:
                        CaseC9MixedSales.SellUntilDone(workerIndex, task, tableService, voucherService, purchaseService, stockExportService, session, result);
                        sw.Stop();
                        break;

                    case MultiTestOpKinds.VoucherIncome:
                    case MultiTestOpKinds.VoucherExpense:
                        VoucherKind vKind = task.OpKind == MultiTestOpKinds.VoucherIncome
                            ? VoucherKind.Income
                            : VoucherKind.Expense;
                        string vNum = voucherService.GenerateNumber(vKind, task.DocDate);
                        VoucherRow vRow = VoucherRow.NewDefault(vKind);
                        vRow.Name = vNum;
                        vRow.Date = task.DocDate;
                        vRow.ObjectName = "Doi tuong MT";
                        vRow.StoreId = session.CurrentStore != null ? session.CurrentStore.Id : "";
                        vRow.ReasonId = task.ReasonId;
                        vRow.Amount = task.Amount;
                        vRow.Description = vKind == VoucherKind.Income ? "Thu thu nghiem MT" : "Chi thu nghiem MT";
                        vRow.Note = task.Tag ?? "";
                        vRow.Transfer = false;
                        vRow.NoDebtChange = true;
                        VoucherSaveResult vRes = voucherService.Save(vRow);
                        sw.Stop();
                        result.Ok = vRes.Ok;
                        result.CreatedId = vRes.SavedId;
                        result.CreatedNumber = !string.IsNullOrEmpty(vRes.SavedNumber) ? vRes.SavedNumber : vNum;
                        result.ErrorMessage = vRes.ErrorMessage;
                        break;

                    case MultiTestOpKinds.PurchaseDoc:
                        string pNum = purchaseService.GenerateNumber(task.DocDate);
                        PurchaseRow pRow = PurchaseRow.NewDefault();
                        pRow.Name = pNum;
                        pRow.Date = task.DocDate;
                        pRow.WarehouseId = task.WarehouseId;
                        pRow.Description = "Nhap kho MT";
                        pRow.Note = task.Tag ?? "";
                        pRow.PaidAmount = 0m;
                        pRow.Lines = new List<PurchaseLine>
                        {
                            new PurchaseLine
                            {
                                ProductId = task.ProductId,
                                ProductName = task.ProductName ?? "Hang MT",
                                UnitId = task.UnitId,
                                UnitName = task.UnitName ?? "",
                                BaseUnitId = task.UnitId,
                                BaseUnitName = task.UnitName ?? "",
                                RawQuantity = task.Quantity > 0m ? task.Quantity : 1m,
                                UnitPrice = task.UnitPrice,
                                DiscountPct = 0m,
                                Note = ""
                            }
                        };
                        PurchaseSaveResult pRes = purchaseService.Save(pRow);
                        sw.Stop();
                        result.Ok = pRes.Ok;
                        result.CreatedId = pRes.SavedId;
                        result.CreatedNumber = !string.IsNullOrEmpty(pRes.SavedNumber) ? pRes.SavedNumber : pNum;
                        result.ErrorMessage = pRes.ErrorMessage;
                        break;

                    case MultiTestOpKinds.StockExportDoc:
                        string eNum = stockExportService.GenerateNumber(task.DocDate);
                        StockDocumentRow eRow = StockDocumentRow.NewDefault(StockDocumentKind.Export);
                        eRow.Name = eNum;
                        eRow.Date = task.DocDate;
                        eRow.SourceWarehouseId = task.WarehouseId;
                        eRow.Description = "Xuat kho MT";
                        eRow.Note = task.Tag ?? "";
                        eRow.Lines = new List<StockDocumentLine>
                        {
                            new StockDocumentLine
                            {
                                ProductId = task.ProductId,
                                ProductName = task.ProductName ?? "Hang MT",
                                UnitId = task.UnitId,
                                UnitName = task.UnitName ?? "",
                                BaseUnitId = task.UnitId,
                                BaseUnitName = task.UnitName ?? "",
                                RawQuantity = task.Quantity > 0m ? task.Quantity : 1m,
                                UnitPrice = task.UnitPrice,
                                DiscountPct = 0m,
                                Note = ""
                            }
                        };
                        StockDocumentSaveResult eRes = stockExportService.Save(eRow);
                        sw.Stop();
                        result.Ok = eRes.Ok;
                        result.CreatedId = eRes.SavedId;
                        result.CreatedNumber = !string.IsNullOrEmpty(eRes.SavedNumber) ? eRes.SavedNumber : eNum;
                        result.ErrorMessage = eRes.ErrorMessage;
                        break;

                    default:
                        sw.Stop();
                        result.Ok = false;
                        result.ErrorMessage = "Loại thao tác không hỗ trợ: " + (task.OpKind ?? "");
                        break;
                }
            }
            catch (Exception ex)
            {
                sw.Stop();
                result.Ok = false;
                result.ExceptionType = ex.GetType().Name + FirebirdCode(ex);
                result.ErrorMessage = ex.Message;
            }

            result.ElapsedMs = sw.Elapsed.TotalMilliseconds;
            return result;
        }
    }
}
#endif
