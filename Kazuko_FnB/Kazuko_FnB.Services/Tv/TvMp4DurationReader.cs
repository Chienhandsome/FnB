using System;
using System.IO;

namespace Kazuko_FnB.Services.Tv
{
    /// <summary>
    /// Đọc thời lượng (giây) của file MP4 / M4A (ISO BMFF) bằng cách duyệt hộp moov -> mvhd thuần C#, không dùng thư viện ngoài.
    /// File hỏng hoặc không phải MP4/M4A trả null, không ném lỗi.
    /// </summary>
    public static class TvMp4DurationReader
    {
        private const uint BoxMoov = 0x6D6F6F76; // "moov"
        private const uint BoxMvhd = 0x6D766864; // "mvhd"

        public static int? TryReadDurationSeconds(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return null;
            try
            {
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    return TryReadDurationSeconds(fs);
                }
            }
            catch
            {
                return null;
            }
        }

        public static int? TryReadDurationSeconds(Stream stream)
        {
            if (stream == null || !stream.CanRead || !stream.CanSeek)
                return null;
            try
            {
                long length = stream.Length;
                if (length < 16)
                    return null;
                stream.Position = 0;

                long moovPayloadStart;
                long moovEnd;
                if (!FindBox(stream, 0, length, BoxMoov, out moovPayloadStart, out moovEnd))
                    return null;

                long mvhdPayloadStart;
                long mvhdEnd;
                if (!FindBox(stream, moovPayloadStart, moovEnd, BoxMvhd, out mvhdPayloadStart, out mvhdEnd))
                    return null;

                return ParseMvhd(stream, mvhdPayloadStart, mvhdEnd);
            }
            catch
            {
                return null;
            }
        }

        private static bool FindBox(Stream stream, long startOffset, long endOffset, uint targetType, out long payloadStart, out long boxEnd)
        {
            payloadStart = 0;
            boxEnd = 0;
            long pos = startOffset;
            var header = new byte[8];
            var extBuf = new byte[8];

            while (pos + 8 <= endOffset)
            {
                stream.Position = pos;
                if (!ReadExact(stream, header, 8))
                    return false;

                uint size32 = ReadUInt32BE(header, 0);
                uint type = ReadUInt32BE(header, 4);
                long headerSize = 8;
                long totalSize;

                if (size32 == 1)
                {
                    if (pos + 16 > endOffset || !ReadExact(stream, extBuf, 8))
                        return false;
                    ulong size64 = ReadUInt64BE(extBuf, 0);
                    if (size64 < 16 || size64 > (ulong)(endOffset - pos))
                        return false;
                    headerSize = 16;
                    totalSize = (long)size64;
                }
                else if (size32 == 0)
                {
                    totalSize = endOffset - pos;
                }
                else
                {
                    if (size32 < 8)
                        return false;
                    totalSize = size32;
                }

                long nextPos = pos + totalSize;
                if (nextPos <= pos || nextPos > endOffset)
                    return false;

                if (type == targetType)
                {
                    payloadStart = pos + headerSize;
                    boxEnd = nextPos;
                    return true;
                }

                pos = nextPos;
            }

            return false;
        }

        private static int? ParseMvhd(Stream stream, long payloadStart, long payloadEnd)
        {
            long available = payloadEnd - payloadStart;
            if (available < 20)
                return null;

            stream.Position = payloadStart;
            int version = stream.ReadByte();
            if (version != 0 && version != 1)
                return null;

            if (version == 0)
            {
                // version(1) + flags(3) + creation(4) + modification(4) + timescale(4) + duration(4) = 20 bytes
                if (available < 20)
                    return null;
                var buf = new byte[19];
                if (!ReadExact(stream, buf, 19))
                    return null;
                uint timescale = ReadUInt32BE(buf, 11);
                uint duration = ReadUInt32BE(buf, 15);
                return ComputeSeconds(timescale, duration);
            }
            else
            {
                // version(1) + flags(3) + creation(8) + modification(8) + timescale(4) + duration(8) = 32 bytes
                if (available < 32)
                    return null;
                var buf = new byte[31];
                if (!ReadExact(stream, buf, 31))
                    return null;
                uint timescale = ReadUInt32BE(buf, 19);
                ulong duration = ReadUInt64BE(buf, 23);
                return ComputeSeconds(timescale, duration);
            }
        }

        private static int? ComputeSeconds(uint timescale, ulong duration)
        {
            if (timescale == 0 || duration == 0)
                return null;
            double secs = (double)duration / timescale;
            if (double.IsNaN(secs) || double.IsInfinity(secs) || secs <= 0)
                return null;
            if (secs > int.MaxValue)
                return int.MaxValue;
            int rounded = (int)Math.Round(secs, MidpointRounding.AwayFromZero);
            return rounded > 0 ? rounded : 1;
        }

        private static bool ReadExact(Stream stream, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0)
                    return false;
                offset += read;
            }
            return true;
        }

        private static uint ReadUInt32BE(byte[] b, int offset)
        {
            return ((uint)b[offset] << 24)
                 | ((uint)b[offset + 1] << 16)
                 | ((uint)b[offset + 2] << 8)
                 | b[offset + 3];
        }

        private static ulong ReadUInt64BE(byte[] b, int offset)
        {
            return ((ulong)ReadUInt32BE(b, offset) << 32) | ReadUInt32BE(b, offset + 4);
        }
    }
}
