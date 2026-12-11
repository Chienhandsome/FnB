using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Touch;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Phần selftest Nghiệm thu 4..6 cho "pos-ghi-chu" (danh mục ghi chú, bánh răng touch.lineNote, câu chữ mục 4).
    /// </summary>
    public static partial class SelfTest
    {
        private static void TouchLineNoteCatalogAndRoleTests(string db, UserSession admin, UserSession staff, TouchLineNoteFixture fx)
        {
            List<LineNoteNode> loaded = new LineNoteService(db).LoadAll();
            bool staffHidden = false;
            bool adminShown = false;
            using (var dStaff = new TouchLineNoteDialog(db, staff, "Trà đào", "", loaded))
            {
                ShowFormOffscreen(dStaff, new Size(1366, 768));
                try { staffHidden = !dStaff.CatalogButtonForTest.Visible; }
                finally { dStaff.Close(); }
            }
            using (var dAdmin = new TouchLineNoteDialog(db, admin, "Trà đào", "", loaded))
            {
                ShowFormOffscreen(dAdmin, new Size(1366, 768));
                try { adminShown = dAdmin.CatalogButtonForTest.Visible; }
                finally { dAdmin.Close(); }
            }

            var noteSvc = new LineNoteService(db);
            string rootName = "Nhóm Test " + fx.Tag;
            string childName = "Con Test " + fx.Tag;
            string childRenamed = "Con Sửa " + fx.Tag;
            string leafName = "Lá Test " + fx.Tag;

            bool maxOk = false;
            bool addedRootOk = false;
            bool addedChildOk = false;
            bool collapseOk = false;
            bool renameOk = false;
            bool deleteCancelOk = false;
            bool deleteParentMsgOk = false;
            bool deleteSubtreeOk = false;
            bool deleteLeafMsgOk = false;
            bool gridReloadedOk = false;

            using (var cat = new TouchLineNoteCatalogForm(db, admin))
            {
                maxOk = cat.WindowState == FormWindowState.Maximized && cat.TitleLabelForTest.Text == "DANH MỤC GHI CHÚ";
                cat.SuppressPopup = true;
                ShowFormOffscreen(cat, new Size(1366, 768));
                try
                {
                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => rootName;
                    cat.AddRootButtonForTest.PerformClick();
                    LineNoteNode rootNode = noteSvc.LoadAll().Find(x => x.Name == rootName);
                    addedRootOk = rootNode != null && string.IsNullOrEmpty(rootNode.ParentId) && cat.HasVisibleNodeForTest(rootNode.Id);

                    if (rootNode != null)
                    {
                        TouchTextPromptDialog.PromptOverrideForTest = (t, p) => childName;
                        TouchButton btnAddChild = cat.FindRowAddChildButtonForTest(rootNode.Id);
                        if (btnAddChild != null) btnAddChild.PerformClick();
                        LineNoteNode childNode = noteSvc.LoadAll().Find(x => x.Name == childName);
                        addedChildOk = childNode != null && childNode.ParentId == rootNode.Id && cat.HasVisibleNodeForTest(childNode.Id);

                        // Mở/thu nhánh
                        TouchButton btnToggle = cat.FindRowToggleButtonForTest(rootNode.Id);
                        if (btnToggle != null && childNode != null)
                        {
                            btnToggle.PerformClick();
                            bool hiddenAfterCollapse = !cat.HasVisibleNodeForTest(childNode.Id);
                            btnToggle = cat.FindRowToggleButtonForTest(rootNode.Id);
                            btnToggle.PerformClick();
                            bool shownAfterExpand = cat.HasVisibleNodeForTest(childNode.Id);
                            collapseOk = hiddenAfterCollapse && shownAfterExpand;
                        }

                        // Sửa tên con
                        if (childNode != null)
                        {
                            TouchTextPromptDialog.PromptOverrideForTest = (t, p) => childRenamed;
                            TouchButton btnRen = cat.FindRowRenameButtonForTest(childNode.Id);
                            if (btnRen != null) btnRen.PerformClick();
                            LineNoteNode afterRen = noteSvc.LoadAll().Find(x => x.Id == childNode.Id);
                            renameOk = afterRen != null && afterRen.Name == childRenamed;
                        }

                        // Xóa cha có 1 con: từ chối giữ nguyên, đồng ý hỏi đúng số con và xóa cả nhánh
                        string expectedParentMsg = "Bạn có chắc chắn muốn xóa ghi chú '" + rootName + "' cùng 1 ghi chú con bên dưới?";
                        TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => false;
                        TouchButton btnDel = cat.FindRowDeleteButtonForTest(rootNode.Id);
                        if (btnDel != null) btnDel.PerformClick();
                        deleteCancelOk = noteSvc.LoadAll().Exists(x => x.Id == rootNode.Id);

                        TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => true;
                        btnDel = cat.FindRowDeleteButtonForTest(rootNode.Id);
                        if (btnDel != null) btnDel.PerformClick();
                        deleteParentMsgOk = cat.LastConfirmMessageForTest == expectedParentMsg;
                        List<LineNoteNode> afterDel = noteSvc.LoadAll();
                        deleteSubtreeOk = !afterDel.Exists(x => x.Id == rootNode.Id)
                            && (childNode == null || !afterDel.Exists(x => x.Id == childNode.Id));
                    }

                    // Xóa lá không có con
                    TouchTextPromptDialog.PromptOverrideForTest = (t, p) => leafName;
                    cat.AddRootButtonForTest.PerformClick();
                    LineNoteNode leafNode = noteSvc.LoadAll().Find(x => x.Name == leafName);
                    if (leafNode != null)
                    {
                        TouchConfirmDialog.ConfirmOverrideForTest = (t, m) => true;
                        TouchButton btnDelLeaf = cat.FindRowDeleteButtonForTest(leafNode.Id);
                        if (btnDelLeaf != null) btnDelLeaf.PerformClick();
                        deleteLeafMsgOk = cat.LastConfirmMessageForTest == "Bạn có chắc chắn muốn xóa ghi chú '" + leafName + "'?"
                            && !noteSvc.LoadAll().Exists(x => x.Id == leafNode.Id);
                    }
                }
                finally
                {
                    TouchTextPromptDialog.PromptOverrideForTest = null;
                    TouchConfirmDialog.ConfirmOverrideForTest = null;
                    if (!cat.IsDisposed) cat.Close();
                }
            }

            // Đóng danh mục -> màn chọn nạp lại lưới
            string addedViaCatalog = "Mới từ danh mục " + fx.Tag;
            using (var pick = new TouchLineNoteDialog(db, admin, "Trà đào", "", noteSvc.LoadAll()))
            {
                pick.SuppressPopup = true;
                ShowFormOffscreen(pick, new Size(1366, 768));
                try
                {
                    string addedId = null;
                    pick.CatalogOverrideForTest = delegate
                    {
                        LineNoteOpResult r = noteSvc.Add(addedViaCatalog, "", admin);
                        addedId = r.SavedId;
                    };
                    pick.CatalogButtonForTest.PerformClick();
                    gridReloadedOk = !string.IsNullOrEmpty(addedId) && pick.FindPresetIndexForTest(addedId) >= 0;
                    if (!string.IsNullOrEmpty(addedId))
                        noteSvc.DeleteSubtree(addedId, admin);
                }
                finally { if (!pick.IsDisposed) pick.Close(); }
            }

            Check("POS Ghi chú (Nghiệm thu 4): Thường ẩn Danh mục; quản trị mở/thu, thêm/thêm con/sửa/xóa hỏi đúng số con và lưới cập nhật",
                staffHidden && adminShown && maxOk && addedRootOk && addedChildOk && collapseOk
                && renameOk && deleteCancelOk && deleteParentMsgOk && deleteSubtreeOk && deleteLeafMsgOk && gridReloadedOk,
                "role=" + staffHidden + "/" + adminShown + ", crud=" + addedRootOk + "/" + addedChildOk + "/" + collapseOk
                + "/" + renameOk + ", del=" + deleteCancelOk + "/" + deleteParentMsgOk + "/" + deleteSubtreeOk + "/" + deleteLeafMsgOk + ", reload=" + gridReloadedOk);
        }

        private static void TouchLineNoteGearSettingsTests(string db, UserSession admin, TouchLineNoteFixture fx)
        {
            TouchGridConfig def = TouchGridDefaults.CreateLineNoteDefault();
            bool defOk = def.GridKey == TouchGridDefaults.KeyLineNote
                && def.GridKey == "touch.lineNote"
                && def.ColumnCount == 4 && def.RowCount == 5
                && def.Columns.Count == 1 && def.Columns[0].Caption == "Tên ghi chú"
                && !TouchGridDefaults.HasCustomColumns(def);

            TouchGridConfig customHdr = def.Clone();
            customHdr.ShowHeader = true;
            bool hasCustomOk = TouchGridDefaults.HasCustomColumns(customHdr);

            List<LineNoteNode> loaded = new LineNoteService(db).LoadAll();
            bool gearChangedOk = false;
            bool persistedOk = false;
            using (var d1 = new TouchLineNoteDialog(db, admin, "Trà đào", "", loaded))
            {
                d1.SuppressPopup = true;
                ShowFormOffscreen(d1, new Size(1366, 768));
                try
                {
                    bool initDims = d1.PresetGridForTest.Columns == 4 && d1.PresetGridForTest.Rows == 5
                        && d1.PresetGridForTest.ShowSettingsButton && !d1.PresetGridForTest.GearRectForTest.IsEmpty;
                    TouchColumnChooserForm.PromptOverrideForTest = cur =>
                    {
                        TouchGridConfig next = cur.Clone();
                        next.ColumnCount = 3;
                        next.RowCount = 4;
                        return next;
                    };
                    d1.PresetGridForTest.TapSettingsForTest();
                    gearChangedOk = initDims && d1.PresetGridForTest.Columns == 3 && d1.PresetGridForTest.Rows == 4
                        && !TouchGridDefaults.HasCustomColumns(d1.PresetGridForTest.GridConfig);
                }
                finally
                {
                    TouchColumnChooserForm.PromptOverrideForTest = null;
                    d1.Close();
                }
            }
            using (var d2 = new TouchLineNoteDialog(db, admin, "Trà đào", "", loaded))
            {
                ShowFormOffscreen(d2, new Size(1366, 768));
                try { persistedOk = d2.PresetGridForTest.Columns == 3 && d2.PresetGridForTest.Rows == 4; }
                finally { d2.Close(); }
            }

            Check("POS Ghi chú (Nghiệm thu 5): Bánh răng lưới touch.lineNote đổi số cột/dòng, mở lại vẫn giữ và HasCustomColumns đúng",
                defOk && hasCustomOk && gearChangedOk && persistedOk,
                "def=" + defOk + ", custom=" + hasCustomOk + ", gear=" + gearChangedOk + ", persist=" + persistedOk);
        }

        private static void TouchLineNoteWordingTests(string db, UserSession admin, TouchLineNoteFixture fx)
        {
            string cancelMsg15 = ServiceTransferConstants.CancelBlockedExpired(15);
            string cancelRule10 = TableTransferRules.CheckEarlyCancelBillBlock(
                new ServiceOrderHeader { BatDau = new DateTime(2026, 12, 11, 10, 0, 0) },
                new DateTime(2026, 12, 11, 10, 20, 0),
                10);
            bool cancelWordingOk = cancelMsg15 == "Không được phép hủy hóa đơn có thời gian lớn hơn 15 phút"
                && cancelRule10 == "Không được phép hủy hóa đơn có thời gian lớn hơn 10 phút";

            var svc = new TableService(admin);
            ServiceTableInfo tbl = svc.LoadTables().Find(t => t.Id == fx.TableId);
            TouchNumpadRequest capturedReq = null;
            using (var orderForm = new TouchOrderForm(admin, svc, tbl, svc.LoadBill(fx.BillId)))
            {
                orderForm.SuppressPopup = true;
                ShowFormOffscreen(orderForm, new Size(1366, 768));
                try
                {
                    orderForm.LineGridForTest.TapItemByIndexForTest(0);
                    TouchLineEditDialog.PromptOverrideForTest = l => new TouchLineEditChoice { Action = TouchLineEditAction.ChangePrice };
                    TouchNumpadDialog.PromptOverrideForTest = req => { capturedReq = req; return null; };
                    orderForm.LineMoreButtonForTest.PerformClick();
                }
                finally
                {
                    ResetTouchLineNoteHooks();
                    orderForm.Close();
                }
            }

            string expectedPriceTitle = "THAY ĐỔI ĐƠN GIÁ - " + ("Trà đào cam sả " + fx.Tag).ToUpper();
            bool priceTitleOk = capturedReq != null
                && capturedReq.Title == expectedPriceTitle
                && capturedReq.InitialValue == 35000m;
            bool numpadUiOk = false;
            if (capturedReq != null)
            {
                using (var numDlg = new TouchNumpadDialog(capturedReq))
                {
                    ShowFormOffscreen(numDlg, numDlg.Size);
                    try
                    {
                        numpadUiOk = numDlg.Text == expectedPriceTitle
                            && numDlg.DisplayTextForTest == "35.000"
                            && string.IsNullOrEmpty(FindClippedControls(numDlg));
                    }
                    finally { numDlg.Close(); }
                }
            }

            Check("POS Ghi chú (Nghiệm thu 6): Tiêu đề đổi giá viết hoa tên món giữ giá cũ và câu chặn hủy quá giờ đúng nguyên văn",
                cancelWordingOk && priceTitleOk && numpadUiOk,
                "cancel=" + cancelWordingOk + ", title=" + priceTitleOk + ", ui=" + numpadUiOk);
        }
    }
}
