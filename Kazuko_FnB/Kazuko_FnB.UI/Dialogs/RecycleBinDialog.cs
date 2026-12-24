using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Hộp "Thùng rác" dùng chung cho danh mục không có cây (docs/specs/thung-rac-danh-muc.md §3):
    /// tiêu đề "Dữ liệu &lt;Tên danh mục&gt; bị xóa hoặc không dùng tới.", nút Khôi phục / Xóa vĩnh viễn / Đóng.
    /// Hàm khôi phục và xóa vĩnh viễn trả null khi được, ngược lại trả thông báo (chặn trùng, còn tham chiếu…).
    /// </summary>
    internal sealed class RecycleBinDialog : ThemedDialog
    {
        private readonly Func<IList<LookupItem>> _load;
        private readonly Func<string, string> _restore;
        private readonly Func<string, string> _deletePermanently;
        private readonly Func<string, string> _restoreConfirm;
        private readonly Func<string, string> _permanentConfirm;
        private readonly DataGridView _grid = new DataGridView();
        private readonly FlatButton _btnRestore;
        private readonly FlatButton _btnDelete;

        /// <summary>Có khôi phục hoặc xóa vĩnh viễn ít nhất một mục (để màn gọi nạp lại).</summary>
        public bool Changed { get; private set; }

        internal DataGridView GridForTest { get { return _grid; } }
        internal FlatButton RestoreButtonForTest { get { return _btnRestore; } }
        internal FlatButton DeleteButtonForTest { get { return _btnDelete; } }
        internal bool SuppressConfirmForTest { get; set; }
        internal string LastErrorForTest { get; private set; }

        public RecycleBinDialog(
            string catalogName,
            Func<IList<LookupItem>> load,
            Func<string, string> restore,
            Func<string, string> deletePermanently,
            Func<string, string> restoreConfirm,
            Func<string, string> permanentConfirm,
            bool canRestore,
            bool canDeletePermanently)
            : base("Thùng rác", "Dữ liệu " + catalogName + " bị xóa hoặc không dùng tới.", 460, 420)
        {
            _load = load;
            _restore = restore;
            _deletePermanently = deletePermanently;
            _restoreConfirm = restoreConfirm;
            _permanentConfirm = permanentConfirm;
            float s = Dpi;

            FlatButton exit = AddButton("Đóng", null, delegate { Close(); });
            _btnDelete = AddButton(RecycleText.PermanentDeleteMenu, "danger", delegate { DeleteSelected(); });
            _btnRestore = AddButton(RecycleText.RestoreMenu, "primary", delegate { RestoreSelected(); });
            CancelButton = exit;
            _btnRestore.Visible = canRestore;
            _btnDelete.Visible = canDeletePermanently;

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.ColumnHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)(30 * s);
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });
            Body.Controls.Add(_grid);
            _grid.SelectionChanged += delegate { UpdateButtons(); };

            Reload();
        }

        private string SelectedId
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as string; }
        }

        private string SelectedName
        {
            get { return _grid.CurrentRow == null ? "" : Convert.ToString(_grid.CurrentRow.Cells[0].Value); }
        }

        private void Reload()
        {
            _grid.Rows.Clear();
            try
            {
                foreach (LookupItem item in _load())
                {
                    int index = _grid.Rows.Add(item.Name);
                    _grid.Rows[index].Tag = item.Id;
                }
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Không tải được thùng rác: " + UserError.Text(ex));
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasRow = SelectedId != null;
            _btnRestore.Enabled = hasRow;
            _btnDelete.Enabled = hasRow;
        }

        private void RestoreSelected()
        {
            Run(_restoreConfirm, _restore, "Không khôi phục được dữ liệu: ");
        }

        private void DeleteSelected()
        {
            Run(_permanentConfirm, _deletePermanently, "Không xóa được dữ liệu: ");
        }

        private void Run(Func<string, string> confirm, Func<string, string> action, string failPrefix)
        {
            string id = SelectedId;
            if (id == null || action == null)
                return;
            if (confirm != null && !SuppressConfirmForTest && !Msg.Confirm(this, confirm(SelectedName)))
                return;
            LastErrorForTest = null;
            string error;
            try
            {
                error = action(id);
            }
            catch (DataAccessException ex)
            {
                LastErrorForTest = failPrefix + UserError.Text(ex);
                if (!SuppressConfirmForTest)
                    Msg.Error(this, LastErrorForTest);
                return;
            }
            if (error != null)
            {
                LastErrorForTest = error;
                if (!SuppressConfirmForTest)
                    Msg.Warning(this, error);
                return;
            }
            Changed = true;
            Reload();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeApplier.ApplyGrid(_grid, ThemeManager.Current);
        }
    }
}
