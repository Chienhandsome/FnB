using System;
using System.IO;
using System.IO.Compression;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Xuất mã QR từ <see cref="QrEncoder"/> sang mảng byte ảnh PNG đen/trắng thuần C#
    /// (không phụ thuộc System.Drawing nên dùng trực tiếp trong Kazuko_FnB.Services cho endpoint /api/pay/vietqr.png).
    /// Định dạng PNG 8-bit grayscale (màu giấy 0xFF / mực 0x00), nén zlib chuẩn RFC 1950.
    /// </summary>
    public static class QrPngEncoder
    {
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private static readonly uint[] Crc32Table = BuildCrc32Table();

        public static byte[] RenderPng(string text, int targetSizePx = 320, int quietZoneModules = 4)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Nội dung mã QR không được rỗng.", "text");

            bool[,] matrix = QrEncoder.Encode(text);
            int n = matrix.GetLength(0);
            int qz = Math.Max(2, quietZoneModules);
            int totalModules = n + qz * 2;
            int minSize = Math.Max(totalModules, targetSizePx);
            int scale = Math.Max(1, minSize / totalModules);
            int size = totalModules * scale;

            int stride = 1 + size; // 1 byte filter (0 = None) + size byte pixel grayscale
            var rawScanlines = new byte[stride * size];

            // Điền toàn bộ nền trắng (0xFF), giữ byte filter đầu mỗi dòng = 0x00.
            for (int y = 0; y < size; y++)
            {
                int rowStart = y * stride;
                rawScanlines[rowStart] = 0;
                for (int x = 1; x <= size; x++)
                    rawScanlines[rowStart + x] = 0xFF;
            }

            // Vẽ các ô đen (0x00).
            for (int r = 0; r < n; r++)
            {
                int pyStart = (r + qz) * scale;
                for (int c = 0; c < n; c++)
                {
                    if (!matrix[r, c])
                        continue;
                    int pxStart = (c + qz) * scale;
                    for (int dy = 0; dy < scale; dy++)
                    {
                        int rowOffset = (pyStart + dy) * stride + 1 + pxStart;
                        for (int dx = 0; dx < scale; dx++)
                            rawScanlines[rowOffset + dx] = 0x00;
                    }
                }
            }

            byte[] zlibData = CompressZlib(rawScanlines);

            using (var ms = new MemoryStream(zlibData.Length + 128))
            {
                ms.Write(PngSignature, 0, PngSignature.Length);

                var ihdr = new byte[13];
                WriteBigEndianUInt32(ihdr, 0, (uint)size);
                WriteBigEndianUInt32(ihdr, 4, (uint)size);
                ihdr[8] = 8;  // Bit depth = 8
                ihdr[9] = 0;  // Color type = 0 (Grayscale)
                ihdr[10] = 0; // Compression = Deflate
                ihdr[11] = 0; // Filter = Adaptive
                ihdr[12] = 0; // Interlace = None
                WriteChunk(ms, "IHDR", ihdr);
                WriteChunk(ms, "IDAT", zlibData);
                WriteChunk(ms, "IEND", new byte[0]);

                return ms.ToArray();
            }
        }

        private static byte[] CompressZlib(byte[] raw)
        {
            using (var ms = new MemoryStream())
            {
                // Header zlib chuẩn RFC 1950: CMF = 0x78 (deflate, cửa sổ 32K), FLG = 0x9C (mức nén mặc định).
                ms.WriteByte(0x78);
                ms.WriteByte(0x9C);

                using (var deflate = new DeflateStream(ms, CompressionMode.Compress, true))
                {
                    deflate.Write(raw, 0, raw.Length);
                }

                uint adler = ComputeAdler32(raw);
                var trailer = new byte[4];
                WriteBigEndianUInt32(trailer, 0, adler);
                ms.Write(trailer, 0, 4);
                return ms.ToArray();
            }
        }

        private static uint ComputeAdler32(byte[] data)
        {
            const uint mod = 65521;
            uint s1 = 1;
            uint s2 = 0;
            for (int i = 0; i < data.Length; i++)
            {
                s1 += data[i];
                if (s1 >= mod) s1 -= mod;
                s2 += s1;
                if (s2 >= mod) s2 -= mod;
            }
            return (s2 << 16) | s1;
        }

        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            var lenBytes = new byte[4];
            WriteBigEndianUInt32(lenBytes, 0, (uint)data.Length);
            stream.Write(lenBytes, 0, 4);

            var typeBytes = new byte[4];
            for (int i = 0; i < 4; i++)
                typeBytes[i] = (byte)type[i];
            stream.Write(typeBytes, 0, 4);

            if (data.Length > 0)
                stream.Write(data, 0, data.Length);

            uint crc = ComputeCrc32(typeBytes, data);
            var crcBytes = new byte[4];
            WriteBigEndianUInt32(crcBytes, 0, crc);
            stream.Write(crcBytes, 0, 4);
        }

        private static uint ComputeCrc32(byte[] typeBytes, byte[] data)
        {
            uint crc = 0xFFFFFFFFu;
            for (int i = 0; i < typeBytes.Length; i++)
                crc = Crc32Table[(crc ^ typeBytes[i]) & 0xFF] ^ (crc >> 8);
            for (int i = 0; i < data.Length; i++)
                crc = Crc32Table[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            return crc ^ 0xFFFFFFFFu;
        }

        private static uint[] BuildCrc32Table()
        {
            var table = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
                table[n] = c;
            }
            return table;
        }

        private static void WriteBigEndianUInt32(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)((value >> 24) & 0xFF);
            buf[offset + 1] = (byte)((value >> 16) & 0xFF);
            buf[offset + 2] = (byte)((value >> 8) & 0xFF);
            buf[offset + 3] = (byte)(value & 0xFF);
        }
    }
}
