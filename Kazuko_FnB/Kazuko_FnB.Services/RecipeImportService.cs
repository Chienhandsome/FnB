using System;
using System.Collections.Generic;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ Import định lượng từ Excel (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §1):
    /// dựng tiêu đề mẫu theo SuDungMaHang, tự nhận cột, kiểm tra dữ liệu từng dòng, gom nhóm theo mặt hàng và lưu 1 transaction.
    /// </summary>
    public sealed class RecipeImportService
    {
        private readonly string _databasePath;
        private readonly RecipeImportRepository _repo;

        public RecipeImportService(string databasePath)
        {
            _databasePath = databasePath;
            _repo = new RecipeImportRepository(databasePath);
        }

        public static bool CanImport(UserSession session)
        {
            if (session == null)
                return false;
            return AppSession.Can(session, ProductText.FunctionName, RoleModes.Edit);
        }

        public static string ProductColumnLabel(bool useCode)
        {
            return useCode ? "Mã hàng" : "Tên hàng";
        }

        public static string MaterialColumnLabel(bool useCode)
        {
            return useCode ? "Mã nguyên liệu" : "Tên nguyên liệu";
        }

        public static string QuantityColumnLabel()
        {
            return "Số lượng";
        }

        public static string[] GetTemplateHeaders(bool useCode)
        {
            return new[]
            {
                ProductColumnLabel(useCode),
                MaterialColumnLabel(useCode),
                QuantityColumnLabel()
            };
        }

        public static RecipeImportColumnMap AutoDetectColumns(IList<string> headers, bool useCode)
        {
            var map = new RecipeImportColumnMap();
            if (headers == null)
                return map;

            string prodWant = CatalogRepository.Fold(ProductColumnLabel(useCode));
            string matWant = CatalogRepository.Fold(MaterialColumnLabel(useCode));
            string qtyWant = CatalogRepository.Fold(QuantityColumnLabel());

            for (int i = 0; i < headers.Count; i++)
            {
                string folded = CatalogRepository.Fold(headers[i] ?? "");
                if (folded.Length == 0)
                    continue;
                if (map.ProductColIndex < 0 && (folded == prodWant
                    || (!useCode && (folded == "ten mat hang" || folded == "mat hang"))
                    || (useCode && folded == "ma mat hang")))
                {
                    map.ProductColIndex = i;
                }
                else if (map.MaterialColIndex < 0 && (folded == matWant
                    || (!useCode && (folded == "ten vat tu" || folded == "nguyen lieu" || folded == "vat tu"))
                    || (useCode && folded == "ma vat tu")))
                {
                    map.MaterialColIndex = i;
                }
                else if (map.QuantityColIndex < 0 && (folded == qtyWant || folded == "s.luong" || folded == "sl"))
                {
                    map.QuantityColIndex = i;
                }
            }
            return map;
        }

        public RecipeImportParseResult ValidateAndParse(
            IList<string> headers,
            IList<QuoteExcelCell[]> rows,
            RecipeImportColumnMap map,
            bool useCode)
        {
            var result = new RecipeImportParseResult();
            string prodLabel = ProductColumnLabel(useCode);
            string matLabel = MaterialColumnLabel(useCode);
            string qtyLabel = QuantityColumnLabel();

            int headerCount = headers == null ? 0 : headers.Count;
            if (map == null || map.ProductColIndex < 0 || map.ProductColIndex >= headerCount)
            {
                result.MissingColumnError = RecipeImportText.MissingColumn(prodLabel);
                return result;
            }
            if (map.MaterialColIndex < 0 || map.MaterialColIndex >= headerCount)
            {
                result.MissingColumnError = RecipeImportText.MissingColumn(matLabel);
                return result;
            }
            if (map.QuantityColIndex < 0 || map.QuantityColIndex >= headerCount)
            {
                result.MissingColumnError = RecipeImportText.MissingColumn(qtyLabel);
                return result;
            }

            List<RecipeImportProductInfo> products = _repo.LoadActiveProducts();
            var byKey = new Dictionary<string, List<RecipeImportProductInfo>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < products.Count; i++)
            {
                RecipeImportProductInfo p = products[i];
                string key = (useCode ? p.Code : p.Name) ?? "";
                key = key.Trim();
                if (key.Length == 0)
                    continue;
                List<RecipeImportProductInfo> bucket;
                if (!byKey.TryGetValue(key, out bucket))
                {
                    bucket = new List<RecipeImportProductInfo>();
                    byKey[key] = bucket;
                }
                bucket.Add(p);
            }

            if (rows == null)
                return result;

            var seenPairs = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 0; r < rows.Count; r++)
            {
                QuoteExcelCell[] row = rows[r];
                int excelRow = r + 2;
                string rawProd = CellTextAt(row, map.ProductColIndex);
                string rawMat = CellTextAt(row, map.MaterialColIndex);
                QuoteExcelCell qtyCell = CellAt(row, map.QuantityColIndex);
                string rawQty = qtyCell == null ? "" : (qtyCell.Text ?? "").Trim();

                // Spec §1: bỏ qua dòng có ô trống; cần đủ mặt hàng, nguyên liệu và số lượng.
                if (rawProd.Length == 0 || rawMat.Length == 0 || rawQty.Length == 0)
                {
                    result.SkippedEmptyRows++;
                    continue;
                }
                result.TotalDataRows++;

                bool rowHasError = false;
                decimal qty;
                string qtyCellRef = ExcelColumnName(map.QuantityColIndex) + excelRow;
                if (!QuoteExcelImporter.TryParseExcelNumber(qtyCell, false, out qty))
                {
                    result.Errors.Add(new RecipeImportRowError
                    {
                        ExcelRowNumber = excelRow,
                        Message = RecipeImportText.InvalidQuantityNumber(rawQty, qtyCellRef)
                    });
                    rowHasError = true;
                }
                else if (qty <= 0m)
                {
                    result.Errors.Add(new RecipeImportRowError
                    {
                        ExcelRowNumber = excelRow,
                        Message = RecipeImportText.NonPositiveQuantity(rawQty, qtyCellRef)
                    });
                    rowHasError = true;
                }

                RecipeImportProductInfo prod = ResolveProduct(byKey, rawProd, prodLabel, excelRow, result.Errors, ref rowHasError);
                RecipeImportProductInfo mat = ResolveProduct(byKey, rawMat, matLabel, excelRow, result.Errors, ref rowHasError);

                if (mat != null)
                {
                    string matType = mat.EffectiveTypeId;
                    if (matType != ProductTypeIds.Material && matType != ProductTypeIds.Dual)
                    {
                        result.Errors.Add(new RecipeImportRowError
                        {
                            ExcelRowNumber = excelRow,
                            Message = "Dòng " + excelRow + ": " + RecipeImportText.InvalidMaterialType(mat.Name)
                        });
                        rowHasError = true;
                    }
                }

                if (prod != null && mat != null && string.Equals(prod.Id, mat.Id, StringComparison.Ordinal))
                {
                    result.Errors.Add(new RecipeImportRowError
                    {
                        ExcelRowNumber = excelRow,
                        Message = "Dòng " + excelRow + ": Mặt hàng '" + prod.Name + "' không thể dùng chính nó làm nguyên liệu."
                    });
                    rowHasError = true;
                }

                if (!rowHasError && prod != null && mat != null)
                {
                    string pairKey = prod.Id + "|" + mat.Id;
                    if (!seenPairs.Add(pairKey))
                    {
                        result.Errors.Add(new RecipeImportRowError
                        {
                            ExcelRowNumber = excelRow,
                            Message = "Dòng " + excelRow + ": Nguyên liệu '" + mat.Name + "' bị trùng lặp cho mặt hàng '" + prod.Name + "'."
                        });
                        continue;
                    }

                    result.Lines.Add(new RecipeImportPreviewLine
                    {
                        ExcelRowNumber = excelRow,
                        ProductId = prod.Id,
                        ProductCode = prod.Code,
                        ProductName = prod.Name,
                        MaterialId = mat.Id,
                        MaterialCode = mat.Code,
                        MaterialName = mat.Name,
                        MaterialUnitName = mat.UnitName,
                        Quantity = qty
                    });
                }
            }

            result.Lines.Sort(delegate (RecipeImportPreviewLine a, RecipeImportPreviewLine b)
            {
                int cmp = StringComparer.CurrentCultureIgnoreCase.Compare(a.ProductName ?? "", b.ProductName ?? "");
                if (cmp != 0)
                    return cmp;
                cmp = StringComparer.OrdinalIgnoreCase.Compare(a.ProductId ?? "", b.ProductId ?? "");
                return cmp != 0 ? cmp : a.ExcelRowNumber.CompareTo(b.ExcelRowNumber);
            });

            return result;
        }

        public static List<RecipeImportProductGroup> BuildGroups(IList<RecipeImportPreviewLine> lines)
        {
            var groups = new List<RecipeImportProductGroup>();
            if (lines == null)
                return groups;
            var byId = new Dictionary<string, RecipeImportProductGroup>(StringComparer.Ordinal);
            for (int i = 0; i < lines.Count; i++)
            {
                RecipeImportPreviewLine line = lines[i];
                if (line == null || string.IsNullOrEmpty(line.ProductId))
                    continue;
                RecipeImportProductGroup g;
                if (!byId.TryGetValue(line.ProductId, out g))
                {
                    g = new RecipeImportProductGroup
                    {
                        ProductId = line.ProductId,
                        ProductCode = line.ProductCode,
                        ProductName = line.ProductName
                    };
                    byId[line.ProductId] = g;
                    groups.Add(g);
                }
                g.Lines.Add(line);
            }
            return groups;
        }

        public RecipeImportSaveResult Save(
            IList<RecipeImportPreviewLine> lines,
            UserSession actor,
            int faultAfterProductIndexForTest = -1)
        {
            if (!CanImport(actor))
                return RecipeImportSaveResult.Fail("Bạn không có quyền sửa mặt hàng để import định lượng.");
            List<RecipeImportProductGroup> groups = BuildGroups(lines);
            if (groups.Count == 0)
                return RecipeImportSaveResult.Fail("Không có dòng định lượng hợp lệ để ghi.");
            return _repo.SaveGroups(groups, actor.UserId, faultAfterProductIndexForTest,
                delegate (FbConnection conn, FbTransaction tx)
                {
                    var requests = new List<ActivityLogRequest>(groups.Count);
                    for (int i = 0; i < groups.Count; i++)
                    {
                        RecipeImportProductGroup grp = groups[i];
                        if (grp == null || string.IsNullOrEmpty(grp.ProductId) || grp.Lines == null || grp.Lines.Count == 0)
                            continue;
                        string name = grp.ProductName ?? "";
                        string clipped = AuditText.Clip(name);
                        requests.Add(new ActivityLogRequest
                        {
                            FunctionName = AuditText.FuncProduct,
                            Kind = ActivityKind.Khac,
                            BillId = grp.ProductId,
                            TableName = clipped,
                            Note = AuditText.ProductRecipeImported(name, grp.Lines.Count),
                            ItemName = clipped
                        });
                    }
                    if (requests.Count > 0)
                    {
                        var logger = new ActivityLogger(_databasePath, AuditText.ResolveAccount(actor), actor.UserId);
                        logger.WriteBatch(conn, tx, requests);
                    }
                });
        }

        private static RecipeImportProductInfo ResolveProduct(
            Dictionary<string, List<RecipeImportProductInfo>> byKey,
            string rawValue,
            string fieldLabel,
            int excelRow,
            List<RecipeImportRowError> errors,
            ref bool rowHasError)
        {
            List<RecipeImportProductInfo> bucket;
            if (!byKey.TryGetValue(rawValue, out bucket) || bucket.Count == 0)
            {
                errors.Add(new RecipeImportRowError
                {
                    ExcelRowNumber = excelRow,
                    Message = "Dòng " + excelRow + ": " + RecipeImportText.NotFound(fieldLabel, rawValue)
                });
                rowHasError = true;
                return null;
            }
            if (bucket.Count > 1)
            {
                errors.Add(new RecipeImportRowError
                {
                    ExcelRowNumber = excelRow,
                    Message = "Dòng " + excelRow + ": Có nhiều mặt hàng cùng " + fieldLabel + " '" + rawValue + "' trong hệ thống."
                });
                rowHasError = true;
                return null;
            }
            return bucket[0];
        }

        private static QuoteExcelCell CellAt(QuoteExcelCell[] row, int index)
        {
            if (row == null || index < 0 || index >= row.Length)
                return null;
            return row[index];
        }

        private static string CellTextAt(QuoteExcelCell[] row, int index)
        {
            QuoteExcelCell cell = CellAt(row, index);
            return cell == null ? "" : (cell.Text ?? "").Trim();
        }

        public static string ExcelColumnName(int zeroBasedIndex)
        {
            int n = zeroBasedIndex + 1;
            string name = "";
            while (n > 0)
            {
                int rem = (n - 1) % 26;
                name = (char)('A' + rem) + name;
                n = (n - 1) / 26;
            }
            return name;
        }
    }
}
