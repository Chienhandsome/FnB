using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest chức năng ghi chú dòng món (docs/specs/ghi-chu-dong-mon.md, GC-1..GC-3).</summary>
    public static partial class SelfTest
    {
        private static void LineNoteTests(string db)
        {
            string tag = Guid.NewGuid().ToString("N").Substring(0, 8);
            string root = "GCR" + tag, child = "GCC" + tag, hidden = "GCH" + tag;
            bool ok;
            string detail;
            try
            {
                // GC-1: đọc cây từ DB (cha-con, bỏ nút không hoạt động), bảng rỗng không lỗi.
                DbHelper.InTransaction(db, (conn, tx) =>
                {
                    DbHelper.Exec(conn, tx, "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, USERCREATEDID) VALUES (@I, @N, 30, 'A', 'selftest_gc')", "@I", root, "@N", "Ít đá " + tag);
                    DbHelper.Exec(conn, tx, "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, PARENTID, USERCREATEDID) VALUES (@I, @N, 30, 'B', @P, 'selftest_gc')", "@I", child, "@N", "Ít đường " + tag, "@P", root);
                    DbHelper.Exec(conn, tx, "INSERT INTO DGHICHUPHACHE (ID, NAME, STATUS, SORTORDER, USERCREATEDID) VALUES (@I, @N, 0, 'C', 'selftest_gc')", "@I", hidden, "@N", "Đã xóa " + tag);
                });
                List<LineNoteNode> nodes = new LineNoteRepository(db).LoadAll();
                bool hasRoot = false, hasChild = false, hasHidden = false;
                foreach (LineNoteNode n in nodes)
                {
                    if (n.Id == root) hasRoot = true;
                    if (n.Id == child && n.ParentId == root) hasChild = true;
                    if (n.Id == hidden) hasHidden = true;
                }
                ok = hasRoot && hasChild && !hasHidden;
                detail = "root=" + hasRoot + ", child=" + hasChild + ", hidden=" + hasHidden;

                // GC-2/GC-3: hộp thoại dựng cây, bấm nút điền ô, giới hạn 255, bảng rỗng ẩn cây.
                using (var dlg = new LineNoteDialog("Trà đào", "cũ", nodes))
                {
                    dlg.Show();
                    Application.DoEvents();
                    TreeNode top = null;
                    foreach (TreeNode t in dlg.NoteTree.Nodes)
                        if (((LineNoteNode)t.Tag).Id == root) top = t;
                    bool tree = top != null && top.Nodes.Count == 1;
                    dlg.NoteTree.SelectedNode = top;
                    bool clickOnly = dlg.NoteBox.Text == "cũ"; // chọn bằng code không phải thao tác chuột
                    dlg.NoteBox.Text = "x";
                    bool maxLen = dlg.NoteBox.MaxLength == LineNoteDialog.MaxNoteLength;
                    dlg.NoteBox.Text = "  ghi chú  ";
                    bool trim = dlg.Result == "ghi chú";
                    dlg.NoteBox.Text = "";
                    bool clear = dlg.Result == "";
                    ok = ok && tree && clickOnly && maxLen && trim && clear;
                    detail += "; tree=" + tree + ", keep=" + clickOnly + ", max=" + maxLen + ", trim=" + trim + ", clear=" + clear;
                }
                using (var dlg = new LineNoteDialog("Trà đào", "abc", new List<LineNoteNode>()))
                {
                    dlg.Show();
                    Application.DoEvents();
                    bool noTree = dlg.NoteTree.Parent == null && dlg.NoteBox.Text == "abc";
                    ok = ok && noTree;
                    detail += "; noTree=" + noTree;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            finally
            {
                try
                {
                    DbHelper.InTransaction(db, (conn, tx) =>
                        DbHelper.Exec(conn, tx, "DELETE FROM DGHICHUPHACHE WHERE USERCREATEDID = 'selftest_gc'"));
                }
                catch (Exception) { }
            }
            Check("GC-1..3: cây ghi chú đọc từ DB, hộp thoại điền/Trim/xóa/giới hạn 255, bảng rỗng ẩn cây", ok, detail);
        }
    }
}
