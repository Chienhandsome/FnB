using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.LicenseTool
{
    /// <summary>
    /// Tool cấp mã đăng ký, chỉ dùng nội bộ. File khóa: [muối 16][IV 16][AES-CBC khóa riêng][HMAC-SHA256 32].
    /// </summary>
    internal static class Program
    {
        private const int Iterations = 200000;

        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.Unicode;
            try
            {
                if (args.Length == 2 && args[0] == "tao-khoa")
                    return CreateKey(args[1]);
                if (args.Length == 2 && args[0] == "cap-ma")
                    return Issue(args[1]);
                Console.WriteLine("Cách dùng:\n  tao-khoa <đường dẫn file khóa, ngoài repo>\n  cap-ma <đường dẫn file khóa>");
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Lỗi: " + ex.Message);
                return 2;
            }
        }

        private static int CreateKey(string path)
        {
            if (File.Exists(path))
                throw new InvalidOperationException("File khóa đã có, không ghi đè.");
            for (var dir = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(path))); dir != null; dir = dir.Parent)
            {
                if (Directory.Exists(Path.Combine(dir.FullName, ".git")) || File.Exists(Path.Combine(dir.FullName, ".git")))
                    throw new InvalidOperationException("Không được để khóa riêng trong thư mục repo git.");
            }
            string password = ReadPassword("Mật khẩu mới (ít nhất 10 ký tự): ");
            if (password.Length < 10 || password != ReadPassword("Nhập lại: "))
                throw new InvalidOperationException("Mật khẩu quá ngắn hoặc hai lần không khớp.");

            var options = new CngKeyCreationParameters { ExportPolicy = CngExportPolicies.AllowPlaintextExport };
            using (CngKey key = CngKey.Create(CngAlgorithm.ECDsaP256, null, options))
            {
                File.WriteAllBytes(path, Protect(key.Export(CngKeyBlobFormat.EccPrivateBlob), password));
                Console.WriteLine("Đã ghi khóa riêng: " + Path.GetFullPath(path) + "  (sao lưu ít nhất 2 nơi)");
                Console.WriteLine("Dán khóa công khai sau vào Kazuko_FnB.Services/Licensing/LicenseKeys.cs:");
                Console.WriteLine(Convert.ToBase64String(key.Export(CngKeyBlobFormat.EccPublicBlob)));
            }
            return 0;
        }

        private static int Issue(string path)
        {
            byte[] blob = Unprotect(File.ReadAllBytes(path), ReadPassword("Mật khẩu: "));
            using (CngKey key = CngKey.Import(blob, CngKeyBlobFormat.EccPrivateBlob))
            {
                var info = new LicenseInfo
                {
                    MachineCode = Ask("Mã máy: "),
                    Name = Ask("Họ tên: "),
                    Unit = Ask("Đơn vị: "),
                    IssueDate = DateTime.Today
                };
                string months = Ask("Số tháng bảo hành [12]: ");
                info.WarrantyEnd = DateTime.Today.AddMonths(months.Length == 0 ? 12 : int.Parse(months, CultureInfo.InvariantCulture));
                string note = Ask("Ghi chú: ");
                if (info.MachineCode.Length == 0 || info.Name.Length == 0)
                    throw new InvalidOperationException("Thiếu mã máy hoặc họ tên.");

                string code = LicenseCodec.Create(info, key);
                string folder = Path.GetDirectoryName(Path.GetFullPath(path));
                string file = Path.Combine(folder, info.MachineCode + ".key");
                if (info.MachineCode.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    throw new InvalidOperationException("Mã máy không đúng dạng.");
                // Ghi sổ trước khi đưa mã ra.
                File.AppendAllText(Path.Combine(folder, "so-cap-ma.csv"), string.Join(",", new[]
                {
                    info.IssueDate.ToString("yyyy-MM-dd"), info.MachineCode, info.Name, info.Unit,
                    info.WarrantyEnd.ToString("yyyy-MM-dd"), note
                }.Select(v => "\"" + v.Replace("\"", "\"\"") + "\"")) + "\r\n", new UTF8Encoding(true));
                File.WriteAllText(file, code, new UTF8Encoding(false));
                Console.WriteLine("\n" + code + "\n\nĐã lưu: " + file);
            }
            return 0;
        }

        private static string Ask(string prompt)
        {
            Console.Write(prompt);
            return (Console.ReadLine() ?? "").Trim();
        }

        private static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            var text = new StringBuilder();
            while (true)
            {
                ConsoleKeyInfo k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Enter)
                    break;
                if (k.Key == ConsoleKey.Backspace)
                {
                    if (text.Length > 0)
                        text.Length--;
                }
                else if (k.KeyChar != '\0')
                    text.Append(k.KeyChar);
            }
            Console.WriteLine();
            return text.ToString();
        }

        private static void Derive(string password, byte[] salt, out byte[] aesKey, out byte[] macKey)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                aesKey = kdf.GetBytes(32);
                macKey = kdf.GetBytes(32);
            }
        }

        private static byte[] Protect(byte[] plain, string password)
        {
            var salt = new byte[16];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(salt);
            byte[] aesKey, macKey;
            Derive(password, salt, out aesKey, out macKey);
            using (Aes aes = Aes.Create())
            {
                aes.Key = aesKey;
                aes.GenerateIV();
                using (ICryptoTransform enc = aes.CreateEncryptor())
                using (var hmac = new HMACSHA256(macKey))
                {
                    byte[] body = salt.Concat(aes.IV).Concat(enc.TransformFinalBlock(plain, 0, plain.Length)).ToArray();
                    return body.Concat(hmac.ComputeHash(body)).ToArray();
                }
            }
        }

        private static byte[] Unprotect(byte[] file, string password)
        {
            if (file.Length < 16 + 16 + 16 + 32)
                throw new InvalidOperationException("File khóa hỏng.");
            byte[] body = file.Take(file.Length - 32).ToArray();
            byte[] aesKey, macKey;
            Derive(password, body.Take(16).ToArray(), out aesKey, out macKey);
            using (var hmac = new HMACSHA256(macKey))
            {
                if (!hmac.ComputeHash(body).SequenceEqual(file.Skip(file.Length - 32)))
                    throw new InvalidOperationException("Sai mật khẩu hoặc file khóa hỏng.");
            }
            using (Aes aes = Aes.Create())
            {
                aes.Key = aesKey;
                aes.IV = body.Skip(16).Take(16).ToArray();
                using (ICryptoTransform dec = aes.CreateDecryptor())
                    return dec.TransformFinalBlock(body, 32, body.Length - 32);
            }
        }
    }
}
