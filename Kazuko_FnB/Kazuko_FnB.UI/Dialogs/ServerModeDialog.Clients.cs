using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>Danh sách máy con ở máy chủ: thêm, đổi tên, gỡ.</summary>
    internal sealed partial class ServerModeDialog
    {
        private readonly DataGridView _grid = new DataGridView();
        private readonly Timer _refresh = new Timer { Interval = 10000 };
        private FlatButton _btnAdd, _btnRename, _btnRemove;

        private void BuildClients(float s)
        {
            _btnRemove = AddButton("Gỡ máy con", "danger", delegate { RemoveClient(); });
            _btnRename = AddButton("Đổi tên", null, delegate { RenameClient(); });
            _btnAdd = AddButton("Thêm máy con", "primary", delegate { AddClient(); });
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = _grid.AllowUserToDeleteRows = _grid.AllowUserToResizeRows = false;
            _grid.MultiSelect = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.RowTemplate.Height = (int)(30 * s);
            foreach (string title in new[] { "Tên", "Máy", "Lần cuối thấy", "Phiên bản" })
                _grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = title,
                    SortMode = DataGridViewColumnSortMode.NotSortable,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                    FillWeight = title == "Phiên bản" ? 60 : 100
                });
            _grid.SelectionChanged += delegate { UpdateClientButtons(); };
            _refresh.Tick += delegate { LoadClients(false); };
        }

        private ClientMachine Selected
        {
            get { return _grid.CurrentRow == null ? null : _grid.CurrentRow.Tag as ClientMachine; }
        }

        private void LoadClients(bool showError)
        {
            if (_busy || !ServerModeStore.IsOn)
                return;
            string keep = Selected == null ? null : Selected.Id;
            List<ClientMachine> list;
            try
            {
                list = ClientRegistry.Load();
            }
            catch (DataAccessException ex)
            {
                if (showError)
                    Msg.Error(this, "Không tải được danh sách máy con. " + UserError.Text(ex));
                return;
            }
            _grid.Rows.Clear();
            int allowed = SharedLicence.Allowed();
            _progress.Text = "Đã ghép " + list.Count + (allowed == int.MaxValue ? "" : "/" + allowed) + " máy con.";
            foreach (ClientMachine m in list)
            {
                string seen = _grid.Rows.Count < allowed ? SeenText(m.LastSeen) : "Vượt số máy của key";
                int i = _grid.Rows.Add(m.DisplayName, m.MachineName, seen, m.Version);
                _grid.Rows[i].Tag = m;
                if (m.Id == keep)
                    _grid.CurrentCell = _grid.Rows[i].Cells[0];
            }
            UpdateClientButtons();
        }

        private static string SeenText(DateTime? seen)
        {
            if (seen == null)
                return "Chưa thấy";
            // Máy con báo 30 giây một lần.
            return (DateTime.Now - seen.Value).TotalSeconds < 75
                ? "Đang dùng"
                : seen.Value.ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        private void UpdateClientButtons()
        {
            bool on = ServerModeStore.IsOn;
            _btnAdd.Visible = _btnRename.Visible = _btnRemove.Visible = _grid.Visible = on;
            _btnAdd.Enabled = !_busy;
            _btnRename.Enabled = _btnRemove.Enabled = !_busy && Selected != null;
            _refresh.Enabled = on;
        }

        private void AddClient()
        {
            if (!KazukoConnection.IsServed(_session.DatabasePath))
            {
                Msg.Warning(this, "Dữ liệu đang mở nằm ngoài thư mục của máy chủ nên máy con không mở được. Hãy đăng nhập bằng dữ liệu của máy chủ.");
                return;
            }
            string full = SharedLicence.WhyFull(_grid.Rows.Count);
            // Máy đang có trong danh sách vẫn cần ghép lại được (cài lại Windows, đổi máy chủ), nên chỉ hỏi chứ không chặn.
            if (full != null && (_grid.Rows.Count == 0 || !Msg.Confirm(this, full + Environment.NewLine + "Chỉ ghép lại được máy đã có trong danh sách. Tiếp tục?")))
            {
                if (_grid.Rows.Count == 0)
                    Msg.Warning(this, full);
                return;
            }
            using (var dlg = new AddClientDialog(_session))
                dlg.ShowDialog(this);
            LoadClients(true);
        }

        private void RenameClient()
        {
            ClientMachine m = Selected;
            if (m == null)
                return;
            string name = PromptDialog.Ask(this, "Đổi tên máy con", "Tên hiện trong danh sách, ví dụ Quầy 2", m.DisplayName);
            if (name != null)
                Change(delegate { ClientRegistry.Rename(m.Id, name.Length > 100 ? name.Substring(0, 100) : name); });
        }

        private void RemoveClient()
        {
            ClientMachine m = Selected;
            if (m == null || !Msg.Confirm(this, "Gỡ " + m.DisplayName + "? Máy này sẽ bị ngắt trong vòng 1 phút. Muốn dùng lại phải ghép lại."))
                return;
            Change(delegate { ClientRegistry.Remove(m.Id); });
        }

        private void Change(Action work)
        {
            try
            {
                work();
            }
            catch (DataAccessException ex)
            {
                Msg.Error(this, "Chưa lưu được. " + UserError.Text(ex));
            }
            LoadClients(true);
        }
    }
}
