using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>Kiểm thử 4 mục spec docs/specs/viec-nhe-15-12.md.</summary>
        private static void ViecNhe1512Tests(string db)
        {
            UserSession session = CreateReportB0AdminSession(db);
            UserSession prevSession = AppSession.Current;
            ThemeTokens prevTheme = ThemeManager.Current;
            AppSession.Current = session;
            try
            {
                ViecNhe1512_QuickAddCrossArea(db, session);
                ViecNhe1512_ServiceOrderHeader(session);
                ViecNhe1512_SalesManageActionColumn(session);
                ViecNhe1512_OrangeThemePrimary();
            }
            finally
            {
                AppSession.Current = prevSession;
                if (prevTheme != null && !ReferenceEquals(ThemeManager.Current, prevTheme))
                    ThemeManager.Apply(prevTheme);
            }
        }

        private static void ViecNhe1512_QuickAddCrossArea(string db, UserSession session)
        {
            // Luật thuần: khác khu vực trùng tên → hợp lệ; cùng khu vực trùng tên → báo.
            var diffArea = new List<QuickAddRequest>
            {
                new QuickAddRequest { AreaId = "A1", Names = new List<string> { "Bàn 1", "Bàn 2" } },
                new QuickAddRequest { AreaId = "A2", Names = new List<string> { "Bàn 1", "Bàn 2" } }
            };
            var sameArea = new List<QuickAddRequest>
            {
                new QuickAddRequest { AreaId = "A1", Names = new List<string> { "Bàn 1", "Bàn 2" } },
                new QuickAddRequest { AreaId = "A1", Names = new List<string> { "bàn 1" } }
            };
            string dupDiff = RoomRules.FindBatchDuplicate(diffArea);
            string dupSame = RoomRules.FindBatchDuplicate(sameArea);
            Check("Việc nhẹ 15/12 [Mục 1 - Luật]: FindBatchDuplicate cho phép trùng khác khu vực, chặn trùng cùng khu vực",
                dupDiff == null && string.Equals(dupSame, "bàn 1", StringComparison.OrdinalIgnoreCase),
                "diff=" + (dupDiff ?? "null") + ", same=" + (dupSame ?? "null"));

            // UI thật QuickAddRoomDialog + DB thật: 2 khu vực cùng sinh "Bàn 1".."Bàn 5" lưu được 10 bàn; cùng khu vực trùng thì báo.
            var areaRepo = new AreaRepository(db);
            var roomRepo = new RoomRepository(db);
            string area1Id = null;
            string area2Id = null;
            try
            {
                AreaRow a1 = AreaRow.NewDefault();
                a1.Name = "ST1512 TANG 1";
                AreaSaveResult s1 = areaRepo.Save(a1, new List<PriceAssignment>(), new List<string>(), new List<AreaDefaultItem>(), "selftest");
                area1Id = s1.SavedId;

                AreaRow a2 = AreaRow.NewDefault();
                a2.Name = "ST1512 TANG 2";
                AreaSaveResult s2 = areaRepo.Save(a2, new List<PriceAssignment>(), new List<string>(), new List<AreaDefaultItem>(), "selftest");
                area2Id = s2.SavedId;

                if (!s1.Ok || !s2.Ok || area1Id == null || area2Id == null)
                {
                    Check("Việc nhẹ 15/12 [Mục 1 - UI]: tạo khu vực thử cho QuickAddRoomDialog", false,
                        (s1.ErrorMessage ?? "") + " " + (s2.ErrorMessage ?? ""));
                    return;
                }

                int createdTwoAreas = 0;
                using (var dlg = new QuickAddRoomDialog(session))
                {
                    dlg.StartPosition = FormStartPosition.Manual;
                    dlg.Location = new Point(-20000, -20000);
                    dlg.Show();
                    Application.DoEvents();
                    DataGridView grid = dlg.GridForTest;
                    foreach (DataGridViewRow row in grid.Rows)
                    {
                        string tag = row.Tag as string;
                        if (tag == area1Id || tag == area2Id)
                        {
                            row.Cells["colFrom"].Value = "1";
                            row.Cells["colTo"].Value = "5";
                            row.Cells["colPrefix"].Value = "Bàn ";
                        }
                    }
                    dlg.DigitLengthBoxForTest.Value = 1m;
                    dlg.RunButtonForTest.PerformClick();
                    Application.DoEvents();
                    createdTwoAreas = dlg.CreatedCount;
                    dlg.Close();
                }

                List<RoomRow> allRooms = roomRepo.LoadRooms();
                int inA1 = allRooms.FindAll(r => r.AreaId == area1Id).Count;
                int inA2 = allRooms.FindAll(r => r.AreaId == area2Id).Count;
                bool bothHaveBan1 = allRooms.Exists(r => r.AreaId == area1Id && r.Name == "Bàn1")
                    && allRooms.Exists(r => r.AreaId == area2Id && r.Name == "Bàn1");
                Check("Việc nhẹ 15/12 [Mục 1 - UI]: QuickAddRoomDialog sinh 'Bàn 1'..'Bàn 5' cho 2 khu vực lưu được cả 10 bàn",
                    createdTwoAreas == 10 && inA1 == 5 && inA2 == 5 && bothHaveBan1,
                    "created=" + createdTwoAreas + ", a1=" + inA1 + ", a2=" + inA2 + ", ban1=" + bothHaveBan1);

                int createdDup = -1;
                string dupWarning = null;
                using (var dlgDup = new QuickAddRoomDialog(session))
                {
                    dlgDup.StartPosition = FormStartPosition.Manual;
                    dlgDup.Location = new Point(-20000, -20000);
                    dlgDup.Show();
                    Application.DoEvents();
                    DataGridView grid = dlgDup.GridForTest;
                    foreach (DataGridViewRow row in grid.Rows)
                    {
                        if (string.Equals(row.Tag as string, area1Id, StringComparison.Ordinal))
                        {
                            row.Cells["colFrom"].Value = "1";
                            row.Cells["colTo"].Value = "2";
                            row.Cells["colPrefix"].Value = "T1-";
                            break;
                        }
                    }
                    int extra = grid.Rows.Add("ST1512 TANG 1", "1", "2", "T1-", "");
                    grid.Rows[extra].Tag = area1Id;
                    dlgDup.DigitLengthBoxForTest.Value = 1m;
                    Msg.LastTextForTest = null;
                    dlgDup.RunButtonForTest.PerformClick();
                    Application.DoEvents();
                    createdDup = dlgDup.CreatedCount;
                    dupWarning = Msg.LastTextForTest;
                    dlgDup.Close();
                }

                int inA1AfterDup = roomRepo.LoadRooms().FindAll(r => r.AreaId == area1Id).Count;
                Check("Việc nhẹ 15/12 [Mục 1 - UI]: QuickAddRoomDialog cùng khu vực sinh trùng thì báo QuickAddDuplicate và không lưu",
                    createdDup == 0 && dupWarning == RoomText.QuickAddDuplicate("T1-1") && inA1AfterDup == 5,
                    "created=" + createdDup + ", a1After=" + inA1AfterDup + ", msg=" + (dupWarning ?? ""));
            }
            finally
            {
                if (area1Id != null)
                {
                    BookingExec(db, "DELETE FROM DBAN WHERE DKHUVUCID = @A", "@A", area1Id);
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @A", "@A", area1Id);
                }
                if (area2Id != null)
                {
                    BookingExec(db, "DELETE FROM DBAN WHERE DKHUVUCID = @A", "@A", area2Id);
                    BookingExec(db, "DELETE FROM DKHUVUC WHERE ID = @A", "@A", area2Id);
                }
            }
        }

        private static void ViecNhe1512_ServiceOrderHeader(UserSession session)
        {
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1366, 720);
                var view = new ServiceOrderView(session) { Dock = DockStyle.Fill, SuppressPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();

                TableLayoutPanel tbl = view.HeaderGridForTest;
                Label lblStart = FindHeaderLabel(tbl, "Giờ vào");
                Label lblCust = FindHeaderLabel(tbl, "Khách hàng (F12)");
                Label lblDate = FindHeaderLabel(tbl, "Ngày");
                Label lblBillNo = FindHeaderLabel(tbl, "Số phiếu");
                Label lblGuests = FindHeaderLabel(tbl, "Số khách");
                Control custHost = view.CustomerComboForTest.Parent;

                bool hasAll = tbl != null && lblStart != null && lblCust != null
                    && lblDate != null && lblBillNo != null && lblGuests != null && custHost != null;
                bool layoutOk = false;
                bool noClip = false;
                string detail = "thieu control";
                if (hasAll)
                {
                    TableLayoutPanelCellPosition pStart = tbl.GetPositionFromControl(lblStart);
                    TableLayoutPanelCellPosition pCustLbl = tbl.GetPositionFromControl(lblCust);
                    TableLayoutPanelCellPosition pCustBox = tbl.GetPositionFromControl(custHost);
                    TableLayoutPanelCellPosition pDate = tbl.GetPositionFromControl(lblDate);
                    TableLayoutPanelCellPosition pBillNo = tbl.GetPositionFromControl(lblBillNo);
                    TableLayoutPanelCellPosition pGuests = tbl.GetPositionFromControl(lblGuests);
                    int custSpan = tbl.GetColumnSpan(custHost);

                    bool rowsOk = tbl.RowCount == 3
                        && pStart.Column == 0 && pStart.Row == 0
                        && pCustLbl.Column == 0 && pCustLbl.Row == 1
                        && pCustBox.Column == 1 && pCustBox.Row == 1 && custSpan == 2
                        && pDate.Column == 4 && pDate.Row == 0
                        && pBillNo.Column == 4 && pBillNo.Row == 1
                        && pGuests.Column == 4 && pGuests.Row == 2;
                    bool alignOk = lblCust.TextAlign == lblStart.TextAlign
                        && Math.Abs(custHost.Top - lblCust.Top) <= 8
                        && Math.Abs(custHost.Right - view.StartButtonForTest.Right) <= 8;
                    int measuredW = TextRenderer.MeasureText(lblCust.Text, lblCust.Font).Width;
                    int availW = lblCust.ClientSize.Width - lblCust.Padding.Horizontal;
                    noClip = availW >= measuredW - 2;
                    layoutOk = rowsOk && alignOk;
                    detail = "rows=" + tbl.RowCount + ", custLbl=(" + pCustLbl.Column + "," + pCustLbl.Row + ")"
                        + ", custBox=(" + pCustBox.Column + "," + pCustBox.Row + ") span=" + custSpan
                        + ", availW=" + availW + ", textW=" + measuredW;
                }

                Check("Việc nhẹ 15/12 [Mục 2 - SDDV]: đầu phiếu 3 hàng, Khách hàng (F12) ở hàng 2 ngay dưới Giờ vào, ô khách span 2 cột, không cắt chữ",
                    layoutOk && noClip, detail);

                MethodInfo cmdKey = typeof(ServiceOrderView).GetMethod(
                    "ProcessCmdKey", BindingFlags.Instance | BindingFlags.NonPublic);
                bool f12Handled = false;
                if (cmdKey != null)
                {
                    var m = new Message();
                    object[] args = { m, Keys.F12 };
                    f12Handled = (bool)cmdKey.Invoke(view, args);
                }
                Check("Việc nhẹ 15/12 [Mục 2 - SDDV]: phím F12 vẫn xử lý mở chọn khách hàng",
                    f12Handled, "handled=" + f12Handled);

                host.Close();
            }
        }

        private static Label FindHeaderLabel(TableLayoutPanel tbl, string text)
        {
            if (tbl == null)
                return null;
            foreach (Control c in tbl.Controls)
            {
                var lbl = c as Label;
                if (lbl != null && lbl.Text == text)
                    return lbl;
            }
            return null;
        }

        private static void ViecNhe1512_SalesManageActionColumn(UserSession session)
        {
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(1366, 720);
                var view = new SalesManageView(session, BillManageMode.Manage) { Dock = DockStyle.Fill, SuppressPopup = true };
                host.Controls.Add(view);
                host.Show();
                Application.DoEvents();

                view.ApplyTheme(BuiltInThemes.Orange);
                FlatButton[] verticalButtons =
                {
                    view.AddButtonForTest,
                    view.ReduceButtonForTest,
                    view.DeleteButtonForTest,
                    view.GroupDiscountButtonForTest,
                    view.ReturnButtonForTest
                };

                bool allStacked = true;
                foreach (FlatButton b in verticalButtons)
                {
                    if (!b.IconAboveText || b.IconSize != 14 || b.Icon == null)
                        allStacked = false;
                }
                bool bottomUnchanged = !view.UpdateButtonForTest.IconAboveText && !view.ReprintButtonForTest.IconAboveText;
                Check("Việc nhẹ 15/12 [Mục 3 - QLBH]: 5 nút dọc có IconAboveText=true, IconSize=14, đủ icon; Thanh toán/In lại bill giữ nguyên",
                    allStacked && bottomUnchanged,
                    "stacked=" + allStacked + ", bottomUnchanged=" + bottomUnchanged);

                ThemeTokens orange = BuiltInThemes.Orange;
                bool orangeRoles = view.AddButtonForTest.FillColor == orange.RoleAdd
                    && view.ReduceButtonForTest.FillColor == orange.Primary
                    && view.DeleteButtonForTest.FillColor == orange.Danger
                    && view.GroupDiscountButtonForTest.FillColor == orange.Neutral
                    && view.ReturnButtonForTest.FillColor == orange.Neutral;

                view.ApplyTheme(BuiltInThemes.Ocean);
                ThemeTokens ocean = BuiltInThemes.Ocean;
                bool oceanRoles = view.AddButtonForTest.FillColor == ocean.RoleAdd
                    && view.ReduceButtonForTest.FillColor == ocean.Primary
                    && view.DeleteButtonForTest.FillColor == ocean.Danger
                    && view.GroupDiscountButtonForTest.FillColor == ocean.Neutral
                    && view.ReturnButtonForTest.FillColor == ocean.Neutral;

                Check("Việc nhẹ 15/12 [Mục 3 - QLBH]: 5 nút dọc đúng màu vai trò Phương án B theo ThemeTokens (Cam Nắng và Xanh Biển)",
                    orangeRoles && oceanRoles,
                    "orange=" + orangeRoles + ", ocean=" + oceanRoles);

                FlowLayoutPanel flow = view.ActionFlowForTest;
                bool noClip = flow != null && !flow.HorizontalScroll.Visible;
                int checkedCount = 0;
                if (flow != null)
                {
                    foreach (FlatButton b in verticalButtons)
                    {
                        if (!b.Visible)
                            continue;
                        checkedCount++;
                        string l1, l2;
                        FlatButton.SplitStackedLines(b.Text, out l1, out l2);
                        int w1 = string.IsNullOrEmpty(l1) ? 0 : TextRenderer.MeasureText(l1, b.Font).Width;
                        int w2 = string.IsNullOrEmpty(l2) ? 0 : TextRenderer.MeasureText(l2, b.Font).Width;
                        if (b.Width < Math.Max(w1, w2))
                            noClip = false;
                    }
                }
                Check("Việc nhẹ 15/12 [Mục 3 - QLBH]: cột nút dọc ở 1366x720 không cắt chữ, không cuộn ngang",
                    noClip && checkedCount >= 4, "visibleBtns=" + checkedCount + ", noClip=" + noClip);

                host.Close();
            }

            using (var adjHost = MakeOffscreenHost())
            {
                adjHost.ClientSize = new Size(1366, 720);
                var adjView = new SalesManageView(session, BillManageMode.Adjust) { Dock = DockStyle.Fill, SuppressPopup = true };
                adjHost.Controls.Add(adjView);
                adjHost.Show();
                Application.DoEvents();
                FlatButton retBtn = adjView.ReturnButtonForTest;
                int retW = TextRenderer.MeasureText(retBtn.Text, retBtn.Font).Width;
                // dieu-chinh-hoa-don-bo-cuc.md mục 6: Trả đồ nằm trên thanh nhỏ trên lưới món (không ở cột nút), icon cạnh chữ.
                bool adjOk = retBtn.Visible && !retBtn.IconAboveText && retBtn.Icon != null && retBtn.Parent != adjView.ActionFlowForTest
                    && retBtn.Width >= retW + 16 && !adjView.ActionColumnForTest.Visible;
                Check("Việc nhẹ 15/12 [Mục 3 - ĐCHĐ]: nút Trả đồ hiện trên thanh lưới món, đủ icon, không cắt chữ; cột nút ẩn",
                    adjOk, "vis=" + retBtn.Visible + ", w=" + retBtn.Width + ", textW=" + retW + ", col=" + adjView.ActionColumnForTest.Visible);
                adjHost.Close();
            }
        }

        private static void ViecNhe1512_OrangeThemePrimary()
        {
            Color expected = Color.FromArgb(226, 106, 28);
            ThemeTokens orange = BuiltInThemes.Orange;
            bool tokenOk = orange.Primary == expected && orange.OnPrimary == Color.White;

            using (var btn = new FlatButton { Text = "Thanh toán", Tag = "primary" })
            using (var grid = new DataGridView())
            {
                ThemeApplier.ApplyButton(btn, orange, "primary");
                ThemeApplier.ApplyGrid(grid, orange);
                bool appliedOk = btn.FillColor == expected
                    && grid.ColumnHeadersDefaultCellStyle.BackColor == expected;
                Check("Việc nhẹ 15/12 [Mục 4 - Cam Nắng]: Primary = #E26A1C (226,106,28) áp đúng lên nút chính và đầu cột lưới",
                    tokenOk && appliedOk,
                    "primary=" + orange.Primary.R + "," + orange.Primary.G + "," + orange.Primary.B
                    + ", btn=" + (btn.FillColor == expected) + ", hdr=" + (grid.ColumnHeadersDefaultCellStyle.BackColor == expected));
            }
        }
    }
}
