using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Khung ô lọc theo cấu hình của màn danh sách chứng từ (đợt 3a): đọc FILTERCONFIG, mở hộp thiết lập,
    /// và lọc thêm trên các dòng đã nạp bằng những cột không nằm trong câu truy vấn.
    /// </summary>
    internal sealed partial class DocumentListFilter
    {
        private readonly Control _owner;
        private readonly string _databasePath;
        private readonly string _tableName;
        private readonly string _functionName;
        private readonly string _formName;
        private readonly bool _canEdit;
        private readonly CatalogFilterPanel _panel = new CatalogFilterPanel { UsePageBackground = true };
        private CatalogFilterSetup _setup;
        private CatalogFilterData _data;

        /// <summary>Tiêu chí của riêng màn cũng cho thêm, bỏ, đổi thứ tự trong hộp thiết lập (null = không có).</summary>
        public IList<CatalogFilterColumn> BuiltIns { get; set; }

        /// <summary>Chưa ai thiết lập thì có hiện các tiêu chí riêng của màn không (false = ẩn hết).</summary>
        public bool ShowBuiltInsWhenUnset { get; set; } = true;

        /// <summary>Danh sách ô vừa dựng lại (lúc mở màn hoặc sau khi lưu cấu hình): chiều cao có thể đổi.</summary>
        public event EventHandler FieldsChanged;

        /// <summary>Người dùng vừa lưu cấu hình mới: màn cần đọc lại danh sách.</summary>
        public event EventHandler Configured;

        public DocumentListFilter(Control owner, string databasePath, string tableName, string functionName, bool canEdit,
            string formName = null)
        {
            _owner = owner;
            _databasePath = databasePath;
            _tableName = tableName;
            _functionName = functionName;
            _formName = formName;
            _canEdit = canEdit;
            _panel.ConfigureClicked += delegate { Configure(); };
        }

        public CatalogFilterPanel Panel
        {
            get { return _panel; }
        }

        /// <summary>Đặt nút bánh răng vào mép phải dải tiêu đề của khung lọc.</summary>
        public void AttachGear(Control header)
        {
            FlatButton gear = _panel.Gear;
            gear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            gear.Location = new Point(header.Width - gear.Width - 4, (header.Height - gear.Height) / 2);
            header.Controls.Add(gear);
        }

        /// <summary>Đọc cấu hình và dựng ô. Gọi sau khi đã BindDate/BindControl.</summary>
        public void Load()
        {
            try
            {
                _setup = new CatalogFilterService(_databasePath).Load(_tableName, _panel.BoundColumnNames, _formName, BuiltIns, ShowBuiltInsWhenUnset);
            }
            catch (Exception ex)
            {
                _setup = null;
                _panel.CanConfigure = false;
                Msg.Warning(_owner, "Không đọc được cấu hình bộ lọc: " + UserError.Text(ex));
                return;
            }
            _data = null;
            _panel.CanConfigure = _canEdit;
            _panel.SetFields(_setup, ServerClock.Today);
            if (FieldsChanged != null)
                FieldsChanged(this, EventArgs.Empty);
        }

        /// <summary>Danh sách vừa đọc lại từ CSDL: giá trị cột lọc thêm phải đọc lại.</summary>
        public void Invalidate()
        {
            _data = null;
        }

        /// <summary>Các dòng khớp mọi ô lọc thêm; không ô nào đang nhập thì trả nguyên danh sách.</summary>
        public List<T> Apply<T>(List<T> rows, Func<T, string> id)
        {
            if (_setup == null || rows.Count == 0)
                return rows;
            List<CatalogFilterCriterion> criteria = _panel.Criteria();
            if (criteria.Count == 0)
                return rows;
            try
            {
                if (_data == null)
                    _data = new CatalogFilterService(_databasePath).LoadDataByIds(_setup, rows.Select(id).ToList());
            }
            catch (Exception ex)
            {
                Msg.Warning(_owner, "Không đọc được dữ liệu để lọc: " + UserError.Text(ex));
                return rows;
            }
            return rows.Where(r => CatalogFilterService.Matches(_data, id(r), criteria)).ToList();
        }

        private void Configure()
        {
            if (!_canEdit || _setup == null)
                return;
            try
            {
                var service = new CatalogFilterService(_databasePath);
                CatalogFilterSetup latest = service.Load(_tableName, _panel.BoundColumnNames, _formName, BuiltIns, ShowBuiltInsWhenUnset);
                using (var dialog = new CatalogFilterDialog(latest))
                {
                    if (dialog.ShowDialog(_owner.FindForm()) != DialogResult.OK)
                        return;
                    service.Save(latest, dialog.Items, AppSession.Current, _functionName);
                }
            }
            catch (Exception ex)
            {
                Msg.Error(_owner, "Không lưu được cấu hình bộ lọc: " + UserError.Text(ex));
                return;
            }
            Load();
            if (Configured != null)
                Configured(this, EventArgs.Empty);
        }
    }
}
