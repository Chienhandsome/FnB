using System.Collections.Generic;
using Kazuko_FnB.Services;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.MilkTea;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Nút "Món trà sữa" trên thanh công cụ màn Danh mục mặt hàng (chỉ thêm khi bản Kivaro Trà Sữa).
    /// </summary>
    internal sealed partial class CatalogView
    {
        private FlatButton _btnMilkTea;

        internal FlatButton MilkTeaButtonForTest { get { return _btnMilkTea; } }

        private void BuildMilkTeaUi()
        {
            if (!MilkTeaService.IsMilkTeaEdition)
                return;
            _btnMilkTea = new FlatButton
            {
                Text = "Món trà sữa",
                Visible = false
            };
            _btnMilkTea.Click += delegate { OpenMilkTeaDialog(); };
            _bar.Controls.Add(_btnMilkTea);
        }

        private void UpdateMilkTeaButtonVisibility()
        {
            if (_btnMilkTea != null)
                _btnMilkTea.Visible = _productMode;
        }

        private void AppendMilkTeaButton(List<FlatButton> shown)
        {
            if (_productMode && _btnMilkTea != null && _btnMilkTea.Visible)
                shown.Add(_btnMilkTea);
        }

        private void OpenMilkTeaDialog()
        {
            if (!_productMode || !MilkTeaService.IsMilkTeaEdition)
                return;
            if (!MilkTeaService.CanView(AppSession.Current))
            {
                Msg.Warning(this, "Bạn không có quyền xem khai báo món trà sữa.");
                return;
            }
            using (var dlg = new MilkTeaConfigDialog(AppSession.Current))
            {
                dlg.ShowDialog(this);
            }
        }
    }
}
