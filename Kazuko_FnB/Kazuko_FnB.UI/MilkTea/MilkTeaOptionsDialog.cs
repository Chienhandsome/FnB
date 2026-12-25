using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Hộp phụ "Các mức đường, đá" (docs/specs/kivaro-tra-sua/giao-dien.md §4).</summary>
    internal sealed class MilkTeaOptionsDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly MilkTeaService _service;
        private readonly bool _canEdit;
        private readonly Font _bodyFont;

        private readonly ThemedTabControl _tabs = new ThemedTabControl { Dock = DockStyle.Fill };
        private readonly TabPage _tabSugar = new TabPage("Đường");
        private readonly TabPage _tabIce = new TabPage("Đá");

        private readonly ThemedCheckBox _chkSugarReq = new ThemedCheckBox { Text = "Bắt buộc chọn mức đường", AutoSize = false };
        private readonly ThemedCheckBox _chkIceReq = new ThemedCheckBox { Text = "Bắt buộc chọn mức đá", AutoSize = false };
        private readonly DataGridView _gridSugar = new DataGridView { Dock = DockStyle.Fill };
        private readonly DataGridView _gridIce = new DataGridView { Dock = DockStyle.Fill };

        private readonly FlatButton _btnSave;
        private readonly FlatButton _btnClose;
        private bool _updatingCheck;

        public MilkTeaOptionsDialog(UserSession session)
            : base("CÁC MỨC ĐƯỜNG, ĐÁ", "Thiết lập các mức đường, đá và mức mặc định khi chọn ly", 600, 470)
        {
            if (session == null)
                throw new ArgumentNullException("session");
            _session = session;
            _service = new MilkTeaService(session.DatabasePath);
            _canEdit = MilkTeaService.CanEdit(session);
            _bodyFont = AppFonts.Body(ThemeManager.BodyFontSize);

            AllowResize = true;
            _btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnSave = AddButton("Lưu", "primary", delegate { DoSave(); });
            _btnSave.Enabled = _canEdit;
            CancelButton = _btnClose;
            AcceptButton = _btnSave;

            BuildLayout();
            LoadData();
            ApplyDialogTheme();
        }

        private void BuildLayout()
        {
            BuildGroupTab(_tabSugar, _chkSugarReq, _gridSugar);
            BuildGroupTab(_tabIce, _chkIceReq, _gridIce);
            _tabs.TabPages.Add(_tabSugar);
            _tabs.TabPages.Add(_tabIce);
            Body.Controls.Add(_tabs);
        }

        private void BuildGroupTab(TabPage page, ThemedCheckBox chkRequired, DataGridView grid)
        {
            float s = Dpi;
            page.Padding = new Padding((int)Math.Round(8 * s));

            var topBar = new Panel { Dock = DockStyle.Top, Height = (int)Math.Round(34 * s) };
            chkRequired.Dock = DockStyle.Fill;
            chkRequired.Font = _bodyFont;
            chkRequired.Enabled = _canEdit;
            topBar.Controls.Add(chkRequired);

            var btnBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = (int)Math.Round(42 * s),
                Padding = new Padding(0, (int)Math.Round(6 * s), 0, (int)Math.Round(2 * s)),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            FlatButton btnAdd = MakeActionButton("Thêm mức", "add", s, delegate { AddOptionRow(grid); });
            FlatButton btnDel = MakeActionButton("Xóa", "danger", s, delegate { DeleteSelectedRow(grid); });
            FlatButton btnUp = MakeActionButton("Lên", null, s, delegate { MoveSelectedRow(grid, -1); });
            FlatButton btnDown = MakeActionButton("Xuống", null, s, delegate { MoveSelectedRow(grid, 1); });
            btnAdd.Enabled = _canEdit;
            btnDel.Enabled = _canEdit;
            btnUp.Enabled = _canEdit;
            btnDown.Enabled = _canEdit;
            btnBar.Controls.AddRange(new Control[] { btnAdd, btnDel, btnUp, btnDown });

            ConfigureOptionGrid(grid, s);

            page.Controls.Add(grid);
            page.Controls.Add(btnBar);
            page.Controls.Add(topBar);
            grid.BringToFront();
        }

        private void ConfigureOptionGrid(DataGridView grid, float s)
        {
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowHeadersVisible = false;
            grid.AutoGenerateColumns = false;
            grid.ReadOnly = !_canEdit;
            grid.Font = _bodyFont;
            grid.RowTemplate.Height = Math.Max((int)Math.Round(30 * s), 28);
            grid.ColumnHeadersHeight = (int)Math.Round(32 * s);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            grid.CurrentCellDirtyStateChanged += delegate
            {
                if (grid.IsCurrentCellDirty && grid.CurrentCell is DataGridViewCheckBoxCell)
                    grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            grid.CellValueChanged += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (_updatingCheck || e.RowIndex < 0 || e.ColumnIndex != 1)
                    return;
                if (Convert.ToBoolean(grid.Rows[e.RowIndex].Cells[1].Value ?? false))
                    EnforceSingleDefault(grid, e.RowIndex);
            };

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colName",
                HeaderText = "Tên mức",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MaxInputLength = 100,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "colDefault",
                HeaderText = "Mặc định",
                Width = (int)Math.Round(90 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private FlatButton MakeActionButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)Math.Round(70 * s), TextRenderer.MeasureText(text, _bodyFont).Width + (int)Math.Round(24 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Size = new Size(w, (int)Math.Round(32 * s)),
                Margin = new Padding(0, 0, (int)Math.Round(6 * s), 0),
                Radius = (int)Math.Round(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private void LoadData()
        {
            List<MilkTeaOptionGroup> groups = _service.LoadOptionGroups();
            List<MilkTeaOption> options = _service.LoadOptions();
            if (groups.Count == 0 && options.Count == 0)
            {
                // Chưa có tệp phụ: hiển thị mặc định trong bộ nhớ, chỉ tạo tệp khi người dùng bấm Lưu.
                groups = MilkTeaStore.BuildDefaultOptionGroups();
                options = MilkTeaStore.BuildDefaultOptions();
            }

            MilkTeaOptionGroup sugarGrp = groups.Find(g => g.Group == MilkTeaOptionGroupKind.Sugar);
            MilkTeaOptionGroup iceGrp = groups.Find(g => g.Group == MilkTeaOptionGroupKind.Ice);
            _chkSugarReq.Checked = sugarGrp == null || sugarGrp.IsRequired;
            _chkIceReq.Checked = iceGrp == null || iceGrp.IsRequired;

            FillGrid(_gridSugar, options.FindAll(o => o.Group == MilkTeaOptionGroupKind.Sugar));
            FillGrid(_gridIce, options.FindAll(o => o.Group == MilkTeaOptionGroupKind.Ice));
        }

        private void FillGrid(DataGridView grid, List<MilkTeaOption> items)
        {
            _updatingCheck = true;
            try
            {
                grid.Rows.Clear();
                for (int i = 0; i < items.Count; i++)
                {
                    MilkTeaOption o = items[i];
                    int idx = grid.Rows.Add(o.Name, o.IsDefault);
                    grid.Rows[idx].Tag = o.Id;
                }
            }
            finally
            {
                _updatingCheck = false;
            }
        }

        private void AddOptionRow(DataGridView grid)
        {
            if (!_canEdit)
                return;
            int idx = grid.Rows.Add("", grid.Rows.Count == 0);
            grid.Rows[idx].Tag = "";
            grid.ClearSelection();
            grid.Rows[idx].Selected = true;
            grid.CurrentCell = grid.Rows[idx].Cells[0];
            grid.BeginEdit(true);
        }

        private void DeleteSelectedRow(DataGridView grid)
        {
            if (!_canEdit || grid.CurrentRow == null)
                return;
            grid.Rows.RemoveAt(grid.CurrentRow.Index);
        }

        private void MoveSelectedRow(DataGridView grid, int delta)
        {
            if (!_canEdit || grid.CurrentRow == null)
                return;
            int idx = grid.CurrentRow.Index;
            int target = idx + (delta < 0 ? -1 : 1);
            if (target < 0 || target >= grid.Rows.Count)
                return;

            object nameVal = grid.Rows[idx].Cells[0].Value;
            object defVal = grid.Rows[idx].Cells[1].Value;
            object tagVal = grid.Rows[idx].Tag;

            _updatingCheck = true;
            try
            {
                grid.Rows.RemoveAt(idx);
                grid.Rows.Insert(target, nameVal, defVal);
                grid.Rows[target].Tag = tagVal;
                grid.ClearSelection();
                grid.Rows[target].Selected = true;
                grid.CurrentCell = grid.Rows[target].Cells[0];
            }
            finally
            {
                _updatingCheck = false;
            }
        }

        private void EnforceSingleDefault(DataGridView grid, int checkedRowIndex)
        {
            _updatingCheck = true;
            try
            {
                for (int i = 0; i < grid.Rows.Count; i++)
                {
                    if (i != checkedRowIndex)
                        grid.Rows[i].Cells[1].Value = false;
                }
            }
            finally
            {
                _updatingCheck = false;
            }
        }

        private void DoSave()
        {
            if (!_canEdit)
                return;
            _gridSugar.EndEdit();
            _gridIce.EndEdit();

            var groups = new List<MilkTeaOptionGroup>
            {
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Sugar, Name = "Đường", IsRequired = _chkSugarReq.Checked },
                new MilkTeaOptionGroup { Group = MilkTeaOptionGroupKind.Ice, Name = "Đá", IsRequired = _chkIceReq.Checked }
            };
            var options = new List<MilkTeaOption>();
            CollectGridOptions(_gridSugar, MilkTeaOptionGroupKind.Sugar, options);
            CollectGridOptions(_gridIce, MilkTeaOptionGroupKind.Ice, options);

            string err;
            try
            {
                if (!_service.SaveOptions(groups, options, out err, _session))
                {
                    Msg.Warning(this, err ?? "Không lưu được các mức đường, đá.");
                    return;
                }
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được các mức đường, đá: " + UserError.Text(ex));
                return;
            }

            RaiseSaved();
            DialogResult = DialogResult.OK;
            Close();
        }

        private static void CollectGridOptions(DataGridView grid, MilkTeaOptionGroupKind kind, List<MilkTeaOption> into)
        {
            for (int i = 0; i < grid.Rows.Count; i++)
            {
                string name = Convert.ToString(grid.Rows[i].Cells[0].Value ?? "").Trim();
                bool isDef = Convert.ToBoolean(grid.Rows[i].Cells[1].Value ?? false);
                into.Add(new MilkTeaOption
                {
                    Id = grid.Rows[i].Tag as string ?? "",
                    Group = kind,
                    Name = name,
                    SortOrder = i + 1,
                    IsDefault = isDef
                });
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _bodyFont.Dispose();
            base.Dispose(disposing);
        }
    }
}
