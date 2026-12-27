using Flurl.Http;
using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 监听主事件
    /// </summary>
    public class LivingDataMain
    {
        /// <summary>
        /// 任务集合
        /// </summary>
        public static ConcurrentDictionary<ulong, CancellationTokenSource> Living_Tasks = [];

        /// <summary>
        /// 库列表
        /// </summary>

        public static ConcurrentDictionary<ulong, int> Living_list = [];

        /// <summary>
        /// 刷新列表
        /// </summary>

        private static List<ulong> Living_refesh = [];

        /// <summary>
        /// 最大监听数量
        /// </summary>
        public static int MaxListenCount => Deployment.MaxListenCount;

        ///// <summary>
        ///// MQ基本信息配置
        ///// </summary>
        //public static ConnectionFactory connectionFactory;

        ///// <summary>
        ///// MQ基本信息配置
        ///// </summary>
        //public static IConnection iconnection;

        /// <summary>
        /// 修复场次
        /// </summary>
        public static async void RepairVenue() 
        {
            try
            {
                if (Living_list.Count > 0) 
                {
                    //并且必须当前在库列表数 必须小于最大监听数量
                    if (Living_list.Count > MaxListenCount)
                    {
                        LogHelper.Info($"BILI 当前监听列表用户超过最大监听数量 - {MaxListenCount} 请调整！");
                        return;
                    }
                    //查找当前库中正在直播的场次
                    var pList = await MySQLTools.Table.Queryable<Living_list>().Where(
                        t => t.End_time == 0).ToListAsync();
                    if (pList.Count == 0)
                        return;
                    var Uids = pList.Select( t => t.Uid ).ToList();
                    //请求这些UID目前的状态
                    var Result = await BasicUrl.BiliGetStatus
                        .WithHeader("Content-Type", "application/json")
                        .PostJsonAsync(new Dictionary<string, object>
                        {
                            { "uids", Uids }
                        });
                    JToken GetData = JToken.Parse(await Result.GetStringAsync())["data"];
                    //数据为空
                    if (!GetData.Any())
                        return;
                    //修复计数
                    int Repair = 0;
                    //记录名称
                    List<string> Uname = [];
                    //遍历数据
                    for (int i = 0; i < pList.Count; i++) 
                    {
                        //先决条件
                        JToken UserData = GetData?[pList[i].Uid.ToString()];
                        //如果取到空值 则证明被封号了 直接补上当前时间
                        //如果直播时间为0 直接补上当前时间
                        //程序关闭的时候 主包正好下播 导致数据库中出现开播时间一样 但显示已下播 这个时候结束时间需要修复成当前时间
                        //程序关闭的时候 主包下播后又开播 导致数据库中出现开播状态为1 开播时间不一样 这个时候结束时间需要修复成当前时间 等待定时任务唤醒
                        if (UserData == null ||
                            (ulong)UserData["live_time"] == 0 ||
                            ((int)UserData["live_status"] != 1 && pList[i].Living_time == (ulong)UserData["live_time"]) ||
                            ((int)UserData["live_status"] == 1 && pList[i].Living_time != (ulong)UserData["live_time"]))
                        {
                            //修复该场次
                            await MySQLTools.Table.Updateable<Living_list>().
                                SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                SetColumns(t => t.Flag, 0).
                                Where(t => t.Uid == pList[i].Uid && t.End_time == 0).
                                ExecuteCommandAsync();
                            Uname.Add(pList[i].Uname);
                            Repair++;
                        }
                    }
                    if (Repair > 0)
                    {
                        LogHelper.Info($"BILI 已成功修复 - {Repair} 场次");
                        LogHelper.Info($"BILI 修复列表 - {string.Join(",", Uname)}");
                    }
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info($"BILI ERROR - {pX.Message}");
            }
        }

        /// <summary>
        /// 刷新列表
        /// </summary>
        public static async Task ApiRefeshStartAsync()
        {
            try
            {
                //这里需要再判断列表是否为空 有可能用户在运行的过程中将列表清空！
                if (Living_list.Count > 0)
                {
                    //并且必须当前在库列表数 必须小于最大监听数量
                    if (Living_list.Count > MaxListenCount)
                    {
                        LogHelper.Info($"BILI 当前监听列表用户超过最大监听数量 - {MaxListenCount} 请调整！");
                        return;
                    }
                    //批量获取直播状态
                    JToken LiveData = await GetLivingStateAsync();
                    //数据为空
                    if (!LiveData.Any())
                    {
                        //LogHelper.Info("BILI 直播状态获取失败！频繁出现请反馈~（无风险，可忽略该信息）");
                        return;
                    }
                    //取直播状态
                    foreach (var item in LiveData)
                    {
                        JToken UserData = item.First;
                        //UID
                        ulong UID = (ulong)UserData["uid"];
                        //Uname
                        string Vtb_Uname = (string)UserData["uname"];
                        //房间号
                        int Roomid = (int)UserData["room_id"];
                        //开始直播时间
                        ulong Live_time = (ulong)UserData["live_time"];
                        //是否在线程列表？
                        bool TaskListState = Living_Tasks.Where(x => x.Key == UID).Any();
                        //正在直播
                        if ((int)UserData["live_status"] == 1)
                        {
                            //是否已开启线程？
                            if (!TaskListState)
                            {
                                //场次Key 这里换成固定的Live_time
                                string pCk = GetMD5($"{Live_time}{UID}");
                                Living_list pList = await MySQLTools.Table.Queryable<Living_list>().Where(
                                    t => t.Living_time == Live_time && t.Uid == UID).FirstAsync();
                                //在启动新线程前 检查是否已存在该场次？
                                if (pList != null)
                                {
                                    //存在该场次
                                    pCk = pList.Ckey.ToString();
                                    //修改起始时间
                                    pList.End_time = 0;
                                    //修复该场次
                                    await MySQLTools.Table.Updateable(pList).
                                        UpdateColumns(t => t.End_time).
                                        ExecuteCommandAsync();
                                }
                                else
                                {
                                    //不存在该场次
                                    //修改结束时间 防止有开播的场次存在
                                    await MySQLTools.Table.Updateable<Living_list>().
                                        SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                        SetColumns(t => t.Flag, 0).
                                        Where(t => t.Uid == UID && t.End_time == 0).
                                        ExecuteCommandAsync();
                                    //获取房间基本信息
                                    JToken RoomData = await BiliTools.GetUserRoomidCapDataAsync(Roomid.ToString());
                                    if (RoomData == null)
                                    {
                                        LogHelper.Info("BILI 获取房间基本信息失败");
                                    }
                                    //添加场次数据
                                    Living_list living_List = new()
                                    {
                                        Uid = UID,
                                        Uname = Vtb_Uname,
                                        Living_time = Live_time,
                                        End_time = 0,
                                        Watched = (uint)(RoomData?["watched_show"]?["num"] ?? 0),
                                        FansClub = (uint)(RoomData?["anchor_info"]?["medal_info"]?["fansclub"] ?? 0),
                                        Fans = (uint)(RoomData?["anchor_info"]?["relation_info"]?["attention"] ?? 0),
                                        Rank = 0,
                                        PK = 0,
                                        CrewBack = 0,
                                        Click = (uint)(RoomData?["like_info_v3"]?["total_likes"] ?? 0),
                                        User_Click = 0,
                                        Cap_Count = (int)(RoomData?["guard_info"]?["count"] ?? 0),
                                        //Online =(uint)UserData["online"],
                                        Online = 0,
                                        Title = UserData["title"].ToString(),
                                        Cover = UserData["cover_from_user"].ToString(),
                                        Frame = UserData["keyframe"].ToString(),
                                        Face = UserData["face"].ToString(),
                                        Area_v2_Name = UserData["area_v2_name"].ToString(),
                                        Area_v2_Parent_Name = UserData["area_v2_parent_name"].ToString(),
                                        Ckey = pCk
                                    };
                                    await MySQLTools.Table.Insertable(living_List).ExecuteCommandAsync();
                                }
                                //创建表
                                MySQLTools.Live_Table.CodeFirst.As<Living_data>(pCk).InitTables<Living_data>();
                                //从库中取出完整的Living_list
                                Living_list bili_living_list = await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Ckey == pCk).FirstAsync();
                                //Living_list不为空
                                if (bili_living_list != null)
                                {
                                    //获取监听前参数Token、Wss地址
                                    JToken TokenData = await LivingDataRequest.GetTokenDataAsync(Roomid);
                                    //获取成功
                                    if (TokenData != null)
                                    {
                                        //Token
                                        string Token = (string)TokenData["token"];
                                        //Wss
                                        string WssUrl = (string)TokenData["host_list"][0]["host"];
                                        //Port
                                        string Port = (string)TokenData["host_list"][0]["wss_port"];
                                        //开线程 传递表名、Token、房间号、WSS..
                                        CancellationTokenSource cancellationTokenSource = new();

                                        if (!Living_Tasks.TryAdd(UID, cancellationTokenSource))
                                        {
                                            LogHelper.Info($"BILI {UserData["uname"]}({UID}) 开启线程时冲突！");
                                            return;
                                        }

                                        await Task.Run(() =>
                                        {
                                            LivingMSGClient liveChat = new(
                                                cancellationTokenSource,
                                                Roomid,
                                                UID,
                                                Convert.ToUInt64(Config.BiliParams.Where(
                                                    t => t.Name == "DedeUserID").First().Value),
                                                $"wss://{WssUrl}:{Port}/sub",
                                                Token,
                                                pCk,
                                                Vtb_Uname,
                                                bili_living_list);
                                            liveChat.Connection();
                                        }, cancellationTokenSource.Token);
                                        LogHelper.Info($"BILI {Vtb_Uname}({UID}) 的直播开始了！");

                                        //延时（开太快容易被限流）
                                        await Task.Delay(500);
                                    }
                                    else
                                    {
                                        //获取失败
                                        LogHelper.Info($"BILI {Vtb_Uname}({UID}) - 获取直播Token失败，请检查Cookie是否过期！");
                                    }
                                }
                            }
                        }
                        //没在直播
                        else
                        {
                            //是否没有结束线程？
                            if (TaskListState)
                            {
                                StopTask(UID, $"BILI {Vtb_Uname}({UID}) 的直播结束了！已停止录制");
                            }
                        }
                    }
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info($"BILI ERROR - {pX.Message}");
            }
        }

        /// <summary>
        /// 停止线程 注意：该函数可能被多线程调用
        /// </summary>
        /// <param name="UID">任务的唯一ID</param>
        /// <param name="msg">日志消息</param>
        /// <param name="sql">是否执行 SQL 逻辑</param>
        public static void StopTask(ulong UID, string msg, bool sql = false)
        {
            if (Living_Tasks.TryRemove(UID, out var pCts) && pCts != null)
            {
                pCts.Token.Register(() =>
                {
                    if (pCts.Token.IsCancellationRequested)
                    {
                        // 是否执行 SQL 更新
                        if (sql)
                        {
                            bool updated = MySQLTools.Table.Updateable<Living_list>()
                                .SetColumns(t => t.End_time, (ulong)GetTimeStamp())
                                .Where(t => t.Uid == UID && t.End_time == 0)
                                .ExecuteCommandHasChange();
                            if (!updated)
                            {

                            }
                        }
                        LogHelper.Info($"{msg}");
                    }
                });
                pCts.Cancel();
                pCts.Dispose();
            }
        }

        /// <summary>
        /// 生成时间戳
        /// </summary>
        /// <returns></returns>
        private static long GetTimeStamp()
        {
            DateTime timestampDateTime = DateTime.UtcNow;
            return (long)(timestampDateTime - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        /// <summary>
        /// 生成MD5值
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        private static string GetMD5(string value)
        {
            // 创建一个 MD5 实例
            // 将输入字符串转换为字节数组
            byte[] inputBytes = Encoding.UTF8.GetBytes(value);
            // 计算哈希值
            byte[] hashBytes = MD5.HashData(inputBytes);
            // 将字节数组转换为十六进制字符串
            StringBuilder sb = new();
            for (int i = 0; i < hashBytes.Length; i++)
            {
                sb.Append(hashBytes[i].ToString("x2"));
            }
            // 返回 MD5 哈希值
            return sb.ToString();
        }

        /// <summary>
        /// 获取直播状态列表
        /// </summary>
        /// <returns></returns>
        public static async Task<JToken> GetLivingStateAsync()
        {
            Living_refesh.Clear();
            //构造请求体
            foreach (var item in Living_list)
            {
                if (item.Value == 0)
                {
                    Living_refesh.Add(item.Key);
                }
            }
            //这里容易报错 加层Try
            string pDt = string.Empty;
            try
            {
                //请求
                var Result = await BasicUrl.BiliGetStatus
                    .WithHeader("Content-Type", "application/json")
                    .PostJsonAsync(new Dictionary<string, object>
                {
                        { "uids", Living_refesh }
                });
                pDt = await Result.GetStringAsync();
            }
            catch
            {
                return pDt;
            }
            //返回
            return JToken.Parse(pDt)["data"];
        }
    }
}
