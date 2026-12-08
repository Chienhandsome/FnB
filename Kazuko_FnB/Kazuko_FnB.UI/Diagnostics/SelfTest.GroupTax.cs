using System;
using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Ca kiểm thử thuần (không DB) cho đợt 2 Trạm chế biến: thuế suất theo nhóm trên bill
    /// (docs/specs/tram-che-bien/nghiep-vu.md §5) và HĐĐT nhiều thuế suất (hddt-nhieu-thue-suat.md),
    /// tiêu chí nghiệm thu 10, 11, 12, 15a, 15b, 15c, 15d.
    /// </summary>
    public static partial class SelfTest
    {
        private static void GroupTaxTests(string db)
        {
            GroupTax_Case10_FallbackMatchesLegacy();
            GroupTax_Case11_TwoGroupRatesAndValidate();
            GroupTax_Case12_MixedGroupAndBillRate();
            GroupTax_ComboChildAndMaterialExportExcluded();
            GroupTax_Case15a_EInvoiceMultiRateAndServiceFee();
            GroupTax_Case15b_EInvoiceLegacyUnchanged();
            GroupTax_Case15c_EInvoiceTileThueZeroMixed();
            GroupTax_Case15d_EInvoiceInvalidGroupRateBlocked();
            GroupTaxDbTests(db);
        }

        // Mục 10: không delegate hoặc delegate trả null mọi dòng -> TienThue, TongCong bằng công thức cũ trên mọi kiểu bill.
        private static void GroupTax_Case10_FallbackMatchesLegacy()
        {
            Func<ServiceOrderLine, decimal?> allNull = delegate { return null; };

            var billA = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G1", Quantity = 2m, UnitPrice = 60000m },
                new ServiceOrderLine { ProductGroupId = "G2", Quantity = 1m, UnitPrice = 80000m }
            };
            // Giảm % (10%), không phí, thuế 8%, roundStep 1000.
            ServiceOrderTotals aOld = OrderCalculator.CalcTotals(billA, 10m, 0m, false, 0m, 0m, false, 8m, 0m, 1000m);
            ServiceOrderTotals aNull = OrderCalculator.CalcTotals(billA, 10m, 0m, false, 0m, 0m, false, 8m, 0m, 1000m, null);
            ServiceOrderTotals aFn = OrderCalculator.CalcTotals(billA, 10m, 0m, false, 0m, 0m, false, 8m, 0m, 1000m, allNull);

            // Giảm theo tiền 25.000, phí % (5%), thuế 10%, roundStep 1000.
            ServiceOrderTotals bOld = OrderCalculator.CalcTotals(billA, 0m, 25000m, true, 5m, 0m, false, 10m, 0m, 1000m);
            ServiceOrderTotals bFn = OrderCalculator.CalcTotals(billA, 0m, 25000m, true, 5m, 0m, false, 10m, 0m, 1000m, allNull);

            // Giảm % (5%), phí theo tiền 15.000, thuế 8%, roundStep 0.
            ServiceOrderTotals cOld = OrderCalculator.CalcTotals(billA, 5m, 0m, false, 0m, 15000m, true, 8m, 0m, 0m);
            ServiceOrderTotals cFn = OrderCalculator.CalcTotals(billA, 5m, 0m, false, 0m, 15000m, true, 8m, 0m, 0m, allNull);

            // A = 0 có phí tiền 10.000, thuế 10%, roundStep 1000 -> vẫn dùng công thức cũ (TienThue = 1.000, TongCong = 11.000).
            var zeroLines = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G1", Quantity = 1m, UnitPrice = 0m }
            };
            ServiceOrderTotals dOld = OrderCalculator.CalcTotals(zeroLines, 0m, 0m, false, 0m, 10000m, true, 10m, 0m, 1000m);
            ServiceOrderTotals dFn = OrderCalculator.CalcTotals(zeroLines, 0m, 0m, false, 0m, 10000m, true, 10m, 0m, 1000m, allNull);

            bool ok = TotalsEqual(aOld, aNull) && TotalsEqual(aOld, aFn)
                && TotalsEqual(bOld, bFn)
                && TotalsEqual(cOld, cFn)
                && TotalsEqual(dOld, dFn) && dFn.TienThue == 1000m && dFn.TongCong == 11000m;

            Check("TCB §7 [10] Thuế theo nhóm: không delegate / delegate trả null mọi dòng cho TienThue, TongCong bằng công thức cũ (gồm A = 0 có phí tiền)",
                ok,
                "A=" + aFn.TienThue + "/" + aFn.TongCong + ", B=" + bFn.TienThue + "/" + bFn.TongCong + ", C=" + cFn.TienThue + "/" + cFn.TongCong + ", D=" + dFn.TienThue + "/" + dFn.TongCong);
        }

        // Mục 11: trà sữa 100.000 (8%) + mì 100.000 (10%), giảm 10% -> TienThue 16.200, TongCong 196.200; ValidateInvoice khớp/lệch.
        private static void GroupTax_Case11_TwoGroupRatesAndValidate()
        {
            var lines = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G_TS", ItemName = "Trà sữa", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m },
                new ServiceOrderLine { ProductGroupId = "G_MI", ItemName = "Mì", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m }
            };
            Func<ServiceOrderLine, decimal?> rateFn = l =>
                l.ProductGroupId == "G_TS" ? (decimal?)8m : (l.ProductGroupId == "G_MI" ? (decimal?)10m : null);

            ServiceOrderTotals t = OrderCalculator.CalcTotals(lines, 10m, 0m, false, 0m, 0m, false, 0m, 0m, 0m, rateFn);
            var hdr = new ServiceOrderHeader
            {
                TileGiamGia = 10m,
                GiamTheoTien = false,
                TileThue = 0m,
                Lines = lines
            };
            OrderModePolicy.RecalcBillTotalsInPlace(hdr, 0m, rateFn);

            ServiceOrderValidationResult valWith = OrderCalculator.ValidateInvoice(hdr, hdr.Lines, 0m, rateFn);
            ServiceOrderValidationResult valWithout = OrderCalculator.ValidateInvoice(hdr, hdr.Lines, 0m);

            bool ok = t.TienHang == 200000m && t.TienGiamGia == 20000m
                && t.TienThue == 16200m && t.TongCong == 196200m
                && hdr.TienThue == 16200m && hdr.TongCong == 196200m
                && valWith.IsValid
                && !valWithout.IsValid && valWithout.ErrorMessage == ServiceOrderConstants.InvoiceDataErrorComponent;

            Check("TCB §7 [11] Thuế theo nhóm: trà sữa 100.000 (8%) + mì 100.000 (10%), giảm 10% -> TienThue 16.200, TongCong 196.200; ValidateInvoice cùng delegate hợp lệ, không delegate báo lệch",
                ok,
                "thue=" + t.TienThue + ", tong=" + t.TongCong + ", valWith=" + valWith.IsValid + ", valWithout=" + valWithout.IsValid);
        }

        // Mục 12: một nhóm 8%, nhóm kia null, TileThue 10%; đổi TileThue chỉ đổi phần nhóm chưa đặt.
        private static void GroupTax_Case12_MixedGroupAndBillRate()
        {
            var lines = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G_8", ItemName = "Trà sữa", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m },
                new ServiceOrderLine { ProductGroupId = "G_NONE", ItemName = "Bánh", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m }
            };
            Func<ServiceOrderLine, decimal?> rateFn = l => l.ProductGroupId == "G_8" ? (decimal?)8m : null;

            ServiceOrderTotals t10 = OrderCalculator.CalcTotals(lines, 0m, 0m, false, 0m, 0m, false, 10m, 0m, 0m, rateFn);
            ServiceOrderTotals t5 = OrderCalculator.CalcTotals(lines, 0m, 0m, false, 0m, 0m, false, 5m, 0m, 0m, rateFn);
            ServiceOrderTotals t0 = OrderCalculator.CalcTotals(lines, 0m, 0m, false, 0m, 0m, false, 0m, 0m, 0m, rateFn);

            // Có giảm bill 10%: B = 180.000 (mỗi nhóm 90.000); TileThue 10% -> 7.200 + 9.000 = 16.200; TileThue 5% -> 7.200 + 4.500 = 11.700.
            ServiceOrderTotals d10 = OrderCalculator.CalcTotals(lines, 10m, 0m, false, 0m, 0m, false, 10m, 0m, 0m, rateFn);
            ServiceOrderTotals d5 = OrderCalculator.CalcTotals(lines, 10m, 0m, false, 0m, 0m, false, 5m, 0m, 0m, rateFn);

            bool ok = t10.TienThue == 18000m && t10.TongCong == 218000m
                && t5.TienThue == 13000m && t5.TongCong == 213000m
                && (t10.TienThue - t5.TienThue) == 5000m
                && t0.TienThue == 8000m && t0.TongCong == 208000m
                && d10.TienThue == 16200m && d5.TienThue == 11700m && (d10.TienThue - d5.TienThue) == 4500m;

            Check("TCB §7 [12] Thuế theo nhóm: một nhóm 8%, nhóm kia null, TileThue 10%/5%/0% đúng công thức và đổi TileThue chỉ đổi phần nhóm chưa đặt",
                ok,
                "t10=" + t10.TienThue + ", t5=" + t5.TienThue + ", t0=" + t0.TienThue + ", d10=" + d10.TienThue + ", d5=" + d5.TienThue);
        }

        // Combo con và dòng xuất vật tư không góp trọng số; A = 0 có nhóm đặt thuế -> TienThue = 0.
        private static void GroupTax_ComboChildAndMaterialExportExcluded()
        {
            Func<ServiceOrderLine, decimal?> rateFn = l =>
                l.ProductGroupId == "G_8" ? (decimal?)8m : (l.ProductGroupId == "G_10" ? (decimal?)10m : null);

            var lines = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G_8", Quantity = 1m, UnitPrice = 100000m, ComboId = "C1" },
                new ServiceOrderLine { ProductGroupId = "G_10", Quantity = 2m, UnitPrice = 50000m, ComboParentId = "C1" },
                new ServiceOrderLine { ProductGroupId = "G_10", Quantity = 3m, UnitPrice = 50000m, XuatVatTu = 30 }
            };

            decimal a, s;
            bool anyGroup;
            OrderCalculator.ComputeLineTaxWeights(lines, 0m, rateFn, out a, out s, out anyGroup);
            ServiceOrderTotals totals = OrderCalculator.CalcTotals(lines, 0m, 0m, false, 0m, 0m, false, 0m, 0m, 0m, rateFn);

            // Chỉ combo con/xuất vật tư có nhóm đặt thuế còn dòng chính không đặt -> anyGroup phải false.
            var onlyChildHasRate = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G_NONE", Quantity = 1m, UnitPrice = 100000m, ComboId = "C2" },
                new ServiceOrderLine { ProductGroupId = "G_10", Quantity = 1m, UnitPrice = 50000m, ComboParentId = "C2" },
                new ServiceOrderLine { ProductGroupId = "G_10", Quantity = 1m, UnitPrice = 50000m, XuatVatTu = 30 }
            };
            decimal a2, s2;
            bool anyGroup2;
            OrderCalculator.ComputeLineTaxWeights(onlyChildHasRate, 5m, rateFn, out a2, out s2, out anyGroup2);

            // A = 0 có dòng đặt thuế riêng + phí tiền 10.000 -> TienThue = 0 theo §5.
            var zeroWithGroup = new List<ServiceOrderLine>
            {
                new ServiceOrderLine { ProductGroupId = "G_8", Quantity = 1m, UnitPrice = 0m }
            };
            ServiceOrderTotals zeroTotals = OrderCalculator.CalcTotals(zeroWithGroup, 0m, 0m, false, 0m, 10000m, true, 10m, 0m, 0m, rateFn);

            bool ok = a == 100000m && s == 800000m && anyGroup
                && totals.TienThue == 8000m && totals.TongCong == 108000m
                && !anyGroup2 && a2 == 100000m && s2 == 500000m
                && zeroTotals.TienThue == 0m && zeroTotals.TongCong == 10000m;

            Check("TCB §7 [§5] Combo con và dòng xuất vật tư không góp trọng số thuế; A = 0 có nhóm đặt thuế -> TienThue = 0",
                ok,
                "A=" + a + ", S=" + s + ", thue=" + totals.TienThue + ", anyChild=" + anyGroup2 + ", zeroThue=" + zeroTotals.TienThue);
        }

        // Mục 15a: ví dụ hddt-nhieu-thue-suat.md §5 (8% + 10%, giảm 20.000 -> 2 dòng CK -10.000, thuế 7.200 & 9.000, tổng 196.200) và có phí dịch vụ.
        private static void GroupTax_Case15a_EInvoiceMultiRateAndServiceFee()
        {
            var buyer = new EInvoiceBuyer { IsWalkIn = true };
            var bill1 = new EInvoiceBillInfo
            {
                Id = "b15a-1",
                BillNumber = "HD15A1",
                TienGiamGia = 20000m,
                PhiDichVu = 0m,
                TileThue = 0m,
                TienThue = 16200m,
                TongCong = 196200m,
                TienMat = 196200m
            };
            bill1.Lines.Add(new EInvoiceBillLine { Code = "TS", Name = "Trà sữa", Unit = "Ly", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m, GroupId = "G8", GroupName = "Trà sữa", GroupTaxRate = 8m });
            bill1.Lines.Add(new EInvoiceBillLine { Code = "MI", Name = "Mì cay", Unit = "Tô", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m, GroupId = "G10", GroupName = "Mì", GroupTaxRate = 10m });

            EInvoiceDocument doc1 = EInvoiceCalculator.Build(bill1, "8", buyer, "Quán mẫu", "k15a-1");
            EInvoiceLine tsLine = doc1.Lines.FirstOrDefault(l => l.Name == "Trà sữa");
            EInvoiceLine miLine = doc1.Lines.FirstOrDefault(l => l.Name == "Mì cay");
            List<EInvoiceLine> discLines = doc1.Lines.Where(l => l.Kind == EInvoiceLineKind.Discount).ToList();
            EInvoiceLine disc8 = discLines.FirstOrDefault(l => l.TaxCode == "8");
            EInvoiceLine disc10 = discLines.FirstOrDefault(l => l.TaxCode == "10");
            decimal taxSum8 = doc1.Lines.Where(l => l.TaxCode == "8").Sum(l => l.TaxAmount);
            decimal taxSum10 = doc1.Lines.Where(l => l.TaxCode == "10").Sum(l => l.TaxAmount);

            bool ok1 = doc1.HasMultipleTaxRates
                && doc1.Subtotal == 180000m && doc1.TaxAmount == 16200m && doc1.Total == 196200m
                && tsLine != null && tsLine.TaxCode == "8" && tsLine.AmountBeforeTax == 100000m && tsLine.TaxAmount == 8000m
                && miLine != null && miLine.TaxCode == "10" && miLine.AmountBeforeTax == 100000m && miLine.TaxAmount == 10000m
                && discLines.Count == 2
                && disc8 != null && disc8.AmountBeforeTax == -10000m && disc8.TaxAmount == -800m
                && disc10 != null && disc10.AmountBeforeTax == -10000m && disc10.TaxAmount == -1000m
                && taxSum8 == 7200m && taxSum10 == 9000m;

            // Trường hợp có phí dịch vụ: 100.000 (8%) + 200.000 (10%), phí DV 30.000 -> tách 10.000 (8%) và 20.000 (10%); g* = "10".
            var bill2 = new EInvoiceBillInfo
            {
                Id = "b15a-2",
                BillNumber = "HD15A2",
                TienGiamGia = 0m,
                PhiDichVu = 30000m,
                TileThue = 0m,
                TienThue = 30800m,
                TongCong = 360800m,
                TienMat = 360800m
            };
            bill2.Lines.Add(new EInvoiceBillLine { Code = "TS", Name = "Trà sữa", Unit = "Ly", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m, GroupId = "G8", GroupName = "Trà sữa", GroupTaxRate = 8m });
            bill2.Lines.Add(new EInvoiceBillLine { Code = "MI", Name = "Mì cay", Unit = "Tô", Quantity = 2m, UnitPrice = 100000m, Amount = 200000m, GroupId = "G10", GroupName = "Mì", GroupTaxRate = 10m });

            EInvoiceDocument doc2 = EInvoiceCalculator.Build(bill2, "8", buyer, "Quán mẫu", "k15a-2");
            List<EInvoiceLine> feeLines = doc2.Lines.Where(l => l.Name == EInvoiceCalculator.ServiceFeeLineName).ToList();
            EInvoiceLine fee8 = feeLines.FirstOrDefault(l => l.TaxCode == "8");
            EInvoiceLine fee10 = feeLines.FirstOrDefault(l => l.TaxCode == "10");
            decimal tax2_8 = doc2.Lines.Where(l => l.TaxCode == "8").Sum(l => l.TaxAmount);
            decimal tax2_10 = doc2.Lines.Where(l => l.TaxCode == "10").Sum(l => l.TaxAmount);

            bool ok2 = doc2.HasMultipleTaxRates && doc2.TaxCode == "10"
                && doc2.Subtotal == 330000m && doc2.TaxAmount == 30800m && doc2.Total == 360800m
                && feeLines.Count == 2
                && fee8 != null && fee8.AmountBeforeTax == 10000m
                && fee10 != null && fee10.AmountBeforeTax == 20000m
                && (fee8.AmountBeforeTax + fee10.AmountBeforeTax) == 30000m
                && tax2_8 == 8800m && tax2_10 == 22000m;

            Check("TCB §7 [15a] HĐĐT nhiều thuế suất: ví dụ 8%+10% giảm 20.000 (2 dòng CK -10.000, thuế 7.200 & 9.000, tổng 196.200) và tách phí dịch vụ theo tỉ lệ",
                ok1 && ok2,
                "doc1=" + doc1.Total + "(t8=" + taxSum8 + ",t10=" + taxSum10 + "), doc2=" + doc2.Total + "(taxCode=" + doc2.TaxCode + ",fees=" + feeLines.Count + ")");
        }

        // Mục 15b: không có dòng nào thuộc nhóm có thuế suất riêng -> HĐĐT y hệt đường cũ (cả cộng thuế và gồm thuế).
        private static void GroupTax_Case15b_EInvoiceLegacyUnchanged()
        {
            var buyer = new EInvoiceBuyer { IsWalkIn = true };

            // Cộng thuế (TILETHUE = 10%, không nhóm đặt thuế).
            var addBill = new EInvoiceBillInfo
            {
                Id = "b15b-add",
                BillNumber = "HD15B1",
                TienGiamGia = 15000m,
                PhiDichVu = 10000m,
                TileThue = 10m,
                TienThue = 14500m,
                TongCong = 159500m,
                TienMat = 159500m
            };
            addBill.Lines.Add(new EInvoiceBillLine { Code = "A", Name = "Món A", Unit = "Ly", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m });
            addBill.Lines.Add(new EInvoiceBillLine { Code = "B", Name = "Món B", Unit = "Ly", Quantity = 1m, UnitPrice = 50000m, Amount = 50000m });

            EInvoiceDocument addDoc = EInvoiceCalculator.Build(addBill, "8", buyer, "Quán mẫu", "k15b-1");
            bool okAdd = addDoc.TaxCode == "10" && addDoc.TaxFromBill && !addDoc.HasMultipleTaxRates
                && addDoc.Subtotal == 145000m && addDoc.TaxAmount == 14500m && addDoc.Total == 159500m
                && addDoc.Lines.Count == 4 && addDoc.Lines.All(l => l.TaxCode == "10");

            // Gồm thuế (TILETHUE = 0%, mã mặc định 8%, không nhóm đặt thuế).
            var incBill = new EInvoiceBillInfo
            {
                Id = "b15b-inc",
                BillNumber = "HD15B2",
                TienGiamGia = 10000m,
                PhiDichVu = 0m,
                TileThue = 0m,
                TienThue = 0m,
                TongCong = 90000m,
                TienMat = 90000m
            };
            incBill.Lines.Add(new EInvoiceBillLine { Code = "A", Name = "Trà sữa", Unit = "Ly", Quantity = 1m, UnitPrice = 50000m, Amount = 50000m });
            incBill.Lines.Add(new EInvoiceBillLine { Code = "B", Name = "Trà đào", Unit = "Ly", Quantity = 1m, UnitPrice = 50000m, Amount = 50000m });

            EInvoiceDocument incDoc = EInvoiceCalculator.Build(incBill, "8", buyer, "Quán mẫu", "k15b-2");
            bool okInc = incDoc.TaxCode == "8" && !incDoc.TaxFromBill && !incDoc.HasMultipleTaxRates
                && incDoc.Total == 90000m && incDoc.Lines.Count == 3
                && incDoc.Lines[0].AmountBeforeTax == 46296m && incDoc.Lines[0].TaxAmount == 3704m
                && incDoc.Lines[2].Kind == EInvoiceLineKind.Discount && incDoc.Lines[2].AmountBeforeTax == -9259m && incDoc.Lines[2].TaxAmount == -741m;

            Check("TCB §7 [15b] HĐĐT không có nhóm thuế suất riêng: y hệt đường cũ cho cả chế độ cộng thuế và gồm thuế",
                okAdd && okInc,
                "add=" + addDoc.Total + "/" + addDoc.TaxAmount + ", inc=" + incDoc.Total + "/" + incDoc.TaxAmount);
        }

        // Mục 15c: bill TILETHUE = 0 có một nhóm 8% và nhóm chưa đặt -> nhóm 8% cộng thuế, nhóm kia gồm thuế theo mã mặc định, tổng khớp.
        private static void GroupTax_Case15c_EInvoiceTileThueZeroMixed()
        {
            var buyer = new EInvoiceBuyer { IsWalkIn = true };
            var bill = new EInvoiceBillInfo
            {
                Id = "b15c",
                BillNumber = "HD15C",
                TienGiamGia = 0m,
                PhiDichVu = 0m,
                TileThue = 0m,
                TienThue = 8000m,
                TongCong = 208000m,
                TienMat = 208000m
            };
            bill.Lines.Add(new EInvoiceBillLine { Code = "TS", Name = "Trà sữa", Unit = "Ly", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m, GroupId = "G8", GroupName = "Trà sữa", GroupTaxRate = 8m });
            bill.Lines.Add(new EInvoiceBillLine { Code = "BN", Name = "Bánh ngọt", Unit = "Cái", Quantity = 1m, UnitPrice = 100000m, Amount = 100000m, GroupId = "GN", GroupName = "Bánh", GroupTaxRate = null });

            // Mã mặc định 10%: Trà sữa cộng thuế 8% (100.000 + 8.000), Bánh gồm thuế 10% (90.909 + 9.091).
            EInvoiceDocument docDiff = EInvoiceCalculator.Build(bill, "10", buyer, "Quán mẫu", "k15c-1");
            EInvoiceLine ts1 = docDiff.Lines[0];
            EInvoiceLine bn1 = docDiff.Lines[1];
            bool okDiff = docDiff.HasMultipleTaxRates && docDiff.Total == 208000m
                && ts1.TaxCode == "8" && ts1.AmountBeforeTax == 100000m && ts1.TaxAmount == 8000m && ts1.AmountAfterTax == 108000m
                && bn1.TaxCode == "10" && bn1.AmountBeforeTax == 90909m && bn1.TaxAmount == 9091m && bn1.AmountAfterTax == 100000m;

            // Mã mặc định 8% (trùng mã 8 nhưng tách 2 nhóm cộng thuế / gồm thuế): Trà sữa 100.000 + 8.000, Bánh 92.593 + 7.407.
            EInvoiceDocument docSame = EInvoiceCalculator.Build(bill, "8", buyer, "Quán mẫu", "k15c-2");
            EInvoiceLine ts2 = docSame.Lines[0];
            EInvoiceLine bn2 = docSame.Lines[1];
            bool okSame = !docSame.HasMultipleTaxRates && docSame.Total == 208000m
                && ts2.TaxCode == "8" && ts2.AmountBeforeTax == 100000m && ts2.TaxAmount == 8000m
                && bn2.TaxCode == "8" && bn2.AmountBeforeTax == 92593m && bn2.TaxAmount == 7407m;

            Check("TCB §7 [15c] HĐĐT TILETHUE = 0 có một nhóm 8% và nhóm chưa đặt: dòng 8% cộng thuế, dòng khác gồm thuế theo mã mặc định, tổng khớp",
                okDiff && okSame,
                "diffTotal=" + docDiff.Total + ", sameTotal=" + docSame.Total);
        }

        // Mục 15d: nhóm đặt thuế suất 7% -> chặn xuất bằng EInvoiceException nêu tên nhóm (hoặc tên mặt hàng nếu thiếu tên nhóm).
        private static void GroupTax_Case15d_EInvoiceInvalidGroupRateBlocked()
        {
            var buyer = new EInvoiceBuyer { IsWalkIn = true };
            var billWithGroup = new EInvoiceBillInfo
            {
                Id = "b15d-1",
                BillNumber = "HD15D1",
                TienThue = 7000m,
                TongCong = 107000m,
                TienMat = 107000m
            };
            billWithGroup.Lines.Add(new EInvoiceBillLine
            {
                Code = "TD",
                Name = "Trà đào",
                Unit = "Ly",
                Quantity = 1m,
                UnitPrice = 100000m,
                Amount = 100000m,
                GroupId = "G7",
                GroupName = "Đồ uống đặc biệt",
                GroupTaxRate = 7m
            });

            string msgGroup = null;
            try
            {
                EInvoiceCalculator.Build(billWithGroup, "8", buyer, "Quán mẫu", "k15d-1");
            }
            catch (EInvoiceException ex)
            {
                msgGroup = ex.Message;
            }

            var billNoGroupName = new EInvoiceBillInfo
            {
                Id = "b15d-2",
                BillNumber = "HD15D2",
                TienThue = 7000m,
                TongCong = 107000m,
                TienMat = 107000m
            };
            billNoGroupName.Lines.Add(new EInvoiceBillLine
            {
                Code = "TD",
                Name = "Trà đào",
                Unit = "Ly",
                Quantity = 1m,
                UnitPrice = 100000m,
                Amount = 100000m,
                GroupId = "G7",
                GroupName = "",
                GroupTaxRate = 7m
            });

            string msgItem = null;
            try
            {
                EInvoiceCalculator.Build(billNoGroupName, "8", buyer, "Quán mẫu", "k15d-2");
            }
            catch (EInvoiceException ex)
            {
                msgItem = ex.Message;
            }

            bool ok = !string.IsNullOrEmpty(msgGroup) && msgGroup.IndexOf("Đồ uống đặc biệt", StringComparison.Ordinal) >= 0 && msgGroup.IndexOf("7", StringComparison.Ordinal) >= 0
                && !string.IsNullOrEmpty(msgItem) && msgItem.IndexOf("Trà đào", StringComparison.Ordinal) >= 0 && msgItem.IndexOf("7", StringComparison.Ordinal) >= 0;

            Check("TCB §7 [15d] HĐĐT nhóm đặt thuế suất 7%: chặn xuất bằng EInvoiceException nêu tên nhóm (hoặc tên mặt hàng nếu không có tên nhóm)",
                ok,
                "grp=" + (msgGroup ?? "NONE") + " | item=" + (msgItem ?? "NONE"));
        }

        private static bool TotalsEqual(ServiceOrderTotals a, ServiceOrderTotals b)
        {
            return a != null && b != null
                && a.TienHang == b.TienHang
                && a.TienHangChuaGiam == b.TienHangChuaGiam
                && a.GiamGiaMatHang == b.GiamGiaMatHang
                && a.TileGiamGia == b.TileGiamGia
                && a.TienGiamGia == b.TienGiamGia
                && a.TilePhiDichVu == b.TilePhiDichVu
                && a.PhiDichVu == b.PhiDichVu
                && a.TienThue == b.TienThue
                && a.TongCong == b.TongCong
                && a.TienPhaiTra == b.TienPhaiTra;
        }
    }
}
