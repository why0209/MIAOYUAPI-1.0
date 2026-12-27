using Newtonsoft.Json.Linq;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using WebApplicationAPI.DouyinLivingData;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.MySQLData.WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.Douyin
{
    /// <summary>
    /// 监听主事件
    /// </summary>
    public class LivingDataMain
    {
        /// <summary>
        /// 任务集合
        /// </summary>
        public static Dictionary<ulong, CancellationTokenSource> Living_Tasks = [];

        /// <summary>
        /// 库列表
        /// </summary>

        public static ConcurrentDictionary<ulong, int> Living_list = [];

        /// <summary>
        /// 刷新列表
        /// </summary>

        private static List<ulong> Living_refesh = [];

        /// <summary>
        /// 停止列表
        /// </summary>

        public static List<ulong> Stop_Living_refesh = [];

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
        /// 注册反向监听服务
        /// </summary>
        public static LivingServerOut livingServerOut;

        /// <summary>
        /// 修复场次
        /// </summary>
        public static async void RepairVenue()
        {
            try
            {
                livingServerOut.StartAsync();
                if (Living_list.Count > 0)
                {
                    //并且必须当前在库列表数 必须小于最大监听数量
                    if (Living_list.Count > MaxListenCount)
                    {
                        LogHelper.Info($"DOUYIN 当前监听列表用户超过最大监听数量 - {MaxListenCount} 请调整！");
                        return;
                    }
                    //查找当前库中正在直播的场次
                    var pList = await MySQLTools.Table.Queryable<Douyin_Living_list>().Where(
                        t => t.End_time == 0).ToListAsync();
                    if (pList.Count == 0)
                        return;
                    var Uids = pList.Select(t => t.Roomid).ToList();
                    JToken GetData = await DouyinRequestClass.GetLiveStateAsync(Uids, true);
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
                        JToken UserData = GetData[i];
                        //如果直播时间为0 直接补上当前时间
                        //程序关闭的时候 主包正好下播 导致数据库中出现开播时间一样 但显示已下播 这个时候结束时间需要修复成当前时间
                        //程序关闭的时候 主包下播后又开播 导致数据库中出现开播状态为1 开播时间不一样 这个时候结束时间需要修复成当前时间 等待定时任务唤醒
                        if ((int)UserData["status"] == 4 ||
                            ((int)UserData["status"] != 2 && pList[i].Living_time == (ulong)UserData["creattime"]) ||
                            ((int)UserData["status"] == 2 && pList[i].Living_time != (ulong)UserData["creattime"]))
                        {
                            //修复该场次
                            await MySQLTools.Table.Updateable<Douyin_Living_list>().
                                SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                Where(t => t.Roomid == pList[i].Roomid && t.End_time == 0).
                                ExecuteCommandAsync();
                            Uname.Add(pList[i].Uname);
                            Repair++;
                        }
                    }
                    if (Repair > 0)
                    {
                        LogHelper.Info($"DOUYIN 已成功修复 - {Repair} 场次");
                        LogHelper.Info($"DOUYIN 修复列表 - {string.Join(",", Uname)}");
                    }
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info($"DOUYIN ERROR - {pX.Message}");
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
                        LogHelper.Info($"DOUYIN 当前监听列表用户超过最大监听数量 - {MaxListenCount} 请调整！");
                        return;
                    }
                    //批量获取直播状态
                    JToken LiveData = await GetLivingStateAsync();
                    //数据为空
                    if (!LiveData.Any())
                    {
                        LogHelper.Info("DOUYIN 直播状态获取失败！频繁出现请反馈~（无风险，可忽略该信息）");
                        return;
                    }
                    //取直播状态
                    foreach (var item in LiveData)
                    {
                        JToken UserData = item;
                        //UID
                        ulong ROOMID = (ulong)UserData["roomid"];
                        //是否在线程列表？
                        bool TaskListState = Living_Tasks.Where(x => x.Key == ROOMID).Any();
                        //正在直播
                        if ((int)UserData["status"] == 2)
                        {
                            //是否已开启线程？
                            if (!TaskListState)
                            {
                                //开始直播时间 手动获取
                                JToken LiveTimeData = await DouyinRequestClass.GetLiveDataAsync((string)UserData["ids"]);
                                if (LiveTimeData == null)
                                {
                                    LogHelper.Info($"DOUYIN 获取开播时间失败！ - {UserData["nickname"]}");
                                    return;
                                }
                                ulong Live_time = (ulong)LiveTimeData["data"]["room"]["create_time"];
                                //场次Key 这里换成固定的Live_time
                                string pCk = GetMD5($"{Live_time}{ROOMID}");
                                var pList = await MySQLTools.Table.Queryable<Douyin_Living_list>().Where(
                                    t => t.Living_time == Live_time && t.Roomid == ROOMID).FirstAsync();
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
                                    await MySQLTools.Table.Updateable<Douyin_Living_list>().
                                        SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                        Where(t => t.Roomid == ROOMID && t.End_time == 0).
                                        ExecuteCommandAsync();
                                    //添加场次数据
                                    Douyin_Living_list living_List = new()
                                    {
                                        Uid = 0,
                                        Ids = (ulong)UserData["ids"],
                                        Roomid = ROOMID,
                                        SecUid = UserData["secid"].ToString(),
                                        Uname = UserData["nickname"].ToString(),
                                        Living_time = Live_time,
                                        End_time = 0,
                                        Watched = (uint)UserData["online"],
                                        FansClub = 0,
                                        Follow = 0,
                                        Share = 0,
                                        Click = 0,
                                        Title = UserData["title"].ToString(),
                                        Cover = UserData["cover"].ToString(),
                                        Ckey = pCk
                                    };
                                    await MySQLTools.Table.Insertable(living_List).ExecuteCommandAsync();
                                    //更新主表的数据 名称/头像
                                    await MySQLTools.Table.Updateable<Douyin_Living_vtbs>().
                                        SetColumns(t => new Douyin_Living_vtbs()
                                        {
                                            Uname = living_List.Uname,
                                            Pic = (string)UserData["face"]
                                        }).
                                        Where(t => t.Roomid == ROOMID).
                                        ExecuteCommandAsync();
                                    //场次不存在时才推送
                                    livingServerOut.SendMessages(new JObject()
                                    {
                                        {"type",1 },
                                        {"state",1 },
                                        {"data",UserData }
                                    });
                                }
                                //创建表
                                MySQLTools.Live_Table.CodeFirst.As<Douyin_Living_data>(pCk).InitTables<Douyin_Living_data>();
                                //开线程
                                CancellationTokenSource cancellationTokenSource = new();
                                Living_Tasks.Add(ROOMID, cancellationTokenSource);
                                await Task.Run(() =>
                                {
                                    DouyinLivingDataClass douyinLivingDataClass = new();
                                    douyinLivingDataClass.Start($"https://live.douyin.com/{ROOMID}", pCk, ROOMID, (string)UserData["nickname"], cancellationTokenSource, livingServerOut, UserData, (ulong)UserData["ids"]);
                                }, cancellationTokenSource.Token);
                                LogHelper.Info($"DOUYIN {UserData["nickname"]}({UserData["ids"]}) 的直播开始了！");
                                Stop_Living_refesh.Add(ROOMID);
                            }
                        }
                        //没在直播
                        else
                        {
                            //是否没有结束线程？
                            if (TaskListState)
                            {
                                //修改结束时间
                                await MySQLTools.Table.Updateable<Douyin_Living_list>().
                                    SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                    Where(t => t.Roomid == ROOMID && t.End_time == 0).
                                    ExecuteCommandAsync();
                                StopTask(ROOMID, $"DOUYIN {UserData["nickname"]} 的直播结束了！已停止录制");
                            }
                        }
                    }
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info($"DOUYIN ERROR - {pX.Message}");
            }
        }

        /// <summary>
        /// LOCK函数
        /// </summary>
        private static readonly object obj = new();

        /// <summary>
        /// 停止线程 注意：该函数可能被多线程调用 需要lock
        /// </summary>
        /// <param name="ROOMID"></param>
        /// <param name="msg"></param>
        public static void StopTask(ulong ROOMID, string msg)
        {
            lock (obj)
            {
                //结束线程
                using CancellationTokenSource pCts =
                        Living_Tasks.Where(t => t.Key == ROOMID).FirstOrDefault().Value;
                if (pCts != null)
                {
                    pCts.Token.Register(() =>
                    {
                        if (pCts.Token.IsCancellationRequested)
                            LogHelper.Info(msg);
                    });
                    pCts.Cancel();
                    Living_Tasks.Remove(ROOMID);
                }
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
                if (item.Value == 0 && !Stop_Living_refesh.Contains(item.Key))
                {
                    Living_refesh.Add(item.Key);
                }
            }
            //这里容易报错 加层Try
            string pDt = string.Empty;
            try
            {
                return await DouyinRequestClass.GetLiveStateAsync(Living_refesh);
            }
            catch
            {
                return pDt;
            }
        }
    }
}
