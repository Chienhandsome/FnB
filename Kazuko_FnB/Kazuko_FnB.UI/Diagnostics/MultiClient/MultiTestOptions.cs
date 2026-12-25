#if DEBUG
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services.ServerMode;

namespace Kazuko_FnB.UI.Diagnostics.MultiClient
{
    internal enum MultiTestCase
    {
        C1,
        C2,
        C3,
        C4,
        C5,
        C6,
        C7,
        C8,
        C9
    }

    internal sealed class MultiTestOptions
    {
        public string DatabasePath { get; set; }
        public MultiTestCase TestCase { get; set; }
        public string OutputFile { get; set; }
        public int Workers { get; set; }
        public int Rounds { get; set; }

        public static bool TryParse(string[] args, out MultiTestOptions options, out string error)
        {
            options = null;
            error = null;
            if (args == null || args.Length < 4)
            {
                error = "Cú pháp: --multi-test <db> <C1|C2|C3|C4|C5|C6|C7|C8|C9> <file kết quả> [workers] [rounds]";
                return false;
            }

            string rawDb = args[1];
            string rawCase = (args[2] ?? "").Trim();
            string outFile = args[3];

            MultiTestCase parsedCase;
            if (!Enum.TryParse(rawCase, true, out parsedCase) || !Enum.IsDefined(typeof(MultiTestCase), parsedCase))
            {
                error = "Ca không hợp lệ: '" + rawCase + "'. Chỉ chấp nhận C1 đến C9.";
                return false;
            }

            if (!MultiTestSafety.ValidateOutputPath(outFile, out error))
                return false;

            int workers = 10;
            if (args.Length >= 5)
            {
                if (!int.TryParse(args[4], out workers) || workers < 1 || workers > 64)
                {
                    error = "Số tiến trình (workers) phải là số nguyên từ 1 đến 64.";
                    return false;
                }
            }

            int rounds = DefaultRounds(parsedCase);
            if (args.Length >= 6)
            {
                if (!int.TryParse(args[5], out rounds) || rounds < 1 || rounds > 5000)
                {
                    error = "Số vòng (rounds) phải là số nguyên từ 1 đến 5000.";
                    return false;
                }
            }

            string fullDb;
            string safetyErr;
            if (!MultiTestSafety.ValidateDatabasePath(rawDb, out fullDb, out safetyErr))
            {
                error = safetyErr;
                return false;
            }

            options = new MultiTestOptions
            {
                DatabasePath = fullDb,
                TestCase = parsedCase,
                OutputFile = Path.GetFullPath(outFile),
                Workers = workers,
                Rounds = rounds
            };
            return true;
        }

        public static int DefaultRounds(MultiTestCase testCase)
        {
            switch (testCase)
            {
                case MultiTestCase.C1: return 50;
                case MultiTestCase.C2: return 100;
                case MultiTestCase.C3: return 100;
                case MultiTestCase.C4: return 10;
                case MultiTestCase.C5: return 1;
                case MultiTestCase.C6: return 20;
                case MultiTestCase.C7: return 100;
                case MultiTestCase.C8: return 30;
                case MultiTestCase.C9: return 60; // giây
                default: return 10;
            }
        }
    }

    internal static class MultiTestSafety
    {
        /// <summary>Đặt địa chỉ máy chủ vào biến này thì tiến trình thử nối như máy con. Dịch vụ phải đang chạy ở chính máy này.</summary>
        private const string ServerAddressVariable = "KAZUKO_MT_SERVER";

        /// <summary>Nối CSDL thử như máy con; trả đường dẫn để dùng thay đường dẫn tệp.</summary>
        public static string JoinIfAsked(string localPath)
        {
            string address = Environment.GetEnvironmentVariable(ServerAddressVariable);
            if (string.IsNullOrEmpty(address))
                return localPath;
            ServedData served = ServerModeStore.Load();
            if (served == null)
                throw new InvalidOperationException("Máy này chưa bật máy chủ dữ liệu.");
            var link = new ServerLink(Environment.MachineName, address, served.Port, Path.GetFileName(localPath), served.Password, "multitest");
            KazukoConnection.Join(link);
            return link.DatabasePath;
        }

        public static bool ValidateDatabasePath(string rawDbPath, out string fullDbPath, out string error)
        {
            fullDbPath = null;
            error = null;

            if (string.IsNullOrWhiteSpace(rawDbPath))
            {
                error = "Thiếu đường dẫn cơ sở dữ liệu.";
                return false;
            }

            try
            {
                fullDbPath = Path.GetFullPath(rawDbPath);
            }
            catch (Exception ex)
            {
                error = "Đường dẫn cơ sở dữ liệu không hợp lệ: " + ex.Message;
                return false;
            }

            if (ContainsForbiddenPosTapSegment(fullDbPath))
            {
                error = "Từ chối chạy: đường dẫn CSDL nằm trong thư mục 'POS TAP' (" + fullDbPath + ").";
                return false;
            }

            string markerPath = fullDbPath + ".multitest";
            if (!File.Exists(markerPath))
            {
                error = "Từ chối chạy: thiếu tệp đánh dấu an toàn '" + markerPath + "'.";
                return false;
            }

            if (!File.Exists(fullDbPath))
            {
                error = "Không tìm thấy tệp cơ sở dữ liệu: '" + fullDbPath + "'.";
                return false;
            }

            return true;
        }

