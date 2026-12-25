using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Services.Remote;

namespace Kazuko_FnB.Services.CustomerDisplay
{
    /// <summary>
    /// Hàm thuần dựng snapshot bill và thông tin VietQR cho màn hình phụ từ dữ liệu sẵn có ở hộp thanh toán
    /// (docs/specs/man-hinh-phu/nghiep-vu.md §3, §5). Không tính lại tiền, không phụ thuộc WinForms.
    /// </summary>
    public static class CustomerDisplaySnapshotBuilder
    {
        private static readonly Dictionary<string, string> BankNamesByBin = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "970436", "Vietcombank" },
            { "970415", "VietinBank" },
            { "970418", "BIDV" },
            { "970405", "Agribank" },
            { "970407", "Techcombank" },
            { "970422", "MB Bank" },
            { "970416", "ACB" },
            { "970432", "VPBank" },
            { "970423", "TPBank" },
            { "970403", "Sacombank" },
            { "970437", "HDBank" },
            { "970441", "VIB" },
            { "970443", "SHB" },
            { "970448", "OCB" },
            { "970426", "MSB" },
            { "970431", "Eximbank" },
            { "970428", "Nam A Bank" },
            { "970449", "LPBank" },
            { "970454", "BVBank" },
            { "970414", "OceanBank" },
            { "970406", "DongA Bank" },
            { "970429", "SCB" },
            { "970440", "SeABank" },
            { "970427", "VietABank" },
            { "970433", "VietBank" },
            { "970412", "PVcomBank" },
            { "970425", "ABBANK" },
            { "970409", "Bac A Bank" },
            { "970452", "KienlongBank" }
        };

        /// <summary>Định dạng số tiền VND kiểu #,##0 dùng dấu chấm ngăn nghìn (độc lập CultureInfo của Windows).</summary>
        public static string FormatVnd(decimal amount)
        {
            decimal rounded = Math.Round(amount, 0, MidpointRounding.AwayFromZero);
            if (rounded == 0m)
                return "0";
            return rounded.ToString("#,##0", NumberInput.ViFormat);
        }

        public static string FormatQty(decimal qty)
        {
            return NumberInput.FormatForDisplay(qty, 2, true);
        }

        public static string FormatPercent(decimal pct)
        {
            return NumberInput.FormatForDisplay(pct, 2, false);
        }

        /// <summary>
        /// Dựng snapshot bill từ PaymentDialogContext + danh sách ServiceOrderHeader tương ứng và số NetDue đang hiện trên hộp thanh toán.
        /// </summary>
        public static CustomerDisplayBillSnapshot BuildBillSnapshot(
            PaymentDialogContext ctx,
            IList<ServiceOrderHeader> bills,
            decimal netDue,
            decimal oldDebt,
            CustomerDisplayVietQr vietQr)
        {
            var snap = new CustomerDisplayBillSnapshot();
            if (ctx == null)
                return snap;

            bool isGroup = ctx.IsGroupPayment || (bills != null && bills.Count > 1);
            snap.IsGroupPayment = isGroup;
            snap.TableTitle = BuildTableTitle(ctx, bills, isGroup);
            snap.BillCode = ResolveBillCode(ctx, bills);

            decimal tienHang = 0m;
            decimal tienGiam = 0m;
            decimal phiDichVu = 0m;
            decimal tienThue = 0m;
            decimal? commonDiscountRate = null;
            bool discountRateConsistent = true;

            if (bills != null && bills.Count > 0)
            {
                for (int i = 0; i < bills.Count; i++)
                {
                    ServiceOrderHeader b = bills[i];
                    if (b == null)
                        continue;

                    if (isGroup)
                    {
                        string hdrTable = TableService.IsCounterArea(b.AreaId)
                            ? TableService.FormatCounterOrderTitle(b.Name)
                            : FormatSingleTableLabel(b.TableName, b.AreaName);
                        if (hdrTable.Length == 0)
                            hdrTable = "Hóa đơn " + (b.Name ?? "");
                        snap.Lines.Add(new CustomerDisplayLineItem
                        {
                            IsSectionHeader = true,
                            Name = hdrTable
                        });
                    }

                    AppendBillLines(snap.Lines, b.Lines);

                    tienHang += b.TienHang;
                    tienGiam += b.TienGiamGia;
                    phiDichVu += b.PhiDichVu;
                    tienThue += b.TienThue;

                    if (!commonDiscountRate.HasValue)
                        commonDiscountRate = b.TileGiamGia;
                    else if (commonDiscountRate.Value != b.TileGiamGia)
                        discountRateConsistent = false;
                }
            }
            else
            {
                tienHang = ctx.TotalBills;
            }

            snap.TienHang = tienHang;
            snap.TienHangText = FormatVnd(tienHang);
            snap.TileGiamGia = (discountRateConsistent && commonDiscountRate.HasValue) ? commonDiscountRate.Value : 0m;
            snap.TienGiamGia = tienGiam;
            snap.TienGiamGiaText = FormatVnd(tienGiam);
            snap.PhiDichVu = phiDichVu;
            snap.PhiDichVuText = FormatVnd(phiDichVu);
            snap.TienThue = tienThue;
            snap.TienThueText = FormatVnd(tienThue);
            snap.DatCoc = ctx.TotalDeposit;
            snap.DatCocText = FormatVnd(ctx.TotalDeposit);
            snap.NoCu = oldDebt;
            snap.NoCuText = FormatVnd(oldDebt);
            snap.TongCong = netDue;
            snap.TongCongText = FormatVnd(netDue);
            snap.VietQr = vietQr != null ? vietQr.Clone() : null;

            return snap;
        }

        /// <summary>Dựng thông tin VietQR khi Chuyển khoản &gt; 0 và tài khoản có cấu hình VietQR hợp lệ (§5).</summary>
        public static CustomerDisplayVietQr BuildVietQr(
            VietQrAccountConfig qrCfg,
            string bankAccountName,
            decimal transferAmount,
            string billCode)
        {
            if (qrCfg == null || !qrCfg.IsConfigured || transferAmount <= 0m)
                return null;

            long amountVnd = VietQrPayload.RoundUpVnd(transferAmount);
            if (amountVnd <= 0L)
                return null;

            try
            {
                string content = VietQrPayload.SanitizeContent(billCode);
                string payload = VietQrPayload.Build(qrCfg.Bin, qrCfg.AccountNo, transferAmount, content);
                string bankName = ResolveBankDisplayName(bankAccountName, qrCfg.Bin);
                return new CustomerDisplayVietQr
                {
                    Payload = payload,
                    Bin = qrCfg.Bin,
                    BankName = bankName,
                    AccountNo = qrCfg.AccountNo,
                    AmountVnd = amountVnd,
                    AmountText = FormatVnd(amountVnd),
                    Content = content,
                    QrKey = ComputeShortHash(payload)
                };
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Tính số tiền thực đã thanh toán để hiện trên màn Cảm ơn từ kết quả ExecutePayment.</summary>
        public static decimal ResolvePaidAmount(PaymentExecutionResult result, decimal fallbackNetDue)
        {
            if (result != null && result.Allocation != null)
            {
                PaymentAllocationResult alloc = result.Allocation;
                decimal paidNet = alloc.TotalPaidInput - alloc.Change;
                if (paidNet > 0m)
                    return paidNet;
                if (alloc.TotalDepositUsed > 0m)
                    return alloc.TotalDepositUsed;
                if (alloc.NetDue > 0m)
                    return alloc.NetDue;
                return Math.Max(0m, alloc.TotalBills);
            }
            return Math.Max(0m, fallbackNetDue);
        }

        public static string ResolveBankDisplayName(string accountDisplayName, string bin)
        {
            string cleanAcc = (accountDisplayName ?? "").Trim();
            string cleanBin = (bin ?? "").Trim();
            string knownBank;
            BankNamesByBin.TryGetValue(cleanBin, out knownBank);

            if (cleanAcc.Length > 0)
            {
                if (cleanBin.Length > 0 && cleanAcc.IndexOf(cleanBin, StringComparison.Ordinal) < 0)
                    return cleanAcc + " (" + cleanBin + ")";
                return cleanAcc;
            }
            if (!string.IsNullOrEmpty(knownBank))
                return knownBank + " (" + cleanBin + ")";
            return cleanBin.Length > 0 ? ("BIN " + cleanBin) : "";
        }

        public static string FormatLineNote(ServiceOrderLine l)
        {
            if (l == null)
                return "";
            if (l.IsPromoGift)
                return !string.IsNullOrWhiteSpace(l.Note)
                    ? l.Note.Trim()
                    : (!string.IsNullOrWhiteSpace(l.PromotionLabel) ? l.PromotionLabel.Trim() : "");
            if (l.IsPromoDiscounted)
            {
                string tag = !string.IsNullOrWhiteSpace(l.PromotionLabel) ? l.PromotionLabel.Trim() : "KM";
                string userNote = (l.Note ?? "").Trim();
                if (userNote.Length == 0)
                    return tag;
                if (userNote.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0)
                    return userNote;
                return tag + " · " + userNote;
            }
            return (l.Note ?? "").Trim();
        }

        private static void AppendBillLines(List<CustomerDisplayLineItem> target, IList<ServiceOrderLine> lines)
        {
            if (lines == null)
                return;
            for (int i = 0; i < lines.Count; i++)
            {
                ServiceOrderLine l = lines[i];
                if (l == null || l.IsMaterialExport)
                    continue;
                if (MilkTeaMenuBuilder.IsHiddenToppingChild(l, lines))
                    continue;
                target.Add(new CustomerDisplayLineItem
                {
                    IsSectionHeader = false,
                    Name = (l.ItemName ?? "").Trim(),
                    Note = FormatLineNote(l),
                    Quantity = l.Quantity,
                    QuantityText = FormatQty(l.Quantity),
                    UnitPrice = l.UnitPrice,
                    UnitPriceText = FormatVnd(l.UnitPrice),
                    Amount = l.Amount,
                    AmountText = FormatVnd(l.Amount),
                    IsComboChild = l.IsComboChild,
                    IsPromoGift = l.IsPromoGift
                });
            }
        }

        private static string BuildTableTitle(PaymentDialogContext ctx, IList<ServiceOrderHeader> bills, bool isGroup)
        {
            if (!isGroup)
            {
                if (bills != null && bills.Count > 0 && bills[0] != null)
                {
                    if (TableService.IsCounterArea(bills[0].AreaId))
                        return TableService.FormatCounterOrderTitle(bills[0].Name);
                    string lbl = FormatSingleTableLabel(bills[0].TableName, bills[0].AreaName);
                    if (lbl.Length > 0)
                        return lbl;
                }
                if (ctx.Bills != null && ctx.Bills.Count > 0 && ctx.Bills[0] != null)
                    return (ctx.Bills[0].TableName ?? "").Trim();
                return "";
            }

            var names = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (bills != null && bills.Count > 0)
            {
                for (int i = 0; i < bills.Count; i++)
                {
                    string t = bills[i] != null ? (bills[i].TableName ?? "").Trim() : "";
                    if (t.Length > 0 && seen.Add(t))
                        names.Add(t);
                }
            }
            else if (ctx.Bills != null)
            {
                for (int i = 0; i < ctx.Bills.Count; i++)
                {
                    string t = ctx.Bills[i] != null ? (ctx.Bills[i].TableName ?? "").Trim() : "";
                    if (t.Length > 0 && seen.Add(t))
                        names.Add(t);
                }
            }
            return string.Join(", ", names.ToArray());
        }

        private static string FormatSingleTableLabel(string tableName, string areaName)
        {
            string tbl = (tableName ?? "").Trim();
            string area = (areaName ?? "").Trim();
            if (tbl.Length == 0)
                return area;
            if (area.Length == 0 || tbl.IndexOf(area, StringComparison.OrdinalIgnoreCase) >= 0)
                return tbl;
            return tbl + " · " + area;
        }

        private static string ResolveBillCode(PaymentDialogContext ctx, IList<ServiceOrderHeader> bills)
        {
            if (ctx.Bills != null && ctx.Bills.Count > 0)
            {
                for (int i = 0; i < ctx.Bills.Count; i++)
                {
                    if (ctx.Bills[i] != null && string.Equals(ctx.Bills[i].BillId, ctx.PrimaryBillId, StringComparison.Ordinal))
                    {
                        string bn = (ctx.Bills[i].BillName ?? "").Trim();
                        if (bn.Length > 0)
                            return bn;
                    }
                }
                string first = (ctx.Bills[0].BillName ?? "").Trim();
                if (first.Length > 0)
                    return first;
            }
            if (bills != null && bills.Count > 0 && bills[0] != null)
                return (bills[0].Name ?? "").Trim();
            return "";
        }

        private static string ComputeShortHash(string text)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                const string hex = "0123456789abcdef";
                var chars = new char[12];
                for (int i = 0; i < 6; i++)
                {
                    byte b = hash[i];
                    chars[i * 2] = hex[b >> 4];
                    chars[i * 2 + 1] = hex[b & 0x0F];
                }
                return new string(chars);
            }
        }
    }
}
