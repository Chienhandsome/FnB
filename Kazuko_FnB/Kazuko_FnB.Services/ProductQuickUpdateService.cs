using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Nghiệp vụ Cập nhật nhanh mặt hàng từ Excel (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2):
    /// kiểm quyền sửa & xem giá nhập, đối khớp Tên mặt hàng (STATUS = 30), giữ nguyên ô trống,
    /// chỉ cập nhật cột đã gán + thuộc tính chung người dùng tự tích, tái sử dụng ProductRules và cập nhật giá cha + lưu vết.
    /// </summary>
    public sealed partial class ProductQuickUpdateService
    {
        private readonly string _databasePath;
        private readonly ProductQuickUpdateRepository _repo;

        public ProductQuickUpdateService(string databasePath)
        {
            _databasePath = databasePath;
            _repo = new ProductQuickUpdateRepository(databasePath);
        }

        public static bool CanEdit(UserSession session)
        {
            if (session == null)
                return false;
            return AppSession.Can(session, ProductText.FunctionName, RoleModes.Edit);
        }

        public static bool CanViewBuyPrice(UserSession session)
        {
            if (session == null)
                return false;
            return AppSession.Can(session, ProductQuickUpdateText.ViewBuyPriceFunctionName, RoleModes.View);
        }

        public ProductQuickUpdateContext LoadContext()
        {
            return _repo.LoadContext();
        }

        public static List<ProductQuickUpdateRow> BuildRowsFromSheet(
            IList<QuoteExcelCell[]> sheetRows,
            IDictionary<ProductQuickUpdateField, int> columnMap,
            bool canViewBuyPrice)
        {
            var rows = new List<ProductQuickUpdateRow>();
            if (sheetRows == null || columnMap == null)
                return rows;

            int nameCol;
            if (!columnMap.TryGetValue(ProductQuickUpdateField.Name, out nameCol) || nameCol < 0)
                return rows;

            for (int r = 0; r < sheetRows.Count; r++)
            {
                QuoteExcelCell[] src = sheetRows[r];
                var row = new ProductQuickUpdateRow { RowIndex = r + 1 };
                QuoteExcelCell nameCell = ReadCell(src, nameCol);
                row.RawName = nameCell == null ? "" : (nameCell.Text ?? "").Trim();
                row.Cells[ProductQuickUpdateField.Name] = nameCell ?? QuoteExcelCell.TextCell("");

                foreach (KeyValuePair<ProductQuickUpdateField, int> kv in columnMap)
                {
                    if (kv.Key == ProductQuickUpdateField.Name || kv.Value < 0)
                        continue;
                    ProductQuickUpdateFieldSpec spec = ProductQuickUpdateSchema.GetSpec(kv.Key);
                    if (spec == null || (!canViewBuyPrice && spec.RequiresViewBuyPrice))
                        continue;
                    row.Cells[kv.Key] = ReadCell(src, kv.Value) ?? QuoteExcelCell.TextCell("");
                }
                rows.Add(row);
            }
            return rows;
        }

        public static ProductQuickUpdateValidationResult Validate(
            IList<ProductQuickUpdateRow> rows,
            IList<ProductQuickUpdateField> mappedFields,
            ProductQuickUpdateCommonValues commonValues,
            ProductQuickUpdateContext context,
            bool canViewBuyPrice,
            bool useTwoUnits,
            bool autoUpdateBuyPrice = false,
            bool autoUpdateCostPrice = false)
        {
            var result = new ProductQuickUpdateValidationResult();
            if (rows == null || rows.Count == 0)
                return result;
            if (context == null)
                context = new ProductQuickUpdateContext();
            if (commonValues == null)
                commonValues = new ProductQuickUpdateCommonValues();

            Dictionary<string, List<ProductRow>> prodByName = BuildProductMap(context.ActiveProducts);
            Dictionary<string, LookupItem> groupByName = BuildLookupMap(context.ActiveGroups);
            Dictionary<string, LookupItem> unitByName = BuildLookupMap(context.ActiveUnits);
            Dictionary<string, ProductTypeInfo> typeByName = BuildTypeMap(context.ActiveTypes);
            Dictionary<string, ProductTypeInfo> typeById = BuildTypeIdMap(context.ActiveTypes);

            // Đếm trùng tên trên lưới (không phân biệt hoa/thường).
            var gridNameCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rows.Count; i++)
            {
                string n = (rows[i].RawName ?? "").Trim();
                if (n.Length == 0)
                    continue;
                int cnt;
                gridNameCounts[n] = gridNameCounts.TryGetValue(n, out cnt) ? cnt + 1 : 1;
            }

            var mappedSet = new HashSet<ProductQuickUpdateField>();
            if (mappedFields != null)
            {
                for (int i = 0; i < mappedFields.Count; i++)
                {
                    ProductQuickUpdateFieldSpec sp = ProductQuickUpdateSchema.GetSpec(mappedFields[i]);
                    if (sp != null && !sp.IsKey && (canViewBuyPrice || !sp.RequiresViewBuyPrice))
                        mappedSet.Add(mappedFields[i]);
                }
            }

            List<ProductQuickUpdateFieldSpec> selectable = ProductQuickUpdateSchema.GetSelectableFields(canViewBuyPrice);
            var effectiveFieldSet = new HashSet<ProductQuickUpdateField>();

            for (int i = 0; i < rows.Count; i++)
            {
                ProductQuickUpdateRow row = rows[i];
                row.Errors.Clear();
                row.ResolvedChanges.Clear();
                row.MatchedProductId = null;
                row.MatchedProductName = null;
                row.RecalcSelfFromRecipe = false;
                row.RecalcParents = false;
                result.Rows.Add(row);

                string keyName = (row.RawName ?? "").Trim();
                ProductRow matched = null;
                if (keyName.Length == 0)
                {
                    row.Errors.Add(ProductQuickUpdateText.RequiredEmpty("Tên mặt hàng"));
                }
                else
                {
                    int dupCnt;
                    if (gridNameCounts.TryGetValue(keyName, out dupCnt) && dupCnt > 1)
                        row.Errors.Add(ProductQuickUpdateText.DuplicateInGrid(keyName));

                    List<ProductRow> found;
                    if (!prodByName.TryGetValue(keyName, out found) || found.Count == 0)
                        row.Errors.Add(ProductQuickUpdateText.NotFound("Tên mặt hàng", keyName));
                    else if (found.Count > 1)
                        row.Errors.Add(ProductQuickUpdateText.AmbiguousProduct(keyName));
                    else
                    {
                        matched = found[0];
                        row.MatchedProductId = matched.Id;
                        row.MatchedProductName = matched.Name;
                    }
                }

                // Kiểm tra & phân giải từng trường đã gán hoặc thuộc tính chung được người dùng tích.
                for (int s = 0; s < selectable.Count; s++)
                {
                    ProductQuickUpdateFieldSpec spec = selectable[s];
                    bool isMapped = mappedSet.Contains(spec.Field);
                    bool isCommon = commonValues.IsChecked(spec.Field);
                    if (!isMapped && !isCommon)
                        continue;

                    QuoteExcelCell cell = null;
                    string rawText = "";
                    if (isMapped && row.Cells.TryGetValue(spec.Field, out cell) && cell != null)
                        rawText = (cell.Text ?? "").Trim();

                    if (rawText.Length > 0)
                    {
                        object parsedVal;
                        string err = ParseCellValue(spec, cell, rawText, groupByName, typeByName, unitByName, out parsedVal);
                        if (err != null)
                            row.Errors.Add(err);
                        else
                            row.ResolvedChanges[spec.Field] = parsedVal;
                    }
                    else if (isCommon)
                    {
                        object commonVal = commonValues.CheckedValues[spec.Field];
                        object resolvedCommon;
                        string err = ValidateCommonValue(spec, commonVal, out resolvedCommon);
                        if (err != null)
                            row.Errors.Add(err);
                        else
                            row.ResolvedChanges[spec.Field] = resolvedCommon;
                    }
                    // Ô trống và không tích thuộc tính chung -> không thêm vào ResolvedChanges (giữ nguyên giá trị cũ trong DB!).
                }

                // Kiểm tra nghiệp vụ hộp mặt hàng: loại không cho tạo mới, giá tự tính từ định lượng, và luật ProductRules.
                if (matched != null)
                {
                    List<RecipeValidationLine> existingLines;
                    if (!context.RecipesByProductId.TryGetValue(matched.Id, out existingLines))
                        existingLines = new List<RecipeValidationLine>();

                    bool changingType = row.ResolvedChanges.ContainsKey(ProductQuickUpdateField.Type);
                    string effectiveTypeId = changingType
                        ? (Convert.ToString(row.ResolvedChanges[ProductQuickUpdateField.Type], CultureInfo.InvariantCulture) ?? "")
                        : matched.EffectiveTypeId;

                    // Không cho đổi sang loại mà hộp mặt hàng không cho chọn (vd Combo/Combo mở/Dịch vụ/Dịch vụ theo giờ) nếu khác loại đang có.
                    if (changingType && !ProductRules.CanCreateType(effectiveTypeId)
                        && !string.Equals(effectiveTypeId, matched.EffectiveTypeId, StringComparison.Ordinal))
                    {
                        ProductTypeInfo targetType;
                        string typeName = typeById.TryGetValue(effectiveTypeId, out targetType) && !string.IsNullOrEmpty(targetType.Name)
                            ? targetType.Name
                            : effectiveTypeId;
                        row.Errors.Add(ProductQuickUpdateText.TypeNotAllowed(typeName));
                    }

                    // Mặt hàng có định lượng (loại hiệu lực 1/4/5 và có dòng DDINHLUONG) + cấu hình tự cập nhật giá bật:
                    // khác giá đang lưu -> lỗi dòng; bằng giá đang lưu -> không coi là thay đổi.
                    bool hasRecipePricing = ProductTypeIds.IsRecipeType(effectiveTypeId) && existingLines.Count > 0;
                    if (hasRecipePricing)
                    {
                        if (autoUpdateBuyPrice && row.ResolvedChanges.ContainsKey(ProductQuickUpdateField.BuyPrice))
                        {
                            decimal newBuy = Convert.ToDecimal(row.ResolvedChanges[ProductQuickUpdateField.BuyPrice], CultureInfo.InvariantCulture);
                            if (newBuy != matched.BuyPrice)
                                row.Errors.Add(ProductQuickUpdateText.AutoPriceFromRecipe("Giá nhập", matched.Name));
                            else
                                row.ResolvedChanges.Remove(ProductQuickUpdateField.BuyPrice);
                        }
                        if (autoUpdateCostPrice && row.ResolvedChanges.ContainsKey(ProductQuickUpdateField.CostPrice))
                        {
                            decimal newCost = Convert.ToDecimal(row.ResolvedChanges[ProductQuickUpdateField.CostPrice], CultureInfo.InvariantCulture);
                            if (newCost != matched.CostPrice)
                                row.Errors.Add(ProductQuickUpdateText.AutoPriceFromRecipe("Giá vốn", matched.Name));
                            else
                                row.ResolvedChanges.Remove(ProductQuickUpdateField.CostPrice);
                        }
                    }

                    if (TouchesStructuralFields(row.ResolvedChanges))
                    {
                        string ruleErr = ValidateStructuralRules(matched, row.ResolvedChanges, existingLines, typeById, useTwoUnits);
                        if (ruleErr != null)
                            row.Errors.Add(ruleErr);
                    }

                    row.RecalcSelfFromRecipe = changingType && hasRecipePricing;
                    row.RecalcParents = ShouldRecalcParents(row.ResolvedChanges);
                }

                if (row.HasError)
                {
                    result.ErrorRowCount++;
                }
                else if (row.ResolvedChanges.Count > 0)
                {
                    result.EffectiveUpdateRowCount++;
                    foreach (ProductQuickUpdateField f in row.ResolvedChanges.Keys)
                        effectiveFieldSet.Add(f);
                }
            }

            for (int s = 0; s < selectable.Count; s++)
            {
                if (effectiveFieldSet.Contains(selectable[s].Field))
                    result.EffectiveFieldNames.Add(selectable[s].DisplayName);
            }
            return result;
        }

        public ProductQuickUpdateSaveResult Save(
            ProductQuickUpdateValidationResult validation,
            UserSession actor,
            int faultAfterRowIndexForTest = -1)
        {
            if (!CanEdit(actor))
                return ProductQuickUpdateSaveResult.Fail("Bạn không có quyền sửa mặt hàng.");
            if (validation == null || validation.Rows.Count == 0)
                return ProductQuickUpdateSaveResult.Fail("Không có dữ liệu để cập nhật.");
            if (validation.HasErrors)
                return ProductQuickUpdateSaveResult.Fail("Còn " + validation.ErrorRowCount + " dòng lỗi, không thể cập nhật.");

            bool canViewBuy = CanViewBuyPrice(actor);
            var commands = new List<ProductQuickUpdateCommand>();
            var logRequests = new List<ActivityLogRequest>();

            for (int i = 0; i < validation.Rows.Count; i++)
            {
                ProductQuickUpdateRow row = validation.Rows[i];
                if (string.IsNullOrEmpty(row.MatchedProductId) || row.ResolvedChanges.Count == 0)
                    continue;

                var cmd = new ProductQuickUpdateCommand
                {
                    ProductId = row.MatchedProductId,
                    ProductName = row.MatchedProductName ?? row.RawName,
                    RecalcSelfFromRecipe = row.RecalcSelfFromRecipe
                };
                foreach (KeyValuePair<ProductQuickUpdateField, object> kv in row.ResolvedChanges)
                {
                    ProductQuickUpdateFieldSpec spec = ProductQuickUpdateSchema.GetSpec(kv.Key);
                    if (spec == null || (!canViewBuy && spec.RequiresViewBuyPrice))
                        continue;
                    cmd.Changes[kv.Key] = kv.Value;
                    cmd.ChangedFieldLabels.Add(spec.DisplayName);
                }
                if (cmd.Changes.Count == 0)
                    continue;
                cmd.RecalcParents = ShouldRecalcParents(cmd.Changes);

                commands.Add(cmd);
                logRequests.Add(new ActivityLogRequest
                {
                    FunctionName = ProductText.FunctionName,
                    Kind = ActivityKind.Khac,
                    Note = "Cập nhật nhanh (excel): " + cmd.ProductName + " (" + string.Join(", ", cmd.ChangedFieldLabels.ToArray()) + ")",
                    ItemName = cmd.ProductName,
                    Account = actor.UserName,
                    UserId = actor.UserId
                });
            }

            if (commands.Count == 0)
                return ProductQuickUpdateSaveResult.Fail("Không có trường nào được chọn để cập nhật.");

            int updated = _repo.SaveBatch(
                commands,
                actor.UserId,
                SystemConfig.TuDongCapNhatGiaNhapDinhLuong,
                SystemConfig.TuDongCapNhatGiaVonDinhLuong,
                delegate (FirebirdSql.Data.FirebirdClient.FbConnection conn, FirebirdSql.Data.FirebirdClient.FbTransaction tx)
                {
                    ActivityLogger.TrackBatch(conn, tx, logRequests, _databasePath);
                },
                faultAfterRowIndexForTest);

            return new ProductQuickUpdateSaveResult
            {
                Ok = true,
                UpdatedCount = updated,
                UpdatedFieldNames = new List<string>(validation.EffectiveFieldNames)
            };
        }

        private static bool TouchesStructuralFields(Dictionary<ProductQuickUpdateField, object> changes)
        {
            return changes.ContainsKey(ProductQuickUpdateField.Type)
                || changes.ContainsKey(ProductQuickUpdateField.Unit)
                || changes.ContainsKey(ProductQuickUpdateField.BigUnit)
                || changes.ContainsKey(ProductQuickUpdateField.QuyDoi);
        }

        private static bool ShouldRecalcParents(Dictionary<ProductQuickUpdateField, object> changes)
        {
            return changes.ContainsKey(ProductQuickUpdateField.BuyPrice)
                || changes.ContainsKey(ProductQuickUpdateField.CostPrice)
                || changes.ContainsKey(ProductQuickUpdateField.QuyDoi)
                || changes.ContainsKey(ProductQuickUpdateField.BigUnit)
                || changes.ContainsKey(ProductQuickUpdateField.Type);
        }

        private static string ValidateStructuralRules(
            ProductRow existing,
            Dictionary<ProductQuickUpdateField, object> changes,
            List<RecipeValidationLine> lines,
            Dictionary<string, ProductTypeInfo> typeById,
            bool useTwoUnits)
        {
            string effType = changes.ContainsKey(ProductQuickUpdateField.Type)
                ? Convert.ToString(changes[ProductQuickUpdateField.Type], CultureInfo.InvariantCulture)
                : existing.EffectiveTypeId;
            string effUnit = changes.ContainsKey(ProductQuickUpdateField.Unit)
                ? Convert.ToString(changes[ProductQuickUpdateField.Unit], CultureInfo.InvariantCulture)
                : existing.UnitId;
            string effBigUnit = changes.ContainsKey(ProductQuickUpdateField.BigUnit)
                ? Convert.ToString(changes[ProductQuickUpdateField.BigUnit], CultureInfo.InvariantCulture)
                : existing.BigUnitId;
            decimal effQuyDoi = changes.ContainsKey(ProductQuickUpdateField.QuyDoi)
                ? Convert.ToDecimal(changes[ProductQuickUpdateField.QuyDoi], CultureInfo.InvariantCulture)
                : (existing.QuyDoi ?? 0m);

            ProductTypeInfo typeInfo;
            bool typeHasRecipe = typeById.TryGetValue(effType ?? "", out typeInfo) && typeInfo.HasRecipe;

            ProductValidationResult vr = ProductRules.ValidateBeforeSave(new ProductValidationInput
            {
                TypeId = effType,
                TypeHasRecipe = typeHasRecipe,
                UseTwoUnits = useTwoUnits,
                QuyDoi = effQuyDoi,
                UnitId = effUnit,
                BigUnitId = effBigUnit,
                Lines = lines ?? new List<RecipeValidationLine>()
            });
            return vr.IsValid ? null : vr.Error;
        }
    }
}
