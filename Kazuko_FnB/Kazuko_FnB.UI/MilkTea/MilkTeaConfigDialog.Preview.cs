using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.MilkTea;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.MilkTea
{
    /// <summary>Hỗ trợ chụp màn (--render-screen "tra-sua-khai-bao") cho <see cref="MilkTeaConfigDialog"/>.</summary>
    internal sealed partial class MilkTeaConfigDialog : IScreenPreview
    {
        public static MilkTeaConfigDialog CreateForPreview(UserSession session)
        {
            UserSession safeSession = session ?? new UserSession
            {
                UserId = "preview",
                UserName = "admin",
                DisplayName = "Quản trị",
                IsAdmin = true,
                DatabasePath = "",
                Permissions = new FunctionPermissions(true)
            };

            bool hasDb = !string.IsNullOrEmpty(safeSession.DatabasePath) && MilkTeaStore.Exists(safeSession.DatabasePath);
            MilkTeaService svc = hasDb
                ? new MilkTeaService(safeSession.DatabasePath, isMilkTeaEnabled: true)
                : new MilkTeaService(string.IsNullOrEmpty(safeSession.DatabasePath) ? "PREVIEW.FDB" : safeSession.DatabasePath, isMilkTeaEnabled: false);

            var dlg = new MilkTeaConfigDialog(safeSession, svc);
            if (dlg._products.Count == 0)
                dlg.BindPreviewCatalog(MilkTeaPreviewSample.CreateCatalog());
            return dlg;
        }

        public void Preview(string option)
        {
        }

        private void BindPreviewCatalog(MilkTeaCatalogSnapshot sample)
        {
            if (sample == null)
                return;
            _bindingUi = true;
            try
            {
                _products = sample.Products != null ? new List<MilkTeaProduct>(sample.Products) : new List<MilkTeaProduct>();
                _allToppings = sample.Toppings != null ? new List<MilkTeaTopping>(sample.Toppings) : new List<MilkTeaTopping>();
                _gridProducts.Rows.Clear();
                ThemeTokens t = ThemeManager.Current;
                for (int i = 0; i < _products.Count; i++)
                {
                    MilkTeaProduct p = _products[i];
                    int idx = _gridProducts.Rows.Add(p.Name, p.Sizes.Count.ToString(CultureInfo.InvariantCulture));
                    _gridProducts.Rows[idx].Tag = p;
                    if (!p.IsActive)
                        _gridProducts.Rows[idx].DefaultCellStyle.ForeColor = t.TextMuted;
                }
                if (_gridProducts.Rows.Count > 0)
                    SelectProductRow(0);
            }
            finally
            {
                _bindingUi = false;
            }
            if (_gridProducts.Rows.Count > 0)
                BindSelectedProduct();
        }
    }
}
