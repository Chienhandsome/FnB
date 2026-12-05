using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Phần "Nhóm được xuất HĐĐT" dưới danh sách cửa hàng (giao-dien §2, sửa đổi 1): admin tích nhóm người dùng
    /// được Xuất/Kiểm tra lại/Gửi tiếp/Tải PDF/Lập thay thế. Áp chung mọi cửa hàng.
    /// </summary>
    internal sealed partial class EInvoiceConfigView
    {
        private readonly Panel _left = new Panel { Dock = DockStyle.Left };
        private readonly Panel _groupsBox = new Panel { Dock = DockStyle.Bottom, Tag = "surface" };
        private readonly FlowLayoutPanel _groups = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Tag = "surface" };
        private readonly FlatButton _saveGroups = new FlatButton { Text = "Lưu quyền", Tag = "primary" };

        private void BuildLeft(float s, Font font)
        {
            _left.Width = (int)(300 * s);
            _stores.Dock = DockStyle.Fill;
            _groupsBox.Height = (int)(300 * s);
            _groupsBox.Padding = new Padding((int)(10 * s), (int)(6 * s), (int)(10 * s), (int)(8 * s));

            var title = new Label
            {
                Text = "Nhóm được xuất HĐĐT",
                Dock = DockStyle.Top,
                Height = (int)(28 * s),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = EInvoiceUi.Font(10f, true),
                UseMnemonic = false
            };
            var note = new Label
            {
                Text = "Admin luôn được. Không chọn nhóm nào = chỉ admin.",
                Dock = DockStyle.Top,
                Height = (int)(36 * s),
                Font = EInvoiceUi.Font(9f),
                Tag = "muted",
                UseMnemonic = false
            };
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = (int)(46 * s), Tag = "surface" };
            _saveGroups.Font = font;
            _saveGroups.SetBounds(0, (int)(6 * s), (int)(130 * s), (int)(36 * s));
            _saveGroups.Click += delegate { SaveGroups(); };
            bottom.Controls.Add(_saveGroups);
            _groups.Font = font;

            _groupsBox.Controls.Add(_groups);
            _groupsBox.Controls.Add(bottom);
            _groupsBox.Controls.Add(note);
            _groupsBox.Controls.Add(title);
            _groups.BringToFront();
            _buttons.Add(_saveGroups);

            _left.Controls.Add(_stores);
            _left.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = Math.Max(1, (int)s), Tag = "border" });
            _left.Controls.Add(_groupsBox);
            _stores.BringToFront();
        }

        private void LoadGroups()
        {
            if (_service == null)
                return;
            try
            {
                List<GroupRow> all = _service.ListUserGroups();
                HashSet<string> allowed = new HashSet<string>(_service.LoadAllowedGroups(), StringComparer.OrdinalIgnoreCase);
                _groups.SuspendLayout();
                foreach (Control c in _groups.Controls.Cast<Control>().ToList())
                    c.Dispose();
                foreach (GroupRow g in all)
                    _groups.Controls.Add(new ThemedCheckBox
                    {
                        Text = g.Name,
                        Tag = g,
                        Checked = allowed.Contains(g.Id),
                        AutoSize = true,
                        Font = _groups.Font,
                        Margin = new Padding(0, 2, 0, 2)
                    });
                _groups.ResumeLayout();
                ThemeApplier.Apply(_groups, Theme.ThemeManager.Current);
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không đọc được nhóm người dùng: " + ex.Message);
            }
        }

        private void SaveGroups()
        {
            if (_service == null)
                return;
            try
            {
                _service.SaveAllowedGroups(_groups.Controls.OfType<ThemedCheckBox>().Where(c => c.Checked).Select(c => ((GroupRow)c.Tag).Id), _session);
                Msg.Info(FindForm(), "Đã lưu nhóm được xuất hóa đơn điện tử.");
            }
            catch (Exception ex)
            {
                Msg.Warning(FindForm(), ex.Message);
            }
            LoadGroups();
        }

        /// <summary>Viền ngăn trong khung trái tô theo token.</summary>
        private void ApplyLeftTheme(Theme.ThemeTokens t)
        {
            foreach (Control c in _left.Controls)
                if (c is Panel && (c.Tag as string) == "border")
                    c.BackColor = Draw.StrongBorder(t);
            _groups.BackColor = t.Surface;
        }
    }
}
