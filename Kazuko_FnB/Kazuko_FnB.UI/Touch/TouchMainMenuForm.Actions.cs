using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Touch
{
    internal sealed partial class TouchMainMenuForm
    {
        private void WireEvents()
        {
            _btnGroupSystem.Click += delegate { SelectGroup(TouchMenuGroup.System); };
            _btnGroupAdmin.Click += delegate { SelectGroup(TouchMenuGroup.Admin); };
            _btnGroupReports.Click += delegate { SelectGroup(TouchMenuGroup.Reports); };
            _btnGroupHelp.Click += delegate { SelectGroup(TouchMenuGroup.Help); };

            _subGrid.TileTapped += OnSubTileTapped;

            _btnService.Click += delegate { DoOpenService(); };
            _btnInventory.Click += delegate { DoOpenInventory(); };
            _btnQuickNote.Click += delegate { DoOpenQuickNote(); };
            _btnLogout.Click += delegate { DoLogout(); };
            // Quay về menu sau khi đăng ký thì dòng bản quyền đổi theo.
            Activated += delegate { if (_session != null) RefreshChromeTexts(); };
        }

        private void RefreshChromeTexts()
        {
            _lblHeader.Text = TouchMenuCatalog.BuildHeaderTitle(_session);
            _lblLicense.Text = TouchMenuCatalog.BuildLicenseStatusText();
            _lblUser.Text = TouchMenuCatalog.BuildUserStatusText(_session);
            _lblDatabase.Text = TouchMenuCatalog.BuildDatabaseStatusText(_session);
        }

        internal void SelectGroup(TouchMenuGroup group)
        {
            _selectedGroup = group;
            _folderStack.Clear();
            UpdateGroupButtonVisuals();
            RenderSubItems(true);
        }

        private void UpdateGroupButtonVisuals()
        {
            ApplyGroupButtonState(_btnGroupSystem, _selectedGroup == TouchMenuGroup.System);
            ApplyGroupButtonState(_btnGroupAdmin, _selectedGroup == TouchMenuGroup.Admin);
            ApplyGroupButtonState(_btnGroupReports, _selectedGroup == TouchMenuGroup.Reports);
            ApplyGroupButtonState(_btnGroupHelp, _selectedGroup == TouchMenuGroup.Help);
        }

        private static void ApplyGroupButtonState(TouchButton btn, bool selected)
        {
            btn.FillColor = selected ? TouchPalette.MenuGroupSelectedBack : TouchPalette.MenuGroupBack;
            btn.IsSelected = selected;
            btn.Invalidate();
        }

        private void RenderSubItems(bool resetPage)
        {
            if (_selectedGroup == TouchMenuGroup.None)
            {
                _subGrid.SetItems(new List<TouchGridTile>(), true);
                return;
            }

            List<MenuNode> items = _folderStack.Count > 0
                ? TouchMenuCatalog.GetNonSeparatorChildren(_folderStack[_folderStack.Count - 1])
                : TouchMenuCatalog.GetGroupItems(_menuModel, _selectedGroup);

            var tiles = new List<TouchGridTile>(items.Count + (_folderStack.Count > 0 ? 1 : 0));
            if (_folderStack.Count > 0)
            {
                Color backFill = TouchPalette.MenuSubBackButtonBack;
                tiles.Add(new TouchGridTile
                {
                    Tag = BackSentinel,
                    Title = "...",
                    BackColor = backFill,
                    ForeColor = TouchPalette.ReadableForeColor(backFill)
                });
            }

            for (int i = 0; i < items.Count; i++)
            {
                MenuNode item = items[i];
                bool isFolder = !item.IsLeaf;
                Color fill = isFolder ? TouchPalette.MenuSubFolderBack : TouchPalette.MenuSubItemBack;
                tiles.Add(new TouchGridTile
                {
                    Tag = item,
                    Title = item.Title ?? "",
                    BackColor = fill,
                    ForeColor = TouchPalette.ReadableForeColor(fill)
                });
            }

            _subGrid.SetItems(tiles, resetPage);
        }

        private void OnSubTileTapped(object sender, TouchTileTapEventArgs e)
        {
            if (e == null || e.Tile == null)
                return;

            if (ReferenceEquals(e.Tile.Tag, BackSentinel))
            {
                if (_folderStack.Count > 0)
                {
                    _folderStack.RemoveAt(_folderStack.Count - 1);
                    RenderSubItems(true);
                }
                return;
            }

            var node = e.Tile.Tag as MenuNode;
            if (node == null)
                return;

            if (!node.IsLeaf)
            {
                _folderStack.Add(node);
                RenderSubItems(true);
                return;
            }

            HandleLeafNode(node);
        }

        private void HandleLeafNode(MenuNode node)
        {
            switch (node.Action)
            {
                case MenuAction.Logout:
                    DoLogout();
                    break;
                case MenuAction.Exit:
                    DoExit();
                    break;
                default:
                    OpenMenuNode(node);
                    break;
            }
        }

        private void OpenMenuNode(MenuNode node)
        {
            if (node == null || ScreenFactory.RefusedByPlan(this, node))
                return;

            string dbPathBefore = _session.DatabasePath;
            try
            {
                if (ScreenFactory.IsInventoryMenu(node) || ScreenFactory.IsAllWarehousesInventoryMenu(node))
                {
                    if (!InventoryRules.CanView(_session))
                    {
                        ShowWarning(InventoryConstants.NoPermission);
                        return;
                    }
                    using (var stock = new TouchStockForm(_session))
                        stock.ShowDialog(this);
                    AfterScreenClosed(dbPathBefore);
                    return;
                }

                if (TouchReportForm.TryShow(this, node, _session))
                {
                    AfterScreenClosed(dbPathBefore);
                    return;
                }

                if (TouchSystemScreens.TryShow(this, node, _session))
                {
                    AfterScreenClosed(dbPathBefore);
                    return;
                }

                if (ScreenFactory.TryOpen(this, node, _session))
                {
                    AfterScreenClosed(dbPathBefore);
                    return;
                }

                Control view = ScreenFactory.CreateView(node, _session);
                if (view == null)
                {
                    ShowInfo(TouchModeRunner.FeatureInProgressMessage);
                    return;
                }

                using (var host = new TouchScreenHostForm(node.Title, view))
                {
                    host.ShowDialog(this);
                }
                AfterScreenClosed(dbPathBefore);
            }
            catch (Exception ex)
            {
                ShowError("Không mở được chức năng \"" + (node.Title ?? "") + "\": " + UserError.Text(ex));
            }
        }

        private void AfterScreenClosed(string dbPathBefore)
        {
            // Nếu CSDL đang sử dụng đã thay đổi thì quay về màn đăng nhập.
            if (!string.Equals(_session.DatabasePath ?? "", dbPathBefore ?? "", StringComparison.OrdinalIgnoreCase)
                || !string.Equals(AppSession.DatabasePath ?? "", dbPathBefore ?? "", StringComparison.OrdinalIgnoreCase))
            {
                ExitResult = TouchMainMenuResult.Logout;
                _closingApproved = true;
                Close();
                return;
            }

            SystemConfig.Reload(_session.DatabasePath);
            TouchMenuCatalog.RefreshPermissions(_session);
            _menuModel = TouchMenuCatalog.Build(_session);
            ReResolveFolderStack();
            RefreshChromeTexts();
            RenderSubItems(false);
        }

        private void ReResolveFolderStack()
        {
            if (_folderStack.Count == 0 || _selectedGroup == TouchMenuGroup.None)
                return;

            var savedIds = new List<string>(_folderStack.Count);
            for (int i = 0; i < _folderStack.Count; i++)
                savedIds.Add(_folderStack[i].Id);

            _folderStack.Clear();
            List<MenuNode> level = TouchMenuCatalog.GetGroupItems(_menuModel, _selectedGroup);
            for (int i = 0; i < savedIds.Count; i++)
            {
                MenuNode next = FindDirectChildFolder(level, savedIds[i]);
                if (next == null)
                    break;
                _folderStack.Add(next);
                level = TouchMenuCatalog.GetNonSeparatorChildren(next);
            }
        }

        private static MenuNode FindDirectChildFolder(IList<MenuNode> items, string id)
        {
            if (items == null || string.IsNullOrEmpty(id))
                return null;
            for (int i = 0; i < items.Count; i++)
            {
                MenuNode n = items[i];
                if (n != null && !n.IsLeaf && string.Equals(n.Id, id, StringComparison.Ordinal))
                    return n;
            }
            return null;
        }

        private void DoOpenService()
        {
            ExitResult = TouchMainMenuResult.OpenTableMap;
            _closingApproved = true;
            Close();
        }

        private void DoOpenInventory()
        {
            MenuNode invNode = TouchMenuCatalog.FindAllWarehousesInventoryNode(_menuModel);
            if (invNode == null && !InventoryRules.CanView(_session))
            {
                ShowWarning(InventoryConstants.NoPermission);
                return;
            }
            MenuNode target = invNode ?? new MenuNode
            {
                Id = "touch.inventory.all",
                Title = InventoryConstants.AllWarehousesMenuTitle,
                Action = MenuAction.OpenTab
            };
            OpenMenuNode(target);
        }

        private void DoOpenQuickNote()
        {
            using (var form = new TouchQuickNoteForm(_session))
                form.ShowDialog(this);
        }

        private void DoLogout()
        {
            ExitResult = TouchMainMenuResult.Logout;
            _closingApproved = true;
            Close();
        }

        private void DoExit()
        {
            if (!ConfirmExitApplication())
                return;
            ExitResult = TouchMainMenuResult.ExitApplication;
            _closingApproved = true;
            Close();
        }

        private bool ConfirmExitApplication()
        {
            if (ConfirmExitForTest != null)
                return ConfirmExitForTest();
            return TouchConfirmDialog.Ask(
                this,
                "XÁC NHẬN",
                "Bạn có muốn thoát khỏi hệ thống không?",
                SuppressPopup);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_closingApproved && !_previewMode && e.CloseReason == CloseReason.UserClosing)
            {
                if (!ConfirmExitApplication())
                {
                    e.Cancel = true;
                    return;
                }
                ExitResult = TouchMainMenuResult.ExitApplication;
                _closingApproved = true;
            }
            base.OnFormClosing(e);
        }

        private void ShowInfo(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Info(this, message);
        }

        private void ShowWarning(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Warning(this, message);
        }

        private void ShowError(string message)
        {
            LastMessageForTest = message;
            if (!SuppressPopup)
                Msg.Error(this, message);
        }
    }
}
