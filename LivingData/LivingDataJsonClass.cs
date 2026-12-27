using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.MySQLData;
using Newtonsoft.Json.Linq;
using SqlSugar;
using Newtonsoft.Json;
using WebApplicationAPI.Request;
using Flurl.Http;
using WebApplicationAPI.Redis;
using System.Globalization;
using Sdcb.SparkDesk;
using System.Text;
using static WebApplicationAPI.LivingData.BlindBoxClass;
using ToolGood.Words;
using System.Diagnostics;
using System.Reflection.Metadata;
using DeepSeek.Core;
using DeepSeek.Core.Models;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 监听
    /// </summary>
    public class LivingDataJsonClass
    {
        /// <summary>
        /// 添加到监听列表
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> AddTolisteningList(string sign)
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //是否超过最大监听数量？
            if (LivingDataMain.Living_list.Count >= LivingDataMain.MaxListenCount)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！超过最大监听数量！");
            }
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！UID错误！");
            }
            //取UID
            ulong Unid = Convert.ToUInt64(Uid);
            //库中是否存在？
            if (LivingDataMain.Living_list.ContainsKey(Unid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！当前UID已存在于列表！");
            }
            //是否有直播间 直播间状态是否正常？
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
            //房间号
            string Roomid = (string)PersonalCard?["room_id"];
            //是否有直播间？
            if (Convert.ToInt32(Roomid) == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！该用户没有直播间！");
            }
            //直播间状态是否正常
            JToken RoomState = await BiliTools.GetRoomState(Roomid);
            if (RoomState == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！获取房间状态失败！");
            }
            //是否隐藏
            if ((bool)RoomState["is_hidden"])
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！房间是隐藏的！");
            }
            //是否上锁
            if ((bool)RoomState["is_locked"])
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！房间是上锁的！");
            }
            //尝试添加
            if (LivingDataMain.Living_list.TryAdd(Unid, 0))
            {
                LogHelper.Info($"BILI {PersonalCard?["info"]?["uname"]}({PersonalCard?["info"]?["uid"]}) 已添加到监听列表");
            }
            else
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！致命错误！");
            }
            //库中也添加
            int UCount = await MySQLTools.Table.Insertable(new Living_vtbs()
            {
                Uid = Unid,
                State = 0,
                Uname = (string)PersonalCard?["info"]?["uname"],
            }).ExecuteCommandAsync();
            if (UCount > 0)
            {
                JArray jArray =
                [
                    new JObject()
                        {
                            {"data",PersonalCard }
                        },
                    ];
                LogHelper.Info($"{Unid} 已添加到库！");
                return basicTools.SetTrueJArray(jArray, JObjectCode.Success, "添加成功！", (string)PersonalCard?["info"]?["uid"]);
            }
            else
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "添加失败！请检查数据库！");
            }
        }

        /// <summary>
        /// 获取指定主包房间内营收排行数据
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetBiggerUserAsync(ulong sign)
        {
            List<string> ckeyDatas = await MySQLTools.Table.Queryable<Living_list>()
                .Where(t => t.Uid == sign)
                .Select(t => t.Ckey)
                .ToListAsync();
            if (ckeyDatas.Count == 0)
            {
                return JsonConvert.SerializeObject(new List<GiftSummary>());
            }
            var unionAllQuery = string.Join(" UNION ALL ", ckeyDatas.ConvertAll(t => $"SELECT Id, Uid, Uname, Gift_Price, Gift_Num, Gift_Type, Type, Time FROM {MySQLTools.Live_Table_Name}.{t}"));
            string finalQuery = $@"
WITH CombinedData AS (
    {unionAllQuery}
),
RankedData AS (
    SELECT 
        Id, 
        Uid, 
        Uname, 
        Gift_Price, 
        Gift_Num, 
        Gift_Type, 
        Type, 
        ROW_NUMBER() OVER (PARTITION BY Uid ORDER BY Id DESC) AS rn
    FROM CombinedData
    WHERE (Type = 2 AND Gift_Type = 'gold') OR Type = 3 OR Type = 4
)
SELECT 
    Uid, 
    (SELECT Uname FROM RankedData WHERE Uid = rd.Uid AND rn = 1) AS Uname,
    SUM(Gift_Price * Gift_Num) / 1000 AS Total_Gift_Value
FROM RankedData AS rd
WHERE rn = 1 OR (Type = 2 AND Gift_Type = 'gold') OR Type = 3 OR Type = 4
GROUP BY Uid
ORDER BY Total_Gift_Value DESC
LIMIT 1000;";
            //string finalQuery = $@"
            //    WITH FilteredTable AS (
            //    SELECT Id, Uid, Uname, Gift_Price, Gift_Num, (Gift_Price * Gift_Num) AS TotalGift, Time
            //    FROM ({unionAllQuery}) AS MergedTable
            //    WHERE (Type = 2 AND Gift_Type = 'gold') OR Type = 3 OR Type = 4
            //),
            //MaxTimeTable AS (
            //    SELECT Uid, MAX(Time) AS MaxTime
            //    FROM FilteredTable
            //    GROUP BY Uid
            //),
            //MaxTimeUnameTable AS (
            //    SELECT f.Uid, f.Uname
            //    FROM FilteredTable f
            //    JOIN MaxTimeTable m ON f.Uid = m.Uid AND f.Time = m.MaxTime
            //)
            //SELECT 
            //    f.Uid,
            //    SUM(f.TotalGift) / 1000 AS TotalGiftValue,
            //    m.Uname
            //FROM FilteredTable f
            //JOIN MaxTimeUnameTable m ON f.Uid = m.Uid
            //GROUP BY f.Uid, m.Uname
            //HAVING SUM(f.TotalGift) / 1000 >= 50
            //ORDER BY TotalGiftValue DESC
            //LIMIT 1000";
            //            string finalQuery = $@"
            //WITH FilteredTable AS (
            //    SELECT 
            //        Id, 
            //        Uid, 
            //        Uname, 
            //        Gift_Type,
            //        Gift_Price, 
            //        Gift_Num, 
            //        (Gift_Price * Gift_Num) AS TotalGift, 
            //        Time
            //    FROM 
            //        ({unionAllQuery}) AS Filtered
            //    WHERE 
            //        (Type = 2 AND Gift_Type = 'gold') OR Type = 3 OR Type = 4
            //),
            //-- 汇总每个 Uid 和 Time 的所有礼物金额，确保每个时间点的金额只计算一次
            //DistinctTimeTable AS (
            //    SELECT 
            //        Uid, 
            //        Time, 
            //        SUM(TotalGift) AS TotalGiftPerTime
            //    FROM 
            //        FilteredTable
            //    GROUP BY 
            //        Uid, Time
            //),
            //-- 获取每个用户的最新时间
            //MaxTimeTable AS (
            //    SELECT 
            //        Uid, 
            //        MAX(Time) AS MaxTime
            //    FROM 
            //        DistinctTimeTable
            //    GROUP BY 
            //        Uid
            //),
            //-- 获取最新时间对应的用户名
            //MaxTimeUnameTable AS (
            //    SELECT 
            //        f.Uid, 
            //        f.Uname
            //    FROM 
            //        FilteredTable f
            //    JOIN 
            //        MaxTimeTable m ON f.Uid = m.Uid AND f.Time = m.MaxTime
            //)
            //SELECT Uid, SUM(TotalGiftPerTime) / 1000 AS TotalGiftSum, Uname
            //FROM (
            //    SELECT Uid, TotalGiftValue AS TotalGiftPerTime, Uname
            //    FROM (
            //        -- 子查询用于获取每个用户的礼物总金额和用户名，并按金额排序
            //        SELECT 
            //            d.Uid,
            //            d.TotalGiftPerTime AS TotalGiftValue,
            //            m.Uname
            //        FROM 
            //            DistinctTimeTable d
            //        JOIN 
            //            MaxTimeUnameTable m ON d.Uid = m.Uid
            //        ORDER BY 
            //            TotalGiftValue DESC
            //    ) AS LimitedTable
            //    GROUP BY Uid, Uname, TotalGiftValue
            //) AS GroupedTable
            //GROUP BY Uid, Uname
            //ORDER BY TotalGiftSum DESC;
            //LIMIT 1000";
            List<GiftSummary> results = await MySQLTools.Table.Ado.SqlQueryAsync<GiftSummary>(finalQuery);
            return JsonConvert.SerializeObject(results);
        }

        /// <summary>
        /// 获取指定主包房间内入场/弹幕排行数据
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetBiggerIntoMsgUserAsync(ulong sign, int type)
        {
            List<string> ckeyDatas = await MySQLTools.Table.Queryable<Living_list>()
                    .Where(t => t.Uid == sign)
                    .Select(t => t.Ckey)
                    .ToListAsync();
            if (ckeyDatas.Count == 0)
            {
                return JsonConvert.SerializeObject(new List<UserCountSummary>());
            }
            var unionAllQuery = string.Join(" UNION ALL ", ckeyDatas.ConvertAll(t => $"SELECT Id, Uid, Uname, Type, Time FROM {MySQLTools.Live_Table_Name}.{t}"));
            string finalQuery = $@"
WITH FilteredTable AS (
    SELECT Uid, Uname, Time
    FROM ({unionAllQuery}) AS MergedTable
    WHERE Type = {type}
),
LatestUnameTable AS (
    SELECT F.Uid, F.Uname, F.Time,
           ROW_NUMBER() OVER (PARTITION BY F.Uid ORDER BY F.Time DESC) AS rn
    FROM FilteredTable F
),
CountTable AS (
    SELECT Uid, COUNT(*) AS Count
    FROM FilteredTable
    GROUP BY Uid
    HAVING COUNT(*) > 2
)
SELECT 
    L.Uid,
    L.Uname,
    C.Count
FROM LatestUnameTable L
JOIN CountTable C ON L.Uid = C.Uid
WHERE L.rn = 1
ORDER BY C.Count DESC
LIMIT 1000";
            List<UserCountSummary> results = await MySQLTools.Table.Ado.SqlQueryAsync<UserCountSummary>(finalQuery);
            return JsonConvert.SerializeObject(results);
        }

        /// <summary>
        /// 入场/弹幕排行数据结果类
        /// </summary>
        public class UserCountSummary
        {
            public ulong Uid { get; set; }
            public string Uname { get; set; }
            public int Count { get; set; }
        }

        /// <summary>
        /// 营收排行数据结果类
        /// </summary>
        public class GiftSummary
        {
            public string Uid { get; set; }
            public decimal Total_Gift_Value { get; set; }
            public string Uname { get; set; }
        }

        /// <summary>
        /// 获取主包盲盒排行电池/盈亏比排行 盲盒详情
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetVtbBlindBoxListMore(string sign = "0")
        {
            ulong Uid = Convert.ToUInt64(sign);
            //条件
            string We = string.Empty;
            //是否加条件？
            if (Uid != 0)
            {
                We = "WHERE\n" +
"	Vtb_Uid = " + sign + " \n";
            }
            string Bx = "SELECT\n" +
"	lbb.Vtb_Uid,\n" +
"	MAX( lbb.Vtb_Uname ) AS Vtb_Uname,\n" +
"	(\n" +
"	SUM( lbb.BlindBox_Gift_Price ) - SUM( lbb.BlindBox_Price )) / 1000 AS YK_Price,\n" +
"	(\n" +
"	SUM( lbb.BlindBox_Gift_Price ) - SUM( lbb.BlindBox_Price )) / SUM( lbb.BlindBox_Gift_Price ) AS YK_B,\n" +
"	(\n" +
"	SELECT\n" +
"		GROUP_CONCAT( Detailed_Info SEPARATOR '; ' ) \n" +
"	FROM\n" +
"		(\n" +
"		SELECT\n" +
"			CONCAT( bb.BlindBox_Name, ': ', ( SUM( bb.BlindBox_Gift_Price ) - SUM( bb.BlindBox_Price )) / 1000 ) AS Detailed_Info \n" +
"		FROM\n" +
"			`living_blind_box` bb \n" +
"		WHERE\n" +
"			bb.Vtb_Uid = lbb.Vtb_Uid \n" +
"		GROUP BY\n" +
"			bb.BlindBox_Name \n" +
"		) AS SubQuery \n" +
"	) AS Detailed_MHYK \n" +
"FROM\n" +
"	`living_blind_box` lbb \n" + We +
"GROUP BY\n" +
"	lbb.Vtb_Uid \n" +
"ORDER BY\n" +
"	YK_Price DESC;";
            return JsonConvert.SerializeObject(await MySQLTools.Table.Ado.GetDataTableAsync(Bx));
        }

        /// <summary>
        /// 获取用户礼物详情
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetUserGiftList(ulong vtb, ulong user)
        {
            List<string> ckeyDatas = await MySQLTools.Table.Queryable<Living_list>()
                .Where(t => t.Uid == vtb)
                .Select(t => t.Ckey)
                .ToListAsync();
            if (ckeyDatas.Count == 0)
            {
                return JsonConvert.SerializeObject(new List<UserGiftSummary>());
            }
            var unionAllQuery = string.Join(" UNION ALL ", ckeyDatas.ConvertAll(t => $"SELECT Id, Uid, Gift_Price, Gift_Num, Gift_Type, Gift_Name, Time, Type FROM {MySQLTools.Live_Table_Name}.{t}"));
            string finalQuery = $@"
WITH FilteredTable AS (
    SELECT
        Id,
        Uid,
        Gift_Price,
        Gift_Num,
        COALESCE(Gift_Name, 'SuperChat') AS Gift_Name,
        Time,
        (Gift_Price * Gift_Num) AS TotalGift
    FROM
        ({unionAllQuery}) AS MergedTable
    WHERE
        (Type = 2 AND Gift_Type = 'gold') OR Type = 3 OR Type = 4
)
SELECT
    Uid,
    Gift_Name,
    Gift_Num,
    Time,
    TotalGift / 1000 AS TotalGiftValue
FROM
    FilteredTable
WHERE
    Uid = {user}
ORDER BY
    Time DESC";
            List<UserGiftSummary> results = await MySQLTools.Table.Ado.SqlQueryAsync<UserGiftSummary>(finalQuery);
            return JsonConvert.SerializeObject(results);
        }

        /// <summary>
        /// 用户营收排行数据结果类
        /// </summary>
        public class UserGiftSummary
        {
            public string Uid { get; set; }
            public decimal TotalGiftValue { get; set; }
            public string Gift_Name { get; set; }
            public string Gift_Num { get; set; }
            public long Time { get; set; }
        }

        /// <summary>
        /// 获取用户盲盒详情
        /// </summary>
        /// <param name="vtb">VTB UID</param>
        /// <param name="user">用户 UID</param>
        /// <returns></returns>

        public static async Task<string> GetUserDetailsBlindBoxList(ulong vtb, ulong user)
        {
            return await MySQLTools.Table.Queryable<Living_blind_box>()
                .Where(t => t.Vtb_Uid == vtb && t.User_Uid == user)
                .Select(t => new
                {
                    t.BlindBox_Name,
                    BlindBox_Price = (double)t.BlindBox_Price / 1000 * t.BlindBox_Gift_Count,
                    t.BlindBox_Gift_Name,
                    BlindBox_Gift_Price = (double)t.BlindBox_Gift_Price / 1000 * t.BlindBox_Gift_Count,
                    t.User_Uid,
                    t.User_Uname,
                    t.Time,
                    Count = t.BlindBox_Gift_Count, // 直接使用 t.BlindBox_Gift_Count
                    Price = (double)((t.BlindBox_Gift_Price * t.BlindBox_Gift_Count)
                         - (t.BlindBox_Price * t.BlindBox_Gift_Count)) / 1000
                })
                .OrderBy(lbb => lbb.Time, OrderByType.Desc)
                .ToJsonAsync();
        }

        /// <summary>
        /// 获取主包所在用户盲盒排行电池/盈亏比排行
        /// </summary>
        /// <returns></returns>

        public static async Task<string> GetUserBlindBoxList(ulong sign)
        {
            var Blind_Box = MySQLTools.Table.Queryable<Living_blind_box>()
                .Where(it => it.Vtb_Uid == sign)
                .GroupBy(lbb => lbb.User_Uid)
                .Select(lbb => new
                {
                    lbb.User_Uid,
                    User_Uname = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(le => le.User_Uid == lbb.User_Uid)
                    .OrderByDesc(le => le.Id)
                    .Select(le => le.User_Uname),
                    MH_Count = SqlFunc.AggregateSum(lbb.BlindBox_Gift_Count),
                    YK_Price = (double)(SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count)
                    - SqlFunc.AggregateSum(lbb.BlindBox_Price * lbb.BlindBox_Gift_Count)) / 1000,
                    YK_B = (double)(SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count)
                    - SqlFunc.AggregateSum(lbb.BlindBox_Price * lbb.BlindBox_Gift_Count)) / SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count),
                    Max_Profit_BlindBoxName = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.User_Uid == lbb.User_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderByDesc(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => bb.BlindBox_Name),
                    Max_Profit = (double)SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.User_Uid == lbb.User_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderByDesc(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                         - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count)) / 1000,
                    Min_Profit_BlindBoxName = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.User_Uid == lbb.User_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderBy(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => bb.BlindBox_Name),
                    Min_Profit = (double)SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.User_Uid == lbb.User_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderBy(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                       - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count)) / 1000
                })
                .OrderBy(lbb => lbb.YK_Price, OrderByType.Desc);
            return await Blind_Box.ToJsonAsync();
        }

        /// <summary>
        /// 获取全站庆会列表
        /// </summary>
        /// <returns></returns>
        public static async Task<JArray> GetPartyDataList()
        {
            string initialResponse = await GetLivePartyDataAsync(1, 1);
            int totalCount = (int)JToken.Parse(initialResponse)["data"]["total"];
            string fullResponse = await GetLivePartyDataAsync(1, totalCount);
            JArray listData = (JArray)JToken.Parse(fullResponse)["data"]["list"];
            return listData;
            static async Task<string> GetLivePartyDataAsync(int page, int pageSize)
            {
                return await BasicUrl.LivePartyData
                    .WithHeader("Content-Type", "application/json")
                    .SetQueryParams(new Dictionary<string, object>
                    {
                        { "page", page },
                        { "page_size", pageSize }
                    })
                    .GetStringAsync();
            }
        }

        /// <summary>
        /// 获取全站庆祝会详细信息
        /// </summary>
        /// <returns></returns>
        public static async Task<(Dictionary<string, Dictionary<string, List<JToken>>>, int)> GetPartyStateList()
        {
            JArray partyData = await GetPartyDataList();
            var mainGroupedData = partyData
                .OfType<JObject>()
                .GroupBy(item => item["party_name"].ToString())
                .ToDictionary(
                    group => group.Key,
                    group => group
                        .GroupBy(item => GetFirstLetter(item["room_info"]["name"].ToString()))
                        .ToDictionary(
                            letterGroup => letterGroup.Key,
                            letterGroup => letterGroup
                                .OrderBy(item => (long)item["party_date"])
                                .Select(item => new
                                {
                                    uid = (long)item["room_info"]["uid"],
                                    party_date = (long)item["party_date"],
                                    live_status = (int)item["room_info"]["live_status"],
                                    name = item["room_info"]["name"].ToString()
                                })
                                .ToList()
                        )
                );

            return (mainGroupedData.ToDictionary(
                partyGroup => partyGroup.Key,
                partyGroup => partyGroup.Value
                    .OrderBy(letterGroup => letterGroup.Key == "#" ? 1 : 0) // #排在最后
                    .ThenBy(letterGroup => letterGroup.Key) // 其他字母正常排序
                    .ToDictionary(
                        letterGroup => letterGroup.Key,
                        letterGroup => letterGroup.Value.Select(item =>
                        {
                            var userInfo = new JObject
                            {
                                ["uid"] = item.uid,
                                ["party_date"] = item.party_date,
                                ["live_status"] = item.live_status
                            };
                            return new JProperty(item.name, userInfo);
                        }).ToList<JToken>()
                    )
            ), partyData.Count);
            static string GetFirstLetter(string name)
            {
                char firstChar = name[0];
                if (WordsHelper.HasChinese(firstChar.ToString()))
                {
                    string pinyin = WordsHelper.GetFirstPinyin(firstChar.ToString());
                    return char.ToUpper(pinyin[0]).ToString();
                }
                else if (char.IsLetter(firstChar) && char.IsAscii(firstChar))
                {
                    return char.ToUpper(firstChar).ToString();
                }
                return "#";
            }
        }

        /// <summary>
        /// 获取主包所在用户盲盒开出礼物排行
        /// </summary>
        /// <returns></returns>

        public static async Task<string> GetUserBlindBoxGiftList(ulong sign, string ckey)
        {
            var Blind_Box = MySQLTools.Table.Queryable<Living_blind_box>();
            if (string.IsNullOrEmpty(ckey))
            {
                Blind_Box = Blind_Box.Where(it => it.Vtb_Uid == sign);
            }
            else
            {
                Blind_Box = Blind_Box.Where(it => it.Ckey == ckey);
            }
            var Bx = await Blind_Box
                .GroupBy(lbb => new { lbb.User_Uid, lbb.BlindBox_Gift_Name })
                .Select(lbb => new
                {
                    lbb.User_Uid,
                    User_Uname = SqlFunc.Subqueryable<Living_blind_box>().Where(le => le.User_Uid == lbb.User_Uid).OrderByDesc(le => le.Id).Select(le => le.User_Uname),
                    lbb.BlindBox_Gift_Name,
                    Count = SqlFunc.AggregateSum(lbb.BlindBox_Gift_Count),
                })
                .OrderBy(lbb => lbb.Count, OrderByType.Desc)
                .ToListAsync();
            var Bxd = Bx
                .GroupBy(x => x.User_Uid)
                .Select(g => new
                {
                    User_Uid = g.Key,
                    g.First().User_Uname,
                    GF_Count = g.Sum(x => x.Count),
                    GF_Type = string.Join("|", g.Select(x => x.BlindBox_Gift_Name).Distinct()),
                    GF_Type_Count = string.Join("|",
                        g.GroupBy(x => x.BlindBox_Gift_Name)
                         .Select(bg => bg.Sum(b => b.Count)))
                });
            //Console.WriteLine(JsonConvert.SerializeObject(Bxd, Formatting.Indented));
            return JsonConvert.SerializeObject(Bxd);
        }

        /// <summary>
        /// 获取主包所在用户盲盒排行电池/盈亏比排行
        /// </summary>
        /// <returns></returns>

        public static async Task<string> GetUserBlindBoxCountList(ulong sign, string ckey)
        {
            var Blind_Box = MySQLTools.Table.Queryable<Living_blind_box>();
            if (string.IsNullOrEmpty(ckey))
            {
                Blind_Box = Blind_Box.Where(it => it.Vtb_Uid == sign);
            }
            else
            {
                Blind_Box = Blind_Box.Where(it => it.Ckey == ckey);
            }
            var Bx = await Blind_Box
                .GroupBy(lbb => new { lbb.User_Uid, lbb.BlindBox_Name })
                .Select(lbb => new
                {
                    lbb.User_Uid,
                    User_Uname = SqlFunc.Subqueryable<Living_blind_box>().Where(le => le.User_Uid == lbb.User_Uid).OrderByDesc(le => le.Id).Select(le => le.User_Uname),
                    lbb.BlindBox_Name,
                    Count = SqlFunc.AggregateSum(lbb.BlindBox_Gift_Count),
                })
                .OrderBy(lbb => lbb.Count, OrderByType.Desc)
                .ToListAsync();
            var Bxd = Bx
                .GroupBy(x => x.User_Uid)
                .Select(g => new
                {
                    User_Uid = g.Key,
                    g.First().User_Uname, // 直接取第一条的用户名
                    MH_Count = g.Sum(x => x.Count), // 确保字段名是 Count
                    MH_Type = string.Join("|", g.Select(x => x.BlindBox_Name).Distinct()), // 去重
                    MH_Type_Count = string.Join("|",
                        g.GroupBy(x => x.BlindBox_Name)
                         .Select(bg => bg.Sum(b => b.Count))) // 按盲盒类型分组后求和
                });
            //Console.WriteLine(JsonConvert.SerializeObject(Bxd, Formatting.Indented));
            return JsonConvert.SerializeObject(Bxd);
        }

        /// <summary>
        /// 获取主包盲盒排行电池/盈亏比排行
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetVtbBlindBoxList(string sign = "0", string type = "", string ckey = "")
        {
            ulong Uid = Convert.ToUInt64(sign);
            var Blind_Box = MySQLTools.Table.Queryable<Living_blind_box>();
            if (Uid != 0)
            {
                if (string.IsNullOrEmpty(ckey))
                {
                    Blind_Box = Blind_Box.Where(it => it.Vtb_Uid == Uid);
                }
                else
                {
                    Blind_Box = Blind_Box.Where(it => it.Ckey == ckey);
                }
            }
            var Bx = Blind_Box
                .GroupBy(lbb => lbb.Vtb_Uid)
                .Select(lbb => new
                {
                    lbb.Vtb_Uid,
                    Vtb_Uname = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(le => le.Vtb_Uid == lbb.Vtb_Uid)
                    .OrderByDesc(le => le.Id)
                    .Select(le => le.Vtb_Uname),
                    MH_Count = SqlFunc.AggregateSum(lbb.BlindBox_Gift_Count),
                    YK_Price = (double)(SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(lbb.BlindBox_Price * lbb.BlindBox_Gift_Count)) / 1000,
                    YK_B = (double)(SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count) - SqlFunc.AggregateSum(lbb.BlindBox_Price * lbb.BlindBox_Gift_Count)) / SqlFunc.AggregateSum(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count),
                    Max_Profit_BlindBoxName = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.Vtb_Uid == lbb.Vtb_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderByDesc(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                         - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count)).Select(bb => bb.BlindBox_Name),
                    Max_Profit = (double)SqlFunc.Subqueryable<Living_blind_box>().Where(bb => bb.Vtb_Uid == lbb.Vtb_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderByDesc(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                         - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                         - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count)) / 1000,
                    Min_Profit_BlindBoxName = SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.Vtb_Uid == lbb.Vtb_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderBy(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                       - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => bb.BlindBox_Name),
                    Min_Profit = (double)SqlFunc.Subqueryable<Living_blind_box>()
                    .Where(bb => bb.Vtb_Uid == lbb.Vtb_Uid)
                    .GroupBy(bb => bb.BlindBox_Name)
                    .OrderBy(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                       - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count))
                    .Select(bb => SqlFunc.AggregateSum(bb.BlindBox_Gift_Price * bb.BlindBox_Gift_Count)
                       - SqlFunc.AggregateSum(bb.BlindBox_Price * bb.BlindBox_Gift_Count)) / 1000
                });

            //排序依据
            switch (type)
            {
                //盈电池 升序
                case "1":
                    Bx.OrderBy(lbb => lbb.YK_Price, OrderByType.Asc);
                    break;

                //盈亏比 降序
                case "2":
                    Bx.OrderBy(lbb => lbb.YK_B, OrderByType.Desc);
                    break;
                //盈亏比 升序
                case "3":
                    Bx.OrderBy(lbb => lbb.YK_B, OrderByType.Asc);
                    break;

                //数量 降序
                case "4":
                    Bx.OrderBy(lbb => lbb.MH_Count, OrderByType.Desc);
                    break;
                //数量 升序
                case "5":
                    Bx.OrderBy(lbb => lbb.MH_Count, OrderByType.Asc);
                    break;

                //盈盲盒 金额降序
                case "6":
                    Bx.OrderBy(lbb => lbb.Max_Profit, OrderByType.Desc);
                    break;
                //盈盲盒 金额升序
                case "7":
                    Bx.OrderBy(lbb => lbb.Max_Profit, OrderByType.Asc);
                    break;

                //亏盲盒 金额降序
                case "8":
                    Bx.OrderBy(lbb => lbb.Min_Profit, OrderByType.Desc);
                    break;
                //亏盲盒 金额升序
                case "9":
                    Bx.OrderBy(lbb => lbb.Min_Profit, OrderByType.Asc);
                    break;

                //默认盈电池 降序
                default:
                    Bx.OrderBy(lbb => lbb.YK_Price, OrderByType.Desc);
                    break;
            }
            return await Bx.ToJsonAsync();
        }

        /// <summary>
        /// 获取全金额统计
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetFullAmountRanking(ulong sign, bool Living, string ckey)
        {
            int LiveState = Living ? 0 : 1;
            string rek = $"{sign}_{LiveState}_{ckey}_ac";
            bool idRek = RedisHelper.KeyExists(rek);
            if (LiveState != 0 && idRek)
            {
                return RedisHelper.Get(rek);
            }
            JToken PirceAmount = JToken.Parse(await GetObtainSession(sign, 10000));
            int PirceAmountCount = PirceAmount.Count();
            //获取首次时间戳
            long FirstTime = (long)PirceAmount[0]["Living_time"];
            DateTime DataT = ToDateTime(FirstTime);
            //初始化变量
            double MonthPrice = 0, WeekPrice = 0, AllPrice = 0;
            Calendar calendar = CultureInfo.CurrentCulture.Calendar;
            //当前周数
            int currentWeek = calendar.GetWeekOfYear(DataT, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
            for (int i = 0; i < PirceAmountCount; i++)
            {
                double Price = (double)PirceAmount[i]["Gold_Gift_Price"];
                //总营收
                AllPrice += Price;
                //每个营收的数据
                DateTime cData = ToDateTime((long)PirceAmount[i]["Living_time"]);
                //获取月份
                if ((cData.Year == DataT.Year) && (cData.Month == DataT.Month))
                {
                    MonthPrice += Price;
                }
                //获取周
                int timestampWeek = calendar.GetWeekOfYear(cData, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
                if ((cData.Year == DataT.Year) && (timestampWeek == currentWeek))
                {
                    WeekPrice += Price;
                }
            }
            string SendText = JToken.FromObject(new
            {
                Week = WeekPrice,
                Month = MonthPrice,
                All = AllPrice,
                OnMonth = DataT.Month,
                OnWeek = currentWeek
            }).ToString();
            if (!idRek)
            {
                switch (LiveState)
                {
                    case 0:
                        RedisHelper.Set(rek, SendText, 1);
                        break;
                    default:
                        RedisHelper.Set(rek, SendText, 5);
                        break;
                }
            }
            return SendText;
        }

        /// <summary>
        /// 时间戳转DataTime
        /// </summary>
        /// <param name="Time"></param>
        /// <returns></returns>
        public static DateTime ToDateTime(long Time)
        {
            return DateTimeOffset.FromUnixTimeSeconds(Time).ToOffset(TimeSpan.FromHours(8)).DateTime;
        }

        /// <summary>
        /// 超长替换
        /// </summary>
        /// <param name="input"></param>
        /// <param name="length"></param>
        /// <returns></returns>
        public static List<string> SplitString(string input, int length = 25)
        {
            int totalParts = (input.Length + length - 1) / length;
            var result = new List<string>(totalParts);
            for (int i = 0; i < input.Length; i += length)
            {
                result.Add(input.Substring(i, Math.Min(length, input.Length - i)));
            }
            return result;
        }

        /// <summary>
        /// 获取场次信息
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="take">限定取几条</param>
        /// <returns></returns>
        public static async Task<string> GetObtainSession(ulong sign, int take = 2)
        {
            JArray Obtain = JArray.Parse(await MySQLTools.Table.Queryable<Living_list, Living_blind_box, Living_room_event>((l, b, e) => new object[]{
                JoinType.Left, l.Ckey == b.Ckey && l.Uid == sign,
                JoinType.Left, l.Ckey == e.Ckey
            })
                .Where(l => l.Uid == sign && (l.End_time == 0 || (l.End_time - l.Living_time) > 60))
                .OrderBy("IF(l.End_time = 0, 1, 0) DESC, l.End_time DESC")
                .Take(take)
                .GroupBy((l, b, e) => new
                {
                    l.Uid,
                    l.Uname,
                    l.Living_time,
                    l.End_time,
                    l.Watched,
                    l.FansClub,
                    l.Fans,
                    l.Rank,
                    l.PK,
                    l.Online,
                    l.Cap_Count,
                    l.Share,
                    l.CrewBack,
                    l.Click,
                    l.User_Click,
                    l.Title,
                    l.Cover,
                    l.Frame,
                    l.Flag,
                    l.Ckey
                })
                .Select((l, b, e) => new
                {
                    l.Uid,
                    l.Uname,
                    l.Living_time,
                    l.End_time,
                    l.Watched,
                    l.FansClub,
                    l.Fans,
                    l.Rank,
                    l.PK,
                    l.Online,
                    l.Cap_Count,
                    l.Share,
                    l.CrewBack,
                    l.Click,
                    l.User_Click,
                    l.Title,
                    l.Cover,
                    l.Frame,
                    l.Flag,
                    l.Ckey,
                    //盲盒
                    BoxGift = SqlFunc.AggregateSum(b.BlindBox_Gift_Price) / 1000,
                    BoxPrice = SqlFunc.AggregateSum(b.BlindBox_Price) / 1000,
                    BoxYk = (SqlFunc.AggregateSum(b.BlindBox_Gift_Price) - SqlFunc.AggregateSum(b.BlindBox_Price)) / (SqlFunc.AggregateSum(b.BlindBox_Price) * 1.0),
                    BoxYkAll = SqlFunc.Subqueryable<Living_blind_box>()
                                   .Where(b => b.Vtb_Uid == l.Uid)
                                   .Select(b => (SqlFunc.AggregateSum(b.BlindBox_Gift_Price) - SqlFunc.AggregateSum(b.BlindBox_Price)) / (SqlFunc.AggregateSum(b.BlindBox_Price) * 1.0)),
                    //房间事件
                    Warrning_Text = SqlFunc.Subqueryable<Living_room_event>()
                                    .Where(le => le.Ckey == l.Ckey && le.Type == 2)
                                    .OrderByDesc(le => le.Time)
                                    .Select(le => le.Text),
                    //场次禁言
                    Block_Count = SqlFunc.Subqueryable<Living_room_event>()
                                    .Where(le => le.Ckey == l.Ckey && le.Type == 1)
                                    .Count()
                })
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
                        if ((int)Obtain[i]["End_time"] != 0 && !ifdetailsJson && (int)Obtain[i]["Flag"] == 0 &&
                            MySQLTools.Live_Table.DbMaintenance.IsAnyTable(ckey, false))
                        {
                            RedisHelper.Set($"{ckey}_os", detailsJson, 5);
                        }
                        foreach (var property in details.Properties())
                        {
                            keyValuePairs[property.Name] = property.Value;
                        }
                    }
                }
            }
            for (int i = 0; i < Obtain.Count; i++)
            {
                JObject item = Obtain[i] as JObject;
                var requiredFields = new Dictionary<string, JToken>
                {
                    ["DM_Count"] = 0,
                    ["RC_Count"] = 0,
                    ["SC_Count"] = 0,
                    ["CAP_Count"] = 0,
                    ["HD_Count"] = 0,
                    ["CY_Count"] = 0,
                    ["TD_Count"] = 0,
                    ["ZD_Count"] = 0,
                    ["MH_CY_Count"] = 0,
                    ["MH_ZD_Count"] = 0,
                    ["MH_TD_Count"] = 0,
                    ["YC_CY_Count"] = 0,
                    ["YC_TD_Count"] = 0,
                    ["YC_ZD_Count"] = 0,
                    ["Gold_Gift_Count"] = 0,
                    ["Free_Gift_Count"] = 0,
                    ["Gold_Gift_Price"] = 0
                };
                foreach (var field in requiredFields)
                {
                    if (!item.ContainsKey(field.Key))
                    {
                        item[field.Key] = field.Value;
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
            //判断表是否存在
            if (!MySQLTools.Live_Table.DbMaintenance.IsAnyTable(ckey, false))
            {
                var obj = new
                {
                    DM_Count = 0,
                    RC_Count = 0,
                    SC_Count = 0,
                    CAP_Count = 0,
                    HD_Count = 0,
                    CY_Count = 0,
                    TD_Count = 0,
                    ZD_Count = 0,
                    MH_CY_Count = 0,
                    MH_ZD_Count = 0,
                    MH_TD_Count = 0,
                    YC_CY_Count = 0,
                    YC_TD_Count = 0,
                    YC_ZD_Count = 0,
                    Gold_Gift_Count = 0,
                    Free_Gift_Count = 0,
                    Gold_Gift_Price = 0
                };
                var array = new[] { obj };
                return JsonConvert.SerializeObject(array);
            }
            var queryResult = await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
                .Select(t => new
                {
                    //弹幕数
                    DM_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 1).Count(),
                    //入场数
                    RC_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 5).Count(),
                    //SC数量
                    SC_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 4).Count(),
                    //上舰数量
                    CAP_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Price != 50000 &&
                           ((o.Gift_Name == "舰长" && o.Gift_Price >= 138000) ||
                            (o.Gift_Name == "提督" && o.Gift_Price >= 1598000) ||
                            (o.Gift_Name == "总督" && o.Gift_Price >= 15998000)))
                    .Sum(o => o.Gift_Num),
                    //互动人数
                    HD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 1 || o.Type == 2 || o.Type == 3 || o.Type == 4).Select(o => SqlFunc.AggregateDistinctCount(o.Uid)),
                    //舰船分类
                    //舰长
                    CY_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "舰长" && o.Gift_Price != 50000).Sum(o => o.Gift_Num),
                    //提督
                    TD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "提督" && o.Gift_Price != 50000).Sum(o => o.Gift_Num),
                    //总督
                    ZD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "总督" && o.Gift_Price != 50000).Sum(o => o.Gift_Num),
                    //盲盒舰船
                    MH_CY_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "舰长" && o.Gift_Price == 50000).Sum(o => o.Gift_Num),
                    //盲盒提督
                    MH_TD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "提督" && o.Gift_Price == 50000).Sum(o => o.Gift_Num),
                    //盲盒总督
                    MH_ZD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 3 && o.Gift_Name == "总督" && o.Gift_Price == 50000).Sum(o => o.Gift_Num),
                    //异常舰船
                    YC_CY_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey)
                    .Where(o => o.Type == 3 && o.Gift_Name == "舰长" && o.Gift_Price < 138000 && o.Gift_Price != 50000)
                    .Sum(o => o.Gift_Num),
                    //异常提督
                    YC_TD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey)
                    .Where(o => o.Type == 3 && o.Gift_Name == "提督" && o.Gift_Price < 1598000 && o.Gift_Price != 50000)
                    .Sum(o => o.Gift_Num),
                    //异常总督
                    YC_ZD_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey)
                    .Where(o => o.Type == 3 && o.Gift_Name == "总督" && o.Gift_Price < 15998000 && o.Gift_Price != 50000)
                    .Sum(o => o.Gift_Num),
                    //付费礼物数量
                    Gold_Gift_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 2 && o.Gift_Type == "gold" || o.Type == 3 || o.Type == 4).Sum(o => o.Gift_Num),
                    //免费礼物数量
                    Free_Gift_Count = SqlFunc.Subqueryable<Living_data>().AS(ckey).Where(o => o.Type == 2 && o.Gift_Type == "silver").Sum(o => o.Gift_Num),
                    //付费礼物金额
                    Gold_Gift_Price = (double)SqlFunc.Subqueryable<Living_data>().AS(ckey)
                    .Where(o => o.Type == 2 && o.Gift_Type == "gold" || o.Type == 3 || o.Type == 4)
                    .Sum(o => o.Gift_Price * SqlFunc.IIF(o.Gift_Num == 0, 1, o.Gift_Num)) / 1000,
                })
                .Take(1)
                .ToJsonAsync();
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
                    Uid = group.Max(item => item.Uid),
                    Uname = group.Max(item => item.Uname),
                    Living_time = group.Min(item => item.Living_time),
                    End_time = group.Min(item => item.End_time),
                    Watched = group.Sum(item => item.Watched),
                    FansClub = group.Max(item => item.FansClub),
                    Fans = group.Max(item => item.Fans),
                    Rank = group.Max(item => item.Rank),
                    PK = group.Sum(item => item.PK),
                    Online = group.Max(item => item.Online),
                    Cap_Count = group.Max(item => item.Cap_Count),
                    Share = group.Max(item => item.Share),
                    CrewBack = group.Sum(item => item.CrewBack),
                    Click = group.Sum(item => item.Click),
                    User_Click = group.Sum(item => item.User_Click),
                    Title = group.Max(item => item.Title),
                    Cover = group.Max(item => item.Cover),
                    Frame = group.Max(item => item.Frame),
                    Ckey = group.Max(item => item.Ckey),
                    BoxGift = group.Sum(item => item.BoxGift),
                    BoxPrice = group.Sum(item => item.BoxPrice),
                    BoxYk = group.Sum(item => item.BoxYk),
                    Warrning_Text = group.Max(item => item.Warrning_Text),
                    Block_Count = group.Sum(item => item.Block_Count),
                    DM_Count = group.Sum(item => item.DM_Count),
                    RC_Count = group.Sum(item => item.RC_Count),
                    SC_Count = group.Sum(item => item.SC_Count),
                    CAP_Count = group.Sum(item => item.CAP_Count),
                    HD_Count = group.Sum(item => item.HD_Count),
                    CY_Count = group.Sum(item => item.CY_Count),
                    TD_Count = group.Sum(item => item.TD_Count),
                    ZD_Count = group.Sum(item => item.ZD_Count),
                    Gold_Gift_Count = group.Sum(item => item.Gold_Gift_Count),
                    Gold_Gift_Price = group.Sum(item => item.Gold_Gift_Price),
                    Free_Gift_Count = group.Sum(item => item.Free_Gift_Count),
                    Hours = group.Key == DateTimeOffset.MaxValue ? group.Sum(item => DateTimeOffset.UtcNow.ToUnixTimeSeconds() - item.Living_time) / 3600.0 : group.Sum(item => item.End_time - item.Living_time) / 3600.0,
                    GroupKey = group.Key == DateTimeOffset.MaxValue ? "End_time_0" : group.Key.ToString(),
                    GroupCount = group.Count()
                })
                .OrderByDescending(item => item.GroupKey == "End_time_0" ? DateTimeOffset.MaxValue : DateTimeOffset.Parse(item.GroupKey))
                .ToList(), Formatting.Indented);
            return refJson;
        }

        /// <summary>
        /// 获取词云数据
        /// </summary>
        /// <param name="ckey"></param>
        /// <returns></returns>
        public static async Task<string> GetWords(string ckey)
        {
            List<string> TextList = await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey).
                Where(t => t.Type == 1 || t.Type == 4).Select(t => t.Text).ToListAsync();
            var mergedText = string.Join(" ", TextList);
            var jsonResult = JsonConvert.SerializeObject(new { Text = mergedText });
            return jsonResult;
        }

        /// <summary>
        /// 监听列表用户信息
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> LiveUserList(string sign)
        {
            //取UID
            ulong Unid = Convert.ToUInt64(sign);
            //监听列表信息
            return await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).ToJsonAsync();
        }

        /// <summary>
        /// 获取全部直播状态列表
        /// </summary>
        /// <returns></returns>
        public static async Task<JObject> GetAllLiveStateList()
        {
            JObject GetVtbsData = JObject.Parse(await GetLiveStateList());
            var groupedData = new Dictionary<string, List<KeyValuePair<string, long>>>();
            var specialGroup = new List<KeyValuePair<string, long>>();
            foreach (var entry in GetVtbsData.Properties())
            {
                string uname = entry.Value["uname"].ToString();
                long uid = (long)entry.Value["uid"];
                char firstChar = uname[0];
                if (WordsHelper.HasChinese(firstChar.ToString()))
                {
                    string pinyin = WordsHelper.GetFirstPinyin(firstChar.ToString());
                    char firstLetter = char.ToUpper(pinyin[0]);
                    AddToGroup(groupedData, firstLetter.ToString(), uname, uid);
                }
                else if (char.IsLetter(firstChar) && char.IsAscii(firstChar))
                {
                    char firstLetter = char.ToUpper(firstChar);
                    AddToGroup(groupedData, firstLetter.ToString(), uname, uid);
                }
                else
                {
                    specialGroup.Add(new KeyValuePair<string, long>(uname, uid));
                }
            }
            foreach (var group in groupedData)
            {
                groupedData[group.Key] = [.. group.Value.OrderBy(x => x.Value)];
            }
            specialGroup = [.. specialGroup.OrderBy(x => x.Value)];
            var result = new JObject();
            foreach (var group in groupedData.OrderBy(g => g.Key))
            {
                var groupObject = new JObject();
                foreach (var unameUid in group.Value)
                {
                    groupObject[unameUid.Key] = unameUid.Value;
                }

                result[group.Key] = groupObject;
            }
            if (specialGroup.Count != 0)
            {
                var specialObject = new JObject();
                foreach (var unameUid in specialGroup)
                {
                    specialObject[unameUid.Key] = unameUid.Value;
                }
                result["#"] = specialObject;
            }
            return result;
        }
        static void AddToGroup(Dictionary<string, List<KeyValuePair<string, long>>> groupedData, string key, string uname, long uid)
        {
            if (!groupedData.TryGetValue(key, out List<KeyValuePair<string, long>>? value))
            {
                value = [];
                groupedData[key] = value;
            }
            value.Add(new KeyValuePair<string, long>(uname, uid));
        }


        /// <summary>
        /// 获取直播状态列表
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetLiveStateList()
        {
            List<ulong> Living_refesh = [];
            //构造请求体
            foreach (var item in LivingDataMain.Living_list)
            {
                if (item.Value == 0)
                {
                    Living_refesh.Add(item.Key);
                }
            }
            //请求
            var Result = await BasicUrl.BiliGetStatus
                .WithHeader("Content-Type", "application/json")
                .PostJsonAsync(new Dictionary<string, object>
            {
                { "uids", Living_refesh }
            });
            string pDt = await Result.GetStringAsync();
            //返回
            return JToken.Parse(pDt)["data"].ToString();
        }

        /// <summary>
        /// 盲盒详情图表数据
        /// </summary>
        /// <param name="uid"></param>
        /// <returns></returns>
        public static async Task<string> GetBlindBoxChartsData(ulong uid = 0)
        {
            Dictionary<string, object> pDy = [];
            BasicTools basicTools = new();
            // 获取数据库中的所有数据
            var allMain = MySQLTools.Table.Queryable<Living_blind_box>();
            if (uid != 0)
            {
                allMain.Where(t => t.Vtb_Uid == uid);
            }
            var allData = await allMain.Select(lbb => new
            {
                lbb.Time,
                BlindBox_Gift_Price = (double)(lbb.BlindBox_Gift_Price * lbb.BlindBox_Gift_Count),
                BlindBox_Price = (double)(lbb.BlindBox_Price * lbb.BlindBox_Gift_Count),
                lbb.BlindBox_Name,
                lbb.BlindBox_Gift_Name,
                BlindBox_Count = lbb.BlindBox_Gift_Count
            }).ToListAsync();
            var Blind_Box_Profit_All = new
            {
                Total_Gift_Price = allData.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                Total_Price = allData.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                Profit_Amount = (allData.Sum(x => (double)x.BlindBox_Gift_Price) - allData.Sum(x => (double)x.BlindBox_Price)) / 1000, // 总盈亏金额
                Profit_Ratio = allData.Sum(x => (double)x.BlindBox_Price) > 0 ?
                    (allData.Sum(x => (double)x.BlindBox_Gift_Price) - allData.Sum(x => (double)x.BlindBox_Price)) / allData.Sum(x => (double)x.BlindBox_Price) : 0, // 盈亏比
                BlindBox_Count = allData.Sum(x => x.BlindBox_Count)
            };
            pDy.Add("Main", Blind_Box_Profit_All);
            // 基于获取到的数据进行分组和统计计算
            var Blind_Box_Profit = allData
                .GroupBy(lbb => lbb.BlindBox_Name) // 按盲盒种类分组
                .Select(group => new
                {
                    BlindBox_Name = group.Key, // 盲盒种类
                    Total_Gift_Price = group.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                    Total_Price = group.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                    Profit_Amount = (group.Sum(x => (double)x.BlindBox_Gift_Price) - group.Sum(x => (double)x.BlindBox_Price)) / 1000, // 盈亏金额
                    Profit_Ratio = group.Sum(x => (double)x.BlindBox_Price) > 0 ?
                                    (group.Sum(x => (double)x.BlindBox_Gift_Price) - group.Sum(x => (double)x.BlindBox_Price)) / group.Sum(x => (double)x.BlindBox_Price) : 0, // 盈亏比
                    BlindBox_Count = group.Sum(x => x.BlindBox_Count),
                    // 按礼物名称分组，统计每个礼物的数量
                    Gifts = group
                        .GroupBy(x => x.BlindBox_Gift_Name) // 按礼物名称分组
                        .Select(giftGroup => new
                        {
                            Gift_Name = giftGroup.Key, // 礼物名称
                            Gift_Count = giftGroup.Sum(x => x.BlindBox_Count), // 该礼物开出的数量
                            Total_Gift_Amount = (double)giftGroup.Sum(x => x.BlindBox_Gift_Price) / 1000
                        })
                        .OrderByDescending(g => g.Total_Gift_Amount) // 按礼物开出次数降序排列
                        .ToList(),
                });
            var Blind_Box_Profit_S = Blind_Box_Profit
                 .OrderByDescending(x => x.Profit_Amount) // 按盈亏金额降序排列
                 .ToList(); // 将结果转换为列表
            pDy.Add("Profit_Main", Blind_Box_Profit_S);
            //Console.WriteLine(JToken.FromObject(Blind_Box_Profit_S).ToString());
            List<string> Blind_Name = Blind_Box_Profit_S.Select(x => x.BlindBox_Name[..2]).ToList();
            List<double> Profit_Amount = Blind_Box_Profit_S.Select(x => x.Profit_Amount).ToList();
            //数量排序
            List<int> Profit_Count = Blind_Box_Profit
                .OrderByDescending(x => x.BlindBox_Count)
                .ToList()
                .Select(x => x.BlindBox_Count).ToList();
            List<string> Profit_Name_Count = Blind_Box_Profit
                .OrderByDescending(x => x.BlindBox_Count)
                .ToList()
                .Select(x => x.BlindBox_Name[..2]).ToList();
            pDy.Add("Blind_Name", Blind_Name);
            pDy.Add("Profit_Amount", Profit_Amount);
            pDy.Add("Blind_Name_Count", Profit_Name_Count);
            pDy.Add("Profit_Count", Profit_Count);
            List<string> Gift_Name = Blind_Box_Profit_S.First().Gifts.Select(x => $"{x.Gift_Name} x {basicTools.SplitNumber(x.Gift_Count)}").Reverse().ToList();
            var Gift_Team = Blind_Box_Profit_S.First().Gifts.Select(x => new
            {
                name = x.Gift_Name,
                value = x.Total_Gift_Amount
            }).Reverse().ToList();
            //盲盒盈亏比分布
            var Gift_Profit_Ratio = Blind_Box_Profit_S.Select(x => new
            {
                name = x.BlindBox_Name,
                value = x.Profit_Ratio
            }).Reverse().ToList();
            pDy.Add("Gift_Profit_Ratio", Gift_Profit_Ratio);
            //盲盒投入分布
            var Gift_Profit_Push = Blind_Box_Profit_S.Select(x => new
            {
                name = x.BlindBox_Name,
                value = x.Total_Price
            }).Reverse().ToList();
            pDy.Add("Gift_Profit_Push", Gift_Profit_Push);
            List<double> Gift_Price = Blind_Box_Profit_S.First().Gifts.Select(x => x.Total_Gift_Amount).Reverse().ToList();
            //大盘相关
            pDy.Add("Gift_Name", Gift_Name);
            pDy.Add("Gift_Team", Gift_Team);
            pDy.Add("Gift_Price", Gift_Price);
            //大盘日期走势
            var maxTimeStampMain = MySQLTools.Table.Queryable<Living_blind_box>();
            if (uid != 0)
            {
                maxTimeStampMain.Where(t => t.Vtb_Uid == uid);
            }
            var maxTimeStamp = maxTimeStampMain
                .Max(lbb => lbb.Time);
            DateTimeOffset maxDate = DateTimeOffset.FromUnixTimeSeconds((long)maxTimeStamp).ToOffset(TimeSpan.FromHours(8));
            var rawData = allData
                .Where(x => x.Time >= maxTimeStamp - 10 * 24 * 60 * 60) // 过滤出最近10天的数据（秒级时间戳）
                .ToList();
            List<DailyStatistics> dailyStatistics = rawData
                .GroupBy(x => DateTimeOffset.FromUnixTimeSeconds((long)x.Time).ToOffset(TimeSpan.FromHours(8)).Date) // 先按日期分组
                .Select(dateGroup => new DailyStatistics
                {
                    Date = dateGroup.Key,
                    TotalProfitAmount = (dateGroup.Sum(x => (double)x.BlindBox_Gift_Price) - dateGroup.Sum(x => (double)x.BlindBox_Price)) / 1000,
                    BlindBoxGroups = dateGroup
                        .GroupBy(x => x.BlindBox_Name)
                        .Select(blindBoxGroup => new BlindBoxGroup
                        {
                            BlindBox_Name = blindBoxGroup.Key,
                            Total_Gift_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                            Total_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                            Profit_Amount = (blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) - blindBoxGroup.Sum(x => (double)x.BlindBox_Price)) / 1000, // 盈亏金额
                            BlindBox_Count = blindBoxGroup.Count(),
                        })
                        .OrderByDescending(blindBoxStat => blindBoxStat.Profit_Amount)
                        .ToList()
                })
                .OrderByDescending(stat => stat.Date)
                .Take(10)
                .ToList();
            List<string> Blinds_Days = dailyStatistics.Select(x => x.Date.ToString("yyyy-MM-dd")).Reverse().ToList();
            List<double> Blinds_Days_Price = dailyStatistics.Select(x => x.TotalProfitAmount).Reverse().ToList();
            List<string> Blinds_Days_Price_L = dailyStatistics.Select(x => $" + {x.BlindBoxGroups.First().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.First().Profit_Amount)}").Reverse().ToList();
            List<string> Blinds_Days_Price_A = dailyStatistics.Select(x => $" - {x.BlindBoxGroups.Last().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.Last().Profit_Amount)}").Reverse().ToList();
            pDy.Add("Blinds_Days", Blinds_Days);
            pDy.Add("Blinds_Days_Price", Blinds_Days_Price);
            pDy.Add("Blinds_Days_Price_L", Blinds_Days_Price_L);
            pDy.Add("Blinds_Days_Price_A", Blinds_Days_Price_A);
            //大盘周走势
            List<WeeklyStatistics> weeklyStatistics = allData
                .GroupBy(x =>
                {
                    var dateTime = DateTimeOffset.FromUnixTimeSeconds((long)x.Time).ToOffset(TimeSpan.FromHours(8)).Date;
                    var calendar = CultureInfo.InvariantCulture.Calendar;
                    int weekOfYear = calendar.GetWeekOfYear(dateTime, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                    int year = dateTime.Year;
                    return new { Year = year, WeekOfYear = weekOfYear };
                })
                .Select(weekGroup => new WeeklyStatistics
                {
                    Year = weekGroup.Key.Year,
                    WeekOfYear = weekGroup.Key.WeekOfYear,
                    TotalProfitAmount = (weekGroup.Sum(x => (double)x.BlindBox_Gift_Price) - weekGroup.Sum(x => (double)x.BlindBox_Price)) / 1000,
                    BlindBoxGroups = weekGroup
                        .GroupBy(x => x.BlindBox_Name)
                        .Select(blindBoxGroup => new BlindBoxGroup
                        {
                            BlindBox_Name = blindBoxGroup.Key,
                            Total_Gift_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                            Total_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                            Profit_Amount = (blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) - blindBoxGroup.Sum(x => (double)x.BlindBox_Price)) / 1000, // 盈亏金额
                            BlindBox_Count = blindBoxGroup.Count()
                        })
                        .OrderBy(blindBoxStat => blindBoxStat.BlindBox_Name)
                        .ToList()
                })
                .OrderByDescending(stat => stat.Year)
                .ThenByDescending(stat => stat.WeekOfYear)
                .Take(10)
                .ToList();
            List<string> Blinds_Weeks = weeklyStatistics.Select(x => $"{x.Year} - {x.WeekOfYear} 周").Reverse().ToList();
            List<double> Blinds_Weeks_Price = weeklyStatistics.Select(x => x.TotalProfitAmount).Reverse().ToList();
            List<string> Blinds_Weeks_Price_L = weeklyStatistics.Select(x => $" + {x.BlindBoxGroups.First().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.First().Profit_Amount)}").Reverse().ToList();
            List<string> Blinds_Weeks_Price_A = weeklyStatistics.Select(x => $" - {x.BlindBoxGroups.Last().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.Last().Profit_Amount)}").Reverse().ToList();
            pDy.Add("Blinds_Weeks", Blinds_Weeks);
            pDy.Add("Blinds_Weeks_Price", Blinds_Weeks_Price);
            pDy.Add("Blinds_Weeks_Price_L", Blinds_Weeks_Price_L);
            pDy.Add("Blinds_Weeks_Price_A", Blinds_Weeks_Price_A);
            //大盘月走势
            List<MonthlyStatistics> monthlyStatistics = allData
                .GroupBy(x => new
                {
                    DateTimeOffset.FromUnixTimeSeconds((long)x.Time).ToOffset(TimeSpan.FromHours(8)).Year,
                    DateTimeOffset.FromUnixTimeSeconds((long)x.Time).ToOffset(TimeSpan.FromHours(8)).Month
                })
                .Select(monthGroup => new MonthlyStatistics
                {
                    Year = monthGroup.Key.Year,
                    Month = monthGroup.Key.Month,
                    TotalProfitAmount = (monthGroup.Sum(x => (double)x.BlindBox_Gift_Price) - monthGroup.Sum(x => (double)x.BlindBox_Price)) / 1000,
                    BlindBoxGroups = monthGroup
                        .GroupBy(x => x.BlindBox_Name)
                        .Select(blindBoxGroup => new BlindBoxGroup
                        {
                            BlindBox_Name = blindBoxGroup.Key,
                            Total_Gift_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                            Total_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                            Profit_Amount = (blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) - blindBoxGroup.Sum(x => (double)x.BlindBox_Price)) / 1000, // 盈亏金额
                            BlindBox_Count = blindBoxGroup.Count()
                        })
                        .OrderBy(blindBoxStat => blindBoxStat.BlindBox_Name)
                        .ToList()
                })
                .OrderByDescending(stat => stat.Year)
                .ThenByDescending(stat => stat.Month)
                .Take(10)
                .ToList();
            List<string> Blinds_Months = monthlyStatistics.Select(x => $"{x.Year} - {x.Month} 月").Reverse().ToList();
            List<double> Blinds_Months_Price = monthlyStatistics.Select(x => x.TotalProfitAmount).Reverse().ToList();
            List<string> Blinds_Months_Price_L = monthlyStatistics.Select(x => $" + {x.BlindBoxGroups.First().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.First().Profit_Amount)}").Reverse().ToList();
            List<string> Blinds_Months_Price_A = monthlyStatistics.Select(x => $" - {x.BlindBoxGroups.Last().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.Last().Profit_Amount)}").Reverse().ToList();
            pDy.Add("Blinds_Months", Blinds_Months);
            pDy.Add("Blinds_Months_Price", Blinds_Months_Price);
            pDy.Add("Blinds_Months_Price_L", Blinds_Months_Price_L);
            pDy.Add("Blinds_Months_Price_A", Blinds_Months_Price_A);
            //大盘年走势
            List<YearlyStatistics> yearlyStatistics = allData
                .GroupBy(x => DateTimeOffset.FromUnixTimeSeconds((long)x.Time).ToOffset(TimeSpan.FromHours(8)).Year) // 按年份分组
                .Select(yearGroup => new YearlyStatistics
                {
                    Year = yearGroup.Key, // 年份
                    TotalProfitAmount = (yearGroup.Sum(x => (double)x.BlindBox_Gift_Price) - yearGroup.Sum(x => (double)x.BlindBox_Price)) / 1000,
                    BlindBoxGroups = yearGroup
                        .GroupBy(x => x.BlindBox_Name) // 在每个年份内按盲盒种类分组
                        .Select(blindBoxGroup => new BlindBoxGroup
                        {
                            BlindBox_Name = blindBoxGroup.Key, // 盲盒种类
                            Total_Gift_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) / 1000, // 总收益金额
                            Total_Price = blindBoxGroup.Sum(x => (double)x.BlindBox_Price) / 1000, // 总投入金额
                            Profit_Amount = (blindBoxGroup.Sum(x => (double)x.BlindBox_Gift_Price) - blindBoxGroup.Sum(x => (double)x.BlindBox_Price)) / 1000, // 盈亏金额
                            BlindBox_Count = blindBoxGroup.Count() // 该种类盲盒的数量
                        })
                        .OrderBy(blindBoxStat => blindBoxStat.BlindBox_Name) // 对盲盒种类进行排序（可选）
                        .ToList()
                })
                .OrderByDescending(stat => stat.Year) // 按年份降序排列
                .Take(10)
                .ToList(); // 将结果转换为列表
            List<string> Blinds_Years = yearlyStatistics.Select(x => $"{x.Year}").Reverse().ToList();
            List<double> Blinds_Years_Price = yearlyStatistics.Select(x => x.TotalProfitAmount).Reverse().ToList();
            List<string> Blinds_Years_Price_L = yearlyStatistics.Select(x => $" + {x.BlindBoxGroups.First().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.First().Profit_Amount)}").Reverse().ToList();
            List<string> Blinds_Years_Price_A = yearlyStatistics.Select(x => $" - {x.BlindBoxGroups.Last().BlindBox_Name[..2]} {basicTools.SplitNumber(x.BlindBoxGroups.Last().Profit_Amount)}").Reverse().ToList();
            pDy.Add("Blinds_Years", Blinds_Years);
            pDy.Add("Blinds_Years_Price", Blinds_Years_Price);
            pDy.Add("Blinds_Years_Price_L", Blinds_Years_Price_L);
            pDy.Add("Blinds_Years_Price_A", Blinds_Years_Price_A);
            //分盲盒走势 10日
            GenerateBlindBoxTrend(dailyStatistics, Blind_Name, pDy, dailyStatistics => dailyStatistics.BlindBoxGroups, "Another_Days_Blind");
            //分盲盒走势 周
            GenerateBlindBoxTrend(weeklyStatistics, Blind_Name, pDy, weeklyStatistics => weeklyStatistics.BlindBoxGroups, "Another_Week_Blind");
            //分盲盒走势 月
            GenerateBlindBoxTrend(monthlyStatistics, Blind_Name, pDy, monthlyStatistics => monthlyStatistics.BlindBoxGroups, "Another_Month_Blind");
            //分盲盒走势 年
            GenerateBlindBoxTrend(yearlyStatistics, Blind_Name, pDy, yearlyStatistics => yearlyStatistics.BlindBoxGroups, "Another_Year_Blind");
            return JToken.FromObject(pDy).ToString();
        }

        public static void GenerateBlindBoxTrend<T>(
            List<T> statistics,
            List<string> blindNames,
            Dictionary<string, object> pDy,
            Func<T, List<BlindBoxGroup>> getBlindBoxGroups,
            string resultKey = "BlindBox_Trend")
        {
            var blindBoxTrend = new List<Dictionary<string, object>>();
            blindNames.ForEach(blindName =>
            {
                var profitAmounts = statistics.Select(stat =>
                {
                    var matchingBlindBox = getBlindBoxGroups(stat).FirstOrDefault(blindBox => blindBox.BlindBox_Name[..2] == blindName);
                    return matchingBlindBox?.Profit_Amount ?? 0;
                }).Reverse().ToList();
                if (!profitAmounts.All(amount => amount == 0))
                {
                    var entry = new Dictionary<string, object>
                    {
                        { "name", blindName },
                        { "data", profitAmounts }
                    };
                    blindBoxTrend.Add(entry);
                }
            });
            pDy.Add(resultKey, blindBoxTrend);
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
            List<int> sccountArray = [];
            List<int> upcapArray = [];
            List<int> upallcapArray = [];
            List<int> hdArray = [];
            List<int> kgArray = [];
            List<int> fansClubArray = [];
            List<int> fansArray = [];
            List<int> ccapArray = [];
            List<int> pkArray = [];
            List<int> onlineArray = [];
            List<int> shareArray = [];
            List<int> dzArray = [];
            List<int> dzcountArray = [];
            List<double> lengthArray = [];
            List<double> mhpArray = [];
            List<double> mhgArray = [];
            List<string> startTimeArray = [];
            for (int i = 0; i < liveStats.Count; i++)
            {
                dmcountArray.Add(Convert.ToInt32(liveStats[i].DM_Count));
                giftcountArray.Add(Convert.ToInt32(liveStats[i].Gold_Gift_Count));
                rccountArray.Add(Convert.ToInt32(liveStats[i].RC_Count));
                giftPriceArray.Add(Math.Round(liveStats[i].Gold_Gift_Price, 2));
                sccountArray.Add(Convert.ToInt32(liveStats[i].SC_Count));
                upcapArray.Add(Convert.ToInt32(liveStats[i].CAP_Count));
                upallcapArray.Add(Convert.ToInt32(liveStats[i].Cap_Count));
                hdArray.Add(Convert.ToInt32(liveStats[i].HD_Count));
                kgArray.Add(Convert.ToInt32(liveStats[i].Watched));
                if (i > 0)
                {
                    if (liveStats[i].FansClub == 0)
                    {
                        liveStats[i].FansClub = fansClubArray[i - 1];
                    }
                    if (liveStats[i].Fans == 0)
                    {
                        liveStats[i].Fans = fansArray[i - 1];
                    }
                }
                fansClubArray.Add(Convert.ToInt32(liveStats[i].FansClub));
                fansArray.Add(Convert.ToInt32(liveStats[i].Fans));
                if (i != 0)
                {
                    optionFans.Add(fansArray[i] - fansArray[i - 1]);
                }
                ccapArray.Add(Convert.ToInt32(liveStats[i].CrewBack));
                pkArray.Add(Convert.ToInt32(liveStats[i].PK));
                shareArray.Add(Convert.ToInt32(liveStats[i].Share));
                onlineArray.Add(Convert.ToInt32(liveStats[i].Online));
                dzArray.Add(Convert.ToInt32(liveStats[i].User_Click));
                dzcountArray.Add(Convert.ToInt32(liveStats[i].Click));
                lengthArray.Add(Math.Round(liveStats[i].Hours, 2));
                mhpArray.Add(liveStats[i].BoxPrice);
                mhgArray.Add(liveStats[i].BoxGift);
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
            List<int> fansArrayRe = new(fansArray);
            fansArrayRe.Reverse();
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
                { "sccountArray", sccountArray },
                { "upcapArray", upcapArray },
                { "upallcapArray", upallcapArray },
                { "hdArray", hdArray },
                { "kgArray", kgArray },
                { "fansClubArray", fansClubArrayRe },
                { "fansArray", fansArrayRe },
                { "ccapArray", ccapArray },
                { "pkArray", pkArray },
                { "onlineArray", onlineArray },
                { "shareArray", shareArray },
                { "dzArray", dzArray },
                { "dzcountArray", dzcountArray },
                { "lengthArray", lengthArray },
                { "mhpArray", mhpArray },
                { "mhgArray", mhgArray },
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
                        RedisHelper.Set(pkname, refData, 5);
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
            JArray dmList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
                .Where(it => it.Type == 1)
                .GroupBy(it => new { it.Uid, it.Uname })
                .Select(it => new { it.Uid, it.Uname, Count = SqlFunc.AggregateCount(it.Uid) })
                .OrderBy(it => it.Count, OrderByType.Desc)
                .Take(DMCount)
                .ToJsonAsync());
            //金额
            JArray giftList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
                  .Where(it => (it.Type == 2 && it.Gift_Type == "gold") || it.Type == 4 || it.Type == 3)
                  .GroupBy(it => new { it.Uid, it.Uname })
                  .Select(it => new { it.Uid, it.Uname, Pirce = (double)SqlFunc.AggregateSum(it.Gift_Price * SqlFunc.IIF(it.Gift_Num == 0, 1, it.Gift_Num)) / 1000 })
                  .OrderBy(it => it.Pirce, OrderByType.Desc)
                  .Take(PriceCount)
                  .ToJsonAsync());
            //入场
            JArray rcList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
                  .Where(it => it.Type == 5)
                  .GroupBy(it => new { it.Uid, it.Uname })
                  .Select(it => new { it.Uid, it.Uname, Entry = SqlFunc.AggregateCount(it.Uid) })
                  .OrderBy(it => it.Entry, OrderByType.Desc)
                  .Take(RCCount)
                  .ToJsonAsync());
            //礼物
            var dataList = await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
                .Where(it => (it.Type == 2 && it.Gift_Type == "gold") || it.Type == 4 || it.Type == 3)
                .Select(it => new
                {
                    //GiftName = SqlFunc.IIF(it.Type == 3 && it.Gift_Price == 50000,
                    //                       "盲盒" + SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name),
                    //                       SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name)),
                    GiftName = SqlFunc.IF(it.Type == 3 && it.Gift_Price == 50000)
                    .Return("盲盒" + SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name))
                    .ElseIF(it.Type == 3 && it.Gift_Price != 50000 &&
                            ((it.Gift_Name == "舰长" && it.Gift_Price < 138000) ||
                             (it.Gift_Name == "提督" && it.Gift_Price < 1598000) ||
                             (it.Gift_Name == "总督" && it.Gift_Price < 15998000)))
                    .Return("折扣" + SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name))
                    .End(SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name)),
                    GiftPrice = it.Gift_Price,
                    GiftNum = SqlFunc.IIF(it.Gift_Num == 0, 1, it.Gift_Num)
                })
                .ToListAsync();
            var groupedResult = dataList
                .GroupBy(item => item.GiftName)
                .Select(g => new
                {
                    Gift_Name = g.Key,
                    Price = g.Sum(x => x.GiftPrice * x.GiftNum) / 1000.0
                })
                .OrderByDescending(x => x.Price)
                .Take(GiftCount)
                .ToList();
            JArray jeList = JArray.FromObject(groupedResult);
            //JArray jeList = JArray.Parse(await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
            //      .Where(it => (it.Type == 2 && it.Gift_Type == "gold") || it.Type == 4 || it.Type == 3)
            //      .GroupBy(it => it.Gift_Name)
            //      .Select(it => new
            //      {
            //          Gift_Name = SqlFunc.IIF(SqlFunc.IsNullOrEmpty(it.Gift_Name), "SuperChat", it.Gift_Name),
            //          Price = (double)SqlFunc.AggregateSum(
            //              it.Gift_Price * SqlFunc.IIF(it.Gift_Num == 0, 1, it.Gift_Num)) / 1000
            //      })
            //      .OrderBy(it => it.Price, OrderByType.Desc)
            //      .Take(GiftCount)
            //      .ToJsonAsync());
            //弹幕频次
            var dmPcList = await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey)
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
                        RedisHelper.Set(rek, Obs, 5);
                        break;
                }
            }
            //返回
            return Obs;
        }

        /// <summary>
        /// 从监听列表移出
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> RemoveFormlisteningList(string sign)
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "移出失败！UID错误！");
            }
            //取UID
            ulong Unid = Convert.ToUInt64(Uid);
            //是否存在于库列表
            if (!LivingDataMain.Living_list.ContainsKey(Unid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "移出失败！当前UID已不存在于列表！");
            }
            //移除
            if (LivingDataMain.Living_list.Remove(Unid, out int State))
            {
                //停止线程 存在与否交给Task判断
                LivingDataMain.StopTask(Unid, $"BILI {Unid} 已被用户移出监听列表并停止录制！");
            }
            else
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "移出失败！致命错误！");
            }
            //从库中移除
            if (await MySQLTools.Table.Deleteable<Living_vtbs>().Where(t => t.Uid == Unid).ExecuteCommandHasChangeAsync())
            {
                LogHelper.Info($"{Unid} 已从库中移除！");
                return basicTools.SetTrueJArray(null, JObjectCode.Success, "移出成功！", Unid.ToString());
            }
            else
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "移出失败！请检查数据库！");
            }
        }

        /// <summary>
        /// 获取列表内个人信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<string> GetUserDataAsync(string data)
        {
            return await MySQLTools.Table.Queryable<Living_list>()
                .Where(it =>
                    it.Uname.Contains(data) ||
                    it.Uid.ToString().Contains(data))
                .OrderByDescending(it => it.Id)
                .Select(it => it.Uid.ToString())
                .FirstAsync();
        }

        private static readonly TimeSpan DayStart = new(6, 0, 0);  // 白天开始时间 6:00
        private static readonly TimeSpan DayEnd = new(18, 0, 0);   // 白天结束时间 18:00

        /// <summary>
        /// 判断给定时间字符串是否是白天
        /// </summary>
        /// <param name="timeString">时间字符串（如 "20:15"）</param>
        /// <returns>true=白天，false=黑天</returns>
        /// <exception cref="ArgumentException">如果时间格式无效</exception>
        public static bool IsDayTime(string timeString)
        {
            if (DateTime.TryParseExact(timeString, "MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dateTime))
            {
                TimeSpan time = dateTime.TimeOfDay;
                return time >= DayStart && time < DayEnd;
            }
            throw new ArgumentException("时间格式无效，请使用 'HH:mm' 格式");
        }

        /// <summary>
        /// 查用户盲盒类型
        /// </summary>
        /// <param name="vtb"></param>
        /// <param name="type"></param>
        /// <param name="date"></param>
        /// <returns></returns>
        public static async Task<(string, string)> GetBlindBoxUserType(ulong vtb, string type, string date)
        {
            var dt = DateConditionParser.ParseConditionMySQL(date);
            return (await MySQLTools.Table.Queryable<Living_blind_box>()
                .Where(t => t.Vtb_Uid == vtb && t.BlindBox_Name.Contains(type))
                .WhereIF(!string.IsNullOrEmpty(dt.unitCondition), it => SqlFunc.Between(it.Time, dt.start, dt.end))
                .GroupBy(lbb => lbb.User_Uid)
                .Select(t => new
                {
                    User_Uid = SqlFunc.AggregateMax(t.User_Uid),
                    User_Uname = SqlFunc.AggregateMax(t.User_Uname),
                    BlindBox_Name = SqlFunc.AggregateMax(t.BlindBox_Name),
                    BlindBox_Price = SqlFunc.AggregateSum((double)t.BlindBox_Price / 1000 * t.BlindBox_Gift_Count),
                    BlindBox_Gift_Price = SqlFunc.AggregateSum((double)t.BlindBox_Gift_Price / 1000 * t.BlindBox_Gift_Count),
                    Time = SqlFunc.AggregateMax(t.Time),
                    Count = SqlFunc.AggregateSum(t.BlindBox_Gift_Count),
                    Price = SqlFunc.AggregateSum((double)((t.BlindBox_Gift_Price * t.BlindBox_Gift_Count) - (t.BlindBox_Price * t.BlindBox_Gift_Count)) / 1000)
                })
                .OrderBy(lbb => lbb.Price, OrderByType.Desc)
                .ToJsonAsync(), dt.unitCondition);
        }

        /// <summary>
        /// 查主播盲盒类型
        /// </summary>
        /// <param name="vtb"></param>
        /// <param name="date"></param>
        /// <returns></returns>
        public static async Task<(string, string)> GetBlindBoxType(ulong vtb, string date)
        {
            var dt = DateConditionParser.ParseConditionMySQL(date);
            return (await MySQLTools.Table.Queryable<Living_blind_box>()
                .Where(t => t.Vtb_Uid == vtb)
                .WhereIF(!string.IsNullOrEmpty(dt.unitCondition), it => SqlFunc.Between(it.Time, dt.start, dt.end))
                .GroupBy(lbb => lbb.BlindBox_Name)
                .Select(t => new
                {
                    BlindBox_Name = SqlFunc.AggregateMax(t.BlindBox_Name),
                    BlindBox_Price = SqlFunc.AggregateSum((double)t.BlindBox_Price / 1000 * t.BlindBox_Gift_Count),
                    BlindBox_Gift_Price = SqlFunc.AggregateSum((double)t.BlindBox_Gift_Price / 1000 * t.BlindBox_Gift_Count),
                    Time = SqlFunc.AggregateMax(t.Time),
                    Count = SqlFunc.AggregateSum(t.BlindBox_Gift_Count),
                    Price = SqlFunc.AggregateSum((double)((t.BlindBox_Gift_Price * t.BlindBox_Gift_Count) - (t.BlindBox_Price * t.BlindBox_Gift_Count)) / 1000)
                })
                .OrderBy(lbb => lbb.Price, OrderByType.Desc)
                .ToJsonAsync(), dt.unitCondition);
        }
    }
}
