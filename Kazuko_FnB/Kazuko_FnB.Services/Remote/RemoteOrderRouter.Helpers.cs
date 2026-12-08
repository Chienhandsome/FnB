using System;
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

        private static string GetClientIp(HttpListenerRequest req)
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

        private static JObject ReadJsonBody(HttpListenerRequest req)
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

        private static string SerializeApi(bool ok, object data, string message)
        {
            return JsonConvert.SerializeObject(new { ok = ok, data = data, message = message ?? "" });
        }

        private static void WriteJson(HttpListenerResponse res, int statusCode, bool ok, object data, string message)
        {
            WriteRawJson(res, statusCode, SerializeApi(ok, data, message));
        }

        private static void WriteRawJson(HttpListenerResponse res, int statusCode, string json)
        {
            WriteText(res, statusCode, "application/json; charset=utf-8", json);
        }

        private static void WriteText(HttpListenerResponse res, int statusCode, string contentType, string body)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(body ?? "");
            res.StatusCode = statusCode;
            res.ContentType = contentType;
            res.Headers["Cache-Control"] = "no-store, no-cache";
            res.ContentLength64 = bytes.Length;
            res.OutputStream.Write(bytes, 0, bytes.Length);
        }
    }
}
