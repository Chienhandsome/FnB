using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Menu chuột phải cột chọn món (như app gốc: sửa danh mục ngay trên màn bán hàng).
    /// Cây nhóm: Thêm mới, Thêm con, Chỉnh sửa, Đổi tên, Xóa · Refresh, Mở rộng, Thu gọn.
    /// Lưới mặt hàng: Thêm mới, Chỉnh sửa, Chuyển thùng rác, Xóa khỏi hệ thống · Refresh, Sao chép ô/dòng · Tự động dãn cột, Cột hiển thị · Xuất Excel, In danh sách.
    /// Dùng lại hộp sửa và hàm thùng rác/xóa của Danh mục mặt hàng; quyền theo chức năng "Danh mục mặt hàng"
    /// ("Xóa khỏi hệ thống" chỉ quản trị).
    /// </summary>
    internal sealed partial class ServiceOrderView
    {
        private ThemedContextMenu _groupMenu;
        private ThemedContextMenu _productMenu;

        internal ThemedContextMenu GroupMenuForTest { get { return _groupMenu; } }
        internal ThemedContextMenu ProductMenuForTest { get { return _productMenu; } }

        private bool CanCatalog(int mode)
        {
            return AppSession.Can(_session, ProductText.FunctionName, mode);
        }

        private void AttachPickerMenus()
        {
            BuildGroupMenu();
            BuildProductMenu();
        }

        private void BuildGroupMenu()
        {
            TreeView tree = _menuPicker.GroupTree;
            var menu = new ThemedContextMenu();
            ToolStripMenuItem add = menu.AddItem("Thêm mới", delegate { ShowPickerGroupDialog(null, null); });
            ToolStripMenuItem addChild = menu.AddItem("Thêm con", delegate { ShowPickerGroupDialog(null, _menuPicker.SelectedGroupId); });
            ToolStripMenuItem edit = menu.AddItem("Chỉnh sửa", delegate { EditPickerGroup(); });
            ToolStripMenuItem rename = menu.AddItem("Đổi tên", Keys.F2, delegate { if (tree.SelectedNode != null) tree.SelectedNode.BeginEdit(); });
            ToolStripMenuItem delete = menu.AddItem("Xóa", delegate { DeletePickerGroup(); });
            ToolStripMenuItem trash = menu.AddItem(RecycleText.TrashNodeTitle, delegate { OpenPickerGroupTrash(); });
            menu.AddSeparator();
            menu.AddItem("Làm mới", delegate { ReloadPicker(null); });
            menu.AddItem("Mở rộng", delegate { if (tree.SelectedNode != null) tree.SelectedNode.ExpandAll(); });
            menu.AddItem("Thu gọn", delegate { if (tree.SelectedNode != null) tree.SelectedNode.Collapse(); });

            menu.Opening += delegate
            {
                bool realGroup = _menuPicker.SelectedGroupId.Length > 0;
                add.Enabled = CanCatalog(RoleModes.Add);
                addChild.Enabled = add.Enabled && realGroup;
                edit.Enabled = CanCatalog(RoleModes.Edit) && realGroup;
                rename.Enabled = edit.Enabled;
                delete.Enabled = CanCatalog(RoleModes.Remove) && realGroup;
                trash.Enabled = CanCatalog(RoleModes.Remove);
            };

            tree.LabelEdit = true;
            tree.BeforeLabelEdit += delegate(object sender, NodeLabelEditEventArgs e)
            {
                if (string.IsNullOrEmpty(e.Node.Tag as string) || !CanCatalog(RoleModes.Edit))
                    e.CancelEdit = true;
            };
            tree.AfterLabelEdit += RenamePickerGroup;
            tree.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (tree.SelectedNode != null && tree.SelectedNode.IsEditing)
                    return;
                if (e.KeyData == Keys.Delete)
                {
                    DeletePickerGroup();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                else if (e.KeyData == (Keys.Shift | Keys.Delete))
                {
                    DeletePickerGroupPermanently();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            tree.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                TreeNode node = tree.GetNodeAt(e.Location);
                if (node != null)
                    tree.SelectedNode = node;
                menu.Show(tree, e.Location);
            };
            tree.Disposed += delegate { menu.Dispose(); };
            _groupMenu = menu;
        }

        private void BuildProductMenu()
        {
            DataGridView grid = _menuPicker.ProductGrid;
            var menu = new ThemedContextMenu();
            ToolStripMenuItem add = menu.AddItem("Thêm mới", delegate { AddPickerProduct(); });
            ToolStripMenuItem edit = menu.AddItem("Chỉnh sửa", delegate { EditPickerProduct(); });
            ToolStripMenuItem recycle = menu.AddItem("Chuyển thùng rác", delegate { MovePickerProductToRecycle(); });
            ToolStripMenuItem permanentDelete = menu.AddItem("Xóa khỏi hệ thống", delegate { DeletePickerProductPermanently(); });
            menu.AddSeparator();
            menu.AddItem("Làm mới", delegate { ReloadPicker(null); });
            ToolStripMenuItem copyCell = menu.AddItem("Sao chép ô", delegate { DetailGridMenu.CopyCell(grid); });
            ToolStripMenuItem copyRow = menu.AddItem("Sao chép dòng", delegate { DetailGridMenu.CopySelection(grid); });
            menu.AddSeparator();
            menu.AddItem("Tự động dãn cột", delegate { DetailGridMenu.AutoFit(grid); });
            ToolStripMenuItem columns = menu.AddItem("Cột hiển thị", null);
            menu.AddSeparator();
            menu.AddItem("Xuất dữ liệu Excel", delegate { GridExcelExporter.Export(this, grid, "MatHang", null, null); });
            menu.AddItem("In danh sách", delegate { ListPrintCoordinator.PrintGrid(grid, "Danh sách mặt hàng"); });

            menu.Opening += delegate
            {
                ServiceMenuItem selected = _menuPicker.SelectedItem;
                bool hasItem = selected != null;
                bool isMilkTea = hasItem && selected.IsMilkTeaProduct;
                bool canRemove = CanCatalog(RoleModes.Remove) && hasItem && !isMilkTea;
                add.Enabled = CanCatalog(RoleModes.Add);
                edit.Enabled = CanCatalog(RoleModes.Edit) && hasItem && !isMilkTea;
                recycle.Enabled = canRemove;
                permanentDelete.Enabled = canRemove && CanDeletePickerProductPermanently();
                copyCell.Enabled = DetailGridMenu.BuildCellCopyText(grid) != null;
                copyRow.Enabled = DetailGridMenu.BuildSelectionCopyText(grid) != null;
                FillPickerColumnsMenu(columns, grid, menu);
            };

            grid.MouseDown += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Right)
                    return;
                DataGridView.HitTestInfo hit = grid.HitTest(e.X, e.Y);
                if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0)
                    grid.CurrentCell = grid.Rows[hit.RowIndex].Cells[hit.ColumnIndex];
                menu.Show(grid, e.Location);
            };
            grid.Disposed += delegate { menu.Dispose(); };
            _productMenu = menu;
        }

        /// <summary>Cột hiển thị của lưới mặt hàng: mở hộp Chọn cột hiển thị; thiếu quyền xem giá thì khóa cột giá.</summary>
        private void FillPickerColumnsMenu(ToolStripMenuItem columns, DataGridView grid, ThemedContextMenu menu)
        {
            if (!_canViewPrice)
                Dialogs.ColumnChooserDialog.SetLockedColumns(grid, new[] { "colProdPrice" });
            Dialogs.ColumnChooserDialog.Attach(columns, grid, null);
        }

        /// <summary>Tải lại cây nhóm và lưới mặt hàng, giữ nhóm đang chọn; chọn lại mặt hàng vừa lưu nếu có.</summary>
        private void ReloadPicker(string selectProductId)
        {
            string groupId = _menuPicker.SelectedGroupId;
            List<ProductGroupRow> menuGroups = _service.LoadMenuGroups();
            _menuPicker.SetData(menuGroups, LoadMenuItemsWithMilkTea(), _service.LoadMenuImages(menuGroups));
            _menuPicker.SelectGroup(groupId);
            if (!string.IsNullOrEmpty(selectProductId))
                _menuPicker.SelectProductById(selectProductId);
        }

        // ------------------------------------------------------------------ Nhóm mặt hàng

        private void ShowPickerGroupDialog(ProductGroupRow group, string parentId)
        {
            using (var dlg = new ProductGroupEditDialog(_session, group, parentId))
            {
                dlg.Saved += delegate
                {
                    ReloadPicker(null);
                    _menuPicker.SelectGroup(dlg.SavedId);
                };
                dlg.ShowDialog(this);
            }
        }

        private void EditPickerGroup()
        {
            string id = _menuPicker.SelectedGroupId;
            if (id.Length == 0 || !CanCatalog(RoleModes.Edit))
                return;
            ProductGroupRow group = new ProductGroupRepository(_session.DatabasePath).Load(id);
            if (group != null)
                ShowPickerGroupDialog(group, null);
        }

        private void DeletePickerGroup()
        {
            string id = _menuPicker.SelectedGroupId;
            if (id.Length == 0 || !CanCatalog(RoleModes.Remove))
                return;
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            string error;
            try
            {
                string actorId = _session == null ? null : _session.UserId;
                error = new ProductGroupRepository(_session.DatabasePath).MoveToRecycle(
                    id,
                    actorId,
                    name => AuditText.ProductGroupRecycledEntries(_session.DatabasePath, _session, id, name));
            }
            catch (DataAccessException ex)
            {
                LastWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Error(this, LastWarningForTest);
                return;
            }
            if (error != null)
            {
                LastWarningForTest = error;
                if (!SuppressPopup)
                    Msg.Warning(this, error);
                return;
            }
            LastWarningForTest = null;
            ReloadPicker(null);
        }

        private void DeletePickerGroupPermanently()
        {
            string id = _menuPicker.SelectedGroupId;
            if (id.Length == 0 || !CanCatalog(RoleModes.Remove))
                return;
            if (!CanDeletePickerProductPermanently())
            {
                LastWarningForTest = RecycleText.PermanentDeleteAdminOnly;
                if (!SuppressPopup)
                    Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;
            string error;
            try
            {
                error = new ProductGroupRepository(_session.DatabasePath).Delete(
                    id,
                    name => AuditText.ProductGroupDeletedEntries(_session.DatabasePath, _session, id, name));
            }
            catch (DataAccessException ex)
            {
                LastWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Error(this, LastWarningForTest);
                return;
            }
            if (error != null)
            {
                LastWarningForTest = error;
                if (!SuppressPopup)
                    Msg.Warning(this, error);
                return;
            }
            LastWarningForTest = null;
            ReloadPicker(null);
        }

        private void OpenPickerGroupTrash()
        {
            if (!CanCatalog(RoleModes.Remove))
                return;
            using (RecycleBinDialog dlg = CreatePickerGroupTrashDialog())
            {
                dlg.ShowDialog(FindForm());
                if (dlg.Changed)
                    ReloadPicker(null);
            }
        }

        internal RecycleBinDialog CreatePickerGroupTrashDialogForTest()
        {
            return CreatePickerGroupTrashDialog();
        }

        private RecycleBinDialog CreatePickerGroupTrashDialog()
        {
            var repo = new ProductGroupRepository(_session.DatabasePath);
            string actorId = _session == null ? null : _session.UserId;
            bool canRemove = CanCatalog(RoleModes.Remove);
            return new RecycleBinDialog(
                "Nhóm mặt hàng",
                delegate
                {
                    var list = new List<LookupItem>();
                    foreach (ProductGroupRow row in repo.LoadRecycled())
                        list.Add(new LookupItem { Id = row.Id, Name = row.Name });
                    return list;
                },
                id => repo.Restore(id, actorId),
                id => repo.Delete(id, name => AuditText.ProductGroupDeletedEntries(_session.DatabasePath, _session, id, name)),
                _ => RecycleText.RestoreConfirm(1),
                _ => RecycleText.PermanentConfirm(1),
                canRemove,
                canRemove && CanDeletePickerProductPermanently());
        }

        private void RenamePickerGroup(object sender, NodeLabelEditEventArgs e)
        {
            string id = e.Node.Tag as string;
            string name = e.Label == null ? null : e.Label.Trim();
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name))
            {
                e.CancelEdit = true;
                return;
            }
            var repo = new ProductGroupRepository(_session.DatabasePath);
            ProductGroupRow group = repo.Load(id);
            if (group == null)
            {
                e.CancelEdit = true;
                return;
            }
            group.Name = name;
            string error;
            try
            {
                repo.Save(
                    group,
                    _session.UserId,
                    out error,
                    savedId => AuditText.ProductGroupSavedEntries(_session.DatabasePath, _session, false, savedId, group.Name));
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không ghi được dữ liệu: " + UserError.Text(ex));
                e.CancelEdit = true;
                return;
            }
            if (error != null)
            {
                Msg.Warning(this, error);
                e.CancelEdit = true;
                return;
            }
            // Tải lại sau khi cây xong việc sửa nhãn (không dựng lại cây ngay trong sự kiện của nó).
            BeginInvoke((Action)delegate { ReloadPicker(null); _menuPicker.SelectGroup(id); });
        }

        // ------------------------------------------------------------------ Mặt hàng

        private void AddPickerProduct()
        {
            if (!CanCatalog(RoleModes.Add))
                return;
            string groupId = _menuPicker.SelectedGroupId;
            if (groupId.Length == 0)
            {
                using (var picker = new ProductGroupPickerDialog(_session))
                {
                    if (picker.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(picker.SelectedGroupId))
                        return;
                    groupId = picker.SelectedGroupId;
                }
            }
            ShowPickerProductDialog(null, groupId);
        }

        private void EditPickerProduct()
        {
            ServiceMenuItem item = _menuPicker.SelectedItem;
            if (item != null && !item.IsMilkTeaProduct && CanCatalog(RoleModes.Edit))
                ShowPickerProductDialog(item.Id, null);
        }

        // Làm mới ngay mỗi lần hộp lưu (nút "Lưu" giữ hộp mở); đóng hộp sau khi xóa thì làm mới thêm lần nữa.
        private void ShowPickerProductDialog(string id, string groupId)
        {
            var ids = new List<string>();
            foreach (DataGridViewRow r in _menuPicker.ProductGrid.Rows)
            {
                var it = r.Tag as ServiceMenuItem;
                if (it != null)
                    ids.Add(it.Id);
            }
            using (var dlg = new ProductEditDialog(_session, id, groupId, ids))
            {
                dlg.Saved += delegate { ReloadPicker(dlg.SavedId); };
                dlg.ShowDialog(this);
                if (dlg.Deleted)
                    ReloadPicker(null);
            }
        }

        private bool CanDeletePickerProductPermanently()
        {
            bool sessionAdmin = _session != null && _session.IsAdmin;
            bool currentAdmin = AppSession.Current == null || AppSession.Current.IsAdmin;
            return sessionAdmin && currentAdmin;
        }

        private void MovePickerProductToRecycle()
        {
            ServiceMenuItem item = _menuPicker.SelectedItem;
            if (item == null || item.IsMilkTeaProduct || !CanCatalog(RoleModes.Remove))
                return;
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.MoveConfirm(1)))
                return;
            ProductDeleteResult result;
            try
            {
                string actorId = _session == null ? null : _session.UserId;
                result = new ProductRepository(_session.DatabasePath).MoveProductToRecycle(item.Id, actorId,
                    delegate (string deletedName)
                    {
                        return AuditText.ProductRecycledEntries(_session, item.Id, deletedName);
                    });
            }
            catch (DataAccessException ex)
            {
                LastWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Error(this, LastWarningForTest);
                return;
            }
            if (!result.Ok)
            {
                LastWarningForTest = result.ErrorMessage;
                if (!SuppressPopup)
                    Msg.Warning(this, result.ErrorMessage);
                return;
            }
            LastWarningForTest = null;
            ReloadPicker(null);
        }

        private void DeletePickerProductPermanently()
        {
            ServiceMenuItem item = _menuPicker.SelectedItem;
            if (item == null || item.IsMilkTeaProduct || !CanCatalog(RoleModes.Remove))
                return;
            if (!CanDeletePickerProductPermanently())
            {
                LastWarningForTest = RecycleText.PermanentDeleteAdminOnly;
                if (!SuppressPopup)
                    Msg.Warning(this, RecycleText.PermanentDeleteAdminOnly);
                return;
            }
            if (!SuppressPopup && !Msg.Confirm(this, RecycleText.PermanentConfirm(1)))
                return;
            ProductDeleteResult result;
            try
            {
                result = new ProductRepository(_session.DatabasePath).DeleteProduct(item.Id,
                    delegate (string deletedName)
                    {
                        return AuditText.ProductDeletedEntries(_session, item.Id, deletedName);
                    });
            }
            catch (DataAccessException ex)
            {
                LastWarningForTest = "Không xóa được dữ liệu: " + UserError.Text(ex);
                if (!SuppressPopup)
                    Msg.Error(this, LastWarningForTest);
                return;
            }
            if (!result.Ok)
            {
                LastWarningForTest = result.ErrorMessage;
                if (!SuppressPopup)
                    Msg.Warning(this, result.ErrorMessage);
                return;
            }
            LastWarningForTest = null;
            ReloadPicker(null);
        }
    }
}
