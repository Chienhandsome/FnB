using System;
using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Chỉ ĐỌC DATA.FDB: mặt hàng bán và thành phần combo để chọn khi nhập đơn AppFood, ánh xạ và in chế biến (không ghi gì vào DATA.FDB).</summary>
    public sealed class AppFoodProductReader
    {
        private readonly string _databasePath;

        public AppFoodProductReader(string databasePath)
        {
            _databasePath = databasePath;
        }

        /// <summary>Mặt hàng bán (STATUS = 30), bỏ nguyên liệu (loại '2') và mặt hàng hệ thống 'KM'; sắp theo tên.</summary>
        public List<AppFoodProduct> LoadProducts()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT M.ID, M.CODE, M.NAME, M.DNHOMMATHANGID, M.DDONVITINHID, U.NAME AS UNITNAME, COALESCE(M.GIABAN, 0) AS GIABAN, " +
                    "COALESCE(G.DLOAIDOID, '1') AS DRINKTYPE, COALESCE(NULLIF(M.DLOAIMATHANGID, ''), '0') AS PTYPE " +
                    "FROM DMATHANG M " +
                    "LEFT JOIN DNHOMMATHANG G ON G.ID = M.DNHOMMATHANGID " +
                    "LEFT JOIN DDONVITINH U ON U.ID = M.DDONVITINHID " +
                    "WHERE M.STATUS = 30 AND M.ID <> 'KM' AND COALESCE(M.DLOAIMATHANGID, '0') <> '2' " +
                    "ORDER BY M.NAME");
                var list = new List<AppFoodProduct>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new AppFoodProduct
                    {
                        Id = DbHelper.Str(r["ID"]),
                        Code = DbHelper.Str(r["CODE"]) ?? "",
                        Name = DbHelper.Str(r["NAME"]) ?? "",
                        Price = DbHelper.Dec(r["GIABAN"]),
                        UnitId = DbHelper.Str(r["DDONVITINHID"]) ?? "",
                        UnitName = DbHelper.Str(r["UNITNAME"]) ?? "",
                        DrinkTypeId = DbHelper.Str(r["DRINKTYPE"]) ?? "1",
                        GroupId = DbHelper.Str(r["DNHOMMATHANGID"]) ?? "",
                        ProductTypeId = DbHelper.Str(r["PTYPE"]) ?? "0"
                    });
                }
                return list;
            });
        }

        /// <summary>
        /// Đọc thành phần con từ DDINHLUONG cho mọi mặt hàng combo (DLOAIMATHANGID = '4' hoặc '5'),
        /// theo đúng cách bán tại quầy (ServiceOrderRepository.LoadRecipeIn).
        /// </summary>
        public Dictionary<string, List<AppFoodComboChild>> LoadComboChildrenMap()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT D.DMATHANGID AS PARENTID, D.DVATTUID AS CHILDID, COALESCE(D.SOLUONG, 0) AS SOLUONG, " +
                    "C.NAME AS CHILDNAME, C.DDONVITINHID, COALESCE(U.NAME, '') AS UNITNAME, " +
                    "COALESCE(C.DNHOMMATHANGID, '') AS GROUPID, COALESCE(NULLIF(G.DLOAIDOID, ''), '1') AS DRINKTYPE " +
                    "FROM DDINHLUONG D " +
                    "INNER JOIN DMATHANG P ON P.ID = D.DMATHANGID " +
                    "INNER JOIN DMATHANG C ON C.ID = D.DVATTUID " +
                    "LEFT JOIN DNHOMMATHANG G ON G.ID = C.DNHOMMATHANGID " +
                    "LEFT JOIN DDONVITINH U ON U.ID = C.DDONVITINHID " +
                    "WHERE D.STATUS = 30 AND COALESCE(D.SOLUONG, 0) > 0 " +
                    "AND COALESCE(P.DLOAIMATHANGID, '0') IN ('4', '5') " +
                    "AND COALESCE(C.DLOAIMATHANGID, '0') NOT IN ('4', '5', '7') " +
                    "ORDER BY D.DMATHANGID, D.TIMECREATED, D.ID");

                var map = new Dictionary<string, List<AppFoodComboChild>>(StringComparer.Ordinal);
                foreach (DataRow r in dt.Rows)
                {
                    string parentId = DbHelper.Str(r["PARENTID"]);
                    string childId = DbHelper.Str(r["CHILDID"]);
                    decimal qty = DbHelper.Dec(r["SOLUONG"]);
                    if (string.IsNullOrEmpty(parentId) || string.IsNullOrEmpty(childId) || qty <= 0m)
                        continue;

                    List<AppFoodComboChild> children;
                    if (!map.TryGetValue(parentId, out children))
                    {
                        children = new List<AppFoodComboChild>();
                        map[parentId] = children;
                    }
                    children.Add(new AppFoodComboChild
                    {
                        ProductId = childId,
                        ItemName = DbHelper.Str(r["CHILDNAME"]) ?? "",
                        UnitId = DbHelper.Str(r["DDONVITINHID"]) ?? "",
                        UnitName = DbHelper.Str(r["UNITNAME"]) ?? "",
                        GroupId = DbHelper.Str(r["GROUPID"]) ?? "",
                        DrinkTypeId = DbHelper.Str(r["DRINKTYPE"]) ?? "1",
                        Quantity = qty
                    });
                }
                return map;
            });
        }
    }
}
