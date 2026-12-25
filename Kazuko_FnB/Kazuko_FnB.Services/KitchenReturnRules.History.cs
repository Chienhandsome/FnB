using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;

namespace Kazuko_FnB.Services
{
    public static partial class KitchenReturnRules
    {
        // ------------------------------------------------------------------ Lát trả đồ theo khóa gộp (ly có topping)

        private static Dictionary<string, Queue<ReturnSlice>> BuildReturnSlices(
            IList<ServiceOrderLine> billOrderLines,
            bool includeUnitPrice)
        {
            var queues = new Dictionary<string, Queue<ReturnSlice>>(StringComparer.Ordinal);
            if (billOrderLines == null || billOrderLines.Count == 0)
                return queues;

            var candidateNotesByGroup = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            for (int i = 0; i < billOrderLines.Count; i++)
            {
                ServiceOrderLine line = billOrderLines[i];
                if (!IsEligibleOrderLine(line) || line.Quantity <= 0m)
                    continue;
                string topSig = MilkTeaLineRules.ToppingSignature(line, billOrderLines);
                string gKey = ReturnItemRules.BuildGroupKey(
                    line.ProductId, line.ProductTypeId, line.ItemName,
                    line.UnitPrice, line.DiscountRate, line.UnitId, topSig);
                HashSet<string> notes;
                if (!candidateNotesByGroup.TryGetValue(gKey, out notes))
                {
                    notes = new HashSet<string>(StringComparer.Ordinal);
                    candidateNotesByGroup[gKey] = notes;
                }
                notes.Add((line.Note ?? "").Trim());
            }

            for (int i = 0; i < billOrderLines.Count; i++)
            {
                ServiceOrderLine line = billOrderLines[i];
                if (!IsEligibleOrderLine(line) || line.Quantity >= 0m || !IsReturnNote(line.Note))
                    continue;
                if (IsExcludedKitchenProductType(line.ProductTypeId))
                    continue;

                string itemKey = BuildItemKey(line.ItemName, line.DrinkTypeId, line.UnitId, line.UnitPrice, includeUnitPrice);
                string topSig = MilkTeaLineRules.ToppingSignature(line, billOrderLines);
                string gKey = ReturnItemRules.BuildGroupKey(
                    line.ProductId, line.ProductTypeId, line.ItemName,
                    line.UnitPrice, line.DiscountRate, line.UnitId, topSig);

                HashSet<string> candidates;
                candidateNotesByGroup.TryGetValue(gKey, out candidates);

                Queue<ReturnSlice> q;
                if (!queues.TryGetValue(itemKey, out q))
                {
                    q = new Queue<ReturnSlice>();
                    queues[itemKey] = q;
                }
                q.Enqueue(new ReturnSlice
                {
                    RemainingQty = -line.Quantity,
                    CandidateNotes = candidates
                });
            }

            return queues;
        }

        private static bool IsEligibleOrderLine(ServiceOrderLine line)
        {
            return line != null
                && !line.IsMaterialExport
                && !line.IsComboChild
                && !line.IsPromoDeduction
                && !string.Equals(line.ProductTypeId, ProductRules.TypeHourlyService, StringComparison.Ordinal);
        }

        private static bool IsExcludedKitchenProductType(string productTypeId)
        {
            return string.Equals(productTypeId, ProductRules.TypeCombo, StringComparison.Ordinal)
                || string.Equals(productTypeId, ProductRules.TypeComboOpen, StringComparison.Ordinal)
                || string.Equals(productTypeId, ProductRules.TypeHourlyService, StringComparison.Ordinal);
        }

