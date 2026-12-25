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
            _btnIssue.Enabled = free && billOk && (r.Record == null || !r.Record.HoldsBill) && (r.Record == null || !r.Record.ReplacementPending);
            _btnCheck.Enabled = free && r != null && (st == EInvoiceStatus.Unknown || st == EInvoiceStatus.Created
                || st == EInvoiceStatus.Succeeded || st == EInvoiceStatus.Rejected || st == EInvoiceStatus.Replaced);
            _btnSend.Enabled = free && st == EInvoiceStatus.Created;
            _btnPdf.Enabled = free && (st == EInvoiceStatus.Succeeded || st == EInvoiceStatus.Replaced);
            _btnReplace.Enabled = free && st == EInvoiceStatus.Succeeded && r.BillChanged && r.Bill.TongCong > 0m;
            _btnAbandon.Enabled = free && st == EInvoiceStatus.Rejected && _session.IsAdmin;
            _btnRetryAuto.Enabled = free && r != null && EInvoiceAutoRules.CanRetryAuto(r.AutoItem, r.Record);
            _btnLog.Enabled = free && r != null && r.Record != null;
            _btnExcel.Enabled = free;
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
                Msg.Warning(FindForm(), UserError.Text(ex));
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

        private void DoRetryAuto()
        {
            EInvoiceListRow r = Selected();
            if (r == null || _busy)
                return;
            try
            {
                Service.RetryAuto(r.Bill.Id, _session);
            }
            catch (EInvoiceException ex)
            {
                Msg.Warning(FindForm(), UserError.Text(ex));
                return;
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không đưa được bill vào hàng đợi tự động: " + UserError.Text(ex));
                return;
            }
            Reload();
        }

        /// <summary>Lọc sẵn "Cần xuất tay" và mở rộng Từ ngày nếu có bill Cần xuất tay từ ngày trước.</summary>
        internal void ShowNeedsManual()
        {
            if (_busy)
                return;
            _loading = true;
            try
            {
                try
                {
                    DateTime? oldest = Service.GetOldestNeedsManualDate();
                    if (oldest.HasValue && oldest.Value.Date < _from.Value.Date)
                        _from.Value = oldest.Value.Date;
                }
                catch
                {
                }
                if (_store.Items.Count > 0)
                    _store.SelectedIndex = 0;
                _search.Text = "";
                for (int i = 0; i < _status.Items.Count; i++)
                {
                    var opt = _status.Items[i] as StatusOption;
                    if (opt != null && opt.NeedsManualOnly)
                    {
                        _status.SelectedIndex = i;
                        break;
                    }
                }
            }
            finally
            {
                _loading = false;
            }
            Reload();
        }

        /// <summary>Cập nhật lưới khi luồng nền HĐĐT tự động báo có thay đổi (chỉ chạy khi không bận).</summary>
        internal void RefreshFromAutoQueue()
        {
            if (_busy || IsDisposed)
                return;
            Reload();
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
                Msg.Error(FindForm(), "Không đọc được nhật ký: " + UserError.Text(ex));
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
                _from.Value = ServerClock.Today.AddDays(-n);
                Reload();
            }
        }
    }
}