        /// <summary>Tệp kết quả bị ghi đè, nên chỉ nhận .txt ngoài POS TAP: truyền nhầm đường dẫn CSDL không được làm hỏng CSDL.</summary>
        public static bool ValidateOutputPath(string rawPath, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                error = "Thiếu đường dẫn tệp kết quả.";
                return false;
            }
            string full;
            try
            {
                full = Path.GetFullPath(rawPath);
            }
            catch (Exception ex)
            {
                error = "Đường dẫn tệp kết quả không hợp lệ: " + ex.Message;
                return false;
            }
            if (!string.Equals(Path.GetExtension(full), ".txt", StringComparison.OrdinalIgnoreCase) || ContainsForbiddenPosTapSegment(full))
            {
                error = "Từ chối chạy: tệp kết quả phải là .txt và nằm ngoài thư mục 'POS TAP' (" + full + ").";
                return false;
            }
            return true;
        }

        public static bool ContainsForbiddenPosTapSegment(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath))
                return false;
            string[] segments = fullPath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < segments.Length; i++)
            {
                if (string.Equals(segments[i].Trim(), "POS TAP", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public static string QuoteArg(string arg)
        {
            if (arg == null)
                return "\"\"";
            if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
                return arg;

            var sb = new StringBuilder();
            sb.Append('"');
            int backslashes = 0;
            for (int i = 0; i < arg.Length; i++)
            {
                char c = arg[i];
                if (c == '\\')
                {
                    backslashes++;
                }
                else if (c == '"')
                {
                    sb.Append('\\', backslashes * 2 + 1);
                    sb.Append('"');
                    backslashes = 0;
                }
                else
                {
                    if (backslashes > 0)
                    {
                        sb.Append('\\', backslashes);
                        backslashes = 0;
                    }
                    sb.Append(c);
                }
            }
            if (backslashes > 0)
                sb.Append('\\', backslashes * 2);
            sb.Append('"');
            return sb.ToString();
        }
    }

    internal static class MultiTestSessionFactory
    {
        public static UserSession Create(
            string databasePath,
            string userId,
            string userName,
            string storeId,
            string storeName,
            string warehouseId)
        {
            var store = new StoreRecord
            {
                Id = storeId ?? "",
                Name = storeName ?? "Cửa hàng thử",
                DefaultWarehouseId = warehouseId
            };
            return new UserSession
            {
                UserId = userId,
                UserName = userName,
                DisplayName = userName,
                IsAdmin = true,
                RoleText = "Quản trị viên",
                DatabasePath = databasePath,
                Stores = new List<StoreRecord> { store },
                CurrentStore = store,
                CurrentWarehouseId = warehouseId,
                Permissions = new FunctionPermissions(true)
            };
        }
    }

    internal static class MultiTestOpKinds
    {
        public const string OpenTable = "OpenTable";
        public const string PayBill = "PayBill";
        public const string VoucherIncome = "VoucherIncome";
        public const string VoucherExpense = "VoucherExpense";
        public const string PurchaseDoc = "PurchaseDoc";
        public const string StockExportDoc = "StockExportDoc";
        public const string SelectTable = "SelectTable";
        public const string KitchenSend = "KitchenSend";
        public const string MixedLoop = "MixedLoop";
    }

    internal sealed class WorkerJobSpec
    {
        public string RunId { get; set; }
        public string SlotTag { get; set; }
        public int WorkerIndex { get; set; }
        public int CoordinatorPid { get; set; }
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string StoreId { get; set; }
        public string StoreName { get; set; }
        public string WarehouseId { get; set; }
        public int StartRound { get; set; }
        public List<WorkerRoundTask> Rounds { get; set; }

        public WorkerJobSpec()
        {
            Rounds = new List<WorkerRoundTask>();
        }
    }

    internal sealed class WorkerRoundTask
    {
        public int RoundIndex { get; set; }
        public string OpKind { get; set; }
        public string Tag { get; set; }
        public string TableId { get; set; }
        public string PreviousTableId { get; set; }
        public int DelayMs { get; set; }
        /// <summary>Nhả bàn sau khi lập kế hoạch in, giả lập quyền giữ hết hạn lúc hộp gửi bếp còn mở.</summary>
        public bool LoseHoldBeforePrint { get; set; }
        public string BillId { get; set; }
        public string CustomerId { get; set; }
        public string VoucherId { get; set; }
        public decimal VoucherAmount { get; set; }
        public string PrepaidCardId { get; set; }
        public decimal PrepaidCardAmount { get; set; }
        public decimal PointsMoney { get; set; }
        public decimal CashTendered { get; set; }
        public string ReasonId { get; set; }
        public string ProductId { get; set; }
        public string ProductName { get; set; }
        public string UnitId { get; set; }
        public string UnitName { get; set; }
        public string WarehouseId { get; set; }
        public decimal Amount { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public DateTime DocDate { get; set; }
    }

    internal sealed class WorkerRoundResult
    {
        public int WorkerIndex { get; set; }
        public int RoundIndex { get; set; }
        public string OpKind { get; set; }
        public string Tag { get; set; }
        public string TargetId { get; set; }
        public bool Ok { get; set; }
        public string CreatedId { get; set; }
        public string CreatedNumber { get; set; }
        public decimal PrintedQuantity { get; set; }
        public double ElapsedMs { get; set; }
        public string ExceptionType { get; set; }
        public string ErrorMessage { get; set; }
    }
}
#endif
