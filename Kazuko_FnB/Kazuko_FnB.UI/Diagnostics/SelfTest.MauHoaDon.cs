using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest tab "Mẫu hóa đơn" đợt 1 (docs/specs/mau-hoa-don.md §6). Selftest không chứa mật khẩu thật:
    /// mở khóa thành công kiểm qua DeveloperGate.UnlockForTest; mật khẩu sai kiểm trực tiếp.
    /// </summary>
    public static partial class SelfTest
    {
        private static readonly string[] MauHoaDonExpectedFolders =
        {
            "Mẫu cơ bản", "Chuyển bàn", "Phiếu xuất kho", "Thống kê", "Phiếu nhập kho", "Tồn quỹ", "Hóa đơn bán hàng",
            "Thống kê mặt hàng bán", "Phiếu thu", "Phiếu kiểm kê", "Phiếu chi", "In chế biến", "Phiếu chuyển kho",
            "Thống kê doanh thu", "Tồn kho", "Đặt hàng", "Mặt hàng", "Báo giá", "Bảng lương"
        };

        private static UserSession MauHoaDonSession(string db)
        {
            return new UserSession
            {
                UserId = "selftest_mhd",
                UserName = "selftest_mhd",
                DisplayName = "Selftest MHD",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
        }

        private static void MauHoaDonTests(string db)
        {
            MauHoaDon_Locked(db);
            MauHoaDon_Tree(db);
            MauHoaDon_SessionAndDialog(db);
        }

        // MHD-1: khóa lúc mở; sai mật khẩu vẫn khóa, báo lỗi, xóa ô; hàm Verify từ chối chuỗi rỗng/sai.
        private static void MauHoaDon_Locked(string db)
        {
            bool ok;
            string detail;
            try
            {
                DeveloperGate.Lock();
                UserSession sess = MauHoaDonSession(db);
                using (Form host = MakeOffscreenHost())
                {
                    var page = new ConfigTemplatePage(sess, 600, 400);
                    host.Controls.Add(page);
                    host.Show();
                    Application.DoEvents();
                    bool lockedAtStart = page.IsLockedForTest && page.TreeForTest.Nodes.Count == 0 && page.UnlockButtonForTest.Visible;
                    page.TryUnlockForTest("sai-mat-khau");
                    bool stillLocked = page.IsLockedForTest && page.ErrorTextForTest == "Mật khẩu không đúng."
                        && page.PasswordBoxForTest.Text == "" && !DeveloperGate.IsUnlocked(sess);
                    page.TryUnlockForTest("");
                    bool emptyRejected = page.IsLockedForTest && !DeveloperGate.Verify("") && !DeveloperGate.Verify("sai");
                    ok = lockedAtStart && stillLocked && emptyRejected;
                    detail = "start=" + lockedAtStart + ", sai=" + stillLocked + ", rỗng=" + emptyRejected;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("MHD-1: tab Mẫu hóa đơn khóa lúc mở; mật khẩu sai/rỗng vẫn khóa, báo lỗi, xóa ô nhập", ok, SingleLine(detail));
        }

        // MHD-2: sau khi mở khóa: đúng 19 thư mục theo thứ tự spec, Mẫu cơ bản có 3 mẫu, mẫu STATUS <> 30 không hiện, DB không đổi.
        private static void MauHoaDon_Tree(string db)
        {
            bool ok;
            string detail;
            try
            {
                UserSession sess = MauHoaDonSession(db);
                int rowsBefore = DbHelper.Read(db, conn => Convert.ToInt32(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM STEMPLATE")));
                DeveloperGate.UnlockForTest(sess);
                using (Form host = MakeOffscreenHost())
                {
                    var page = new ConfigTemplatePage(sess, 700, 420);
                    host.Controls.Add(page);
                    host.Show();
                    Application.DoEvents();
                    var names = new List<string>();
                    foreach (TreeNode n in page.TreeForTest.Nodes)
                        names.Add(n.Text);
                    bool order = names.Count == MauHoaDonExpectedFolders.Length;
                    for (int i = 0; order && i < names.Count; i++)
                        order = names[i] == MauHoaDonExpectedFolders[i];
                    bool firstSelected = page.TreeForTest.SelectedNode != null && page.TreeForTest.SelectedNode.Text == "Mẫu cơ bản";
                    var baseItems = new List<string>();
                    foreach (object o in page.ListForTest.Items)
                        baseItems.Add(Convert.ToString(o));
                    bool basic = baseItems.Count == 3 && baseItems[0] == "Mẫu 80" && baseItems[1] == "Mẫu A4 nằm ngang" && baseItems[2] == "Mẫu A4 thẳng đứng";
                    bool hidden = true;
                    foreach (TemplateFolderRow f in page.FoldersForTest)
                        foreach (TemplateRow t in f.Templates)
                            if (t.Name.StartsWith("Bao gia 54mm", StringComparison.Ordinal))
                                hidden = false;
                    // Chọn thư mục "Hóa đơn bán hàng": 10 mẫu theo tên.
                    TreeNode hd = null;
                    foreach (TreeNode n in page.TreeForTest.Nodes)
                        if (n.Text == "Hóa đơn bán hàng")
                            hd = n;
                    if (hd != null)
                        page.TreeForTest.SelectedNode = hd;
                    Application.DoEvents();
                    bool hdCount = hd != null && page.ListForTest.Items.Count == 10;
                    int rowsAfter = DbHelper.Read(db, conn => Convert.ToInt32(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM STEMPLATE")));
                    ok = order && firstSelected && basic && hidden && hdCount && rowsBefore == rowsAfter;
                    detail = "folders=" + names.Count + ", order=" + order + ", cb=" + basic + ", ẩn=" + hidden + ", hd=" + hdCount + ", db=" + (rowsBefore == rowsAfter);
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            finally { DeveloperGate.Lock(); }
            Check("MHD-2: mở khóa: 19 thư mục đúng thứ tự, Mẫu cơ bản 3 mẫu, mẫu STATUS<>30 ẩn, chọn thư mục đổi danh sách, DB không đổi", ok, SingleLine(detail));
        }

        // MHD-3: nhóm nằm sau "In HĐ và in chế biến" trong hộp Cấu hình; mở lại trong cùng phiên không hỏi lại; phiên mới thì khóa.
        private static void MauHoaDon_SessionAndDialog(string db)
        {
            bool ok;
            string detail;
            try
            {
                DeveloperGate.Lock();
                UserSession sess = MauHoaDonSession(db);
                using (var cfg = new ConfigDialog(sess))
                {
                    cfg.StartPosition = FormStartPosition.Manual;
                    cfg.ShowInTaskbar = false;
                    cfg.Location = new Point(-20000, -20000);
                    cfg.Show();
                    Application.DoEvents();
                    int inHd = cfg.GroupsListForTest.Items.IndexOf("In HĐ và in chế biến");
                    int mhd = cfg.GroupsListForTest.Items.IndexOf("Mẫu hóa đơn");
                    bool position = inHd >= 0 && mhd == inHd + 1;
                    cfg.GroupsListForTest.SelectedIndex = mhd;
                    Application.DoEvents();
                    bool lockedInDialog = cfg.TemplatePageForTest != null && cfg.TemplatePageForTest.IsLockedForTest;
                    DeveloperGate.UnlockForTest(sess);
                    cfg.GroupsListForTest.SelectedIndex = 0;
                    Application.DoEvents();
                    cfg.GroupsListForTest.SelectedIndex = mhd;
                    Application.DoEvents();
                    bool reopenFree = cfg.TemplatePageForTest != null && !cfg.TemplatePageForTest.IsLockedForTest
                        && cfg.TemplatePageForTest.TreeForTest.Nodes.Count == MauHoaDonExpectedFolders.Length;
                    UserSession other = MauHoaDonSession(db);
                    bool newSessionLocked = !DeveloperGate.IsUnlocked(other) && DeveloperGate.IsUnlocked(sess);
                    DeveloperGate.Lock();
                    ok = position && lockedInDialog && reopenFree && newSessionLocked && !DeveloperGate.IsUnlocked(sess);
                    detail = "vịtrí=" + position + ", khóa=" + lockedInDialog + ", mởlại=" + reopenFree + ", phiênmới=" + newSessionLocked;
                    cfg.Close();
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            finally { DeveloperGate.Lock(); }
            Check("MHD-3: nhóm Mẫu hóa đơn sau In HĐ và in chế biến; mở lại cùng phiên không hỏi lại; phiên mới khóa lại", ok, SingleLine(detail));
        }
    }
}
