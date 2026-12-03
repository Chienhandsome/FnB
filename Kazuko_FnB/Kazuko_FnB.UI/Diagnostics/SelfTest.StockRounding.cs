using System.Collections.Generic;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>spec sua-lam-tron-kho: chiết khấu dòng xuất / chuyển và kiểu làm tròn như app gốc.</summary>
        private static void StockRoundingTests()
        {
            var line = new StockDocumentLine { RawQuantity = 2m, UnitPrice = 50000m, DiscountPct = 10m };
            StockDocumentRules.RecalcLine(line);
            Check("Làm tròn kho: xuất 2 x 50.000 giảm 10% = 90.000", line.Amount == 90000m, "amt=" + line.Amount);

            var odd = new StockDocumentLine { RawQuantity = 1.5m, UnitPrice = 12345m };
            StockDocumentRules.RecalcLine(odd);
            Check("Làm tròn kho: xuất 1,5 x 12.345 giữ số lẻ 18.517,5", odd.Amount == 18517.5m, "amt=" + odd.Amount);

            PurchaseTotals export = StockDocumentRules.CalcTotals(
                StockDocumentKind.Export, new List<StockDocumentLine> { line, odd }, 0m, 0m, false, 0m, 0m);
            Check("Làm tròn kho: tiền hàng cộng thành tiền sau chiết khấu", export.TienHang == 108517.5m, "th=" + export.TienHang);

            decimal purchaseLine = PurchaseRules.CalcLineAmount(0.5m, 25m, 0m);
            Check("Làm tròn kho: nhập 0,5 x 25 về số chẵn = 12", purchaseLine == 12m, "amt=" + purchaseLine);

            PurchaseTotals discounted = PurchaseRules.CalcTotalsFromSubtotal(5000m, 5m, 0m, false, 0m, 0m);
            Check("Làm tròn kho: tiền hàng 5.000 giảm 5% = 200", discounted.TienGiamGia == 200m, "giam=" + discounted.TienGiamGia);
        }
    }
}
