using PuppeteerSharp;

namespace WebApplicationAPI
{
    /// <summary>
    /// 配置文件基类
    /// </summary>
    public class Config
    {
        /// <summary>
        /// 运行目录
        /// </summary>
        public static string CurrentDirectory { get { return Environment.CurrentDirectory; } }

        /// <summary>
        /// BiliCookies
        /// </summary>
        public static CookieParam[] BiliParams { get; set; }

        /// <summary>
        /// CouldCookies
        /// </summary>
        public static CookieParam[] CouldParams { get; set; }

        /// <summary>
        /// DouyinCookies
        /// </summary>
        public static CookieParam[] DouyinParams { get; set; }

        /// <summary>
        /// QQZoneCookies
        /// </summary>
        public static CookieParam[] QQZoneCookieParams { get; set; }

        /// <summary>
        /// QQVipCookies
        /// </summary>
        public static CookieParam[] QQVipCookieParams { get; set; }

        /// <summary>
        /// 游览器初始配置
        /// </summary>

        public static LaunchOptions LOptions = new()
        {
            Headless = true,
            Args = ["--disable-infobars", "--no-sandbox", "--disable-automation"],
            IgnoreDefaultArgs = true,
            IgnoredDefaultArgs = ["--enable-automation"],
            SlowMo = 2,
            DumpIO = false,
            Devtools = false,
            Browser = SupportedBrowser.Chrome,
            ExecutablePath = CreatJson.PuppeteerSharpStart
        };

        /// <summary>
        /// PHP代理
        /// </summary>
        public static string PHPProxy { get; set; }

        /// <summary>
        /// Host端口
        /// </summary>
        public static string Host { get; set; }

        /// <summary>
        /// MySQL连接信息
        /// </summary>
        public static string MySQL { get; set; }

        /// <summary>
        /// MySQL监听连接信息
        /// </summary>
        public static string MySQLLivingData { get; set; }

        /// <summary>
        /// Redis连接信息
        /// </summary>
        public static string Redis { get; set; }

        /// <summary>
        /// QUEST DB连接信息
        /// </summary>
        public static string Quest { get; set; }

        /// <summary>
        /// 抖音上下播推送
        /// </summary>
        public static string DouyinPush { get; set; }

        /// <summary>
        /// 图片成图内存
        /// </summary>
        public static string ImgMemory { get; set; }

        /// <summary>
        /// API KEY秘钥
        /// </summary>
        public static string APIKey { private get; set; }

        public static bool IsValidApiKey(string candidate) =>
            !string.IsNullOrWhiteSpace(APIKey) && string.Equals(candidate, APIKey, StringComparison.Ordinal);
    }
}
