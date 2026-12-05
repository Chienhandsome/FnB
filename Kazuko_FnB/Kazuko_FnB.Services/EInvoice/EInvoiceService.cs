using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ hóa đơn điện tử phần chung (docs/specs/hoa-don-dien-tu): cấu hình kết nối, danh sách,
    /// xuất có chống trùng, kiểm tra lại, gửi tiếp, tải PDF. Tạo file HĐĐT khi khởi tạo.
    /// </summary>
    public sealed partial class EInvoiceService
    {
        private static readonly HashSet<string> Recovered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly string _databasePath;
        private readonly EInvoiceRepository _repo;
        private readonly EInvoiceBillRepository _bills;

        public EInvoiceService(string databasePath)
        {
            _databasePath = databasePath;
            _repo = new EInvoiceRepository(EInvoiceStore.EnsureCreated(databasePath));
            _bills = new EInvoiceBillRepository(databasePath);
            lock (Recovered)
            {
                // Dòng Đang gửi còn sót từ lần chạy trước (app tắt giữa chừng) → Chưa rõ. Mỗi file một lần mỗi phiên chạy app.
                if (Recovered.Add(_repo.FilePath))
                    _repo.MarkSendingAsUnknown();
            }
        }

        public string EInvoiceFilePath
        {
            get { return _repo.FilePath; }
        }

        /// <summary>
        /// Dòng HĐĐT đang giữ bill mà không tạo file HĐĐT (dùng ở Quản lý bán hàng); null nếu chưa có file hoặc chưa xuất.
        /// </summary>
        public static EInvoiceRecord FindHoldingRecord(string databasePath, string billId)
        {
            if (string.IsNullOrEmpty(databasePath) || string.IsNullOrEmpty(billId))
                return null;
            string path = EInvoiceStore.PathFor(databasePath);
            if (!File.Exists(path))
                return null;
            return new EInvoiceRepository(path).GetHoldingRecord(billId);
        }

        // ------------------------------------------------------------------ Kết nối

        public List<EInvoiceConnection> LoadConnections()
        {
            var list = new List<EInvoiceConnection>();
            foreach (EInvoiceConnectionRow row in _repo.LoadConnections())
            {
                string plain = EInvoiceSecretProtector.Unprotect(row.ProtectedSecrets);
                foreach (KeyValuePair<string, string> kv in EInvoiceSettingsCodec.Decode(plain))
                    row.Connection.Settings[kv.Key] = kv.Value;
                list.Add(row.Connection);
            }
            return list;
        }

        /// <summary>Kết nối đang dùng cho cửa hàng; không có thì dùng dòng chung (cửa hàng rỗng). Null nếu chưa cấu hình.</summary>
        public EInvoiceConnection GetActiveConnection(string storeId)
        {
            List<EInvoiceConnection> all = LoadConnections();
            EInvoiceConnection c = all.FirstOrDefault(x => x.IsActive && string.Equals(x.StoreId, storeId ?? "", StringComparison.OrdinalIgnoreCase));
            return c ?? all.FirstOrDefault(x => x.IsActive && string.IsNullOrEmpty(x.StoreId));
        }

        /// <summary>
        /// Lưu kết nối (chỉ admin, nghiep-vu §7). Đang dùng thì bắt buộc: nhà cung cấp đã hỗ trợ, đủ ô bắt buộc,
        /// đã kiểm tra kết nối thành công sau lần sửa cuối, đã chọn dải ký hiệu. Trả thông báo lỗi hoặc null.
        /// </summary>
        public string SaveConnection(EInvoiceConnection c, UserSession actor, bool testedOk)
        {
            if (actor == null || !actor.IsAdmin)
                return "Chỉ quản trị viên được cấu hình kết nối hóa đơn điện tử.";
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c.ProviderCode);
            if (p == null)
                return "Chưa chọn nhà cung cấp.";
            if (!EInvoiceTaxCodes.IsValid(c.DefaultTaxCode))
                return "Chưa chọn thuế suất mặc định.";
            if (c.IsActive)
            {
                if (!p.Supported)
                    return p.DisplayName + " chưa được hỗ trợ, chưa đặt Đang dùng được.";
                foreach (EInvoiceProviderField f in p.Fields)
                {
                    if (f.Required && string.IsNullOrWhiteSpace(c.Get(f.Key)))
                        return "Chưa nhập " + f.Label + ".";
                }
                if (!testedOk)
                    return "Bấm Kiểm tra kết nối thành công trước khi lưu ở trạng thái Đang dùng.";
                if (string.IsNullOrEmpty(c.SymbolId))
                    return "Chưa chọn dải ký hiệu.";
            }

            var pub = new Dictionary<string, string>(StringComparer.Ordinal);
            var secret = new Dictionary<string, string>(StringComparer.Ordinal);
            HashSet<string> secretKeys = new HashSet<string>(p.Fields.Where(f => f.Secret).Select(f => f.Key), StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> kv in c.Settings)
            {
                if (string.IsNullOrEmpty(kv.Value))
                    continue;
                if (secretKeys.Contains(kv.Key))
                    secret[kv.Key] = kv.Value;
                else
                    pub[kv.Key] = kv.Value;
            }
            c.ModifiedBy = actor.UserName;
            _repo.SaveConnection(c, EInvoiceSettingsCodec.Encode(pub), EInvoiceSecretProtector.Protect(EInvoiceSettingsCodec.Encode(secret)));
            return null;
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection c)
        {
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c.ProviderCode);
            if (p == null)
                return EInvoiceCallResult.Fail("Chưa chọn nhà cung cấp.");
            EInvoiceCallResult r = Call(() => p.TestConnection(c));
            Log(null, "Kiểm tra kết nối", r);
            return r;
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection c)
        {
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c.ProviderCode);
            if (p == null)
                return EInvoiceCallResult.Fail("Chưa chọn nhà cung cấp.");
            EInvoiceCallResult r = Call(() => p.GetSymbols(c));
            Log(null, "Lấy dải ký hiệu", r);
            return r;
        }

        // ------------------------------------------------------------------ Danh sách

        /// <summary>
        /// Bill đã thanh toán trong kỳ (kể cả chưa xuất) kèm dòng HĐĐT mới nhất; thêm bill đã hủy/đổi mà có HĐĐT (giao-dien §3).
        /// storeId rỗng = mọi cửa hàng.
        /// </summary>
        public List<EInvoiceListRow> ListRows(DateTime from, DateTime to, string storeId)
        {
            List<EInvoiceBillSummary> bills = _bills.ListPaidBills(from, to, storeId);
            var latest = new Dictionary<string, EInvoiceRecord>(StringComparer.Ordinal);
            foreach (IGrouping<string, EInvoiceRecord> g in _repo.GetRecordsInRange(from, to).GroupBy(r => r.BillId))
                latest[g.Key] = PickShown(g.ToList());

            var rows = new List<EInvoiceListRow>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (EInvoiceBillSummary b in bills)
            {
                EInvoiceRecord rec;
                latest.TryGetValue(b.Id, out rec);
                rows.Add(new EInvoiceListRow { Bill = b, Record = rec, BillChanged = IsChanged(b, rec), ReplacesText = ReplacesText(rec) });
                seen.Add(b.Id);
            }

            List<string> missing = latest.Keys.Where(id => !seen.Contains(id)).ToList();
            Dictionary<string, EInvoiceBillSummary> others = _bills.LoadSummaries(missing);
            foreach (string id in missing)
            {
                EInvoiceRecord rec = latest[id];
                if (!string.IsNullOrEmpty(storeId) && !string.Equals(rec.StoreId, storeId, StringComparison.OrdinalIgnoreCase))
                    continue;
                EInvoiceBillSummary b;
                bool gone = !others.TryGetValue(id, out b);
                if (gone)
                {
                    b = new EInvoiceBillSummary
                    {
                        Id = id,
                        BillNumber = rec.BillNumber,
                        Ngay = rec.BillDate,
                        StoreId = rec.StoreId,
                        TableName = "",
                        TongCong = 0m
                    };
                }
                rows.Add(new EInvoiceListRow
                {
                    Bill = b,
                    Record = rec,
                    BillChanged = rec.HoldsBill && (gone || IsChanged(b, rec)),
                    ReplacesText = ReplacesText(rec)
                });
            }
            return rows.OrderByDescending(r => r.Bill.Ngay).ThenByDescending(r => r.Bill.BillNumber).ToList();
        }

        public List<EInvoiceLogEntry> GetLogs(string recordId)
        {
            return _repo.LoadLogs(recordId);
        }

        private string ReplacesText(EInvoiceRecord rec)
        {
            if (rec == null || !rec.IsReplacement)
                return "";
            EInvoiceRecord o = _repo.GetRecord(rec.ReplacesId);
            return o == null ? "Thay thế" : "Thay thế cho " + (o.Symbol ?? "") + " số " + (o.InvoiceNumber ?? "");
        }

        private static bool IsChanged(EInvoiceBillSummary b, EInvoiceRecord rec)
        {
            return rec != null && rec.HoldsBill && rec.Status != EInvoiceStatus.Sending
                && b.TongCong != rec.Total;
        }

        /// <summary>
        /// Dòng hiện trên lưới cho một bill (list mới nhất trước): dòng thay thế đang chạy chưa xong (để Kiểm tra lại/Gửi tiếp),
        /// rồi dòng giữ bill, rồi dòng mới nhất (sửa đổi 1).
        /// </summary>
        private static EInvoiceRecord PickShown(List<EInvoiceRecord> records)
        {
            return records.FirstOrDefault(r => r.ReplacementPending)
                ?? records.FirstOrDefault(r => r.HoldsBill)
                ?? records[0];
        }

        // ------------------------------------------------------------------ Gọi và ghi nhật ký

        /// <summary>Gọi nhà cung cấp; lỗi ngoài dự kiến coi là Không rõ (không biết đã tạo hay chưa).</summary>
        private static EInvoiceCallResult Call(Func<EInvoiceCallResult> work)
        {
            try
            {
                return work() ?? EInvoiceCallResult.Unclear("Nhà cung cấp không trả kết quả.");
            }
            catch (Exception ex)
            {
                return EInvoiceCallResult.Unclear("Lỗi khi gọi nhà cung cấp: " + ex.Message);
            }
        }

        private void Log(string recordId, string operation, EInvoiceCallResult r)
        {
            try
            {
                _repo.AddLog(new EInvoiceLogEntry
                {
                    RecordId = recordId,
                    Operation = operation,
                    HttpStatus = r == null ? 0 : r.HttpStatus,
                    Result = r == null ? "" : r.Kind.ToString(),
                    Message = r == null ? "" : r.Message
                });
            }
            catch (DataAccessException)
            {
                // Không ghi được nhật ký thì vẫn giữ kết quả nghiệp vụ.
            }
        }
    }
}
