using System;
using System.Drawing;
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
            });

            int days = TrialRules.DaysLeft(InstallDate.GetOrCreate(), DateTime.Today);

            int top = 10;
            AddRow("Phiên bản:", LicenseDialog.AppVersion, ref top);
            AddRow("Ngày phát hành:", ProductInfo.ReleaseDate, ref top);
            top += 6;
            Add("Thông tin đăng ký", 16, top, ContentWidth - 32, "muted");
            top += 28;
            AddRow("Họ và tên:", NotRegistered, ref top);
            AddRow("Đơn vị:", NotRegistered, ref top);
            AddRow("Mã đăng ký:",
                days > 0 ? "Bạn còn " + days + " ngày dùng thử." : "Đã hết hạn dùng thử.", ref top);
            AddRow("Phiên bản:", "Dùng thử", ref top);
            AddRow("Bảo hành:", NotRegistered, ref top);

            string foot = ProductInfo.Copyright;
            if (ProductInfo.Email.Length > 0)
                foot += "     Email: " + ProductInfo.Email;
            Add(foot, 16, top + 6, ContentWidth - 32, "muted");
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
