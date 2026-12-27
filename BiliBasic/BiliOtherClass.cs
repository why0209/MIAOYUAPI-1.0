using PuppeteerSharp;
using QRCoder;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Text.RegularExpressions;

namespace WebApplicationAPI
{
    /// <summary>
    /// BILI OTHER
    /// </summary>
    public class BiliOtherClass
    {

        /// <summary>
        /// 临时二维码
        /// </summary>
        public static string img_base64 { get; set; }

        /// <summary>
        /// 提取短链
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static string GetBILIShortUrlValue(string url)
        {
            Match match = Regex.Match(url, @"b23\.tv\/(?<value>\w{7})");
            return match.Success ? $"https://{match.Value}" : string.Empty;
        }

        /// <summary>
        /// 是否是短链
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static bool IsShortBiliUrl(string url)
        {
            // 使用正则表达式判断是否是短链接
           return Regex.IsMatch(url, @"b23\.tv\/(?!BV)(?<value>\w{7})");
        }

        /// <summary>
        /// 正则桌面端链接
        /// </summary>
        /// <param name="url"></param>
        /// <param name="parameterName"></param>
        /// <returns></returns>
        public static string GetParameterFromUrl(string url, string parameterName)
        {
            string pattern = $"{parameterName}=(\\d+)";
            Regex regex = new Regex(pattern);
            Match match = regex.Match(url);
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
            else
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 解析AV或者BV
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static (string, string) GetRequestAnalysis(string data)
        {
            //解析AV号
            Match avMatch = Regex.Match(data, @"(?i)av(\d+)");
            if (avMatch.Success)
            {
                return (avMatch.Groups[1].Value, "aid");
            }
            //解析BV号
            Match bvMatch = Regex.Match(data, @"(?i)bv([0-9a-zA-Z]{10})");
            if (bvMatch.Success)
            {
                return ($"BV{bvMatch.Groups[1].Value}", "bvid");
            }
            return (string.Empty,string.Empty);
        }


        /// <summary>
        /// 获取QR二维码
        /// </summary>
        /// <param name="data"></param>
        /// <param name="Width"></param>
        /// <returns></returns>
        public static Image<Rgba32> GetQRCode(string data,int Width) 
        {
            QRCodeGenerator generator = new();
            QRCodeData codeData = generator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
            BitmapByteQRCode bitmapByteQRCode = new(codeData);
            using Image<Rgba32> image = Image.Load<Rgba32>(bitmapByteQRCode.GetGraphic(12));
            //重设宽高并设置填充类型
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(Width, Width),
                Mode = ResizeMode.Pad,
                PadColor = Color.FromRgba(255, 182, 193, 200),
                Compand = true,
                Position = AnchorPositionMode.Center,
                Sampler = KnownResamplers.Lanczos3
            }));
            return image.Clone();
        }

        /// <summary>
        /// 获取QR二维码
        /// </summary>
        /// <param name="data"></param>
        /// <param name="Width"></param>
        /// <returns></returns>
        public static Image<Rgba32> GetQRCodeTrans(string data, int Width)
        {
            QRCodeGenerator generator = new();
            QRCodeData codeData = generator.CreateQrCode(data, QRCodeGenerator.ECCLevel.L);
            BitmapByteQRCode bitmapByteQRCode = new(codeData);
            using var image = Image.Load<Rgba32>(bitmapByteQRCode.GetGraphic(12, "#FFFFFF", "#000000"));
            Rgba32 transparentColor = new(0, 0, 0, 0);
            Rgba32 blackColor = new(0, 0, 0, 255);
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    if (image[x, y] == blackColor)
                    {
                        image[x, y] = transparentColor;
                    }
                }
            }
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(Width, Width)
            }));
            return image.Clone();
        }

        /// <summary>
        /// 清空缓存
        /// </summary>
        public static async Task DisabledChromeAsync(IPage page,IBrowser browser) 
        {
            await page.CloseAsync();
            page.Dispose();
            await browser.CloseAsync();
            browser.Dispose();
        }
    }
}
