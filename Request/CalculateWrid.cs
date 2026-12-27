using Newtonsoft.Json.Linq;
using System.Security.Cryptography;
using System.Text;

namespace WebApplicationAPI.Request
{
    /// <summary>
    /// 计算Wrid
    /// </summary>
    public class CalculateWrid
    {
        /// <summary>
        /// 初始化加密数组
        /// </summary>
        private static readonly int[] MixinKeyEncTab =
        {
            46, 47, 18, 2, 53, 8, 23, 32, 15, 50, 10, 31, 58, 3, 45, 35, 27, 43, 5, 49, 33, 9, 42, 19, 29, 28, 14, 39,
            12, 38, 41, 13, 37, 48, 7, 16, 24, 55, 40, 61, 26, 17, 0, 1, 60, 51, 30, 4, 22, 25, 54, 21, 56, 59, 6, 63,
            57, 62, 11, 36, 20, 34, 44, 52
        };

        /// <summary>
        /// 存储常量
        /// </summary>
        public static JToken response;

        /// <summary>
        /// 对 imgKey 和 subKey 进行字符顺序打乱编码
        /// </summary>
        /// <param name="orig"></param>
        /// <returns></returns>
        private static string GetMixinKey(string orig)
        {
            return MixinKeyEncTab.Aggregate("", (s, i) => s + orig[i])[..32];
        }

        private static Dictionary<string, string> EncWbi(Dictionary<string, string> parameters, string imgKey,
       string subKey)
        {
            string mixinKey = GetMixinKey(imgKey + subKey);
            string currTime = DateTimeOffset.Now.ToUnixTimeSeconds().ToString();
            //添加 wts 字段
            parameters["wts"] = currTime;
            // 按照 key 重排参数
            parameters = parameters.OrderBy(p => p.Key).ToDictionary(p => p.Key, p => p.Value);
            //过滤 value 中的 "!'()*" 字符
            parameters = parameters.ToDictionary(
                kvp => kvp.Key,
                kvp => new string(kvp.Value.Where(chr => !"!'()*".Contains(chr)).ToArray())
            );
            // 序列化参数
            string query = new FormUrlEncodedContent(parameters).ReadAsStringAsync().Result;
            //计算 w_rid
            using MD5 md5 = MD5.Create();
            byte[] hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(query + mixinKey));
            string wbiSign = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            parameters["w_rid"] = wbiSign;
            return parameters;
        }

        /// <summary>
        /// 获取最新的 img_key 和 sub_key
        /// </summary>
        /// <returns></returns>
        private static async Task<(string, string)> GetWbiKeys()
        {
            response ??= await HttpsRequest.GetRequestAsync(BasicUrl.GetWbiKey);
            string imgUrl = (string)response["data"]!["wbi_img"]!["img_url"]!;
            imgUrl = imgUrl.Split("/")[^1].Split(".")[0];
            string subUrl = (string)response["data"]!["wbi_img"]!["sub_url"]!;
            subUrl = subUrl.Split("/")[^1].Split(".")[0];
            return (imgUrl, subUrl);
        }

        /// <summary>
        /// 请求WridAPI
        /// </summary>
        /// <returns></returns>
        public static async Task<string> RequestWridApiAsync(Dictionary<string, object> keyValuePairs) 
        {
            var (imgKey, subKey) = await GetWbiKeys();
            Dictionary<string, string> signedParams = EncWbi(
                parameters: keyValuePairs
                .ToDictionary(kvp => kvp.Key, kvp => kvp.Value?.ToString()),
                imgKey: imgKey,
                subKey: subKey
            );
            return BuildFormUrlEncodedContent(signedParams);
            //return await new FormUrlEncodedContent(signedParams).ReadAsStringAsync();
        }

        static string BuildFormUrlEncodedContent(Dictionary<string, string> parameters)
        {
            // 手动构建查询参数字符串，确保 [] 不被转义
            var sb = new StringBuilder();
            foreach (var param in parameters)
            {
                // 对键和值进行URL编码，但保留[]符号
                sb.Append(Uri.EscapeDataString(param.Key));
                sb.Append("=");
                sb.Append(param.Value);  // 不对 value 进行 URL 编码，假设其格式已符合要求
                sb.Append("&");
            }

            // 去掉最后一个多余的 & 符号
            if (sb.Length > 0)
                sb.Length--; // 删除最后一个 &

            // 返回构建好的字符串
            return sb.ToString();
        }

        /// <summary>
        /// 反向解析WRID参数
        /// </summary>
        /// <param name="query"></param>
        /// <returns></returns>
        public static Dictionary<string, object> ParseQueryParameters(string query)
        {
            if (query.StartsWith('?'))
            {
                query = query[1..];
            }
            Dictionary<string, object> parameters = [];
            foreach (var keyValuePair in query.Split('&'))
            {
                var parts = keyValuePair.Split('=');
                if (parts.Length == 2)
                {
                    var key = Uri.UnescapeDataString(parts[0]);
                    var value = Uri.UnescapeDataString(parts[1]);
                    parameters.Add(key, value);
                }
            }
            return parameters;
        }
    }
}
