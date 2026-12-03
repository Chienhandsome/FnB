using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest tiêu chí D4 (DetailGridMenu: tắt Tìm kiếm, mở hộp Thuộc tính) và các hàm phụ trợ.</summary>
    public static partial class SelfTest
    {
        private static void Dem0412_TestD4_DetailGridMenuProperties(string db, string tag)
        {
            string creatorId = DbHelper.NewId();
            string modifierId = DbHelper.NewId();
            string areaId = DbHelper.NewId();
            string roomId = DbHelper.NewId();
            string bookingId = DbHelper.NewId();
            DateTime createdAt = new DateTime(2026, 3, 15, 9, 30, 0);
            DateTime modifiedAt = new DateTime(2026, 3, 16, 15, 45, 0);
            string creatorName = "Người tạo D4 " + tag;
            string modifierName = "Người sửa D4 " + tag;

            try
            {
                BookingExec(db, "INSERT INTO SUSER (ID, NAME, USERNAME, ISADMIN, STATUS, USERCREATEDID) VALUES (@I, @N, @U, 0, 30, 'selftest')",
                    "@I", creatorId, "@N", creatorName, "@U", "d4_c_" + tag);
                BookingExec(db, "INSERT INTO SUSER (ID, NAME, USERNAME, ISADMIN, STATUS, USERCREATEDID) VALUES (@I, @N, @U, 0, 30, 'selftest')",
                    "@I", modifierId, "@N", modifierName, "@U", "d4_m_" + tag);
                BookingExec(db, "INSERT INTO DKHUVUC (ID, NAME, STATUS, USERCREATEDID) VALUES (@I, @N, 30, 'selftest')",
                    "@I", areaId, "@N", "KV D4 " + tag);
                BookingExec(db, "INSERT INTO DBAN (ID, NAME, DKHUVUCID, STATUS, USERCREATEDID) VALUES (@I, @N, @A, 30, 'selftest')",
                    "@I", roomId, "@N", "Bàn D4 " + tag, "@A", areaId);
                BookingExec(db,
                    "INSERT INTO TDATHANG (ID, NAME, NGAY, GIODAT, TENKHACH, DBANID, STATUS, USERCREATEDID, TIMECREATED, USERMODIFIEDID, TIMEMODIFIED) " +
                    "VALUES (@I, @N, @D, @D, 'Khách D4', @R, 30, @UC, @TC, @UM, @TM)",
                    "@I", bookingId, "@N", "DH-D4-" + tag, "@D", createdAt.Date, "@R", roomId,
                    "@UC", creatorId, "@TC", createdAt, "@UM", modifierId, "@TM", modifiedAt);

                bool whitelistOk = RecordAuditRepository.IsSupportedTable("TDONHANG")
                    && RecordAuditRepository.IsSupportedTable("TDONHANGCHITIET")
                    && RecordAuditRepository.IsSupportedTable("TDATHANG")
                    && !RecordAuditRepository.IsSupportedTable("TDONHANG; DROP TABLE X");

                bool searchDisabled = false;
                bool emptyPropsDisabled = false;
                bool cellPropsEnabled = false;
                bool dialogContentOk = false;
                string detail = "";

                using (var hostForm = new Form
                {
                    StartPosition = FormStartPosition.Manual,
                    ShowInTaskbar = false,
                    Location = new Point(-20000, -20000),
                    ClientSize = new Size(760, 360)
                })
                {
                    var tabs = new ThemedTabControl { Dock = DockStyle.Fill };
                    hostForm.Controls.Add(tabs);
                    var host = new DetailTabsHost(tabs, db, "DBAN", hostForm);
                    host.Attach();
                    hostForm.Show();
                    host.ShowMaster(roomId);
                    Application.DoEvents();

                    for (int i = 0; i < tabs.TabPages.Count; i++)
                    {
                        if (tabs.TabPages[i].Text == "Đặt hàng")
                        {
                            tabs.SelectedIndex = i;
                            break;
                        }
                    }
                    Application.DoEvents();

                    DataGridView grid = host.FindTabGridForTest("Đặt hàng");
                    ThemedContextMenu menu = host.FindTabMenuForTest("Đặt hàng");

                    if (grid != null && menu != null && grid.Rows.Count >= 1)
                    {
                        // 1. Nháy phải vùng trống dưới dòng dữ liệu -> Tìm kiếm tắt, Thuộc tính tắt.
                        InvokeRightMouseDown(grid, grid.ClientSize.Width - 10, grid.ClientSize.Height - 10);
                        Application.DoEvents();
                        ToolStripMenuItem miSearch = FindMenuItem(menu, "Tìm kiếm...");
                        ToolStripMenuItem miProps = FindMenuItem(menu, "Thuộc tính");
                        searchDisabled = miSearch != null && !miSearch.Enabled;
                        emptyPropsDisabled = miProps != null && !miProps.Enabled;
                        menu.Close();
                        Application.DoEvents();

                        // 2. Nháy phải vào ô (0, 0) -> Tìm kiếm vẫn tắt, Thuộc tính bật và mở hộp Thuộc tính khớp dữ liệu.
                        Rectangle cellRect = grid.GetCellDisplayRectangle(0, 0, false);
                        int cx = cellRect.Left + Math.Max(4, cellRect.Width / 2);
                        int cy = cellRect.Top + Math.Max(4, cellRect.Height / 2);
                        InvokeRightMouseDown(grid, cx, cy);
                        Application.DoEvents();
                        searchDisabled = searchDisabled && miSearch != null && !miSearch.Enabled;
                        cellPropsEnabled = miProps != null && miProps.Enabled;

                        string capHeader = null, capCreated = null, capCreatedBy = null, capModified = null, capModifiedBy = null;
                        int btnCount = 0;
                        bool hasExitBtn = false, hasRefBtn = false;
                        DetailGridMenu.BeforeShowPropertiesForTest = delegate (RecordPropertiesDialog dlg)
                        {
                            capHeader = dlg.HeaderText;
                            capCreated = dlg.CreatedText;
                            capCreatedBy = dlg.CreatedByText;
                            capModified = dlg.ModifiedText;
                            capModifiedBy = dlg.ModifiedByText;
                            var buttons = new List<Control>();
                            CollectAllButtons(dlg, buttons);
                            btnCount = buttons.Count;
                            foreach (Control b in buttons)
                            {
                                if (b.Text == "Thoát") hasExitBtn = true;
                                if ((b.Text ?? "").IndexOf("tham chiếu", StringComparison.OrdinalIgnoreCase) >= 0) hasRefBtn = true;
                            }
                            return false;
                        };
                        try
                        {
                            miProps.PerformClick();
                        }
                        finally
                        {
                            DetailGridMenu.BeforeShowPropertiesForTest = null;
                            menu.Close();
                        }

                        dialogContentOk = capHeader == "Thông tin Đặt hàng :"
                            && capCreated == RecordPropertiesDialog.FormatAuditTime(createdAt)
                            && capCreatedBy == creatorName
                            && capModified == RecordPropertiesDialog.FormatAuditTime(modifiedAt)
                            && capModifiedBy == modifierName
                            && btnCount == 1 && hasExitBtn && !hasRefBtn;
                        detail = "wl=" + whitelistOk + ", searchOff=" + searchDisabled + ", emptyOff=" + emptyPropsDisabled
                            + ", cellOn=" + cellPropsEnabled + ", header=" + (capHeader ?? "null")
                            + ", btns=" + btnCount + ", refBtn=" + hasRefBtn;
                    }
                    else
                    {
                        detail = "gridOrMenuMissing rows=" + (grid == null ? -1 : grid.Rows.Count);
                    }
                    hostForm.Close();
                }

                Check("D4 DetailGridMenu: tắt Tìm kiếm, Thuộc tính chỉ bật trên ô dữ liệu, mở hộp Thuộc tính đúng 4 dòng kiểm toán & chỉ 1 nút Thoát",
                    whitelistOk && searchDisabled && emptyPropsDisabled && cellPropsEnabled && dialogContentOk, SingleLine(detail));
            }
            finally
            {
                BookingExec(db, "DELETE FROM TDATHANG WHERE ID = @I", "@I", bookingId);
                BookingExec(db, "DELETE FROM DBAN WHERE ID = @I", "@I", roomId);
                BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @I", "@I", areaId);
                BookingExec(db, "DELETE FROM SUSER WHERE ID IN (@A, @B)", "@A", creatorId, "@B", modifierId);
            }
        }

        private static ToolStripMenuItem FindMenuItem(ContextMenuStrip menu, string text)
        {
            if (menu == null)
                return null;
            foreach (ToolStripItem item in menu.Items)
            {
                var mi = item as ToolStripMenuItem;
                if (mi != null && string.Equals(mi.Text, text, StringComparison.Ordinal))
                    return mi;
            }
            return null;
        }

        private static bool MenuHasPrintShortcut(ContextMenuStrip menu)
        {
            if (menu == null)
                return false;
            foreach (ToolStripItem item in menu.Items)
            {
                string text = item.Text ?? "";
                if (text.IndexOf("Ctrl+P", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(text.Trim(), "In", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static TreeNode FindTreeNodeByText(TreeNodeCollection nodes, string text)
        {
            if (nodes == null)
                return null;
            foreach (TreeNode n in nodes)
            {
                if (string.Equals(n.Text, text, StringComparison.Ordinal))
                    return n;
                TreeNode found = FindTreeNodeByText(n.Nodes, text);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static void InvokeRightMouseDown(Control ctrl, int x, int y)
        {
            MethodInfo m = typeof(Control).GetMethod("OnMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null)
                m.Invoke(ctrl, new object[] { new MouseEventArgs(MouseButtons.Right, 1, x, y, 0) });
        }
    }
}
