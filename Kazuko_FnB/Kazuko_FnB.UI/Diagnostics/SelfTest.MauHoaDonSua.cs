using System;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest tab Sửa mẫu (docs/specs/mau-hoa-don.md §8.3). Không mở hộp thật: dùng Msg im lặng và các móc kiểm thử.</summary>
    public static partial class SelfTest
    {
        private const string TemplateEditName = "Mẫu in bill 80mm";

        private static void MauHoaDonSuaTests(string db)
        {
            string id = null;
            byte[] original = null;
            try
            {
                id = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM STEMPLATE WHERE NAME = @N AND STATUS = 30", "@N", TemplateEditName)));
                var repo0 = new TemplateEditRepository(db);
                original = repo0.Load(id).Content;
            }
            catch (Exception ex)
            {
                Check("MHD-4: tab Sửa mẫu (chuẩn bị mẫu thử)", false, SingleLine(ex.GetType().Name + ": " + ex.Message));
                return;
            }
            string origCopy = Path.Combine(Path.GetTempPath(), "kz_mhd_orig_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".fdb");
            try
            {
                File.Copy(db, origCopy, true);
                MauHoaDonSua_LoadUpdate(db, id, original);
                MauHoaDonSua_RestoreAndClose(db, id, original, origCopy);
                MauHoaDonSua_ConfigPage(db, id);
            }
            finally
            {
                try { new TemplateEditRepository(db).Update(id, original, "selftest"); } catch (Exception) { }
                try { if (File.Exists(origCopy)) File.Delete(origCopy); } catch (Exception) { }
                DeveloperGate.Lock();
            }
        }

        private static UserSession MauHoaDonSuaSession(string db)
        {
            var s = MauHoaDonSession(db);
            DeveloperGate.UnlockForTest(s);
            return s;
        }

        // MHD-4: nạp mẫu thật vào trình thiết kế nhúng; sửa rồi Cập nhật ghi đúng mẫu đó, mẫu khác không đổi; mẫu hỏng không ghi.
        private static void MauHoaDonSua_LoadUpdate(string db, string id, byte[] original)
        {
            bool ok;
            string detail;
            try
            {
                UserSession sess = MauHoaDonSuaSession(db);
                var repo = new TemplateEditRepository(db);
                string otherId = DbHelper.Read(db, conn => DbHelper.Str(DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 ID FROM STEMPLATE WHERE STATUS = 30 AND ID <> @I", "@I", id)));
                byte[] otherBefore = repo.Load(otherId).Content;
                int rowsBefore = DbHelper.Read(db, conn => Convert.ToInt32(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM STEMPLATE")));
                using (Form host = MakeOffscreenHost())
                {
                    var view = new TemplateEditorView(sess, id, TemplateEditName) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    FastReport.Report rep = view.DesignerForTest.ActiveReport;
                    bool loaded = rep != null && rep.Pages.Count == 1 && !view.IsDirty;
                    float before = ((FastReport.ReportPage)rep.Pages[0]).LeftMargin;
                    ((FastReport.ReportPage)rep.Pages[0]).LeftMargin = before + 5f;
                    bool dirty = view.IsDirty;
                    bool updated = view.UpdateToDatabase();
                    byte[] after = repo.Load(id).Content;
                    bool changed = after != null && !BytesEqual(after, original);
                    bool bom = after != null && after.Length > 3 && after[0] == 0xEF && after[1] == 0xBB && after[2] == 0xBF;
                    bool loadable = false;
                    using (var chk = new FastReport.Report())
                    using (var ms = new MemoryStream(after))
                    {
                        chk.Load(ms);
                        loadable = chk.Pages.Count == 1 && Math.Abs(((FastReport.ReportPage)chk.Pages[0]).LeftMargin - (before + 5f)) < 0.01f;
                    }
                    Application.DoEvents();
                    bool clean = !view.IsDirty;
                    bool otherSame = BytesEqual(repo.Load(otherId).Content, otherBefore);
                    int rowsAfter = DbHelper.Read(db, conn => Convert.ToInt32(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM STEMPLATE")));
                    // Nội dung rỗng/hỏng không được ghi.
                    bool emptyRejected = !repo.Update(id, new byte[0], "selftest") && BytesEqual(repo.Load(id).Content, after);
                    // Ctrl+S / lệnh Lưu của chính trình thiết kế cũng đi vào DB (không mở hộp lưu file).
                    ((FastReport.ReportPage)view.DesignerForTest.ActiveReport.Pages[0]).LeftMargin = before + 11f;
                    view.DesignerForTest.cmdSave.Invoke();
                    Application.DoEvents();
                    bool saveCmd = false;
                    float savedMargin = -1f;
                    using (var chk2 = new FastReport.Report())
                    using (var ms2 = new MemoryStream(repo.Load(id).Content))
                    {
                        chk2.Load(ms2);
                        savedMargin = ((FastReport.ReportPage)chk2.Pages[0]).LeftMargin;
                        saveCmd = Math.Abs(savedMargin - (before + 11f)) < 0.01f && !view.IsDirty;
                    }
                    ok = loaded && dirty && updated && changed && bom && loadable && clean && otherSame && rowsBefore == rowsAfter && emptyRejected && saveCmd;
                    detail = "loaded=" + loaded + ", dirty=" + dirty + ", updated=" + updated + ", changed=" + changed + ", bom=" + bom
                        + ", loadable=" + loadable + ", clean=" + clean + ", other=" + otherSame + ", rows=" + (rowsBefore == rowsAfter) + ", empty=" + emptyRejected + ", ctrlS=" + saveCmd + " (lưu=" + savedMargin + "/" + (before + 11f) + ", dirty=" + view.IsDirty + ")";
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("MHD-4: tab Sửa mẫu: nạp mẫu thật vào trình thiết kế, Cập nhật và Lưu (Ctrl+S) của trình thiết kế ghi đúng mẫu (mẫu khác không đổi), nội dung rỗng không ghi", ok, SingleLine(detail));
        }

        // MHD-5: khôi phục mẫu gốc từ TEMPLATE.FDB thử; ID/tệp không có thì báo không đổi; đóng tab có thay đổi hỏi đúng ba lựa chọn.
        private static void MauHoaDonSua_RestoreAndClose(string db, string id, byte[] original, string origCopy)
        {
            bool ok;
            string detail;
            try
            {
                UserSession sess = MauHoaDonSuaSession(db);
                var repo = new TemplateEditRepository(db);
                repo.Update(id, original, "selftest"); // về trạng thái ban đầu
                using (Form host = MakeOffscreenHost())
                {
                    var view = new TemplateEditorView(sess, id, TemplateEditName) { Dock = DockStyle.Fill };
                    host.Controls.Add(view);
                    host.Show();
                    Application.DoEvents();
                    // Sửa, cập nhật; rồi khôi phục từ bản chép trước khi sửa (đóng vai TEMPLATE.FDB).
                    ((FastReport.ReportPage)view.DesignerForTest.ActiveReport.Pages[0]).LeftMargin += 7f;
                    bool upd = view.UpdateToDatabase();
                    view.TemplateDatabasePathOverrideForTest = origCopy;
                    view.RestoreConfirmForTest = text => false;
                    bool declined = !view.RestoreOriginal();
                    view.RestoreConfirmForTest = text => true;
                    bool restored = view.RestoreOriginal();
                    bool restoredDirty = view.IsDirty; // chưa ghi DB: so với bản đã cập nhật là khác
                    float margin = ((FastReport.ReportPage)view.DesignerForTest.ActiveReport.Pages[0]).LeftMargin;
                    bool dbStillEdited = !BytesEqual(repo.Load(id).Content, original);
                    int callsBefore = Msg.CallsForTest;
                    view.TemplateDatabasePathOverrideForTest = Path.Combine(Path.GetTempPath(), "kz_khong_ton_tai.fdb");
                    bool missing = !view.RestoreOriginal() && Msg.CallsForTest == callsBefore + 1;
                    // Đóng tab: có thay đổi thì hỏi; Hủy ở lại, Không bỏ, Có cập nhật rồi đóng.
                    int asked = 0;
                    view.CloseChoiceForTest = () => { asked++; return DialogResult.Cancel; };
                    bool stay = !view.ConfirmClose();
                    view.CloseChoiceForTest = () => { asked++; return DialogResult.No; };
                    bool discard = view.ConfirmClose();
                    view.CloseChoiceForTest = () => { asked++; return DialogResult.Yes; };
                    bool saveClose = view.ConfirmClose() && !view.IsDirty;
                    view.CloseChoiceForTest = () => { asked++; return DialogResult.Cancel; };
                    bool cleanNoAsk = view.ConfirmClose() && asked == 3;
                    ok = upd && declined && restored && restoredDirty && dbStillEdited && missing && stay && discard && saveClose && cleanNoAsk;
                    detail = "upd=" + upd + ", từchối=" + declined + ", khôiphục=" + restored + ", dirty=" + restoredDirty + ", db=" + dbStillEdited
                        + ", thiếu=" + missing + ", ở=" + stay + ", bỏ=" + discard + ", cậpnhật=" + saveClose + ", khôngthayđổi=" + cleanNoAsk + ", margin=" + margin;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            Check("MHD-5: Khôi phục mẫu gốc từ TEMPLATE.FDB (ghi DB chỉ khi Cập nhật), thiếu bản gốc thì báo; đóng tab có thay đổi hỏi Có/Không/Hủy", ok, SingleLine(detail));
        }

        // MHD-6: nút Sửa mẫu ở trang cấu hình: chỉ bật khi chọn mẫu và đã mở khóa; bấm thì hộp Cấu hình đòi mở tab đúng mẫu.
        private static void MauHoaDonSua_ConfigPage(string db, string id)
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
                    cfg.Location = new System.Drawing.Point(-20000, -20000);
                    cfg.Show();
                    Application.DoEvents();
                    int mhd = cfg.GroupsListForTest.Items.IndexOf("Mẫu hóa đơn");
                    cfg.GroupsListForTest.SelectedIndex = mhd;
                    Application.DoEvents();
                    ConfigTemplatePage page = cfg.TemplatePageForTest;
                    bool hiddenLocked = page != null && page.IsLockedForTest && !page.EditButtonForTest.Visible;
                    DeveloperGate.UnlockForTest(sess);
                    cfg.GroupsListForTest.SelectedIndex = 0;
                    Application.DoEvents();
                    cfg.GroupsListForTest.SelectedIndex = mhd;
                    Application.DoEvents();
                    page = cfg.TemplatePageForTest;
                    // Chọn đúng mẫu thử trong cây/danh sách.
                    bool selected = false;
                    foreach (System.Windows.Forms.TreeNode n in page.TreeForTest.Nodes)
                    {
                        page.TreeForTest.SelectedNode = n;
                        Application.DoEvents();
                        for (int i = 0; i < page.ListForTest.Items.Count; i++)
                            if (Convert.ToString(page.ListForTest.Items[i]) == TemplateEditName)
                            {
                                page.ListForTest.SelectedIndex = i;
                                selected = true;
                                break;
                            }
                        if (selected)
                            break;
                    }
                    Application.DoEvents();
                    bool enabledWhenSelected = selected && page.EditButtonForTest.Visible && page.EditButtonForTest.Enabled;
                    page.EditButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool requested = cfg.TemplateToEditId == id && cfg.TemplateToEditName == TemplateEditName;
                    ok = hiddenLocked && enabledWhenSelected && requested;
                    detail = "khóa ẩn=" + hiddenLocked + ", bật=" + enabledWhenSelected + ", yêu cầu=" + requested;
                }
            }
            catch (Exception ex)
            {
                ok = false;
                detail = SingleLine(ex.GetType().Name + ": " + ex.Message);
            }
            finally { DeveloperGate.Lock(); }
            Check("MHD-6: nút Sửa mẫu ẩn khi khóa, bật khi chọn mẫu, bấm thì hộp Cấu hình yêu cầu mở tab đúng mẫu", ok, SingleLine(detail));
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null)
                return a == b;
            if (a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }
    }
}
