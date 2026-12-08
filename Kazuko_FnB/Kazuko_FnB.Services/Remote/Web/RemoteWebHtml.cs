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
                "<style>" + RemoteWebCss.Styles + RemoteWebCssOrder.Styles + "</style>\r\n" +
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
                "<style>" + RemoteWebCss.Styles + RemoteWebCssOrder.Styles + "</style>\r\n" +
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

                "<div id=\"view-order\" class=\"order-shell hidden\">\r\n" +
                "<header class=\"order-topbar\">\r\n" +
                "<button id=\"btn-order-back\" type=\"button\" class=\"btn-back\">← Bàn</button>\r\n" +
                "<div class=\"order-head-info\">\r\n" +
                "<div id=\"order-table-name\" class=\"order-table-name\"></div>\r\n" +
                "<div id=\"order-meta\" class=\"order-meta-row\"></div>\r\n" +
                "</div>\r\n" +
                "<button id=\"btn-order-guests\" type=\"button\" class=\"btn-guests\">1 khách</button>\r\n" +
                "<div id=\"order-head-total\" class=\"order-head-total\">—</div>\r\n" +
                "<button id=\"btn-order-more\" type=\"button\" class=\"btn-more hidden\" aria-label=\"Thao tác bàn\">⋯</button>\r\n" +
                "</header>\r\n" +
                "<div class=\"order-body\">\r\n" +
                "<section id=\"pane-menu\" class=\"order-pane pane-hidden-mobile\">\r\n" +
                "<div class=\"menu-search-bar\">\r\n" +
                "<input id=\"menu-search\" type=\"search\" class=\"menu-search-input\" placeholder=\"Tìm món (tên / mã, không dấu)…\" autocomplete=\"off\">\r\n" +
                "<button id=\"btn-menu-clear\" type=\"button\" class=\"btn-clear-search hidden\" aria-label=\"Xóa tìm kiếm\">×</button>\r\n" +
                "</div>\r\n" +
                "<div id=\"menu-groups\" class=\"menu-groups\"></div>\r\n" +
                "<div id=\"menu-items\" class=\"menu-grid\"></div>\r\n" +
                "</section>\r\n" +
                "<section id=\"pane-bill\" class=\"order-pane\">\r\n" +
                "<div id=\"bill-banner\" class=\"bill-banner hidden\"></div>\r\n" +
                "<div id=\"bill-lines\" class=\"bill-lines\"></div>\r\n" +
                "<div id=\"bill-totals\" class=\"bill-totals\"></div>\r\n" +
                "</section>\r\n" +
                "</div>\r\n" +
                "<footer class=\"order-bottombar\">\r\n" +
                "<button id=\"tab-bill\" type=\"button\" class=\"mobile-tab-btn active\">Món đã gọi</button>\r\n" +
                "<button id=\"tab-menu\" type=\"button\" class=\"mobile-tab-btn\">+ Gọi món</button>\r\n" +
                "<button id=\"btn-send-kitchen\" type=\"button\" class=\"btn-kitchen\">Gửi bếp</button>\r\n" +
                "</footer>\r\n" +
                "</div>\r\n" +

                "<div id=\"toast\" class=\"toast hidden\"></div>\r\n" +

                "<div id=\"dialog-backdrop\" class=\"modal-backdrop hidden\">\r\n" +
                "<div class=\"dialog-box\">\r\n" +
                "<h2 id=\"dialog-title\" class=\"dialog-title\"></h2>\r\n" +
                "<p id=\"dialog-msg\" class=\"dialog-msg hidden\"></p>\r\n" +
                "<div id=\"dialog-body\" class=\"dialog-body hidden\"></div>\r\n" +
                "<div id=\"dialog-err\" class=\"error-text hidden\"></div>\r\n" +
                "<div id=\"dialog-actions\" class=\"dialog-actions\"></div>\r\n" +
                "</div>\r\n" +
                "</div>\r\n" +

                "<div id=\"modal-backdrop\" class=\"modal-backdrop hidden\">\r\n" +
                "<div class=\"modal-box\">\r\n" +
                "<p id=\"modal-msg\" class=\"modal-msg\"></p>\r\n" +
                "<button id=\"modal-close\" type=\"button\" class=\"btn btn-primary btn-full\">Đóng</button>\r\n" +
                "</div>\r\n" +
                "</div>\r\n" +

                "<script>" + RemoteWebJs.Script + "\r\n" + RemoteWebJsOrderDialogs.Script + "\r\n" + RemoteWebJsOrderUi.Script + "\r\n" + RemoteWebJsOrderActions.Script + "\r\n" + RemoteWebJsOrder.Script + "\r\n" + RemoteWebJsTransfer.Script + "</script>\r\n" +
                "</body>\r\n" +
                "</html>";
        }
    }
}
