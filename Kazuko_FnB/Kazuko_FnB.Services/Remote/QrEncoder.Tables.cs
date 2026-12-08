using System;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Bảng thông số chuẩn ISO/IEC 18004 cho mã QR phiên bản 1–10, mức sửa lỗi M (15%):
    /// - Tổng số codeword dữ liệu, số codeword sửa lỗi mỗi khối, số khối nhóm 1 &amp; nhóm 2.
    /// - Tọa độ tâm mẫu căn chỉnh (alignment pattern) của từng phiên bản.
    /// </summary>
    public static partial class QrEncoder
    {
        public const int MinVersion = 1;
        public const int MaxVersion = 10;

        // Mức sửa lỗi M trong thông tin định dạng (ISO/IEC 18004 Bảng 25: L=01, M=00, Q=11, H=10).
        private const int EcLevelFormatBitsM = 0;

        private struct VersionSpecM
        {
            public readonly int Version;
            public readonly int TotalDataCodewords;
            public readonly int EcCodewordsPerBlock;
            public readonly int Group1Blocks;
            public readonly int Group1DataCodewords;
            public readonly int Group2Blocks;
            public readonly int Group2DataCodewords;

            public VersionSpecM(
                int version,
                int totalDataCodewords,
                int ecCodewordsPerBlock,
                int group1Blocks,
                int group1DataCodewords,
                int group2Blocks,
                int group2DataCodewords)
            {
                Version = version;
                TotalDataCodewords = totalDataCodewords;
                EcCodewordsPerBlock = ecCodewordsPerBlock;
                Group1Blocks = group1Blocks;
                Group1DataCodewords = group1DataCodewords;
                Group2Blocks = group2Blocks;
                Group2DataCodewords = group2DataCodewords;
            }

            /// <summary>Số byte tối đa chế độ Byte (chỉ thị chế độ 4 bit + độ dài 8 bit cho v1–9, 16 bit cho v10).</summary>
            public int ByteCapacity
            {
                get
                {
                    int charCountBits = Version <= 9 ? 8 : 16;
                    return (TotalDataCodewords * 8 - 4 - charCountBits) / 8;
                }
            }
        }

        // ISO/IEC 18004 Bảng 9 — Phiên bản 1–10, Mức sửa lỗi M:
        // V1:  26 tổng = 16 data + 10 EC  (1 khối x 16)                          -> tối đa 14 byte
        // V2:  44 tổng = 28 data + 16 EC  (1 khối x 28)                          -> tối đa 26 byte
        // V3:  70 tổng = 44 data + 26 EC  (1 khối x 44)                          -> tối đa 42 byte
        // V4: 100 tổng = 64 data + 36 EC  (2 khối x 32, 18 EC/khối)              -> tối đa 62 byte
        // V5: 134 tổng = 86 data + 48 EC  (2 khối x 43, 24 EC/khối)              -> tối đa 84 byte
        // V6: 172 tổng = 108 data + 64 EC (4 khối x 27, 16 EC/khối)              -> tối đa 106 byte
        // V7: 196 tổng = 124 data + 72 EC (4 khối x 31, 18 EC/khối)              -> tối đa 122 byte
        // V8: 242 tổng = 154 data + 88 EC (2 khối x 38 + 2 khối x 39, 22 EC/khối)-> tối đa 152 byte
        // V9: 292 tổng = 182 data + 110 EC(3 khối x 36 + 2 khối x 37, 22 EC/khối)-> tối đa 180 byte
        // V10:346 tổng = 216 data + 130 EC(4 khối x 43 + 1 khối x 44, 26 EC/khối)-> tối đa 213 byte
        private static readonly VersionSpecM[] SpecsM =
        {
            new VersionSpecM(1,  16,  10, 1, 16, 0, 0),
            new VersionSpecM(2,  28,  16, 1, 28, 0, 0),
            new VersionSpecM(3,  44,  26, 1, 44, 0, 0),
            new VersionSpecM(4,  64,  18, 2, 32, 0, 0),
            new VersionSpecM(5,  86,  24, 2, 43, 0, 0),
            new VersionSpecM(6,  108, 16, 4, 27, 0, 0),
            new VersionSpecM(7,  124, 18, 4, 31, 0, 0),
            new VersionSpecM(8,  154, 22, 2, 38, 2, 39),
            new VersionSpecM(9,  182, 22, 3, 36, 2, 37),
            new VersionSpecM(10, 216, 26, 4, 43, 1, 44)
        };

        // ISO/IEC 18004 Phụ lục E — Tâm mẫu căn chỉnh cho phiên bản 1–10.
        private static readonly int[][] AlignmentCenters =
        {
            new int[0],          // V1
            new[] { 6, 18 },     // V2
            new[] { 6, 22 },     // V3
            new[] { 6, 26 },     // V4
            new[] { 6, 30 },     // V5
            new[] { 6, 34 },     // V6
            new[] { 6, 22, 38 }, // V7
            new[] { 6, 24, 42 }, // V8
            new[] { 6, 26, 46 }, // V9
            new[] { 6, 28, 50 }  // V10
        };

        private static int ComputePenalty(bool[,] m)
        {
            int n = m.GetLength(0);
            int penalty = 0;

            // Luật 1: dãy >= 5 ô liên tiếp cùng màu theo hàng / cột (+3 + (dài - 5)).
            // Luật 3: mẫu giống finder 1011101 kèm 4 ô trắng một bên (+40).
            for (int i = 0; i < n; i++)
            {
                penalty += LineRunPenalty(m, i, true) + LineRunPenalty(m, i, false);
                penalty += FinderLikePenalty(m, i, true) + FinderLikePenalty(m, i, false);
            }

            // Luật 2: khối 2x2 cùng màu (+3).
            for (int r = 0; r < n - 1; r++)
            {
                for (int c = 0; c < n - 1; c++)
                {
                    bool color = m[r, c];
                    if (m[r, c + 1] == color && m[r + 1, c] == color && m[r + 1, c + 1] == color)
                        penalty += 3;
                }
            }

            // Luật 4: tỷ lệ ô đen lệch khỏi 50% (+10 mỗi bậc 5%).
            int dark = 0;
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                    if (m[r, c]) dark++;
            int total = n * n;
            int k = (Math.Abs(dark * 20 - total * 10) + total - 1) / total - 1;
            if (k > 0)
                penalty += k * 10;

            return penalty;
        }

        private static int LineRunPenalty(bool[,] m, int fixedIndex, bool horizontal)
        {
            int n = m.GetLength(0);
            int score = 0;
            bool prev = horizontal ? m[fixedIndex, 0] : m[0, fixedIndex];
            int run = 1;
            for (int i = 1; i < n; i++)
            {
                bool cur = horizontal ? m[fixedIndex, i] : m[i, fixedIndex];
                if (cur == prev)
                {
                    run++;
                }
                else
                {
                    if (run >= 5) score += 3 + (run - 5);
                    prev = cur;
                    run = 1;
                }
            }
            if (run >= 5) score += 3 + (run - 5);
            return score;
        }

        private static int FinderLikePenalty(bool[,] m, int fixedIndex, bool horizontal)
        {
            int n = m.GetLength(0);
            int score = 0;
            for (int i = 0; i <= n - 11; i++)
            {
                if (MatchesPattern(m, fixedIndex, i, horizontal, true) ||
                    MatchesPattern(m, fixedIndex, i, horizontal, false))
                {
                    score += 40;
                }
            }
            return score;
        }

        private static bool MatchesPattern(bool[,] m, int fixedIndex, int start, bool horizontal, bool trailingWhite)
        {
            // trailingWhite = true:  10111010000
            // trailingWhite = false: 00001011101
            int pattern = trailingWhite ? 0x5D0 : 0x05D;
            for (int k = 0; k < 11; k++)
            {
                bool expected = ((pattern >> (10 - k)) & 1) != 0;
                bool actual = horizontal ? m[fixedIndex, start + k] : m[start + k, fixedIndex];
                if (actual != expected)
                    return false;
            }
            return true;
        }
    }
}
