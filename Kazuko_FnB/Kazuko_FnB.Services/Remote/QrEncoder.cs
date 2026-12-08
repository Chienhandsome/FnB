using System;
using System.Collections.Generic;
using System.Text;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Bộ sinh mã QR thuần C# theo chuẩn ISO/IEC 18004 (không phụ thuộc UI/System.Drawing):
    /// chế độ Byte (UTF-8), mức sửa lỗi M, tự chọn phiên bản nhỏ nhất từ 1 đến 10,
    /// Reed-Solomon GF(256) đa thức 0x11D, đủ 8 mask chọn theo điểm phạt chuẩn,
    /// thông tin định dạng BCH(15,5) và thông tin phiên bản BCH(18,6) cho v >= 7.
    /// </summary>
    public static partial class QrEncoder
    {
        public static bool[,] Encode(string text)
        {
            if (text == null)
                throw new ArgumentNullException("text");
            byte[] payload = Encoding.UTF8.GetBytes(text);
            return EncodeBytes(payload);
        }

        public static bool[,] EncodeBytes(byte[] payload)
        {
            if (payload == null)
                throw new ArgumentNullException("payload");

            VersionSpecM spec = SelectVersion(payload.Length);
            byte[] dataCodewords = BuildDataCodewords(payload, spec);
            byte[] allCodewords = BuildInterleavedCodewords(dataCodewords, spec);

            int size = 17 + 4 * spec.Version;
            var modules = new bool[size, size];
            var isFunction = new bool[size, size];

            PlaceFunctionPatterns(modules, isFunction, spec.Version);
            PlaceDataBits(modules, isFunction, allCodewords);

            int bestMask = 0;
            int bestPenalty = int.MaxValue;
            bool[,] bestMatrix = null;

            for (int mask = 0; mask < 8; mask++)
            {
                var candidate = (bool[,])modules.Clone();
                ApplyMask(candidate, isFunction, mask);
                WriteFormatInfo(candidate, mask);
                int penalty = ComputePenalty(candidate);
                if (penalty < bestPenalty)
                {
                    bestPenalty = penalty;
                    bestMask = mask;
                    bestMatrix = candidate;
                }
            }

            if (bestMatrix == null)
            {
                ApplyMask(modules, isFunction, bestMask);
                WriteFormatInfo(modules, bestMask);
                return modules;
            }
            return bestMatrix;
        }

        private static VersionSpecM SelectVersion(int byteLength)
        {
            for (int i = 0; i < SpecsM.Length; i++)
            {
                if (byteLength <= SpecsM[i].ByteCapacity)
                    return SpecsM[i];
            }
            throw new ArgumentException("Dữ liệu QR vượt quá dung lượng tối đa phiên bản 10 mức M (213 byte).");
        }

        // ------------------------------------------------------------------ Mã hóa dữ liệu & Reed-Solomon

        private static byte[] BuildDataCodewords(byte[] payload, VersionSpecM spec)
        {
            int capacityBits = spec.TotalDataCodewords * 8;
            var bits = new List<bool>(capacityBits);

            // Chỉ thị chế độ Byte = 0100 (4 bit).
            AppendBits(bits, 0x4, 4);
            // Độ dài chuỗi byte: 8 bit cho v1–9, 16 bit cho v10.
            AppendBits(bits, payload.Length, spec.Version <= 9 ? 8 : 16);
            for (int i = 0; i < payload.Length; i++)
                AppendBits(bits, payload[i], 8);

            // Bit kết thúc (tối đa 4 bit 0).
            int term = Math.Min(4, capacityBits - bits.Count);
            AppendBits(bits, 0, term);

            // Đệm bit 0 cho tròn byte.
            while (bits.Count % 8 != 0)
                bits.Add(false);

            var codewords = new byte[spec.TotalDataCodewords];
            int count = bits.Count / 8;
            for (int i = 0; i < count; i++)
            {
                int b = 0;
                for (int k = 0; k < 8; k++)
                    b = (b << 1) | (bits[i * 8 + k] ? 1 : 0);
                codewords[i] = (byte)b;
            }

            // Đệm luân phiên 0xEC, 0x11 tới đủ số codeword dữ liệu.
            for (int i = count; i < codewords.Length; i++)
                codewords[i] = ((i - count) % 2 == 0) ? (byte)0xEC : (byte)0x11;

            return codewords;
        }

        private static void AppendBits(List<bool> bits, int value, int length)
        {
            for (int i = length - 1; i >= 0; i--)
                bits.Add(((value >> i) & 1) != 0);
        }

        private static byte[] BuildInterleavedCodewords(byte[] data, VersionSpecM spec)
        {
            int totalBlocks = spec.Group1Blocks + spec.Group2Blocks;
            var dataBlocks = new byte[totalBlocks][];
            var ecBlocks = new byte[totalBlocks][];
            byte[] generator = ComputeRsGenerator(spec.EcCodewordsPerBlock);

            int offset = 0;
            for (int b = 0; b < totalBlocks; b++)
            {
                int len = b < spec.Group1Blocks ? spec.Group1DataCodewords : spec.Group2DataCodewords;
                var block = new byte[len];
                Buffer.BlockCopy(data, offset, block, 0, len);
                offset += len;
                dataBlocks[b] = block;
                ecBlocks[b] = ComputeRsRemainder(block, generator);
            }

            int maxDataLen = spec.Group2Blocks > 0 ? spec.Group2DataCodewords : spec.Group1DataCodewords;
            var result = new byte[spec.TotalDataCodewords + totalBlocks * spec.EcCodewordsPerBlock];
            int pos = 0;

            for (int i = 0; i < maxDataLen; i++)
            {
                for (int b = 0; b < totalBlocks; b++)
                {
                    if (i < dataBlocks[b].Length)
                        result[pos++] = dataBlocks[b][i];
                }
            }
            for (int i = 0; i < spec.EcCodewordsPerBlock; i++)
            {
                for (int b = 0; b < totalBlocks; b++)
                    result[pos++] = ecBlocks[b][i];
            }
            return result;
        }

        private static byte[] ComputeRsGenerator(int degree)
        {
            var poly = new byte[degree];
            poly[degree - 1] = 1;
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++)
                {
                    poly[j] = (byte)GfMultiply(poly[j], root);
                    if (j + 1 < degree)
                        poly[j] ^= poly[j + 1];
                }
                root = GfMultiply(root, 0x02);
            }
            return poly;
        }

        private static byte[] ComputeRsRemainder(byte[] data, byte[] generator)
        {
            int degree = generator.Length;
            var rem = new byte[degree];
            for (int i = 0; i < data.Length; i++)
            {
                int factor = data[i] ^ rem[0];
                Array.Copy(rem, 1, rem, 0, degree - 1);
                rem[degree - 1] = 0;
                for (int j = 0; j < degree; j++)
                    rem[j] ^= (byte)GfMultiply(generator[j], factor);
            }
            return rem;
        }

        // Phép nhân trong trường GF(256) theo đa thức nguyên thủy 0x11D (x^8 + x^4 + x^3 + x^2 + 1).
        private static int GfMultiply(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--)
            {
                z = (z << 1) ^ ((z >> 7) * 0x11D);
                z ^= ((y >> i) & 1) * x;
            }
            return z;
        }

        // ------------------------------------------------------------------ Dựng ma trận & mẫu chức năng

        private static void PlaceFunctionPatterns(bool[,] modules, bool[,] isFunction, int version)
        {
            int n = modules.GetLength(0);

            // Ba mẫu định vị 7x7 + viền trắng 1 ô.
            PlaceFinder(modules, isFunction, 0, 0);
            PlaceFinder(modules, isFunction, 0, n - 7);
            PlaceFinder(modules, isFunction, n - 7, 0);

            // Đường định thời (timing patterns) ở hàng 6 và cột 6.
            for (int i = 8; i < n - 8; i++)
            {
                bool dark = (i % 2) == 0;
                SetFunction(modules, isFunction, 6, i, dark);
                SetFunction(modules, isFunction, i, 6, dark);
            }

            // Các mẫu căn chỉnh 5x5 (từ phiên bản 2).
            int[] centers = AlignmentCenters[version - 1];
            for (int i = 0; i < centers.Length; i++)
            {
                for (int j = 0; j < centers.Length; j++)
                {
                    bool skip = (i == 0 && j == 0)
                        || (i == 0 && j == centers.Length - 1)
                        || (i == centers.Length - 1 && j == 0);
                    if (!skip)
                        PlaceAlignment(modules, isFunction, centers[i], centers[j]);
                }
            }

            // Ô đen cố định (4v + 9, 8) = (n - 8, 8).
            SetFunction(modules, isFunction, n - 8, 8, true);

            // Dành chỗ thông tin định dạng (sẽ ghi đè đúng bit sau khi áp mask).
            ReserveFormatInfo(modules, isFunction);

            // Thông tin phiên bản cho v >= 7.
            if (version >= 7)
                WriteVersionInfo(modules, isFunction, version);
        }

        private static void PlaceFinder(bool[,] modules, bool[,] isFunction, int topRow, int leftCol)
        {
            int n = modules.GetLength(0);
            for (int dr = -1; dr <= 7; dr++)
            {
                int r = topRow + dr;
                if (r < 0 || r >= n) continue;
                for (int dc = -1; dc <= 7; dc++)
                {
                    int c = leftCol + dc;
                    if (c < 0 || c >= n) continue;
                    bool inBox = dr >= 0 && dr <= 6 && dc >= 0 && dc <= 6;
                    bool dark = inBox && (
                        dr == 0 || dr == 6 || dc == 0 || dc == 6 ||
                        (dr >= 2 && dr <= 4 && dc >= 2 && dc <= 4));
                    SetFunction(modules, isFunction, r, c, dark);
                }
            }
        }

        private static void PlaceAlignment(bool[,] modules, bool[,] isFunction, int centerRow, int centerCol)
        {
            for (int dr = -2; dr <= 2; dr++)
            {
                for (int dc = -2; dc <= 2; dc++)
                {
                    int dist = Math.Max(Math.Abs(dr), Math.Abs(dc));
                    SetFunction(modules, isFunction, centerRow + dr, centerCol + dc, dist != 1);
                }
            }
        }

        private static void ReserveFormatInfo(bool[,] modules, bool[,] isFunction)
        {
            int n = modules.GetLength(0);
            for (int i = 0; i <= 8; i++)
            {
                if (i != 6)
                {
                    SetFunction(modules, isFunction, 8, i, false);
                    SetFunction(modules, isFunction, i, 8, false);
                }
            }
            for (int i = 0; i < 8; i++)
                SetFunction(modules, isFunction, 8, n - 1 - i, false);
            for (int i = 0; i < 7; i++)
                SetFunction(modules, isFunction, n - 1 - i, 8, false);
        }

        private static void WriteFormatInfo(bool[,] modules, int mask)
        {
            int n = modules.GetLength(0);
            int data = (EcLevelFormatBitsM << 3) | (mask & 0x7);
            int rem = data;
            for (int i = 0; i < 10; i++)
                rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
            int bits = ((data << 10) | rem) ^ 0x5412;

            // Bản sao quanh góc trên trái (bit 14 -> bit 0 theo ISO/IEC 18004 Hình 25).
            for (int i = 0; i <= 5; i++)
                modules[8, i] = ((bits >> (14 - i)) & 1) != 0;
            modules[8, 7] = ((bits >> 8) & 1) != 0;
            modules[8, 8] = ((bits >> 7) & 1) != 0;
            modules[7, 8] = ((bits >> 6) & 1) != 0;
            for (int i = 0; i <= 5; i++)
                modules[5 - i, 8] = ((bits >> (5 - i)) & 1) != 0;

            // Bản sao tách đôi: cột 8 góc dưới trái (bit 14..8) và hàng 8 góc trên phải (bit 7..0).
            for (int i = 0; i < 7; i++)
                modules[n - 1 - i, 8] = ((bits >> (14 - i)) & 1) != 0;
            for (int i = 0; i < 8; i++)
                modules[8, n - 8 + i] = ((bits >> (7 - i)) & 1) != 0;
        }

        private static void WriteVersionInfo(bool[,] modules, bool[,] isFunction, int version)
        {
            int n = modules.GetLength(0);
            int rem = version;
            for (int i = 0; i < 12; i++)
                rem = (rem << 1) ^ (((rem >> 11) & 1) * 0x1F25);
            int bits = (version << 12) | rem;

            for (int i = 0; i < 18; i++)
            {
                bool dark = ((bits >> i) & 1) != 0;
                int a = n - 11 + (i % 3);
                int b = i / 3;
                SetFunction(modules, isFunction, b, a, dark);
                SetFunction(modules, isFunction, a, b, dark);
            }
        }

        private static void SetFunction(bool[,] modules, bool[,] isFunction, int r, int c, bool dark)
        {
            modules[r, c] = dark;
            isFunction[r, c] = true;
        }

        private static void PlaceDataBits(bool[,] modules, bool[,] isFunction, byte[] codewords)
        {
            int n = modules.GetLength(0);
            int bitIndex = 0;
            int totalBits = codewords.Length * 8;
            bool upward = true;

            for (int rightCol = n - 1; rightCol >= 1; rightCol -= 2)
            {
                if (rightCol == 6)
                    rightCol = 5;

                for (int step = 0; step < n; step++)
                {
                    int r = upward ? (n - 1 - step) : step;
                    for (int dc = 0; dc < 2; dc++)
                    {
                        int c = rightCol - dc;
                        if (isFunction[r, c])
                            continue;
                        bool dark = false;
                        if (bitIndex < totalBits)
                        {
                            dark = ((codewords[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                            bitIndex++;
                        }
                        modules[r, c] = dark;
                    }
                }
                upward = !upward;
            }
        }

        // ------------------------------------------------------------------ Mask & điểm phạt chuẩn

        private static void ApplyMask(bool[,] modules, bool[,] isFunction, int mask)
        {
            int n = modules.GetLength(0);
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (!isFunction[r, c] && IsMasked(mask, r, c))
                        modules[r, c] = !modules[r, c];
                }
            }
        }

        private static bool IsMasked(int mask, int r, int c)
        {
            switch (mask)
            {
                case 0: return ((r + c) % 2) == 0;
                case 1: return (r % 2) == 0;
                case 2: return (c % 3) == 0;
                case 3: return ((r + c) % 3) == 0;
                case 4: return (((r / 2) + (c / 3)) % 2) == 0;
                case 5: return (((r * c) % 2) + ((r * c) % 3)) == 0;
                case 6: return ((((r * c) % 2) + ((r * c) % 3)) % 2) == 0;
                case 7: return ((((r + c) % 2) + ((r * c) % 3)) % 2) == 0;
                default: return false;
            }
        }
    }
}
