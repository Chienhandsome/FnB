using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest Đợt A — Combobox tra cứu thanh chân Thêm / Tải / Danh mục
    /// (docs/specs/combo-chan-them-tai-danh-muc): phần (a), (b), (c) và hàm điều phối.
    /// Phần (d), (e), (f) nằm ở <c>SelfTest.ComboFooter.Actions.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private static void ComboFooterTests(string db)
        {
            ThemeTokens savedTheme = ThemeManager.Current;
            UserSession savedSession = AppSession.Current;
            try
            {
                ComboFooter_TestA_NoLinkAndReadOnly();
                ComboFooter_TestB_ButtonsAndPermissions();
                ComboFooter_TestC_ReloadBehaviorAndError();
                ComboFooter_TestD_AddCatalogAndSiblings();
                ComboFooter_TestE_HeightThemeAndKeyboard();
                ComboFooter_TestF_CatalogHostAndProductEdit(db);
            }
            finally
            {
                ThemeManager.Apply(savedTheme);
                AppSession.Current = savedSession;
            }
        }

        private static Form CreateOffscreenHostForm(int w, int h)
        {
            return new Form
            {
                AutoScaleMode = AutoScaleMode.None,
                ShowInTaskbar = false,
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-20000, -20000),
                ClientSize = new Size(w, h)
            };
        }

        private static List<LookupItem> MakeLookupItems(params string[] pairs)
        {
            var list = new List<LookupItem>();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                list.Add(new LookupItem { Id = pairs[i], Name = pairs[i + 1] });
            return list;
        }

        // (a) Tiêu chí 1 & 9: combo không liên kết không tạo popup; combo ReadOnly hoặc Enabled=false không mở popup.
        private static void ComboFooter_TestA_NoLinkAndReadOnly()
        {
            using (Form host = CreateOffscreenHostForm(420, 180))
            {
                var plain = new LookupCombo { Location = new Point(10, 10), Width = 300 };
                plain.SetItems(MakeLookupItems("1", "Mục 1", "2", "Mục 2"));

                var disabled = new LookupCombo
                {
                    Location = new Point(10, 50),
                    Width = 300,
                    Enabled = false,
                    CatalogLink = new LookupCatalogLink { CatalogName = "Nhóm mặt hàng" }
                };
                disabled.SetItems(MakeLookupItems("1", "Mục 1"));

                var readOnly = new LookupCombo
                {
                    Location = new Point(10, 90),
                    Width = 300,
                    ReadOnly = true,
                    CatalogLink = new LookupCatalogLink { CatalogName = "Nhóm mặt hàng" }
                };
                readOnly.SetItems(MakeLookupItems("1", "Mục 1"));

                host.Controls.Add(plain);
                host.Controls.Add(disabled);
                host.Controls.Add(readOnly);
                ShowDialogOffscreen(host);
                try
                {
                    Message msg = new Message();
                    InvokeProcessCmdKey(plain, ref msg, Keys.F4);
                    plain.OpenPopup();
                    bool plainNoPopup = plain.PopupForTest == null;

                    disabled.OpenPopup();
                    bool disabledNoPopup = disabled.PopupForTest == null || !disabled.PopupForTest.Visible;

                    InvokeProcessCmdKey(readOnly, ref msg, Keys.F4);
                    readOnly.OpenPopup();
                    bool roNoPopup = readOnly.PopupForTest == null || !readOnly.PopupForTest.Visible;

                    Check("ComboFooter (a) Tiêu chí 1&9: combo không liên kết không tạo popup; combo vô hiệu/ReadOnly không mở popup",
                        plainNoPopup && disabledNoPopup && roNoPopup,
                        "plain=" + plainNoPopup + ", disabled=" + disabledNoPopup + ", ro=" + roNoPopup);
                }
                finally
                {
                    host.Close();
                }
            }
        }

        // (b) Tiêu chí 1 & 5: ba nút đúng chữ, Tải luôn Enabled, Thêm mờ khi CanAdd=false, Danh mục mờ khi CanView=false, tooltip nêu lý do.
        private static void ComboFooter_TestB_ButtonsAndPermissions()
        {
            using (Form host = CreateOffscreenHostForm(420, 140))
            {
                var link = new LookupCatalogLink
                {
                    CatalogName = "Nhóm mặt hàng",
                    CanAdd = false,
                    CanView = false
                };
                var combo = new LookupCombo { Location = new Point(10, 10), Width = 310, CatalogLink = link };
                combo.SetItems(MakeLookupItems("g1", "Cà phê", "g2", "Trà sữa"));
                host.Controls.Add(combo);
                ShowDialogOffscreen(host);
                try
                {
                    combo.OpenPopup();
                    Application.DoEvents();
                    LookupFooterPopup pop = combo.PopupForTest;
                    bool textsOk = pop != null && pop.Visible
                        && pop.AddButtonForTest.Text == "Thêm"
                        && pop.ReloadButtonForTest.Text == "Tải"
                        && pop.CatalogButtonForTest.Text == "Danh mục";
                    bool bothDisabledOk = pop != null
                        && !pop.AddButtonForTest.Enabled
                        && pop.ReloadButtonForTest.Enabled
                        && !pop.CatalogButtonForTest.Enabled;
                    string addTip = pop == null ? "" : pop.GetToolTipForTest(pop.AddButtonForTest);
                    string catTip = pop == null ? "" : pop.GetToolTipForTest(pop.CatalogButtonForTest);
                    bool tipsOk = addTip == "Bạn không có quyền thêm Nhóm mặt hàng"
                        && catTip == "Bạn không có quyền xem Nhóm mặt hàng";
                    combo.ClosePopup();

                    // Bật CanAdd=true, giữ CanView=false.
                    link.CanAdd = true;
                    link.CanView = false;
                    combo.OpenPopup();
                    Application.DoEvents();
                    bool addOnlyOk = pop != null
                        && pop.AddButtonForTest.Enabled
                        && pop.ReloadButtonForTest.Enabled
                        && !pop.CatalogButtonForTest.Enabled;
                    combo.ClosePopup();

                    // Tắt CanAdd=false, bật CanView=true.
                    link.CanAdd = false;
                    link.CanView = true;
                    combo.OpenPopup();
                    Application.DoEvents();
                    bool viewOnlyOk = pop != null
                        && !pop.AddButtonForTest.Enabled
                        && pop.ReloadButtonForTest.Enabled
                        && pop.CatalogButtonForTest.Enabled;
                    combo.ClosePopup();

                    Check("ComboFooter (b) Tiêu chí 1&5: 3 nút đúng chữ, Tải luôn sáng, Thêm/Danh mục mờ theo CanAdd/CanView và có tooltip lý do",
                        textsOk && bothDisabledOk && tipsOk && addOnlyOk && viewOnlyOk,
                        "texts=" + textsOk + ", bothOff=" + bothDisabledOk + ", tips=" + tipsOk + ", addOnly=" + addOnlyOk + ", viewOnly=" + viewOnlyOk);
                }
                finally
                {
                    combo.ClosePopup();
                    host.Close();
                }
            }
        }

        // (c) Tiêu chí 3 & 4: Tải giữ mục đang chọn (không bắn sự kiện giả), bỏ chọn khi mục bị xóa, lỗi nạp giữ danh sách cũ và gọi Msg.Error.
        private static void ComboFooter_TestC_ReloadBehaviorAndError()
        {
            using (Form host = CreateOffscreenHostForm(420, 140))
            {
                List<LookupItem> backing = MakeLookupItems("g1", "Nhóm A", "g2", "Nhóm B");
                bool throwOnLoad = false;
                var combo = new LookupCombo
                {
                    Location = new Point(10, 10),
                    Width = 310,
                    CatalogLink = new LookupCatalogLink
                    {
                        CatalogName = "Nhóm mặt hàng",
                        LoadItems = delegate
                        {
                            if (throwOnLoad)
                                throw new InvalidOperationException("Giả lập lỗi DB");
                            return new List<LookupItem>(backing);
                        }
                    }
                };
                combo.SetItems(backing);
                combo.SelectId("g2");

                int changedEvents = 0;
                combo.SelectedIndexChanged += delegate { changedEvents++; };
                host.Controls.Add(combo);
                ShowDialogOffscreen(host);
                try
                {
                    // 1. Thêm mục mới ở nguồn rồi bấm Tải → thấy mục mới, giữ chọn g2, KHÔNG bắn sự kiện giả.
                    backing.Add(new LookupItem { Id = "g3", Name = "Nhóm C" });
                    combo.OpenPopup();
                    Application.DoEvents();
                    combo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool keptSelectionOk = combo.Items.Count == 3
                        && combo.SelectedId == "g2"
                        && changedEvents == 0
                        && combo.PopupForTest.ListBoxForTest.Items.Count == 3;

                    // 2. Xóa mục đang chọn g2 khỏi nguồn rồi bấm Tải → bỏ chọn và bắn sự kiện đổi chọn (1 lần).
                    backing.RemoveAll(i => i.Id == "g2");
                    if (!combo.PopupForTest.Visible)
                    {
                        combo.OpenPopup();
                        Application.DoEvents();
                    }
                    combo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool clearedWhenDeletedOk = combo.Items.Count == 2
                        && combo.SelectedId == null
                        && combo.SelectedIndex == -1
                        && changedEvents == 1;

                    // 3. Chọn lại g1 rồi giả lập lỗi nạp → giữ nguyên danh sách cũ và chọn g1, có gọi Msg.Error.
                    combo.SelectId("g1");
                    int changedBeforeErr = changedEvents;
                    int msgCallsBefore = Msg.CallsForTest;
                    throwOnLoad = true;
                    combo.OpenPopup();
                    Application.DoEvents();
                    combo.PopupForTest.ReloadButtonForTest.PerformClick();
                    Application.DoEvents();
                    bool errorHandledOk = combo.Items.Count == 2
                        && combo.SelectedId == "g1"
                        && changedEvents == changedBeforeErr
                        && Msg.CallsForTest > msgCallsBefore;

                    Check("ComboFooter (c) Tiêu chí 3&4: Tải giữ chọn không bắn sự kiện giả, bỏ chọn khi mục xóa, lỗi nạp giữ list cũ và báo Msg.Error",
                        keptSelectionOk && clearedWhenDeletedOk && errorHandledOk,
                        "kept=" + keptSelectionOk + ", cleared=" + clearedWhenDeletedOk + ", err=" + errorHandledOk);
                }
                finally
                {
                    combo.ClosePopup();
                    host.Close();
                }
            }
        }
    }
}
