using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Trợ giúp ▸ Thông tin phần mềm (docs/specs/ban-quyen-thong-tin.md).</summary>
    internal sealed class AboutDialog : ThemedDialog
    {
        private const int ContentWidth = 480;
        private const int ContentHeight = 346;
        private const string NotRegistered = "Chưa đăng ký";

        public AboutDialog(UserSession session)
            : base("PHẦN MỀM QUẢN LÝ NHÀ HÀNG", AppBrand.Name, ContentWidth, ContentHeight + 120)
        {
            Text = "Thông tin phần mềm";
            FitBody(ContentWidth, ContentHeight);

            CancelButton = AddButton("Đóng", null, delegate { Close(); });
            if (!LicenseUi.IsClient)
                AcceptButton = AddButton("Đăng ký", "primary", delegate
            {
                LicenseMonitor.ShowRegister(this);
                Fill();
                ApplyDialogTheme();
            });
            Fill();
        }

        private void Fill()
        {
            Body.Controls.Clear();
            int top = 10;
            if (BrandLogo.Full != null)
            {
                float s = Dpi;
                Body.Controls.Add(new PictureBox
                {
                    Image = BrandLogo.Full,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Bounds = new Rectangle((int)(16 * s), (int)(8 * s), (int)(218 * s), (int)(68 * s))
                });
                top += 78;
            }
            foreach (string[] row in InfoRows())
            {
                if (row[0] != null)
                    AddRow(row[0], row[1], ref top);
                else if (row[1] == RegistrationCaption)
                {
                    top += 6;
                    Add(row[1], 16, top, ContentWidth - 32, "muted");
                    top += 28;
                }
                else
                    Add(row[1], 16, top + 6, ContentWidth - 32, "muted");
            }
        }

        private const string RegistrationCaption = "Thông tin đăng ký";

        /// <summary>Các dòng thông tin (nhãn, giá trị); nhãn null là dòng chữ chạy hết bề ngang.</summary>
        internal static List<string[]> InfoRows()
        {
            KeyInfo key = LicenseGate.Current;
            AppLicenseState state = LicenseGate.State;
            int days = LicenseGate.TrialDaysLeft;
            const string day = "dd/MM/yyyy";
            CultureInfo invariant = CultureInfo.InvariantCulture;
            string foot = ProductInfo.Copyright;
            if (ProductInfo.Email.Length > 0)
                foot += "     Email: " + ProductInfo.Email;

            string shop = key != null && key.Valid && !string.IsNullOrWhiteSpace(key.Customer)
                ? key.Customer
                : NotRegistered;
            string expiry;
            if (key != null && key.Valid && key.ExpiresUtc.HasValue)
            {
                DateTime local = DateTime.SpecifyKind(key.ExpiresUtc.Value, DateTimeKind.Utc).ToLocalTime();
                expiry = local.ToString(day, invariant);
            }
            else if (state == AppLicenseState.Trial)
            {
                expiry = "Còn " + days + " ngày dùng thử";
            }
            else
            {
                expiry = NotRegistered;
            }

            return new List<string[]>
            {
                new[] { "Phiên bản", Application.ProductVersion },
                new[] { "Ngày phát hành", ProductInfo.ReleaseDate },
                new[] { null, RegistrationCaption },
                new[] { "Cửa hàng", shop },
                new[] { "Hạn dùng", expiry },
                new[] { "Trạng thái", LicenseGate.StatusText() },
                new[] { null, foot }
            };
        }
        private void AddRow(string label, string value, ref int top)
        {
            Add(label, 16, top, 150, null);
            Add(value, 170, top, ContentWidth - 186, null);
            top += 26;
        }

        private void Add(string text, int left, int top, int width, string tag)
        {
            float s = Dpi;
            Body.Controls.Add(new Label
            {
                Text = text,
                AutoSize = false,
                UseMnemonic = false,
                Tag = tag,
                Bounds = new Rectangle((int)(left * s), (int)(top * s), (int)(width * s), (int)(24 * s))
            });
        }
    }
}
