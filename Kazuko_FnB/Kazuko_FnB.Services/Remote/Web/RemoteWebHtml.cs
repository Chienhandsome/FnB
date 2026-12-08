using System.Net;

namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// Trang HTML cho web app Order từ xa (không tải tài nguyên ngoài internet, không dùng EmbeddedResource).
    /// </summary>
    internal static class RemoteWebHtml
    {
        public const string InvalidKeyMessage = "Mã kết nối không đúng. Mời bạn quét lại QR ở máy quầy.";

        public static string BuildInvalidKeyHtml()
        {
            return "<!DOCTYPE html>\r\n" +
                "<html lang=\"vi\">\r\n" +
                "<head>\r\n" +
                "<meta charset=\"utf-8\">\r\n" +
                "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no\">\r\n" +
                "<title>Order từ xa</title>\r\n" +
                "<link rel=\"stylesheet\" href=\"/theme.css\">\r\n" +
                "<style>" + RemoteWebCss.Styles + "</style>\r\n" +
                "</head>\r\n" +
                "<body>\r\n" +
                "<div class=\"center-page\"><div class=\"card\">\r\n" +
                "<h1 class=\"store-title\">KAZUKO F&amp;B</h1>\r\n" +
                "<p class=\"invalid-msg\">" + WebUtility.HtmlEncode(InvalidKeyMessage) + "</p>\r\n" +
                "</div></div>\r\n" +
                "</body>\r\n" +
                "</html>";
        }

        public static string BuildAppHtml(string storeName)
        {
            string safeStore = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(storeName) ? "KAZUKO F&B" : storeName.Trim());
            string safeInvalid = WebUtility.HtmlEncode(InvalidKeyMessage);

            return "<!DOCTYPE html>\r\n" +
                "<html lang=\"vi\">\r\n" +
                "<head>\r\n" +
                "<meta charset=\"utf-8\">\r\n" +
                "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no\">\r\n" +
                "<title>" + safeStore + " — Order từ xa</title>\r\n" +
                "<link rel=\"stylesheet\" href=\"/theme.css\">\r\n" +
                "<style>" + RemoteWebCss.Styles + "</style>\r\n" +
                "</head>\r\n" +
                "<body>\r\n" +
                "<div id=\"offline-bar\" class=\"offline-bar hidden\">Mất kết nối với máy quầy. Đang thử lại…</div>\r\n" +

                "<div id=\"view-invalid\" class=\"center-page hidden\"><div class=\"card\">\r\n" +
                "<h1 class=\"store-title\">" + safeStore + "</h1>\r\n" +
                "<p class=\"invalid-msg\">" + safeInvalid + "</p>\r\n" +
                "</div></div>\r\n" +

                "<div id=\"view-login\" class=\"center-page hidden\"><div class=\"card\">\r\n" +
                "<h1 class=\"store-title\">" + safeStore + "</h1>\r\n" +
                "<p class=\"subtitle\">Đăng nhập order từ xa</p>\r\n" +
                "<form id=\"login-form\" autocomplete=\"on\">\r\n" +
                "<div class=\"field\"><label for=\"inp-user\">Tên đăng nhập</label>" +
                "<input id=\"inp-user\" type=\"text\" autocomplete=\"username\" autocapitalize=\"none\" autocorrect=\"off\"></div>\r\n" +
                "<div class=\"field\"><label for=\"inp-pass\">Mật khẩu</label>" +
                "<input id=\"inp-pass\" type=\"password\" autocomplete=\"current-password\"></div>\r\n" +
                "<button id=\"btn-login\" type=\"submit\" class=\"btn btn-primary btn-full\">Đăng nhập</button>\r\n" +
                "<div id=\"login-error\" class=\"error-text\"></div>\r\n" +
                "</form>\r\n" +
                "</div></div>\r\n" +

                "<div id=\"view-map\" class=\"hidden\">\r\n" +
                "<header class=\"topbar\">\r\n" +
                "<div class=\"topbar-title\">" + safeStore + "</div>\r\n" +
                "<div class=\"topbar-user\">\r\n" +
                "<span id=\"topbar-user-name\" class=\"user-name\"></span>\r\n" +
                "<button id=\"btn-logout\" type=\"button\" class=\"btn-logout\">Đăng xuất</button>\r\n" +
                "</div>\r\n" +
                "</header>\r\n" +
                "<nav id=\"area-tabs\" class=\"area-tabs\"></nav>\r\n" +
                "<div class=\"filter-bar\">\r\n" +
                "<button id=\"flt-all\" type=\"button\" class=\"filter-btn active\">Tất cả</button>\r\n" +
                "<button id=\"flt-empty\" type=\"button\" class=\"filter-btn\">Trống</button>\r\n" +
                "<button id=\"flt-busy\" type=\"button\" class=\"filter-btn\">Có khách</button>\r\n" +
                "</div>\r\n" +
                "<main id=\"tables-grid\" class=\"tables-grid\"></main>\r\n" +
                "</div>\r\n" +

                "<div id=\"modal-backdrop\" class=\"modal-backdrop hidden\">\r\n" +
                "<div class=\"modal-box\">\r\n" +
                "<p id=\"modal-msg\" class=\"modal-msg\"></p>\r\n" +
                "<button id=\"modal-close\" type=\"button\" class=\"btn btn-primary btn-full\">Đóng</button>\r\n" +
                "</div>\r\n" +
                "</div>\r\n" +

                "<script>" + RemoteWebJs.Script + "</script>\r\n" +
                "</body>\r\n" +
                "</html>";
        }
    }
}
