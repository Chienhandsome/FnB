using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using Kazuko_FnB.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>Hàm phụ trợ đọc/ghi HTTP, cookie, JSON và kiểm quyền cho <see cref="RemoteOrderRouter"/>.</summary>
    internal sealed partial class RemoteOrderRouter
    {
        private static bool HasServiceOrderPermission(UserSession session)
        {
            if (session == null)
                return false;
            if (session.IsAdmin)
                return true;
            if (TableService.HasFunction(session, ServiceOrderConstants.FunctionId))
                return true;
            return session.Permissions != null
                && session.Permissions.ModeByName(ServiceOrderConstants.FunctionName) != RoleModes.Locked;
        }

        private static string MapStatusCode(TableStatus status)
        {
            switch (status)
            {
                case TableStatus.InUse: return "in_use";
                case TableStatus.TempPrinted: return "temp_printed";
                case TableStatus.Reserved: return "reserved";
                case TableStatus.Cleaning:
                case TableStatus.NeedCleaning: return "cleaning";
                case TableStatus.UnderRepair: return "repair";
                default: return "empty";
            }
        }

        private static string FormatLockoutMessage(int remainingSeconds)
        {
            int mins = Math.Max(1, (int)Math.Ceiling(remainingSeconds / 60.0));
            return string.Format("Bạn đã nhập sai mật khẩu quá {0} lần. Vui lòng thử lại sau {1} phút.",
                RemoteIpLockout.MaxFailedAttempts, mins);
        }

        internal static string GetClientIp(HttpListenerRequest req)
        {
            if (req.RemoteEndPoint == null || req.RemoteEndPoint.Address == null)
                return "";
            IPAddress addr = req.RemoteEndPoint.Address;
            if (addr.IsIPv4MappedToIPv6)
                addr = addr.MapToIPv4();
            return addr.ToString();
        }

        private static string ReadSessionCookie(HttpListenerRequest req)
        {
            Cookie c = req.Cookies[SessionCookieName];
            return c != null ? (c.Value ?? "") : "";
        }

        private static void SetSessionCookie(HttpListenerResponse res, string token, bool clear)
        {
            string header = clear
                ? SessionCookieName + "=; Path=/; Max-Age=0; HttpOnly; SameSite=Lax"
                : SessionCookieName + "=" + token + "; Path=/; HttpOnly; SameSite=Lax";
            res.Headers.Add("Set-Cookie", header);
        }

        internal static JObject ReadJsonBody(HttpListenerRequest req)
        {
            if (!req.HasEntityBody)
                return null;
            try
            {
                using (var reader = new StreamReader(req.InputStream, Encoding.UTF8))
                {
                    string raw = reader.ReadToEnd();
                    if (string.IsNullOrWhiteSpace(raw) || raw.Length > 65536)
                        return null;
                    return JObject.Parse(raw);
                }
            }
            catch
            {
                return null;
            }
        }

        internal const string LicenseBlockedText = "Phần mềm ở quầy đang tạm khóa. Vui lòng báo quản lý.";

        private static void HandleLicenseBlocked(string path, HttpListenerResponse res)
        {
            if (path.IndexOf("/api/", StringComparison.Ordinal) >= 0)
                WriteJson(res, 503, false, null, LicenseBlockedText);
            else
                WriteText(res, 503, "text/html; charset=utf-8",
                    "<!doctype html><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">" +
                    "<meta http-equiv=\"refresh\" content=\"15\"><title>" + WebUtility.HtmlEncode(AppBrand.Name) + "</title><p>" + LicenseBlockedText + "</p>");
        }

        private static bool IsPathInPlan(string path)
        {
            if (KdsRouter.IsKdsPath(path))
                return FeatureGate.Has(FeaturePart.Bep);
            if (CustomerDisplayRouter.IsCustomerDisplayPath(path))
                return FeatureGate.Has(FeaturePart.ManPhu);
            return !TvRouter.IsTvPath(path) || FeatureGate.Has(FeaturePart.Tv);
        }

        /// <summary>Trang đang mở nhận notInPlan thì tự tải lại để hiện câu báo; trang báo tự hỏi lại mỗi 15 giây.</summary>
        private static void HandleNotInPlan(string path, HttpListenerResponse res)
        {
            if (path.IndexOf("/api/", StringComparison.Ordinal) >= 0)
                WriteJson(res, 403, false, new { notInPlan = true }, FeatureGate.RequireMessage);
            else
                WriteText(res, 403, "text/html; charset=utf-8",
                    "<!doctype html><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">" +
                    "<meta http-equiv=\"refresh\" content=\"15\"><title>" + AppBrand.Name + "</title><p>" + FeatureGate.RequireMessage + "</p>");
        }

        private static string SerializeApi(bool ok, object data, string message)
        {
            return JsonConvert.SerializeObject(new { ok = ok, data = data, message = message ?? "" });
        }

        private static void WriteJson(HttpListenerResponse res, int statusCode, bool ok, object data, string message)
        {
            WriteRawJson(res, statusCode, SerializeApi(ok, data, message));
        }

        internal static void WriteRawJson(HttpListenerResponse res, int statusCode, string json)
        {
            WriteText(res, statusCode, "application/json; charset=utf-8", json);
        }

        internal static void WriteText(HttpListenerResponse res, int statusCode, string contentType, string body)
        {
            WriteText(res, statusCode, contentType, body, "no-store, no-cache");
        }

        internal static void WriteText(HttpListenerResponse res, int statusCode, string contentType, string body, string cacheControl)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body ?? "");
            WriteBytes(res, statusCode, contentType, bytes, cacheControl);
        }

        internal static void WriteBytes(HttpListenerResponse res, int statusCode, string contentType, byte[] bytes, string cacheControl)
        {
            byte[] data = bytes ?? new byte[0];
            res.StatusCode = statusCode;
            res.ContentType = contentType;
            res.Headers["Cache-Control"] = string.IsNullOrEmpty(cacheControl) ? "no-store, no-cache" : cacheControl;
            res.ContentLength64 = data.Length;
            if (data.Length > 0)
                res.OutputStream.Write(data, 0, data.Length);
        }

        private sealed class ApiResponse
        {
            public int StatusCode;
            public bool Ok;
            public object Data;
            public string Message;

            public static ApiResponse Success(object data = null, string message = "")
            {
                return new ApiResponse { StatusCode = 200, Ok = true, Data = data, Message = message ?? "" };
            }

            public static ApiResponse Fail(string message, int statusCode = 200, object data = null)
            {
                return new ApiResponse { StatusCode = statusCode, Ok = false, Data = data, Message = message ?? "" };
            }
        }

        /// <summary>
        /// Tuần tự hóa mọi lệnh GHI qua một khóa chung (tránh tranh chấp Firebird Embedded — rủi ro R1)
        /// và lưu kết quả vào bộ nhớ chống gửi trùng X-Req-Id cả khi thất bại nghiệp vụ.
        /// </summary>
        private void ExecuteIdempotentWrite(
            RemoteSession session,
            string reqId,
            HttpListenerResponse res,
            Func<ApiResponse> action)
        {
            int statusCode;
            string json;
            lock (_writeLock)
            {
                RemoteIdempotencyEntry cached;
                if (!string.IsNullOrEmpty(reqId) && _sessions.TryGetIdempotent(session, reqId, out cached))
                {
                    statusCode = cached.StatusCode;
                    json = cached.JsonBody;
                }
                else
                {
                    ApiResponse r = action() ?? ApiResponse.Fail("Lỗi xử lý yêu cầu.");
                    statusCode = r.StatusCode;
                    json = SerializeApi(r.Ok, r.Data, r.Message);
                    if (!string.IsNullOrEmpty(reqId))
                        _sessions.StoreIdempotent(session, reqId, statusCode, json);
                }
            }
            WriteRawJson(res, statusCode, json);
        }

        private static TableService CreateTableService(RemoteSession session, string clientIp)
        {
            var svc = new TableService(session.User);
            svc.ActivityDevice = FormatRemoteDevice(clientIp);
            svc.HolderMachine = HolderMachineOf(session);
            return svc;
        }

        /// <summary>Điện thoại là một "máy" riêng khi giữ bàn, theo địa chỉ lúc đăng nhập để cả phiên dùng một tên.</summary>
        internal static string HolderMachineOf(RemoteSession session)
        {
            return TableHolder.PhoneMachine(FormatRemoteDevice(session.ClientIp));
        }

        private static string FormatRemoteDevice(string clientIp)
        {
            string ip = (clientIp ?? "").Trim();
            return ip.Length > 0 ? ("Từ xa: " + ip) : "Từ xa";
        }

        private void NotifyTableChanged(string tableId)
        {
            if (_onTableChanged != null && !string.IsNullOrEmpty(tableId))
            {
                try { _onTableChanged(tableId); }
                catch { }
            }
        }

        internal static string ReadStr(JObject body, string key)
        {
            if (body == null)
                return "";
            JToken tok = body[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return "";
            return (tok.ToString() ?? "").Trim();
        }

        private static string ReadNullableRawStr(JObject body, string key)
        {
            if (body == null)
                return null;
            JToken tok = body[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return null;
            return tok.Type == JTokenType.String ? (string)tok : tok.ToString();
        }

        private static decimal ReadDec(JObject body, string key, decimal defaultValue)
        {
            decimal? v = ReadNullableDec(body, key);
            return v.HasValue ? v.Value : defaultValue;
        }

        private static decimal? ReadNullableDec(JObject body, string key)
        {
            if (body == null)
                return null;
            JToken tok = body[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return null;
            if (tok.Type == JTokenType.Integer || tok.Type == JTokenType.Float)
                return (decimal)tok;
            decimal parsed;
            if (decimal.TryParse((tok.ToString() ?? "").Trim(), System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out parsed))
                return parsed;
            return null;
        }

        private static int ReadInt(JObject body, string key, int defaultValue)
        {
            decimal? v = ReadNullableDec(body, key);
            return v.HasValue ? (int)Math.Round(v.Value, MidpointRounding.AwayFromZero) : defaultValue;
        }

        private static bool ReadBool(JObject body, string key)
        {
            if (body == null)
                return false;
            JToken tok = body[key];
            if (tok == null || tok.Type == JTokenType.Null)
                return false;
            if (tok.Type == JTokenType.Boolean)
                return (bool)tok;
            bool parsed;
            return bool.TryParse(tok.ToString(), out parsed) && parsed;
        }

        private static string MapFunctionDisplayName(string functionId)
        {
            switch (functionId ?? "")
            {
                case ServiceOrderConstants.FuncXoaGiamMon: return "Xóa giảm món";
                case ServiceOrderConstants.FuncSuaDonGia: return "Sửa đơn giá";
                case ServiceOrderConstants.FuncChuyenBan: return "Chuyển bàn";
                case ServiceOrderConstants.FuncGopBan: return "Gộp bàn";
                case ServiceOrderConstants.FuncChuyenMatHang: return "Chuyển mặt hàng";
                case ServiceOrderConstants.FuncThanhToan: return "Thanh toán";
                case ServiceOrderConstants.FuncInTamTinh: return "In tạm tính";
                default: return "thực hiện thao tác này";
            }
        }

        private static string FormatNoPermission(string functionId)
        {
            return "Tài khoản của bạn không có quyền " + MapFunctionDisplayName(functionId) + ".";
        }

        internal static string DetectImageContentType(byte[] data)
        {
            if (data == null || data.Length < 4)
                return "image/png";
            if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47)
                return "image/png";
            if (data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
                return "image/jpeg";
            if (data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x38)
                return "image/gif";
            if (data[0] == 0x42 && data[1] == 0x4D)
                return "image/bmp";
            if (data.Length >= 12 && data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46
                && data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
                return "image/webp";
            if (data[0] == 0x00 && data[1] == 0x00 && data[2] == 0x01 && data[3] == 0x00)
                return "image/x-icon";
            return "image/png";
        }

        private string SendKitchenCancelsBeforeRemotePay(
            TableService svc,
            RemoteSession session,
            PaymentDialogContext ctx,
            string clientIp)
        {
            if (svc == null || session == null || ctx == null || ctx.Bills == null || ctx.Bills.Count == 0)
                return "";

            var warnings = new List<string>();
            string device = FormatRemoteDevice(clientIp);
            for (int i = 0; i < ctx.Bills.Count; i++)
            {
                PaymentBillSlice slice = ctx.Bills[i];
                if (slice == null || string.IsNullOrEmpty(slice.BillId))
                    continue;

                try
                {
                    if (!svc.HasKitchenCancelPending(slice.BillId))
                        continue;

                    if (_kitchenCancelHandler == null)
                    {
                        AddUniqueWarning(warnings, "Máy quầy chưa sẵn sàng báo hủy cho bếp.");
                        continue;
                    }

                    RemoteKitchenResult kRes = _kitchenCancelHandler(session.User, slice.BillId, slice.TableId ?? "", device);
                    if (kRes == null)
                        AddUniqueWarning(warnings, "Máy quầy chưa sẵn sàng báo hủy cho bếp.");
                    else if (!kRes.Ok)
                        AddUniqueWarning(warnings, !string.IsNullOrWhiteSpace(kRes.Message) ? kRes.Message.Trim() : "Chưa báo hủy được cho bếp.");
                }
                catch (Exception ex)
                {
                    AddUniqueWarning(warnings, "Chưa báo hủy được cho bếp: " + UserError.Text(ex));
                }
            }

            return warnings.Count == 0 ? "" : string.Join("; ", warnings.ToArray());
        }

        private static void AddUniqueWarning(List<string> list, string msg)
        {
            if (!string.IsNullOrWhiteSpace(msg) && !list.Contains(msg))
                list.Add(msg);
        }
    }
}
