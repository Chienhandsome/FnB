using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;

namespace Kazuko_FnB.UI
{
    /// <summary>Giữ ảnh biểu tượng khu vực (màu và xám) giữa các lần làm tươi sơ đồ bàn, khỏi giải mã lại.</summary>
    internal sealed class TableIconCache : IDisposable
    {
        private const int Side = 128;

        private sealed class Entry
        {
            public byte[] Data;
            public Bitmap Color;
            public Bitmap Gray;
        }

        private readonly Dictionary<string, Entry> _byId = new Dictionary<string, Entry>(StringComparer.Ordinal);

        /// <summary>Null khi khu vực không có biểu tượng. Ảnh thuộc cache, nơi vẽ không được hủy.</summary>
        public Image Get(ServiceAreaInfo area, bool gray)
        {
            if (string.IsNullOrEmpty(area.IconId) || area.IconImage == null || area.IconImage.Length == 0)
                return null;
            Entry entry;
            if (!_byId.TryGetValue(area.IconId, out entry) || !entry.Data.SequenceEqual(area.IconImage))
            {
                // Không hủy ảnh cũ ở đây: ô bàn đang hiển thị có thể còn vẽ nó.
                Bitmap color = ImageUtil.Thumb(area.IconImage, Side);
                entry = new Entry { Data = area.IconImage, Color = color, Gray = ToGray(color) };
                _byId[area.IconId] = entry;
            }
            return gray ? entry.Gray : entry.Color;
        }

        private static Bitmap ToGray(Bitmap source)
        {
            var result = new Bitmap(source.Width, source.Height);
            var matrix = new ColorMatrix(new[]
            {
                new[] { 0.30f, 0.30f, 0.30f, 0f, 0f },
                new[] { 0.59f, 0.59f, 0.59f, 0f, 0f },
                new[] { 0.11f, 0.11f, 0.11f, 0f, 0f },
                new[] { 0f, 0f, 0f, 0.6f, 0f },
                new[] { 0f, 0f, 0f, 0f, 1f }
            });
            using (Graphics g = Graphics.FromImage(result))
            using (var attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix);
                g.DrawImage(source, new Rectangle(0, 0, source.Width, source.Height),
                    0, 0, source.Width, source.Height, GraphicsUnit.Pixel, attributes);
            }
            return result;
        }

        public void Dispose()
        {
            foreach (Entry e in _byId.Values)
            {
                e.Color.Dispose();
                e.Gray.Dispose();
            }
            _byId.Clear();
        }
    }
}