        private static List<ConsumedReturnSlice> ConsumeReturnSlices(
            Dictionary<string, Queue<ReturnSlice>> queues,
            string itemKey,
            decimal qtyNeeded)
        {
            var result = new List<ConsumedReturnSlice>();
            decimal rem = qtyNeeded;
            Queue<ReturnSlice> q;
            if (queues != null && queues.TryGetValue(itemKey, out q))
            {
                while (rem > QtyEpsilon && q.Count > 0)
                {
                    ReturnSlice head = q.Peek();
                    decimal take = Math.Min(head.RemainingQty, rem);
                    head.RemainingQty -= take;
                    rem -= take;
                    if (head.RemainingQty <= QtyEpsilon)
                        q.Dequeue();
                    if (take > QtyEpsilon)
                        result.Add(new ConsumedReturnSlice { Qty = take, CandidateNotes = head.CandidateNotes });
                }
            }
            if (rem > QtyEpsilon)
                result.Add(new ConsumedReturnSlice { Qty = rem, CandidateNotes = null });
            return result;
        }

        // ------------------------------------------------------------------ Dựng lại số đã gửi ròng từ TINCHEBIEN

        private static Dictionary<string, List<HeldLot>> ReconstructKitchenHeldState(
            IList<KitchenRawLine> printedLines,
            bool includeUnitPrice,
            Dictionary<string, Queue<ReturnSlice>> returnSlicesByK)
        {
            var heldByK = new Dictionary<string, List<HeldLot>>(StringComparer.Ordinal);
            if (printedLines == null || printedLines.Count == 0)
                return heldByK;

            var entries = new List<IndexedRawLine>(printedLines.Count);
            for (int i = 0; i < printedLines.Count; i++)
            {
                KitchenRawLine line = printedLines[i];
                if (line == null || Math.Abs(line.Quantity) <= QtyEpsilon)
                    continue;
                entries.Add(new IndexedRawLine { Line = line, OrigIndex = i });
            }
            if (entries.Count == 0)
                return heldByK;

            entries.Sort(ComparePrintedLines);

            int idx = 0;
            while (idx < entries.Count)
            {
                DateTime? grpTime = entries[idx].Line.TimeCreated;
                int? grpSeq = entries[idx].Line.PrintSeq;
                int end = idx + 1;
                while (end < entries.Count
                    && entries[end].Line.TimeCreated == grpTime
                    && entries[end].Line.PrintSeq == grpSeq)
                {
                    end++;
                }

                var groupPositiveByK = new Dictionary<string, List<HeldLot>>(StringComparer.Ordinal);
                var groupReturns = new List<KeyValuePair<string, KitchenRawLine>>();
                var groupNormalNegs = new List<KeyValuePair<string, KitchenRawLine>>();

                for (int i = idx; i < end; i++)
                {
                    KitchenRawLine r = entries[i].Line;
                    string k = BuildItemKey(r.ItemName, r.DrinkTypeId, r.UnitId, r.UnitPrice, includeUnitPrice);
                    string note = (r.Note ?? "").Trim();
                    if (r.Quantity > QtyEpsilon)
                    {
                        var lot = new HeldLot { Note = note, Qty = r.Quantity };
                        GetOrCreateList(heldByK, k).Add(lot);
                        GetOrCreateList(groupPositiveByK, k).Add(lot);
                    }
                    else if (IsReturnNote(note))
                    {
                        groupReturns.Add(new KeyValuePair<string, KitchenRawLine>(k, r));
                    }
                    else
                    {
                        groupNormalNegs.Add(new KeyValuePair<string, KitchenRawLine>(k, r));
                    }
                }

                for (int i = 0; i < groupReturns.Count; i++)
                {
                    string k = groupReturns[i].Key;
                    decimal need = -groupReturns[i].Value.Quantity;
                    List<ConsumedReturnSlice> slices = ConsumeReturnSlices(returnSlicesByK, k, need);
                    List<HeldLot> sameGroupLots;
                    groupPositiveByK.TryGetValue(k, out sameGroupLots);
                    List<HeldLot> allHeld;
                    heldByK.TryGetValue(k, out allHeld);

                    for (int s = 0; s < slices.Count; s++)
                    {
                        decimal rem = slices[s].Qty;
                        if (sameGroupLots != null && rem > QtyEpsilon)
                            DeductFromLots(sameGroupLots, slices[s].CandidateNotes, ref rem, null);
                        if (allHeld != null && rem > QtyEpsilon)
                            DeductFromLots(allHeld, slices[s].CandidateNotes, ref rem, null);
                    }
                }

                for (int i = 0; i < groupNormalNegs.Count; i++)
                {
                    string k = groupNormalNegs[i].Key;
                    string noteX = (groupNormalNegs[i].Value.Note ?? "").Trim();
                    decimal rem = -groupNormalNegs[i].Value.Quantity;
                    List<HeldLot> allHeld;
                    if (!heldByK.TryGetValue(k, out allHeld) || allHeld.Count == 0)
                        continue;

                    DeductExactNoteFromLots(allHeld, noteX, ref rem);
                    List<HeldLot> sameGroupLots;
                    if (rem > QtyEpsilon && groupPositiveByK.TryGetValue(k, out sameGroupLots))
                        DeductFromLots(sameGroupLots, null, ref rem, null);
                    if (rem > QtyEpsilon)
                        DeductFromLots(allHeld, null, ref rem, null);
                }

                idx = end;
            }

            return heldByK;
        }

