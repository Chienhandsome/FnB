using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Hộp "Xuất hóa đơn điện tử" (giao-dien.md §4): người mua (hai cột), bảng tiền chỉ đọc, nút Xuất/Đóng.
    /// Đang gửi thì khóa nút và không cho đóng; xong thì thay bảng tiền bằng kết quả và hiện Tải PDF.
    /// </summary>
    internal sealed class EInvoiceIssueDialog : ThemedDialog, IBusyForm
    {
        private readonly UserSession _session;
        private readonly EInvoiceService _service;
        private readonly EInvoiceIssuePreparation _prep;
        private readonly string _storeName;
        private readonly Label _top = new Label { AutoSize = false, UseMnemonic = false };
        private readonly Label _warn = new Label { AutoSize = false, UseMnemonic = false, Tag = "danger-text" };
        private readonly ThemedCheckBox _walkIn = new ThemedCheckBox { Text = "Khách lẻ (không lấy thông tin người mua)", AutoSize = true };
        private readonly InputBox _buyerName = new InputBox();
        private readonly InputBox _company = new InputBox();
        private readonly InputBox _taxCode = new InputBox();
        private readonly InputBox _citizenId = new InputBox();
        private readonly InputBox _address = new InputBox();
        private readonly InputBox _email = new InputBox();
        private readonly InputBox _phone = new InputBox();
        private readonly InputBox _budgetCode = new InputBox();
        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _totals = new Label { AutoSize = false, UseMnemonic = false, TextAlign = ContentAlignment.MiddleRight };
        private readonly Label _result = new Label { AutoSize = false, UseMnemonic = false, Tag = "surface", Visible = false };
        private readonly Label _status = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private readonly FlatButton _issue;
        private readonly FlatButton _close;
        private readonly FlatButton _pdf;
        private readonly InputBox _reason = new InputBox();
        private readonly Label _replaceInfo = new Label { AutoSize = false, UseMnemonic = false, Tag = "muted" };
        private bool _busy;
        public bool IsBusy { get { return _busy; } }
        private EInvoiceRecord _record;

        /// <summary>Có thay đổi dữ liệu HĐĐT (để màn gọi tải lại).</summary>
        public bool Changed { get; private set; }

        private EInvoiceIssueDialog(UserSession session, EInvoiceService service, EInvoiceIssuePreparation prep, string storeName)
            : base((prep.Original != null ? "Lập HĐ thay thế — bill " : "Xuất HĐĐT — bill ") + prep.Bill.BillNumber, "", 840, 576)
        {
            _session = session;
            _service = service;
            _prep = prep;
            _storeName = storeName;
            FitBody(840, 460); // 125%: 576 × 1,25 = 720 px ≤ 728
            Build();
            // Nút thêm trước nằm ngoài cùng bên phải: Xuất, Đóng, Tải PDF.
            _issue = AddButton(Replacing ? "Lập thay thế" : "Xuất", "primary", delegate { DoIssue(); });
            _close = AddButton("Đóng", null, delegate { Close(); });
            _pdf = AddButton("Tải PDF", null, delegate { DownloadPdf(); });
            _pdf.Visible = false;
            FormClosing += delegate(object sender, FormClosingEventArgs e) { if (_busy) e.Cancel = true; };
            FillBuyer(prep.DefaultBuyer);
            FillMoney(prep.Preview);
        }

        private bool Replacing
        {
            get { return _prep.Original != null; }
        }

        /// <summary>Hộp "Lập hóa đơn thay thế" (giao-dien §4a, sửa đổi 1) cho dòng <paramref name="recordId"/>.</summary>
        public static bool ShowReplaceFor(IWin32Window owner, UserSession session, string recordId)
        {
            if (!FeatureGate.Has(FeaturePart.Hddt))
            {
                Msg.Warning(owner, FeatureGate.RequireMessage);
                return false;
            }
            EInvoiceService service;
            EInvoiceIssuePreparation prep;
            string storeName;
            try
            {
                service = new EInvoiceService(session.DatabasePath);
                prep = service.PrepareReplace(recordId, null);
                storeName = prep.Bill == null ? "" : EInvoiceUi.StoreName(session, prep.Bill.StoreId);
                if (prep.Error == null)
                    prep = service.PrepareReplace(recordId, storeName);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được dữ liệu hóa đơn điện tử: " + UserError.Text(ex));
                return false;
            }
            if (prep.Error != null)
            {
                Msg.Warning(owner, prep.Error);
                return false;
            }
            using (var dlg = new EInvoiceIssueDialog(session, service, prep, storeName))
            {
                dlg.ShowDialog(owner);
                return dlg.Changed;
            }
        }

        /// <summary>Kiểm điều kiện rồi mở hộp. Trả true nếu dữ liệu HĐĐT có thay đổi.</summary>
        public static bool ShowFor(IWin32Window owner, UserSession session, string billId)
        {
            if (!FeatureGate.Has(FeaturePart.Hddt))
            {
                Msg.Warning(owner, FeatureGate.RequireMessage);
                return false;
            }
            EInvoiceService service;
            EInvoiceIssuePreparation prep;
            string storeName;
            try
            {
                service = new EInvoiceService(session.DatabasePath);
                prep = service.Prepare(billId, null);
                storeName = prep.Bill == null ? "" : EInvoiceUi.StoreName(session, prep.Bill.StoreId);
                if (prep.Error == null)
                    prep = service.Prepare(billId, storeName);
            }
            catch (Exception ex)
            {
                Msg.Error(owner, "Không mở được dữ liệu hóa đơn điện tử: " + UserError.Text(ex));
                return false;
            }
            if (prep.Error != null)
            {
                Msg.Warning(owner, prep.Error);
                return false;
            }
            using (var dlg = new EInvoiceIssueDialog(session, service, prep, storeName))
            {
                dlg.ShowDialog(owner);
                return dlg.Changed;
            }
        }

        /// <summary>Chỉ cho --render-screen: bill mẫu, không gọi CSDL.</summary>
        internal static EInvoiceIssueDialog CreateForPreview(UserSession session, bool replace = false)
        {
            var bill = new EInvoiceBillInfo { Id = "demo", BillNumber = "000123", Ngay = ServerClock.Today, TongCong = 150000m, TienMat = 150000m };
            bill.Lines.Add(new EInvoiceBillLine { Code = "TS01", Name = "Trà sữa trân châu", Unit = "Ly", Quantity = 2, UnitPrice = 50000m, Amount = 100000m });
            bill.Lines.Add(new EInvoiceBillLine { Code = "BM02", Name = "Bánh mì bơ tỏi", Unit = "Cái", Quantity = 2, UnitPrice = 25000m, Amount = 50000m });
            var conn = new EInvoiceConnection { ProviderCode = SimulatedEInvoiceProvider.ProviderCode, Symbol = SimulatedEInvoiceProvider.SimSymbol };
            var prep = new EInvoiceIssuePreparation
            {
                Bill = bill,
                Connection = conn,
                DefaultBuyer = new EInvoiceBuyer { IsWalkIn = true },
                Preview = EInvoiceCalculator.Build(bill, "8", new EInvoiceBuyer { IsWalkIn = true }, "Cửa hàng mẫu", null)
            };
            if (replace)
            {
                prep.Original = new EInvoiceRecord
                {
                    Symbol = SimulatedEInvoiceProvider.SimSymbol, InvoiceNumber = "15", CreatedAt = ServerClock.Today,
                    Total = 180000m, Status = EInvoiceStatus.Succeeded
                };
            }
            return new EInvoiceIssueDialog(session, null, prep, "Cửa hàng mẫu");
        }

        // ------------------------------------------------------------------ Dựng giao diện

        private void Build()
        {
            float s = Dpi;
            Font font = EInvoiceUi.Font();
            EInvoiceConnection c = _prep.Connection;
            _top.Font = font;
            _top.Text = "Nhà cung cấp: " + EInvoiceProviderRegistry.NameOf(c.ProviderCode)
                + "    Ký hiệu: " + (c.Symbol ?? "");
            _top.SetBounds(0, 0, (int)(560 * s), (int)(24 * s));
            _warn.Font = EInvoiceUi.Font(10f, true);
            _warn.Text = EInvoiceProviderRegistry.TestServer ? EInvoiceProviderCommon.TestWarning : EInvoiceProviderCommon.ProductionWarning;
            _warn.TextAlign = ContentAlignment.MiddleRight;
            _warn.SetBounds((int)(560 * s), 0, (int)(280 * s), (int)(24 * s));
            Body.Controls.Add(_top);
            Body.Controls.Add(_warn);

            _walkIn.Font = font;
            _walkIn.Location = new Point(0, (int)(30 * s));
            _walkIn.CheckedChanged += delegate { SetBuyerEnabled(); };
            Body.Controls.Add(_walkIn);

            AddField(s, font, "Tên người mua", _buyerName, 0, 0);
            AddField(s, font, "Tên đơn vị", _company, 1, 0);
            AddField(s, font, "Mã số thuế", _taxCode, 0, 1);
            AddField(s, font, "CCCD", _citizenId, 1, 1);
            AddField(s, font, "Địa chỉ", _address, 0, 2);
            AddField(s, font, "Email", _email, 1, 2);
            AddField(s, font, "Điện thoại", _phone, 0, 3);
            AddField(s, font, "Mã ĐVQHNS", _budgetCode, 1, 3);

            int top = (int)(206 * s);
            int gridH = (int)(170 * s);
            if (Replacing)
            {
                // Hàng lý do thay thế chiếm chỗ của bảng tiền để hộp không cao thêm.
                EInvoiceRecord o = _prep.Original;
                _replaceInfo.Font = EInvoiceUi.Font(9.5f);
                _replaceInfo.Text = "Thay thế cho " + (o.Symbol ?? "") + " số " + (o.InvoiceNumber ?? "")
                    + " ngày " + o.CreatedAt.ToString("dd/MM/yyyy") + ", tổng cũ " + EInvoiceUi.Money(o.Total);
                _replaceInfo.TextAlign = ContentAlignment.MiddleRight;
                _replaceInfo.SetBounds((int)(400 * s), (int)(30 * s), (int)(440 * s), (int)(26 * s));
                Body.Controls.Add(_replaceInfo);
                Body.Controls.Add(new Label
                {
                    Text = "Lý do thay thế *",
                    Font = font,
                    AutoSize = false,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Bounds = new Rectangle(0, top, (int)(130 * s), (int)(32 * s))
                });
                _reason.Inner.Font = font;
                _reason.SetBounds((int)(132 * s), top, (int)(708 * s), (int)(32 * s));
                Body.Controls.Add(_reason);
                top += (int)(36 * s);
                gridH -= (int)(36 * s);
            }
            _grid.SetBounds(0, top, (int)(840 * s), gridH);
            SetupGrid(s, font);
            Body.Controls.Add(_grid);
            _result.Font = EInvoiceUi.Font(11f);
            _result.Padding = new Padding((int)(12 * s));
            _result.SetBounds(0, top, (int)(840 * s), gridH);
            Body.Controls.Add(_result);
            _result.BringToFront();
            _totals.Font = EInvoiceUi.Font(11f, true);
            _totals.SetBounds(0, top + gridH + (int)(6 * s), (int)(840 * s), (int)(28 * s));
            Body.Controls.Add(_totals);
            _status.Font = font;
            _status.SetBounds(0, top + gridH + (int)(40 * s), (int)(840 * s), (int)(40 * s));
            Body.Controls.Add(_status);
        }

        private void AddField(float s, Font font, string caption, InputBox box, int col, int row)
        {
            int x = (int)(col * 430 * s);
            int y = (int)((62 + row * 36) * s);
            Body.Controls.Add(new Label
            {
                Text = caption,
                Font = font,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(x, y, (int)(105 * s), (int)(32 * s))
            });
            box.Inner.Font = font;
            box.SetBounds(x + (int)(108 * s), y, (int)(300 * s), (int)(32 * s));
            Body.Controls.Add(box);
        }

        private void SetupGrid(float s, Font font)
        {
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.AllowUserToResizeRows = false;
            _grid.RowHeadersVisible = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.Font = font;
            _grid.RowTemplate.Height = (int)(28 * s);
            _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _grid.ColumnHeadersHeight = (int)(30 * s);
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, SortMode = DataGridViewColumnSortMode.NotSortable });
            AddMoneyColumn(s, "SL", 70);
            AddMoneyColumn(s, "Tiền trước thuế", 140);
            AddMoneyColumn(s, "Thuế suất", 90);
            AddMoneyColumn(s, "Tiền thuế", 120);
        }

        private void AddMoneyColumn(float s, string header, int width)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, Width = (int)(width * s), SortMode = DataGridViewColumnSortMode.NotSortable };
            col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns.Add(col);
        }

        // ------------------------------------------------------------------ Dữ liệu

        private void FillBuyer(EInvoiceBuyer b)
        {
            b = b ?? new EInvoiceBuyer { IsWalkIn = true };
            _walkIn.Checked = b.IsWalkIn;
            _buyerName.Text = b.BuyerName ?? "";
            _company.Text = b.CompanyName ?? "";
            _taxCode.Text = b.TaxCode ?? "";
            _citizenId.Text = b.CitizenId ?? "";
            _address.Text = b.Address ?? "";
            _email.Text = b.Email ?? "";
            _phone.Text = b.Phone ?? "";
            _budgetCode.Text = b.BudgetUnitCode ?? "";
            SetBuyerEnabled();
        }

        private EInvoiceBuyer ReadBuyer()
        {
            if (_walkIn.Checked)
                return new EInvoiceBuyer { IsWalkIn = true };
            return new EInvoiceBuyer
            {
                IsWalkIn = false,
                CustomerCode = _prep.DefaultBuyer == null ? null : _prep.DefaultBuyer.CustomerCode,
                BuyerName = _buyerName.Text,
                CompanyName = _company.Text,
                TaxCode = _taxCode.Text,
                CitizenId = _citizenId.Text,
                Address = _address.Text,
                Email = _email.Text,
                Phone = _phone.Text,
                BudgetUnitCode = _budgetCode.Text
            };
        }

        private void SetBuyerEnabled()
        {
            bool on = !_walkIn.Checked && !_busy && _record == null;
            _reason.ReadOnly = _busy || _record != null;
            foreach (InputBox t in new[] { _buyerName, _company, _taxCode, _citizenId, _address, _email, _phone, _budgetCode })
                t.ReadOnly = !on;
            _walkIn.Enabled = !_busy && _record == null;
            ApplyDialogTheme();
        }

        private void FillMoney(EInvoiceDocument doc)
        {
            _grid.Rows.Clear();
            foreach (EInvoiceLine l in doc.Lines)
            {
                _grid.Rows.Add(l.Name,
                    l.Kind == EInvoiceLineKind.Goods ? l.Quantity.ToString("#,##0.###") : "",
                    EInvoiceUi.Money(l.AmountBeforeTax),
                    EInvoiceTaxCodes.Text(l.TaxCode),
                    EInvoiceUi.Money(l.TaxAmount));
            }
            _totals.Text = "Trước thuế: " + EInvoiceUi.Money(doc.Subtotal)
                + "     Tiền thuế (" + EInvoiceTaxCodes.Text(doc.TaxCode) + "): " + EInvoiceUi.Money(doc.TaxAmount)
                + "     Tổng thanh toán: " + EInvoiceUi.Money(doc.Total)
                + (Replacing ? "  (chênh lệch " + (doc.Total >= _prep.Original.Total ? "+" : "-")
                    + EInvoiceUi.Money(Math.Abs(doc.Total - _prep.Original.Total)) + ")" : "");
            _status.Text = "Thanh toán: " + EInvoiceStatusText.PaymentText(doc.PaymentMethod)
                + (doc.TaxFromBill ? "   ·   Thuế lấy theo bill." : "   ·   Giá bán coi là đã gồm thuế.");
        }

        private void DoIssue()
        {
            if (_service == null || _busy || _record != null)
                return;
            EInvoiceBuyer buyer = EInvoiceBuyerRules.Normalize(ReadBuyer());
            string err = EInvoiceBuyerRules.Validate(buyer);
            if (err != null)
            {
                Msg.Warning(this, err);
                return;
            }
            string reason = _reason.Text.Trim();
            if (Replacing)
            {
                if (reason.Length == 0)
                {
                    Msg.Warning(this, "Nhập lý do thay thế.");
                    return;
                }
                if (!Msg.Confirm(this, "Hóa đơn cũ sẽ bị thay thế và không còn giá trị. Tiếp tục?"))
                    return;
            }
            string originalId = Replacing ? _prep.Original.Id : null;
            SetBusy(true, "Đang gửi… (tối đa 90 giây). Không tắt app trong lúc này.");
            EInvoiceUi.RunAsync(this, () => originalId != null
                ? _service.Replace(originalId, buyer, reason, _storeName, _session)
                : _service.Issue(_prep.Bill.Id, buyer, _storeName, _session), (rec, error) =>
            {
                SetBusy(false, "");
                if (error != null)
                {
                    _status.Text = error;
                    Msg.Warning(this, error);
                    return;
                }
                Changed = true;
                ShowResult(rec);
            });
        }

        private void ShowResult(EInvoiceRecord rec)
        {
            _record = rec;
            var lines = new List<string> { "Trạng thái: " + EInvoiceStatusText.Of(rec.Status) };
            if (!string.IsNullOrEmpty(rec.InvoiceNumber))
                lines.Add("Ký hiệu: " + rec.Symbol + "    Số hóa đơn: " + rec.InvoiceNumber);
            if (!string.IsNullOrEmpty(rec.TaxAuthorityCode))
                lines.Add("Mã cơ quan thuế: " + rec.TaxAuthorityCode);
            if (!string.IsNullOrEmpty(rec.LastError))
                lines.Add(rec.LastError);
            if (rec.Status == EInvoiceStatus.Unknown)
                lines.Add("Chưa biết nhà cung cấp đã nhận hay chưa. Vào Danh sách hóa đơn điện tử, bấm Kiểm tra lại trước khi xuất lại.");
            _result.Text = string.Join(Environment.NewLine, lines);
            _result.Visible = true;
            _result.BringToFront();
            _issue.Visible = false;
            _pdf.Visible = rec.Status == EInvoiceStatus.Succeeded;
            _status.Text = "";
            SetBuyerEnabled();
        }

        private void DownloadPdf()
        {
            if (_record == null || _busy)
                return;
            SetBusy(true, "Đang tải PDF…");
            EInvoiceRecord rec = _record;
            EInvoiceUi.RunAsync(this, () => _service.DownloadPdf(rec.Id, _session), (pdf, error) =>
            {
                SetBusy(false, "");
                if (error != null)
                    Msg.Warning(this, error);
                else
                    EInvoiceUi.SavePdf(this, rec, pdf);
            });
        }

        private void SetBusy(bool busy, string text)
        {
            _busy = busy;
            _issue.Enabled = !busy;
            _close.Enabled = !busy;
            _pdf.Enabled = !busy;
            ControlBox = !busy;
            UseWaitCursor = busy;
            _status.Text = text;
            SetBuyerEnabled();
        }

        protected override void ApplyDialogTheme()
        {
            base.ApplyDialogTheme();
            ThemeTokens t = ThemeManager.Current;
            _warn.ForeColor = EInvoiceProviderRegistry.TestServer ? t.Info : t.Danger;
            _result.BackColor = t.Surface;
            _result.ForeColor = _record != null && (_record.Status == EInvoiceStatus.Failed || _record.Status == EInvoiceStatus.Rejected)
                ? t.Danger : t.Text;
        }
    }
}
