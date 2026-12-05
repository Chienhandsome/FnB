using System;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI
{
    internal sealed partial class EInvoiceListView
    {
        /// <summary>Bật/tắt nút theo trạng thái dòng chọn (nghiep-vu §2).</summary>
        private void UpdateButtons()
        {
            EInvoiceListRow r = Selected();
            EInvoiceStatus st = r == null ? EInvoiceStatus.NotIssued : r.Status;
            bool billOk = r != null && r.Bill.TongCong > 0m && !r.BillChanged;
            bool free = !_busy;
            bool op = free && _canOperate;
            _btnIssue.Enabled = op && billOk && (r.Record == null || !r.Record.HoldsBill) && (r.Record == null || !r.Record.ReplacementPending);
            _btnCheck.Enabled = op && r != null && (st == EInvoiceStatus.Unknown || st == EInvoiceStatus.Created
                || st == EInvoiceStatus.Succeeded || st == EInvoiceStatus.Rejected || st == EInvoiceStatus.Replaced);
            _btnSend.Enabled = op && st == EInvoiceStatus.Created;
            _btnPdf.Enabled = op && (st == EInvoiceStatus.Succeeded || st == EInvoiceStatus.Replaced);
            _btnReplace.Enabled = op && st == EInvoiceStatus.Succeeded && r.BillChanged && r.Bill.TongCong > 0m;
            _btnAbandon.Enabled = free && st == EInvoiceStatus.Rejected && _session.IsAdmin;
            _btnLog.Enabled = free && r != null && r.Record != null;
            _reload.Enabled = free;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            UseWaitCursor = busy;
            _note.Visible = busy || _note.Text.Length > 0;
            if (busy)
                _note.Text = "Đang gọi nhà cung cấp… (tối đa 90 giây)";
            UpdateButtons();
        }

        private void DoIssue()
        {
            EInvoiceListRow r = Selected();
            if (r == null || _busy)
                return;
            if (EInvoiceIssueDialog.ShowFor(FindForm(), _session, r.Bill.Id))
                Reload();
        }

        private void DoReplace()
        {
            EInvoiceListRow r = Selected();
            if (r == null || r.Record == null || _busy)
                return;
            if (EInvoiceIssueDialog.ShowReplaceFor(FindForm(), _session, r.Record.Id))
                Reload();
        }

        private void DoCheck()
        {
            RunOnRecord((svc, rec) => svc.CheckAgain(rec.Id, _session), "Kiểm tra lại");
        }

        private void DoSend()
        {
            RunOnRecord((svc, rec) => svc.SendPending(rec.Id, _session), "Gửi tiếp");
        }

        private void DoAbandon()
        {
            EInvoiceListRow r = Selected();
            if (r == null || r.Record == null || _busy)
                return;
            string reason = EInvoiceTextDialog.AskReason(FindForm(), "Đánh dấu bỏ — bill " + r.Bill.BillNumber,
                "Hóa đơn bị từ chối sẽ không giữ bill nữa; được xuất lại. Nhập lý do.");
            if (reason == null)
                return;
            try
            {
                Service.Abandon(r.Record.Id, reason, _session);
            }
            catch (EInvoiceException ex)
            {
                Msg.Warning(FindForm(), ex.Message);
            }
            Reload();
        }

        private void DoPdf()
        {
            EInvoiceListRow r = Selected();
            if (r == null || r.Record == null || _busy)
                return;
            EInvoiceRecord rec = r.Record;
            EInvoiceService svc = Service;
            SetBusy(true);
            EInvoiceUi.RunAsync(this, () => svc.DownloadPdf(rec.Id, _session), (pdf, error) =>
            {
                _note.Text = "";
                SetBusy(false);
                if (error != null)
                    Msg.Warning(FindForm(), error);
                else
                    EInvoiceUi.SavePdf(FindForm(), rec, pdf);
            });
        }

        private void DoLog()
        {
            EInvoiceListRow r = Selected();
            if (r == null || r.Record == null)
                return;
            try
            {
                EInvoiceTextDialog.ShowLogs(FindForm(), r.Bill.BillNumber, Service.GetLogs(r.Record.Id));
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không đọc được nhật ký: " + ex.Message);
            }
        }

        private void RunOnRecord(Func<EInvoiceService, EInvoiceRecord, EInvoiceRecord> work, string operation)
        {
            EInvoiceListRow r = Selected();
            if (r == null || r.Record == null || _busy)
                return;
            EInvoiceRecord rec = r.Record;
            EInvoiceService svc = Service;
            SetBusy(true);
            EInvoiceUi.RunAsync(this, () => work(svc, rec), (updated, error) =>
            {
                _note.Text = "";
                SetBusy(false);
                if (error != null)
                    Msg.Warning(FindForm(), error);
                else
                    Msg.Info(FindForm(), operation + ": " + EInvoiceStatusText.Of(updated.Status)
                        + (string.IsNullOrEmpty(updated.LastError) ? "" : Environment.NewLine + updated.LastError));
                Reload();
            });
        }

        /// <summary>Chỉ dùng cho --render-screen: "status=N" lọc trạng thái, "row=N" chọn dòng.</summary>
        internal void Preview(string option)
        {
            string[] parts = (option ?? "").Split(new[] { '=' }, 2);
            int n;
            if (parts.Length != 2 || !int.TryParse(parts[1], out n))
                return;
            if (parts[0] == "status" && n < _status.Items.Count)
                _status.SelectedIndex = n;
            if (parts[0] == "row" && n < _grid.Rows.Count)
            {
                _grid.ClearSelection();
                _grid.Rows[n].Selected = true;
            }
            if (parts[0] == "days")
            {
                _from.Value = DateTime.Today.AddDays(-n);
                Reload();
            }
        }
    }
}
