using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    /// <summary>Đăng ký bản quyền bản cảm ứng: cùng hành vi LicenseDialog.</summary>
    internal sealed class TouchLicenseForm : TouchFormShell
    {
        private readonly UserSession _session;
        private readonly TextBox _name;
        private readonly TextBox _unit;
        private readonly TextBox _machine;
        private readonly TextBox _key;

        public TouchLicenseForm(UserSession session)
            : base("ĐĂNG KÝ BẢN QUYỀN", true)
        {
            _session = session;
            AddMessage("Phiên bản: " + LicenseDialog.AppVersion + "     Ngày phát hành: " + ProductInfo.ReleaseDate);
            _name = AddField("HỌ VÀ TÊN:");
            _unit = AddField("ĐƠN VỊ:");
            _machine = AddField("MÃ MÁY:", readOnly: true, side: CreateSideButton("XEM", ShowMachineCode));
            _key = AddField("MÃ ĐĂNG KÝ:");
            // Nhiều dòng để dán mã bị ngắt dòng không mất phần sau.
            _key.Multiline = true;

            AddButton("THOÁT", TouchPalette.NumpadCancelBack, Close);
            AddButton("LẤY TỪ CẤU HÌNH", TouchPalette.NeutralButtonBack, FillFromConfig);
            AddButton("MUA KEY THẾ NÀO", TouchPalette.NeutralButtonBack, ShowHowToBuy);
            AddButton("NẠP TỪ FILE", TouchPalette.NeutralButtonBack, LoadFile);
            AddButton("CẬP NHẬT", TouchPalette.NumpadOkBack, Submit);
            FinishBuild();
            LicenseInfo license = LicenseGate.Current;
            if (license != null)
            {
                _name.Text = license.Name;
                _unit.Text = license.Unit;
                _machine.Text = license.MachineCode;
                _key.Text = LicenseStore.Load().Trim();
                _name.ReadOnly = _unit.ReadOnly = _key.ReadOnly = true;
            }
        }

        private void ShowMachineCode()
        {
            string code = MachineCode.Get();
            if (code.Length == 0)
                Msg.Warning(this, "Không lấy được mã máy.");
            else
                _machine.Text = code;
        }

        private void FillFromConfig()
        {
            try
            {
                var info = new PrintTemplateRepository(_session.DatabasePath).LoadCompanyInfo();
                _name.Text = info.CompanyName ?? "";
                _unit.Text = info.CompanyAddress ?? "";
            }
            catch (ArgumentException ex)
            {
                Msg.Error(this, "Không đọc được cấu hình: " + ex.Message);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không đọc được cấu hình: " + ex.Message);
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
