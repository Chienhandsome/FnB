using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using FastReport;
using FastReport.Design;
using FastReport.Design.StandardDesigner;
using FastReport.Utils;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Tab "Sửa mẫu" (docs/specs/mau-hoa-don.md §8): trình thiết kế FastReport nhúng (DesignerControl) cho một mẫu in,
    /// thanh công cụ Cập nhật vào cơ sở dữ liệu / Khôi phục mẫu gốc / Xem trước. Mọi lưu đều đi vào STEMPLATE.TEMPLATE
    /// (Ctrl+S cũng vậy); mở/lưu file từ đĩa bị tắt. Đóng khi còn thay đổi chưa cập nhật thì hỏi.
    /// </summary>
    internal sealed partial class TemplateEditorView : UserControl, IConfirmCloseView
    {
        private static readonly Regex ModifiedStamp = new Regex("ReportInfo\\.Modified=\"[^\"]*\"", RegexOptions.Compiled);

        private readonly UserSession _session;
        private readonly TemplateEditRepository _repo;
        private readonly string _templateId;
        private readonly string _templateName;
        private readonly Panel _bar = new Panel { Dock = DockStyle.Top, Tag = "footer" };
        private readonly FlatButton _btnUpdate = new FlatButton { Text = "Cập nhật vào cơ sở dữ liệu" };
        private readonly FlatButton _btnRestore = new FlatButton { Text = "Khôi phục mẫu gốc" };
        private readonly FlatButton _btnPreview = new FlatButton { Text = "Xem trước" };
        private readonly DesignerControl _designer = new DesignerControl { Dock = DockStyle.Fill };
        private Report _report;
        private string _baseline = "";

        // Móc kiểm thử (selftest không bật hộp thật).
        internal Func<DialogResult> CloseChoiceForTest { get; set; }
        internal Func<string, bool> RestoreConfirmForTest { get; set; }
        internal string TemplateIdForTest { get { return _templateId; } }
        internal Designer DesignerForTest { get { return _designer; } }
        internal string TemplateDatabasePathOverrideForTest { get; set; }

        public string TemplateId { get { return _templateId; } }
        public string TemplateName { get { return _templateName; } }

        public TemplateEditorView(UserSession session, string templateId, string templateName)
        {
            _session = session;
            _templateId = templateId;
            _templateName = templateName ?? "";
            _repo = new TemplateEditRepository(session.DatabasePath);
            float s = DeviceDpi / 96f;

            _bar.Height = (int)(44 * s);
            _btnUpdate.SetBounds((int)(8 * s), (int)(6 * s), (int)(220 * s), (int)(32 * s));
            _btnRestore.SetBounds(_btnUpdate.Right + (int)(8 * s), (int)(6 * s), (int)(170 * s), (int)(32 * s));
            _btnPreview.SetBounds(_btnRestore.Right + (int)(8 * s), (int)(6 * s), (int)(120 * s), (int)(32 * s));
            _btnUpdate.Click += delegate { UpdateToDatabase(); };
            _btnRestore.Click += delegate { RestoreOriginal(); };
            _btnPreview.Click += delegate { ShowPreview(); };
            _bar.Controls.AddRange(new Control[] { _btnUpdate, _btnRestore, _btnPreview });

            // Chỉ nạp mẫu từ DB: tắt mở file và tạo mẫu mới trong trình thiết kế.
            DesignerRestrictions restr = Config.DesignerSettings.Restrictions;
            restr.DontLoadReport = true;
            restr.DontCreateReport = true;
            Config.DesignerSettings.CustomSaveReport += OnCustomSave;

            Controls.Add(_designer);
            Controls.Add(_bar);
            LoadFromDatabase();
            HandleCreated += delegate { RebaselineLater(); };
        }

        private void LoadFromDatabase()
        {
            TemplateEditRecord rec = _repo.Load(_templateId);
            if (rec == null || rec.Content == null)
                throw new InvalidOperationException("Không đọc được nội dung mẫu \"" + _templateName + "\".");
            var rep = new Report();
            using (var ms = new MemoryStream(rec.Content))
                rep.Load(ms);
            rep.FileName = _templateName + ".frx";
            SetReport(rep);
            _baseline = Normalize(rep.SaveToString());
        }

        private void SetReport(Report rep)
        {
            _report = rep;
            _designer.Report = rep;
        }

        private Report CurrentReport
        {
            get { return _designer.ActiveReport ?? _report; }
        }

        /// <summary>
        /// FastReport tính lại bề rộng băng sau khi nạp/lưu nên lần tuần tự hóa đầu khác các lần sau dù chưa ai sửa;
        /// đặt lại mốc "chưa thay đổi" sau khi vòng lặp thông điệp xử lý xong (trước đó không ai kịp sửa).
        /// </summary>
        private void RebaselineLater()
        {
            if (!IsHandleCreated)
                return;
            BeginInvoke(new Action(delegate
            {
                if (!IsDisposed && CurrentReport != null)
                    _baseline = Normalize(CurrentReport.SaveToString());
            }));
        }

        private static string Normalize(string xml)
        {
            return ModifiedStamp.Replace(xml ?? "", "");
        }

        /// <summary>Có thay đổi so với bản đã nạp/cập nhật gần nhất (bỏ qua dấu thời gian Modified của FastReport).</summary>
        internal bool IsDirty
        {
            get { return Normalize(CurrentReport.SaveToString()) != _baseline; }
        }

        private void OnCustomSave(object sender, OpenSaveReportEventArgs e)
        {
            if (e != null && ReferenceEquals(e.Report, CurrentReport))
                UpdateToDatabase();
        }

        /// <summary>Cập nhật vào cơ sở dữ liệu: kiểm nạp lại được rồi ghi đúng mẫu này. Trả true khi đã ghi.</summary>
        internal bool UpdateToDatabase()
        {
            Report rep = CurrentReport;
            string xml = rep.SaveToString();
            try
            {
                using (var check = new Report())
                    check.LoadFromString(xml.Length > 0 && xml[0] == '﻿' ? xml.Substring(1) : xml);
            }
            catch (Exception ex)
            {
                Msg.Error(this, "Mẫu không hợp lệ, chưa cập nhật: " + UserError.Text(ex));
                return false;
            }
            byte[] body = new UTF8Encoding(false).GetBytes(xml.Length > 0 && xml[0] == '﻿' ? xml.Substring(1) : xml);
            byte[] content = new byte[body.Length + 3];
            content[0] = 0xEF; content[1] = 0xBB; content[2] = 0xBF;
            Buffer.BlockCopy(body, 0, content, 3, body.Length);
            if (!_repo.Update(_templateId, content, _session.UserId))
            {
                Msg.Error(this, "Không cập nhật được mẫu vào cơ sở dữ liệu.");
                return false;
            }
            _baseline = Normalize(xml);
            RebaselineLater();
            ActivityLogger.Track("Mẫu hóa đơn", ActivityKind.Khac, "", "", "Cập nhật mẫu in: " + _templateName);
            Msg.Info(this, "Đã cập nhật mẫu vào cơ sở dữ liệu.");
            return true;
        }

        /// <summary>Khôi phục mẫu gốc từ TEMPLATE.FDB cùng ID: nạp vào trình thiết kế, chỉ ghi DB khi bấm Cập nhật.</summary>
        internal bool RestoreOriginal()
        {
            string path = TemplateDatabasePathOverrideForTest ?? new DatabaseService().TemplatePath;
            byte[] original;
            try { original = TemplateEditRepository.LoadOriginal(path, _templateId); }
            catch (Exception ex) { Msg.Error(this, "Không đọc được bản gốc: " + UserError.Text(ex)); return false; }
            if (original == null)
            {
                Msg.Warning(this, "Không có bản gốc để khôi phục.");
                return false;
            }
            string text = "Khôi phục mẫu gốc? Các chỉnh sửa chưa cập nhật sẽ mất.";
            bool yes = RestoreConfirmForTest != null ? RestoreConfirmForTest(text) : Msg.Confirm(this, text);
            if (!yes)
                return false;
            var rep = new Report();
            try
            {
                using (var ms = new MemoryStream(original))
                    rep.Load(ms);
            }
            catch (Exception ex)
            {
                rep.Dispose();
                Msg.Error(this, "Bản gốc không nạp được: " + UserError.Text(ex));
                return false;
            }
            rep.FileName = _templateName + ".frx";
            SetReport(rep);
            return true;
        }

        private void ShowPreview()
        {
            try
            {
                _designer.cmdPreview.Invoke();
            }
            catch (Exception ex)
            {
                Msg.Warning(this, "Chưa xem trước được mẫu này (cần dữ liệu thử): " + UserError.Text(ex));
            }
        }

        /// <summary>Hỏi khi đóng tab nếu còn thay đổi chưa cập nhật: Có = cập nhật rồi đóng, Không = bỏ, Hủy = ở lại.</summary>
        public bool ConfirmClose()
        {
            if (!IsDirty)
                return true;
            string text = "Mẫu \"" + _templateName + "\" có thay đổi chưa cập nhật vào cơ sở dữ liệu.\r\n\r\nCó: cập nhật rồi đóng.  Không: bỏ thay đổi.  Hủy: ở lại.";
            DialogResult r = CloseChoiceForTest != null ? CloseChoiceForTest() : Msg.YesNoCancel(this, text);
            if (r == DialogResult.Yes)
                return UpdateToDatabase();
            return r == DialogResult.No;
        }

        public void ApplyTheme(ThemeTokens t)
        {
            // Chỉ tô thanh công cụ của tab; không đụng vào trình thiết kế FastReport (tự vẽ theo bộ màu riêng).
            ThemeApplier.Apply(_bar, t);
            BackColor = t.Background;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Config.DesignerSettings.CustomSaveReport -= OnCustomSave;
                _designer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
