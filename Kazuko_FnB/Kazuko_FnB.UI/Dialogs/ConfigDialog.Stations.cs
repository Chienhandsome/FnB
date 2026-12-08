using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Trang "Trạm chế biến" trong hộp Cấu hình toàn hệ thống (docs/specs/tram-che-bien/giao-dien.md §1).
    /// Mọi thao tác Thêm / Sửa / Xóa / Lên / Xuống ghi thẳng vào file phụ &lt;CSDL&gt;_TRAM.FDB.
    /// </summary>
    internal sealed partial class ConfigDialog
    {
        private DataGridView _stationsGrid;
        private List<KitchenStation> _stationsData = new List<KitchenStation>();
        private FlatButton _btnStationAdd;
        private FlatButton _btnStationEdit;
        private FlatButton _btnStationDelete;
        private FlatButton _btnStationUp;
        private FlatButton _btnStationDown;
        private FlatButton _btnStationTest;

        internal DataGridView StationsGridForTest { get { return _stationsGrid; } }

        /// <summary>Chọn trực tiếp trang "Trạm chế biến" (dùng khi mở từ nút Danh mục của combo Trạm ở hộp sửa nhóm).</summary>
        internal void SelectKitchenStationsGroup()
        {
            int idx = _vm.Groups.FindIndex(g => _vm.IsKitchenStationsGroup(g));
            if (idx >= 0 && idx < _groups.Items.Count)
                _groups.SelectedIndex = idx;
        }

        private void BuildStationsPage()
        {
            _building = true;
            _flow.SuspendLayout();
            foreach (Control c in _flow.Controls.Cast<Control>().ToList())
            {
                _flow.Controls.Remove(c);
                c.Dispose();
            }

            float s = Dpi;
            int full = _pageWidth - (int)(8 * s);
            int h = Math.Max((int)(340 * s), _flow.ClientSize.Height - (int)(8 * s));

            var host = new Panel
            {
                Size = new Size(full, h),
                Margin = new Padding(0),
                Tag = "surface"
            };

            var lblHint = new Label
            {
                Dock = DockStyle.Bottom,
                Height = (int)(24 * s),
                Text = "Máy in lưu theo tên; các máy order phải có máy in cùng tên.",
                Tag = "muted",
                UseMnemonic = false,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = (int)(46 * s),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, (int)(6 * s), 0, (int)(4 * s)),
                Tag = "surface"
            };

            _btnStationAdd = MakeStationButton("Thêm", "primary", s, delegate { AddStation(); });
            _btnStationEdit = MakeStationButton("Sửa", null, s, delegate { EditSelectedStation(); });
            _btnStationDelete = MakeStationButton("Xóa", "danger", s, delegate { DeleteSelectedStation(); });
            _btnStationUp = MakeStationButton("Lên", null, s, delegate { MoveSelectedStation(-1); });
            _btnStationDown = MakeStationButton("Xuống", null, s, delegate { MoveSelectedStation(1); });
            _btnStationTest = MakeStationButton("In thử", null, s, delegate { TestPrintSelectedStation(); });

            bar.Controls.AddRange(new Control[]
            {
                _btnStationAdd, _btnStationEdit, _btnStationDelete,
                _btnStationUp, _btnStationDown, _btnStationTest
            });

            _stationsGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                AutoGenerateColumns = false,
                ColumnHeadersHeight = (int)(30 * s),
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
            };
            _stationsGrid.RowTemplate.Height = Math.Max((int)(32 * s), 30);
            _stationsGrid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            _stationsGrid.SelectionChanged += delegate { UpdateStationButtons(); };
            _stationsGrid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    EditSelectedStation();
            };

            _stationsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStationName",
                HeaderText = "Tên trạm",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            _stationsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colStationPrinter",
                HeaderText = "Máy in",
                Width = (int)(185 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
            var colCopies = new DataGridViewTextBoxColumn
            {
                Name = "colStationCopies",
                HeaderText = "Số liên",
                Width = (int)(62 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colCopies.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _stationsGrid.Columns.Add(colCopies);

            var colActive = new DataGridViewTextBoxColumn
            {
                Name = "colStationActive",
                HeaderText = "Đang dùng",
                Width = (int)(86 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            colActive.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _stationsGrid.Columns.Add(colActive);

            // Thứ tự Dock: Bottom trước, Fill sau cùng và BringToFront để không bị che.
            host.Controls.Add(lblHint);
            host.Controls.Add(bar);
            host.Controls.Add(_stationsGrid);
            _stationsGrid.BringToFront();

            _flow.Controls.Add(host);
            _flow.ResumeLayout(true);
            ApplyDialogTheme();
            ReloadStationsGrid(null);
            _building = false;
        }

        private FlatButton MakeStationButton(string text, string tag, float s, EventHandler onClick)
        {
            int w = Math.Max((int)(64 * s), TextRenderer.MeasureText(text, Font).Width + (int)(24 * s));
            var btn = new FlatButton
            {
                Text = text,
                Tag = tag,
                Size = new Size(w, (int)(34 * s)),
                Margin = new Padding(0, 0, (int)(6 * s), 0),
                Radius = (int)(6 * s)
            };
            btn.Click += onClick;
            return btn;
        }

        private void ReloadStationsGrid(string selectId)
        {
            if (_stationsGrid == null || _stationsGrid.IsDisposed)
                return;
            try
            {
                _stationsData = new KitchenStationService(_session.DatabasePath).LoadStations();
            }
            catch (Exception ex)
            {
                _stationsData = new List<KitchenStation>();
                Msg.Error(this, "Không đọc được danh sách trạm chế biến: " + ex.Message);
            }

            _stationsGrid.Rows.Clear();
            int targetRow = -1;
            for (int i = 0; i < _stationsData.Count; i++)
            {
                KitchenStation st = _stationsData[i];
                int idx = _stationsGrid.Rows.Add(
                    st.Name,
                    st.PrinterName,
                    st.Copies.ToString(),
                    st.Active ? "Có" : "Ngừng");
                _stationsGrid.Rows[idx].Tag = st;
                if (!st.Active)
                    _stationsGrid.Rows[idx].DefaultCellStyle.ForeColor = ThemeManager.Current.TextMuted;
                if (!string.IsNullOrEmpty(selectId) && string.Equals(st.Id, selectId, StringComparison.Ordinal))
                    targetRow = idx;
            }

            if (targetRow >= 0)
                SelectStationRow(targetRow);
            else if (_stationsGrid.Rows.Count > 0)
                SelectStationRow(0);
            UpdateStationButtons();
        }

        private void SelectStationRow(int index)
        {
            if (_stationsGrid == null || index < 0 || index >= _stationsGrid.Rows.Count)
                return;
            _stationsGrid.ClearSelection();
            _stationsGrid.Rows[index].Selected = true;
            _stationsGrid.CurrentCell = _stationsGrid.Rows[index].Cells[0];
        }

        private KitchenStation CurrentStation()
        {
            if (_stationsGrid == null || _stationsGrid.CurrentRow == null)
                return null;
            return _stationsGrid.CurrentRow.Tag as KitchenStation;
        }

        private void UpdateStationButtons()
        {
            int count = _stationsGrid != null ? _stationsGrid.Rows.Count : 0;
            int idx = _stationsGrid != null && _stationsGrid.CurrentRow != null ? _stationsGrid.CurrentRow.Index : -1;
            bool has = idx >= 0 && idx < count;
            if (_btnStationEdit != null) _btnStationEdit.Enabled = has;
            if (_btnStationDelete != null) _btnStationDelete.Enabled = has;
            if (_btnStationUp != null) _btnStationUp.Enabled = has && idx > 0;
            if (_btnStationDown != null) _btnStationDown.Enabled = has && idx < count - 1;
            if (_btnStationTest != null) _btnStationTest.Enabled = has;
        }

        private void AddStation()
        {
            using (var dlg = new KitchenStationEditDialog(_session, null))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    ReloadStationsGrid(dlg.SavedId);
            }
        }

        private void EditSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            using (var dlg = new KitchenStationEditDialog(_session, st))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    ReloadStationsGrid(dlg.SavedId);
            }
        }

        private void DeleteSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            if (!Msg.Confirm(this, "Bạn có chắc chắn muốn xóa trạm \"" + st.Name + "\" không?"))
                return;
            string err;
            try
            {
                err = new KitchenStationService(_session.DatabasePath).DeleteStation(st.Id);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không xóa được trạm chế biến: " + ex.Message);
                return;
            }
            if (err != null)
            {
                Msg.Warning(this, err);
                return;
            }
            ReloadStationsGrid(null);
        }

        private void MoveSelectedStation(int delta)
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            try
            {
                if (new KitchenStationService(_session.DatabasePath).MoveStation(st.Id, delta))
                    ReloadStationsGrid(st.Id);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đổi được thứ tự trạm: " + ex.Message);
            }
        }

        private void TestPrintSelectedStation()
        {
            KitchenStation st = CurrentStation();
            if (st == null)
                return;
            string err;
            if (!KitchenPrintCoordinator.PrintTestStation(this, _session.DatabasePath, _session, st, out err))
                Msg.Warning(this, err);
            else
                Msg.Info(this, "Đã gửi phiếu in thử tới máy in \"" + st.PrinterName + "\".");
        }
    }
}
