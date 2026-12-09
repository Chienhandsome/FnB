using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI
{
    /// <summary>Phần dùng chung của các màn AppFood (docs/specs/appfood/giao-dien.md).</summary>
    internal static class AppFoodUi
    {
        public const string MenuId = "ext.appfood";
        public const string Title = "AppFood";

        public static string Money(decimal value)
        {
            return value.ToString("#,##0.##", CultureInfo.GetCultureInfo("vi-VN"));
        }

        public static Font Font(float size = 10f, bool bold = false)
        {
            return new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size);
        }

        /// <summary>Âm báo đơn mới bật/tắt, lưu theo máy (file nhỏ cạnh cấu hình đăng nhập).</summary>
        public static bool SoundEnabled
        {
            get
            {
                try
                {
                    string p = SoundFile();
                    return !File.Exists(p) || File.ReadAllText(p).Trim() != "0";
                }
                catch (IOException) { return true; }
                catch (UnauthorizedAccessException) { return true; }
            }
            set
            {
                try
                {
                    Directory.CreateDirectory(AppSettings.SettingsDirectory);
                    File.WriteAllText(SoundFile(), value ? "1" : "0");
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static string SoundFile()
        {
            return Path.Combine(AppSettings.SettingsDirectory, "appfood-sound.txt");
        }

        public static FlatButton Button(float s, Font font, string text, string kind, EventHandler click)
        {
            var b = new FlatButton
            {
                Text = text,
                Tag = kind,
                Font = font,
                Size = new Size(Math.Max((int)(96 * s), TextRenderer.MeasureText(text, font).Width + (int)(28 * s)), (int)(38 * s)),
                Margin = new Padding((int)(4 * s), (int)(2 * s), (int)(4 * s), (int)(2 * s))
            };
            if (click != null)
                b.Click += click;
            return b;
        }

        /// <summary>Nhãn + ô thành một cụm để khi hẹp thì xuống dòng cùng nhau.</summary>
        public static Panel LabeledField(float s, Font font, string caption, Control field, int width)
        {
            int labelW = TextRenderer.MeasureText(caption, font).Width + (int)(6 * s);
            var group = new Panel
            {
                Size = new Size(labelW + (int)(2 * s) + (int)(width * s), (int)(38 * s)),
                Margin = new Padding((int)(4 * s), 0, (int)(8 * s), 0)
            };
            group.Controls.Add(new Label
            {
                Text = caption,
                AutoSize = false,
                Bounds = new Rectangle(0, (int)(2 * s), labelW, (int)(34 * s)),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = font
            });
            field.Bounds = new Rectangle(labelW + (int)(2 * s), (int)(3 * s), (int)(width * s), (int)(32 * s));
            group.Controls.Add(field);
            return group;
        }

        public static void StyleGrid(DataGridView grid, float s, Font font)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoGenerateColumns = false;
            grid.Font = font;
            grid.RowTemplate.Height = (int)(30 * s);
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = (int)(32 * s);
        }

        public static DataGridViewTextBoxColumn Column(float s, string header, int width, bool right = false, bool fill = false)
        {
            var col = new DataGridViewTextBoxColumn { HeaderText = header, Width = (int)(width * s), SortMode = DataGridViewColumnSortMode.NotSortable };
            if (right)
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            if (fill)
            {
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                col.MinimumWidth = (int)(width * s);
            }
            return col;
        }

        public static void ShowLogs(IWin32Window owner, string title, IList<AppFoodLogEntry> logs)
        {
            var sb = new System.Text.StringBuilder();
            foreach (AppFoodLogEntry l in logs)
                sb.Append(l.Time.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture)).Append("  ")
                  .Append(l.Action).Append("  [").Append(l.Result).Append("]  ").Append(l.User).Append("\r\n");
            if (sb.Length == 0)
                sb.Append("Chưa có nhật ký.");
            EInvoiceTextDialog.ShowText(owner, "Nhật ký — " + title, "Mỗi lần đổi trạng thái, hỏi đơn hoặc in một dòng.", sb.ToString());
        }

        public static void ShowRawData(IWin32Window owner, AppFoodOrder order)
        {
            if (order == null)
                return;
            string safe = AppFoodSyncRules.SanitizeRawData(order.RawData);
            if (string.IsNullOrWhiteSpace(safe))
                safe = "(Không có dữ liệu gốc từ hãng.)";
            string title = "Dữ liệu gốc — " + AppFoodText.Platform(order.Platform) + " " + order.ShortCode;
            EInvoiceTextDialog.ShowText(owner, title, "Dữ liệu gốc hãng trả về (chỉ đọc, đã ẩn thông tin xác thực).", safe);
        }

        /// <summary>Chạy tác vụ gọi hãng/DB ngoài luồng giao diện rồi trả kết quả về luồng giao diện.</summary>
        public static async void RunAsync<T>(Control owner, Func<T> work, Action<T, string> done)
        {
            T result = default(T);
            string error = null;
            try
            {
                result = await Task.Run(work);
            }
            catch (Exception ex)
            {
                error = "Lỗi: " + ex.Message;
            }
            if (owner == null || owner.IsDisposed)
                return;
            done(result, error);
        }

        /// <summary>
        /// In phiếu chế biến (hoặc phiếu hủy dòng số lượng âm) bằng đúng đường <see cref="KitchenPrintCoordinator.PrintExternal"/>.
        /// Dùng chung cho nút Xác nhận/In lại, tự nhận đơn và hãng hủy đơn đã nhận.
        /// </summary>
        public static bool PrintKitchenTicket(
            Control host,
            UserSession session,
            AppFoodService service,
            AppFoodOrder order,
            bool isCancel,
            bool showDialogs,
            bool isAuto)
        {
            if (order == null || session == null || service == null)
                return false;
            string message;
            Dictionary<string, string> groupMap = service.LoadProductGroupMap();
            string platformName = AppFoodText.Platform(order.Platform);
            string title = isCancel ? ("HỦY — " + platformName) : platformName;
            string caption = (isCancel ? "HỦY " : "") + platformName + " " + order.ShortCode;
            IList<KitchenPendingItem> items = isCancel
                ? AppFoodRules.KitchenCancelItems(order, groupMap)
                : AppFoodRules.KitchenItems(order, groupMap);

            bool ok = KitchenPrintCoordinator.PrintExternal(host, session.DatabasePath, session, title, caption, items, out message);
            string action = isCancel ? "In phiếu hủy chế biến" : "In phiếu chế biến";
            service.LogPrint(order, action, ok
                ? (string.IsNullOrEmpty(message) ? "In xong" : "In xong (" + message + ")")
                : (message ?? "Không in được"));

            if (showDialogs)
            {
                IWin32Window owner = host == null ? null : host.FindForm();
                if (!ok && !string.IsNullOrEmpty(message))
                    Msg.Warning(owner, message + (isAuto ? "\r\nĐơn vẫn được nhận; dùng nút \"In lại\" sau khi cấu hình trạm chế biến." : ""));
                else if (ok && !string.IsNullOrEmpty(message))
                    Msg.Info(owner, message + "\r\nVào tab Ánh xạ món hoặc Quản trị ▸ Cấu hình máy in để kiểm tra.");
            }
            return ok;
        }
    }
}
