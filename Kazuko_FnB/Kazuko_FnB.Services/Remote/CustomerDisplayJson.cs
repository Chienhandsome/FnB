using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Services.CustomerDisplay;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Hàm thuần dựng JSON và so phiên bản cho API trang web màn hình phụ /cd/api/* (không phụ thuộc HttpListener).
    /// </summary>
    public static class CustomerDisplayJson
    {
        public static bool IsUnchanged(long? clientVersion, long currentVersion)
        {
            return clientVersion.HasValue && clientVersion.Value > 0L && clientVersion.Value == currentVersion;
        }

        public static long? TryParseVersion(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;
            long v;
            if (!long.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) || v <= 0L)
                return null;
            return v;
        }

        public static string BuildStateJson(long? clientVersion, CustomerDisplayState state)
        {
            if (state == null)
                return BuildErrorJson("Chưa có trạng thái màn hình phụ.");

            if (IsUnchanged(clientVersion, state.Version))
            {
                return JsonConvert.SerializeObject(new
                {
                    ok = true,
                    changed = false,
                    version = state.Version
                });
            }

            CustomerDisplayStoreInfo store = state.Store ?? new CustomerDisplayStoreInfo();
            CustomerDisplayContentOptions content = state.Content ?? CustomerDisplayContentOptions.FromSettings(null);
            CustomerDisplayThemeColors theme = state.Theme ?? CustomerDisplayThemeColors.CreateFallback();

            object billDto = null;
            if (state.Mode == CustomerDisplayMode.Bill && state.Bill != null)
            {
                CustomerDisplayBillSnapshot b = state.Bill;
                var lines = new List<object>(b.Lines != null ? b.Lines.Count : 0);
                if (b.Lines != null)
                {
                    for (int i = 0; i < b.Lines.Count; i++)
                    {
                        CustomerDisplayLineItem ln = b.Lines[i];
                        if (ln == null)
                            continue;
                        lines.Add(new
                        {
                            isHeader = ln.IsSectionHeader,
                            name = ln.Name ?? "",
                            note = ln.Note ?? "",
                            qtyText = ln.QuantityText ?? "",
                            priceText = ln.UnitPriceText ?? "",
                            amountText = ln.AmountText ?? "",
                            isComboChild = ln.IsComboChild,
                            isPromoGift = ln.IsPromoGift
                        });
                    }
                }

                object qrDto = null;
                if (b.VietQr != null && !string.IsNullOrEmpty(b.VietQr.Payload))
                {
                    qrDto = new
                    {
                        bankName = b.VietQr.BankName ?? "",
                        bin = b.VietQr.Bin ?? "",
                        accountNo = b.VietQr.AccountNo ?? "",
                        amountVnd = b.VietQr.AmountVnd,
                        amountText = b.VietQr.AmountText ?? "",
                        content = b.VietQr.Content ?? "",
                        qrKey = b.VietQr.QrKey ?? ""
                    };
                }

                billDto = new
                {
                    tableTitle = b.TableTitle ?? "",
                    billCode = b.BillCode ?? "",
                    isGroup = b.IsGroupPayment,
                    lines = lines,
                    tienHang = b.TienHang,
                    tienHangText = b.TienHangText ?? "0",
                    tileGiamGia = b.TileGiamGia,
                    tileGiamGiaText = CustomerDisplaySnapshotBuilder.FormatPercent(b.TileGiamGia),
                    tienGiamGia = b.TienGiamGia,
                    tienGiamGiaText = b.TienGiamGiaText ?? "0",
                    phiDichVu = b.PhiDichVu,
                    phiDichVuText = b.PhiDichVuText ?? "0",
                    tienThue = b.TienThue,
                    tienThueText = b.TienThueText ?? "0",
                    datCoc = b.DatCoc,
                    datCocText = b.DatCocText ?? "0",
                    noCu = b.NoCu,
                    noCuText = b.NoCuText ?? "0",
                    tongCong = b.TongCong,
                    tongCongText = b.TongCongText ?? "0",
                    vietQr = qrDto
                };
            }

            return JsonConvert.SerializeObject(new
            {
                ok = true,
                changed = true,
                version = state.Version,
                mode = MapMode(state.Mode),
                store = new
                {
                    name = store.Name ?? "",
                    address = store.Address ?? "",
                    phone = store.Phone ?? "",
                    hasLogo = store.HasLogo,
                    logoVersion = store.LogoVersion
                },
                content = new
                {
                    greeting = content.Greeting ?? "",
                    thankYou = content.ThankYouMessage ?? "",
                    showStoreName = content.ShowStoreName,
                    showAddress = content.ShowAddress,
                    showPhone = content.ShowPhone,
                    showLogo = content.ShowLogo,
                    idlePlaylistEnabled = content.IdlePlaylistEnabled && FeatureGate.Has(FeaturePart.Tv),
                    idlePlaylistId = content.IdlePlaylistId ?? ""
                },
                theme = new
                {
                    bg = theme.Background ?? "#FFF3EB",
                    surface = theme.Surface ?? "#FEFCFB",
                    text = theme.Text ?? "#2E1F14",
                    textMuted = theme.TextMuted ?? "#766356",
                    primary = theme.Primary ?? "#BD5205",
                    onPrimary = theme.OnPrimary ?? "#FFFFFF",
                    accent = theme.Accent ?? "#B4962D",
                    border = theme.Border ?? "#FBD3B6",
                    success = theme.Success ?? "#16742C",
                    danger = theme.Danger ?? "#B02016"
                },
                bill = billDto,
                paidAmount = state.PaidAmount,
                paidAmountText = state.PaidAmountText ?? "0"
            });
        }

        public static string BuildPairResultJson(string token, CustomerDisplayDeviceInfo device)
        {
            return JsonConvert.SerializeObject(new
            {
                ok = true,
                token = token ?? "",
                deviceId = device != null ? (device.Id ?? "") : "",
                name = device != null ? (device.Name ?? "") : ""
            });
        }

        public static string BuildErrorJson(
            string message,
            int? retryAfterSeconds = null,
            bool unauthorized = false,
            bool invalidKey = false)
        {
            var obj = new JObject
            {
                ["ok"] = false,
                ["message"] = message ?? ""
            };
            if (retryAfterSeconds.HasValue)
                obj["retryAfter"] = retryAfterSeconds.Value;
            if (unauthorized)
                obj["unauthorized"] = true;
            if (invalidKey)
                obj["invalidKey"] = true;
            return obj.ToString(Formatting.None);
        }

        private static string MapMode(CustomerDisplayMode mode)
        {
            switch (mode)
            {
                case CustomerDisplayMode.Bill: return "bill";
                case CustomerDisplayMode.ThankYou: return "thanks";
                default: return "idle";
            }
        }
    }
}
