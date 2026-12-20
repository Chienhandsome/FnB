using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest menu chuột phải mặc định của mọi cây (<see cref="TreeContextMenu"/>): cây thường có menu 3 mục,
    /// cây đã có menu riêng (ContextMenuStrip hoặc mở tay ở MouseDown) không bị hiện thêm menu thứ hai, chuột trái không mở gì.
    /// </summary>
    public static partial class SelfTest
    {
        private static void TreeMenuTests(string db)
        {
            using (var form = new Form())
            {
                TreeView plain = MakeMenuTestTree(form, 0);
                TreeView native = MakeMenuTestTree(form, 1);
                TreeView manual = MakeMenuTestTree(form, 2);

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
                ThemeApplier.Apply(form, t);
                ThemeApplier.Apply(form, t); // đổi theme gọi lại: không được gắn lần hai
                ShowDialogOffscreen(form);

                try
                {
                    int before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Left);
                    Check("Menu cây mặc định: chuột trái không mở menu", ThemedContextMenu.OpeningCount == before,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Right);
                    ThemedContextMenu def = TreeContextMenu.DefaultMenuForTest(plain);
                    string[] texts = def == null ? new string[0] : MenuTexts(def);
                    Check("Menu cây mặc định: chuột phải cây thường mở đúng 1 menu đủ 3 mục",
                        ThemedContextMenu.OpeningCount - before == 1 && texts.Length == 3
                        && texts[0] == "Sao chép tên nhánh" && texts[1] == "Mở rộng tất cả" && texts[2] == "Thu gọn tất cả",
                        "delta=" + (ThemedContextMenu.OpeningCount - before) + ", items=" + string.Join("|", texts));
                    CloseMenu(def);

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(plain, MouseButtons.Right);
                    Check("Menu cây mặc định: chuột phải lần hai vẫn đúng 1 menu (không gắn trùng)",
                        ThemedContextMenu.OpeningCount - before == 1, "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(TreeContextMenu.DefaultMenuForTest(plain));

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(native, MouseButtons.Right);
                    // TreeView gốc của Windows tự xử lý chuột phải (NM_RCLICK) nên thông điệp giả có thể không sinh WM_CONTEXTMENU:
                    // chấp nhận 0 hoặc 1 menu riêng, điều bắt buộc là menu mặc định không được hiện thêm.
                    Check("Menu cây mặc định: cây có ContextMenuStrip riêng không bị hiện thêm menu mặc định",
                        ThemedContextMenu.OpeningCount - before <= 1 && TreeContextMenu.DefaultMenuForTest(native) == null,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(nativeMenu);

                    before = ThemedContextMenu.OpeningCount;
                    SimulateGridClick(manual, MouseButtons.Right);
                    Check("Menu cây mặc định: cây tự mở menu ở MouseDown chỉ có 1 menu, không hiện thêm menu mặc định",
                        ThemedContextMenu.OpeningCount - before == 1 && TreeContextMenu.DefaultMenuForTest(manual) == null,
                        "delta=" + (ThemedContextMenu.OpeningCount - before));
                    CloseMenu(manualMenu);
                }
                finally
                {
                    form.Close();
                }
            }
        }

        private static TreeView MakeMenuTestTree(Form host, int index)
        {
            var tv = new TreeView { Location = new Point(10, 10 + index * 160), Size = new Size(300, 140) };
            TreeNode root = tv.Nodes.Add("Gốc");
            root.Nodes.Add("Con 1");
            root.Nodes.Add("Con 2");
            host.Controls.Add(tv);
            host.ClientSize = new Size(340, 520);
            return tv;
        }
    }
}
