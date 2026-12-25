using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Phần ghi dữ liệu của <see cref="MilkTeaRepository"/>.
    /// Mọi thao tác ghi tạo tệp phụ nếu chưa có và chạy trong <see cref="DbHelper.InTransaction"/> (không tự gọi tx.Commit).
    /// </summary>
    public sealed partial class MilkTeaRepository
    {
        /// <summary>
        /// Lưu một món gốc cùng danh sách size và topping được phép trong MỘT giao dịch.
        /// Trả ID đã lưu hoặc null kèm <paramref name="errorMessage"/> nếu dữ liệu không hợp lệ.
        /// </summary>
        public string SaveProduct(MilkTeaProduct product, out string errorMessage)
        {
            errorMessage = null;
            if (product == null)
            {
                errorMessage = "Không có dữ liệu món trà sữa.";
                return null;
            }

            string name = NormalizeName(product.Name);
            if (name.Length == 0)
            {
                errorMessage = "Tên món gốc không được để trống.";
                return null;
            }
            if (name.Length > 200)
                name = name.Substring(0, 200);

            if (product.Sizes == null || product.Sizes.Count == 0)
            {
                errorMessage = "Món gốc phải có ít nhất một size.";
                return null;
            }

            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);
            string localErr = ValidateProductSizesLocal(product, mainItems);
            if (localErr != null)
            {
                errorMessage = localErr;
                return null;
            }

            List<string> distinctToppings = NormalizeToppingIds(product.ToppingProductIds);
            MilkTeaStore.EnsureCreated(_mainDatabasePath);

            bool isNew = string.IsNullOrEmpty(product.Id);
            string savedId = null;
            string txError = null;

            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                if (IsProductNameTakenIn(conn, tx, name, product.Id))
                {
                    txError = "Tên món gốc \"" + name + "\" đã tồn tại.";
                    return;
                }

                HashSet<string> existingToppings = LoadToppingIdSetIn(conn, tx);
                Dictionary<string, string> otherSizeOwners = LoadSizeOwnersIn(conn, tx, product.Id);

                for (int i = 0; i < product.Sizes.Count; i++)
                {
                    string pid = (product.Sizes[i].ProductId ?? "").Trim();
                    string itemLabel = ResolveItemLabel(pid, mainItems);
                    string ownerName;
                    if (otherSizeOwners.TryGetValue(pid, out ownerName))
                    {
                        txError = "Mặt hàng \"" + itemLabel + "\" đã thuộc món \"" + ownerName + "\".";
                        return;
                    }
                    if (existingToppings.Contains(pid) || distinctToppings.Contains(pid))
                    {
                        txError = "Mặt hàng \"" + itemLabel + "\" đang là topping, không thể dùng làm size.";
                        return;
                    }
                }

                string monId;
                int sortOrder;
                if (isNew)
                {
                    monId = DbHelper.NewId();
                    sortOrder = product.SortOrder > 0
                        ? product.SortOrder
                        : DbHelper.Int(DbHelper.Scalar(conn, tx, "SELECT COALESCE(MAX(THUTU), 0) + 1 FROM TS_MON"));
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_MON (ID, TEN, SIMAGEID, THUTU, DANGDUNG, DUNGDUONG, DUNGDA) " +
                        "VALUES (@ID, @TEN, @IMG, @THUTU, @DANGDUNG, @DUNGDUONG, @DUNGDA)",
                        "@ID", monId,
                        "@TEN", name,
                        "@IMG", string.IsNullOrWhiteSpace(product.ImageId) ? null : product.ImageId.Trim(),
                        "@THUTU", sortOrder,
                        "@DANGDUNG", product.IsActive ? 1 : 0,
                        "@DUNGDUONG", product.UsesSugar ? 1 : 0,
                        "@DUNGDA", product.UsesIce ? 1 : 0);
                }
                else
                {
                    monId = product.Id;
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE TS_MON SET TEN = @TEN, SIMAGEID = @IMG, DANGDUNG = @DANGDUNG, " +
                        "DUNGDUONG = @DUNGDUONG, DUNGDA = @DUNGDA WHERE ID = @ID",
                        "@ID", monId,
                        "@TEN", name,
                        "@IMG", string.IsNullOrWhiteSpace(product.ImageId) ? null : product.ImageId.Trim(),
                        "@DANGDUNG", product.IsActive ? 1 : 0,
                        "@DUNGDUONG", product.UsesSugar ? 1 : 0,
                        "@DUNGDA", product.UsesIce ? 1 : 0);
                    if (updated == 0)
                    {
                        txError = "Món gốc không còn tồn tại.";
                        return;
                    }
                    sortOrder = product.SortOrder;
                }

                // Thay toàn bộ size và topping của món trong cùng giao dịch.
                DbHelper.Exec(conn, tx, "DELETE FROM TS_SIZE WHERE MONID = @M", "@M", monId);
                NormalizeDefaultSize(product.Sizes);
                for (int i = 0; i < product.Sizes.Count; i++)
                {
                    MilkTeaSize sz = product.Sizes[i];
                    string szId = string.IsNullOrWhiteSpace(sz.Id) ? DbHelper.NewId() : sz.Id.Trim();
                    string szName = NormalizeName(sz.SizeName);
                    if (szName.Length > 100)
                        szName = szName.Substring(0, 100);
                    string pid = (sz.ProductId ?? "").Trim();
                    int szOrder = i + 1;

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_SIZE (ID, MONID, DMATHANGID, TENSIZE, THUTU, MACDINH) " +
                        "VALUES (@ID, @MONID, @MH, @TEN, @THUTU, @MD)",
                        "@ID", szId,
                        "@MONID", monId,
                        "@MH", pid,
                        "@TEN", szName,
                        "@THUTU", szOrder,
                        "@MD", sz.IsDefault ? 1 : 0);
                    sz.Id = szId;
                    sz.MilkTeaProductId = monId;
                    sz.ProductId = pid;
                    sz.SizeName = szName;
                    sz.SortOrder = szOrder;
                }

                DbHelper.Exec(conn, tx, "DELETE FROM TS_MON_TOPPING WHERE MONID = @M", "@M", monId);
                for (int i = 0; i < distinctToppings.Count; i++)
                {
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_MON_TOPPING (MONID, DMATHANGID) VALUES (@M, @T)",
                        "@M", monId, "@T", distinctToppings[i]);
                }

                product.Id = monId;
                product.Name = name;
                product.SortOrder = sortOrder;
                product.ToppingProductIds = distinctToppings;
                savedId = monId;
            });

            errorMessage = txError;
            return txError == null ? savedId : null;
        }

        /// <summary>Xóa hẳn một món gốc cùng size và liên kết topping của món đó trong một giao dịch.</summary>
        public string DeleteProduct(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
                return "Chưa chọn món gốc để xóa.";
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return "Món gốc không còn tồn tại.";

            string error = null;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DbHelper.Exec(conn, tx, "DELETE FROM TS_MON_TOPPING WHERE MONID = @M", "@M", productId);
                DbHelper.Exec(conn, tx, "DELETE FROM TS_SIZE WHERE MONID = @M", "@M", productId);
                int deleted = DbHelper.Exec(conn, tx, "DELETE FROM TS_MON WHERE ID = @I", "@I", productId);
                if (deleted == 0)
                    error = "Món gốc không còn tồn tại.";
            });
            return error;
        }

        /// <summary>Đổi thứ tự hiển thị món gốc lên (-1) hoặc xuống (+1). Trả true nếu có thay đổi.</summary>
        public bool MoveProduct(string productId, int delta)
        {
            if (string.IsNullOrWhiteSpace(productId) || delta == 0 || !MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
                return false;

            bool moved = false;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                List<MilkTeaProduct> list = LoadProductsRawIn(conn, tx);
                int idx = list.FindIndex(p => string.Equals(p.Id, productId, StringComparison.Ordinal));
                int target = idx + (delta < 0 ? -1 : 1);
                if (idx < 0 || target < 0 || target >= list.Count)
                    return;

                MilkTeaProduct tmp = list[idx];
                list[idx] = list[target];
                list[target] = tmp;

                for (int i = 0; i < list.Count; i++)
                {
                    DbHelper.Exec(conn, tx,
                        "UPDATE TS_MON SET THUTU = @O WHERE ID = @I",
                        "@O", i + 1, "@I", list[i].Id);
                }
                moved = true;
            });
            return moved;
        }

        /// <summary>
        /// Chép cách khai báo (dùng Đường, dùng Đá, danh sách topping được phép) từ một món gốc sang các món gốc khác
        /// trong một giao dịch. Không đụng size vì mỗi mặt hàng chỉ thuộc một món gốc.
        /// </summary>
        public int CopyConfigToProducts(string sourceProductId, IList<string> targetProductIds, out string errorMessage)
        {
            errorMessage = null;
            if (string.IsNullOrWhiteSpace(sourceProductId))
            {
                errorMessage = "Chưa chọn món gốc nguồn để chép.";
                return 0;
            }
            if (targetProductIds == null || targetProductIds.Count == 0)
            {
                errorMessage = "Hãy chọn ít nhất một món gốc đích để chép.";
                return 0;
            }
            if (!MilkTeaStore.EnsureUpgradedIfExists(_mainDatabasePath))
            {
                errorMessage = "Món gốc nguồn không tồn tại.";
                return 0;
            }

            var targets = new List<string>();
            for (int i = 0; i < targetProductIds.Count; i++)
            {
                string tid = (targetProductIds[i] ?? "").Trim();
                if (tid.Length == 0 || string.Equals(tid, sourceProductId, StringComparison.Ordinal))
                    continue;
                if (!targets.Contains(tid))
                    targets.Add(tid);
            }
            if (targets.Count == 0)
            {
                errorMessage = "Hãy chọn ít nhất một món gốc khác để chép.";
                return 0;
            }

            int copied = 0;
            string txError = null;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                DataTable srcDt = DbHelper.Table(conn, tx,
                    "SELECT DUNGDUONG, DUNGDA FROM TS_MON WHERE ID = @I", "@I", sourceProductId);
                if (srcDt.Rows.Count == 0)
                {
                    txError = "Món gốc nguồn không còn tồn tại.";
                    return;
                }
                int usesSugar = DbHelper.Int(srcDt.Rows[0]["DUNGDUONG"]) != 0 ? 1 : 0;
                int usesIce = DbHelper.Int(srcDt.Rows[0]["DUNGDA"]) != 0 ? 1 : 0;
                List<string> srcToppings = LoadToppingIdsForProductIn(conn, tx, sourceProductId);

                for (int i = 0; i < targets.Count; i++)
                {
                    string targetId = targets[i];
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE TS_MON SET DUNGDUONG = @S, DUNGDA = @D WHERE ID = @I",
                        "@S", usesSugar, "@D", usesIce, "@I", targetId);
                    if (updated == 0)
                        continue;

                    DbHelper.Exec(conn, tx, "DELETE FROM TS_MON_TOPPING WHERE MONID = @M", "@M", targetId);
                    for (int j = 0; j < srcToppings.Count; j++)
                    {
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TS_MON_TOPPING (MONID, DMATHANGID) VALUES (@M, @T)",
                            "@M", targetId, "@T", srcToppings[j]);
                    }
                    copied++;
                }
            });

            errorMessage = txError;
            return txError == null ? copied : 0;
        }

        // ------------------------------------------------------------------ Helpers kiểm tra

        private static string ValidateProductSizesLocal(MilkTeaProduct product, Dictionary<string, MilkTeaItemLookup> mainItems)
        {
            var sizeNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var productIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < product.Sizes.Count; i++)
            {
                MilkTeaSize sz = product.Sizes[i];
                if (sz == null)
                    return "Mỗi size phải chọn mặt hàng và nhập tên size.";
                string pid = (sz.ProductId ?? "").Trim();
                string szName = NormalizeName(sz.SizeName);
                if (pid.Length == 0 || szName.Length == 0)
                    return "Mỗi size phải chọn mặt hàng và nhập tên size.";
                if (!sizeNames.Add(szName))
                    return "Tên size \"" + szName + "\" bị trùng trong cùng món.";
                if (!productIds.Add(pid))
                    return "Mặt hàng \"" + ResolveItemLabel(pid, mainItems) + "\" không được gắn cho hai size cùng một món.";
            }
            return null;
        }

        private static void NormalizeDefaultSize(List<MilkTeaSize> sizes)
        {
            int defIndex = -1;
            for (int i = 0; i < sizes.Count; i++)
            {
                if (sizes[i].IsDefault)
                {
                    if (defIndex < 0)
                        defIndex = i;
                    else
                        sizes[i].IsDefault = false;
                }
            }
            if (defIndex < 0 && sizes.Count > 0)
                sizes[0].IsDefault = true;
        }

        private static List<string> NormalizeToppingIds(IList<string> ids)
        {
            var list = new List<string>();
            if (ids == null)
                return list;
            for (int i = 0; i < ids.Count; i++)
            {
                string id = (ids[i] ?? "").Trim();
                if (id.Length > 0 && !list.Contains(id))
                    list.Add(id);
            }
            return list;
        }

        private static bool IsProductNameTakenIn(FbConnection conn, FbTransaction tx, string normalizedName, string excludeId)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT ID, TEN FROM TS_MON");
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["ID"]) ?? "";
                if (!string.IsNullOrEmpty(excludeId) && string.Equals(id, excludeId, StringComparison.Ordinal))
                    continue;
                if (string.Equals(NormalizeName(DbHelper.Str(r["TEN"])), normalizedName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static Dictionary<string, string> LoadSizeOwnersIn(FbConnection conn, FbTransaction tx, string excludeProductId)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT S.DMATHANGID, S.MONID, M.TEN FROM TS_SIZE S INNER JOIN TS_MON M ON M.ID = S.MONID");
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
            {
                string monId = DbHelper.Str(r["MONID"]) ?? "";
                if (!string.IsNullOrEmpty(excludeProductId) && string.Equals(monId, excludeProductId, StringComparison.Ordinal))
                    continue;
                string mhId = DbHelper.Str(r["DMATHANGID"]) ?? "";
                if (mhId.Length > 0 && !map.ContainsKey(mhId))
                    map[mhId] = DbHelper.Str(r["TEN"]) ?? "";
            }
            return map;
        }

        private static string ResolveItemLabel(string productId, Dictionary<string, MilkTeaItemLookup> mainItems)
        {
            MilkTeaItemLookup info;
            if (mainItems != null && mainItems.TryGetValue(productId, out info) && !string.IsNullOrWhiteSpace(info.Name))
                return info.Name.Trim();
            return productId;
        }
    }
}
