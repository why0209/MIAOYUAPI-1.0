using Flurl.Http;
using Newtonsoft.Json.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 活动页
    /// </summary>
    public class BiliActivityClass
    {
        /// <summary>
        /// biEFZcvddmE13l6D 活动页
        /// </summary>
        /// <returns></returns>
        public static async Task<List<FollowData>> GetActivityLiveStarJsonAsync() 
        {
            //获取网页信息
            string GetHtmlList = await "https://www.bilibili.com/blackboard/era/biEFZcvddmE13l6D.html".GetStringAsync();
            // 使用Regex进行匹配
            Match GetHtmlMatch = Regex.Match(GetHtmlList, @"window\.__initialState\s*=\s*(\{.*?\});");
            //自定义JObject
            List<FollowData> FollowList = [];
            //获取活动页信息
            Dictionary<string, Dictionary<string, object>> ActivityDic = [];
            JToken GetActivityJson = await BiliTools.GetUserRankingActivityList(15540);
            foreach (var Item in GetActivityJson)
            {
                string uid = Item["uid"].ToString();
                string roomId = Item["roomId"].ToString();
                string liveStatus = Item["liveStatus"].ToString();
                long score = (long)Item["score"];
                ActivityDic[uid] = new Dictionary<string, object>
                {
                    { "roomId", roomId },
                    { "liveStatus", liveStatus },
                    { "score", score }
                };
            }
            if (GetHtmlMatch.Success)
            {
                string JsonData = GetHtmlMatch.Groups[1].Value;
                JToken JJson = JObject.Parse(JsonData)["PcFollowNew"];
                foreach (var Item in JJson)
                {
                    string Uid = Item["uid"].ToString();
                    long Score = 0;
                    bool Living = false;
                    //是否在榜
                    if (ActivityDic.TryGetValue(Uid, out Dictionary<string, object>? value))
                    {
                        Dictionary<string, object> pDy = value;
                        Score = (long)pDy["score"];
                        Living = Convert.ToInt32(pDy["liveStatus"]) == 1;
                    }
                    FollowList.Add(new FollowData((string)Item["uname"], (string)Item["uid"], (string)Item["face"], Score, Living));
                }
                FollowList = [.. FollowList.OrderByDescending(f => f.Score)];
            }
            return FollowList;
        }
    }

    public class FollowData
    {
        public string Uname { get; set; }
        public string Uid { get; set; }
        public string Face { get; set; }
        public long Score { get; set; }
        public bool Living { get; set; }
        public FollowData(string uname, string uid,string face, long score, bool living)
        {
            Uname = uname;
            Uid = uid;
            Face = face;
            Score = score;
            Living = living;
        }
    }
}
