using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Text;

namespace WebApplicationAPI
{
    /// <summary>
    /// 创建JSON文件
    /// </summary>
    public class CreatJson
    {
        /// <summary>
        /// 初始配置名称
        /// </summary>
        public static string ConfigName { get; } = @$"{Config.CurrentDirectory}/Config.json";

        /// <summary>
        /// 启动目录
        /// </summary>
        public static string PuppeteerSharpStart { get; } = Environment.GetEnvironmentVariable("WEBAPI_CHROME_PATH")
            ?? Path.Combine(Config.CurrentDirectory, "Chrome", OperatingSystem.IsWindows() ? "chrome.exe" : "chrome");

        /// <summary>
        /// BILI_Cookies
        /// </summary>
        public static string Bili_Cookies { get; } = @$"{Config.CurrentDirectory}/Bili_Cookies.json";

        /// <summary>
        /// Could_Cookies
        /// </summary>
        public static string Could_Cookies { get; } = @$"{Config.CurrentDirectory}/Could_Cookies.json";

        /// <summary>
        /// Douyin_Cookies
        /// </summary>
        public static string Douyin_Cookies { get; } = @$"{Config.CurrentDirectory}/Douyin_Cookies.json";

        /// <summary>
        /// Could_Headers
        /// </summary>
        public static string Could_Headers { get; } = @$"{Config.CurrentDirectory}/Could_Headers.json";

        /// <summary>
        /// QQ_Zone_Cookies
        /// </summary>
        public static string QQ_Zone_Cookies { get; } = @$"{Config.CurrentDirectory}/QQ_Zone_Cookies.json";

        /// <summary>
        /// QQ_Vip_Cookies
        /// </summary>
        public static string QQ_Vip_Cookies { get; } = @$"{Config.CurrentDirectory}/QQ_Vip_Cookies.json";


        /// <summary>
        /// 获取Cookies内容
        /// </summary>
        /// <param name="Cookies"></param>
        private static void GetCookies(string[] Cookies) 
        {
            LogHelper.TyrError(() =>
            {
                if (!File.Exists(Cookies[0]))
                {
                    LogHelper.Info($"{Cookies[1]}.json文件不存在，稍后请使用二维码接口进行登录！");
                }
                else
                {
                    byte[] pB = File.ReadAllBytes(Cookies[0]);
                    string pEf = Encoding.UTF8.GetString(pB);
                    JArray jToken = JArray.Parse(pEf);
                    CookieParam[] cookieParams = jToken.Select(token =>
                    {
                        var cookie = token.ToObject<CookieParam>();
                        return cookie;
                    }).ToArray();
                    switch (Cookies[1])
                    {
                        case "Bili_Cookies":
                            Config.BiliParams = cookieParams;
                            break;
                        case "QQ_Zone_Cookies":
                            Config.QQZoneCookieParams = cookieParams;
                            break;
                        case "QQ_Vip_Cookies":
                            Config.QQVipCookieParams = cookieParams;
                            break;
                        case "Could_Cookies":
                            Config.CouldParams = cookieParams;
                            break;
                        case "Douyin_Cookies":
                            Config.DouyinParams = cookieParams;
                            break;
                    }
                }
            });
        }

        public static void VerifyBasicFile()
        {
            GetCookies([Bili_Cookies, "Bili_Cookies"]);
            GetCookies([QQ_Zone_Cookies, "QQ_Zone_Cookies"]);
            GetCookies([QQ_Vip_Cookies, "QQ_Vip_Cookies"]);
            GetCookies([Could_Cookies, "Could_Cookies"]);
            GetCookies([Douyin_Cookies, "Douyin_Cookies"]);
        }
    }
}