        private static int ComparePrintedLines(IndexedRawLine a, IndexedRawLine b)
        {
            DateTime ta = a.Line.TimeCreated ?? DateTime.MinValue;
            DateTime tb = b.Line.TimeCreated ?? DateTime.MinValue;
            int cmp = ta.CompareTo(tb);
            if (cmp != 0)
                return cmp;
            int ha = a.Line.PrintSeq.HasValue ? 0 : 1;
            int hb = b.Line.PrintSeq.HasValue ? 0 : 1;
            cmp = ha.CompareTo(hb);
            if (cmp != 0)
                return cmp;
            cmp = (a.Line.PrintSeq ?? 0).CompareTo(b.Line.PrintSeq ?? 0);
            if (cmp != 0)
                return cmp;
            return a.OrigIndex.CompareTo(b.OrigIndex);
        }

        // ------------------------------------------------------------------ Bù trừ & chọn ghi chú ưu tiên

        private static void OffsetPendingPositives(
            List<PendingPositive> positives,
            HashSet<string> candidates,
            KitchenPendingItem retTemplate,
            ref decimal rem)
        {
            if (candidates != null && candidates.Count > 0)
            {
                OffsetPositivesPass(positives, candidates, true, retTemplate, ref rem);
                if (rem > QtyEpsilon)
                    OffsetPositivesPass(positives, candidates, false, retTemplate, ref rem);
            }
            if (rem > QtyEpsilon)
                OffsetPositivesPass(positives, null, true, retTemplate, ref rem);
            if (rem > QtyEpsilon)
                OffsetPositivesPass(positives, null, false, retTemplate, ref rem);
        }

        private static void OffsetPositivesPass(
            List<PendingPositive> positives,
            HashSet<string> candidates,
            bool emptyOnly,
            KitchenPendingItem retTemplate,
            ref decimal rem)
        {
            for (int i = positives.Count - 1; i >= 0 && rem > QtyEpsilon; i--)
            {
                PendingPositive pos = positives[i];
                if (pos.RemainingQty <= QtyEpsilon)
                    continue;
                bool isEmpty = pos.Note.Length == 0;
                if (emptyOnly != isEmpty)
                    continue;
                if (candidates != null && !candidates.Contains(pos.Note))
                    continue;
                decimal take = Math.Min(pos.RemainingQty, rem);
                pos.RemainingQty -= take;
                pos.OffsetRows.Add(CloneLeaf(retTemplate, -take, retTemplate.Note));
                rem -= take;
            }
        }

