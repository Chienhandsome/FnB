using System;
using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    public sealed partial class TableService
    {
        public bool? MilkTeaPrintOverrideForTest { get; set; }
        private bool IsMilkTeaPrint { get { return MilkTeaPrintOverrideForTest ?? AppBrand.IsMilkTea; } }

        private ServicePrintRepository PrintRepo()
        {
            return new ServicePrintRepository(_databasePath);
        }

        // ------------------------------------------------------------------ Quyền in (§4)

        public bool CanTempPrintPermission(UserSession overrideSession = null)
        {
            return HasFunction(overrideSession ?? _session, ServiceOrderConstants.FuncInTamTinh);
        }

        public bool CanReprintBill(UserSession overrideSession = null)
        {
            return HasFunction(overrideSession ?? _session, ServiceOrderConstants.FuncInLaiBill);
        }

        // ------------------------------------------------------------------ Đọc dữ liệu hóa đơn & ghi nhận in tạm tính

        public ServiceInvoicePrintDocument LoadInvoiceForPrint(string billId)
        {
            return PrintRepo().LoadInvoiceForPrint(
                billId,
                SystemConfig.SuDungChucNangTamUngTrongDonHang,
                SystemConfig.CachTinhDiem,
                SystemConfig.DoanhSoTuongUngVoi1Diem,
                IsMilkTeaPrint, FeatureGate.Has(FeaturePart.CongNo));
        }

        public string FindLatestPaidBillId(string preferredTableId = null)
        {
            return PrintRepo().FindLatestPaidBillId(preferredTableId);
        }

        /// <summary>
        /// Chuẩn bị xem trước hóa đơn ("In thử bill (F8)" trong hộp thanh toán):
        /// kiểm quyền InTamTinh, kiểm DuLieuHoaDonOk và đọc dữ liệu từ CSDL, KHÔNG thay đổi DB.
        /// </summary>
        public TempPrintPrepareResult PrepareInvoicePreviewOnly(string billId, UserSession overrideSession = null)
        {
            if (string.IsNullOrEmpty(billId))
                return TempPrintPrepareResult.Fail(ServiceOrderConstants.SelectTableFirst);

            UserSession actor = overrideSession ?? _session;
            if (!HasFunction(actor, ServiceOrderConstants.FuncInTamTinh))
                return TempPrintPrepareResult.ReLogin(ServiceOrderConstants.FuncInTamTinh);

            decimal roundStep = SystemConfig.LamTronTien;
            bool includeAdvance = SystemConfig.SuDungChucNangTamUngTrongDonHang;
            int pointMode = SystemConfig.CachTinhDiem;
            int revPerPoint = SystemConfig.DoanhSoTuongUngVoi1Diem;

            RefreshSingleOpenBillTaxInTransaction(billId, roundStep);
            return PrintRepo().Read(conn =>
            {
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, null, billId);
                if (bill == null)
                    return TempPrintPrepareResult.Fail(ServicePrintConstants.BillNotFoundForPrint);

                Func<ServiceOrderLine, decimal?> lineTaxRate = GroupTaxRateResolver.CreateForBillIn(conn, null, _databasePath, bill.Lines);
                ServiceOrderValidationResult val = OrderCalculator.ValidateInvoice(bill, bill.Lines, roundStep, lineTaxRate);
                if (!val.IsValid)
                    return TempPrintPrepareResult.Fail(val.ErrorMessage);

                ServiceInvoicePrintDocument doc = ServicePrintRepository.LoadInvoiceForPrintIn(
                    conn, null, billId, includeAdvance, pointMode, revPerPoint, IsMilkTeaPrint, FeatureGate.Has(FeaturePart.CongNo));
                if (doc == null)
                    return TempPrintPrepareResult.Fail(ServicePrintConstants.BillNotFoundForPrint);

                return new TempPrintPrepareResult
                {
                    Ok = true,
                    NewTempPrintCount = doc.TempPrintCount,
                    Document = doc
                };
            });
        }

        /// <summary>
        /// Thực hiện phần nghiệp vụ DB của "In tạm tính" (§3.7, §4, goc-PrintInvoice-nhahang):
        /// kiểm quyền InTamTinh, kiểm bill chưa thanh toán + DuLieuHoaDonOk, kiểm SoLanInTamTinhToiDa,
        /// tăng SOLANINTAMTINH + ghi INTAMTINHLUC, ghi lưu vết TLUUVET (InBill), đọc lại dữ liệu mới từ CSDL.
        /// Ghi nhận TRƯỚC khi in như app gốc để không có giấy nào ra mà không được đếm; in không ra thì gọi UndoTempPrint.
        /// </summary>
        public TempPrintPrepareResult PrepareAndRecordTempPrint(
            string billId,
            string tableId,
            UserSession overrideSession = null)
        {
            if (string.IsNullOrEmpty(billId))
                return TempPrintPrepareResult.Fail(ServiceOrderConstants.SelectTableFirst);

            UserSession actor = overrideSession ?? _session;
            if (!HasFunction(actor, ServiceOrderConstants.FuncInTamTinh))
                return TempPrintPrepareResult.ReLogin(ServiceOrderConstants.FuncInTamTinh);

            int maxTempPrints = SystemConfig.SoLanInTamTinhToiDa;
            decimal roundStep = SystemConfig.LamTronTien;
            bool includeAdvance = SystemConfig.SuDungChucNangTamUngTrongDonHang;
            int pointMode = SystemConfig.CachTinhDiem;
            int revPerPoint = SystemConfig.DoanhSoTuongUngVoi1Diem;

            TempPrintPrepareResult outcome = null;
            PrintRepo().RunInTransaction((conn, tx) =>
            {
                string held = LockBillIn(conn, tx, billId, tableId);
                if (held != null)
                {
                    outcome = TempPrintPrepareResult.Fail(held);
                    return;
                }
                int currentTempPrints;
                if (!ServiceOrderRepository.IsBillEditableIn(conn, tx, billId, tableId, out currentTempPrints))
                {
                    outcome = TempPrintPrepareResult.Fail(ServiceOrderConstants.BillAlreadyPaid);
                    return;
                }

                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                if (bill == null)
                {
                    outcome = TempPrintPrepareResult.Fail(ServicePrintConstants.BillNotFoundForPrint);
                    return;
                }

                bool hasItem = bill.Lines != null && bill.Lines.Exists(l => l != null && !l.IsMaterialExport && !l.IsComboChild);
                if (!hasItem)
                {
                    outcome = TempPrintPrepareResult.Fail(ServicePaymentConstants.EmptyBillError);
                    return;
                }

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                RefreshOpenBillTaxIn(conn, tx, bill, roundStep, serverNow, tableId);

                Func<ServiceOrderLine, decimal?> lineTaxRate = GroupTaxRateResolver.CreateForBillIn(conn, tx, _databasePath, bill.Lines);
                ServiceOrderValidationResult val = OrderCalculator.ValidateInvoice(bill, bill.Lines, roundStep, lineTaxRate);
                if (!val.IsValid)
                {
                    outcome = TempPrintPrepareResult.Fail(val.ErrorMessage);
                    return;
                }

                if (maxTempPrints > 0 && currentTempPrints >= maxTempPrints)
                {
                    outcome = TempPrintPrepareResult.Fail(ServicePrintConstants.MaxTempPrintReached(maxTempPrints));
                    return;
                }

                DateTime? previousTime = ServicePrintRepository.LoadTempPrintTimeIn(conn, tx, billId);
                int updated = ServicePrintRepository.IncrementTempPrintIn(conn, tx, billId, actor.UserId, serverNow);
                if (updated != 1)
                {
                    outcome = TempPrintPrepareResult.Fail(ServiceOrderConstants.BillAlreadyPaid);
                    return;
                }

                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = ActivityConstants.FuncSuDungDichVu,
                        Kind = ActivityKind.InBill,
                        BillId = bill.Id,
                        TableName = bill.TableName,
                        Note = "In tạm tính hóa đơn " + bill.Name + " (lần " + (currentTempPrints + 1) + ")",
                        Amount = bill.TongCong,
                        Account = actor.UserName,
                        UserId = actor.UserId,
                        Time = serverNow
                    }
                });

                ServiceInvoicePrintDocument doc = ServicePrintRepository.LoadInvoiceForPrintIn(
                    conn, tx, billId, includeAdvance, pointMode, revPerPoint, IsMilkTeaPrint, FeatureGate.Has(FeaturePart.CongNo));

                outcome = new TempPrintPrepareResult
                {
                    Ok = true,
                    NewTempPrintCount = currentTempPrints + 1,
                    PreviousTempPrintTime = previousTime,
                    Actor = actor,
                    Document = doc
                };
            });

            return outcome ?? TempPrintPrepareResult.Fail("Không thể in tạm tính hóa đơn.");
        }

        /// <summary>
        /// Bỏ lần in tạm tính vừa ghi nhận khi chắc chắn không có gì được in ra (không có máy in, mẫu lỗi, người dùng hủy).
        /// Bill đã thanh toán thì giữ nguyên. Có ghi lưu vết.
        /// </summary>
        public void UndoTempPrint(string billId, TempPrintPrepareResult recorded)
        {
            if (string.IsNullOrEmpty(billId) || recorded == null || !recorded.Ok)
                return;

            UserSession actor = recorded.Actor ?? _session;
            PrintRepo().RunInTransaction((conn, tx) =>
            {
                LockBillRowIn(conn, tx, billId);
                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                int updated = ServicePrintRepository.DecrementTempPrintIn(
                    conn, tx, billId, recorded.NewTempPrintCount, recorded.PreviousTempPrintTime, actor.UserId, serverNow);
                if (updated == 0)
                    return;

                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                _activityLogger.WriteBatch(conn, tx, new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = ActivityConstants.FuncSuDungDichVu,
                        Kind = ActivityKind.InBill,
                        BillId = billId,
                        TableName = bill == null ? "" : bill.TableName,
                        Note = "In tạm tính hóa đơn " + (bill == null ? "" : bill.Name) + " không ra giấy, không tính lần " + recorded.NewTempPrintCount,
                        Account = actor.UserName,
                        UserId = actor.UserId,
                        Time = serverNow
                    }
                });
            });
        }

        /// <summary>
        /// Kiểm tra quyền InLaiBill và đọc lại dữ liệu bill đã thanh toán từ CSDL (không thay đổi DB).
        /// </summary>
        public TempPrintPrepareResult PrepareReprintPaidBill(string billId, UserSession overrideSession = null)
        {
            UserSession actor = overrideSession ?? _session;
            if (!HasFunction(actor, ServiceOrderConstants.FuncInLaiBill))
                return TempPrintPrepareResult.ReLogin(ServiceOrderConstants.FuncInLaiBill);

            if (string.IsNullOrEmpty(billId))
                return TempPrintPrepareResult.Fail(ServicePrintConstants.NoPaidBillToReprint);

            ServiceInvoicePrintDocument doc = LoadInvoiceForPrint(billId);
            if (doc == null)
                return TempPrintPrepareResult.Fail(ServicePrintConstants.BillNotFoundForPrint);

            return new TempPrintPrepareResult
            {
                Ok = true,
                NewTempPrintCount = doc.TempPrintCount,
                Document = doc
            };
        }

        // ------------------------------------------------------------------ In bếp / chế biến (§3.10, §6.6, goc-InCheBien)

        public static KitchenPrintSettings ReadKitchenSettings()
        {
            return new KitchenPrintSettings
            {
                Enabled = SystemConfig.SuDungChucNangInXuongBep,
                PrintFood = SystemConfig.InDoAn,
                PrintDrink = SystemConfig.InDoUong,
                PrintService = SystemConfig.InDichVu,
                PrintOther = SystemConfig.InDoKhac,
                SeparateFoodAndDrink = SystemConfig.InRiengDoAnUong,
                ByArea = SystemConfig.InPhaCheTheoKhuVuc,
                IncludeUnitPrice = SystemConfig.InDonGiaTrenMauInBep,
                Copies = Math.Max(1, Math.Min(5, SystemConfig.SoLienInCheBien)),
                OneItemPerSlip = SystemConfig.InMoiDoRa1To,
                ExtraCounterCopy = SystemConfig.InThem1LienTaiQuay,
                LogActivity = SystemConfig.LuuVetInCheBien
            };
        }

        /// <summary>
        /// Lập kế hoạch in bếp cho một bill đang mở theo Trạm chế biến (docs/specs/tram-che-bien/nghiep-vu.md §4):
        /// kiểm tra trạng thái bill, cấu hình in bếp, file trạm chế biến, tính chênh lệch chưa in so với TINCHEBIEN
        /// và gom thành phiếu theo từng trạm đang dùng.
        /// </summary>
        public KitchenPrintPlan BuildKitchenPrintPlan(
            string billId,
            IKitchenPrinterStore printerStore,
            string defaultWindowsPrinter = null)
        {
            IList<string> installed = printerStore != null ? printerStore.GetInstalledPrinters() : null;
            return BuildKitchenPrintPlan(billId, installed, defaultWindowsPrinter);
        }

        public KitchenPrintPlan BuildKitchenPrintPlan(
            string billId,
            IList<string> installedPrinters,
            string defaultWindowsPrinter = null)
        {
            var plan = new KitchenPrintPlan { BillId = billId };
            if (string.IsNullOrEmpty(billId))
            {
                plan.ErrorMessage = ServiceOrderConstants.SelectTableFirst;
                return plan;
            }

            KitchenPrintSettings settings = ReadKitchenSettings();
            if (!settings.Enabled)
            {
                plan.ErrorMessage = ServicePrintConstants.KitchenFeatureDisabled;
                return plan;
            }

            KitchenStationSnapshot stationSnap = KitchenStationCache.GetSnapshot(_databasePath);
            if (stationSnap.HasError)
            {
                plan.ErrorMessage = stationSnap.LoadError;
                return plan;
            }

            string held = HoldForKitchen(billId);
            if (held != null)
            {
                plan.ErrorMessage = held;
                return plan;
            }

            return PrintRepo().Read(conn =>
            {
                plan.NextPrintSeq = ServicePrintRepository.GetNextKitchenPrintSeqIn(conn, null, billId);
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, null, billId);
                if (bill == null)
                {
                    plan.ErrorMessage = ServicePrintConstants.BillNotFoundForPrint;
                    return plan;
                }
                if (bill.PaidFlag != 0)
                {
                    plan.ErrorMessage = ServicePrintConstants.KitchenBillAlreadyPaid;
                    return plan;
                }

                plan.BillName = bill.Name ?? "";
                plan.TableName = bill.TableName ?? "";
                plan.AreaId = bill.AreaId ?? "";
                plan.AreaName = bill.AreaName ?? "";

                List<KitchenRawLine> billLines = ServicePrintRepository.LoadKitchenBillLinesIn(conn, null, billId, IsMilkTeaPrint);
                List<KitchenRawLine> printedLines = ServicePrintRepository.LoadKitchenPrintedLinesIn(conn, null, billId);
                List<KitchenPendingItem> pending = KitchenPrintRules.ComputePendingItems(
                    billLines, printedLines, settings.IncludeUnitPrice);

                if (pending.Count == 0)
                {
                    plan.NoItemsToPrint = true;
                    plan.ErrorMessage = ServicePrintConstants.KitchenNoItemToPrint;
                    return plan;
                }

                int skipped;
                List<KitchenPrintBatch> batches = KitchenPrintRules.BuildBatches(
                    settings,
                    pending,
                    stationSnap.Stations,
                    stationSnap.ResolveStationId,
                    installedPrinters,
                    out skipped,
                    defaultWindowsPrinter);

                plan.SkippedItemCount = skipped;
                if (batches.Count == 0)
                {
                    if (skipped == 0)
                    {
                        plan.NoItemsToPrint = true;
                        plan.ErrorMessage = ServicePrintConstants.KitchenNoItemToPrint;
                        return plan;
                    }
                    plan.NoStationItems = true;
                    plan.NoItemsToPrint = true;
                    plan.ErrorMessage = ServicePrintConstants.KitchenNoStationItems;
                    return plan;
                }

                plan.Batches = batches;
                plan.Ok = true;
                return plan;
            });
        }

        /// <summary>
        /// Đọc danh sách các món chưa gửi bếp của bill (so sánh TDONHANGCHITIET với TINCHEBIEN) mà không cần kiểm máy in.
        /// Trả rỗng nếu chức năng in xuống bếp đang tắt. Không đổi luật ComputePendingItems.
        /// </summary>
        public List<KitchenPendingItem> LoadKitchenPendingItems(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return new List<KitchenPendingItem>();
            KitchenPrintSettings settings = ReadKitchenSettings();
            if (!settings.Enabled)
                return new List<KitchenPendingItem>();
            return PrintRepo().Read(conn =>
            {
                List<KitchenRawLine> billLines = ServicePrintRepository.LoadKitchenBillLinesIn(conn, null, billId, IsMilkTeaPrint);
                List<KitchenRawLine> printedLines = ServicePrintRepository.LoadKitchenPrintedLinesIn(conn, null, billId);
                return KitchenPrintRules.ComputePendingItems(billLines, printedLines, settings.IncludeUnitPrice);
            });
        }

        public int GetNextKitchenPrintSeq(string billId)
        {
            if (string.IsNullOrEmpty(billId))
                return 1;
            return PrintRepo().Read(conn => ServicePrintRepository.GetNextKitchenPrintSeqIn(conn, null, billId));
        }

        /// <summary>
        /// Ghi nhận các dòng đã in vào TINCHEBIEN sau khi phát lệnh in (LuuInCheBien) và ghi TLUUVET nếu bật.
        /// Trả về thông báo lỗi nếu hóa đơn đã thanh toán giữa chừng, ngược lại trả null.
        /// </summary>
        public string RecordKitchenPrintedBatch(
            string billId,
            string tableName,
            KitchenPrintBatch batch,
            int printSeq,
            bool autoPrint)
        {
            if (string.IsNullOrEmpty(billId) || batch == null || batch.Items == null || batch.Items.Count == 0)
                return null;

            string error = null;
            bool logDetail = SystemConfig.LuuVetInCheBien;
            PrintRepo().RunInTransaction((conn, tx) =>
            {
                string tableId = LockBillRowIn(conn, tx, billId);
                string otherHolder;
                if (UsesHolds && !ServiceOrderRepository.IsTableLockedByOtherIn(conn, tx, tableId, HolderId, out otherHolder))
                    ServiceOrderRepository.HoldTableIn(conn, tx, tableId, HolderId);
                ServiceOrderHeader bill = ServiceOrderRepository.LoadBillIn(conn, tx, billId);
                if (bill == null || bill.PaidFlag != 0)
                {
                    error = ServicePrintConstants.KitchenBillAlreadyPaid;
                    return;
                }

                DateTime serverNow = InvoiceNumberRepository.GetServerTimestamp(conn, tx);
                ServicePrintRepository.InsertKitchenPrintedItemsIn(
                    conn, tx, billId, batch.Items, printSeq, _session.UserId, serverNow);

                var logs = new List<ActivityLogRequest>();
                logs.Add(new ActivityLogRequest
                {
                    FunctionName = ActivityConstants.FuncSuDungDichVu,
                    Kind = ActivityKind.InCheBien,
                    BillId = billId,
                    TableName = string.IsNullOrEmpty(tableName) ? bill.TableName : tableName,
                    Note = (autoPrint ? "In pha chế tự động: " : "In pha chế: ") + (batch.Caption ?? ""),
                    Account = _session.UserName,
                    UserId = _session.UserId,
                    Time = serverNow
                });
                if (logDetail)
                {
                    for (int i = 0; i < batch.Items.Count; i++)
                    {
                        KitchenPendingItem it = batch.Items[i];
                        logs.Add(new ActivityLogRequest
                        {
                            FunctionName = ActivityConstants.FuncSuDungDichVu,
                            Kind = ActivityKind.InCheBien,
                            BillId = billId,
                            TableName = string.IsNullOrEmpty(tableName) ? bill.TableName : tableName,
                            Note = "In chế biến (" + (batch.PrinterName ?? "") + "): " + it.ItemName,
                            ItemName = it.ItemName,
                            Quantity = it.Quantity,
                            UnitPrice = it.UnitPrice,
                            Account = _session.UserName,
                            UserId = _session.UserId,
                            Time = serverNow
                        });
                    }
                }
                _activityLogger.WriteBatch(conn, tx, logs);
            });
            return error;
        }
    }
}
