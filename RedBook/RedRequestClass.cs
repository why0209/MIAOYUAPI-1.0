using Newtonsoft.Json.Linq;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.RedBook
{
    public class RedRequestClass
    {
        /// <summary>
        /// 获取小红书解析结果（共用）
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetRedBookHybridAsync(string data)
        {
            //解析
            JToken jTokenHybrid = await HttpsRequest.GetRequestAsync(BasicUrl.RedBookRestHybrid, new Dictionary<string, object>()
            {
                {"url", data}
            });
            if (jTokenHybrid["code"]?.ToString() == "200")
            {
                return jTokenHybrid["data"];
            }
            else
            {
                return null;
            }
        }
    }
}
