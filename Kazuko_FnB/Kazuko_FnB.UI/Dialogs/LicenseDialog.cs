using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Trợ giúp ▸ Đăng ký bản quyền. (docs/specs/kich-hoat-ban-quyen).
    /// </summary>
    internal sealed class LicenseDialog : ThemedDialog, IScreenPreview
    {
        private const int ContentWidth = 520;
        private const int ContentHeight = 262;
        private const int LabelWidth = 112;

        private readonly UserSession _session;
        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _register = new TabPage("Đăng ký bản quyền");
        private readonly TabPage _buy = new TabPage("Mua key thế nào");
        private readonly TextBox _name = new TextBox();
        private readonly TextBox _unit = new TextBox();
        private readonly TextBox _machine = new TextBox { ReadOnly = true };
        private readonly TextBox _key = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical };
        private readonly LinkLabel _fromConfig = new LinkLabel { Text = "Lấy thông tin từ cấu hình", AutoSize = true };
        private readonly FlatButton _show = new FlatButton { Text = "Xem" };
        private readonly FlatButton _load = new FlatButton { Text = "Nạp file..." };

        public LicenseDialog(UserSession session)
            : base("Đăng ký bản quyền", "Phiên bản: " + AppVersion + "     Ngày phát hành: " + ProductInfo.ReleaseDate,
                   ContentWidth + 40, ContentHeight + 180)
        {
            _session = session;
            Text = "Đăng ký";

            CancelButton = AddButton("Thoát", null, delegate { Close(); });
            AcceptButton = AddButton("Cập nhật", "primary", delegate { DoUpdate(); });

            BuildRegisterPage();
            BuildBuyPage();
            _tabs.TabPages.Add(_register);
            _tabs.TabPages.Add(_buy);
            Body.Controls.Add(_tabs);
            // Chỉ đo được trang tab sau khi form đã nạp.
            Load += delegate { FitTabs(_tabs, _register, ContentWidth, ContentHeight); };
            Shown += delegate { _name.Focus(); };
            ShowRegistered();
        }

        internal static string AppVersion
        {
            get
            {
                var a = typeof(LicenseDialog).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>();
                return a == null ? "" : a.Version;
            }
        }

        private int Px(int at96)
        {
            return (int)(at96 * Dpi);
        }

        private void BuildRegisterPage()
        {
            _register.Controls.Add(new Label
            {
                Text = "Mời bạn điền thông tin nhận được từ email chúng tôi gửi",
                AutoSize = false,
                Bounds = new Rectangle(Px(12), Px(10), Px(ContentWidth - 24), Px(24))
            });

            int full = ContentWidth - LabelWidth - 24;
            AddRow("Họ và tên:", _name, 44, full);
            AddRow("Đơn vị:", _unit, 80, full);
            AddRow("Mã máy:", _machine, 116, full - 88);
            AddRow("Mã đăng ký:", _key, 152, full - 108);
            _key.Height = Px(60);

            _show.Bounds = new Rectangle(Px(ContentWidth - 12 - 80), Px(112), Px(80), Px(34));
            _show.Radius = Px(7);
            _show.Click += delegate { ShowMachineCode(); };
            _register.Controls.Add(_show);

            _load.Bounds = new Rectangle(Px(ContentWidth - 12 - 100), Px(152), Px(100), Px(34));
            _load.Radius = Px(7);
            _load.Click += delegate
            {
                string code = LicenseUi.PickCodeFile(this);
                if (code != null)
                    _key.Text = code;
            };
            _register.Controls.Add(_load);

            _fromConfig.Location = new Point(Px(LabelWidth + 12), Px(228));
            _fromConfig.LinkClicked += delegate { FillFromConfig(); };
            _register.Controls.Add(_fromConfig);
        }

        private void AddRow(string label, TextBox box, int top, int width)
        {
            _register.Controls.Add(new Label
            {
                Text = label,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(Px(12), Px(top), Px(LabelWidth), Px(30))
            });
            box.SetBounds(Px(LabelWidth + 12), Px(top + 3), Px(width), Px(26));
            box.TabIndex = top;
            _register.Controls.Add(box);
        }

        private void BuildBuyPage()
        {
            var lines = new List<string[]>();
            AddContact(lines, "Website:", ProductInfo.Website);
            AddContact(lines, "Công ty:", ProductInfo.CompanyName);
            AddContact(lines, "Email:", ProductInfo.Email);
            AddContact(lines, "Facebook:", ProductInfo.Facebook);
            AddContact(lines, "Điện thoại:", ProductInfo.Phone);

            _buy.Controls.Add(new Label
            {
                Text = lines.Count == 0
                    ? "Liên hệ KAZUKO để mua bản quyền."
                    : "Liên lạc với chúng tôi qua:",
                AutoSize = false,
                Bounds = new Rectangle(Px(12), Px(10), Px(ContentWidth - 24), Px(24))
            });

            int top = 44;
            foreach (string[] line in lines)
            {
                _buy.Controls.Add(new Label
                {
                    Text = line[0],
                    AutoSize = false,
                    Bounds = new Rectangle(Px(12), Px(top), Px(LabelWidth), Px(26))
                });
                // Ô chỉ đọc để bôi chọn và chép được.
                var value = new TextBox { ReadOnly = true, Text = line[1] };
                value.SetBounds(Px(LabelWidth + 12), Px(top), Px(ContentWidth - LabelWidth - 24), Px(26));
                _buy.Controls.Add(value);
                top += 34;
            }
        }

        private static void AddContact(List<string[]> lines, string label, string value)
        {
            if (!string.IsNullOrEmpty(value))
                lines.Add(new[] { label, value });
        }

        private void ShowMachineCode()
        {
            string code = MachineCode.Get();
            if (code.Length == 0)
            {
                Msg.Warning(this, "Không lấy được mã máy.");
                return;
            }
            _machine.Text = code;
            _machine.Focus();
            _machine.SelectAll();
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

        private void DoUpdate()
        {
            if (LicenseUi.Activate(this, _key.Text))
            {
                Close();
                return;
            }
            _tabs.SelectedTab = _register;
            _key.Focus();
        }

        private void ShowRegistered()
        {
            LicenseInfo license = LicenseGate.Current;
            if (license == null)
                return;
            _name.Text = license.Name;
            _unit.Text = license.Unit;
            _machine.Text = license.MachineCode;
            _key.Text = LicenseStore.Load().Trim();
            _name.ReadOnly = _unit.ReadOnly = _key.ReadOnly = true;
            _fromConfig.Visible = false;
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            // Liên kết dùng màu chữ của theme (gạch chân sẵn) để đọc được trên mọi bảng màu.
            _fromConfig.LinkColor = t.Text;
            _fromConfig.ActiveLinkColor = t.Primary;
        }

        public void Preview(string option)
        {
            if (option == "buy")
                _tabs.SelectedTab = _buy;
            else if (option == "code")
                ShowMachineCode();
            else if (option == "config")
                FillFromConfig();
        }
    }
}
