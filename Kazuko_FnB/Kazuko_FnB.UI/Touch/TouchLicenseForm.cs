using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Đăng ký bản quyền bản cảm ứng: tạm cho đợt 1 theo-kivaro, cùng hành vi LicenseDialog.</summary>
    internal sealed class TouchLicenseForm : TouchFormShell
    {
        private readonly TextBox _machine;
        private readonly TextBox _key;

        public TouchLicenseForm(UserSession session)
            : base("ĐĂNG KÝ BẢN QUYỀN", true)
        {
            AddMessage("Phiên bản: " + LicenseDialog.AppVersion + "     Ngày phát hành: " + ProductInfo.ReleaseDate
                + "     " + LicenseGate.StatusText());
            _machine = AddField("MÃ MÁY", readOnly: true, side: CreateSideButton("SAO CHÉP", CopyMachineCode));
            _machine.Text = KivaroKey.MachineCode();
            _key = AddField("MÃ ĐĂNG KÝ");
            // Nhiều dòng, giữ nguyên xuống dòng cho key 3 dòng KIVARO-LICENSE-1.
            _key.Multiline = true;
            _key.AcceptsReturn = true;
            _key.ScrollBars = ScrollBars.Vertical;

            AddButton("THOÁT", TouchPalette.NumpadCancelBack, Close);
            AddButton("MUA KEY THẾ NÀO", TouchPalette.NeutralButtonBack, ShowHowToBuy);
            AddButton("NẠP TỪ FILE", TouchPalette.NeutralButtonBack, LoadFile);
            AddButton("CẬP NHẬT", TouchPalette.NumpadOkBack, Submit);
            FinishBuild();
        }

        private void CopyMachineCode()
        {
            string code = _machine.Text;
            if (string.IsNullOrEmpty(code))
                code = _machine.Text = KivaroKey.MachineCode();
            try
            {
                if (!string.IsNullOrEmpty(code))
                    Clipboard.SetText(code);
            }
            catch (ExternalException)
            {
            }
        }

        private void ShowHowToBuy()
        {
            string text = "";
            Add(ref text, "Website: ", ProductInfo.Website);
            Add(ref text, "Công ty: ", ProductInfo.CompanyName);
            Add(ref text, "Email: ", ProductInfo.Email);
            Add(ref text, "Facebook: ", ProductInfo.Facebook);
            Add(ref text, "Điện thoại: ", ProductInfo.Phone);
            Msg.Info(this, text.Length == 0
                ? "Liên hệ KAZUKO để mua bản quyền."
                : "Liên lạc với chúng tôi qua:" + Environment.NewLine + text);
        }

        private static void Add(ref string text, string label, string value)
        {
            if (!string.IsNullOrEmpty(value))
                text += label + value + Environment.NewLine;
        }

        private void Submit()
        {
            if (LicenseUi.Activate(this, _key.Text))
                Close();
        }

        private void LoadFile()
        {
            string code = LicenseUi.PickCodeFile(this);
            if (code != null)
                _key.Text = code;
        }
    }
}
