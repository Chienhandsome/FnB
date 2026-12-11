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
        private const int ContentHeight = 266;
        private const string NotRegistered = "Chưa đăng ký";

        public AboutDialog(UserSession session)
            : base("PHẦN MỀM QUẢN LÝ NHÀ HÀNG", ProductInfo.Name, ContentWidth, ContentHeight + 120)
        {
            Text = "Thông tin phần mềm";
            FitBody(ContentWidth, ContentHeight);

            CancelButton = AddButton("Đóng", null, delegate { Close(); });
            AcceptButton = AddButton("Đăng ký", "primary", delegate
            {
                using (var dlg = new LicenseDialog(session))
                    dlg.ShowDialog(this);
                Fill();
                ApplyDialogTheme();
            });
            Fill();
        }

        private void Fill()
        {
            Body.Controls.Clear();
            int top = 10;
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
            int days = LicenseGate.DaysLeft(InstallDate.GetOrCreate());
            LicenseInfo license = LicenseGate.Current;
            const string day = "dd/MM/yyyy";
            CultureInfo invariant = CultureInfo.InvariantCulture;
            string foot = ProductInfo.Copyright;
            if (ProductInfo.Email.Length > 0)
                foot += "     Email: " + ProductInfo.Email;
            return new List<string[]>
            {
                new[] { "Phiên bản:", LicenseDialog.AppVersion },
                new[] { "Ngày phát hành:", ProductInfo.ReleaseDate },
                new[] { null, RegistrationCaption },
                new[] { "Họ và tên:", license == null ? NotRegistered : license.Name },
                new[] { "Đơn vị:", license == null ? NotRegistered : license.Unit },
                new[] { "Mã đăng ký:", license != null ? "Đã đăng ký ngày " + license.IssueDate.ToString(day, invariant)
                    : days > 0 ? "Bạn còn " + days + " ngày dùng thử." : "Đã hết hạn dùng thử." },
                new[] { "Phiên bản:", license == null ? "Dùng thử" : "Bản quyền vĩnh viễn" },
                new[] { "Bảo hành:", license == null ? NotRegistered
                    : license.WarrantyEnd < DateTime.Today ? "Đã hết bảo hành"
                    : "Đến " + license.WarrantyEnd.ToString(day, invariant) },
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
