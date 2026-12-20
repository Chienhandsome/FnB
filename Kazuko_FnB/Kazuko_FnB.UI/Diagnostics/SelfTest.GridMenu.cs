using System;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest menu chuột phải mặc định của mọi bảng (<see cref="GridContextMenu"/>): bảng thường có menu 6 mục,
    /// bảng đã có menu riêng (ContextMenuStrip hoặc mở tay ở MouseDown) không bị hiện thêm menu thứ hai, chuột trái không mở gì.
    /// </summary>
    public static partial class SelfTest
    {
        private static void GridMenuTests(string db)
        {
            using (var form = new Form())
            {
                var plain = MakeMenuTestGrid(form, 0);
                var native = MakeMenuTestGrid(form, 1);
                var manual = MakeMenuTestGrid(form, 2);

                var nativeMenu = new ThemedContextMenu();
                nativeMenu.AddItem("Riêng", null);
                native.ContextMenuStrip = nativeMenu;

                var manualMenu = new ThemedContextMenu();
                manualMenu.AddItem("Riêng tay", null);
                manual.MouseDown += delegate (object s, MouseEventArgs e)
                {
                    if (e.Button == MouseButtons.Right)
                        manualMenu.Show(manual, e.Location);
                };

                ThemeTokens t = ThemeManager.Current;
                ThemeApplier.ApplyGrid(plain, t);
                ThemeApplier.ApplyGrid(native, t);
                ThemeApplier.ApplyGrid(manual, t);
                ThemeApplier.ApplyGrid(plain, t); // đổi theme gọi lại: không được gắn lần hai
                ShowDialogOffscreen(form);

                try
                {
                    int before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Left);
                    Check("Menu bảng mặc định: chuột trái không mở menu", ThemedContextMenu.OpeningCount == before,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Right);
                    ThemedContextMenu def = GridContextMenu.DefaultMenuForTest(plain);
                    string[] texts = def == null ? new string[0] : MenuTexts(def);
                    Check("Menu bảng mặc định: chuột phải bảng thường mở đúng 1 menu đủ 6 mục",
                        ThemedContextMenu.OpeningCount - before == 1 && def != null && texts.Length == 6
                        && texts[0] == "Sao chép ô" && texts[1] == "Sao chép dòng" && texts[2] == "Tự động dãn cột"
                        && texts[3] == "Cột hiển thị" && texts[4] == "Xuất dữ liệu Excel" && texts[5] == "In danh sách",
                        "delta=" + (ThemedContextMenu.OpeningCount - before) + ", items=" + string.Join("|", texts));
                    CloseMenu(def);

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Right);
                    Check("Menu bảng mặc định: chuột phải lần hai vẫn đúng 1 menu (không gắn trùng)",
                        ThemedContextMenu.OpeningCount - before == 1, "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(GridContextMenu.DefaultMenuForTest(plain));

                    // Bảng có ContextMenuStrip riêng: WinForms mở đúng menu đó (1 lần); menu mặc định phải im.
                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(native, MouseButtons.Right);
                    Check("Menu bảng mặc định: bảng có ContextMenuStrip riêng chỉ mở menu riêng, không thêm menu mặc định",
                        ThemedContextMenu.OpeningCount - before == 1 && GridContextMenu.DefaultMenuForTest(native) == null,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(nativeMenu);

                    // Bảng màn tự mở menu ở MouseDown: đúng 1 menu (của màn), không thêm menu mặc định.
                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(manual, MouseButtons.Right);
                    Check("Menu bảng mặc định: bảng tự mở menu ở MouseDown chỉ có 1 menu, không hiện thêm menu mặc định",
                        ThemedContextMenu.OpeningCount - before == 1 && GridContextMenu.DefaultMenuForTest(manual) == null,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(manualMenu);
                }
                finally
                {
                    form.Close();
                }
            }
        }

        private static DataGridView MakeMenuTestGrid(Form host, int index)
        {
            var g = new DataGridView
            {
                Location = new Point(10, 10 + index * 160),
                Size = new Size(300, 140),
                AllowUserToAddRows = false,
                ReadOnly = true
            };
            g.Columns.Add("a", "Cột A");
            g.Columns.Add("b", "Cột B");
            g.Rows.Add("1", "x");
            g.Rows.Add("2", "y");
            host.Controls.Add(g);
            host.ClientSize = new Size(340, 520);
            return g;
        }

        // Gửi thông điệp chuột thật vào bảng (qua vòng thông điệp, có cả bộ lọc thông điệp lẫn WM_CONTEXTMENU).
        private static void SimulateGridClick(DataGridView grid, MouseButtons button)
        {
            bool right = button == MouseButtons.Right;
            IntPtr lParam = (IntPtr)((40 << 16) | 40);
            PostMessage(grid.Handle, right ? 0x0204 : 0x0201, (IntPtr)(right ? 0x0002 : 0x0001), lParam);
            PostMessage(grid.Handle, right ? 0x0205 : 0x0202, IntPtr.Zero, lParam);
            // Menu mặc định mở qua BeginInvoke: bơm thông điệp đủ lần cho nó chạy.
            for (int i = 0; i < 8; i++)
                Application.DoEvents();
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static string[] MenuTexts(ContextMenuStrip menu)
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (ToolStripItem it in menu.Items)
            {
                if (it is ToolStripMenuItem)
                    list.Add(it.Text);
            }
            return list.ToArray();
        }

        private static void CloseMenu(ContextMenuStrip menu)
        {
            if (menu != null && menu.Visible)
                menu.Close();
            Application.DoEvents();
        }
    }
}
