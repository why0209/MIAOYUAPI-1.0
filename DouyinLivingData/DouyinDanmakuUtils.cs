using Microsoft.ClearScript.V8;
using System.Security.Cryptography;
using System.Text;

namespace WebApplicationAPI.DouyinLivingData
{
    public class DouyinDanmakuUtils
    {
        /// <summary>
        /// 获取 XmsStub
        /// </summary>
        /// <returns></returns>
        public static string GetResXmsStub(string roomid,string user_uid) 
        {
            Dictionary<string, object> pDy = new()
            {
                { "live_id", "1" },
                { "aid", 6383 },
                { "version_code", 180800 },
                { "webcast_sdk_version", "1.0.14-beta.0" },
                { "room_id", roomid },
                { "sub_room_id", "" },
                { "sub_channel_id", "" },
                { "did_rule", 3 },
                { "user_unique_id", user_uid },
                { "device_platform", "web" },
                { "device_type", "" },
                { "ac", "" },
                { "identity", "audience" }
            };
            return GetXMsStub(pDy);
        }

        /// <summary>
        /// 转换
        /// </summary>
        /// <param name="parameters"></param>
        /// <returns></returns>
        public static string GetXMsStub(Dictionary<string, object> parameters)
        {
            var sigParams = string.Join(",", parameters.Select(kv => $"{kv.Key}={kv.Value}"));
            using var md5 = MD5.Create();
            var hash = md5.ComputeHash(Encoding.UTF8.GetBytes(sigParams));
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }

        /// <summary>
        /// 获取 Signature
        /// </summary>
        /// <param name="X_MS_STUB"></param>
        /// <returns></returns>
        public static string GetSignature(string X_MS_STUB)
        {
            try
            {
                using var engine = new V8ScriptEngine();
                var jsDom = $@"
document = {{}};
window = {{}};
navigator = {{
  'userAgent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36'
}};
".Trim();
                var jsEnc = File.ReadAllText("webmssdk.js");
                var finalJs = jsDom + jsEnc;
                engine.Execute(finalJs);
                var functionCaller = $"get_sign('{X_MS_STUB}')";
                var signature = engine.Evaluate(functionCaller) as string;
                return signature;
            }
            catch (Exception ex)
            {
                LogHelper.Info(ex.Message);
            }
            return "00000000";
        }


        private static readonly Random random = new Random();

        public static string GetUserUniqueId()
        {
            long min = 7300000000000000000;
            long max = 7999999999999999999;
            long randomNumber = min + (long)(random.NextDouble() * (max - min));
            return randomNumber.ToString();
        }
    }
}
