using System;
using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Phần ghi cấu hình Đường/Đá (TS_NHOMLUACHON, TS_LUACHON) và Danh sách topping (TS_TOPPING).</summary>
    public sealed partial class MilkTeaRepository
    {
        /// <summary>Lưu cấu hình các nhóm lựa chọn (Đường, Đá) và danh sách mức lựa chọn trong một giao dịch.</summary>
        public bool SaveOptions(IList<MilkTeaOptionGroup> groups, IList<MilkTeaOption> options, out string errorMessage)
        {
            errorMessage = null;
            List<MilkTeaOptionGroup> normGroups = NormalizeOptionGroups(groups);
            List<MilkTeaOption> normOptions = options != null ? new List<MilkTeaOption>(options) : new List<MilkTeaOption>();

            string err = ValidateOptions(normGroups, normOptions);
            if (err != null)
            {
                errorMessage = err;
                return false;
            }

            MilkTeaStore.EnsureCreated(_mainDatabasePath);
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                for (int i = 0; i < normGroups.Count; i++)
                {
                    MilkTeaOptionGroup g = normGroups[i];
                    int updated = DbHelper.Exec(conn, tx,
                        "UPDATE TS_NHOMLUACHON SET TEN = @T, BATBUOC = @R WHERE NHOM = @N",
                        "@T", g.Name, "@R", g.IsRequired ? 1 : 0, "@N", (int)g.Group);
                    if (updated == 0)
                    {
                        DbHelper.Exec(conn, tx,
                            "INSERT INTO TS_NHOMLUACHON (NHOM, TEN, BATBUOC) VALUES (@N, @T, @R)",
                            "@N", (int)g.Group, "@T", g.Name, "@R", g.IsRequired ? 1 : 0);
                    }
                }

                DbHelper.Exec(conn, tx, "DELETE FROM TS_LUACHON");
                int sugarOrder = 0;
                int iceOrder = 0;
                bool sugarHasDefault = false;
                bool iceHasDefault = false;
                for (int i = 0; i < normOptions.Count; i++)
                {
                    MilkTeaOption o = normOptions[i];
                    string oid = string.IsNullOrWhiteSpace(o.Id) ? DbHelper.NewId() : o.Id.Trim();
                    string oname = NormalizeName(o.Name);
                    if (oname.Length > 100)
                        oname = oname.Substring(0, 100);
                    int order = o.Group == MilkTeaOptionGroupKind.Sugar ? ++sugarOrder : ++iceOrder;
                    bool isDef = false;
                    if (o.IsDefault)
                    {
                        if (o.Group == MilkTeaOptionGroupKind.Sugar && !sugarHasDefault)
                        {
                            isDef = true;
                            sugarHasDefault = true;
                        }
                        else if (o.Group == MilkTeaOptionGroupKind.Ice && !iceHasDefault)
                        {
                            isDef = true;
                            iceHasDefault = true;
                        }
                    }

                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_LUACHON (ID, NHOM, TEN, THUTU, MACDINH) VALUES (@ID, @N, @T, @O, @D)",
                        "@ID", oid,
                        "@N", (int)o.Group,
                        "@T", oname,
                        "@O", order,
                        "@D", isDef ? 1 : 0);
                    o.Id = oid;
                    o.Name = oname;
                    o.SortOrder = order;
                    o.IsDefault = isDef;
                }
            });
            return true;
        }

        /// <summary>Lưu danh sách topping chung trong một giao dịch; chặn mặt hàng đang là size của món gốc.</summary>
        public bool SaveToppings(IList<MilkTeaTopping> toppings, out string errorMessage)
        {
            errorMessage = null;
            var list = toppings != null ? new List<MilkTeaTopping>(toppings) : new List<MilkTeaTopping>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, MilkTeaItemLookup> mainItems = LoadMainItemMap(includeInactive: true);

            for (int i = 0; i < list.Count; i++)
            {
                MilkTeaTopping t = list[i];
                if (t == null || string.IsNullOrWhiteSpace(t.ProductId))
                {
                    errorMessage = "Topping phải chọn mặt hàng hợp lệ.";
                    return false;
                }
                string pid = t.ProductId.Trim();
                if (!seen.Add(pid))
                {
                    errorMessage = "Mặt hàng \"" + ResolveItemLabel(pid, mainItems) + "\" bị trùng trong danh sách topping.";
                    return false;
                }
                if (t.MaxPerCup <= 0)
                {
                    errorMessage = "Số phần tối đa mỗi ly của topping \"" + ResolveItemLabel(pid, mainItems) + "\" phải lớn hơn 0.";
                    return false;
                }
            }

            MilkTeaStore.EnsureCreated(_mainDatabasePath);
            string txError = null;
            DbHelper.InTransaction(_storePath, (conn, tx) =>
            {
                Dictionary<string, string> sizeOwners = LoadSizeOwnersIn(conn, tx, null);
                for (int i = 0; i < list.Count; i++)
                {
                    string pid = list[i].ProductId.Trim();
                    string ownerName;
                    if (sizeOwners.TryGetValue(pid, out ownerName))
                    {
                        txError = "Mặt hàng \"" + ResolveItemLabel(pid, mainItems) + "\" đang là size của món \"" + ownerName + "\", không thể chọn làm topping.";
                        return;
                    }
                }

                HashSet<string> oldIds = LoadToppingIdSetIn(conn, tx);
                DbHelper.Exec(conn, tx, "DELETE FROM TS_TOPPING");
                for (int i = 0; i < list.Count; i++)
                {
                    string pid = list[i].ProductId.Trim();
                    int max = list[i].MaxPerCup;
                    int order = i + 1;
                    DbHelper.Exec(conn, tx,
                        "INSERT INTO TS_TOPPING (DMATHANGID, THUTU, TOIDA) VALUES (@MH, @O, @M)",
                        "@MH", pid, "@O", order, "@M", max);
                    list[i].ProductId = pid;
                    list[i].SortOrder = order;
                }

                foreach (string oldId in oldIds)
                {
                    if (!seen.Contains(oldId))
                        DbHelper.Exec(conn, tx, "DELETE FROM TS_MON_TOPPING WHERE DMATHANGID = @T", "@T", oldId);
                }
            });

            errorMessage = txError;
            return txError == null;
        }

        private static List<MilkTeaOptionGroup> NormalizeOptionGroups(IList<MilkTeaOptionGroup> groups)
        {
            MilkTeaOptionGroup sugar = null;
            MilkTeaOptionGroup ice = null;
            if (groups != null)
            {
                for (int i = 0; i < groups.Count; i++)
                {
                    MilkTeaOptionGroup g = groups[i];
                    if (g == null) continue;
                    if (g.Group == MilkTeaOptionGroupKind.Sugar) sugar = g;
                    else if (g.Group == MilkTeaOptionGroupKind.Ice) ice = g;
                }
            }
            return new List<MilkTeaOptionGroup>
            {
                new MilkTeaOptionGroup
                {
                    Group = MilkTeaOptionGroupKind.Sugar,
                    Name = sugar != null && !string.IsNullOrWhiteSpace(sugar.Name) ? sugar.Name.Trim() : "Đường",
                    IsRequired = sugar == null || sugar.IsRequired
                },
                new MilkTeaOptionGroup
                {
                    Group = MilkTeaOptionGroupKind.Ice,
                    Name = ice != null && !string.IsNullOrWhiteSpace(ice.Name) ? ice.Name.Trim() : "Đá",
                    IsRequired = ice == null || ice.IsRequired
                }
            };
        }

        private static string ValidateOptions(List<MilkTeaOptionGroup> groups, List<MilkTeaOption> options)
        {
            var sugarNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var iceNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < options.Count; i++)
            {
                MilkTeaOption o = options[i];
                if (o == null)
                    return "Tên mức lựa chọn không được để trống.";
                string oname = NormalizeName(o.Name);
                if (oname.Length == 0)
                    return "Tên mức lựa chọn không được để trống.";
                HashSet<string> set = o.Group == MilkTeaOptionGroupKind.Sugar ? sugarNames : iceNames;
                string groupLabel = o.Group == MilkTeaOptionGroupKind.Sugar ? "Đường" : "Đá";
                if (!set.Add(oname))
                    return "Mức \"" + oname + "\" bị trùng trong nhóm " + groupLabel + ".";
            }
            for (int i = 0; i < groups.Count; i++)
            {
                MilkTeaOptionGroup g = groups[i];
                if (!g.IsRequired)
                    continue;
                int count = g.Group == MilkTeaOptionGroupKind.Sugar ? sugarNames.Count : iceNames.Count;
                if (count == 0)
                    return "Nhóm " + g.Name + " đang bắt buộc chọn, hãy thêm ít nhất một mức.";
            }
            return null;
        }
    }
}
