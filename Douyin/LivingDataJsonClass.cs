using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using SqlSugar;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Redis;
using System.Text.RegularExpressions;
using WebApplicationAPI.MySQLData.WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.Douyin
{
    public class LivingDataJsonClass
    {
        /// <summary>
        /// 获取场次信息
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="take">限定取几条</param>
        /// <returns></returns>
        public static async Task<string> GetObtainSession(ulong sign, int take = 10)
        {
            JArray Obtain = JArray.Parse(await MySQLTools.Table.Queryable<Douyin_Living_list>()
                .Where(l => l.Roomid == sign && (l.End_time == 0 || (l.End_time - l.Living_time) > 60))
                .OrderBy("IF(End_time = 0, 1, 0) DESC, End_time DESC")
                .Take(take)
                .ToJsonAsync());
            //遍历
            for (int i = 0; i < Obtain.Count; i++)
            {
                JObject keyValuePairs = Obtain[i] as JObject;
                string ckey = (string)keyValuePairs["Ckey"];
                bool ifdetailsJson = RedisHelper.KeyExists($"{ckey}_os");
                string detailsJson =
                    ifdetailsJson ?
                    RedisHelper.Get($"{ckey}_os") :
                    await GetObtainSessionDetails((string)keyValuePairs["Ckey"]);
                if (!string.IsNullOrEmpty(detailsJson))
                {
                    JArray detailsArray = JArray.Parse(detailsJson);
                    if (detailsArray.Count > 0)
                    {
                        JObject details = detailsArray[0] as JObject;
                        //确认是否正在直播 正在直播不缓存
                        if ((int)Obtain[i]["End_time"] != 0 && !ifdetailsJson)
                        {
                            RedisHelper.Set($"{ckey}_os", detailsJson, 180);
                        }
                        foreach (var property in details.Properties())
                        {
                            keyValuePairs[property.Name] = property.Value;
                        }
                    }
                }
            }
            string Obtains = Obtain.ToString();
            return Obtains;
        }

        /// <summary>
        /// 获取场次详情
        /// </summary>
        /// <param name="ckey"></param>
        /// <returns></returns>
        public static async Task<string> GetObtainSessionDetails(string ckey)
        {
            var queryResult = await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                .Select(t => new
                {
                    //弹幕数
                    DM_Count = SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey).Where(o => o.Type == 1).Count(),
                    //入场数
                    RC_Count = SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey).Where(o => o.Type == 5).Count(),
                    //点赞人数
                    DZ_Count = SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey).Where(o => o.Type == 6).Select(o => SqlFunc.AggregateDistinctCount(o.Uid)),
                    //互动
                    HD_Count = SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey).Where(o => o.Type == 1 || o.Type == 2 || o.Type == 6).Select(o => SqlFunc.AggregateDistinctCount(o.Uid)),
                    //付费礼物个数
                    Gold_Gift_Count = SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey).Where(o => o.Type == 2).Sum(o => o.Gift_Num),
                    //付费礼物金额
                    Gold_Gift_Price = (double)SqlFunc.Subqueryable<Douyin_Living_data>().AS(ckey)
                    .Where(o => o.Type == 2)
                    .Sum(o => o.Gift_Price * SqlFunc.IIF(o.Gift_Num == 0, 1, o.Gift_Num)) / 10,
                })
                .Take(1)
                .ToJsonAsync();
            //表中一条数据也没有
            if (queryResult.Length == 2)
            {
                var obj = new
                {
                    DM_Count = 0,
                    RC_Count = 0,
                    DZ_Count = 0,
                    HD_Count = 0,
                    Gold_Gift_Count = 0,
                    Gold_Gift_Price = 0
                };
                var array = new[] { obj };
                return JsonConvert.SerializeObject(array);
            }
            return queryResult;
        }

        /// <summary>
        /// 获取图表内容数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> GetChartData(ulong sign)
        {
            string getJsonDtata = await GetObtainSession(sign, 20);
            string refJson = string.Empty;
            List<LiveStat> liveStats = JsonConvert.DeserializeObject<List<LiveStat>>(getJsonDtata);
            refJson = JsonConvert.SerializeObject(liveStats
                .OrderByDescending(stat => stat.Living_time)
                .GroupBy(stat => stat.End_time == 0 ? DateTimeOffset.MaxValue : DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Date)
                .Where(group => group.Key == DateTimeOffset.MaxValue || liveStats
                    .Where(stat => stat.End_time != 0)
                    .Select(stat => DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Date)
                    .Distinct()
                    .OrderByDescending(date => date)
                    .Take(5)
                    .Contains(group.Key.Date))
                .Select(group => new LiveStat
                {
                    Ids = group.Max(item => item.Ids),
                    Uname = group.Max(item => item.Uname),
                    Living_time = group.Min(item => item.Living_time),
                    End_time = group.Min(item => item.End_time),
                    Watched = group.Sum(item => item.Watched),
                    FansClub = group.Max(item => item.FansClub),
                    Click = group.Sum(item => item.Click),
                    Share = group.Sum(item => item.Share),
                    Follow = group.Sum(item => item.Follow),
                    DM_Count = group.Sum(item => item.DM_Count),
                    RC_Count = group.Sum(item => item.RC_Count),
                    DZ_Count = group.Sum(item => item.DZ_Count),
                    HD_Count = group.Sum(item => item.HD_Count),
                    Gold_Gift_Count = group.Sum(item => item.Gold_Gift_Count),
                    Gold_Gift_Price = group.Sum(item => item.Gold_Gift_Price),
                    Title = group.Max(item => item.Title),
                    Cover = group.Max(item => item.Cover),
                    Ckey = group.Max(item => item.Ckey),
                    Hours = group.Key == DateTimeOffset.MaxValue ? group.Sum(item => DateTimeOffset.UtcNow.ToUnixTimeSeconds() - item.Living_time) / 3600.0 : group.Sum(item => item.End_time - item.Living_time) / 3600.0,
                    GroupKey = group.Key == DateTimeOffset.MaxValue ? "End_time_0" : group.Key.ToString(),
                    GroupCount = group.Count()
                })
                .OrderByDescending(item => item.GroupKey == "End_time_0" ? DateTimeOffset.MaxValue : DateTimeOffset.Parse(item.GroupKey))
                .ToList(), Formatting.Indented);
            return refJson;
        }

        /// <summary>
        /// 获取生成图表所需数据
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetCreatChartsData(ulong uid)
        {
            string chartsData = await GetChartData(uid);
            List<LiveStat> liveStats = JsonConvert.DeserializeObject<List<LiveStat>>(chartsData);
            liveStats.Reverse();
            int LiveState = liveStats.Last().End_time == 0 ? 0 : 1;
            string pkname = $"{chartsData.GetHashCode()}_{LiveState}_ccd";
            bool ifCcd = RedisHelper.KeyExists(pkname);
            if (LiveState != 0 && ifCcd)
            {
                return RedisHelper.Get(pkname);
            }
            List<string> num = ["product"];
            List<double> optionFans = [-0.5];
            List<int> dmcountArray = [];
            List<int> giftcountArray = [];
            List<int> rccountArray = [];
            List<double> giftPriceArray = [];
            List<int> hdArray = [];
            List<int> kgArray = [];
            List<int> fansClubArray = [];
            List<int> ccapArray = [];
            List<int> pkArray = [];
            List<int> dzArray = [];
            List<int> srArray = [];
            List<int> gzArray = [];
            List<int> dzcountArray = [];
            List<double> lengthArray = [];
            List<string> startTimeArray = [];
            for (int i = 0; i < liveStats.Count; i++)
            {
                dmcountArray.Add(Convert.ToInt32(liveStats[i].DM_Count));
                giftcountArray.Add(Convert.ToInt32(liveStats[i].Gold_Gift_Count));
                rccountArray.Add(Convert.ToInt32(liveStats[i].RC_Count));
                giftPriceArray.Add(Math.Round(liveStats[i].Gold_Gift_Price, 2));
                hdArray.Add(Convert.ToInt32(liveStats[i].HD_Count));
                kgArray.Add(Convert.ToInt32(liveStats[i].Watched));
                srArray.Add(Convert.ToInt32(liveStats[i].Share));
                gzArray.Add(Convert.ToInt32(liveStats[i].Follow));
                if (i > 0)
                {
                    if (liveStats[i].FansClub == 0)
                    {
                        liveStats[i].FansClub = fansClubArray[i - 1];
                    }
                }
                fansClubArray.Add(Convert.ToInt32(liveStats[i].FansClub));
                if (i != 0)
                {
                    optionFans.Add(fansClubArray[i] - fansClubArray[i - 1]);
                }
                dzArray.Add(Convert.ToInt32(liveStats[i].DZ_Count));
                dzcountArray.Add(Convert.ToInt32(liveStats[i].Click));
                lengthArray.Add(Math.Round(liveStats[i].Hours, 2));
                string date = new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds(liveStats[i].Living_time).ToString("yyyy-MM-dd");
                if (liveStats[i].GroupKey == "End_time_0")
                {
                    startTimeArray.Add($"{date} LIVE");
                }
                else if (liveStats[i].GroupCount == 1)
                {
                    startTimeArray.Add(date);
                }
                else
                {
                    startTimeArray.Add($"{date} {liveStats[i].GroupCount}场");
                }
            }
            //计算最大值
            var lastItem = liveStats.Count - 1;
            var ldArray = new List<int>
            {
                Convert.ToInt32(liveStats[lastItem].DM_Count),
                Convert.ToInt32(liveStats[lastItem].Gold_Gift_Price),
                Convert.ToInt32(liveStats[lastItem].Click),
                Convert.ToInt32(liveStats[lastItem].RC_Count),
                Convert.ToInt32(liveStats[lastItem].Gold_Gift_Count),
            };
            int max = (int)Math.Ceiling((decimal)ldArray.Max());
            int ct = max.ToString().Length;
            int unit = 3;
            int cs = (int)Math.Pow(10, (ct - 1) < unit ? ct - 1 : unit);
            int remainder = max % cs;
            int adjustment = remainder == 0 ? 0 : cs - remainder;
            int ldmax = max + adjustment;
            //反转数组
            List<double> option5values = new(optionFans);
            option5values.Reverse();
            List<int> fansClubArrayRe = new(fansClubArray);
            fansClubArrayRe.Reverse();
            List<string> startTimeArrayRe = new(startTimeArray);
            startTimeArrayRe.Reverse();
            string refData = JsonConvert.SerializeObject(new Dictionary<string, object>
            {
                { "num", num },
                { "optionFans", optionFans },
                { "dmcountArray", dmcountArray },
                { "giftcountArray", giftcountArray },
                { "rccountArray", rccountArray },
                { "giftPriceArray", giftPriceArray },
                { "hdArray", hdArray },
                { "kgArray", kgArray },
                { "fansClubArray", fansClubArrayRe },
                { "ccapArray", ccapArray },
                { "pkArray", pkArray },
                { "dzArray", dzArray },
                { "dzcountArray", dzcountArray },
                { "lengthArray", lengthArray },
                { "srArray", srArray },
                { "gzArray", gzArray },
                { "startTimeArray", startTimeArray },
                { "max", ldmax },
                { "maxArray",ldArray},
                { "option5values",option5values },
                { "startTimeArrayRe",startTimeArrayRe }
            });
            if (!ifCcd)
            {
                switch (LiveState)
                {
                    case 0:
                        RedisHelper.Set(pkname, refData, 1);
                        break;
                    default:
                        RedisHelper.Set(pkname, refData, 180);
                        break;
                }
            }
            return refData;
        }

        /// <summary>
        /// 获取频次数据
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetFrequency(
            string ckey,
            bool Living,
            int DMCount = 10,
            int PriceCount = 10,
            int RCCount = 10,
            int GiftCount = 10,
            int DMPCCount = 10)
        {
            //直播标识
            int LiveState = Living ? 0 : 1;
            string rek = $"{ckey}{RCCount}{GiftCount}{DMPCCount}_{LiveState}_cf";
            bool idRek = RedisHelper.KeyExists(rek);
            if (LiveState != 0 && idRek)
            {
                return RedisHelper.Get(rek);
            }
            //弹幕
            JArray dmList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                .Where(it => it.Type == 1)
                .GroupBy(it => new { it.Uid, it.Uname })
                .Select(it => new { it.Uid, it.Uname, Count = SqlFunc.AggregateCount(it.Uid) })
                .OrderBy(it => it.Count, OrderByType.Desc)
                .Take(DMCount)
                .ToJsonAsync());
            //金额
            JArray giftList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                  .Where(it => it.Type == 2)
                  .GroupBy(it => new { it.Uid, it.Uname })
                  .Select(it => new { it.Uid, it.Uname, Pirce = (double)SqlFunc.AggregateSum(it.Gift_Price * SqlFunc.IIF(it.Gift_Num == 0, 1, it.Gift_Num)) / 10 })
                  .OrderBy(it => it.Pirce, OrderByType.Desc)
                  .Take(PriceCount)
                  .ToJsonAsync());
            //入场
            JArray rcList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                  .Where(it => it.Type == 5)
                  .GroupBy(it => new { it.Uid, it.Uname })
                  .Select(it => new { it.Uid, it.Uname, Entry = SqlFunc.AggregateCount(it.Uid) })
                  .OrderBy(it => it.Entry, OrderByType.Desc)
                  .Take(RCCount)
                  .ToJsonAsync());
            //礼物
            JArray jeList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                  .Where(it => it.Type == 2)
                  .GroupBy(it => it.Gift_Name)
                  .Select(it => new
                  {
                      it.Gift_Name,
                      Price = (double)SqlFunc.AggregateSum(
                          it.Gift_Price * SqlFunc.IIF(it.Gift_Num == 0, 1, it.Gift_Num)) / 10
                  })
                  .OrderBy(it => it.Price, OrderByType.Desc)
                  .Take(GiftCount)
                  .ToJsonAsync());
            //弹幕频次
            var dmPcList = await MySQLTools.Live_Table.Queryable<Douyin_Living_data>().AS(ckey)
                .Where(it => it.Type == 1)
                .GroupBy(it => SqlFunc.Floor((it.Time) / (15 * 60)))
                .Select(it => new
                {
                    TimeGroup = SqlFunc.Floor((it.Time) / (15 * 60)),
                    Count = SqlFunc.AggregateCount(it.Uid),
                })
                .OrderBy(it => it.Count, OrderByType.Desc)
                .Take(DMPCCount)
                .ToListAsync();
            var dmPc = dmPcList.Select(x => new
            {
                Date = new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc)
                    .AddSeconds(x.TimeGroup * (15 * 60))
                    .ToString("MM-dd HH:mm"),
                EndDate = new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc)
                    .AddSeconds(x.TimeGroup * (15 * 60) + (15 * 60))
                    .ToString("HH:mm"),
                x.Count
            }).OrderByDescending(x => x.Count).ToList();
            string Obs = new JObject()
            {
                {"Msg",dmList },
                {"Price",giftList },
                {"Inter",rcList },
                {"Gift",jeList },
                {"MsgPC",JArray.Parse(JsonConvert.SerializeObject(dmPc)) }
            }.ToString();
            if (!idRek)
            {
                switch (LiveState)
                {
                    case 0:
                        RedisHelper.Set(rek, Obs, 1);
                        break;
                    default:
                        RedisHelper.Set(rek, Obs, 180);
                        break;
                }
            }
            //返回
            return Obs;
        }

        /// <summary>
        /// 获取列表内个人信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<Douyin_Living_vtbs> GetUserDataAsync(string data) 
        {
            Match GetUrlBef = Regex.Match(data, @"[^/]+$");
            if (GetUrlBef.Success)
            {
                data = GetUrlBef.Value;
            }
            return await MySQLTools.Table.Queryable<Douyin_Living_vtbs>().
                Where(it => 
                it.Uname.Contains(data) || 
                it.Roomid.ToString().Contains(data) || 
                it.SecUid.ToString().Contains(data)).FirstAsync();
        }
    }
}
