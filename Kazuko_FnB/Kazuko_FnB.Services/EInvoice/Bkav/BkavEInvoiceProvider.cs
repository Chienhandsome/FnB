using System.Collections.Generic;
using System.Linq;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Kết nối Bkav eHoaDon (SOAP ExecCommand), ký HSM bằng lệnh 205 hoặc Bkav tự ký. Spec: docs/specs/hddt-bkav/.
    /// </summary>
    public sealed class BkavEInvoiceProvider : IEInvoiceProvider
    {
        public const string ProviderCode = "bkav";
        public const string KeyAutoSign = "autoSign";
        public const string KeyPlain = "plain";

        private static readonly List<EInvoiceProviderField> BaseFields = BuildFields();

        private static List<EInvoiceProviderField> BuildFields()
        {
            var list = new List<EInvoiceProviderField>
            {
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPartnerGuid, "PartnerGUID", true, true, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyPartnerToken, "PartnerToken", true, true, null),
                UnsupportedEInvoiceProvider.Field(UnsupportedEInvoiceProvider.KeyTaxCode, "Mã số thuế bên bán", true, false, null)
            };
            list.AddRange(EInvoiceProviderShared.ManualSymbolFields("1"));
            list.Add(UnsupportedEInvoiceProvider.Field(KeyAutoSign, "Bkav tự ký", false, false, "có / không (mặc định không)"));
            list.Add(UnsupportedEInvoiceProvider.Field(KeyPlain, "Không mã hóa", false, false, "có / không (mặc định không)"));
            return list;
        }

        public string Code { get { return ProviderCode; } }
        public string DisplayName { get { return "Bkav"; } }
        public bool Supported { get { return true; } }
        public string Guide { get { return "PartnerGUID, PartnerToken do Bkav cấp; tài khoản phải cấu hình chữ ký HSM."; } }

        public IList<EInvoiceProviderField> Fields
        {
            get { return EInvoiceProviderCommon.WithTestUrl(BaseFields, BkavClient.TestUrl); }
        }

        public EInvoiceCallResult TestConnection(EInvoiceConnection cfg)
        {
            var c = new BkavClient(cfg);
            if (!c.TokenValid)
                return EInvoiceCallResult.Fail("PartnerToken không đúng dạng Key:IV (base64).");
            string mst = EInvoiceProviderShared.Setting(cfg, UnsupportedEInvoiceProvider.KeyTaxCode);
            BkavReply r = c.Exec(BkavRequest.CmdCompany, mst);
            EInvoiceCallResult e = BkavResponse.Error(r);
            if (e != null)
                return Done(c, e.Kind == EInvoiceCallKind.Unknown ? EInvoiceCallResult.Fail(e.Message) : e);
            string tmpl = (cfg.Get(EInvoiceProviderShared.KeyTemplateCode) ?? "").Trim();
            string symText = (cfg.Get(EInvoiceProviderShared.KeySymbol) ?? "").Trim();
            if (tmpl.Length > 0 || symText.Length > 0)
            {
                EInvoiceCallResult sym = EInvoiceProviderShared.ManualSymbols(cfg);
                if (sym.Kind != EInvoiceCallKind.Success)
                    return Done(c, EInvoiceCallResult.Fail("Kết nối Bkav được, nhưng: " + sym.Message));
            }
            return Done(c, new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Message = "Kết nối Bkav thành công (MST " + mst + ")." });
        }

        public EInvoiceCallResult GetSymbols(EInvoiceConnection cfg)
        {
            string tmpl = (cfg.Get(EInvoiceProviderShared.KeyTemplateCode) ?? "").Trim();
            string symText = (cfg.Get(EInvoiceProviderShared.KeySymbol) ?? "").Trim();
            if (tmpl.Length == 0 && symText.Length == 0)
            {
                return new EInvoiceCallResult
                {
                    Kind = EInvoiceCallKind.Success,
                    Symbols = new List<EInvoiceSymbol>
                    {
                        new EInvoiceSymbol { Id = "bkav-auto", Symbol = "", TemplateCode = "" }
                    }
                };
            }
            return EInvoiceProviderShared.ManualSymbols(cfg);
        }

        public EInvoiceCallResult Issue(EInvoiceConnection cfg, EInvoiceDocument doc)
        {
            var c = new BkavClient(cfg);
            if (!c.TokenValid)
                return EInvoiceCallResult.Fail("PartnerToken không đúng dạng Key:IV (base64).");
            return Done(c, Written(cfg, c, c.Exec(BkavRequest.CmdCreate, BkavRequest.Create(cfg, doc)), doc.DedupKey));
        }

        public EInvoiceCallResult Replace(EInvoiceConnection cfg, EInvoiceRecord original, EInvoiceDocument doc, string reason)
        {
            if (original == null || string.IsNullOrEmpty(original.InvoiceNumber))
                return EInvoiceCallResult.Fail("Hóa đơn bị thay thế chưa có số.");
            if (string.IsNullOrWhiteSpace(reason))
                return EInvoiceCallResult.Fail("Nhập lý do thay thế.");
            var c = new BkavClient(cfg);
            if (!c.TokenValid)
                return EInvoiceCallResult.Fail("PartnerToken không đúng dạng Key:IV (base64).");
            BkavReply r = c.Exec(BkavRequest.CmdReplace, BkavRequest.Replace(cfg, original, doc, reason));
            return Done(c, Written(cfg, c, r, doc.DedupKey));
        }

        public EInvoiceCallResult SendPending(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new BkavClient(cfg);
            string guid = rec.ProviderInvoiceId;
            if (string.IsNullOrEmpty(guid))
            {
                EInvoiceCallResult found = LookupWith(c, rec.DedupKey);
                if (found.Kind != EInvoiceCallKind.Success)
                    return Done(c, found.Kind == EInvoiceCallKind.NotFound ? EInvoiceCallResult.Fail(found.Message) : found);
                guid = found.ProviderInvoiceId;
            }
            BkavReply sign = c.Exec(BkavRequest.CmdSignHsm, guid);
            EInvoiceCallResult e = BkavResponse.Error(sign);
            if (e != null)
                return Done(c, e.Kind == EInvoiceCallKind.Failed ? EInvoiceCallResult.Fail("Ký HSM không được: " + e.Message) : e);
            return Done(c, LookupWith(c, rec.DedupKey));
        }

        public EInvoiceCallResult Lookup(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new BkavClient(cfg);
            return Done(c, LookupWith(c, rec.DedupKey));
        }

        public EInvoiceCallResult DownloadPdf(EInvoiceConnection cfg, EInvoiceRecord rec)
        {
            var c = new BkavClient(cfg);
            BkavReply r = c.Exec(BkavRequest.CmdPdf, rec.DedupKey ?? "");
            EInvoiceCallResult e = BkavResponse.Error(r);
            if (e != null)
                return Done(c, e);
            byte[] pdf = BkavResponse.Pdf(r);
            return Done(c, pdf == null
                ? EInvoiceCallResult.Fail("Bkav chưa trả bản PDF, thử lại sau.")
                : new EInvoiceCallResult { Kind = EInvoiceCallKind.Success, HttpStatus = r.HttpStatus, Pdf = pdf });
        }

        // ------------------------------------------------------------------ nội bộ

        /// <summary>Kết quả lệnh tạo/thay thế: trùng khóa → tra; tạo được → ký 205 (nếu không tự ký) rồi tra lấy trạng thái thuế.</summary>
        private static EInvoiceCallResult Written(EInvoiceConnection cfg, BkavClient c, BkavReply r, string key)
        {
            EInvoiceCallResult e = BkavResponse.Error(r);
            if (e != null)
                return e;
            JToken item = BkavResponse.FirstResult(r);
            if (item == null)
                return EInvoiceCallResult.Unclear("Bkav không trả kết quả hóa đơn; bấm Kiểm tra lại.");
            if (BkavResponse.IsDuplicate(item))
            {
                EInvoiceCallResult found = LookupWith(c, key);
                return found.Kind == EInvoiceCallKind.NotFound
                    ? EInvoiceCallResult.Unclear("Bkav báo khóa " + key + " đã có nhưng tra không thấy.")
                    : found;
            }
            if (!BkavResponse.ItemOk(item))
                return EInvoiceCallResult.Fail("Bkav: " + (EInvoiceJson.Str(item, "MessLog") ?? "không tạo được hóa đơn."));
            EInvoiceCallResult created = BkavResponse.FromCreated(item, r.HttpStatus);
            if (!EInvoiceProviderShared.IsYes(cfg.Get(KeyAutoSign)) && !string.IsNullOrEmpty(created.ProviderInvoiceId))
            {
                BkavReply sign = c.Exec(BkavRequest.CmdSignHsm, created.ProviderInvoiceId);
                EInvoiceCallResult se = BkavResponse.Error(sign);
                if (se != null)
                {
                    created.Message = "Bkav đã tạo hóa đơn nhưng chưa ký được: " + se.Message + " Bấm Gửi tiếp.";
                    return created;
                }
            }
            EInvoiceCallResult after = LookupWith(c, key);
            if (after.Kind != EInvoiceCallKind.Success)
            {
                created.Message = "Bkav đã tạo hóa đơn; chưa tra được trạng thái, bấm Kiểm tra lại.";
                return created;
            }
            after.LookupCode = after.LookupCode ?? created.LookupCode;
            return after;
        }

        /// <summary>800 theo PartnerInvoiceStringID lấy GUID, số; rồi 850 theo GUID lấy trạng thái và mã cơ quan thuế.</summary>
        private static EInvoiceCallResult LookupWith(BkavClient c, string key)
        {
            BkavReply d = c.Exec(BkavRequest.CmdDetail, key ?? "");
            if (BkavResponse.IsNotFound(d))
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = d.HttpStatus, Message = "Bkav không có hóa đơn theo khóa " + key + "." };
            EInvoiceCallResult e = BkavResponse.Error(d);
            if (e != null)
                return e;
            EInvoiceCallResult res = BkavResponse.FromDetail(d);
            if (res == null || string.IsNullOrEmpty(res.ProviderInvoiceId))
                return new EInvoiceCallResult { Kind = EInvoiceCallKind.NotFound, HttpStatus = d.HttpStatus, Message = "Bkav không có hóa đơn theo khóa " + key + "." };
            BkavReply t = c.Exec(BkavRequest.CmdTaxStatus, res.ProviderInvoiceId);
            if (BkavResponse.Error(t) == null)
                BkavResponse.ApplyTax(res, t, BkavResponse.DetailStatus(res));
            return res;
        }

        private static EInvoiceCallResult Done(BkavClient c, EInvoiceCallResult r)
        {
            return EInvoiceProviderCommon.Tag(r, c.Url);
        }
    }
}
