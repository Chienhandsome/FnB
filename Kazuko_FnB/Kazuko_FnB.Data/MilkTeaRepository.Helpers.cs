using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Các hàm đọc bảng thô và ánh xạ dòng dùng chung cho <see cref="MilkTeaRepository"/>.</summary>
    public sealed partial class MilkTeaRepository
    {
        private static List<MilkTeaProduct> LoadProductsRawIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, TEN, SIMAGEID, THUTU, DANGDUNG, DUNGDUONG, DUNGDA FROM TS_MON ORDER BY THUTU, TEN");
            var list = new List<MilkTeaProduct>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(ProductFrom(r));
            return list;
        }

        private static List<MilkTeaSize> LoadSizesRawIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, MONID, DMATHANGID, TENSIZE, THUTU, MACDINH FROM TS_SIZE ORDER BY MONID, THUTU, TENSIZE");
            var list = new List<MilkTeaSize>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(SizeFrom(r));
            return list;
        }

        private static List<MilkTeaSize> LoadSizesForProductIn(FbConnection conn, FbTransaction tx, string productId)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, MONID, DMATHANGID, TENSIZE, THUTU, MACDINH FROM TS_SIZE WHERE MONID = @M ORDER BY THUTU, TENSIZE",
                "@M", productId);
            var list = new List<MilkTeaSize>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(SizeFrom(r));
            return list;
        }

        private static List<KeyValuePair<string, string>> LoadProductToppingsRawIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT MONID, DMATHANGID FROM TS_MON_TOPPING");
            var list = new List<KeyValuePair<string, string>>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
                list.Add(new KeyValuePair<string, string>(DbHelper.Str(r["MONID"]) ?? "", DbHelper.Str(r["DMATHANGID"]) ?? ""));
            return list;
        }

        private static List<string> LoadToppingIdsForProductIn(FbConnection conn, FbTransaction tx, string productId)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT DMATHANGID FROM TS_MON_TOPPING WHERE MONID = @M", "@M", productId);
            var list = new List<string>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["DMATHANGID"]);
                if (!string.IsNullOrEmpty(id))
                    list.Add(id);
            }
            return list;
        }

        private static List<MilkTeaTopping> LoadToppingsRawIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT DMATHANGID, THUTU, TOIDA FROM TS_TOPPING ORDER BY THUTU, DMATHANGID");
            var list = new List<MilkTeaTopping>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                int max = DbHelper.Int(r["TOIDA"]);
                list.Add(new MilkTeaTopping
                {
                    ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                    SortOrder = DbHelper.Int(r["THUTU"]),
                    MaxPerCup = max > 0 ? max : MilkTeaConstants.DefaultMaxToppingPerCup
                });
            }
            return list;
        }

        private static HashSet<string> LoadToppingIdSetIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT DMATHANGID FROM TS_TOPPING");
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (DataRow r in dt.Rows)
            {
                string id = DbHelper.Str(r["DMATHANGID"]);
                if (!string.IsNullOrEmpty(id))
                    set.Add(id);
            }
            return set;
        }

        private static List<MilkTeaOptionGroup> LoadOptionGroupsIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx, "SELECT NHOM, TEN, BATBUOC FROM TS_NHOMLUACHON ORDER BY NHOM");
            var list = new List<MilkTeaOptionGroup>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new MilkTeaOptionGroup
                {
                    Group = NormalizeGroupKind(DbHelper.Int(r["NHOM"])),
                    Name = DbHelper.Str(r["TEN"]) ?? "",
                    IsRequired = DbHelper.Int(r["BATBUOC"]) != 0
                });
            }
            return list;
        }

        private static List<MilkTeaOption> LoadOptionsIn(FbConnection conn, FbTransaction tx)
        {
            DataTable dt = DbHelper.Table(conn, tx,
                "SELECT ID, NHOM, TEN, THUTU, MACDINH FROM TS_LUACHON ORDER BY NHOM, THUTU, TEN");
            var list = new List<MilkTeaOption>(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new MilkTeaOption
                {
                    Id = DbHelper.Str(r["ID"]) ?? "",
                    Group = NormalizeGroupKind(DbHelper.Int(r["NHOM"])),
                    Name = DbHelper.Str(r["TEN"]) ?? "",
                    SortOrder = DbHelper.Int(r["THUTU"]),
                    IsDefault = DbHelper.Int(r["MACDINH"]) != 0
                });
            }
            return list;
        }

        private static MilkTeaProduct ProductFrom(DataRow r)
        {
            return new MilkTeaProduct
            {
                Id = DbHelper.Str(r["ID"]) ?? "",
                Name = DbHelper.Str(r["TEN"]) ?? "",
                ImageId = DbHelper.Str(r["SIMAGEID"]),
                SortOrder = DbHelper.Int(r["THUTU"]),
                IsActive = DbHelper.Int(r["DANGDUNG"]) != 0,
                UsesSugar = DbHelper.Int(r["DUNGDUONG"]) != 0,
                UsesIce = DbHelper.Int(r["DUNGDA"]) != 0
            };
        }

        private static MilkTeaSize SizeFrom(DataRow r)
        {
            return new MilkTeaSize
            {
                Id = DbHelper.Str(r["ID"]) ?? "",
                MilkTeaProductId = DbHelper.Str(r["MONID"]) ?? "",
                ProductId = DbHelper.Str(r["DMATHANGID"]) ?? "",
                SizeName = DbHelper.Str(r["TENSIZE"]) ?? "",
                SortOrder = DbHelper.Int(r["THUTU"]),
                IsDefault = DbHelper.Int(r["MACDINH"]) != 0
            };
        }

        private static MilkTeaOptionGroupKind NormalizeGroupKind(int raw)
        {
            return raw == (int)MilkTeaOptionGroupKind.Ice
                ? MilkTeaOptionGroupKind.Ice
                : MilkTeaOptionGroupKind.Sugar;
        }

        private static string NormalizeName(string name)
        {
            return (name ?? "").Trim();
        }
    }
}
