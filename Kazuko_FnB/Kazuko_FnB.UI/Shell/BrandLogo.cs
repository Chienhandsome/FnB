using System;
using System.Drawing;
using System.IO;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Bộ logo Kivaro cạnh exe (Assets, lấy từ kivarosoft.tech). Thiếu tệp hoặc tệp hỏng thì trả null, nơi vẽ tự bỏ qua.
    /// </summary>
    public static class BrandLogo
    {
        private static readonly Lazy<Image> FullImage = new Lazy<Image>(() => Load("logo.png"));
        private static readonly Lazy<Image> WhiteImage = new Lazy<Image>(() => Load("banner.png"));
        private static readonly Lazy<Image> BadgeImage = new Lazy<Image>(LoadBadge);
        private static readonly Lazy<Icon> WindowIcon = new Lazy<Icon>(LoadIcon);

        /// <summary>Chữ Kivaro màu, dùng trên nền sáng.</summary>
        public static Image Full { get { return FullImage.Value; } }

        /// <summary>Chữ Kivaro trắng (banner.png), dùng trên nền màu.</summary>
        public static Image White { get { return WhiteImage.Value; } }

        /// <summary>Biểu tượng vuông "Ki", dùng ở thanh tiêu đề.</summary>
        public static Image Badge { get { return BadgeImage.Value; } }

        /// <summary>Icon cửa sổ / thanh tác vụ (Assets\app.ico).</summary>
        public static Icon AppIcon { get { return WindowIcon.Value; } }

        private static string PathOf(string file)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", file);
        }

        private static Image Load(string file)
        {
            try
            {
                string p = PathOf(file);
                if (!File.Exists(p))
                    return null;
                // Chép ra Bitmap riêng để không khóa tệp.
                using (var ms = new MemoryStream(File.ReadAllBytes(p)))
                using (Image tmp = Image.FromStream(ms))
                    return new Bitmap(tmp);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }

        /// <summary>Lấy cỡ 128 px trong app.ico làm biểu tượng ở thanh tiêu đề.</summary>
        private static Image LoadBadge()
        {
            Icon icon = AppIcon;
            if (icon == null)
                return null;
            using (var big = new Icon(icon, 128, 128))
                return big.ToBitmap();
        }

        private static Icon LoadIcon()
        {
            try
            {
                string p = PathOf("app.ico");
                return File.Exists(p) ? new Icon(p) : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }
    }
}