        private static decimal DeductExactNoteFromLots(List<HeldLot> lots, string noteX, ref decimal rem)
        {
            decimal matched = 0m;
            for (int i = lots.Count - 1; i >= 0 && rem > QtyEpsilon; i--)
            {
                HeldLot lot = lots[i];
                if (lot.Qty <= QtyEpsilon || !string.Equals(lot.Note, noteX, StringComparison.Ordinal))
                    continue;
                decimal take = Math.Min(lot.Qty, rem);
                lot.Qty -= take;
                rem -= take;
                matched += take;
            }
            return matched;
        }

        private static void DeductFromLots(
            List<HeldLot> lots,
            HashSet<string> candidates,
            ref decimal rem,
            Action<string, decimal> onTaken)
        {
            if (candidates != null && candidates.Count > 0)
            {
                DeductLotsPass(lots, candidates, true, ref rem, onTaken);
                if (rem > QtyEpsilon)
                    DeductLotsPass(lots, candidates, false, ref rem, onTaken);
            }
            if (rem > QtyEpsilon)
                DeductLotsPass(lots, null, true, ref rem, onTaken);
            if (rem > QtyEpsilon)
                DeductLotsPass(lots, null, false, ref rem, onTaken);
        }

        private static void DeductLotsPass(
            List<HeldLot> lots,
            HashSet<string> candidates,
            bool emptyOnly,
            ref decimal rem,
            Action<string, decimal> onTaken)
        {
            for (int i = lots.Count - 1; i >= 0 && rem > QtyEpsilon; i--)
            {
                HeldLot lot = lots[i];
                if (lot.Qty <= QtyEpsilon)
                    continue;
                bool isEmpty = lot.Note.Length == 0;
                if (emptyOnly != isEmpty)
                    continue;
                if (candidates != null && !candidates.Contains(lot.Note))
                    continue;
                decimal take = Math.Min(lot.Qty, rem);
                lot.Qty -= take;
                rem -= take;
                if (onTaken != null)
                    onTaken(lot.Note, take);
            }
        }

        private static void AddCancelOutput(
            List<KitchenPendingItem> cancelsOut,
            KitchenPendingItem template,
            string targetNote,
            decimal qtyAbs,
            KitchenPendingItem rawRecordTemplate)
        {
            if (qtyAbs <= QtyEpsilon)
                return;

            string normTarget = (targetNote ?? "").Trim();
            string rawNote = (rawRecordTemplate.Note ?? "").Trim();

            KitchenPendingItem existing = null;
            for (int i = 0; i < cancelsOut.Count; i++)
            {
                if (string.Equals((cancelsOut[i].Note ?? "").Trim(), normTarget, StringComparison.Ordinal))
                {
                    existing = cancelsOut[i];
                    break;
                }
            }

            if (existing == null)
            {
                existing = CloneLeaf(template, -qtyAbs, normTarget);
                existing.RecordRows = new List<KitchenPendingItem>
                {
                    CloneLeaf(rawRecordTemplate, -qtyAbs, rawNote)
                };
                cancelsOut.Add(existing);
                return;
            }

            existing.Quantity -= qtyAbs;
            if (existing.RecordRows == null)
                existing.RecordRows = new List<KitchenPendingItem>();

            KitchenPendingItem recMatch = null;
            for (int i = 0; i < existing.RecordRows.Count; i++)
            {
                KitchenPendingItem rr = existing.RecordRows[i];
                if (string.Equals((rr.Note ?? "").Trim(), rawNote, StringComparison.Ordinal)
                    && rr.UnitPrice == rawRecordTemplate.UnitPrice)
                {
                    recMatch = rr;
                    break;
                }
            }
            if (recMatch != null)
                recMatch.Quantity -= qtyAbs;
            else
                existing.RecordRows.Add(CloneLeaf(rawRecordTemplate, -qtyAbs, rawNote));
        }

        private static List<HeldLot> GetOrCreateList(Dictionary<string, List<HeldLot>> map, string key)
        {
            List<HeldLot> list;
            if (!map.TryGetValue(key, out list))
            {
                list = new List<HeldLot>();
                map[key] = list;
            }
            return list;
        }
    }
}
