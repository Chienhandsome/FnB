using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Luật nghiệp vụ kiểm tra toàn bộ dòng nhập nhanh mặt hàng từ Excel và ghi một giao dịch
    /// (docs/specs/nhap-excel.md §3, §5 N2–N4). Dùng QuoteExcelImporter.TryParseExcelNumber cho số; tiền kiểu decimal.
    /// </summary>
    public static partial class ProductQuickAddService
    {
        public static ProductQuickAddValidationResult ValidateRows(
            IList<QuoteExcelCell[]> rawRows,
            IDictionary<ProductExcelField, int> columnMap,
            ProductQuickAddCommonValues common,
            ProductQuickAddLookupSnapshot snapshot,
            bool canViewPrice,
            bool useTwoUnits,
            ProductSaveOptions saveOptions,
            bool autoGenerateCode)
        {
            var result = new ProductQuickAddValidationResult();
            if (rawRows == null || rawRows.Count == 0)
                return result;

            if (common == null)
                common = new ProductQuickAddCommonValues();
            if (snapshot == null)
                snapshot = new ProductQuickAddLookupSnapshot();
            if (saveOptions == null)
                saveOptions = new ProductSaveOptions();

            Dictionary<string, ProductGroupRow> groupByName = BuildGroupLookup(snapshot.ActiveGroups);
            Dictionary<string, LookupItem> unitByName = BuildLookupMap(snapshot.ActiveUnits);
            Dictionary<string, ProductTypeInfo> typeByName = BuildTypeLookup(snapshot.ActiveTypes);
            Dictionary<string, LookupItem> consignByName = BuildLookupMap(snapshot.ActiveConsignments);

            var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newGroupKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var newUnitKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int r = 0; r < rawRows.Count; r++)
            {
                QuoteExcelCell[] rawRow = rawRows[r];
                var parsed = new ProductQuickAddParsedRow
                {
                    RowIndex = r,
                    Product = ProductRow.NewDefault()
                };

                // 1. Tên mặt hàng (bắt buộc, <= 255, không trùng DB/file — không phân biệt hoa/thường, giữ dấu tiếng Việt).
                string name = ProductText.NormalizeName(ReadText(rawRow, columnMap, ProductExcelField.Name));
                parsed.DisplayValues[ProductExcelField.Name] = name;
                if (name.Length == 0)
                {
                    parsed.Errors.Add(ProductQuickAddText.NameEmpty);
                }
                else if (name.Length > ProductQuickAddText.MaxTextLength)
                {
                    parsed.Errors.Add(ProductQuickAddText.FieldTooLong("Tên mặt hàng", ProductQuickAddText.MaxTextLength));
                }
                else
                {
                    parsed.Product.Name = name;
                    if (!saveOptions.AllowDuplicateName)
                    {
                        if (snapshot.ExistingProductNames.Contains(name))
                            parsed.Errors.Add(ProductQuickAddText.NameExists(name));
                        else if (seenNames.Contains(name))
                            parsed.Errors.Add(ProductQuickAddText.NameDuplicateInFile(name));
                        else
                            seenNames.Add(name);
                    }
                }

                // 2. Ghi chú.
                string note = ReadText(rawRow, columnMap, ProductExcelField.Note).Trim();
                parsed.DisplayValues[ProductExcelField.Note] = note;
                if (note.Length > ProductQuickAddText.MaxTextLength)
                    parsed.Errors.Add(ProductQuickAddText.FieldTooLong("Ghi chú", ProductQuickAddText.MaxTextLength));
                else
                    parsed.Product.Note = note.Length == 0 ? null : note;

                // 3. Nhóm mặt hàng (khớp không phân biệt hoa/thường, giữ dấu tiếng Việt; chưa có thì đánh dấu tạo mới khi Chấp nhận).
                string groupCodePrefix = "";
                ResolveGroup(rawRow, columnMap, common, groupByName, parsed, newGroupKeys, result.NewGroupNames, out groupCodePrefix);

                // 4. Loại mặt hàng (bắt buộc theo dòng hoặc thuộc tính chung; khớp không phân biệt hoa/thường, giữ dấu).
                ResolveType(rawRow, columnMap, common, typeByName, parsed);

                // 5. Đơn vị tính & Đơn vị tính chẵn (khớp không phân biệt hoa/thường, giữ dấu; chưa có thì đánh dấu tạo mới).
                ResolveUnit(rawRow, columnMap, ProductExcelField.UnitName, common.UseUnit, common.UnitId, common.UnitName,
                    unitByName, parsed, false, newUnitKeys, result.NewUnitNames);
                if (useTwoUnits)
                {
                    ResolveUnit(rawRow, columnMap, ProductExcelField.BigUnitName, common.UseBigUnit, common.BigUnitId, common.BigUnitName,
                        unitByName, parsed, true, newUnitKeys, result.NewUnitNames);
                }

                // 6. Đối tác ký gửi (khớp không phân biệt hoa/thường, giữ dấu; không khớp thì báo lỗi dòng).
                ResolveConsignment(rawRow, columnMap, common, consignByName, parsed);

                // 7. Các trường số (tiền dùng decimal, đọc bằng QuoteExcelImporter.TryParseExcelNumber).
                decimal sellPrice;
                if (ParseDecimalField(rawRow, columnMap, ProductExcelField.SellPrice, true, common.UseSellPrice, common.SellPrice, false, parsed, out sellPrice))
                    parsed.Product.SellPrice = sellPrice;

                if (canViewPrice)
                {
                    decimal buyPrice;
                    if (ParseDecimalField(rawRow, columnMap, ProductExcelField.BuyPrice, true, common.UseBuyPrice, common.BuyPrice, false, parsed, out buyPrice))
                        parsed.Product.BuyPrice = buyPrice;

                    decimal costPrice;
                    if (ParseDecimalField(rawRow, columnMap, ProductExcelField.CostPrice, true, false, 0m, false, parsed, out costPrice))
                        parsed.Product.CostPrice = costPrice;
                }

                decimal minStock;
                if (ParseDecimalField(rawRow, columnMap, ProductExcelField.MinStock, false, false, 0m, false, parsed, out minStock))
                    parsed.Product.MinStock = minStock;

                decimal? maxStock;
                if (ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.MaxStock, false, false, 0m, false, parsed, out maxStock))
                    parsed.Product.MaxStock = maxStock;

                decimal? commission;
                if (ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.Commission, true, false, 0m, false, parsed, out commission))
                    parsed.Product.Commission = commission;

                decimal? quyDoi = null;
                bool quyDoiOk = true;
                if (useTwoUnits)
                {
                    quyDoiOk = ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.QuyDoi, false, common.UseQuyDoi, common.QuyDoi, false, parsed, out quyDoi);

                    decimal? bigSellPrice;
                    if (ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.BigSellPrice, true, common.UseBigSellPrice, common.BigSellPrice, false, parsed, out bigSellPrice))
                        parsed.Product.BigSellPrice = bigSellPrice;
                }

                decimal? discRate;
                if (ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.DefaultDiscountRate, false, false, 0m, true, parsed, out discRate))
                    parsed.Product.DefaultDiscountRate = discRate;

                decimal? discAmount;
                if (ParseNullableDecimalField(rawRow, columnMap, ProductExcelField.DefaultDiscountAmount, true, false, 0m, false, parsed, out discAmount))
                    parsed.Product.DefaultDiscountAmount = discAmount;

                // 8. Quy tắc 2 đơn vị tính (giống hộp MẶT HÀNG - THÊM: tắt SuDung2DonViTinh thì DVTCHAN, QUYDOI, GIABANCHAN đều NULL).
                if (!useTwoUnits)
                {
                    parsed.Product.BigUnitId = null;
                    parsed.Product.QuyDoi = null;
                    parsed.Product.BigSellPrice = null;
                }
                else
                {
                    bool hasBigUnit = !string.IsNullOrEmpty(parsed.Product.BigUnitId) || !string.IsNullOrEmpty(parsed.ResolvedBigUnitName);
                    bool hasUnit = !string.IsNullOrEmpty(parsed.Product.UnitId) || !string.IsNullOrEmpty(parsed.ResolvedUnitName);
                    if (!hasBigUnit)
                    {
                        parsed.Product.QuyDoi = null;
                    }
                    else
                    {
                        if (quyDoiOk)
                            parsed.Product.QuyDoi = quyDoi ?? 0m;
                        if (quyDoiOk && (parsed.Product.QuyDoi ?? 0m) <= 0m)
                            parsed.Errors.Add(ProductText.EnterQuyDoi);
                        if (hasUnit && string.Equals(
                            ProductText.NormalizeName(parsed.ResolvedUnitName),
                            ProductText.NormalizeName(parsed.ResolvedBigUnitName),
                            StringComparison.OrdinalIgnoreCase))
                            parsed.Errors.Add(ProductText.UnitSame);
                    }
                }

                // 9. Trường checkbox (Tạm khóa, Giá theo thời giá).
                bool tempLocked;
                if (ParseBoolField(rawRow, columnMap, ProductExcelField.TempLocked, common.UseTempLocked, common.TempLocked, parsed, out tempLocked))
                    parsed.Product.TempLocked = tempLocked;

                bool priceByTime;
                if (ParseBoolField(rawRow, columnMap, ProductExcelField.PriceByTime, common.UsePriceByTime, common.PriceByTime, parsed, out priceByTime))
                    parsed.Product.PriceByTime = priceByTime;

                // 10. Mã hàng (khi SuDungMaHang bật hoặc cột Mã hàng được ghép).
                string code = ReadText(rawRow, columnMap, ProductExcelField.Code).Trim();
                parsed.DisplayValues[ProductExcelField.Code] = code;
                if (code.Length > ProductQuickAddText.MaxTextLength)
                {
                    parsed.Errors.Add(ProductQuickAddText.FieldTooLong("Mã hàng", ProductQuickAddText.MaxTextLength));
                }
                else
                {
                    bool willAutoGen = autoGenerateCode && !string.IsNullOrEmpty(groupCodePrefix);
                    if (saveOptions.CodeRequired && code.Length == 0 && !willAutoGen)
                        parsed.Errors.Add(ProductText.CodeEmpty);
                    else if (code.Length > 0)
                    {
                        if (snapshot.ExistingProductCodes.Contains(code) || seenCodes.Contains(code))
                            parsed.Errors.Add(ProductText.CodeDuplicate(code));
                        else
                        {
                            seenCodes.Add(code);
                            parsed.Product.Code = code;
                        }
                    }
                }

                if (parsed.HasError)
                {
                    result.ErrorRowCount++;
                    for (int e = 0; e < parsed.Errors.Count; e++)
                        result.AllErrors.Add(parsed.Errors[e]);
                }

                result.Rows.Add(parsed);
            }

            return result;
        }

        public static List<ProductQuickAddBatchItem> BuildBatchItems(ProductQuickAddValidationResult validation)
        {
            var items = new List<ProductQuickAddBatchItem>();
            if (validation == null || validation.Rows == null)
                return items;
            for (int i = 0; i < validation.Rows.Count; i++)
            {
                ProductQuickAddParsedRow row = validation.Rows[i];
                if (row == null || row.Product == null)
                    continue;
                items.Add(new ProductQuickAddBatchItem
                {
                    Product = row.Product,
                    GroupName = row.ResolvedGroupName,
                    UnitName = row.ResolvedUnitName,
                    BigUnitName = row.ResolvedBigUnitName
                });
            }
            return items;
        }

        /// <summary>Kiểm tra quyền Thêm mặt hàng và ghi toàn bộ đợt nhập trong MỘT giao dịch.</summary>
        public static ProductQuickAddSaveResult SaveValidatedBatch(
            string databasePath,
            ProductQuickAddValidationResult validation,
            string actorId,
            ProductSaveOptions options,
            bool autoGenerateCode,
            int barcodeLength,
            Action<int> faultAfterProductIndexForTest = null)
        {
            if (!AppSession.Can(ProductText.FunctionName, RoleModes.Add))
                return new ProductQuickAddSaveResult { Ok = false, ErrorMessage = ProductQuickAddText.NoPermission };

            if (validation == null || validation.Rows.Count == 0)
                return new ProductQuickAddSaveResult { Ok = false, ErrorMessage = ProductQuickAddText.NoData };

            if (validation.HasErrors)
                return new ProductQuickAddSaveResult { Ok = false, ErrorMessage = validation.FirstErrorMessage };

            List<ProductQuickAddBatchItem> items = BuildBatchItems(validation);
            var repo = new ProductQuickAddRepository(databasePath);
            var random = new Random();
            Func<string, Func<string, bool>, string> codeGen = autoGenerateCode
                ? (Func<string, Func<string, bool>, string>)((prefix, isTaken) =>
                    ProductRules.GenerateUniqueCode(prefix, barcodeLength, isTaken, random))
                : null;

            return repo.SaveBatch(items, actorId, options, codeGen, faultAfterProductIndexForTest,
                delegate (FbConnection conn, FbTransaction tx)
                {
                    var requests = new List<ActivityLogRequest>(items.Count);
                    for (int i = 0; i < items.Count; i++)
                    {
                        ProductQuickAddBatchItem item = items[i];
                        if (item == null || item.Product == null || string.IsNullOrEmpty(item.Product.Id))
                            continue;
                        string name = item.Product.Name ?? "";
                        string clipped = AuditText.Clip(name);
                        requests.Add(new ActivityLogRequest
                        {
                            FunctionName = AuditText.FuncProduct,
                            Kind = ActivityKind.Khac,
                            BillId = item.Product.Id,
                            TableName = clipped,
                            Note = AuditText.ProductSaved(true, name),
                            ItemName = clipped,
                            UnitPrice = item.Product.SellPrice
                        });
                    }
                    if (requests.Count > 0)
                    {
                        var logger = new ActivityLogger(
                            databasePath,
                            AuditText.ResolveAccount(AppSession.Current),
                            string.IsNullOrEmpty(actorId) ? AuditText.ResolveUserId(AppSession.Current) : actorId);
                        logger.WriteBatch(conn, tx, requests);
                    }
                });
        }
    }
}
