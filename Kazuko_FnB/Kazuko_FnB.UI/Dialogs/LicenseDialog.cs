using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Trợ giúp ▸ Đăng ký bản quyền (tạm cho đợt 1 theo-kivaro; đợt 2 làm lại hẳn màn khai báo/chờ/dán key).
    /// </summary>
    internal sealed class LicenseDialog : ThemedDialog, IScreenPreview
    {
        private const int ContentWidth = 520;
        private const int ContentHeight = 236;
        private const int LabelWidth = 112;

        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _register = new TabPage("Đăng ký bản quyền");
        private readonly TabPage _buy = new TabPage("Mua key thế nào");
        private readonly TextBox _machine = new TextBox { ReadOnly = true };
        private readonly TextBox _key = new TextBox { Multiline = true, AcceptsReturn = true, ScrollBars = ScrollBars.Vertical };
        private readonly FlatButton _copy = new FlatButton { Text = "Sao chép" };
        private readonly FlatButton _load = new FlatButton { Text = "Nạp file..." };

        public LicenseDialog(UserSession session)
            : base("Đăng ký bản quyền", "Phiên bản: " + AppVersion + "     Ngày phát hành: " + ProductInfo.ReleaseDate,
                   ContentWidth + 40, ContentHeight + 180)
        {
            Text = "Đăng ký";

            CancelButton = AddButton("Đóng", null, delegate { Close(); });
            AcceptButton = AddButton("Cập nhật", "primary", delegate { DoUpdate(); });

            BuildRegisterPage();
            BuildBuyPage();
            _tabs.TabPages.Add(_register);
            _tabs.TabPages.Add(_buy);
            Body.Controls.Add(_tabs);
            // Chỉ đo được trang tab sau khi form đã nạp.
            Load += delegate { FitTabs(_tabs, _register, ContentWidth, ContentHeight); };
            Shown += delegate { _key.Focus(); };
            _machine.Text = KivaroKey.MachineCode();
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
                Text = "Trạng thái: " + LicenseGate.StatusText(),
                AutoSize = false,
                Bounds = new Rectangle(Px(12), Px(10), Px(ContentWidth - 24), Px(24))
            });

            int full = ContentWidth - LabelWidth - 24;
            AddRow("Mã máy", _machine, 44, full - 108);
            AddRow("Mã đăng ký", _key, 84, full - 108);
            _key.Height = Px(128);

            _copy.Bounds = new Rectangle(Px(ContentWidth - 12 - 100), Px(40), Px(100), Px(34));
            _copy.Radius = Px(7);
            _copy.Click += delegate { CopyMachineCode(); };
            _register.Controls.Add(_copy);

            _load.Bounds = new Rectangle(Px(ContentWidth - 12 - 100), Px(84), Px(100), Px(34));
            _load.Radius = Px(7);
            _load.Click += delegate
            {
                string code = LicenseUi.PickCodeFile(this);
                if (code != null)
                    _key.Text = code;
            };
            _register.Controls.Add(_load);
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

        private void CopyMachineCode()
        {
            string code = _machine.Text;
            if (string.IsNullOrEmpty(code))
                code = _machine.Text = KivaroKey.MachineCode();
            _machine.Focus();
            _machine.SelectAll();
            try
            {
                if (!string.IsNullOrEmpty(code))
                    Clipboard.SetText(code);
            }
            catch (ExternalException)
            {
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

        public void Preview(string option)
        {
            if (option == "buy")
                _tabs.SelectedTab = _buy;
            else if (option == "code")
                _machine.Text = KivaroKey.MachineCode();
        }
    }
}
