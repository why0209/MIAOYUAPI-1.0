using Flurl.Http;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Text;
using System.Text.RegularExpressions;
using WebApplicationAPI.Request;

namespace WebApplicationAPI
{
    /// <summary>
    /// QQ操作基类
    /// </summary>
    public class QQClass
    {
        /// <summary>
        /// QQ空间地址
        /// </summary>
        public static string QQZoneUrl = "https://qzone.qq.com";

        /// <summary>
        /// QQVIP地址
        /// </summary>
        public static string QQVipUrl = "https://vip.qq.com";

        /// <summary>
        /// QQVIP接口地址
        /// </summary>

        public static string QQVipInfo = "https://club.vip.qq.com/api/vip/getQQLevelInfo";

        /// <summary>
        /// QQ信息地址
        /// </summary>

        public static string QQInfo = "https://users.qzone.qq.com/fcg-bin/cgi_get_portrait.fcg";

        /// <summary>
        /// 获取QQINFO地址信息
        /// </summary>
        /// <param name="g_tk"></param>
        /// <param name="unis"></param>
        /// <returns></returns>
        public static async Task<JToken> GetQQInfoAsync(int g_tk, string unis)
        {
            //信息列表
            string jTokenString = await GetRequestAsync(QQInfo, new Dictionary<string, object>()
            {
                {"g_tk", g_tk},
                {"uins", unis}
            }, Config.QQZoneCookieParams);
            byte[] gbkBytes = Encoding.UTF8.GetBytes(jTokenString);
            byte[] utf8Bytes = Encoding.Convert(Encoding.GetEncoding("GBK"), Encoding.UTF8, gbkBytes);
            string utf8String = Encoding.UTF8.GetString(utf8Bytes);
            string jsonSubstring = utf8String[17..^1];
            JToken jTokenAttention = JToken.Parse(jsonSubstring);
            if (jTokenAttention != null || jTokenAttention?["data"] != null)
            {
                return jTokenAttention;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取QQVIP地址信息
        /// </summary>
        /// <param name="g_tk"></param>
        /// <param name="resBody"></param>
        /// <returns></returns>
        public static async Task<JToken> GetQQvipInfoAsync(int g_tk, string resBody)
        {
            try
            {
                //信息列表
                string jTokenString = await GetRequestAsync(QQVipInfo, new Dictionary<string, object>()
                {
                    {"g_tk", g_tk},
                    {"requestBody", resBody}
                }, Config.QQVipCookieParams);
                JToken jTokenAttention = JToken.Parse(jTokenString);
                if (jTokenAttention != null || jTokenAttention?["data"] != null)
                {
                    return jTokenAttention;
                }
                else
                {
                    return null;
                }
            }
            catch (Exception px)
            {
                LogHelper.Info(px.Message);
                return null;
            }
        }

        /// <summary>
        /// GET请求（有参）
        /// </summary>
        /// <param name="url">URL地址</param>
        /// <param name="pDys">参数</param>
        /// <param name="Cookies">Cookies</param>
        /// <returns></returns>
        public static async Task<string> GetRequestAsync(string url, IDictionary<string, object> pDys, CookieParam[] Cookies)
        {
            try
            {
                return await url.
                    WithHeaders(BasicUrl.UserAgentHeaders).
                    WithCookies(Cookies).
                    SetQueryParams(pDys).
                    GetStringAsync();
            }
            catch (Exception px)
            {
                LogHelper.Info(px.Message);
                return null;
            }
        }

        /// <summary>
        /// 暂存图片
        /// </summary>
        public static byte[] img_base64_Zone { get; set; }

        /// <summary>
        /// 暂存图片
        /// </summary>
        public static byte[] img_base64_Vip { get; set; }

        /// <summary>
        /// 计算G_TK
        /// </summary>
        /// <param name="skey"></param>
        /// <returns></returns>
        //public static int GetQQGTK(string skey)
        //{
        //    int len = skey.Length;
        //    int hash = 5381;
        //    for (int i = 0; i < len; i++)
        //    {
        //        hash += (hash << 5 & 2147483647) + (int)skey[i] & 2147483647;
        //        hash &= 2147483647;
        //    }
        //    return hash & 2147483647;
        //}


        /// <summary>
        /// 算出g_tk
        /// </summary>
        /// <param name="sKey">cookie中的sKey值</param>
        /// <returns></returns>
        public static int GetQQGTK(string sKey)
        {
            var hash = 5381;
            for (int i = 0, len = sKey.Length; i < len; ++i)
            {
                hash += (hash << 5) + sKey[i];
            }
            return hash & 0x7fffffff;
        }

        /// <summary>
        /// 检测QQ号合法性
        /// </summary>
        /// <param name="qq"></param>
        /// <returns></returns>
        public static bool CheckQQValue(string qq)
        {
            return Regex.IsMatch(qq, @"^[1-9]\d{4,10}$");
        }
    }
}
