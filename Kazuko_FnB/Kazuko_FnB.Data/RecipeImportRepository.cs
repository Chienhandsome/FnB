using System;
using System.Collections.Generic;
using System.Data;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Data
{
    /// <summary>
    /// Đọc danh mục mặt hàng đang hoạt động và ghi toàn bộ định lượng import từ Excel trong MỘT transaction duy nhất
    /// (docs/specs/cap-nhat-nhanh-va-dinh-luong.md §1). Tái sử dụng đúng công thức ghi DDINHLUONG và tính giá nhập/giá vốn
    /// của <see cref="ProductRepository.ReplaceRecipeAndRecalcPricesIn"/>.
    /// </summary>
    public sealed class RecipeImportRepository
    {
        private const int ActiveStatus = 30;
        private readonly string _databasePath;

        public RecipeImportRepository(string databasePath)
        {
            if (string.IsNullOrEmpty(databasePath))
                throw new ArgumentException("Chưa có đường dẫn cơ sở dữ liệu.", "databasePath");
            _databasePath = databasePath;
        }

        public List<RecipeImportProductInfo> LoadActiveProducts()
        {
            return DbHelper.Read(_databasePath, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT M.ID, M.CODE, M.NAME, M.DLOAIMATHANGID, U.NAME AS UNITNAME " +
                    "FROM DMATHANG M " +
                    "LEFT JOIN DDONVITINH U ON U.ID = M.DDONVITINHID " +
                    "WHERE M.STATUS = @S",
                    "@S", ActiveStatus);

                var list = new List<RecipeImportProductInfo>(dt.Rows.Count);
                foreach (DataRow r in dt.Rows)
                {
                    list.Add(new RecipeImportProductInfo
                    {
                        Id = DbHelper.Str(r["ID"]) ?? "",
                        Code = (DbHelper.Str(r["CODE"]) ?? "").Trim(),
                        Name = (DbHelper.Str(r["NAME"]) ?? "").Trim(),
                        TypeId = (DbHelper.Str(r["DLOAIMATHANGID"]) ?? "").Trim(),
                        UnitName = (DbHelper.Str(r["UNITNAME"]) ?? "").Trim()
                    });
                }
                return list;
            });
        }

        /// <summary>
        /// Ghi tất cả mặt hàng trong một giao dịch: đổi DLOAIMATHANGID sang '1', xóa định lượng cũ,
        /// chèn các dòng mới, và tính lại giá nhập/giá vốn của mặt hàng đó cùng các mặt hàng cha chứa nó.
        /// Nếu có lỗi bất kỳ (hoặc <paramref name="faultAfterProductIndexForTest"/> khớp chỉ số), toàn bộ giao dịch được rollback.
        /// </summary>
        public RecipeImportSaveResult SaveGroups(
            IList<RecipeImportProductGroup> groups,
            string actorId,
            int faultAfterProductIndexForTest = -1)
        {
            return SaveGroups(groups, actorId, faultAfterProductIndexForTest, null);
        }

        /// <summary>
        /// Ghi tất cả mặt hàng định lượng và gọi callback ghi lưu vết trong CÙNG một giao dịch.
        /// </summary>
        public RecipeImportSaveResult SaveGroups(
            IList<RecipeImportProductGroup> groups,
            string actorId,
            int faultAfterProductIndexForTest,
            Action<FbConnection, FbTransaction> afterSaveInTx)
        {
            if (groups == null || groups.Count == 0)
                return RecipeImportSaveResult.Fail("Không có dữ liệu định lượng để lưu.");

            int updatedProducts = 0;
            int insertedLines = 0;
            DbHelper.InTransaction(_databasePath, (conn, tx) =>
            {
                DateTime now = DbHelper.Now();
                for (int i = 0; i < groups.Count; i++)
                {
                    RecipeImportProductGroup grp = groups[i];
                    if (grp == null || string.IsNullOrEmpty(grp.ProductId) || grp.Lines == null || grp.Lines.Count == 0)
                        continue;

                    int affected = DbHelper.Exec(conn, tx,
                        "UPDATE DMATHANG SET DLOAIMATHANGID = @TYPE, USERMODIFIEDID = @U, TIMEMODIFIED = @T " +
                        "WHERE ID = @I AND STATUS = @S",
                        "@TYPE", ProductTypeIds.Brew,
                        "@U", actorId ?? "",
                        "@T", now,
                        "@I", grp.ProductId,
                        "@S", ActiveStatus);
                    if (affected == 0)
                        throw new InvalidOperationException("Mặt hàng '" + (grp.ProductName ?? grp.ProductId) + "' không còn tồn tại trong hệ thống.");

                    var recipeLines = new List<RecipeLine>(grp.Lines.Count);
                    for (int k = 0; k < grp.Lines.Count; k++)
                    {
                        RecipeImportPreviewLine line = grp.Lines[k];
                        recipeLines.Add(new RecipeLine
                        {
                            MaterialId = line.MaterialId,
                            Quantity = line.Quantity
                        });
                    }

                    ProductRepository.ReplaceRecipeAndRecalcPricesIn(
                        conn, tx, grp.ProductId, ProductTypeIds.Brew, recipeLines, actorId, true, true);

                    updatedProducts++;
                    insertedLines += recipeLines.Count;

                    if (faultAfterProductIndexForTest >= 0 && i == faultAfterProductIndexForTest)
                        throw new InvalidOperationException("Giả lập lỗi ghi định lượng giữa chừng.");
                }

                if (updatedProducts > 0 && afterSaveInTx != null)
                    afterSaveInTx(conn, tx);
            });

            return new RecipeImportSaveResult
            {
                Ok = true,
                UpdatedProductCount = updatedProducts,
                InsertedLineCount = insertedLines
            };
        }
    }
}
