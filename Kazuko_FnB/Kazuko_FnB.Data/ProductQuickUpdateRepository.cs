using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc dữ liệu nền và ghi cập nhật nhanh mặt hàng bằng UPDATE động chỉ liệt kê các cột thay đổi từ
    /// danh sách trắng cố định trong một transaction (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §2).
    /// </summary>
    public sealed class ProductQuickUpdateRepository
    {
        private const int ActiveStatus = 30;

        /// <summary>Danh sách trắng cố định tên cột DMATHANG được phép UPDATE.</summary>
        private static readonly Dictionary<ProductQuickUpdateField, string> ColumnWhitelist =
            new Dictionary<ProductQuickUpdateField, string>
            {
                { ProductQuickUpdateField.Group, "DNHOMMATHANGID" },
                { ProductQuickUpdateField.Type, "DLOAIMATHANGID" },
                { ProductQuickUpdateField.Unit, "DDONVITINHID" },
                { ProductQuickUpdateField.SellPrice, "GIABAN" },
                { ProductQuickUpdateField.BuyPrice, "GIANHAP" },
                { ProductQuickUpdateField.BigUnit, "DDONVITINHCHANID" },
                { ProductQuickUpdateField.QuyDoi, "QUYDOI" },
                { ProductQuickUpdateField.BigSellPrice, "GIABANCHAN" },
                { ProductQuickUpdateField.TempLocked, "TAMKHOA" },
                { ProductQuickUpdateField.PriceByTime, "GIATHEOTHOIGIA" },
                { ProductQuickUpdateField.Note, "NOTE" },
                { ProductQuickUpdateField.MinStock, "TONTOITHIEU" },
                { ProductQuickUpdateField.MaxStock, "TONTOIDA" },
                { ProductQuickUpdateField.Commission, "HOAHONG" },
                { ProductQuickUpdateField.CostPrice, "GIAVON" }
            };

        private readonly string _databasePath;

        public ProductQuickUpdateRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public static bool TryGetDbColumn(ProductQuickUpdateField field, out string dbColumn)
        {
            return ColumnWhitelist.TryGetValue(field, out dbColumn);
        }

        public ProductQuickUpdateContext LoadContext()
        {
            var prodRepo = new ProductRepository(_databasePath);
            var formRepo = new FormRepository(_databasePath);
            var ctx = new ProductQuickUpdateContext
            {
                ActiveProducts = prodRepo.LoadProducts(),
                ActiveTypes = prodRepo.LoadTypes(),
                ActiveGroups = formRepo.LoadAll("DNHOMMATHANG"),
                ActiveUnits = formRepo.LoadAll("DDONVITINH")
            };

            DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT D.DMATHANGID, D.DVATTUID, D.SOLUONG, M.DLOAIMATHANGID, M.STATUS " +
                    "FROM DDINHLUONG D LEFT JOIN DMATHANG M ON M.ID = D.DVATTUID");
                foreach (DataRow r in dt.Rows)
                {
                    string pid = DbHelper.Str(r["DMATHANGID"]) ?? "";
                    if (pid.Length == 0)
                        continue;
                    List<RecipeValidationLine> list;
                    if (!ctx.RecipesByProductId.TryGetValue(pid, out list))
                    {
                        list = new List<RecipeValidationLine>();
                        ctx.RecipesByProductId[pid] = list;
                    }
                    bool missing = r["STATUS"] == null || r["STATUS"] is DBNull || DbHelper.Int(r["STATUS"]) != ActiveStatus;
                    list.Add(new RecipeValidationLine
                    {
                        MaterialId = DbHelper.Str(r["DVATTUID"]) ?? "",
                        MaterialTypeId = missing ? null : (DbHelper.Str(r["DLOAIMATHANGID"]) ?? ""),
                        Quantity = DbHelper.Dec(r["SOLUONG"]),
                        MaterialMissing = missing
                    });
                }
                return 0;
            });

            return ctx;
        }

        /// <summary>
        /// Ghi toàn bộ các dòng cập nhật trong MỘT transaction:
        /// 1) UPDATE xong toàn bộ mọi dòng (chỉ các cột thay đổi từ danh sách trắng cùng USERMODIFIEDID, TIMEMODIFIED);
        /// 2) Tính lại giá của chính các mặt hàng đổi sang loại định lượng (1/4/5) đang có định lượng;
        /// 3) Tính lại giá các mặt hàng cha chứa mặt hàng vừa đổi giá/quy đổi/ĐVT chẵn/loại;
        /// 4) Gọi callback ghi lưu vết trong cùng transaction.
        /// Thứ tự 1 -> 2 -> 3 bảo đảm kết quả không phụ thuộc thứ tự dòng trong tệp Excel.
        /// </summary>
        public int SaveBatch(
            IList<ProductQuickUpdateCommand> commands,
            string actorId,
            bool autoUpdateBuyPrice,
            bool autoUpdateCostPrice,
            Action<FbConnection, FbTransaction> afterUpdatesInTx,
            int faultAfterRowIndexForTest = -1)
        {
            if (commands == null || commands.Count == 0)
                return 0;

            int updated = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DateTime now = DbHelper.Now();
                var executed = new List<ProductQuickUpdateCommand>(commands.Count);

                // Bước 1: UPDATE xong hết mọi dòng trước khi tính lại giá định lượng.
                for (int i = 0; i < commands.Count; i++)
                {
                    ProductQuickUpdateCommand cmd = commands[i];
                    if (cmd == null || string.IsNullOrEmpty(cmd.ProductId) || cmd.Changes == null || cmd.Changes.Count == 0)
                        continue;

                    var sql = new StringBuilder("UPDATE DMATHANG SET ");
                    var args = new List<object>();
                    int paramIdx = 0;

                    foreach (KeyValuePair<ProductQuickUpdateField, object> kv in cmd.Changes)
                    {
                        string colName;
                        if (!ColumnWhitelist.TryGetValue(kv.Key, out colName))
                            throw new InvalidOperationException("Trường '" + kv.Key + "' không nằm trong danh sách cột được phép cập nhật.");
                        if (paramIdx > 0)
                            sql.Append(", ");
                        string pName = "@P" + paramIdx;
                        sql.Append(colName).Append(" = ").Append(pName);
                        args.Add(pName);
                        args.Add(kv.Value ?? DBNull.Value);
                        paramIdx++;
                    }

                    if (paramIdx == 0)
                        continue;

                    sql.Append(", USERMODIFIEDID = @UM, TIMEMODIFIED = @TM WHERE ID = @ID AND STATUS = @ST");
                    args.Add("@UM"); args.Add(actorId ?? "");
                    args.Add("@TM"); args.Add(now);
                    args.Add("@ID"); args.Add(cmd.ProductId);
                    args.Add("@ST"); args.Add(ActiveStatus);

                    int affected = DbHelper.Exec(conn, tx, sql.ToString(), args.ToArray());
                    if (affected == 0)
                        throw new InvalidOperationException("Mặt hàng '" + (cmd.ProductName ?? cmd.ProductId) + "' không còn tồn tại trong hệ thống.");

                    executed.Add(cmd);
                    updated++;

                    if (faultAfterRowIndexForTest >= 0 && i == faultAfterRowIndexForTest)
                        throw new InvalidOperationException("Giả lập lỗi ghi cập nhật nhanh giữa chừng.");
                }

                // Bước 2: Tính lại giá cho chính các mặt hàng đổi sang loại 1/4/5 có định lượng (theo cấu hình).
                for (int i = 0; i < executed.Count; i++)
                {
                    if (executed[i].RecalcSelfFromRecipe)
                    {
                        ProductRepository.RecalcSelfFromRecipeIn(
                            conn, tx, executed[i].ProductId, autoUpdateBuyPrice, autoUpdateCostPrice);
                    }
                }

                // Bước 3: Tính lại mặt hàng cha cho các dòng đổi Giá nhập, Giá vốn, Quy đổi, ĐVT chẵn hoặc Loại mặt hàng.
                for (int i = 0; i < executed.Count; i++)
                {
                    if (executed[i].RecalcParents)
                    {
                        ProductRepository.RecalcParentsForMaterialIn(
                            conn, tx, executed[i].ProductId, autoUpdateBuyPrice, autoUpdateCostPrice);
                    }
                }

                if (updated > 0 && afterUpdatesInTx != null)
                    afterUpdatesInTx(conn, tx);
            });
            return updated;
        }
    }
}
