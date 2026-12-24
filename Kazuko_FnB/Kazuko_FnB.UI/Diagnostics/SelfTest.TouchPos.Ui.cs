using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void TouchPosScreenFactoryTests(UserSession session, TouchPosFixture fx)
        {
            using (Form fLogin = ScreenFactory.Create("cam-ung-dang-nhap", session))
            using (Form fMap = ScreenFactory.Create("cam-ung-so-do-ban", session))
            using (Form fOrder = ScreenFactory.Create("cam-ung-goi-mon", session))
            using (Form fNum = ScreenFactory.Create("cam-ung-ban-phim-so", session))
            {
                bool typesOk = fLogin is TouchLoginForm
                    && fMap is TouchTableMapForm
                    && fOrder is TouchOrderForm
                    && fNum is TouchNumpadDialog;

                var pvOrder = fOrder as IScreenPreview;
                if (pvOrder != null)
                {
                    pvOrder.Preview("select=" + fx.TableInUseName);
                    pvOrder.Preview("size=1366x768");
                }
                var orderForm = fOrder as TouchOrderForm;
                bool previewOk = orderForm != null
                    && orderForm.CurrentBillForTest != null
                    && string.Equals(orderForm.CurrentBillForTest.TableId, fx.TableInUseId, StringComparison.Ordinal)
                    && orderForm.Size == new Size(1366, 768);

                Check("POS Cảm ứng §7 ScreenFactory đăng ký đủ 4 id và IScreenPreview hỗ trợ select= và size=",
                    typesOk && previewOk,
                    "types=" + typesOk + ", preview=" + previewOk);
            }
        }

        private static void TouchPosTableMapAndLockTests(UserSession session1, UserSession session2, TouchPosFixture fx)
        {
            var svc2 = new TableService(session2);
            ServiceOpResult open2 = svc2.OpenTable(fx.TableLockedId, false);
            if (open2.Ok && open2.Bill != null)
                fx.CreatedBillIds.Add(open2.Bill.Id);

            using (var mapForm = new TouchTableMapForm(session1))
            {
                mapForm.SuppressPopup = true;
                mapForm.StopAutoRefresh();
                ShowFormOffscreen(mapForm, new Size(1366, 768));
                try
                {
                    int area1Idx = mapForm.FindAreaIndexForTest(fx.Area1Id);
                    bool tappedArea = mapForm.AreaGridForTest.TapItemByIndexForTest(area1Idx);
                    Application.DoEvents();

                    bool gridDimsOk = mapForm.AreaGridForTest.Columns == 1 && mapForm.AreaGridForTest.Rows == 5
                        && mapForm.TableGridForTest.Columns == 3 && mapForm.TableGridForTest.Rows == 5
                        && !HasWindowsScrollBar(mapForm.AreaGridForTest)
                        && !HasWindowsScrollBar(mapForm.TableGridForTest);
                    Check("POS Cảm ứng §7 G11/G2 Lưới khu vực 1x5, lưới bàn 3x5, không thanh cuộn Windows và timer 20s",
                        tappedArea && gridDimsOk && mapForm.RefreshTimerForTest.Interval == 20000,
                        "areaIdx=" + area1Idx + ", timer=" + mapForm.RefreshTimerForTest.Interval);

                    int idxEmpty = mapForm.FindTableVisibleIndexForTest(fx.TableEmptyId);
                    int idxInUse = mapForm.FindTableVisibleIndexForTest(fx.TableInUseId);
                    int idxTemp = mapForm.FindTableVisibleIndexForTest(fx.TableTempId);
                    Color cEmpty = mapForm.TableGridForTest.GetRenderedBackColorForTest(idxEmpty);
                    Color cInUse = mapForm.TableGridForTest.GetRenderedBackColorForTest(idxInUse);
                    Color cTemp = mapForm.TableGridForTest.GetRenderedBackColorForTest(idxTemp);
                    Color cArea1 = mapForm.AreaGridForTest.GetRenderedBackColorForTest(area1Idx);

                    Check("POS Cảm ứng §7 G2 Màu thật ô bàn (màu chính có khách, tím tạm tính, trắng trống) và MAUSAC khu vực",
                        cInUse == TouchPalette.TableOccupiedBack
                        && cTemp == TouchPalette.TableTempPrintedBack
                        && cEmpty == TouchPalette.TableEmptyBack
                        && cArea1 == Color.FromArgb(fx.Area1ColorArgb),
                        "inUse=" + cInUse.Name + ", temp=" + cTemp.Name + ", empty=" + cEmpty.Name);

                    TouchGridTile tileInUse = mapForm.TableGridForTest.GetItemAt(idxInUse);
                    TouchGridTile tileEmpty = mapForm.TableGridForTest.GetItemAt(idxEmpty);
                    bool tileNameOnly = tileInUse != null && tileInUse.Title == fx.TableInUseName
                        && string.IsNullOrEmpty(tileInUse.Subtitle) && string.IsNullOrEmpty(tileInUse.CornerBadge)
                        && tileEmpty != null && tileEmpty.Title == fx.TableEmptyName
                        && string.IsNullOrEmpty(tileEmpty.Subtitle) && string.IsNullOrEmpty(tileEmpty.CornerBadge);
                    bool buttonsStacked = mapForm.OpenBillsButtonForTest.Left == mapForm.StatsButtonForTest.Left
                        && mapForm.StatsButtonForTest.Left == mapForm.CloseButtonForTest.Left
                        && mapForm.CloseButtonForTest.Left == mapForm.LogoutButtonForTest.Left
                        && mapForm.OpenBillsButtonForTest.Top < mapForm.StatsButtonForTest.Top
                        && mapForm.StatsButtonForTest.Top < mapForm.CloseButtonForTest.Top
                        && mapForm.CloseButtonForTest.Top < mapForm.LogoutButtonForTest.Top;
                    Check("POS Cảm ứng §7 G2 Ô bàn chỉ hiện tên bàn và 4 nút cột phải xếp 1 cột dọc",
                        tileNameOnly && buttonsStacked,
                        "nameOnly=" + tileNameOnly + ", stacked=" + buttonsStacked);

                    bool openedLocked = false;
                    mapForm.OrderOpenedOverrideForTest = delegate { openedLocked = true; };
                    int idxLocked = mapForm.FindTableVisibleIndexForTest(fx.TableLockedId);
                    mapForm.TableGridForTest.TapItemByIndexForTest(idxLocked);
                    Application.DoEvents();
                    string lockedMsg = mapForm.LastMessageForTest ?? "";
                    Check("POS Cảm ứng §7 N2 Bàn bị tài khoản khác giữ không mở được và báo tên người giữ",
                        !openedLocked && lockedMsg.IndexOf(session2.UserName, StringComparison.OrdinalIgnoreCase) >= 0,
                        "opened=" + openedLocked + ", msg=" + OneLine(lockedMsg));

                    // Từ chối xác nhận mở bàn đang sửa chữa phải nhả khóa để tài khoản khác chọn được bàn
                    var svc1 = new TableService(session1);
                    svc1.RenewLock(fx.TableRepairId);
                    bool lockedBeforeDecline = !svc2.SelectTable(fx.TableRepairId).Ok;
                    bool sawRepairPrompt = false;
                    bool openedRepair = false;
                    mapForm.OrderOpenedOverrideForTest = delegate { openedRepair = true; };
                    mapForm.ConfirmOpenUnderRepairForTest = msg => { sawRepairPrompt = !string.IsNullOrEmpty(msg); return false; };
                    int idxRepair = mapForm.FindTableVisibleIndexForTest(fx.TableRepairId);
                    mapForm.TableGridForTest.TapItemByIndexForTest(idxRepair);
                    Application.DoEvents();
                    ServiceOpResult afterDeclineSelect = svc2.SelectTable(fx.TableRepairId);
                    svc2.UnlockTable(fx.TableRepairId);
                    Check("POS Cảm ứng §7 G2 Từ chối mở bàn đang sửa chữa nhả khóa để tài khoản khác mở được",
                        lockedBeforeDecline && sawRepairPrompt && !openedRepair && afterDeclineSelect.Ok,
                        "preLock=" + lockedBeforeDecline + ", prompt=" + sawRepairPrompt + ", opened=" + openedRepair + ", otherOk=" + afterDeclineSelect.Ok);

                    int area2Idx = mapForm.FindAreaIndexForTest(fx.Area2Id);
                    mapForm.AreaGridForTest.TapItemByIndexForTest(area2Idx);
                    Application.DoEvents();
                    Check("POS Cảm ứng §7 G2 Đổi khu vực cập nhật danh sách bàn theo khu vực mới",
                        mapForm.FindTableVisibleIndexForTest(fx.TableArea2Id) >= 0
                        && mapForm.FindTableVisibleIndexForTest(fx.TableEmptyId) < 0);

                    // Mốc 2: Đang mở và Thống kê đều đã nối hộp thật (không còn báo Chức năng đang làm).
                    bool openBillsWired = false;
                    bool statsWired = false;
                    TouchOpenBillsDialog.PromptOverrideForTest = s => { openBillsWired = true; return null; };
                    TouchStatsForm.PromptOverrideForTest = s => { statsWired = true; };
                    try
                    {
                        mapForm.OpenBillsButtonForTest.PerformClick();
                        string m1 = mapForm.LastMessageForTest;
                        mapForm.StatsButtonForTest.PerformClick();
                        string m2 = mapForm.LastMessageForTest;
                        Check("POS Cảm ứng §7 G2 Nút Đang mở và Thống kê báo Chức năng đang làm",
                            openBillsWired && statsWired
                            && m1 != TouchModeRunner.FeatureInProgressMessage
                            && m2 != TouchModeRunner.FeatureInProgressMessage);
                    }
                    finally
                    {
                        TouchOpenBillsDialog.PromptOverrideForTest = null;
                        TouchStatsForm.PromptOverrideForTest = null;
                    }
                }
                finally
                {
                    mapForm.Close();
                }
            }

            svc2.UnlockTable(fx.TableLockedId);
        }

        private static void TouchPosUiAndLayoutTests(UserSession session, TouchPosFixture fx)
        {
            // 1. G1 Đăng nhập cảm ứng: báo rõ khi thiếu CSDL, mở bàn phím ảo tự vẽ, gõ phím vào ô đang chọn, Nhập lại
            var invalidSettings = new AppSettings { DatabasePath = "", UserName = "" };
            using (var login = new TouchLoginForm(invalidSettings, null))
            {
                ShowFormOffscreen(login, new Size(1366, 768));
                try
                {
                    bool dbErrShown = !string.IsNullOrEmpty(login.ErrorLabelForTest.Text);
                    bool selfDrawnChk = login.RememberCheckForTest != null && login.AutoLoginCheckForTest != null
                        && login.CloseButtonForTest.Glyph == TouchGlyphKind.Power
                        && !string.IsNullOrEmpty(login.VersionLabelForTest.Text)
                        && !string.IsNullOrEmpty(login.DbLabelForTest.Text);
                    login.KeyboardButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool kbShown = login.KeyboardForTest.Visible;

                    login.KeyboardForTest.FindKeyForTest("a").PerformClick();
                    login.KeyboardForTest.FindKeyForTest("b").PerformClick();
                    login.KeyboardForTest.FindKeyForTest("1").PerformClick();
                    login.PassKeyboardButtonForTest.PerformClick();
                    login.KeyboardForTest.FindKeyForTest("9").PerformClick();
                    Application.DoEvents();
                    bool typedOk = login.UserBoxForTest.Text == "ab1" && login.PassBoxForTest.Text == "9";

                    string loginClip = FindClippedControls(login);
                    login.ResetButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool resetOk = login.UserBoxForTest.Text == "" && login.PassBoxForTest.Text == "";

                    Check("POS Cảm ứng §7 G1 Đăng nhập báo lỗi thiếu CSDL, TouchCheckBox, 2 nút bàn phím ảo và Nhập lại",
                        dbErrShown && selfDrawnChk && kbShown && typedOk && resetOk,
                        "dbErr=" + dbErrShown + ", ui=" + selfDrawnChk + ", kb=" + kbShown + ", typed=" + typedOk + ", reset=" + resetOk);
                    Check("POS Cảm ứng §7 G1 Không control nào bị cắt chữ ở 1366x768 (kể cả khi mở bàn phím ảo)",
                        string.IsNullOrEmpty(loginClip), OneLine(loginClip));
                }
                finally { login.Close(); }
            }

            // 2. G5 Bàn phím số: bấm 1, 5, 000 -> 15.000; bấm ⌫ -> 1.500; không cắt chữ
            using (var numpad = new TouchNumpadDialog(new TouchNumpadRequest
            {
                Title = "NHẬP ĐƠN GIÁ",
                Subtitle = "Trà đào",
                InitialValue = 0m,
                MinValue = 0m,
                MaxValue = 999999999m,
                AllowDecimal = true,
                DecimalPlaces = 2
            }))
            {
                ShowFormOffscreen(numpad, numpad.Size);
                try
                {
                    numpad.KeyForTest("1").PerformClick();
                    numpad.KeyForTest("5").PerformClick();
                    numpad.KeyForTest("000").PerformClick();
                    Application.DoEvents();
                    string after000 = numpad.DisplayTextForTest;
                    numpad.BackspaceButtonForTest.PerformClick();
                    Application.DoEvents();
                    string afterBs = numpad.DisplayTextForTest;
                    string numClip = FindClippedControls(numpad);

                    Check("POS Cảm ứng §7 G5 Bàn phím số nhập 0-9, 000, xóa lùi đúng và không cắt chữ",
                        after000 == "15,000" && afterBs == "1,500" && string.IsNullOrEmpty(numClip),
                        "after000=" + after000 + ", afterBs=" + afterBs + ", clip=" + OneLine(numClip));
                }
                finally { numpad.Close(); }
            }

            // 3. Kiểm ẩn thanh lật trang khi chỉ có 1 trang và lật trang khi > 1 trang (không thanh cuộn Windows)
            using (var host = MakeOffscreenHost())
            {
                host.ClientSize = new Size(400, 400);
                var grid = new TouchPagedGrid(2, 2) { Dock = DockStyle.Fill };
                var onePage = new List<TouchGridTile>
                {
                    new TouchGridTile { Title = "Mục 1" },
                    new TouchGridTile { Title = "Mục 2" }
                };
                grid.SetItems(onePage, true);
                host.Controls.Add(grid);
                host.Show();
                Application.DoEvents();
                try
                {
                    Rectangle[] onePageSlots = grid.GetVisibleSlotBoundsForTest();
                    bool singlePageNoPager = !grid.HasPager && grid.PageCount == 1
                        && onePageSlots.Length == 4
                        && onePageSlots[3].Bottom >= grid.ClientSize.Height - 10;

                    var twoPages = new List<TouchGridTile>();
                    for (int i = 0; i < 6; i++)
                        twoPages.Add(new TouchGridTile { Title = "Mục " + (i + 1) });
                    grid.SetItems(twoPages, true);
                    Rectangle[] twoPageSlots = grid.GetVisibleSlotBoundsForTest();
                    bool initPage = grid.HasPager && grid.PageCount == 2 && grid.PageIndex == 0
                        && twoPageSlots[3].Bottom < onePageSlots[3].Bottom;
                    grid.TapNextPageForTest();
                    bool movedPage = grid.PageIndex == 1;
                    Check("POS Cảm ứng §7 G11 Lưới tự vẽ ẩn thanh phân trang khi 1 trang và lật trang đúng khi > 1 trang",
                        singlePageNoPager && initPage && movedPage && !HasWindowsScrollBar(grid),
                        "single=" + singlePageNoPager + ", multi=" + initPage + ", moved=" + movedPage);
                }
                finally { host.Close(); }
            }

            // 4. Kiểm không control nào bị cắt chữ ở 1366x768 trên G2 Sơ đồ bàn và G3 Gọi món
            using (var mapForm = new TouchTableMapForm(session))
            {
                mapForm.SuppressPopup = true;
                mapForm.StopAutoRefresh();
                ShowFormOffscreen(mapForm, new Size(1366, 768));
                try
                {
                    string mapClip = FindClippedControls(mapForm);
                    Check("POS Cảm ứng §7 G2 Không control nào bị cắt chữ ở 1366x768",
                        string.IsNullOrEmpty(mapClip), OneLine(mapClip));
                }
                finally { mapForm.Close(); }
            }

            var svc = new TableService(session);
            ServiceTableInfo inUseTable = svc.LoadTables().Find(t => t.Id == fx.TableInUseId);
            ServiceOrderHeader inUseBill = svc.LoadBill(fx.SeedBillInUseId);
            using (var orderForm = new TouchOrderForm(session, svc, inUseTable, inUseBill))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    TouchGridTile firstGrp = orderForm.GroupGridForTest.GetItemAt(0);
                    bool noAllTile = firstGrp != null
                        && !string.Equals(firstGrp.Title, "Tất cả", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrEmpty(orderForm.SelectedGroupIdForTest)
                        && string.Equals(firstGrp.Tag as string, orderForm.SelectedGroupIdForTest, StringComparison.Ordinal);

                    int g1 = orderForm.FindGroupIndexForTest(fx.Group1Id);
                    orderForm.GroupGridForTest.TapItemByIndexForTest(g1);
                    Application.DoEvents();
                    int pIdx = orderForm.FindItemVisibleIndexForTest(fx.ProdNormalId);
                    TouchGridTile itemTile = orderForm.ItemGridForTest.GetItemAt(pIdx);
                    bool itemOneRow = itemTile != null && itemTile.IsItemRow
                        && !string.IsNullOrEmpty(itemTile.Title)
                        && !string.IsNullOrEmpty(itemTile.RightTopText);

                    Check("POS Cảm ứng §7 G3 Bỏ ô Tất cả (chọn sẵn nhóm đầu) và ô món 1 hàng ngang (tên trái, giá phải)",
                        noAllTile && itemOneRow,
                        "noAll=" + noAllTile + ", oneRow=" + itemOneRow);

                    string orderClip = FindClippedControls(orderForm);
                    Check("POS Cảm ứng §7 G3 Không control nào bị cắt chữ ở 1366x768",
                        string.IsNullOrEmpty(orderClip), OneLine(orderClip));
                }
                finally { orderForm.Close(); }
            }
        }

        private static void ShowFormOffscreen(Form form, Size size)
        {
            form.WindowState = FormWindowState.Normal;
            form.ShowInTaskbar = false;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-20000, -20000);
            form.Size = size;
            form.Show();
            form.Size = size;
            form.PerformLayout();
            Application.DoEvents();
        }

        private static bool HasWindowsScrollBar(Control c)
        {
            var scrollable = c as ScrollableControl;
            if (scrollable != null && scrollable.AutoScroll)
                return true;
            foreach (Control child in c.Controls)
            {
                if (child is VScrollBar || child is HScrollBar || HasWindowsScrollBar(child))
                    return true;
            }
            return false;
        }

        private static string FindClippedControls(Control root)
        {
            var issues = new List<string>();
            InspectControlTree(root, issues);
            return string.Join("; ", issues.ToArray());
        }

        private static void InspectControlTree(Control parent, List<string> issues)
        {
            if (parent == null || !parent.Visible)
                return;
            foreach (Control c in parent.Controls)
            {
                if (!c.Visible)
                    continue;
                if (c.Right > parent.ClientSize.Width + 2 || c.Bottom > parent.ClientSize.Height + 2 || c.Left < -1 || c.Top < -1)
                    issues.Add("Tràn khung:" + c.GetType().Name + "(" + OneLine(c.Text) + ")");

                var tb = c as TouchButton;
                if (tb != null && !string.IsNullOrEmpty(tb.Text))
                {
                    int availW = Math.Max(4, tb.Width - 8);
                    int availH = Math.Max(4, tb.Height - 4);
                    Size sz = tb.MultiLine
                        ? TextRenderer.MeasureText(tb.Text, tb.Font, new Size(availW, 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix)
                        : TextRenderer.MeasureText(tb.Text, tb.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    if ((!tb.MultiLine && sz.Width > availW + 2) || sz.Height > availH + 2)
                        issues.Add("Cắt nút:" + OneLine(tb.Text) + " (" + sz.Width + "x" + sz.Height + " > " + availW + "x" + availH + ")");
                }
                else
                {
                    var lbl = c as Label;
                    if (lbl != null && !string.IsNullOrEmpty(lbl.Text) && !lbl.AutoEllipsis)
                    {
                        Size sz = TextRenderer.MeasureText(lbl.Text, lbl.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                        if (sz.Width > lbl.Width + 2 || sz.Height > lbl.Height + 2)
                            issues.Add("Cắt nhãn:" + OneLine(lbl.Text) + " (" + sz.Width + "x" + sz.Height + " > " + lbl.Width + "x" + lbl.Height + ")");
                    }
                    else
                    {
                        var chk = c as CheckBox;
                        if (chk != null && !string.IsNullOrEmpty(chk.Text))
                        {
                            Size sz = TextRenderer.MeasureText(chk.Text, chk.Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                            int boxPad = chk is TouchCheckBox ? 36 : 22;
                            if (sz.Width + boxPad > chk.Width + 2 || sz.Height > chk.Height + 2)
                                issues.Add("Cắt checkbox:" + OneLine(chk.Text));
                        }
                    }
                }

                if (c.HasChildren)
                    InspectControlTree(c, issues);
            }
        }

        private static string OneLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            return text.Replace("\r", " ").Replace("\n", " ").Trim();
        }
    }
}
