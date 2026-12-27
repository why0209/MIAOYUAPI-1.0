using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.Fonts;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Processing;
using WebApplicationAPI.MySQLData;
using System.Net.Http.Headers;
namespace WebApplicationAPI.MeyuBasic
{
    /// <summary>
    /// MEYU 基类
    /// </summary>
    public class MeyuClass
    {
        /// <summary>
        /// 判断图片方向
        /// </summary>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <returns></returns>
        public static void PictureDirection(ref int Width,ref int Height) 
        {
            if (Width > Height)
            {
                Width = 1920;
                Height = 1080;
            }
            else 
            {
                Width = 1080;
                Height = 1920;
            }
        }

        /// <summary>
        /// 强制更新MEYU图库
        /// </summary>
        public static void MeyuUpdate()
        {
            MySQLTools.GeMeyuDataAsync(true);
        }

        /// <summary>
        /// 加载网络图片（图库）
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadImageFromUrl(string imageUrl)
        {
            using HttpClient client = new();
            try
            {
                byte[] imageData = client.GetByteArrayAsync(imageUrl).Result;
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                return image.Clone();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载网络图片返回Bytes（图库）
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <returns></returns>
        public static byte[] LoadImageBytesFromUrl(string imageUrl)
        {
            using HttpClient client = new();
            try
            {
                byte[] imageData = client.GetByteArrayAsync(imageUrl).Result;
                return imageData;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 生成底部文字
        /// </summary>
        /// <param name="img"></param>
        /// <param name="text"></param>
        public static void CreatButtomTime(ref Image<Rgba32> img ,string text)
        {
            //获取空格数
            int NewLineCount = text.Split('\n').Length - 1;
            RichTextOptions options = new(BiliFonts.FontNscs21)
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                LineSpacing = 1.2f,
                Origin = new PointF(img.Width / 2, img.Height - 22 * NewLineCount - 22)
            };
            // 在现有图片中央绘制文本
            img.Mutate(x => x.DrawText(
                options,
                $"{text}{Environment.NewLine}{DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                Color.Black));
        }
    }
}
