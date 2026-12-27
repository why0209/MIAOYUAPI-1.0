using Newtonsoft.Json.Linq;
using static WebApplicationAPI.BiliBasic.BiliEnum;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// BILI Ranking
    /// </summary>
    public class BiliRankingClassJson
    {
        /// <summary>
        /// 虚拟分区直播热榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliLiveHost() 
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //遍历页数
            int Pn = Pages / 20;
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotAsync(i);
                for (int j = 0; j < jTokenHotList.Count(); j++)
                {
                    JToken jTokenData = jTokenHotList[j];
                    jsonArrayList.Add(new JObject() 
                    {
                        {"uid", jTokenData["uid"]},
                        {"uname", jTokenData["uname"]},
                        {"title", jTokenData["title"]},
                        {"face", jTokenData["face"]},
                        {"online", jTokenData["online"]},
                        {"watched", jTokenData["watched_show"]["num"]},
                        {"user_cover", jTokenData["cover"]},
                        {"key_cover", jTokenData["system_cover"]},
                    });
                }
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 视频热榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BilVideoHost()
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //热榜列表
            JToken jTokenHotList = await BiliTools.GetVideoHotAsync();
            //遍历
            for (int i = 0; i < Pages; i++)
            {
                jsonArrayList.Add(jTokenHotList[i]);
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 主播舰队排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliLiveDailyBoatValueRank()
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_value");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    jsonArrayList.Add(new JObject()
                    {
                        {"uid", jTokenData["uid"]},
                        {"uname", jTokenData["uname"]},
                        {"face", jTokenData["uface"]},
                        {"score", jTokenData["score"]},
                        {"roomid", jTokenData["roomid"]},
                        {"cover", jTokenData["cover"]},
                        {"live_status", jTokenData["liveStatus"]},
                    });
                }
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 船员价值排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliLiveDailyBoatTacketRank() 
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_ticket");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    jsonArrayList.Add(new JObject()
                    {
                        {"uid", jTokenData["uid"]},
                        {"uname", jTokenData["uname"]},
                        {"face", jTokenData["uface"]},
                        {"score", jTokenData["score"]},
                    });
                }
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 船员人数排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliLiveDailyBoatNumberRank()
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_number");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    jsonArrayList.Add(new JObject()
                    {
                        {"uid", jTokenData["uid"]},
                        {"uname", jTokenData["uname"]},
                        {"face", jTokenData["uface"]},
                        {"score", jTokenData["score"]},
                        {"value", ((string)jTokenData["content"]["value"]).Replace(" 人","")},
                        {"roomid", jTokenData["roomid"]},
                        {"cover", jTokenData["cover"]},
                        {"live_status", jTokenData["liveStatus"]},
                    });
                }
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 超能用户排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliLiveFeedingMonthlyRank()
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //遍历页数
            int Pn = Pages / 50;
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotFeedingRankAsync(i);
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    jsonArrayList.Add(new JObject()
                    {
                        {"uid", jTokenData["uid"]},
                        {"uname", jTokenData["uname"]},
                        {"face", jTokenData["face"]},
                        {"score", jTokenData["score"]},
                        {"medal_info", jTokenData["medal_info"]},
                    });
                }
            }
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }
    }
}
