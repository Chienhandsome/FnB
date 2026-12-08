using System.Collections.Generic;
using System.Data;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>Chỉ ĐỌC DATA.FDB: mặt hàng bán đang dùng để chọn khi nhập đơn AppFood và ánh xạ (không ghi gì vào DATA.FDB).</summary>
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
                    "COALESCE(G.DLOAIDOID, '1') AS DRINKTYPE " +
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
                        GroupId = DbHelper.Str(r["DNHOMMATHANGID"]) ?? ""
                    });
                }
                return list;
            });
        }
    }
}
