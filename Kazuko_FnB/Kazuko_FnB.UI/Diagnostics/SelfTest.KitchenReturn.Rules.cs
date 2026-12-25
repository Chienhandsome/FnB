using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Ca selftest luật thuần cho phần A (<see cref="KitchenReturnRules.Reconcile"/>) và
        /// phần B (<see cref="KitchenReturnRules.CancelOnly"/>), không cần cơ sở dữ liệu.
        /// </summary>
        private static void KitchenReturnPureRuleTests()
        {
            KitchenReturnRules_TestOffsetAndCaG();
            KitchenReturnRules_TestSentNotePriorityAndSplit();
            KitchenReturnRules_TestNormalNegativeOverflow();
            KitchenReturnRules_TestHistoryReconstructionGroups();
            KitchenReturnRules_TestMilkTeaToppingCandidates();
            KitchenReturnRules_TestCancelOnlyAndRecordRows();
        }

        private static KitchenRawLine KrRaw(
            string name,
            decimal qty,
            string note = "",
            string drinkType = "1",
            string unitId = "U1",
            decimal price = 30000m,
            DateTime? timeCreated = null,
            int? printSeq = null,
            string productId = "P1",
            string groupId = "G1")
        {
            return new KitchenRawLine
            {
                ProductId = productId,
                ItemName = name,
                Note = note,
                DrinkTypeId = drinkType,
                UnitId = unitId,
                UnitName = "Ly",
                GroupId = groupId,
                UnitPrice = price,
                Quantity = qty,
                TimeCreated = timeCreated,
                PrintSeq = printSeq
            };
        }

        private static decimal SumRecordQty(KitchenPendingItem item)
        {
            if (item == null)
                return 0m;
            if (item.RecordRows == null || item.RecordRows.Count == 0)
                return item.Quantity;
            decimal s = 0m;
            for (int i = 0; i < item.RecordRows.Count; i++)
                s += item.RecordRows[i].Quantity;
            return s;
        }

        private static void KitchenReturnRules_TestOffsetAndCaG()
        {
            // Ca G: chưa gửi 2 (ghi chú rỗng), trả 1 ("Trả đồ") -> 1 dòng gửi +1 rỗng, RecordRows = (+2 rỗng, -1 "Trả đồ")
            var billG = new List<KitchenRawLine>
            {
                KrRaw("Trà đào", 2m, ""),
                KrRaw("Trà đào", -1m, ReturnItemRules.ReturnNote)
            };
            List<KitchenPendingItem> rawG = KitchenPrintRules.ComputePendingItems(billG, null, false);
            List<KitchenPendingItem> outG = KitchenReturnRules.Reconcile(rawG, null, false);

            bool caGOk = outG.Count == 1
                && outG[0].Quantity == 1m
                && outG[0].Note == ""
                && outG[0].RecordRows != null
                && outG[0].RecordRows.Count == 2
                && outG[0].RecordRows[0].Quantity == 2m && outG[0].RecordRows[0].Note == ""
                && outG[0].RecordRows[1].Quantity == -1m && outG[0].RecordRows[1].Note == ReturnItemRules.ReturnNote
                && SumRecordQty(outG[0]) == outG[0].Quantity;

            // Bù về 0: chưa gửi 1, trả 1 -> không có dòng gửi
            var billZero = new List<KitchenRawLine>
            {
                KrRaw("Trà đào", 1m, ""),
                KrRaw("Trà đào", -1m, ReturnItemRules.ReturnNote)
            };
            List<KitchenPendingItem> outZero = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billZero, null, false), null, false);

            // Thứ tự bù dòng dương chưa gửi: ghi chú rỗng trước, rồi dòng sau cùng
            var billOrder = new List<KitchenRawLine>
            {
                KrRaw("Trà đào", 1m, "ít đá"),
                KrRaw("Trà đào", 1m, ""),
                KrRaw("Trà đào", 1m, "nhiều đá"),
                KrRaw("Trà đào", -2m, ReturnItemRules.ReturnNote)
            };
            List<KitchenPendingItem> outOrder = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billOrder, null, false), null, false);
            bool orderOk = outOrder.Count == 1
                && outOrder[0].Quantity == 1m
                && outOrder[0].Note == "ít đá"
                && outOrder[0].RecordRows == null;

            // Dòng âm thường (đổi ghi chú) KHÔNG bù vào dòng dương chưa gửi
            var t1 = new DateTime(2026, 12, 25, 10, 0, 0);
            var printedNote = new List<KitchenRawLine> { KrRaw("Phở", 1m, "ít hành", "0", "U1", 50000m, t1, 1) };
            var billNote = new List<KitchenRawLine> { KrRaw("Phở", 1m, "nhiều hành", "0", "U1", 50000m, t1, 1) };
            List<KitchenPendingItem> outNote = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billNote, printedNote, false), printedNote, false);
            bool normalNegNoOffset = outNote.Count == 2
                && outNote.Exists(x => x.Quantity == 1m && x.Note == "nhiều hành")
                && outNote.Exists(x => x.Quantity == -1m && x.Note == "ít hành");

            Check("Trả món báo bếp [Luật thuần A1/N4]: Ca G ra +1 với RecordRows (+2, -1 Trả đồ), bù về 0 ra rỗng, ưu tiên rỗng rồi sau cùng, dòng âm thường không bù dương",
                caGOk && outZero.Count == 0 && orderOk && normalNegNoOffset,
                SingleLine("caG=" + caGOk + ", zero=" + outZero.Count + ", ord=" + orderOk + ", norm=" + normalNegNoOffset));
        }

        private static void KitchenReturnRules_TestSentNotePriorityAndSplit()
        {
            var t1 = new DateTime(2026, 12, 25, 10, 0, 0);
            var t2 = new DateTime(2026, 12, 25, 10, 5, 0);
            var printed = new List<KitchenRawLine>
            {
                KrRaw("Trà", 1m, "ít đá", "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", 1m, "", "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", 1m, "nhiều đá", "1", "U1", 30000m, t2, 2)
            };

            // Trả 2: phải tách thành 2 dòng hủy: "" (rỗng trước) rồi "nhiều đá" (gửi sau cùng), KHÔNG có "Trả đồ"
            var bill = new List<KitchenRawLine>(printed);
            bill.Add(KrRaw("Trà", -2m, ReturnItemRules.ReturnNote, "1", "U1", 30000m));
            List<KitchenPendingItem> outSplit = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(bill, printed, false), printed, false);

            bool splitOk = outSplit.Count == 2
                && outSplit[0].Quantity == -1m && outSplit[0].Note == ""
                && outSplit[0].RecordRows != null && outSplit[0].RecordRows.Count == 1
                && outSplit[0].RecordRows[0].Quantity == -1m && outSplit[0].RecordRows[0].Note == ReturnItemRules.ReturnNote
                && outSplit[1].Quantity == -1m && outSplit[1].Note == "nhiều đá"
                && outSplit[1].RecordRows != null && outSplit[1].RecordRows.Count == 1
                && outSplit[1].RecordRows[0].Quantity == -1m && outSplit[1].RecordRows[0].Note == ReturnItemRules.ReturnNote;

            // Trả khi bếp không còn ghi chú nào -> giữ 1 dòng âm ghi chú rỗng, RecordRows mang "Trả đồ"
            var billNoSent = new List<KitchenRawLine> { KrRaw("Trà", -1m, ReturnItemRules.ReturnNote) };
            List<KitchenPendingItem> outFallback = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billNoSent, null, false), null, false);
            bool fallbackOk = outFallback.Count == 1
                && outFallback[0].Quantity == -1m
                && outFallback[0].Note == ""
                && outFallback[0].RecordRows != null
                && outFallback[0].RecordRows.Count == 1
                && outFallback[0].RecordRows[0].Note == ReturnItemRules.ReturnNote
                && outFallback[0].RecordRows[0].Quantity == -1m;

            Check("Trả món báo bếp [Luật thuần A2/N8]: Hủy ghi chú rỗng trước rồi gửi sau cùng, tách nhiều dòng hủy có RecordRows Trả đồ, không còn ghi chú thì giữ rỗng",
                splitOk && fallbackOk,
                SingleLine("split=" + splitOk + ", fb=" + fallbackOk));
        }

        private static void KitchenReturnRules_TestNormalNegativeOverflow()
        {
            var t1 = new DateTime(2026, 12, 25, 10, 0, 0);
            var t2 = new DateTime(2026, 12, 25, 10, 2, 0);
            // Lần 1 gửi 1 rỗng + 1 "ít đá"; lần 2 trả 1 ("Trả đồ" -> hủy ly rỗng)
            var printed = new List<KitchenRawLine>
            {
                KrRaw("Trà", 1m, "", "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", 1m, "ít đá", "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", -1m, ReturnItemRules.ReturnNote, "1", "U1", 30000m, t2, 2)
            };
            // Nay xóa dòng rỗng khỏi bill -> bill chỉ còn 1 "ít đá" và -1 "Trả đồ"
            var bill = new List<KitchenRawLine>
            {
                KrRaw("Trà", 1m, "ít đá", "1", "U1", 30000m),
                KrRaw("Trà", -1m, ReturnItemRules.ReturnNote, "1", "U1", 30000m)
            };

            List<KitchenPendingItem> outOverflow = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(bill, printed, false), printed, false);

            bool ok = outOverflow.Count == 1
                && outOverflow[0].Quantity == -1m
                && outOverflow[0].Note == "ít đá"
                && outOverflow[0].RecordRows != null
                && outOverflow[0].RecordRows.Count == 1
                && outOverflow[0].RecordRows[0].Quantity == -1m
                && outOverflow[0].RecordRows[0].Note == "";

            // Ly rỗng đã trả (bếp không còn giữ), nay đổi ghi chú dòng gốc -> không gửi gì cho bếp
            var billNoteAfterReturn = new List<KitchenRawLine>
            {
                KrRaw("Trà", 1m, "ít đá", "1", "U1", 30000m),
                KrRaw("Trà", 1m, "nhiều đá", "1", "U1", 30000m),
                KrRaw("Trà", -1m, ReturnItemRules.ReturnNote, "1", "U1", 30000m)
            };
            List<KitchenPendingItem> outNoteAfterReturn = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billNoteAfterReturn, printed, false), printed, false);
            Check("Trả món báo bếp [Luật thuần A3b]: Trả ly đã gửi rồi đổi ghi chú dòng gốc -> bếp không nhận món mới, không nhận dòng hủy",
                outNoteAfterReturn.Count == 0,
                SingleLine("count=" + outNoteAfterReturn.Count));

            Check("Trả món báo bếp [Luật thuần A3]: Trả ly không ghi chú rồi xóa dòng không ghi chú -> phần dư chuyển sang hủy ly còn lại (ít đá), RecordRows giữ ghi chú rỗng",
                ok,
                SingleLine("count=" + outOverflow.Count + ", note=" + (outOverflow.Count > 0 ? outOverflow[0].Note : "")));
        }

        private static void KitchenReturnRules_TestHistoryReconstructionGroups()
        {
            var t1 = new DateTime(2026, 12, 25, 10, 0, 0);
            var t2 = new DateTime(2026, 12, 25, 10, 1, 0);
            var t3 = new DateTime(2026, 12, 25, 10, 2, 0);

            // Nhóm 1 (Ca G đã gửi): +2 rỗng và -1 "Trả đồ" cùng (t1, LANSO=1) -> bếp còn +1 rỗng
            // Nhóm 2 (chuyển món sang, LANSO=NULL): +1 "ít đá" ở t2
            // Nhóm 3: +1 "nhiều đá" ở (t3, LANSO=2)
            var printed = new List<KitchenRawLine>
            {
                KrRaw("Trà", -1m, ReturnItemRules.ReturnNote, "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", 2m, "", "1", "U1", 30000m, t1, 1),
                KrRaw("Trà", 1m, "ít đá", "1", "U1", 30000m, t2, null),
                KrRaw("Trà", 1m, "nhiều đá", "1", "U1", 30000m, t3, 2)
            };

            // Nay trả thêm 2: phải hủy +1 rỗng trước, rồi +1 "nhiều đá" (gửi sau cùng), để lại "ít đá"
            var bill = new List<KitchenRawLine>
            {
                KrRaw("Trà", 2m, ""),
                KrRaw("Trà", 1m, "ít đá"),
                KrRaw("Trà", 1m, "nhiều đá"),
                KrRaw("Trà", -3m, ReturnItemRules.ReturnNote)
            };
            List<KitchenPendingItem> res = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(bill, printed, false), printed, false);

            bool ok = res.Count == 2
                && res[0].Quantity == -1m && res[0].Note == ""
                && res[1].Quantity == -1m && res[1].Note == "nhiều đá";

            Check("Trả món báo bếp [Luật thuần A4]: Dựng lại TINCHEBIEN theo nhóm (TIMECREATED, LANSO kể cả NULL), dòng dương trước trong nhóm rồi bù trả đồ",
                ok,
                SingleLine("count=" + res.Count + (res.Count == 2 ? (", n0=" + res[0].Note + ", n1=" + res[1].Note) : "")));
        }

        private static void KitchenReturnRules_TestMilkTeaToppingCandidates()
        {
            var t1 = new DateTime(2026, 12, 25, 10, 0, 0);
            var t2 = new DateTime(2026, 12, 25, 10, 1, 0);
            // Hai ly cùng tên, cùng giá, khác topping:
            // Ly 1: có topping Trân châu ("50% đường, + Trân châu"), gửi TRƯỚC
            // Ly 2: không topping (""), gửi SAU
            var orderLines = new List<ServiceOrderLine>
            {
                new ServiceOrderLine
                {
                    Id = "L1", ProductId = "TS-M", ProductTypeId = "0", DrinkTypeId = "1",
                    ItemName = "Trà sữa M", UnitId = "U1", Quantity = 1m, UnitPrice = 35000m,
                    Note = "50% đường, + Trân châu", ComboId = "C1"
                },
                new ServiceOrderLine
                {
                    Id = "L1-T", ProductId = "TOP-TC", ProductTypeId = "0", DrinkTypeId = "1",
                    ItemName = "Trân châu", UnitId = "U1", Quantity = 1m, UnitPrice = 0m,
                    ComboId = "C1T", ComboParentId = "C1", ComboQty = 1m
                },
                new ServiceOrderLine
                {
                    Id = "L2", ProductId = "TS-M", ProductTypeId = "0", DrinkTypeId = "1",
                    ItemName = "Trà sữa M", UnitId = "U1", Quantity = 1m, UnitPrice = 35000m,
                    Note = "", ComboId = "C2"
                },
                // Trả ly 1 (có topping Trân châu)
                new ServiceOrderLine
                {
                    Id = "R1", ProductId = "TS-M", ProductTypeId = "0", DrinkTypeId = "1",
                    ItemName = "Trà sữa M", UnitId = "U1", Quantity = -1m, UnitPrice = 35000m,
                    Note = ReturnItemRules.ReturnNote, ComboId = "CR1"
                },
                new ServiceOrderLine
                {
                    Id = "R1-T", ProductId = "TOP-TC", ProductTypeId = "0", DrinkTypeId = "1",
                    ItemName = "Trân châu", UnitId = "U1", Quantity = -1m, UnitPrice = 0m,
                    ComboId = "CR1T", ComboParentId = "CR1", ComboQty = 1m
                }
            };

            var printed = new List<KitchenRawLine>
            {
                KrRaw("Trà sữa M", 1m, "50% đường, + Trân châu", "1", "U1", 35000m, t1, 1, "TS-M"),
                KrRaw("Trà sữa M", 1m, "", "1", "U1", 35000m, t2, 2, "TS-M")
            };
            var billKitchen = new List<KitchenRawLine>
            {
                KrRaw("Trà sữa M", 1m, "50% đường, + Trân châu", "1", "U1", 35000m, null, null, "TS-M"),
                KrRaw("Trà sữa M", 1m, "", "1", "U1", 35000m, null, null, "TS-M"),
                KrRaw("Trà sữa M", -1m, ReturnItemRules.ReturnNote, "1", "U1", 35000m, null, null, "TS-M")
            };

            List<KitchenPendingItem> res1 = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billKitchen, printed, false),
                printed, false, orderLines);
            bool pickedToppedCup = res1.Count == 1
                && res1[0].Quantity == -1m
                && res1[0].Note == "50% đường, + Trân châu";

            // Sau khi R1 đã ghi vào TINCHEBIEN, trả tiếp R2 (ly không topping) -> phải tiêu thụ R1 ở lịch sử rồi hủy ""
            var printedAfterR1 = new List<KitchenRawLine>(printed);
            printedAfterR1.Add(KrRaw("Trà sữa M", -1m, ReturnItemRules.ReturnNote, "1", "U1", 35000m, t2.AddMinutes(1), 3, "TS-M"));
            orderLines.Add(new ServiceOrderLine
            {
                Id = "R2", ProductId = "TS-M", ProductTypeId = "0", DrinkTypeId = "1",
                ItemName = "Trà sữa M", UnitId = "U1", Quantity = -1m, UnitPrice = 35000m,
                Note = ReturnItemRules.ReturnNote, ComboId = "CR2"
            });
            billKitchen.Add(KrRaw("Trà sữa M", -1m, ReturnItemRules.ReturnNote, "1", "U1", 35000m, null, null, "TS-M"));
            List<KitchenPendingItem> res2 = KitchenReturnRules.Reconcile(
                KitchenPrintRules.ComputePendingItems(billKitchen, printedAfterR1, false),
                printedAfterR1, false, orderLines);
            bool pickedSecondPlain = res2.Count == 1
                && res2[0].Quantity == -1m
                && res2[0].Note == "";

            Check("Trả món báo bếp [Luật thuần A5/N9]: Ly có topping ưu tiên đúng tập ghi chú ứng viên cùng ToppingSignature và tiêu thụ lịch sử theo thứ tự",
                pickedToppedCup && pickedSecondPlain,
                SingleLine("r1=" + (res1.Count > 0 ? res1[0].Note : "none") + ", r2=" + (res2.Count > 0 ? res2[0].Note : "none")));
        }

        private static void KitchenReturnRules_TestCancelOnlyAndRecordRows()
        {
            // Đổi ghi chú (-1 cũ, +1 mới) -> tổng ròng = 0 -> CancelOnly trả rỗng
            var noteChange = new List<KitchenPendingItem>
            {
                new KitchenPendingItem { ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = "", UnitPrice = 50000m, Quantity = -1m },
                new KitchenPendingItem { ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = "ít hành", UnitPrice = 50000m, Quantity = 1m }
            };
            List<KitchenPendingItem> cancelNoteChange = KitchenReturnRules.CancelOnly(noteChange);

            // Đổi đơn giá (-1 @30k, +1 @40k) cùng (TenHang, LoaiDo, DonVi) -> ròng = 0 -> rỗng
            var priceChange = new List<KitchenPendingItem>
            {
                new KitchenPendingItem { ItemName = "Trà", DrinkTypeId = "1", UnitId = "U1", Note = "", UnitPrice = 30000m, Quantity = -1m },
                new KitchenPendingItem { ItemName = "Trà", DrinkTypeId = "1", UnitId = "U1", Note = "", UnitPrice = 40000m, Quantity = 1m }
            };
            List<KitchenPendingItem> cancelPriceChange = KitchenReturnRules.CancelOnly(priceChange);

            // Đổi ghi chú + giảm số lượng (-3 cũ, +2 mới) -> cắt còn -1 cũ kèm RecordRows cắt còn -1
            var mixed = new List<KitchenPendingItem>
            {
                new KitchenPendingItem
                {
                    ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = "", Quantity = -3m,
                    RecordRows = new List<KitchenPendingItem>
                    {
                        new KitchenPendingItem { ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = ReturnItemRules.ReturnNote, Quantity = -2m },
                        new KitchenPendingItem { ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = "", Quantity = -1m }
                    }
                },
                new KitchenPendingItem { ItemName = "Phở", DrinkTypeId = "0", UnitId = "U1", Note = "ít hành", Quantity = 2m },
                new KitchenPendingItem { ItemName = "Trà", DrinkTypeId = "1", UnitId = "U1", Note = "", Quantity = 1m }
            };
            List<KitchenPendingItem> cancelMixed = KitchenReturnRules.CancelOnly(mixed);
            bool trimOk = cancelMixed.Count == 1
                && cancelMixed[0].ItemName == "Phở"
                && cancelMixed[0].Quantity == -1m
                && cancelMixed[0].RecordRows != null
                && cancelMixed[0].RecordRows.Count == 1
                && cancelMixed[0].RecordRows[0].Quantity == -1m
                && cancelMixed[0].RecordRows[0].Note == ReturnItemRules.ReturnNote
                && SumRecordQty(cancelMixed[0]) == cancelMixed[0].Quantity;

            // ClonePendingItem giữ nguyên RecordRows
            KitchenPendingItem cloned = KitchenReturnRules.ClonePendingItem(cancelMixed[0]);
            bool cloneOk = cloned != null
                && cloned.RecordRows != null
                && cloned.RecordRows.Count == 1
                && cloned.RecordRows[0].Note == ReturnItemRules.ReturnNote
                && !ReferenceEquals(cloned.RecordRows, cancelMixed[0].RecordRows);

            Check("Trả món báo bếp [Luật thuần B/A6]: CancelOnly lọc ròng bỏ qua ghi chú và đơn giá, cắt bớt RecordRows đúng bất biến, ClonePendingItem giữ RecordRows",
                cancelNoteChange.Count == 0 && cancelPriceChange.Count == 0 && trimOk && cloneOk,
                SingleLine("nc=" + cancelNoteChange.Count + ", pc=" + cancelPriceChange.Count + ", trim=" + trimOk + ", clone=" + cloneOk));
        }
    }
}
