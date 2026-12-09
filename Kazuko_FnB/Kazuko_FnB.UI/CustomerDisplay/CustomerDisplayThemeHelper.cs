using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Chuyển đổi bảng màu ThemeTokens sang bộ màu web và nạp thông tin quán + logo từ DB (chạy trên luồng nền).
    /// </summary>
    internal static class CustomerDisplayThemeHelper
    {
        public static CustomerDisplayThemeColors ToThemeColors(ThemeTokens tokens)
        {
            ThemeTokens t = tokens ?? ThemeManager.Current ?? BuiltInThemes.Default;
            return new CustomerDisplayThemeColors
            {
                Background = ToHex(t.Background),
                Surface = ToHex(t.Surface),
                Text = ToHex(t.Text),
                TextMuted = ToHex(t.TextMuted),
                Primary = ToHex(t.Primary),
                OnPrimary = ToHex(t.OnPrimary),
                Accent = ToHex(t.Accent),
                Border = ToHex(t.Border),
                Success = ToHex(t.Success),
                Danger = ToHex(t.Danger)
            };
        }

        public static CustomerDisplayStoreInfo LoadStoreInfoAndLogo(string databasePath, out byte[] logoBytes)
        {
            logoBytes = null;
            var info = new CustomerDisplayStoreInfo
            {
                Name = (SystemConfig.CompanyName ?? "").Trim(),
                Address = (SystemConfig.CompanyAddress ?? "").Trim(),
                Phone = (SystemConfig.CompanyPhone ?? "").Trim()
            };

            if (string.IsNullOrWhiteSpace(databasePath))
                return info;

            try
            {
                CompanyPrintInfo company = new PrintTemplateRepository(databasePath).LoadCompanyInfo();
                if (company != null)
                {
                    if (!string.IsNullOrWhiteSpace(company.CompanyName))
                        info.Name = company.CompanyName.Trim();
                    if (!string.IsNullOrWhiteSpace(company.CompanyAddress))
                        info.Address = company.CompanyAddress.Trim();
                    if (!string.IsNullOrWhiteSpace(company.CompanyPhone))
                        info.Phone = company.CompanyPhone.Trim();
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("LoadCompanyInfo for CustomerDisplay failed: " + ex.Message);
            }

            try
            {
                byte[] blob = new ConfigRepository(databasePath).LoadBlob("LogoManHinhPhu");
                if (blob != null && blob.Length > 0)
                    logoBytes = blob;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("LoadBlob LogoManHinhPhu failed: " + ex.Message);
            }

            info.HasLogo = logoBytes != null && logoBytes.Length > 0;
            return info;
        }

        public static Bitmap TryDecodeBitmap(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
                return null;
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    return new Bitmap(img);
                }
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Decode CustomerDisplay logo bitmap failed: " + ex.Message);
                return null;
            }
        }

        private static string ToHex(Color c)
        {
            return string.Format(CultureInfo.InvariantCulture, "#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }
    }
}
