using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.MilkTea
{
    /// <summary>
    /// Dịch vụ quản lý khai báo món trà sữa (size, đường/đá, topping) trên tệp phụ &lt;CSDL&gt;_TRASUA.FDB.
    /// Quyền dùng đúng quyền của Danh mục mặt hàng; lưu vết theo mẫu KitchenStationService.
    /// Mọi hàm đọc trả rỗng khi <see cref="AppBrand.IsMilkTea"/> là false (không tạo tệp phụ).
    /// </summary>
    public sealed class MilkTeaService
    {
        private readonly string _databasePath;
        private readonly MilkTeaRepository _repo;
        private readonly bool _isMilkTeaEnabled;

        /// <summary>Thuộc tính đọc cờ bản trà sữa (tránh cảnh báo mã không chạy tới CS0162 do hằng const).</summary>
        public static bool IsMilkTeaEdition
        {
            get { return AppBrand.IsMilkTea; }
        }

        public MilkTeaService(string databasePath)
            : this(databasePath, IsMilkTeaEdition)
        {
        }

        public MilkTeaService(string databasePath, bool isMilkTeaEnabled)
        {
            if (string.IsNullOrWhiteSpace(databasePath))
                throw new ArgumentException("Thiếu đường dẫn CSDL.", "databasePath");
            _databasePath = databasePath;
            _repo = new MilkTeaRepository(databasePath);
            _isMilkTeaEnabled = isMilkTeaEnabled;
        }

        // ------------------------------------------------------------------ Quyền (dùng quyền Danh mục mặt hàng)

        public static bool CanView(UserSession session = null)
        {
            return AppSession.Can(session ?? AppSession.Current, MilkTeaConstants.FunctionName, RoleModes.View);
        }

        public static bool CanAdd(UserSession session = null)
        {
            return AppSession.Can(session ?? AppSession.Current, MilkTeaConstants.FunctionName, RoleModes.Add);
        }

        public static bool CanEdit(UserSession session = null)
        {
            return AppSession.Can(session ?? AppSession.Current, MilkTeaConstants.FunctionName, RoleModes.Edit);
        }

        public static bool CanRemove(UserSession session = null)
        {
            return AppSession.Can(session ?? AppSession.Current, MilkTeaConstants.FunctionName, RoleModes.Remove);
        }

        // ------------------------------------------------------------------ Đọc (trả rỗng khi không phải bản trà sữa)

        public List<MilkTeaProduct> LoadProducts(bool forSale = false)
        {
            if (!_isMilkTeaEnabled)
                return new List<MilkTeaProduct>();
            return _repo.LoadProducts(forSale);
        }

        public MilkTeaProduct LoadProduct(string productId)
        {
            if (!_isMilkTeaEnabled)
                return null;
            return _repo.LoadProduct(productId);
        }

        public List<MilkTeaOptionGroup> LoadOptionGroups()
        {
            if (!_isMilkTeaEnabled)
                return new List<MilkTeaOptionGroup>();
            return _repo.LoadOptionGroups();
        }

        public List<MilkTeaOption> LoadOptions()
        {
            if (!_isMilkTeaEnabled)
                return new List<MilkTeaOption>();
            return _repo.LoadOptions();
        }

        public List<MilkTeaTopping> LoadToppings(bool forSale = false)
        {
            if (!_isMilkTeaEnabled)
                return new List<MilkTeaTopping>();
            return _repo.LoadToppings(forSale);
        }

        public MilkTeaCatalogSnapshot LoadCatalog(bool forSale = false)
        {
            if (!_isMilkTeaEnabled)
                return new MilkTeaCatalogSnapshot();
            return _repo.LoadCatalog(forSale);
        }

        public List<MilkTeaItemLookup> LoadSelectableMainItems()
        {
            if (!_isMilkTeaEnabled)
                return new List<MilkTeaItemLookup>();
            return _repo.LoadSelectableMainItems();
        }

        // ------------------------------------------------------------------ Ghi món gốc

        /// <summary>
        /// Kiểm quyền, kiểm hợp lệ trước khi lưu, lưu món gốc + size + topping trong một giao dịch và ghi lưu vết.
        /// Size chưa có định lượng trả cảnh báo nhẹ trong <see cref="MilkTeaProductSaveResult.Warnings"/>, vẫn cho lưu.
        /// </summary>
        public MilkTeaProductSaveResult SaveProduct(MilkTeaProduct product, UserSession session = null)
        {
            var result = new MilkTeaProductSaveResult();
            if (!_isMilkTeaEnabled)
            {
                result.ErrorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return result;
            }
            if (product == null)
            {
                result.ErrorMessage = "Không có dữ liệu món trà sữa.";
                return result;
            }

            UserSession actor = session ?? AppSession.Current;
            bool isNew = string.IsNullOrEmpty(product.Id);
            if (isNew && !CanAdd(actor))
            {
                result.ErrorMessage = "Bạn không có quyền thêm món trà sữa.";
                return result;
            }
            if (!isNew && !CanEdit(actor))
            {
                result.ErrorMessage = "Bạn không có quyền sửa món trà sữa.";
                return result;
            }

            string preErr = ValidateBeforeSave(product);
            if (preErr != null)
            {
                result.ErrorMessage = preErr;
                return result;
            }

            string saveErr;
            string savedId = _repo.SaveProduct(product, out saveErr);
            if (saveErr != null)
            {
                result.ErrorMessage = saveErr;
                return result;
            }

            result.Ok = true;
            result.SavedId = savedId;
            CollectMissingRecipeWarnings(savedId, result.Warnings);
            TryAudit(actor, savedId ?? "", product.Name, AuditText.MilkTeaProductSaved(isNew, product.Name));
            return result;
        }

        public string DeleteProduct(string productId, UserSession session = null)
        {
            if (!_isMilkTeaEnabled)
                return "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
            UserSession actor = session ?? AppSession.Current;
            if (!CanRemove(actor))
                return "Bạn không có quyền xóa món trà sữa.";

            MilkTeaProduct existing = _repo.LoadProduct(productId);
            string err = _repo.DeleteProduct(productId);
            if (err == null)
            {
                string name = existing != null && !string.IsNullOrWhiteSpace(existing.Name) ? existing.Name : (productId ?? "");
                TryAudit(actor, productId ?? "", name, AuditText.MilkTeaProductDeleted(name));
            }
            return err;
        }

        public bool MoveProduct(string productId, int delta, out string errorMessage, UserSession session = null)
        {
            errorMessage = null;
            if (!_isMilkTeaEnabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return false;
            }
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
            {
                errorMessage = "Bạn không có quyền sửa thứ tự món trà sữa.";
                return false;
            }

            MilkTeaProduct existing = _repo.LoadProduct(productId);
            bool moved = _repo.MoveProduct(productId, delta);
            if (moved)
            {
                string name = existing != null && !string.IsNullOrWhiteSpace(existing.Name) ? existing.Name : (productId ?? "");
                TryAudit(actor, productId ?? "", name, AuditText.MilkTeaProductMoved(name));
            }
            return moved;
        }

        public int CopyConfigToProducts(
            string sourceProductId,
            IList<string> targetProductIds,
            out string errorMessage,
            UserSession session = null)
        {
            errorMessage = null;
            if (!_isMilkTeaEnabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return 0;
            }
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
            {
                errorMessage = "Bạn không có quyền sửa món trà sữa.";
                return 0;
            }

            MilkTeaProduct source = _repo.LoadProduct(sourceProductId);
            int copied = _repo.CopyConfigToProducts(sourceProductId, targetProductIds, out errorMessage);
            if (errorMessage == null && copied > 0)
            {
                string srcName = source != null && !string.IsNullOrWhiteSpace(source.Name) ? source.Name : (sourceProductId ?? "");
                TryAudit(actor, sourceProductId ?? "", srcName, AuditText.MilkTeaConfigCopied(srcName, copied));
            }
            return copied;
        }

        // ------------------------------------------------------------------ Ghi đường/đá & topping

        public bool SaveOptions(
            IList<MilkTeaOptionGroup> groups,
            IList<MilkTeaOption> options,
            out string errorMessage,
            UserSession session = null)
        {
            errorMessage = null;
            if (!_isMilkTeaEnabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return false;
            }
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
            {
                errorMessage = "Bạn không có quyền sửa các mức đường, đá.";
                return false;
            }

            bool ok = _repo.SaveOptions(groups, options, out errorMessage);
            if (ok)
            {
                int count = options != null ? options.Count : 0;
                TryAudit(actor, "OPTIONS", "Các mức đường, đá", AuditText.MilkTeaOptionsSaved(count));
            }
            return ok;
        }

        public bool SaveToppings(
            IList<MilkTeaTopping> toppings,
            out string errorMessage,
            UserSession session = null)
        {
            errorMessage = null;
            if (!_isMilkTeaEnabled)
            {
                errorMessage = "Chức năng chỉ dùng trên bản Kivaro Trà Sữa.";
                return false;
            }
            UserSession actor = session ?? AppSession.Current;
            if (!CanEdit(actor))
            {
                errorMessage = "Bạn không có quyền sửa danh sách topping.";
                return false;
            }

            bool ok = _repo.SaveToppings(toppings, out errorMessage);
            if (ok)
            {
                int count = toppings != null ? toppings.Count : 0;
                TryAudit(actor, "TOPPINGS", "Danh sách topping", AuditText.MilkTeaToppingsSaved(count));
            }
            return ok;
        }

        // ------------------------------------------------------------------ Helpers

        private string ValidateBeforeSave(MilkTeaProduct product)
        {
            string name = (product.Name ?? "").Trim();
            if (name.Length == 0)
                return "Tên món gốc không được để trống.";

            if (product.Sizes == null || product.Sizes.Count == 0)
                return "Món gốc phải có ít nhất một size.";

            var sizeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sizeProductIds = new HashSet<string>(StringComparer.Ordinal);
            var selectedToppingSet = new HashSet<string>(StringComparer.Ordinal);
            if (product.ToppingProductIds != null)
            {
                for (int i = 0; i < product.ToppingProductIds.Count; i++)
                {
                    string tid = (product.ToppingProductIds[i] ?? "").Trim();
                    if (tid.Length > 0)
                        selectedToppingSet.Add(tid);
                }
            }

            for (int i = 0; i < product.Sizes.Count; i++)
            {
                MilkTeaSize sz = product.Sizes[i];
                if (sz == null)
                    return "Mỗi size phải chọn mặt hàng và nhập tên size.";
                string pid = (sz.ProductId ?? "").Trim();
                string szName = (sz.SizeName ?? "").Trim();
                if (pid.Length == 0 || szName.Length == 0)
                    return "Mỗi size phải chọn mặt hàng và nhập tên size.";
                if (!sizeNames.Add(szName))
                    return "Tên size \"" + szName + "\" bị trùng trong cùng món.";
                if (!sizeProductIds.Add(pid))
                    return "Mặt hàng \"" + FormatSizeItem(sz) + "\" không được gắn cho hai size cùng một món.";
                if (selectedToppingSet.Contains(pid))
                    return "Mặt hàng \"" + FormatSizeItem(sz) + "\" đang là topping, không thể dùng làm size.";
            }

            // Kiểm trùng tên, mặt hàng thuộc món khác, và mặt hàng đã nằm trong danh sách topping chung.
            if (MilkTeaStore.Exists(_databasePath))
            {
                List<MilkTeaProduct> existing = _repo.LoadProducts(forSale: false);
                for (int i = 0; i < existing.Count; i++)
                {
                    MilkTeaProduct other = existing[i];
                    if (!string.IsNullOrEmpty(product.Id) && string.Equals(other.Id, product.Id, StringComparison.Ordinal))
                        continue;
                    if (string.Equals((other.Name ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase))
                        return "Tên món gốc \"" + name + "\" đã tồn tại.";

                    for (int j = 0; j < other.Sizes.Count; j++)
                    {
                        string otherPid = (other.Sizes[j].ProductId ?? "").Trim();
                        if (sizeProductIds.Contains(otherPid))
                        {
                            string itemLabel = !string.IsNullOrWhiteSpace(other.Sizes[j].ProductName)
                                ? other.Sizes[j].ProductName.Trim()
                                : otherPid;
                            return "Mặt hàng \"" + itemLabel + "\" đã thuộc món \"" + other.Name + "\".";
                        }
                    }
                }

                List<MilkTeaTopping> existingToppings = _repo.LoadToppings(forSale: false);
                for (int i = 0; i < existingToppings.Count; i++)
                {
                    string topId = (existingToppings[i].ProductId ?? "").Trim();
                    if (sizeProductIds.Contains(topId))
                    {
                        string itemLabel = !string.IsNullOrWhiteSpace(existingToppings[i].ProductName)
                            ? existingToppings[i].ProductName.Trim()
                            : topId;
                        return "Mặt hàng \"" + itemLabel + "\" đang là topping, không thể dùng làm size.";
                    }
                }
            }

            return null;
        }

        private void CollectMissingRecipeWarnings(string savedProductId, List<string> warnings)
        {
            if (string.IsNullOrEmpty(savedProductId) || warnings == null)
                return;
            MilkTeaProduct reloaded = _repo.LoadProduct(savedProductId);
            if (reloaded == null || reloaded.Sizes == null)
                return;
            for (int i = 0; i < reloaded.Sizes.Count; i++)
            {
                MilkTeaSize sz = reloaded.Sizes[i];
                if (!sz.HasRecipe)
                {
                    string label = string.IsNullOrWhiteSpace(sz.ProductName)
                        ? sz.SizeName
                        : sz.SizeName + " (" + sz.ProductName + ")";
                    warnings.Add("Size " + label + ": " + MilkTeaConstants.MissingRecipeWarning + ".");
                }
            }
        }

        private static string FormatSizeItem(MilkTeaSize sz)
        {
            if (sz == null)
                return "";
            if (!string.IsNullOrWhiteSpace(sz.ProductName))
                return sz.ProductName.Trim();
            return (sz.ProductId ?? "").Trim();
        }

        private void TryAudit(UserSession session, string targetId, string targetName, string note)
        {
            // Lưu vết sau khi lưu: không cùng transaction vì dữ liệu trà sữa nằm ở tệp phụ (_TRASUA.FDB) khác DATA.FDB.
            try
            {
                if (string.IsNullOrEmpty(_databasePath))
                    return;
                UserSession actor = session ?? AppSession.Current;
                var logger = new ActivityLogger(
                    _databasePath,
                    AuditText.ResolveAccount(actor),
                    AuditText.ResolveUserId(actor));
                logger.Write(
                    AuditText.FuncMilkTea,
                    ActivityKind.Khac,
                    targetId ?? "",
                    AuditText.Clip((targetName ?? "").Trim()),
                    AuditText.Clip(note));
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("MilkTeaService audit log failed: " + ex.Message);
            }
        }
    }
}
