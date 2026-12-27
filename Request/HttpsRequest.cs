using Flurl;
using Flurl.Http;
using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Security.Cryptography;
using System.Text;

namespace WebApplicationAPI.Request
{
    /// <summary>
    /// HTTP请求
    /// </summary>
    public class HttpsRequest
    {
        // 通用请求也会访问其他服务，只向平台自身的 HTTPS 域名附加会话。
        private static CookieParam[] BiliCookiesFor(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var target) || target.Scheme != "https")
                return [];
            return target.Host == "bilibili.com" || target.Host.EndsWith(".bilibili.com", StringComparison.OrdinalIgnoreCase)
                ? Config.BiliParams ?? [] : [];
        }

        /// <summary>
        /// BILI请求
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <returns></returns>
        public static async Task<JToken> BiliRequestAsync(string url, IDictionary<string, object> pDys)
        {
            string pDt = await url.
                WithHeaders(BasicUrl.BiliHeaders).
                WithCookies(BiliCookiesFor(url)).
                SetQueryParams(pDys).
                GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// Douyin请求
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <param name="cookieParams">Douyin</param>
        /// <returns></returns>
        public static async Task<JToken> DouyinRequestAsync(string url, IDictionary<string, object> pDys, CookieParam[] cookieParams)
        {
            string pDt = await url.
                WithHeaders(BasicUrl.UserAgentHeaders).
                //WithCookies(Config.DouyinParams).
                WithCookies(cookieParams).
                SetQueryParams(pDys).
                GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// 网易云请求
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <returns></returns>
        public static async Task<JToken> CouldRequestAsync(string url, IDictionary<string, object> pDys)
        {
            string pDt = await url.
                WithCookies(Config.CouldParams).
                SetQueryParams(pDys).
                AllowHttpStatus(404).
                GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// BILI请求 获取短链真实链
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <returns></returns>
        public static async Task<string> BiliRequestGetHeadAsync(string url)
        {
            var pDt = await url.
                WithHeaders(BasicUrl.BiliHeaders).
                WithCookies(BiliCookiesFor(url)).
                SendAsync(HttpMethod.Head);
            return pDt.ResponseMessage.RequestMessage.RequestUri.ToString();
        }

        /// <summary>
        /// Could请求 获取短链真实链
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <returns></returns>
        public static async Task<string> CouldRequestGetHeadAsync(string url)
        {
            var pDt = await url.
                WithCookies(Config.CouldParams).
                SendAsync(HttpMethod.Head);
            return pDt.ResponseMessage.RequestMessage.RequestUri.LocalPath.ToString();
        }

        /// <summary>
        /// BILI RUID
        /// </summary>
        /// <param name="url"></param>
        /// <param name="re"></param>
        /// <returns></returns>
        public static async Task<JToken> BiliRequestWithWridAsync(string url, string re = "https://www.bilibili.com")
        {
            IDictionary<string, object> BiliHeaders = new Dictionary<string, object>()
            {
                {"Accept","application/json, text/plain, */*" },
                {"Accept-Language","zh-CN,zh;q=0.9,en;q=0.8" },
                {"Origin",re },
                {"Referer",re },
                {"Sec-Ch-Ua","\"Google Chrome\";v=\"130\", \"Chromium\";v=\"130\", \"Not?A_Brand\";v=\"24\"" },
                {"Sec-Ch-Ua-Mobile","?0" },
                {"Sec-Ch-Ua-Platform","Windows" },
                {"Sec-Fetch-Dest","empty" },
                {"Sec-Fetch-Mode","cors" },
                {"Sec-Fetch-Site","same-site" },
                {"User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36" }
            };
            string pDt = await url.
                    WithHeaders(BiliHeaders).
                    WithCookies(BiliCookiesFor(url)).
                    GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// GET请求（有参）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <returns></returns>
        public static async Task<JToken> GetRequestAsync(string url, IDictionary<string, object> pDys)
        {
            string pDt = await url.
                WithHeaders(BasicUrl.UserAgentHeaders).
                WithCookies(BiliCookiesFor(url)).
                SetQueryParams(pDys).
                WithTimeout(TimeSpan.FromSeconds(600)).
                GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// POST请求（有参）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <returns></returns>
        public static async Task<JToken> PostRequestAsync(string url, IDictionary<string, object> pDys)
        {
            try
            {
                var Result = await url
                    .WithHeader("Key", GetMd5Hash($"{Deployment.Required("RequestKeyPrefix")}{DateTime.Now:yyyy-MM-dd}"))
                    .WithHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36")
                    .PostUrlEncodedAsync(pDys);
                string pDt = await Result.GetStringAsync();
                return JToken.Parse(pDt);
            }
            catch
            {
                return null;
            }
            static string GetMd5Hash(string input)
            {
                using MD5 md5 = MD5.Create();
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);
                StringBuilder sb = new();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }

        /// <summary>
        /// GET请求（无参）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <returns></returns>
        public static async Task<JToken> GetRequestAsync(string url)
        {
            string pDt = await url.
                WithHeaders(BasicUrl.UserAgentHeaders).
                GetStringAsync();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// GET请求（无参，同步String）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <returns></returns>
        public static string GetRequestString(string url)
        {
            HttpClientHandler handler = new();

            HttpClient httpClient = new(handler)
            {
                BaseAddress = new Uri(url)
            };
            FlurlClient flurlClient = new(httpClient);
            return flurlClient.Request().
                WithHeaders(BasicUrl.UserAgentHeaders).
                GetStringAsync().
                GetAwaiter().
                GetResult();
        }

        /// <summary>
        /// GET请求（无参，同步JSON）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <returns></returns>
        public static JToken GetRequestJSON(string url)
        {
            string pDt = url.
                WithHeaders(BasicUrl.UserAgentHeaders).
                GetStringAsync().
                GetAwaiter().
                GetResult();
            return JToken.Parse(pDt);
        }

        /// <summary>
        /// POST请求（无参，同步JSON）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys"></param>
        /// <returns></returns>
        public static async Task<JToken> POSTRequestJSON(string url, IDictionary<string, object> pDys)
        {
            var pDt = await url.PostUrlEncodedAsync(pDys);
            return JToken.Parse(await pDt.GetStringAsync());
        }
    }
}
