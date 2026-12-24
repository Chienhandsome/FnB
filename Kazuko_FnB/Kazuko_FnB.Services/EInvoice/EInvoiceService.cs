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

        /// <summary>Đếm số bill Cần xuất tay mà không tạo file _HDDT.FDB nếu chưa có.</summary>
        public static int CountNeedsManualIfExists(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                return 0;
            string path = EInvoiceStore.PathFor(databasePath);
            if (!File.Exists(path))
                return 0;
            return new EInvoiceAutoRepository(path).CountNeedsManualSafe();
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

        /// <summary>Kiểm dữ liệu kết nối trước khi lưu (ba lớp an toàn, hddt-appfood-kzpos §2.1).</summary>
        public string ValidateConnection(EInvoiceConnection c, UserSession actor, bool testedOk)
        {
            if (actor == null || !actor.IsAdmin)
                return "Chỉ quản trị viên được cấu hình kết nối hóa đơn điện tử.";
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c.ProviderCode);
            if (p == null)
                return "Chưa chọn nhà cung cấp.";
            if (!p.Supported)
                return EInvoiceConfigRules.PlaceholderNotice(p.DisplayName);
            if (!EInvoiceTaxCodes.IsValid(c.DefaultTaxCode))
                return "Chưa chọn thuế suất mặc định.";
            // Lớp 1: lưu thông tin không cần kiểm tra kết nối, chỉ bắt buộc đủ ô xác thực bắt buộc.
            foreach (EInvoiceProviderField f in p.Fields)
            {
                if (!EInvoiceConfigRules.IsCredentialField(f.Key))
                    continue;
                if (f.Required && string.IsNullOrWhiteSpace(c.Get(f.Key)))
                    return "Chưa nhập " + f.Label + ".";
            }
            // Lớp 3: Bật phát hành chỉ được bật khi đã kiểm tra kết nối thành công cho đúng thông tin này và đã có dải ký hiệu.
            if (c.IsActive)
            {
                if (!testedOk)
                    return "Bấm Kiểm tra kết nối thành công cho thông tin đang lưu trước khi Bật phát hành.";
                if (EInvoiceConfigRules.RequiresSymbol(p) && !EInvoiceConfigRules.HasSymbolSelected(c, p))
                    return "Chưa chọn dải ký hiệu.";
                if (c.Mode == EInvoiceIssueMode.Auto)
                {
                    string autoErr = EInvoiceAutoRules.CheckAutoAllowed(true, p);
                    if (autoErr != null)
                        return autoErr;
                }
            }
            return null;
        }

        /// <summary>
        /// Lưu kết nối (chỉ admin, nghiep-vu §7, hddt-appfood-kzpos §2.1).
        /// Lưu được khi chưa kiểm tra kết nối (tắt phát hành). Đổi thông tin kết nối sau khi đã bật phát hành
        /// mà chưa kiểm tra lại thành công thì tự tắt phát hành (DANGDUNG = 0) và ghi nhật ký "Tắt do đổi thông tin".
        /// Trả thông báo lỗi hoặc null.
        /// </summary>
        public string SaveConnection(EInvoiceConnection c, UserSession actor, bool testedOk)
        {
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(c == null ? null : c.ProviderCode);
            string storeId = c == null ? "" : (c.StoreId ?? "");
            EInvoiceConnection existing = LoadConnections()
                .FirstOrDefault(x => string.Equals(x.StoreId ?? "", storeId, StringComparison.OrdinalIgnoreCase));

            bool credentialsChanged = EInvoiceConfigRules.HasCredentialsChanged(existing, c);
            string currentHash = p != null ? EInvoiceConfigRules.ComputeCredentialsHash(c, p) : "";

            if (!credentialsChanged && existing != null && string.IsNullOrEmpty(c.TestedHash) && !string.IsNullOrEmpty(existing.TestedHash))
            {
                c.LastTestAt = existing.LastTestAt;
                c.LastTestOk = existing.LastTestOk;
                c.LastTestMessage = existing.LastTestMessage;
                c.TestedHash = existing.TestedHash;
            }

            // Băm kiểm tra có khớp thông tin hiện tại không.
            bool testMatchesCurrent = testedOk
                && ((c.LastTestOk == true && string.Equals(c.TestedHash, currentHash, StringComparison.Ordinal))
                    || (!credentialsChanged && existing != null && existing.IsActive && existing.LastTestOk == null && string.IsNullOrEmpty(existing.TestedHash)));

            bool autoDisabledByChange = false;
            if (existing != null && existing.IsActive && credentialsChanged && !testMatchesCurrent)
            {
                c.IsActive = false;
                c.Mode = EInvoiceIssueMode.Manual;
                autoDisabledByChange = true;
            }

            if (credentialsChanged && !string.Equals(c.TestedHash, currentHash, StringComparison.Ordinal))
            {
                c.LastTestAt = null;
                c.LastTestOk = null;
                c.LastTestMessage = null;
                c.TestedHash = null;
            }

            string err = ValidateConnection(c, actor, testMatchesCurrent);
            if (err != null)
                return err;

            bool modeChanged;
            string modeErr = EInvoiceAutoRules.ApplyModeRules(existing, c, p, DbHelper.Now(), out modeChanged);
            if (modeErr != null)
                return modeErr;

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
            if (autoDisabledByChange)
            {
                string storeLabel = string.IsNullOrEmpty(storeId) ? "(dùng chung)" : storeId;
                Log(null, "Tắt phát hành", new EInvoiceCallResult
                {
                    Kind = EInvoiceCallKind.Success,
                    Message = EInvoiceConfigRules.AutoDisableLogReason + " (" + actor.UserName + ", cửa hàng " + storeLabel + ")"
                });
            }
            if (modeChanged)
            {
                string storeLabel = string.IsNullOrEmpty(storeId) ? "(dùng chung)" : storeId;
                string modeText = c.Mode == EInvoiceIssueMode.Auto ? "Tự động" : "Thủ công";
                Log(null, "Đổi chế độ", new EInvoiceCallResult
                {
                    Kind = EInvoiceCallKind.Success,
                    Message = actor.UserName + ": cửa hàng " + storeLabel + " chuyển sang " + modeText
                });
            }
            EInvoiceAutoSignal.ConfigChanged();
            return null;
        }

        /// <summary>Ghi nhận kết quả kiểm tra kết nối vào dòng HDDT_KETNOI đã lưu nếu trùng đúng băm thông tin.</summary>
        public void RecordTestResult(string storeId, string testedHash, bool ok, string message)
        {
            if (string.IsNullOrEmpty(testedHash))
                return;
            string sid = storeId ?? "";
            EInvoiceConnection existing = LoadConnections()
                .FirstOrDefault(x => string.Equals(x.StoreId ?? "", sid, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
                return;
            IEInvoiceProvider p = EInvoiceProviderRegistry.Find(existing.ProviderCode);
            if (!string.Equals(EInvoiceConfigRules.ComputeCredentialsHash(existing, p), testedHash, StringComparison.Ordinal))
                return;
            _repo.UpdateConnectionTest(sid, DbHelper.Now(), ok, message ?? "", testedHash);
        }

        public List<EInvoiceLogEntry> GetConnectionLogs()
        {
            return _repo.LoadConnectionLogs();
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
            Dictionary<string, EInvoiceAutoItem> autoMap =
                new EInvoiceAutoRepository(_repo.FilePath).LoadByBillIds(rows.Select(r => r.Bill.Id).ToList());
            foreach (EInvoiceListRow row in rows)
            {
                EInvoiceAutoItem autoItem;
                if (autoMap.TryGetValue(row.Bill.Id, out autoItem))
                    row.AutoItem = autoItem;
            }
            return rows.OrderByDescending(r => r.Bill.Ngay).ThenByDescending(r => r.Bill.BillNumber).ToList();
        }

        /// <summary>Đưa dòng Cần xuất tay về Chờ và đặt lại số lần thử = 0 (hddt-tu-dong §7).</summary>
        public void RetryAuto(string billId, UserSession actor)
        {
            if (string.IsNullOrEmpty(billId))
                throw new EInvoiceException("Thiếu mã bill.");
            var autoRepo = new EInvoiceAutoRepository(_repo.FilePath);
            EInvoiceAutoItem item = autoRepo.GetByBillId(billId);
            if (item == null || item.State != EInvoiceAutoState.NeedsManual)
                throw new EInvoiceException("Chỉ thử tự động lại được dòng đang ở trạng thái Cần xuất tay.");

            EInvoiceRecord holding = _repo.GetHoldingRecord(billId);
            EInvoiceRecord latest = holding ?? (string.IsNullOrEmpty(item.RecordId) ? null : _repo.GetRecord(item.RecordId));
            if (latest != null && latest.Status == EInvoiceStatus.Unknown)
                throw new EInvoiceException("Hóa đơn đang ở trạng thái Chưa rõ. Bấm Kiểm tra lại trước khi thử tự động lại.");
            if (!EInvoiceAutoRules.CanRetryAuto(item, latest))
                throw new EInvoiceException("Không thử tự động lại được dòng ở trạng thái hiện tại.");

            DateTime now = DbHelper.Now();
            item.State = EInvoiceAutoState.Waiting;
            item.Attempts = 0;
            item.NextRetryAt = now;
            item.Reason = null;
            item.LastStep = null;
            item.RecordId = holding != null && holding.Status == EInvoiceStatus.Created ? holding.Id : null;
            item.ModifiedAt = now;
            autoRepo.Update(item);
            EInvoiceAutoSignal.Wake();
        }

        public DateTime? GetOldestNeedsManualDate()
        {
            return new EInvoiceAutoRepository(_repo.FilePath).GetOldestNeedsManualCreatedAt();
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
                return EInvoiceCallResult.Unclear("Lỗi khi gọi nhà cung cấp: " + UserError.Text(ex));
            }
        }

        private void Log(string recordId, string operation, EInvoiceCallResult r, UserSession actor = null)
        {
            try
            {
                string op = operation ?? "";
                string msg = r == null ? "" : (r.Message ?? "");
                if (EInvoiceAutoRules.IsAutoActor(actor))
                {
                    if (!op.EndsWith(EInvoiceAutoRules.AutoActorSuffix, StringComparison.Ordinal))
                        op += EInvoiceAutoRules.AutoActorSuffix;
                    msg = string.IsNullOrEmpty(msg) ? actor.UserName : "[" + actor.UserName + "] " + msg;
                }
                _repo.AddLog(new EInvoiceLogEntry
                {
                    RecordId = recordId,
                    Operation = op,
                    HttpStatus = r == null ? 0 : r.HttpStatus,
                    Result = r == null ? "" : r.Kind.ToString(),
                    Message = msg
                });
            }
            catch (DataAccessException)
            {
                // Không ghi được nhật ký thì vẫn giữ kết quả nghiệp vụ.
            }
        }
    }
}
