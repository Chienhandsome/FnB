using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.Remote;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Hộp cấu hình mã ngân hàng (BIN 6 số) và số tài khoản VietQR cho từng tài khoản ngân hàng (spec order-tu-xa Q1).
    /// Đọc danh sách tài khoản từ TableService.LoadBankAccounts(), lưu file vietqr-accounts.dat cạnh DATA.FDB.
    /// Hỗ trợ "Xem thử QR" (1.000 đ, nội dung "TEST") để quét kiểm bằng app ngân hàng ngay trong hộp thoại.
    /// Gọn, không cuộn dọc ở 1366×768 (kể cả 125%/150% DPI).
    /// </summary>
    internal sealed class VietQrAccountsDialog : ThemedDialog
    {
        private readonly UserSession _session;
        private readonly VietQrAccountStore _store;
        private readonly Font _font;
        private readonly Font _boldFont;
        private readonly Font _smallFont;

        private readonly TableLayoutPanel _split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        private readonly Panel _leftPanel = new Panel { Dock = DockStyle.Fill };
        private readonly DataGridView _grid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblHint = new Label { Dock = DockStyle.Bottom, AutoSize = false, UseMnemonic = false, Tag = "muted" };

        private readonly Panel _previewCard = new Panel { Dock = DockStyle.Fill, Tag = "surface" };
        private readonly Label _lblPreviewTitle = new Label
        {
            Text = "Xem thử QR (1.000 đ · TEST)",
            Dock = DockStyle.Top,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            UseMnemonic = false
        };
        private readonly PictureBox _picPreview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
        private readonly Label _lblPreviewInfo = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            TextAlign = ContentAlignment.TopCenter,
            UseMnemonic = false,
            Tag = "muted"
        };

        private readonly FlatButton _btnPreview;

        public VietQrAccountsDialog(UserSession session)
            : base(
                "Tài khoản VietQR",
                "Gán mã ngân hàng (BIN 6 chữ số) và số tài khoản để hiện mã QR chuyển khoản trên điện thoại.",
                820,
                430)
        {
            if (session == null)
                throw new ArgumentNullException("session");

            _session = session;
            _store = new VietQrAccountStore(session.DatabasePath);
            _font = RemoteOrderUi.Font(9.5f, false);
            _boldFont = RemoteOrderUi.Font(9.5f, true);
            _smallFont = RemoteOrderUi.Font(8.5f, false);

            FlatButton btnClose = AddButton("Đóng", null, delegate { DialogResult = DialogResult.Cancel; Close(); });
            _btnPreview = AddButton("Xem thử QR", null, delegate { OnPreviewClick(); });
            AddButton("Lưu", "primary", delegate { OnSaveClick(); });
            CancelButton = btnClose;

            BuildBody(Dpi);
            LoadAccounts();
            ApplyDialogTheme();
        }

        private void BuildBody(float s)
        {
            int gap = (int)(10 * s);
            _split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 67f));
            _split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));
            _split.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // Trái: lưới tài khoản ngân hàng (chỉnh trực tiếp cột BIN và Số TK).
            _leftPanel.Margin = new Padding(0, 0, gap, 0);

            ConfigureGrid(s);

            _lblHint.Font = _smallFont;
            _lblHint.Height = (int)(44 * s);
            _lblHint.Padding = new Padding(0, (int)(6 * s), 0, 0);
            _lblHint.Text =
                "BIN 6 chữ số (vd: 970436 VCB, 970415 VietinBank, 970418 BIDV, 970407 Techcombank, 970422 MB, 970416 ACB). " +
                "Số TK ≤ 19 ký tự chữ/số. Bỏ trống cả hai ô để tắt VietQR.";

            _leftPanel.Controls.Add(_grid);
            _leftPanel.Controls.Add(_lblHint);
            _grid.BringToFront();

            // Phải: khung Xem thử QR.
            _previewCard.Margin = new Padding(0);
            _previewCard.Padding = new Padding((int)(10 * s));

            _lblPreviewTitle.Font = _boldFont;
            _lblPreviewTitle.Height = (int)(26 * s);

            _lblPreviewInfo.Font = _smallFont;
            _lblPreviewInfo.Height = (int)(62 * s);
            _lblPreviewInfo.Padding = new Padding(0, (int)(6 * s), 0, 0);
            _lblPreviewInfo.Text = "Chọn một tài khoản đã nhập đủ BIN + Số TK rồi bấm \"Xem thử QR\" để quét kiểm bằng app ngân hàng.";

            _picPreview.Padding = new Padding((int)(4 * s));

            _previewCard.Controls.Add(_picPreview);
            _previewCard.Controls.Add(_lblPreviewInfo);
            _previewCard.Controls.Add(_lblPreviewTitle);
            _picPreview.BringToFront();

            _split.Controls.Add(_leftPanel, 0, 0);
            _split.Controls.Add(_previewCard, 1, 0);
            Body.Controls.Add(_split);
            _split.BringToFront();
        }

        private void ConfigureGrid(float s)
        {
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;
            _grid.AutoGenerateColumns = false;
            _grid.Font = _font;
            _grid.RowTemplate.Height = (int)(30 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(32 * s);

            var colName = new DataGridViewTextBoxColumn
            {
                HeaderText = "Tài khoản nhận",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = (int)(160 * s),
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colBin = new DataGridViewTextBoxColumn
            {
                HeaderText = "Mã ngân hàng (BIN)",
                Width = (int)(138 * s),
                MaxInputLength = 6,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            var colAccNo = new DataGridViewTextBoxColumn
            {
                HeaderText = "Số tài khoản",
                Width = (int)(162 * s),
                MaxInputLength = 19,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            _grid.Columns.Add(colName);
            _grid.Columns.Add(colBin);
            _grid.Columns.Add(colAccNo);
            _grid.DataError += delegate (object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
        }

        private void LoadAccounts()
        {
            _grid.Rows.Clear();
            List<LookupItem> accounts;
            try
            {
                accounts = new TableService(_session).LoadBankAccounts();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không đọc được danh sách tài khoản ngân hàng: " + UserError.Text(ex));
                return;
            }

            Dictionary<string, VietQrAccountConfig> savedMap = _store.LoadMap();
            for (int i = 0; i < accounts.Count; i++)
            {
                LookupItem acc = accounts[i];
                VietQrAccountConfig cfg;
                savedMap.TryGetValue(acc.Id ?? "", out cfg);
                int idx = _grid.Rows.Add(
                    acc.Name ?? "",
                    cfg != null ? (cfg.Bin ?? "") : "",
                    cfg != null ? (cfg.AccountNo ?? "") : "");
                _grid.Rows[idx].Tag = acc.Id ?? "";
            }

            if (_grid.Rows.Count == 0)
            {
                _lblPreviewInfo.Text = "Chưa có tài khoản ngân hàng nào trong danh mục Tài khoản ngân hàng.";
                _btnPreview.Enabled = false;
            }
        }

        private void CommitGridEdit()
        {
            if (_grid.IsCurrentCellInEditMode)
                _grid.EndEdit();
            Validate();
        }

        private static string ReadCellText(DataGridViewRow row, int colIndex)
        {
            object v = row.Cells[colIndex].Value;
            return v == null ? "" : v.ToString().Trim();
        }

        private void OnPreviewClick()
        {
            CommitGridEdit();
            if (_grid.Rows.Count == 0)
                return;

            DataGridViewRow row = _grid.CurrentRow ?? (_grid.SelectedRows.Count > 0 ? _grid.SelectedRows[0] : _grid.Rows[0]);
            if (row == null)
                return;

            string accName = ReadCellText(row, 0);
            string bin = ReadCellText(row, 1);
            string accNo = ReadCellText(row, 2);

            if (!VietQrAccountConfig.IsValidBin(bin))
            {
                Msg.Warning(this, "Mã ngân hàng (BIN) của \"" + accName + "\" phải gồm đúng 6 chữ số.");
                _grid.CurrentCell = row.Cells[1];
                return;
            }
            if (!VietQrAccountConfig.IsValidAccountNo(accNo))
            {
                Msg.Warning(this, "Số tài khoản của \"" + accName + "\" chỉ gồm chữ cái/chữ số và tối đa 19 ký tự.");
                _grid.CurrentCell = row.Cells[2];
                return;
            }

            try
            {
                string payload = VietQrPayload.Build(bin, accNo, 1000m, "TEST");
                Bitmap bmp = QrBitmapRenderer.Render(payload, 240, 4);
                SetPreviewImage(bmp);
                _lblPreviewInfo.Text = accName + "\r\nBIN: " + bin + " · STK: " + accNo + "\r\n1.000 đ · Nội dung: TEST";
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không tạo được mã VietQR thử: " + UserError.Text(ex));
            }
        }

        private void OnSaveClick()
        {
            CommitGridEdit();
            var toSave = new List<VietQrAccountConfig>(_grid.Rows.Count);
            var maskedSummaries = new List<string>(_grid.Rows.Count);

            for (int i = 0; i < _grid.Rows.Count; i++)
            {
                DataGridViewRow row = _grid.Rows[i];
                string accId = (row.Tag as string) ?? "";
                string accName = ReadCellText(row, 0);
                string bin = ReadCellText(row, 1);
                string accNo = ReadCellText(row, 2);

                if (bin.Length == 0 && accNo.Length == 0)
                    continue;

                if (!VietQrAccountConfig.IsValidBin(bin))
                {
                    Msg.Warning(this, "Tài khoản \"" + accName + "\": Mã ngân hàng (BIN) phải gồm đúng 6 chữ số.");
                    _grid.CurrentCell = row.Cells[1];
                    return;
                }
                if (!VietQrAccountConfig.IsValidAccountNo(accNo))
                {
                    Msg.Warning(this, "Tài khoản \"" + accName + "\": Số tài khoản chỉ gồm chữ cái/chữ số và tối đa 19 ký tự.");
                    _grid.CurrentCell = row.Cells[2];
                    return;
                }

                toSave.Add(new VietQrAccountConfig
                {
                    AccountId = accId,
                    Bin = bin,
                    AccountNo = accNo
                });
                string maskedName = AuditText.MaskBankAccountText(accName);
                string maskedNo = AuditText.MaskAccountNumber(accNo);
                maskedSummaries.Add(maskedName.Length > 0 ? maskedName + " " + maskedNo : maskedNo);
            }

            try
            {
                _store.Save(toSave);
                TryAuditVietQrSaved(toSave.Count, maskedSummaries);
                Msg.Info(this, "Đã lưu cấu hình tài khoản VietQR.");
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Không lưu được file cấu hình VietQR: " + UserError.Text(ex));
            }
        }

        private void TryAuditVietQrSaved(int count, List<string> maskedSummaries)
        {
            // Lưu vết sau khi lưu: không cùng transaction vì cấu hình VietQR lưu ở file vietqr-accounts.dat ngoài DATA.FDB.
            try
            {
                if (_session == null || string.IsNullOrEmpty(_session.DatabasePath))
                    return;
                var logger = new ActivityLogger(
                    _session.DatabasePath,
                    AuditText.ResolveAccount(_session),
                    AuditText.ResolveUserId(_session));
                logger.Write(
                    AuditText.FuncBankAccount,
                    ActivityKind.Khac,
                    "",
                    "VietQR",
                    AuditText.VietQrAccountsSaved(count, maskedSummaries));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("VietQR audit log failed: " + ex.Message);
            }
        }

        private void SetPreviewImage(Image next)
        {
            Image old = _picPreview.Image;
            _picPreview.Image = next;
            if (old != null)
                old.Dispose();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _leftPanel.BackColor = t.Background;
            _previewCard.BackColor = t.Surface;
            _picPreview.BackColor = t.Surface;
            ThemeApplier.ApplyGrid(_grid, t);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SetPreviewImage(null);
                _font.Dispose();
                _boldFont.Dispose();
                _smallFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
