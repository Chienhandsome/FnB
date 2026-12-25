using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Kết nối MobiFone Invoice (REST, địa chỉ riêng của đơn vị): tạo + ký + gửi bằng SaveAndSignHoadon78.
    /// Khóa chống trùng gửi trong sdhang; MobiFone không chặn trùng nên tra theo ngày + sdhang. Spec: docs/specs/hddt-mobifone/.
    /// </summary>
    public sealed class MobifoneEInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "mobifone";
        public const string PathSave = "api/Invoice68/SaveAndSignHoadon78";
        public const string PathById = "api/Invoice68/GetById";
        public const string PathFkey = "api/Invoice68/GetHoadonFkey";
        public const string PathSend = "api/Invoice68/SendInvoiceToCQT68";
        public const string PathPdf = "api/Invoice68/inHoadon";
        public const string PathSymbols = "api/System/GetDataReferencesByRefId?refId=RF00059";
        public const string PathCerts = "api/Invoice68/GetListCertificatesFile68";

        private static readonly List<EInvoiceProviderField> BaseFields = new List<EInvoiceProviderField>
        {
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUrl, "Địa chỉ API", true, false, "https://0123456789.mobifoneinvoice.vn"),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyUser, "Tên đăng nhập", true, false, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPassword, "Mật khẩu", true, true, null),
            UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, null),
            UnsupportedEInvoiceProvider.Field(MobifoneRequest.KeyCertSerial, "Serial chứng thư", false, false, "trống = HSM MobiFone")
        };

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "MobiFone"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "URL riêng của đơn vị dạng https://<mã số thuế>.mobifoneinvoice.vn (không qua gateway)."; } }

        public IList<EInvoiceProviderField> Fields
        {
            get { return EInvoiceProviderCommon.WithTestUrl(BaseFields, MobifoneClient.TestUrl); }
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            var c = new MobifoneClient(cfg);
            EInvoiceCallResult login = c.Login();
            if (login != null)
                return Done(c, login);
            MobifoneReply r = c.Get(PathCerts, out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return Done(c, e.Kind == EInvoiceCallKind.Unknown ? EInvoiceCallResult.Fail(e.Message) : e);
            string serial = EInvoiceProviderShared.Setting(cfg, MobifoneRequest.KeyCertSerial);
            if (serial.Length > 0 && !MobifoneResponse.HasCert(r, serial))
                return Done(c, EInvoiceCallResult.Fail("Đăng nhập MobiFone được, nhưng không thấy chứng thư serial " + serial + " trên tài khoản."));
            return Done(c, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Message = "Kết nối MobiFone thành công." });
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            var c = new MobifoneClient(cfg);
            EInvoiceCallResult login;
            MobifoneReply r = c.Get(PathSymbols, out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return Done(c, e.Kind == EInvoiceCallKind.Unknown ? EInvoiceCallResult.Fail(e.Message) : e);
            List<EInvoiceSymbol> list = MobifoneResponse.Symbols(r);
            return Done(c, list.Count == 0
                ? EInvoiceCallResult.Fail("Tài khoản MobiFone chưa có dải ký hiệu máy tính tiền (ký tự thứ 4 là M).")
                : new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Symbols = list });
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            if (string.IsNullOrWhiteSpace(cfg.SymbolId))
                return EInvoiceCallResult.Fail("Chọn ký hiệu hóa đơn (bấm Lấy ký hiệu) trước.");
            var c = new MobifoneClient(cfg);
            return Done(c, Saved(c, MobifoneRequest.Issue(cfg, doc, EInvoiceProviderCommon.Words(doc.Total))));
        }

        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.ProviderInvoiceId))
                return EInvoiceCallResult.Fail("Hóa đơn bị thay thế chưa có ID MobiFone; bấm Kiểm tra lại hóa đơn đó trước.");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Nhập lý do thay thế.");
            if (string.IsNullOrWhiteSpace(cfg.SymbolId))
                return EInvoiceCallResult.Fail("Chọn ký hiệu hóa đơn (bấm Lấy ký hiệu) trước.");
            var c = new MobifoneClient(cfg);
            return Done(c, Saved(c, MobifoneRequest.Replace(cfg, original, doc, reason, EInvoiceProviderCommon.Words(doc.Total))));
        }

        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new MobifoneClient(cfg);
            string id = rec.ProviderInvoiceId;
            if (string.IsNullOrEmpty(id))
            {
                EInvoiceCallResult found = LookupWith(c, rec);
                if (found.Kind != EInvoiceCallKind.Success)
                    return Done(c, found.Kind == EInvoiceCallKind.NotFound ? EInvoiceCallResult.Fail(found.Message) : found);
                id = found.ProviderInvoiceId;
            }
            var body = new JObject { ["invs"] = new JArray(id), ["type_cmd"] = MobifoneRequest.TypeCmdCashRegister, ["mltdiep"] = MobifoneRequest.TypeCmdCashRegister };
            EInvoiceCallResult login;
            MobifoneReply r = c.Post(PathSend, body, out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return Done(c, e);
            return Done(c, ById(c, id));
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new MobifoneClient(cfg);
            return Done(c, LookupWith(c, rec));
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            if (string.IsNullOrEmpty(rec.ProviderInvoiceId))
                return EInvoiceCallResult.Fail("Chưa có ID hóa đơn MobiFone; bấm Kiểm tra lại trước.");
            var c = new MobifoneClient(cfg);
            EInvoiceCallResult login;
            MobifoneReply r = c.Get(PathPdf + "?id=" + Uri.EscapeDataString(rec.ProviderInvoiceId) + "&type=PDF&inchuyendoi=false", out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return Done(c, e);
            byte[] pdf = EasyResponse.IsPdf(r.Bytes) ? r.Bytes : EInvoiceJson.FindPdf(r.Body);
            return Done(c, pdf == null
                ? EInvoiceCallResult.Fail("MobiFone chưa trả bản PDF, thử lại sau.")
                : new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Pdf = pdf });
        }

        // ------------------------------------------------------------------ nội bộ

        /// <summary>SaveAndSignHoadon78 → ok: lưu hdon_id, đọc GetById; ok = false hoặc error → Lỗi chắc chắn.</summary>
        private static EInvoiceCallResult Saved(MobifoneClient c, JObject body)
        {
            EInvoiceCallResult login;
            MobifoneReply r = c.Post(PathSave, body, out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return e;
            string id = MobifoneResponse.SavedId(r);
            if (id == null)
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.Failed, HttpStatus = r.HttpStatus, Message = "MobiFone: " + MobifoneResponse.FailText(r) };
            EInvoiceCallResult after = ById(c, id);
            if (after.Kind == EInvoiceCallKind.Success)
                return after;
            return new EInvoiceCallResult
            {
                Kind = EInvoiceCallKind.Success,
                HttpStatus = r.HttpStatus,
                Status = EInvoiceStatus.Created,
                ProviderInvoiceId = id,
                ProviderStatus = "TT=" + (EInvoiceJson.Str(r.Body, "tthai") ?? "") + ";HD=",
                Message = "MobiFone đã ký hóa đơn; chưa tra được trạng thái, bấm Kiểm tra lại."
            };
        }

        private static EInvoiceCallResult ById(MobifoneClient c, string id)
        {
            EInvoiceCallResult login;
            MobifoneReply r = c.Get(PathById + "?id=" + Uri.EscapeDataString(id), out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return e;
            JToken inv = MobifoneResponse.Invoice(r);
            return inv == null
                ? new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = r.HttpStatus, Message = "MobiFone không có hóa đơn " + id + "." }
                : MobifoneResponse.FromInvoice(inv, r.HttpStatus);
        }

        /// <summary>Có hdon_id → GetById; chưa có (Chưa rõ) → GetHoadonFkey quanh ngày lập, lọc sdhang = khóa (§4).</summary>
        private static EInvoiceCallResult LookupWith(MobifoneClient c, EInvoiceRecord rec)
        {
            if (!string.IsNullOrEmpty(rec.ProviderInvoiceId))
                return ById(c, rec.ProviderInvoiceId);
            DateTime day = rec.CreatedAt == default(DateTime) ? ServerClock.Today : rec.CreatedAt.Date;
            var body = new JObject
            {
                ["hdon_id"] = "",
                ["tu_ngay"] = MobifoneRequest.FkeyDate(day.AddDays(-1)),
                ["den_ngay"] = MobifoneRequest.FkeyDate(day.AddDays(1))
            };
            EInvoiceCallResult login;
            MobifoneReply r = c.Post(PathFkey, body, out login);
            EInvoiceCallResult e = MobifoneResponse.Error(r, login);
            if (e != null)
                return e;
            JToken row = MobifoneResponse.FindByKey(r, rec.DedupKey);
            return row == null
                ? new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = r.HttpStatus, Message = "MobiFone không có hóa đơn theo khóa " + rec.DedupKey + "." }
                : MobifoneResponse.FromInvoice(row, r.HttpStatus);
        }

        private static EInvoiceCallResult Done(MobifoneClient c, EInvoiceCallResult r)
        {
            return EInvoiceProviderCommon.Tag(r, c.Url);
        }
    }
}
