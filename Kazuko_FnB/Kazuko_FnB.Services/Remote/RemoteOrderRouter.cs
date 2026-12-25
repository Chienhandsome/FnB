using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Định tuyến và xử lý các request HTTP của server Order từ xa (đợt 1: khung + đọc).
    /// Không viết SQL; mọi thao tác DB đi qua LoginService, TableService(session), ActivityLogger(db, user, id).
    /// Không bao giờ dùng AppSession.Current cho thao tác của điện thoại.
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        public const string SessionCookieName = "kazuko_remote_sid";
        private const string FallbackThemeCss = ":root{--bg:#fff3eb;--surface:#fefcfb;--text:#2e1f14;--text-muted:#766356;--primary:#bd5205;--on-primary:#ffffff;--primary-soft:#f8e2d2;--accent:#b4962d;--border:#fbd3b6;--border-strong:#e0b494;--danger:#b02016;--danger-bg:#f7dfdd;--success:#16742c;--success-bg:#dff0e3;--info:#105fbe;--warn-bg:#fff4cc;--warn-border:#b4962d;--warn-text:#2e1f14;--overlay-bg:rgba(0,0,0,0.45);--tile-inuse-bg:#f8dec9;--tile-inuse-border:#bd5205;--tile-temp-bg:#dce9f8;--tile-temp-border:#105fbe;--tile-reserved-bg:#f6edd4;--tile-reserved-border:#b4962d;--tile-clean-bg:#dceee0;--tile-clean-border:#16742c;--tile-repair-bg:#f6d9d7;--tile-repair-border:#b02016;}";
        private static readonly TimeSpan AccountRecheckInterval = TimeSpan.FromMinutes(5);

        private readonly object _writeLock = new object();
        private readonly string _databasePath;
        private readonly string _storeName;
        private readonly Func<string> _getAccessKey;
        private readonly Func<string> _themeCssProvider;
        private readonly RemoteSessionStore _sessions;
        private readonly RemoteIpLockout _lockout;
        private readonly RemoteKitchenPrintHandler _kitchenPrintHandler;
        private readonly RemoteKitchenPrintHandler _kitchenCancelHandler;
        private readonly Action<string> _onTableChanged;
        private readonly RemoteInvoicePrintHandler _invoicePrintHandler;
        private readonly KdsRouter _kdsRouter;
        private readonly CustomerDisplayRouter _cdRouter;
        private readonly TvRouter _tvRouter;

        public RemoteOrderRouter(
            string databasePath,
            string storeName,
            Func<string> getAccessKey,
            Func<string> themeCssProvider,
            RemoteSessionStore sessions,
            RemoteIpLockout lockout,
            RemoteKitchenPrintHandler kitchenPrintHandler = null,
            Action<string> onTableChanged = null,
            RemoteInvoicePrintHandler invoicePrintHandler = null,
            KdsRouter kdsRouter = null,
            CustomerDisplayRouter cdRouter = null,
            TvRouter tvRouter = null,
            RemoteKitchenPrintHandler kitchenCancelHandler = null)
        {
            _databasePath = databasePath;
            _storeName = storeName ?? "";
            _getAccessKey = getAccessKey;
            _themeCssProvider = themeCssProvider;
            _sessions = sessions;
            _lockout = lockout;
            _kitchenPrintHandler = kitchenPrintHandler;
            _kitchenCancelHandler = kitchenCancelHandler;
            _onTableChanged = onTableChanged;
            _invoicePrintHandler = invoicePrintHandler;
            _kdsRouter = kdsRouter;
            _cdRouter = cdRouter;
            _tvRouter = tvRouter;
        }

        public void Handle(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            try
            {
                string path = (req.Url != null ? req.Url.AbsolutePath : "/") ?? "/";
                string method = (req.HttpMethod ?? "GET").ToUpperInvariant();

                // Đang khóa: điện thoại, KDS, TV, màn hình phụ đều dừng; phiên giữ nguyên để mở khóa là dùng lại.
                if (LicenseGate.IsBlocked)
                {
                    HandleLicenseBlocked(path, res);
                    return;
                }
                // Màn bếp, màn phụ, TV theo gói (docs/specs/ban-theo-goi). Gọi món, chuyển bàn, thu tiền luôn chạy.
                if (!IsPathInPlan(path))
                {
                    HandleNotInPlan(path, res);
                    return;
                }
                if (_kdsRouter != null && KdsRouter.IsKdsPath(path))
                {
                    _kdsRouter.Handle(method, path, req, res);
                    return;
                }
                if (_cdRouter != null && CustomerDisplayRouter.IsCustomerDisplayPath(path))
                {
                    _cdRouter.Handle(method, path, req, res);
                    return;
                }
                if (_tvRouter != null && TvRouter.IsTvPath(path))
                {
                    _tvRouter.Handle(method, path, req, res);
                    return;
                }

                if (method == "GET" && (path == "/" || path == "/index.html"))
                {
                    HandleHome(req, res);
                    return;
                }
                if (method == "GET" && path == "/ping")
                {
                    WriteJson(res, 200, true, new { pong = true }, "");
                    return;
                }
                if (method == "GET" && path == "/theme.css")
                {
                    HandleThemeCss(res);
                    return;
                }
                if (method == "GET" && path.StartsWith("/app/", StringComparison.Ordinal))
                {
                    HandleStaticAsset(path, res);
                    return;
                }
                if (method == "POST" && path == "/api/login")
                {
                    HandleLogin(req, res);
                    return;
                }
                if (path.StartsWith("/api/", StringComparison.Ordinal))
                {
                    HandleAuthenticatedApi(method, path, req, res);
                    return;
                }

                WriteJson(res, 404, false, null, "Không tìm thấy đường dẫn yêu cầu.");
            }
            catch (Exception)
            {
                try { WriteJson(res, 500, false, null, "Lỗi xử lý yêu cầu trên máy quầy."); }
                catch { }
            }
            finally
            {
                try { res.OutputStream.Close(); }
                catch { }
            }
        }

        private void HandleHome(HttpListenerRequest req, HttpListenerResponse res)
        {
            string k = req.QueryString["k"];
            string currentKey = _getAccessKey() ?? "";
            if (!RemoteSessionStore.ConstantTimeEquals(k, currentKey))
            {
                WriteText(res, 200, "text/html; charset=utf-8", RemoteWebAssets.BuildInvalidKeyHtml());
                return;
            }
            WriteText(res, 200, "text/html; charset=utf-8", RemoteWebAssets.BuildAppHtml(_storeName));
        }

        private static void HandleStaticAsset(string path, HttpListenerResponse res)
        {
            string rel = path.Substring("/app/".Length);
            int queryIndex = rel.IndexOf('?');
            if (queryIndex >= 0)
                rel = rel.Substring(0, queryIndex);

            string text;
            string contentType;
            if (!RemoteWebAssets.TryGet(rel, out text, out contentType))
            {
                WriteJson(res, 404, false, null, "Không tìm thấy đường dẫn yêu cầu.");
                return;
            }

            WriteText(res, 200, contentType, text, "no-cache");
        }

        private void HandleThemeCss(HttpListenerResponse res)
        {
            string css = null;
            if (_themeCssProvider != null)
            {
                try { css = _themeCssProvider(); }
                catch { css = null; }
            }
            if (string.IsNullOrWhiteSpace(css))
                css = FallbackThemeCss;
            WriteText(res, 200, "text/css; charset=utf-8", css);
        }

        private void HandleLogin(HttpListenerRequest req, HttpListenerResponse res)
        {
            // Tuyệt đối không nhận mật khẩu trên URL.
            if (req.QueryString["pass"] != null || req.QueryString["password"] != null)
            {
                WriteJson(res, 400, false, null, "Không chấp nhận mật khẩu trên đường dẫn.");
                return;
            }

            string clientIp = GetClientIp(req);
            int remainingSec;
            if (_lockout.IsLocked(clientIp, out remainingSec))
            {
                WriteJson(res, 429, false, null, FormatLockoutMessage(remainingSec));
                return;
            }

            JObject body = ReadJsonBody(req);
            if (body == null)
            {
                WriteJson(res, 400, false, null, "Dữ liệu đăng nhập không hợp lệ.");
                return;
            }

            string key = (string)body["k"] ?? "";
            string user = ((string)body["user"] ?? "").Trim();
            string pass = (string)body["pass"] ?? "";
            string currentKey = _getAccessKey() ?? "";

            if (!RemoteSessionStore.ConstantTimeEquals(key, currentKey))
            {
                WriteJson(res, 403, false, new { invalidKey = true }, RemoteWebAssets.InvalidKeyMessage);
                return;
            }
            if (user.Length == 0)
            {
                WriteJson(res, 400, false, null, "Mời nhập tên đăng nhập.");
                return;
            }

            LoginResult login = new LoginService().Login(_databasePath, user, pass);
            if (!login.Success)
            {
                if (login.Code == LoginResultCode.WrongCredentials)
                {
                    int lockSec;
                    if (_lockout.RecordFailure(clientIp, out lockSec))
                    {
                        WriteJson(res, 429, false, null, FormatLockoutMessage(lockSec));
                        return;
                    }
                    WriteJson(res, 401, false, null, login.Message ?? "Sai tên tài khoản hoặc mật khẩu.");
                    return;
                }
                int code = login.Code == LoginResultCode.NoLoginPermission ? 403 : 500;
                WriteJson(res, code, false, null, login.Message ?? "Không thể đăng nhập.");
                return;
            }

            if (!HasServiceOrderPermission(login.Session))
            {
                WriteJson(res, 403, false, null, "Tài khoản của bạn không có quyền Sử dụng dịch vụ.");
                return;
            }

            _lockout.RecordSuccess(clientIp);
            string digest = RemoteSessionStore.ComputeCredentialDigest(login.Session.UserId, pass);
            RemoteSession session = _sessions.Create(login.Session, clientIp, currentKey, digest);
            SetSessionCookie(res, session.Token, false);
            LogRemoteAuth(login.Session, clientIp, "Đăng nhập order từ xa");

            WriteJson(res, 200, true, BuildUserDto(session.User), "");
        }

        private void HandleAuthenticatedApi(string method, string path, HttpListenerRequest req, HttpListenerResponse res)
        {
            string token = ReadSessionCookie(req);
            string currentKey = _getAccessKey() ?? "";
            string headerKey = (req.Headers["X-Remote-Key"] ?? "").Trim();
            if (headerKey.Length > 0 && !RemoteSessionStore.ConstantTimeEquals(headerKey, currentKey))
            {
                if (!string.IsNullOrEmpty(token))
                    _sessions.RevokeByToken(token);
                SetSessionCookie(res, "", true);
                WriteJson(res, 403, false, new { invalidKey = true }, RemoteWebAssets.InvalidKeyMessage);
                return;
            }
            bool keyMismatch;
            RemoteSession session = _sessions.TryGetValid(token, currentKey, out keyMismatch);

            if (keyMismatch)
            {
                SetSessionCookie(res, "", true);
                WriteJson(res, 403, false, new { invalidKey = true }, RemoteWebAssets.InvalidKeyMessage);
                return;
            }
            if (session == null)
            {
                WriteJson(res, 401, false, null, "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
                return;
            }
            if (!CheckAccountStillValid(session))
            {
                _sessions.RevokeByToken(session.Token);
                SetSessionCookie(res, "", true);
                WriteJson(res, 401, false, null, "Tài khoản đã bị thay đổi hoặc khóa. Vui lòng đăng nhập lại.");
                return;
            }

            // Khung chống gửi trùng (X-Req-Id) cho mọi lệnh POST đã xác thực.
            string reqId = method == "POST" ? (req.Headers["X-Req-Id"] ?? "").Trim() : "";
            if (reqId.Length > 0)
            {
                RemoteIdempotencyEntry cached;
                if (_sessions.TryGetIdempotent(session, reqId, out cached))
                {
                    WriteRawJson(res, cached.StatusCode, cached.JsonBody);
                    return;
                }
            }

            if (method == "POST" && path == "/api/logout")
            {
                string clientIp = GetClientIp(req);
                string json = SerializeApi(true, null, "");
                if (reqId.Length > 0)
                    _sessions.StoreIdempotent(session, reqId, 200, json);
                _sessions.RevokeByToken(session.Token);
                SetSessionCookie(res, "", true);
                LogRemoteAuth(session.User, clientIp, "Đăng xuất order từ xa");
                WriteRawJson(res, 200, json);
                return;
            }

            if (method == "GET" && path == "/api/me")
            {
                WriteJson(res, 200, true, BuildUserDto(session.User), "");
                return;
            }

            if (!HasServiceOrderPermission(session.User))
            {
                WriteJson(res, 403, false, null, "Tài khoản của bạn không có quyền Sử dụng dịch vụ.");
                return;
            }

            if (method == "GET" && path == "/api/areas")
            {
                HandleGetAreas(session, res);
                return;
            }
            if (method == "GET" && path == "/api/tables")
            {
                HandleGetTables(session, req, res);
                return;
            }
            if (TryHandleOrderApi(method, path, session, reqId, req, res))
            {
                return;
            }

            WriteJson(res, 404, false, null, "Lệnh không được hỗ trợ ở phiên bản này.");
        }

        private void HandleGetAreas(RemoteSession session, HttpListenerResponse res)
        {
            var svc = new TableService(session.User);
            List<ServiceAreaInfo> areas = svc.LoadAreas();
            var list = new List<object>(areas.Count);
            for (int i = 0; i < areas.Count; i++)
            {
                ServiceAreaInfo a = areas[i];
                list.Add(new { id = a.Id, name = a.Name, showTab = a.ShowTab });
            }
            WriteJson(res, 200, true, list, "");
        }

        private void HandleGetTables(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            var svc = CreateTableService(session, GetClientIp(req));
            bool canViewPrice = svc.CanViewPrice();
            List<ServiceAreaInfo> allowedAreas = svc.LoadAreas();
            var allowedIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < allowedAreas.Count; i++)
                allowedIds.Add(allowedAreas[i].Id);

            string requestedArea = (req.QueryString["area"] ?? "").Trim();
            if (requestedArea.Length > 0 && !allowedIds.Contains(requestedArea))
            {
                WriteJson(res, 200, true, new { canViewPrice = canViewPrice, tables = new object[0] }, "");
                return;
            }

            List<ServiceTableInfo> tables = svc.LoadTables(requestedArea.Length > 0 ? requestedArea : null);
            DateTime now = DateTime.Now;
            var items = new List<object>(tables.Count);

            for (int i = 0; i < tables.Count; i++)
            {
                ServiceTableInfo t = tables[i];
                if (!allowedIds.Contains(t.AreaId))
                    continue;
                bool occupied = t.Status == TableStatus.InUse || t.Status == TableStatus.TempPrinted;
                int? minutes = null;
                string startTime = "";
                if (occupied && t.BillStartTime.HasValue)
                {
                    minutes = Math.Max(0, (int)Math.Floor((now - t.BillStartTime.Value).TotalMinutes));
                    startTime = t.BillStartTime.Value.ToString("HH:mm");
                }

                // Không bao giờ trả tổng tiền khi tài khoản không có quyền CanViewPrice.
                decimal? total = (canViewPrice && occupied) ? (decimal?)t.BillTotal : null;

                items.Add(new
                {
                    id = t.Id,
                    name = t.Name,
                    areaId = t.AreaId,
                    status = MapStatusCode(t.Status),
                    statusLabel = ServiceOrderConstants.TableStatusLabel(t.Status),
                    lockedByOther = t.IsLockedByOther,
                    lockedBy = t.IsLockedByOther ? TableHolder.Display(t.LockedByAccount) : "",
                    total = total,
                    minutes = minutes,
                    startTime = startTime
                });
            }

            WriteJson(res, 200, true, new { canViewPrice = canViewPrice, tables = items }, "");
        }

        private object BuildUserDto(UserSession user)
        {
            var svc = new TableService(user);
            return new
            {
                userName = user.UserName ?? "",
                displayName = user.DisplayName ?? user.UserName ?? "",
                roleText = user.RoleText ?? "",
                storeName = _storeName,
                canViewPrice = svc.CanViewPrice()
            };
        }

        private bool CheckAccountStillValid(RemoteSession session)
        {
            DateTime now = DateTime.Now;
            if (now - session.LastAccountCheckAt < AccountRecheckInterval)
                return true;
            session.LastAccountCheckAt = now;
            try
            {
                var repo = new UserRepository(_databasePath);
                List<UserRecord> users = repo.FindByUserName(session.User.UserName ?? "");
                if (users.Count != 1)
                    return false;
                UserRecord u = users[0];
                if (!u.IsAdmin && repo.GetFunctionMode(u.Id, LoginService.LoginFunctionId) == RoleModes.Locked)
                    return false;
                string digest = RemoteSessionStore.ComputeCredentialDigest(u.Id, u.Password ?? "");
                return string.Equals(digest, session.CredentialDigest, StringComparison.Ordinal);
            }
            catch
            {
                // Lỗi tạm thời khi kiểm tra lại DB không tự đẩy người dùng ra.
                return true;
            }
        }

        private void LogRemoteAuth(UserSession user, string clientIp, string actionText)
        {
            if (user == null || string.IsNullOrEmpty(_databasePath))
                return;
            try
            {
                var logger = new ActivityLogger(_databasePath, user.UserName, user.UserId);
                logger.WriteBatch(new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = "Order từ xa",
                        Kind = ActivityKind.Khac,
                        BillId = "",
                        TableName = "",
                        Device = "Từ xa: " + (clientIp ?? ""),
                        Note = actionText + " (" + (clientIp ?? "") + ")",
                        Account = user.UserName,
                        UserId = user.UserId
                    }
                });
            }
            catch
            {
            }
        }
    }
}
