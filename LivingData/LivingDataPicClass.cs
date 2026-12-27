using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.CreatPictures;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.MySQLData;
using Sdcb.WordClouds;
using JiebaNet.Segmenter;
using System.Collections.Concurrent;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 监听
    /// </summary>
    public class LivingDataPicClass
    {
        /// <summary>
        /// 从监听列表中移除
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> RemoveFormlisteningList(string sign)
        {
            //获取个人房间号信息
            JToken PersonalCard = null;
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("移除失败！UID错误！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //个人信息
                PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //删除
                if (LivingDataMain.Living_list.TryRemove(Unid, out int removedValue))
                {
                    LivingDataMain.StopTask(Unid, $"BILI {PersonalCard["info"]["uname"]}({Unid}) 已被用户移出监听列表并停止录制！");
                    if (await MySQLTools.Table.Deleteable<Living_vtbs>().Where(t => t.Uid == Unid).ExecuteCommandHasChangeAsync())
                    {
                        LogHelper.Info($"{PersonalCard["info"]["uname"]}({Unid}) 已从库中移除！");
                        return CreatInfoImg(PersonalCard, "DEL.OK", "移出成功！");
                    }
                    else
                    {
                        throw new LivingDataException("移除失败！请检查数据库！");
                    }
                }
                else
                {
                    throw new LivingDataException("移出失败！当前UID不存在于列表！");
                }
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                //返回图片错误
                if (PersonalCard != null)
                {
                    return CreatInfoImg(PersonalCard, "DEL.FAIL", pX.Message);
                }
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 添加到监听列表
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> AddTolisteningList(string sign)
        {
            //获取个人房间号信息
            JToken PersonalCard = null;
            try
            {
                //是否超过最大监听数量？
                if (LivingDataMain.Living_list.Count >= LivingDataMain.MaxListenCount)
                {
                    throw new LivingDataException("添加失败！超过最大监听数量！");
                }
                //获取UID
                string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("添加失败！UID错误！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否有直播间 直播间状态是否正常？
                PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //库中是否存在？
                if (LivingDataMain.Living_list.ContainsKey(Unid))
                {
                    throw new LivingDataException("添加失败！当前UID已存在于列表！");
                }
                //房间号
                string Roomid = (string)PersonalCard?["room_id"];
                //是否有直播间？
                if (Convert.ToInt32(Roomid) == 0)
                {
                    throw new LivingDataException("添加失败！该用户没有直播间！");
                }
                //直播间状态是否正常
                JToken RoomState = await BiliTools.GetRoomState(Roomid) ?? throw new LivingDataException("添加失败！获取房间状态失败！");
                //是否隐藏
                if ((bool)RoomState["is_hidden"])
                {
                    throw new LivingDataException("添加失败！房间是隐藏的！");
                }
                //是否上锁
                if ((bool)RoomState["is_locked"])
                {
                    throw new LivingDataException("添加失败！房间是上锁的！");
                }
                //尝试添加
                if (LivingDataMain.Living_list.TryAdd(Unid, 0))
                {
                    LogHelper.Info($"BILI {PersonalCard?["info"]?["uname"]}({PersonalCard?["info"]?["uid"]}) 已添加到监听列表");
                }
                else
                {
                    throw new LivingDataException("添加失败！当前UID已存在于列表！");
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
                    return CreatInfoImg(PersonalCard, "AD.OK", "添加成功");
                }
                else
                {
                    throw new LivingDataException("添加失败！请检查数据库！");
                }
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                //返回图片错误
                if (PersonalCard != null)
                {
                    return CreatInfoImg(PersonalCard, "AD.FAIL", pX.Message);
                }
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取全部直播状态列表
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetAllLiveState() 
        {
            try
            {
                JObject UsersData = await LivingDataJsonClass.GetAllLiveStateList();
                //遍历
                List<string> outputList = [];
                int Person = 0;
                foreach (var outerPair in UsersData)
                {
                    outputList.Add(outerPair.Key);
                    foreach (var innerPair in outerPair.Value.ToObject<JObject>())
                    {
                        string formattedString = $"{innerPair.Key}({innerPair.Value})";
                        outputList.Add(formattedString);
                        Person++;
                    }
                }
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 200;
                int UserBoxDataCount = outputList.Count;
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //计数器
                int pCounts = 0;
                Color TextColor = Color.Black;
                //上方小标题
                RichTextOptions options = new(BiliFonts.FontNscs21)
                {
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(Img.Width / 2, 115)
                };
                // 在现有图片中央绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"分组 - {UsersData.Count} | 总人数 - {Person}",
                    Color.Black));
                //遍历
                foreach (var Data in outputList)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    // 判断是否是外层键
                    if (!Data.Contains('('))
                    {
                        TextColor = Color.Red;
                        Img.Mutate(x => x.DrawText(new(BiliFonts.FontNameItalic60)
                        {
                            Origin = new PointF(pTextLs - 15, pTexts - 10),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        Data,
                        Color.FromRgba(255, 0, 0, 100)));
                    }
                    else 
                    {
                        TextColor = Color.Black;
                    }
                    //绘制文本
                    Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    Data,
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //绘制顶部标题
                CreatBiliTools.CreatTopRank(ref Img, "主播列表");
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取直播状态列表
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetLiveState(string Uids)
        {
            try
            {
                //获取数据
                JToken GetVtbsData = JToken.Parse(await LivingDataJsonClass.GetLiveStateList());
                //判定是否为空
                if (GetVtbsData == null || !GetVtbsData.Any())
                {
                    throw new LivingDataException("请先添加主包到直播列表中！");
                }
                //总人数
                int AllCount = GetVtbsData.Count();
                //重置健值
                JObject keyValuePairs = JObject.FromObject(GetVtbsData);
                //排序
                string[] targetUids = Uids.Split(',');






                List<JToken> sortedTokens = keyValuePairs.Children()
                    .Where(t => (int)t.First["live_status"] == 1)
                    .OrderByDescending(t => Array.IndexOf(targetUids, (string)t.First["uid"]))
                    .ThenByDescending(t => (long)t.First["live_time"])
                    .Select(t => t.First).ToList();
                JObject sortedObject = [];
                for (int i = 0; i < sortedTokens.Count; i++)
                {
                    sortedObject.Add(i.ToString(), sortedTokens[i]);
                }
                GetVtbsData = JToken.FromObject(sortedObject);
                //判定是否为空
                if (GetVtbsData == null || !GetVtbsData.Any())
                {
                    throw new LivingDataException("没有正在直播的主包！");
                }
                //总条数
                int Pages = GetVtbsData.Count();
                //定义初始宽度高度
                int pWidth = 900;
                int pHight = 350;
                int pAnchors = 350;
                int pAnchorsL = 40;
                int FCount = 210;
                int pCount = 0;
                CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, Pages, FCount);
                Image<Rgba32> Img = new(pWidth, pHight, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                //上方小标题
                RichTextOptions options = new(BiliFonts.FontNscs21)
                {
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(Img.Width / 2, 115)
                };
                // 在现有图片中央绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"直播人数 - {Pages} | 总人数 - {AllCount}",
                    Color.Black));
                //立绘地址
                string LiveDataPath = $@"{Config.CurrentDirectory}/Pictures/bili/livedata/";
                //遍历
                for (int i = 0; i < Pages; i++)
                {
                    JToken jTokenData = GetVtbsData[i.ToString()];
                    //是否有头图
                    string LivingPic = $@"{LiveDataPath}{jTokenData["uid"]}.png";
                    if (File.Exists(LivingPic))
                    {
                        var PImage = Image.Load(LivingPic);
                        PImage.Mutate(x => x.Resize(new ResizeOptions
                        {
                            Mode = ResizeMode.Stretch,
                            Size = new Size(600, 200)
                        }));
                        //绘制头图
                        Img.Mutate(x => x.DrawImage(
                            PImage,
                            new Point(pAnchorsL + 200, pAnchors),
                            1
                            )
                        );
                    }
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["face"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["uname"],
                        $"UID - {jTokenData["uid"]} | {jTokenData["area_v2_parent_name"]} - {jTokenData["area_v2_name"]}{Environment.NewLine}" +
                        $"{((long)jTokenData["live_time"] != 0 ? $"开播时间 - {basicTools.ToDateTime((long)jTokenData["live_time"])}{((double)jTokenData["online"] == 0 ? "" : $" | 看过人数 - {basicTools.SplitNumber((double)jTokenData["online"])}")}" : "")}");
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 100, pAnchors + 30 - 260),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"{(targetUids.Contains((string)jTokenData["uid"]) ? $"TOP.{i + 1}" : $"NO.{i + 1}")}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //绘制顶部标题
                CreatBiliTools.CreatTopRank(ref Img, "正在直播列表");
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                //绘制
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }


        /// <summary>
        /// 获取主播庆会列表
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetPartyLiveState()
        {
            try
            {
                (Dictionary<string, Dictionary<string, List<JToken>>> PartyData, int PartyCount) = await LivingDataJsonClass.GetPartyStateList();
                int PartyCountSum = 0;
                //提前计算图片参数
                foreach (var PartyTypeData in PartyData)
                {
                    int PartyCounts = 0;
                    //这里是类型 除了第一个 碰到就换列
                    string Type = PartyTypeData.Key;
                    foreach (var PartyAtoZData in PartyTypeData.Value)
                    {
                        //这里是 A_Z 的 Dictionary<string, List<JToken>>
                        string A_ZTip = PartyAtoZData.Key;
                        PartyCounts++;
                        foreach (JToken PartyJToken in PartyAtoZData.Value)
                        {
                            //这里是每个用户的信息
                            PartyCounts++;
                        }
                    }
                    PartyCountSum += ((PartyCounts / 200) + 1) * 200;
                }
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = PartyCountSum;
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //计数器
                int pCounts = 0;
                Color TextColor = Color.Black;
                //上方小标题
                RichTextOptions options = new(BiliFonts.FontNscs21)
                {
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(Img.Width / 2, 115)
                };
                // 在现有图片中央绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"分组 - {PartyData.Count} | 总人数 - {PartyCount} | 红色 - 直播中 | 黑色 - 未直播 | 绿色 - 在活动 | 紫色 - 异常",
                    Color.Black));
                bool First = false;
                //当前时间戳
                long NowTime = GetCurrentChinaTimestamp();
                //提前计算图片参数
                foreach (var PartyTypeData in PartyData)
                {
                    //这里是类型 除了第一个 碰到就换列
                    string Type = PartyTypeData.Key;
                    pCounts = 0;
                    if (First)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    First = true;
                    foreach (var PartyAtoZData in PartyTypeData.Value)
                    {
                        //这里是 A_Z 的 Dictionary<string, List<JToken>>
                        string A_ZTip = PartyAtoZData.Key;
                        //判断换行
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }

                        TextColor = Color.Red;
                        if (pCounts == 1)
                        {
                            //A-Z绘制
                            Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy100)
                            {
                                Origin = new PointF(pTextLs, pTexts - 70),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Type,
                            Color.FromRgba(255, 0, 0, 100)));
                        }
                        //A-Z绘制
                        Img.Mutate(x => x.DrawText(new(BiliFonts.FontNameItalic60)
                        {
                            Origin = new PointF(pTextLs - 15, pTexts - 10),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        A_ZTip,
                        Color.FromRgba(255, 0, 0, 100)));
                        //文字每次加
                        pTexts += 30;
                        foreach (JToken PartyJToken in PartyAtoZData.Value)
                        {
                            //判断换行
                            pCounts++;
                            if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                            {
                                pTextLs += 900;
                                pTexts = 350 - FCounts;
                            }

                            //这里是每个用户的信息
                            //开播状态
                            string Uname = PartyJToken.First.Path;
                            int Live_State = (int)PartyJToken.First["live_status"];
                            //时间
                            long Live_Time = (long)PartyJToken.First["party_date"];
                            TextColor = Live_State == 1 ? Color.Red : Color.Black;
                            //正在进行的
                            if (Live_State == 1 && Live_Time <= NowTime)
                            {
                                TextColor = Color.DarkGreen;
                            }
                            //本应进行但没有直播的
                            if (Live_State == 0 && Live_Time <= NowTime)
                            {
                                TextColor = Color.BlueViolet;
                            }
                            //绘制文本
                            Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy21)
                            {
                                TextAlignment = TextAlignment.Center,
                                Origin = new PointF(pTextLs, pTexts)
                            },
                            $@"{LivingDataJsonClass.ToDateTime(Live_Time):yyyy-MM-dd HH:mm:ss} - {Uname}({PartyJToken.First["uid"]})",
                            TextColor));
                            //文字每次加
                            pTexts += 30;
                        }
                    }
                    //清空计数器
                    //pCounts = 0;
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //绘制顶部标题
                CreatBiliTools.CreatTopRank(ref Img, "全区直播活动详情");
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
                //当前时间戳
                static long GetCurrentChinaTimestamp()
                {
                    DateTime utcNow = DateTime.UtcNow;
                    //DateTime chinaTime = utcNow.AddHours(8);
                    long unixTimestamp = (long)(utcNow - new DateTime(1970, 1, 1)).TotalSeconds;
                    return unixTimestamp;
                }
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取用户金额排行数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBiggerUser(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否在库
                if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID不在监听列表");
                }
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //获取列表数据
                string BiggerUser = await LivingDataJsonClass.GetBiggerUserAsync(Unid);
                if (BiggerUser.Length == 2)
                {
                    throw new LivingDataException("用户ID暂无营收数据");
                }
                JToken BiggerUserData = JToken.Parse(BiggerUser);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = BiggerUserData.Count();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //计数器
                int pCounts = 0;
                double Price = 0;
                Color TextColor = Color.Black;
                //BILI基础工具
                BasicTools basicTools = new();
                //遍历
                foreach (var Data in BiggerUserData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double APrice = (double)Data["Total_Gift_Value"];
                    Price += APrice;
                    if (APrice > 10000)
                    {
                        TextColor = Color.Red;
                    }
                    else if (APrice > 5000)
                    {
                        TextColor = Color.Purple;
                    }
                    else if (APrice > 1000)
                    {
                        TextColor = Color.Green;
                    }
                    else if (APrice > 500)
                    {
                        TextColor = Color.Blue;
                    }
                    else
                    {
                        TextColor = Color.Black;
                    }
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["Uname"]}({Data["Uid"]}) - {basicTools.SplitNumber((double)Data["Total_Gift_Value"])} R",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"前1000 累计金额 「{basicTools.SplitNumber(Price)} R」");
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取用户入场排行数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBiggerIntoUser(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否在库
                if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID不在监听列表");
                }
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //获取列表数据
                string BiggerUser = await LivingDataJsonClass.GetBiggerIntoMsgUserAsync(Unid, 5);
                if (BiggerUser.Length == 2)
                {
                    throw new LivingDataException("用户ID暂无入场数据");
                }
                JToken BiggerUserData = JToken.Parse(BiggerUser);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = BiggerUserData.Count();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //计数器
                int pCounts = 0;
                int Counts = 0;
                Color TextColor = Color.Black;
                //BILI基础工具
                BasicTools basicTools = new();
                //遍历
                foreach (var Data in BiggerUserData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    Counts += (int)Data["Count"];
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["Uname"]}({Data["Uid"]}) - {basicTools.SplitNumber((double)Data["Count"])} 次",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"前1000 > 2 次 累计入场 「{basicTools.SplitNumber(Counts)} 次」");
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取用户弹幕排行数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBiggerMsgUser(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否在库
                if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID不在监听列表");
                }
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //获取列表数据
                string BiggerUser = await LivingDataJsonClass.GetBiggerIntoMsgUserAsync(Unid, 1);
                if (BiggerUser.Length == 2)
                {
                    throw new LivingDataException("用户ID暂无弹幕数据");
                }
                JToken BiggerUserData = JToken.Parse(BiggerUser);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = BiggerUserData.Count();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //计数器
                int pCounts = 0;
                int Counts = 0;
                Color TextColor = Color.Black;
                //BILI基础工具
                BasicTools basicTools = new();
                //遍历
                foreach (var Data in BiggerUserData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    Counts += (int)Data["Count"];
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["Uname"]}({Data["Uid"]}) - {basicTools.SplitNumber((double)Data["Count"])} 条",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"前1000 > 2 条 累计弹幕 「{basicTools.SplitNumber(Counts)} 条」");
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取图表
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetChartsBackGround(string sign)
        {
            //try
            //{
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否在库
                if (!await MySQLTools.Table.Queryable<Living_vtbs>().AnyAsync(t => t.Uid == Unid))
                {
                    throw new LivingDataException("用户ID不在监听列表");
                }
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().AnyAsync(t => t.Uid == Unid))
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //是否有正在总结的场次
                if (!await MySQLTools.Table.Queryable<Living_list>().AnyAsync(t => t.Uid == Unid && t.Flag == 0))
                {
                    throw new LivingDataException("直播数据正在总结中");
                }
                //获取图表
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetChartBytesAsync(Unid));
                //获取用户信息
                JToken UserData = await BiliTools.GetUserCapDataAsync(Unid.ToString());
                //获取本场信息
                JToken GetObtainData = JToken.Parse(await LivingDataJsonClass.GetObtainSession(Unid));
                //左侧
                //绘制Living
                if ((int)GetObtainData[0]["End_time"] == 0)
                {
                    Img.Mutate(x => x.DrawImage(
                        CreatBiliTools.LivingTag,
                        new Point(0, 0),
                        1
                    )
                );
                }
                //绘制头像
                Img.Mutate(x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)UserData["anchor_info"]["base_info"]["face"], 200),
                        new Point(725, 60),
                        1
                    )
                );
                //获取舰队数量
                //int CapCount = (int)UserData["guard_info"]["count"];
                //BILI基础工具
                BasicTools basicTools = new();
                //绘制XXX的本场数据
                Img.Mutate(x => x.DrawText(
                    new(CreatBiliTools.ResizeToFit(
                        $"{GetObtainData[0]["Uname"]}の本场数据", CreatBiliTools.FontNameBlodPath, 55, 690))
                    {
                        Origin = new PointF(50, 40)
                    },
                    $"{GetObtainData[0]["Uname"]}の本场数据",
                    Color.Black));
                //绘制大标题下文本
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                    {
                        VerticalAlignment = VerticalAlignment.Top,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        LineSpacing = 1.5f,
                        Origin = new PointF(53, 85)
                    },
                    $"UID ：{Unid} | {UserData["room_info"]["parent_area_name"]} - {UserData["room_info"]["area_name"]}{Environment.NewLine}" +
                    $"标题 ：「{GetObtainData[0]["Title"]}」{Environment.NewLine}" +
                    $"时间 ：{new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)GetObtainData[0]["Living_time"]).ToString("yyyy-MM-dd HH:mm")} - " +
                    $"{((double)GetObtainData[0]["End_time"] == 0 ? "正在直播中" : new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)GetObtainData[0]["End_time"]).ToString("MM-dd HH:mm"))}",
                    Color.Black));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 225)
                    },
                    "基础数据",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 485)
                    },
                    "营收",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 880)
                    },
                    "可视雷达",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(500, 880)
                    },
                    "金额排行",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 1330)
                    },
                    "弹幕排行",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 1740)
                    },
                    "礼物排行",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(500, 1330)
                    },
                    "入场排行",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 45)
                    },
                    "时长",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 435)
                    },
                    "数量",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 895)
                    },
                    "流量",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 1320)
                    },
                    "SUPERCHAT",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 1720)
                    },
                    "盲盒",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 45)
                    },
                    "粉丝",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 435)
                    },
                    "船员",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 885)
                    },
                    "点赞",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 1320)
                    },
                    "分享",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 1700)
                    },
                    "词云",
                    Color.Black));
                //词云
                using Image<Rgba32> Words = Image.Load<Rgba32>(await GetWrods((string)GetObtainData[0]["Ckey"], (int)GetObtainData[0]["End_time"] == 0));
                Img.Mutate(x => x.DrawImage(
                    Words,
                    new Point(2050, 1740),
                    1
                    )
                );
                // 判断粉丝（已从API获取 无需判断）
                //string fansText = (int)GetObtainData[0]["Fans"] == 0 ? "涨粉 ：0人" : $"粉丝 ：{basicTools.SplitNumber((double)GetObtainData[0]["Fans"])}人";
                //定义增长/衰减
                string fansP, giftP, dmP, ysP, rcP, capP, rqP, fsP, scP, tcapP, ckP, tcapAllP;
                fansP = giftP = dmP = ysP = rcP = capP = rqP = fsP = scP = tcapP = tcapAllP = ckP = string.Empty;
                // 判断是否增长，判空
                if (GetObtainData.Count() > 1 && GetObtainData[1] != null)
                {
                    // 粉丝数据
                    fansP = (int)GetObtainData[0]["Fans"] >= (int)GetObtainData[1]["Fans"] ? "↑" : "↓";
                    // 礼物个数
                    giftP = (int)GetObtainData[0]["Gold_Gift_Count"] >= (int)GetObtainData[1]["Gold_Gift_Count"] ? "↑" : "↓";
                    // 弹幕个数
                    dmP = (int)GetObtainData[0]["DM_Count"] >= (int)GetObtainData[1]["DM_Count"] ? "↑" : "↓";
                    // 总入场
                    rcP = (int)GetObtainData[0]["RC_Count"] >= (int)GetObtainData[1]["RC_Count"] ? "↑" : "↓";
                    // 船员入场
                    capP = (int)GetObtainData[0]["CrewBack"] >= (int)GetObtainData[1]["CrewBack"] ? "↑" : "↓";
                    // 人气值
                    rqP = (int)GetObtainData[0]["HD_Count"] >= (int)GetObtainData[1]["HD_Count"] ? "↑" : "↓";
                    // 粉丝团成员
                    fsP = (int)GetObtainData[0]["FansClub"] >= (int)GetObtainData[1]["FansClub"] ? "↑" : "↓";
                    // SC
                    scP = (int)GetObtainData[0]["SC_Count"] >= (int)GetObtainData[1]["SC_Count"] ? "↑" : "↓";
                    // 上船个数
                    tcapP = (int)GetObtainData[0]["CAP_Count"] >= (int)GetObtainData[1]["CAP_Count"] ? "↑" : "↓";
                    // 船员个数
                    tcapAllP = (int)GetObtainData[0]["Cap_Count"] >= (int)GetObtainData[1]["Cap_Count"] ? "↑" : "↓";
                    // 点赞
                    ckP = (int)GetObtainData[0]["User_Click"] >= (int)GetObtainData[1]["User_Click"] ? "↑" : "↓";
                    // 营收
                    ysP = (double)GetObtainData[0]["Gold_Gift_Price"] >= (double)GetObtainData[1]["Gold_Gift_Price"] ? "↑" : "↓";
                }
                //基础数据
                Img.Mutate(x => x.DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(50, 270),
                       LineSpacing = 1.5f
                   },
                   $"粉丝 ：{basicTools.SplitNumber((double)GetObtainData[0]["Fans"])}人 {fansP}{Environment.NewLine}" +
                   $"弹幕 ：{basicTools.SplitNumber((double)GetObtainData[0]["DM_Count"])}条 {dmP}{Environment.NewLine}" +
                   $"入场 ：{basicTools.SplitNumber((double)GetObtainData[0]["RC_Count"])}次 {rcP}{Environment.NewLine}" +
                   $"粉丝团 ：{basicTools.SplitNumber((double)GetObtainData[0]["FansClub"])}人 {fsP}{Environment.NewLine}",
                   Color.Black)
                .DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(420, 270),
                       LineSpacing = 1.5f
                   },
                   $"礼物 ：{basicTools.SplitNumber((double)GetObtainData[0]["Gold_Gift_Count"])}个 {giftP}{Environment.NewLine}" +
                   $"{Environment.NewLine}" +
                   $"互动 ：{basicTools.SplitNumber((double)GetObtainData[0]["HD_Count"])}人 {rqP}{Environment.NewLine}" +
                   $"SC ：{basicTools.SplitNumber((double)GetObtainData[0]["SC_Count"])}个 {scP}{Environment.NewLine}",
                   Color.Black)
                .DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(750, 270),
                       LineSpacing = 1.5f
                   },
                   $"{Environment.NewLine}" +
                   $"点赞 ：{basicTools.SplitNumber((double)GetObtainData[0]["User_Click"])}人 {ckP}{Environment.NewLine}" +
                   $"舰队 ：{basicTools.SplitNumber((double)GetObtainData[0]["Cap_Count"])}船 {tcapAllP}{Environment.NewLine}" +
                   $"上船 ：{basicTools.SplitNumber((double)GetObtainData[0]["CAP_Count"])}船 {tcapP}{Environment.NewLine}",
                   Color.Black
                   )
                .DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(420, 323),
                   },
                   $"营收 ：{basicTools.SplitNumber((double)GetObtainData[0]["Gold_Gift_Price"])} R {ysP}{Environment.NewLine}",
                   Color.Red)
                );
                //舰船/盲盒情况
                List<string> pCapCount = [];
                //营收左侧 上舰情况
                if ((int)GetObtainData[0]["CAP_Count"] > 0)
                {
                    int CY_Count = (int)GetObtainData[0]["CY_Count"];
                    int TD_Count = (int)GetObtainData[0]["TD_Count"];
                    int ZD_Count = (int)GetObtainData[0]["ZD_Count"];
                    if (CY_Count > 0)
                    {
                        pCapCount.Add($"舰长 - {basicTools.SplitNumber(CY_Count)} 船");
                    }
                    if (TD_Count > 0)
                    {
                        pCapCount.Add($"提督 - {basicTools.SplitNumber(TD_Count)} 船");
                    }
                    if (ZD_Count > 0)
                    {
                        pCapCount.Add($"总督 - {basicTools.SplitNumber(ZD_Count)} 船");
                    }
                }
                //是否包含大航海盲盒？
                int MH_CY_Count = (int)GetObtainData[0]["MH_CY_Count"];
                int MH_TD_Count = (int)GetObtainData[0]["MH_TD_Count"];
                int MH_ZD_Count = (int)GetObtainData[0]["MH_ZD_Count"];
                if (MH_CY_Count > 0)
                {
                    pCapCount.Add($"盲舰 - {basicTools.SplitNumber(MH_CY_Count)} 船");
                }
                if (MH_TD_Count > 0)
                {
                    pCapCount.Add($"盲提 - {basicTools.SplitNumber(MH_TD_Count)} 船");
                }
                if (MH_ZD_Count > 0)
                {
                    pCapCount.Add($"盲总 - {basicTools.SplitNumber(MH_ZD_Count)} 船");
                }
                //是否存在
                if (pCapCount.Count > 0)
                {
                    Img.Mutate(
                        x => x.DrawText(new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
                        {
                            Origin = new PointF(150, 474),
                        },
                        string.Join(" | ", pCapCount.ToArray()),
                        Color.Black
                        )
                    );
                }
                //船员右侧
                if ((int)GetObtainData[0]["YC_CY_Count"] > 0 ||
                    (int)GetObtainData[0]["YC_TD_Count"] > 0 ||
                    (int)GetObtainData[0]["YC_ZD_Count"] > 0)
                {
                    string CapBaseText = $"折扣舰 - {basicTools.SplitNumber((double)GetObtainData[0]["YC_CY_Count"])} 船 | " +
                        $"折扣提 - {basicTools.SplitNumber((double)GetObtainData[0]["YC_TD_Count"])} 船 | " +
                        $"折扣总 - {basicTools.SplitNumber((double)GetObtainData[0]["YC_ZD_Count"])} 船";
                    Img.Mutate(
                        x => x.DrawText(new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
                        {
                            Origin = new PointF(2155, 427),
                        },
                        CapBaseText,
                        Color.Black
                        )
                   );
                }
                //营收左侧 盲盒占比情况
                if ((double)GetObtainData[0]["BoxPrice"] > 0)
                {
                    Img.Mutate(
                        x => x.DrawText(new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
                        {
                            Origin = new PointF(150, 497),
                        },
                        $"盲盒 - {basicTools.SplitNumber((double)GetObtainData[0]["BoxPrice"])} R | " +
                        $"开出 - {basicTools.SplitNumber((double)GetObtainData[0]["BoxGift"])} R | " +
                        $"盈亏比 - 「{Math.Round((double)GetObtainData[0]["BoxYk"], 2)}」 | " +
                        $"总盈亏比 - 「{Math.Round((double)GetObtainData[0]["BoxYkAll"], 2)}」",
                        Color.Black
                        )
                    );
                }
                //当前结构太影响性能 故取消掉 详情可在 营收走势 中查到
                ////基础数据右侧
                //JToken FullAmountRanking = JToken.Parse(await LivingDataJsonClass.GetFullAmountRanking(Unid, (int)GetObtainData[0]["End_time"] == 0, (string)GetObtainData[0]["Ckey"]));
                //if ((double)FullAmountRanking["All"] > 0)
                //{
                //    string FullAmountText = $"总营收 - {basicTools.SplitNumber((double)FullAmountRanking["All"])} R{Environment.NewLine}" +
                //        $"第 {FullAmountRanking["OnWeek"]} 周 - {basicTools.SplitNumber((double)FullAmountRanking["Week"])} R | " +
                //        $"{FullAmountRanking["OnMonth"]} 月份 - {basicTools.SplitNumber((double)FullAmountRanking["Month"])} R";
                //    Img.Mutate(
                //        x => x.DrawText(new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
                //        {
                //            Origin = new PointF(235, 215),
                //            LineSpacing = 1.1f
                //        },
                //        FullAmountText,
                //        Color.Black
                //        )
                //    );
                //}
                //获取排行数据
                //弹幕/金额 恒为10
                //入场/礼物/频次 先为10
                int DMCount, PriceCount, RCCount, GiftCount, DMPCCount;
                DMCount = PriceCount = RCCount = GiftCount = DMPCCount = 10;
                //默认弹幕频次位置
                float DMPCx = 500;
                float DMPCy = 1740;
                //默认弹幕频次数据位置
                float DMPCDtx = 500;
                float DMPCDty = 1795;
                //立绘地址
                string VtbPicPath = $@"{Config.CurrentDirectory}/Vtbspic/{Unid}";
                //是否存在立绘？
                if (Directory.Exists(VtbPicPath))
                {
                    //获取图片路经
                    List<string> imageFiles = Directory.EnumerateFiles(VtbPicPath)
                                              .Where(file => new string[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp" }.Contains(Path.GetExtension(file).ToLower()))
                                              .ToList();
                    //存在图片
                    if (imageFiles.Count != 0)
                    {
                        Random random = new();
                        string selectedImage = imageFiles[random.Next(imageFiles.Count)];
                        //调整入场、礼物、弹幕频率排行数量
                        RCCount = GiftCount = DMPCCount = 4;
                        //调整弹幕频次位置
                        DMPCx = 50;
                        DMPCy = 1940;
                        DMPCDtx = 50;
                        DMPCDty = 2000;
                        //绘制立绘
                        Img.Mutate(x => x.DrawImage(
                            Image.Load(selectedImage),
                            new Point(540, 1500),
                            1
                            )
                        );
                    }
                }
                //金额貌似还可以大一些
                PriceCount = 11;
                JToken Frequency = JToken.Parse(
                    await LivingDataJsonClass.GetFrequency((string)GetObtainData[0]["Ckey"], (int)GetObtainData[0]["End_time"] == 0, DMCount, PriceCount, RCCount, GiftCount, DMPCCount));
                string MoonOrSun = string.Empty;
                //弹幕频次
                if (Frequency["MsgPC"].Any())
                {
                    for (int i = 0; i < Frequency["MsgPC"].Count(); i++)
                    {
                        string Msg = $"{Frequency["MsgPC"][i]["Date"]} ~ {Frequency["MsgPC"][i]["EndDate"]} - {basicTools.SplitNumber((double)Frequency["MsgPC"][i]["Count"])} 条";
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(DMPCDtx, DMPCDty),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Msg,
                            Color.Black));
                        //太阳/月亮
                        MoonOrSun = $"{Config.CurrentDirectory}/Pictures/bili/{(LivingDataJsonClass.IsDayTime(Frequency["MsgPC"][i]["Date"].ToString()) ? "太阳.png" : "月亮.png")}";
                        if (File.Exists(MoonOrSun))
                        {
                            using var image = Image.Load(MoonOrSun);
                            image.Mutate(ctx => ctx.Resize(40, 40));
                            //绘制PNG
                            Img.Mutate(x => x.DrawImage(
                                        image,
                                        new Point((int)DMPCDtx - 40, (int)DMPCDty - 20),
                                        1
                                   )
                             );
                        }
                        DMPCDty += 35;
                    }
                }
                else
                {
                    Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(DMPCDtx, DMPCDty),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "暂无频次排行",
                            Color.Black));
                }
                //礼物排行
                int GiftY = 1795;
                if (Frequency["Gift"].Any())
                {
                    for (int i = 0; i < Frequency["Gift"].Count(); i++)
                    {
                        string Msg = $"{Frequency["Gift"][i]["Gift_Name"]} - {basicTools.SplitNumber((double)Frequency["Gift"][i]["Price"])} R";
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(50, GiftY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Msg,
                            Color.Black));
                        string Ico_Path = Directory.GetFiles($@"{Config.CurrentDirectory}\Gifts")
                            .Where(file => Path.GetFileNameWithoutExtension(file).Contains(Frequency["Gift"][i]["Gift_Name"].ToString()) &&
                            new[] { ".png" }.Contains(Path.GetExtension(file).ToLower()))
                            .FirstOrDefault();
                        if (Ico_Path != null)
                        {
                            using var image = Image.Load(Ico_Path);
                            image.Mutate(ctx => ctx.Resize(38, 38));
                            //绘制盲盒PNG
                            Img.Mutate(x => x.DrawImage(
                                        image,
                                        new Point(10, GiftY - 18),
                                        1
                                   )
                             );
                        }
                        GiftY += 35;
                    }
                }
                else
                {
                    Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(50, GiftY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "暂无礼物排行",
                            Color.Black));
                }
                //入场排行
                int RcY = 1390;
                if (Frequency["Inter"].Any())
                {
                    for (int i = 0; i < Frequency["Inter"].Count(); i++)
                    {
                        string Msg = $"{Frequency["Inter"][i]["Uname"]} - ({Frequency["Inter"][i]["Uid"]}) - {basicTools.SplitNumber((double)Frequency["Inter"][i]["Entry"])} 次";
                        Img.Mutate(x => x.DrawText(
                            new(CreatBiliTools.ResizeToFit(
                                Msg, CreatBiliTools.FontNameXiaoMi, 27, 420))
                            {
                                Origin = new PointF(500, RcY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Msg,
                            Color.Black));
                        RcY += 35;
                    }
                }
                else
                {
                    Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(500, RcY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "暂无入场排行",
                            Color.Black));
                }
                //金额排行
                int PriceY = 940;
                if (Frequency["Price"].Any())
                {
                    for (int i = 0; i < Frequency["Price"].Count(); i++)
                    {
                        string Msg = $"{Frequency["Price"][i]["Uname"]} - ({Frequency["Price"][i]["Uid"]}) - {basicTools.SplitNumber((double)Frequency["Price"][i]["Pirce"])} R";
                        Img.Mutate(x => x.DrawText(
                            new(CreatBiliTools.ResizeToFit(
                                Msg, CreatBiliTools.FontNameXiaoMi, 27, 420))
                            {
                                Origin = new PointF(500, PriceY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Msg,
                            Color.Black));
                        PriceY += 35;
                    }
                }
                else
                {
                    Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(500, PriceY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "暂无金额排行",
                            Color.Black));
                }
                //弹幕排行
                int MsgY = 1390;
                if (Frequency["Msg"].Any())
                {
                    for (int i = 0; i < Frequency["Msg"].Count(); i++)
                    {
                        string Msg = $"{Frequency["Msg"][i]["Uname"]} - ({Frequency["Msg"][i]["Uid"]}) - {basicTools.SplitNumber((double)Frequency["Msg"][i]["Count"])} 条";
                        Img.Mutate(x => x.DrawText(
                            new(CreatBiliTools.ResizeToFit(
                                Msg, CreatBiliTools.FontNameXiaoMi, 27, 420))
                            {
                                Origin = new PointF(50, MsgY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            Msg,
                            Color.Black));
                        MsgY += 35;
                    }
                }
                else
                {
                    Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 27))
                            {
                                Origin = new PointF(50, MsgY),
                                VerticalAlignment = VerticalAlignment.Center,
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "暂无弹幕排行",
                            Color.Black));
                }
                //弹幕频次
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(DMPCx, DMPCy)
                    },
                    "弹幕频次",
                    Color.Black)
                );
                //边框
                Img.Mutate(x => x.DrawImage(
                    CreatBiliTools.LivingTmTag,
                    new Point(0, 0),
                    1
                    )
                );
                //下方提示
                string ButtonText = string.Empty;
                //是否有警告？
                string Warrning = (string)GetObtainData[0]["Warrning_Text"];
                if (!string.IsNullOrEmpty(Warrning))
                {
                    ButtonText += $" - WARRNING - {Warrning}";
                }
                //是否有BANNED？
                int Banned = (int)GetObtainData[0]["Block_Count"];
                if (Banned > 0)
                {
                    ButtonText += $" - BANNED - {Banned}";
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35, ButtonText);
                //图片圆角
                //CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            ////自定义错误
            //catch (LivingDataException pX)
            //{
            //    return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            //}
            ////其他错误
            //catch (Exception pX)
            //{
            //    LogHelper.Info(pX.Message);
            //    return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            //}
        //}

        /// <summary>
        /// 盲盒条件筛选
        /// </summary>
        private static Dictionary<string, string> BlindBoxCheckType = new Dictionary<string, string>()
        {
            {"1","盲盒金额 - 升序" },
            {"2","盲盒盈亏比 - 降序" },
            {"3","盲盒盈亏比 - 升序" },
            {"4","盲盒数量 - 降序" },
            {"5","盲盒数量 - 升序" },
            {"6","最欧盲盒金额 - 降序" },
            {"7","最欧盲盒金额 - 升序" },
            {"8","最非盲盒金额 - 降序" },
            {"9","最非盲盒金额 - 升序" }
        };

        /// <summary>
        /// 查用户盲盒详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="sign2"></param>
        /// <returns></returns>

        public static async Task<Image<Rgba32>> UserDetailsBlindBoxList(string sign, string sign2)
        {
            try
            {
                //获取主包UID
                string VtbUid = await LivingDataJsonClass.GetUserDataAsync(sign);
                if (string.IsNullOrEmpty(VtbUid))
                {
                    throw new LivingDataException("主包ID获取失败！");
                }
                //获取用户UID
                string UserUid = await BiliTools.GetTrueBiliUIDAsync(sign2);
                if (string.IsNullOrEmpty(UserUid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取主包UID
                ulong UVtbid = Convert.ToUInt64(VtbUid);
                //取用户UID
                ulong UUserid = Convert.ToUInt64(UserUid);
                string DetailsDataString = await LivingDataJsonClass.GetUserDetailsBlindBoxList(UVtbid, UUserid);
                if (DetailsDataString.Length == 2)
                {
                    throw new LivingDataException("用户ID没有盲盒数据");
                }
                JToken DetailsData = JToken.Parse(DetailsDataString);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = DetailsData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(UUserid.ToString());
                int pCounts = 0;
                int Count = 0;
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                double YPrice = 0;
                double KPrice = 0;
                //遍历
                foreach (var Data in DetailsData)
                {
                    pCounts++;
                    Count += (int)Data["Count"];
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double Price = (double)Data["Price"];
                    if (Price > 0)
                    {
                        TextColor = Color.Red;
                        UporDrop = "↑";
                        YPrice += Price;
                    }
                    else
                    {
                        TextColor = Color.Green;
                        UporDrop = "↓";
                        KPrice += Price;
                    }
                    EndText = $"「{basicTools.SplitNumber(Price)} R」{UporDrop}";
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {LivingDataJsonClass.ToDateTime((long)Data["Time"]):yyyy-MM-dd HH:mm:ss} - {Data["BlindBox_Name"]}x{(int)Data["Count"]}({basicTools.SplitNumber((double)Data["BlindBox_Price"])} R) > {Data["BlindBox_Gift_Name"]}x{(int)Data["Count"]}({basicTools.SplitNumber((double)Data["BlindBox_Gift_Price"])} R){EndText}",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"共开 {Count} 盒 | 盈 {basicTools.SplitNumber(YPrice)} R | 亏 {basicTools.SplitNumber(Math.Abs(KPrice))} R | 累计 {basicTools.SplitNumber(YPrice + KPrice)} R");
                //计数器
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查用户礼物详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="sign2"></param>
        /// <returns></returns>

        public static async Task<Image<Rgba32>> UserDetailsGiftList(string sign, string sign2)
        {
            try
            {
                //获取主包UID
                string VtbUid = await LivingDataJsonClass.GetUserDataAsync(sign);
                if (string.IsNullOrEmpty(VtbUid))
                {
                    throw new LivingDataException("主包ID获取失败！");
                }
                //获取用户UID
                string UserUid = await BiliTools.GetTrueBiliUIDAsync(sign2);
                if (string.IsNullOrEmpty(UserUid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取主包UID
                ulong UVtbid = Convert.ToUInt64(VtbUid);
                //取用户UID
                ulong UUserid = Convert.ToUInt64(UserUid);
                string DetailsDataString = await LivingDataJsonClass.GetUserGiftList(UVtbid, UUserid);
                if (DetailsDataString.Length == 2)
                {
                    throw new LivingDataException("用户ID没有礼物数据");
                }
                JToken DetailsData = JToken.Parse(DetailsDataString);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = DetailsData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(UUserid.ToString());
                int pCounts = 0;
                double Price = 0;
                //遍历
                foreach (var Data in DetailsData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    Price += (double)Data["TotalGiftValue"];
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {LivingDataJsonClass.ToDateTime((long)Data["Time"]).ToString("yyyy-MM-dd HH:mm:ss")} - {Data["Gift_Name"]} x {Data["Gift_Num"]} ({basicTools.SplitNumber((double)Data["TotalGiftValue"])} R)",
                    Color.Black));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"累计 {basicTools.SplitNumber(Price)} R");
                //计数器
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查盲盒详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>

        public static async Task<Image<Rgba32>> UserBlindBoxList(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有盲盒数据
                if (!await MySQLTools.Table.Queryable<Living_blind_box>().Where(t => t.Vtb_Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有盲盒数据");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                //用户盈亏分析
                JToken UserBoxData = JToken.Parse(await LivingDataJsonClass.GetUserBlindBoxList(Unid));
                int UserBoxDataCount = UserBoxData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //总盈亏分析
                JToken AllBoxData = JToken.Parse(await LivingDataJsonClass.GetVtbBlindBoxList(Unid.ToString(), string.Empty));
                //BILI基础工具
                BasicTools basicTools = new();
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"数量 - {basicTools.SplitNumber((double)AllBoxData[0]["MH_Count"])} 盒 | + {AllBoxData[0]["Max_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Max_Profit"])} R |  - {AllBoxData[0]["Min_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Min_Profit"])} R" +
                    $" | 累计 {basicTools.SplitNumber((double)AllBoxData[0]["YK_Price"])} R");
                //计数器
                int pCounts = 0;
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                //遍历
                foreach (var Data in UserBoxData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double Price = (double)Data["YK_Price"];
                    if (Price > 0)
                    {
                        TextColor = Color.Red;
                        UporDrop = "↑";
                    }
                    else
                    {
                        TextColor = Color.Green;
                        UporDrop = "↓";
                    }
                    EndText = $"金额 - 「{basicTools.SplitNumber(Price)} R」{UporDrop}";
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["User_Uname"]}({Data["User_Uid"]}) {EndText}",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查盲盒数量详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="back"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>

        public static async Task<Image<Rgba32>> UserBlindBoxCountList(string sign, int back = -1)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有盲盒数据
                if (!await MySQLTools.Table.Queryable<Living_blind_box>().Where(t => t.Vtb_Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有盲盒数据");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                //计数器
                int pCounts = 0;
                //用户盈亏分析
                string ckey = string.Empty;
                if (back is not (-1 or 0))
                {
                    ckey = await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).OrderByDescending(t => t.Id).Select(t
                        => t.Ckey).Skip(back - 1).Take(1).FirstAsync();
                    ckey ??= string.Empty;
                }
                JToken UserBoxData = JToken.Parse(await LivingDataJsonClass.GetUserBlindBoxCountList(Unid, ckey));
                int UserBoxDataCount = UserBoxData.Count() * 4;
                string mhMs = string.Empty;
                //盲盒模式
                if (string.IsNullOrEmpty(ckey))
                {
                    mhMs = "A L L";
                }
                else
                {
                    mhMs = "N O." + Math.Abs(back).ToString();
                }
                if (UserBoxDataCount == 0)
                    throw new LivingDataException($"{mhMs}{Environment.NewLine}用户ID没有盲盒数据");
                UserBoxDataCount = 0;
                //BILI基础工具
                BasicTools basicTools = new();
                int Tx = 1;
                //预计算数量
                foreach (var Data in UserBoxData)
                {
                    List<string> MH_Count_msg = [];
                    List<string> MH_Type = [.. Data["MH_Type"].ToString().Split('|')];
                    List<string> MH_Count = [.. Data["MH_Type_Count"].ToString().Split('|')];
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        MH_Count_msg.Add($"{MH_Type[i][..2]} x {MH_Count_Single}");
                    }
                    //绘制文字
                    string Msg = $"{Tx} - {Data["User_Uname"]}({Data["User_Uid"]}) x {basicTools.SplitNumber(Convert.ToInt32(Data["MH_Count"]))}({string.Join(" | ", MH_Count_msg)})";
                    List<string> splitStrings = LivingDataJsonClass.SplitString(Msg, 64);
                    UserBoxDataCount += splitStrings.Count();
                    Tx++;
                    for (int i = 0; i < 3; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }
                        pTexts += 30;
                        UserBoxDataCount++;
                    }
                    int Offect = 0;
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        //加图标
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        string Ico_Path = $@"{Config.CurrentDirectory}\Gifts\{MH_Type[i]}.png";
                        if (File.Exists(Ico_Path))
                        {
                            Offect += 70;
                            float FontF = CreatBiliTools.GetFontsImage($"x {MH_Count_Single}", BiliFonts.FontNameItalic50.Family, 50);
                            Offect += (int)FontF + 10;
                            if (Offect > 550 && i != MH_Type.Count - 1)
                            {
                                Offect = 0;
                                for (int j = 0; j < 3; j++)
                                {
                                    pCounts++;
                                    if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                                    {
                                        pTextLs += 900;
                                        pTexts = 350 - FCounts;
                                    }
                                    pTexts += 30;
                                    UserBoxDataCount++;
                                }
                            }
                        }
                    }
                }
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //总盈亏分析
                JToken AllBoxData = JToken.Parse(await LivingDataJsonClass.GetVtbBlindBoxList(Unid.ToString(), string.Empty, ckey));
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"数量 - {basicTools.SplitNumber((double)AllBoxData[0]["MH_Count"])} 盒 | + {AllBoxData[0]["Max_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Max_Profit"])} R |  - {AllBoxData[0]["Min_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Min_Profit"])} R" +
                    $" | 累计 {basicTools.SplitNumber((double)AllBoxData[0]["YK_Price"])} R");
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                //标识
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic120)
                        {
                            Origin = new PointF(Img.Width - 50, 60),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        mhMs,
                        Color.FromRgba(255, 0, 0, 35)));
                //定义初始宽度高度
                pWidths = 900;
                pHights = 350;
                pTexts = 350;
                pTextLs = 80;
                FCounts = 100;
                //计数器
                pCounts = 0;
                Tx = 1;
                //遍历
                foreach (var Data in UserBoxData)
                {
                    List<string> MH_Count_msg = [];
                    List<string> MH_Type = [.. Data["MH_Type"].ToString().Split('|')];
                    List<string> MH_Count = [.. Data["MH_Type_Count"].ToString().Split('|')];
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        MH_Count_msg.Add($"{MH_Type[i][..2]} x {MH_Count_Single}");
                    }
                    //绘制文字
                    string Msg = $"{Tx} - {Data["User_Uname"]}({Data["User_Uid"]}) x {basicTools.SplitNumber(Convert.ToInt32(Data["MH_Count"]))}({string.Join(" | ", MH_Count_msg)})";
                    List<string> splitStrings = LivingDataJsonClass.SplitString(Msg, 64);
                    for (int i = 0; i < splitStrings.Count; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }

                        //绘制文本
                        Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy21)
                            {
                                HorizontalAlignment = HorizontalAlignment.Left,
                                TextAlignment = TextAlignment.Center,
                                Origin = new PointF(pTextLs, pTexts - 90)
                            },
                        splitStrings[i], TextColor));

                        pTexts += 30;
                    }
                    Tx++;
                    for (int i = 0; i < 3; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }
                        pTexts += 30;
                    }
                    int Offect = 0;
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        //加图标
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        string Ico_Path = $@"{Config.CurrentDirectory}\Gifts\{MH_Type[i]}.png";
                        if (File.Exists(Ico_Path))
                        {
                            using var image = Image.Load(Ico_Path);
                            image.Mutate(ctx => ctx.Resize(70, 70));
                            //绘制盲盒PNG
                            Img.Mutate(x => x.DrawImage(
                                        image,
                                        new Point(pTextLs + Offect, pTexts + 30 - 120 - 90),
                                        1
                                   )
                             );
                            //绘制文字
                            Offect += 70;
                            Img.Mutate(x => x.DrawText(
                                new(BiliFonts.FontNameItalic50)
                                {
                                    Origin = new PointF(pTextLs + Offect + 10, pTexts + 40 - 120 - 90),
                                },
                                $"x {MH_Count_Single}",
                                Color.FromRgba(255, 0, 0, 75)));
                            float FontF = CreatBiliTools.GetFontsImage($"x {MH_Count_Single}", BiliFonts.FontNameItalic50.Family, 50);
                            Offect += (int)FontF + 10;

                            if (Offect > 550 && i != MH_Type.Count - 1)
                            {
                                Offect = 0;
                                for (int j = 0; j < 3; j++)
                                {
                                    pCounts++;
                                    if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                                    {
                                        pTextLs += 900;
                                        pTexts = 350 - FCounts;
                                    }
                                    pTexts += 30;
                                }
                            }
                        }
                    }
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查盲盒礼物详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="back"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>

        public static async Task<Image<Rgba32>> UserBlindBoxGiftList(string sign, int back = -1)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有盲盒数据
                if (!await MySQLTools.Table.Queryable<Living_blind_box>().Where(t => t.Vtb_Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有盲盒数据");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                //计数器
                int pCounts = 0;
                //用户盈亏分析
                string ckey = string.Empty;
                if (back is not (-1 or 0))
                {
                    ckey = await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).OrderByDescending(t => t.Id).Select(t
                        => t.Ckey).Skip(back - 1).Take(1).FirstAsync();
                    ckey ??= string.Empty;
                }
                JToken UserBoxData = JToken.Parse(await LivingDataJsonClass.GetUserBlindBoxGiftList(Unid, ckey));
                int UserBoxDataCount = UserBoxData.Count() * 4;
                string mhMs = string.Empty;
                //盲盒模式
                if (string.IsNullOrEmpty(ckey))
                {
                    mhMs = "A L L";
                }
                else
                {
                    mhMs = "N O." + Math.Abs(back).ToString();
                }
                if (UserBoxDataCount == 0)
                    throw new LivingDataException($"{mhMs}{Environment.NewLine}用户ID没有盲盒数据");
                UserBoxDataCount = 0;
                //BILI基础工具
                BasicTools basicTools = new();
                int Tx = 1;
                //预计算数量
                foreach (var Data in UserBoxData)
                {
                    List<string> MH_Count_msg = [];
                    List<string> MH_Type = [.. Data["GF_Type"].ToString().Split('|')];
                    List<string> MH_Count = [.. Data["GF_Type_Count"].ToString().Split('|')];
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        MH_Count_msg.Add($"{MH_Type[i]} x {MH_Count_Single}");
                    }
                    //绘制文字
                    string Msg = $"{Tx} - {Data["User_Uname"]}({Data["User_Uid"]}) x {basicTools.SplitNumber(Convert.ToInt32(Data["GF_Count"]))}({string.Join(" | ", MH_Count_msg)})";
                    List<string> splitStrings = LivingDataJsonClass.SplitString(Msg, 64);
                    UserBoxDataCount += splitStrings.Count();
                    Tx++;
                    for (int i = 0; i < 3; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }
                        pTexts += 30;
                        UserBoxDataCount++;
                    }
                    int Offect = 0;
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        //加图标
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        string Ico_Path = $@"{Config.CurrentDirectory}\Gifts\{MH_Type[i]}.png";
                        if (File.Exists(Ico_Path))
                        {
                            Offect += 70;
                            float FontF = CreatBiliTools.GetFontsImage($"x {MH_Count_Single}", BiliFonts.FontNameItalic50.Family, 50);
                            Offect += (int)FontF + 10;
                            if (Offect > 550 && i != MH_Type.Count - 1)
                            {
                                Offect = 0;
                                for (int j = 0; j < 3; j++)
                                {
                                    pCounts++;
                                    if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                                    {
                                        pTextLs += 900;
                                        pTexts = 350 - FCounts;
                                    }
                                    pTexts += 30;
                                    UserBoxDataCount++;
                                }
                            }
                        }
                    }
                }
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //总盈亏分析
                JToken AllBoxData = JToken.Parse(await LivingDataJsonClass.GetVtbBlindBoxList(Unid.ToString(), string.Empty, ckey));
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"数量 - {basicTools.SplitNumber((double)AllBoxData[0]["MH_Count"])} 盒 | + {AllBoxData[0]["Max_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Max_Profit"])} R |  - {AllBoxData[0]["Min_Profit_BlindBoxName"]} {basicTools.SplitNumber((double)AllBoxData[0]["Min_Profit"])} R" +
                    $" | 累计 {basicTools.SplitNumber((double)AllBoxData[0]["YK_Price"])} R");
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                //标识
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic120)
                        {
                            Origin = new PointF(Img.Width - 50, 60),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        mhMs,
                        Color.FromRgba(255, 0, 0, 35)));
                //定义初始宽度高度
                pWidths = 900;
                pHights = 350;
                pTexts = 350;
                pTextLs = 80;
                FCounts = 100;
                //计数器
                pCounts = 0;
                Tx = 1;
                //遍历
                foreach (var Data in UserBoxData)
                {
                    List<string> MH_Count_msg = [];
                    List<string> MH_Type = [.. Data["GF_Type"].ToString().Split('|')];
                    List<string> MH_Count = [.. Data["GF_Type_Count"].ToString().Split('|')];
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        MH_Count_msg.Add($"{MH_Type[i]} x {MH_Count_Single}");
                    }
                    //绘制文字
                    string Msg = $"{Tx} - {Data["User_Uname"]}({Data["User_Uid"]}) x {basicTools.SplitNumber(Convert.ToInt32(Data["GF_Count"]))}({string.Join(" | ", MH_Count_msg)})";
                    List<string> splitStrings = LivingDataJsonClass.SplitString(Msg, 64);
                    for (int i = 0; i < splitStrings.Count; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }

                        //绘制文本
                        Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy21)
                            {
                                HorizontalAlignment = HorizontalAlignment.Left,
                                TextAlignment = TextAlignment.Center,
                                Origin = new PointF(pTextLs, pTexts - 90)
                            },
                        splitStrings[i], TextColor));

                        pTexts += 30;
                    }
                    Tx++;
                    for (int i = 0; i < 3; i++)
                    {
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }
                        pTexts += 30;
                    }
                    int Offect = 0;
                    for (int i = 0; i < MH_Type.Count; i++)
                    {
                        //加图标
                        string MH_Count_Single = basicTools.SplitNumber(Convert.ToInt32(MH_Count[i]));
                        string Ico_Path = $@"{Config.CurrentDirectory}\Gifts\{MH_Type[i]}.png";
                        if (File.Exists(Ico_Path))
                        {
                            using var image = Image.Load(Ico_Path);
                            image.Mutate(ctx => ctx.Resize(70, 70));
                            //绘制盲盒PNG
                            Img.Mutate(x => x.DrawImage(
                                        image,
                                        new Point(pTextLs + Offect, pTexts + 30 - 120 - 90),
                                        1
                                   )
                             );
                            //绘制文字
                            Offect += 70;
                            Img.Mutate(x => x.DrawText(
                                new(BiliFonts.FontNameItalic50)
                                {
                                    Origin = new PointF(pTextLs + Offect + 10, pTexts + 40 - 120 - 90),
                                },
                                $"x {MH_Count_Single}",
                                Color.FromRgba(255, 0, 0, 75)));
                            float FontF = CreatBiliTools.GetFontsImage($"x {MH_Count_Single}", BiliFonts.FontNameItalic50.Family, 50);
                            Offect += (int)FontF + 10;

                            if (Offect > 550 && i != MH_Type.Count - 1)
                            {
                                Offect = 0;
                                for (int j = 0; j < 3; j++)
                                {
                                    pCounts++;
                                    if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                                    {
                                        pTextLs += 900;
                                        pTexts = 350 - FCounts;
                                    }
                                    pTexts += 30;
                                }
                            }
                        }
                    }
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取主包盲盒排行电池/盈亏比排行
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> VtbBlindBoxList(string sign = "0", string type = "")
        {
            //查单一用户？
            try
            {
                bool Single = sign != "0";
                ulong Unid = 0;
                if (Single)
                {
                    //获取UID
                    string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                    if (string.IsNullOrEmpty(Uid))
                    {
                        throw new LivingDataException("用户ID获取失败！");
                    }
                    //取UID
                    Unid = Convert.ToUInt64(Uid);
                }
                //请求API
                string BoxListDataString = await LivingDataJsonClass.GetVtbBlindBoxList("0", type);
                //是否有数据
                if (BoxListDataString.Length == 2)
                {
                    if (Single)
                    {
                        throw new LivingDataException("当前检索用户暂时没有盲盒数据");
                    }
                    throw new LivingDataException("盲盒列表为空！");
                }
                //解析
                JToken BoxListData = JToken.Parse(BoxListDataString);
                //BILI基础工具
                BasicTools basicTools = new();
                //定义初始宽度高度
                int pWidth = 900;
                int pHight = 350;
                int pAnchors = 350;
                int pAnchorsL = 80;
                int FCount = 220;
                int pCount = 0;
                CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, BoxListData.Count(), FCount);
                Image<Rgba32> Img = new(pWidth, pHight, Color.White);
                //遍历成图
                for (int i = 0; i < BoxListData.Count(); i++)
                {
                    pCount++;
                    int groupIndex = (pCount - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCount != 1)
                    {
                        pAnchorsL += 900;
                        pAnchors = 350 - FCount;
                    }
                    RichTextOptions options = new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        //文字位置
                        Origin = new PointF(pAnchorsL, pAnchors)
                    };
                    string EndText = string.Empty;
                    //初始颜色
                    Color TextColor = Color.Black;
                    //判定追加文本
                    switch (type)
                    {
                        case "2":
                        case "3":
                            EndText = $"盈亏比 - {BoxListData[i]["YK_B"]}";
                            break;
                        case "4":
                        case "5":
                            EndText = $"数量 - {BoxListData[i]["MH_Count"]} 个";
                            break;
                        case "6":
                        case "7":
                            EndText = $"最欧 - {BoxListData[i]["Max_Profit_BlindBoxName"]}({BoxListData[i]["Max_Profit"]} R)";
                            break;
                        case "8":
                        case "9":
                            EndText = $"最非 - {BoxListData[i]["Min_Profit_BlindBoxName"]}({BoxListData[i]["Min_Profit"]} R)";
                            break;
                        default:
                            double Price = (double)BoxListData[i]["YK_Price"];
                            string UporDrop = string.Empty;
                            if (Price > 0)
                            {
                                TextColor = Color.Red;
                                UporDrop = "↑";
                            }
                            else
                            {
                                TextColor = Color.Green;
                                UporDrop = "↓";
                            }
                            EndText = $"金额 - 「{Price} R」{UporDrop}";
                            break;
                    }
                    //匹配ID
                    if ((ulong)BoxListData[i]["Vtb_Uid"] == Unid)
                    {
                        TextColor = Color.Blue;
                    }
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                        options,
                        $"{pCount} - {BoxListData[i]["Vtb_Uname"]}({BoxListData[i]["Vtb_Uid"]}) {EndText}",
                        TextColor));
                    //文字每次加
                    pAnchors += 30;
                }
                //标题
                string Title = string.Empty;
                //没找到类型
                if (!BlindBoxCheckType.TryGetValue(type, out Title))
                {
                    Title = "盲盒金额 - 降序";
                }
                //if (Single)
                //{
                //    Title = $"{BoxListData[0]["Vtb_Uname"]}の盲盒详情";
                //}
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //绘制顶部标题
                CreatBiliTools.CreatTopRank(ref Img, Title);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                //返回图片
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 盲盒大盘
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBlindBoxCharts(string sign) 
        {
            try 
            {
                ulong Unid = 0;
                if (sign != "0")
                {
                    //获取UID
                    string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                    if (string.IsNullOrEmpty(Uid))
                    {
                        throw new LivingDataException("用户ID获取失败！");
                    }
                    //取UID
                    Unid = Convert.ToUInt64(Uid);
                    ////是否在库
                    //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                    //{
                    //    throw new LivingDataException("用户ID不在监听列表");
                    //}
                    //是否有盲盒数据
                    if (!await MySQLTools.Table.Queryable<Living_blind_box>().Where(t => t.Vtb_Uid == Unid).AnyAsync())
                    {
                        throw new LivingDataException("用户ID没有盲盒数据");
                    }
                }
                string data = await LivingDataJsonClass.GetBlindBoxChartsData(Unid);
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetBlindBoxBytesAsync(data));
                //格式化
                JToken jTokenData = JToken.Parse(data);
                //上三角符号
                Img.Mutate(x => x.DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       VerticalAlignment = VerticalAlignment.Top,
                       HorizontalAlignment = HorizontalAlignment.Left,
                       LineSpacing = 1.5f,
                       Origin = new PointF(105, 205)
                   },
                   $"▲ {jTokenData["Profit_Main"].First["BlindBox_Name"]}",
                   Color.Red));
                //下三角符号
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                    {
                        VerticalAlignment = VerticalAlignment.Top,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        LineSpacing = 1.5f,
                        Origin = new PointF(105, 255)
                    },
                    $"▼ {jTokenData["Profit_Main"].Last["BlindBox_Name"]}",
                    Color.Green));
                //BILI基础工具
                BasicTools basicTools = new();
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 25))
                    {
                        VerticalAlignment = VerticalAlignment.Top,
                        HorizontalAlignment = HorizontalAlignment.Left,
                        LineSpacing = 1.5f,
                        Origin = new PointF(105, 305)
                    },
                    $"Tips: {jTokenData["Profit_Main"].First["BlindBox_Name"]}" +
                    $"共开{basicTools.SplitNumber((double)jTokenData["Profit_Main"].First["BlindBox_Count"])}盒，" +
                    $"爆出了{basicTools.SplitNumber((double)jTokenData["Profit_Main"].First["Total_Gift_Price"])}R的礼物，" +
                    $"盈利金额为{basicTools.SplitNumber((double)jTokenData["Profit_Main"].First["Profit_Amount"])}R。建议首开{jTokenData["Profit_Main"].First["BlindBox_Name"]}{Environment.NewLine}" +
                    $"{jTokenData["Profit_Main"].Last["BlindBox_Name"]}" +
                    $"共开{basicTools.SplitNumber((double)jTokenData["Profit_Main"].Last["BlindBox_Count"])}盒，" +
                    $"爆出了{basicTools.SplitNumber((double)jTokenData["Profit_Main"].Last["Total_Gift_Price"])}R的礼物，" +
                    $"亏损金额为{basicTools.SplitNumber((double)jTokenData["Profit_Main"].Last["Profit_Amount"])}R。建议不要开{jTokenData["Profit_Main"].Last["BlindBox_Name"]}{Environment.NewLine}" +
                    $"总投入数量：{basicTools.SplitNumber((double)jTokenData["Main"]["BlindBox_Count"])}盒，" +
                    $"总投入金额：{basicTools.SplitNumber((double)jTokenData["Main"]["Total_Price"])}R，" +
                    $"爆出了{basicTools.SplitNumber((double)jTokenData["Main"]["Total_Gift_Price"])}R的礼物，" +
                    $"大盘获利金额为{basicTools.SplitNumber((double)jTokenData["Main"]["Profit_Amount"])}R"
                    ,
                    Color.Black));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 445)
                    },
                    "盲盒盈亏",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 445)
                    },
                    "盲盒盈亏比分布",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 945)
                    },
                    "盲盒数量",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 945)
                    },
                    "盲盒投入分布",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(50, 1455)
                    },
                    $"{jTokenData["Profit_Main"].First["BlindBox_Name"]}礼物分布",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1520, 135)
                    },
                    $"盲盒近{jTokenData["Blinds_Days"].Count()}日走势",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1520, 645)
                    },
                    $"盲盒近{jTokenData["Blinds_Weeks"].Count()}周走势",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1520, 1150)
                    },
                    $"盲盒近{jTokenData["Blinds_Months"].Count()}月走势",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1520, 1645)
                    },
                    $"盲盒近{jTokenData["Blinds_Years"].Count()}年走势",
                    Color.Black)
                 .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2500, 115)
                    },
                    $"盲盒近{jTokenData["Blinds_Days"].Count()}日/{jTokenData["Blinds_Weeks"].Count()}周/{jTokenData["Blinds_Months"].Count()}月/{jTokenData["Blinds_Years"].Count()}年详细走势",
                    Color.Black));
                //修饰
                Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(270, 190),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            $"Blind Box Plate".ToUpper(),
                            Color.FromRgba(255, 0, 0, 55)));
                if (sign != "0")
                {
                    //头部
                    JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                    //绘制标题部分
                    CreatBiliTools.CreatTitleText(ref Img,
                        (string)PersonalCard["info"]["face"],
                        $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                        $"UID:{Unid}" +
                        $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                        $"");
                }
                else 
                {
                    //大标题部
                    Img.Mutate(x => x.DrawText(
                        new(new Font(CreatBiliTools.FontNameXiaoMi, 140, FontStyle.Italic))
                        {
                            Origin = new PointF(80, 30)
                        },
                        "盲盒大盘",
                        Color.Black));
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                //返回图片
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }
            
        /// <summary>
        /// 获取直播场次列表
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBiliLiveList(string sign, int max = 50)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //获取数据
                JToken VtbCKeyData = JToken.Parse(await LivingDataJsonClass.GetObtainSession(Unid, max));
                //BILI基础工具
                BasicTools basicTools = new();
                //成图初始化配置
                int VtbCkeyCount = VtbCKeyData.Count();
                //定义初始宽度高度
                int pWidth = 900;
                int pHight = 350;
                int pAnchors = 350;
                int pAnchorsL = 40;
                int FCount = 70;
                int pCount = 0;
                CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, VtbCkeyCount, FCount);
                Image<Rgba32> Img = new(pWidth, pHight, Color.White);
                //绘制头部图片
                CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.LivingList);
                //累计值统计
                int DMCount, RCCount, GiftCount, SCCount, CAPCount;
                DMCount = RCCount = GiftCount = SCCount = CAPCount = 0;
                double Gold_Gift_Price = 0;
                //遍历内容
                for (int i = 0; i < VtbCkeyCount; i++)
                {
                    JToken VtbData = VtbCKeyData[i];
                    //累计值
                    Gold_Gift_Price += (double)VtbData["Gold_Gift_Price"];
                    DMCount += (int)VtbData["DM_Count"];
                    RCCount += (int)VtbData["RC_Count"];
                    GiftCount += (int)VtbData["Gold_Gift_Count"];
                    SCCount += (int)VtbData["SC_Count"];
                    CAPCount += (int)VtbData["CAP_Count"];
                    //封面是否为空
                    string Cover = (string)VtbData["Cover"];
                    if (string.IsNullOrEmpty(Cover))
                    {
                        Cover = (string)VtbData["Frame"];
                    }
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)VtbData["Cover"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)VtbData["Title"],
                        $"时间 - {new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)VtbData["Living_time"]):yyyy-MM-dd HH:mm} - {((double)VtbData["End_time"] == 0 ? "正在直播中" : new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)VtbData["End_time"])):MM-dd HH:mm}{Environment.NewLine}" +
                        $"弹幕 - {basicTools.SplitNumber((double)VtbData["DM_Count"])} 条 | 入场 - {basicTools.SplitNumber((double)VtbData["RC_Count"])} 次 | 礼物 - {basicTools.SplitNumber((double)VtbData["Gold_Gift_Count"])} 个{Environment.NewLine}" +
                        $"营收 - {basicTools.SplitNumber((double)VtbData["Gold_Gift_Price"])} R | SC - {basicTools.SplitNumber((double)VtbData["SC_Count"])} 个 | 上船 - {basicTools.SplitNumber((double)VtbData["CAP_Count"])} 船", 350, 200, 120, -26);
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 50, pAnchors + 30 - 270),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{i + 1}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
                //获取个人房间号信息
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{Uid}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"弹幕 - {basicTools.SplitNumber(DMCount)} 条 | 入场 - {basicTools.SplitNumber(RCCount)} 次 | 礼物 - {basicTools.SplitNumber(GiftCount)} 个{Environment.NewLine}" +
                    $"营收 - {basicTools.SplitNumber(Gold_Gift_Price)} R | SC - {basicTools.SplitNumber(SCCount)} 个 | 上船 - {basicTools.SplitNumber(CAPCount)} 船");
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                //绘制
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 获取词云数据
        /// </summary>
        /// <param name="ckey"></param>
        /// <param name="living"></param>
        /// <returns></returns>
        public static async Task<string> GetWrods(string ckey, bool living)
        {
            //直播标识 直播中0 直播完毕1
            int Livint = living ? 0 : 1;
            //词云图片路经
            string cyPath = $"{Config.CurrentDirectory}/Cypic/{ckey}_{Livint}.png";
            //路经是否存在
            if (!Directory.Exists($"{Config.CurrentDirectory}/Cypic"))
                Directory.CreateDirectory($"{Config.CurrentDirectory}/Cypic");
            //如果不在直播
            if (Livint != 0 && File.Exists(cyPath))
            {
                return cyPath;
            }
            List<string> TextList = await MySQLTools.Live_Table.Queryable<Living_data>().AS(ckey).
               Where(t => t.Type == 1 || t.Type == 4).Select(t => t.Text).ToListAsync();
            if (TextList.Count == 0)
            {
                TextList.Add("暂无词云数据！");
            }
            var segmenter = new JiebaSegmenter();
            var words = new ConcurrentBag<string>();
            //停用词
            HashSet<string> stopWords = ["哈哈哈", "哈哈哈哈", "哈哈", "哈", "dog"];
            Parallel.ForEach(TextList, (text) =>
            {
                var cutWords = segmenter.Cut(text, cutAll: true).Where(w => w.Length > 1 && !stopWords.Contains(w));
                foreach (var word in cutWords)
                {
                    words.Add(word);
                }
            });
            var frequencies = words.AsParallel().GroupBy(x => x).ToDictionary(x => x.Key, x => x.Count());
            var wordScoreList = frequencies.Select(kvp => new WordScore(kvp.Key, kvp.Value)).ToList();
            //词云
            WordCloud wc = WordCloud.Create(new WordCloudOptions(900, 380, wordScoreList)
            {
                MinFontSize = 20,
                FontManager = new FontManager([SkiaSharp.SKTypeface.FromFamilyName("MiSans VF")])
            });
            using var skBitmap = wc.ToSKBitmap();
            byte[] pngBytes = skBitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100).AsSpan().ToArray();
            File.WriteAllBytes(cyPath, pngBytes);
            return cyPath;
        }

        /// <summary>
        /// 添加/移除 返回状态图片
        /// </summary>
        /// <param name="PersonalCard"></param>
        /// <param name="text"></param>
        /// <param name="state"></param>
        /// <returns></returns>
        private static Image<Rgba32> CreatInfoImg(JToken PersonalCard, string text, string state)
        {
            //绘图
            Image<Rgba32> Img = new(900, 260, Color.White);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{PersonalCard["info"]["uid"]}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"房间号 - {PersonalCard["room_id"]} | 状态 - 「{state}」");
            //标识
            Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontNameItalic120)
                    {
                        Origin = new PointF(Img.Width - 50, 90),
                        HorizontalAlignment = HorizontalAlignment.Right,
                    },
                    string.Join(" ", text.ToCharArray()),
                    Color.FromRgba(255, 0, 0, 35)));
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            //返回图片
            return Img;
        }

        /// <summary>
        /// 查封禁/警告记录详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>
        public static async Task<Image<Rgba32>> UserOffWarrningList(string sign, int type = 2)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //获取记录数据
                JToken GetRecordData = JToken.Parse(
                    await MySQLTools.Table.Queryable<Living_room_event>().
                    Where(t => t.Vtb_Uid == Unid && t.Type == type).
                    OrderByDescending(t => t.Time).
                    ToJsonAsync());
                //是否有违规记录数据
                if (!GetRecordData.Any())
                {
                    throw new LivingDataException("用户ID没有违规数据");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = GetRecordData.Count();
                //提前获取数量
                int TrueInfoCount = 0;
                foreach (var Data in GetRecordData)
                {
                    List<string> SplitString = LivingDataJsonClass.SplitString((string)Data["Text"]);
                    TrueInfoCount += SplitString.Count;
                }
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, TrueInfoCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"共有 {UserBoxDataCount} 条被{(type == 3 ? "切断" : "警告")}记录");
                // 计数器
                int pCounts = 0;
                // 遍历
                foreach (var Data in GetRecordData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    List<string> splitStrings = LivingDataJsonClass.SplitString((string)Data["Text"]);
                    DrawText(Img, Data, pTextLs, pTexts, $"{LivingDataJsonClass.ToDateTime((long)Data["Time"]):yyyy-MM-dd HH:mm:ss} - {splitStrings[0]}");
                    pTexts += 30;
                    for (int i = 1; i < splitStrings.Count; i++)
                    {
                        pCounts++;
                        groupIndex = (pCounts - 1) % 200;
                        if (groupIndex == 0 && pCounts != 1)
                        {
                            pTextLs += 900;
                            pTexts = 350 - FCounts;
                        }
                        DrawText(Img, Data, pTextLs, pTexts, $"                                             {splitStrings[i]}");
                        pTexts += 30;
                    }
                }
                // 绘制文本的辅助方法
                void DrawText(Image Img, dynamic Data, float pTextLs, float pTexts, string text)
                {
                    Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy21)
                        {
                            TextAlignment = TextAlignment.Center,
                            Origin = new PointF(pTextLs, pTexts)
                        },
                        text,
                        Color.Black));
                }
                //修饰
                Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(type == 3 ? 380 : 300, 60),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            $"{(type == 3 ? "CUT OFF" : "WARRNING")}",
                            Color.FromRgba(255, 0, 0, 55)));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查红包记录详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>

        public static async Task<Image<Rgba32>> UserRedRecordList(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //获取记录数据
                JToken GetRecordData = JToken.Parse(
                    await MySQLTools.Table.Queryable<Living_red_envelope>().
                    Where(t => t.Vtb_Uid == Unid).
                    OrderByDescending(t => t.Time).
                    ToJsonAsync());
                //是否有红包记录数据
                if (!GetRecordData.Any())
                {
                    throw new LivingDataException("用户ID没有红包数据");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = GetRecordData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                //计数器
                int pCounts = 0;
                //累计金额
                double Pirce = 0;
                //遍历
                foreach (var Data in GetRecordData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double price = (double)Data["Red_Price"] / 20 / 10;
                    Pirce += price;
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{LivingDataJsonClass.ToDateTime((long)Data["Time"]):yyyy-MM-dd HH:mm:ss} - " +
                    $"{Data["User_Uname"]}({Data["User_Uid"]}) - {price} R",
                    Color.Black));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"累计 - {UserBoxDataCount} 个 | 总额 - {basicTools.SplitNumber(Pirce)} R");
                //修饰
                Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(330, 60),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            $"envelope".ToUpper(),
                            Color.FromRgba(255, 0, 0, 55)));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查BAN记录详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>

        public static async Task<Image<Rgba32>> UserBanList(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //获取记录数据
                JToken GetRecordData = JToken.Parse(
                    await MySQLTools.Table.Queryable<Living_room_event>().
                    Where(t => t.Vtb_Uid == Unid && t.Type == 1).
                    OrderByDescending(t => t.Time).
                    ToJsonAsync());
                //是否有违规记录数据
                if (!GetRecordData.Any())
                {
                    throw new LivingDataException("用户ID没有BAN记录");
                }
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Unid.ToString());
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = GetRecordData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"共有 {UserBoxDataCount} 个BAN记录");
                //计数器
                int pCounts = 0;
                //遍历
                foreach (var Data in GetRecordData)
                {
                    pCounts++;
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{LivingDataJsonClass.ToDateTime((long)Data["Time"]):yyyy-MM-dd HH:mm:ss} - {Data["User_Name"]}({Data["User_Uid"]})",
                    Color.Black));
                    //文字每次加
                    pTexts += 30;
                }
                //修饰
                Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(400, 60),
                                HorizontalAlignment = HorizontalAlignment.Left,
                            },
                            "BANNED",
                            Color.FromRgba(255, 0, 0, 55)));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }
        /// <summary>
        /// 获取盲盒类型（时间）
        /// </summary>
        /// <param name="vtbuid"></param>
        /// <param name="date"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetBlindBoxType(string vtbuid, string date = "")
        {
            try
            {
                //获取主包UID
                string VtbUid = await LivingDataJsonClass.GetUserDataAsync(vtbuid);
                if (string.IsNullOrEmpty(VtbUid))
                {
                    throw new LivingDataException("主包ID获取失败！");
                }
                ulong VtbID = ulong.Parse(VtbUid);
                //查询盲盒类型数据
                var DetailsDataString = await LivingDataJsonClass.GetBlindBoxType(VtbID, date);
                if (DetailsDataString.Item1.Length == 2)
                {
                    throw new LivingDataException("主包ID没有盲盒数据");
                }
                JToken DetailsData = JToken.Parse(DetailsDataString.Item1);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 100;
                int UserBoxDataCount = DetailsData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(VtbID.ToString());
                int pCounts = 0;
                int Count = 0;
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                double YPrice = 0;
                double KPrice = 0;
                //遍历
                foreach (var Data in DetailsData)
                {
                    pCounts++;
                    Count += (int)Data["Count"];
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double Price = (double)Data["Price"];

                    if (Price > 0)
                    {
                        TextColor = Color.Red;
                        UporDrop = "↑";
                        YPrice += Price;
                    }
                    else if (Price == 0)
                    {
                        TextColor = Color.Black;
                        UporDrop = "-";
                    }
                    else
                    {
                        TextColor = Color.Green;
                        UporDrop = "↓";
                        KPrice += Price;
                    }
                    EndText = $"「{basicTools.SplitNumber(Price)} R」{UporDrop}";
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["BlindBox_Name"]} x {(int)Data["Count"]} ({basicTools.SplitNumber((double)Data["BlindBox_Price"])} R) > ({basicTools.SplitNumber((double)Data["BlindBox_Gift_Price"])} R){EndText}",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"共开 {Count} 盒{(!string.IsNullOrEmpty(DetailsDataString.Item2) ? $" | 时间范围 - {DetailsDataString.Item2}" : " | 时间范围 - 全部检索")}");
                //计数器
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;

            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 查用户盲盒类型详情（时间）
        /// </summary>
        /// <param name="vtbuid"></param>
        /// <param name="type"></param>
        /// <param name="date"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> UserDetailsBlindBoxListType(string vtbuid, string type, string date)
        {
            try
            {
                if (string.IsNullOrEmpty(type))
                {
                    throw new LivingDataException("盲盒名称不能为空！");
                }
                //获取主包UID
                string VtbUid = await LivingDataJsonClass.GetUserDataAsync(vtbuid);
                if (string.IsNullOrEmpty(VtbUid))
                {
                    throw new LivingDataException("主包ID获取失败！");
                }
                ulong VtbID = ulong.Parse(VtbUid);
                //查询盲盒类型数据
                var DetailsDataString = await LivingDataJsonClass.GetBlindBoxUserType(VtbID, type, date);
                if (DetailsDataString.Item1.Length == 2)
                {
                    throw new LivingDataException("主包ID没有盲盒数据");
                }
                JToken DetailsData = JToken.Parse(DetailsDataString.Item1);
                //定义初始宽度高度
                int pWidths = 900;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 75;
                int UserBoxDataCount = DetailsData.Count();
                CreatBiliTools.CreatImgBasic(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights, Color.White);
                //BILI基础工具
                BasicTools basicTools = new();
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(VtbID.ToString());
                int pCounts = 0;
                int Count = 0;
                string UporDrop = string.Empty;
                string EndText = string.Empty;
                Color TextColor = Color.Black;
                double YPrice = 0;
                double KPrice = 0;
                //遍历
                foreach (var Data in DetailsData)
                {
                    pCounts++;
                    Count += (int)Data["Count"];
                    int groupIndex = (pCounts - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCounts != 1)
                    {
                        pTextLs += 900;
                        pTexts = 350 - FCounts;
                    }
                    double Price = (double)Data["Price"];

                    if (Price > 0)
                    {
                        TextColor = Color.Red;
                        UporDrop = "↑";
                        YPrice += Price;
                    }
                    else if (Price == 0)
                    {
                        TextColor = Color.Black;
                        UporDrop = "-";
                    }
                    else
                    {
                        TextColor = Color.Green;
                        UporDrop = "↓";
                        KPrice += Price;
                    }
                    EndText = $"「{basicTools.SplitNumber(Price)} R」{UporDrop}";
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        Origin = new PointF(pTextLs, pTexts)
                    },
                    $"{pCounts} - {Data["User_Uname"]}({Data["User_Uid"]}) x{(int)Data["Count"]}{EndText}",
                    TextColor));
                    //文字每次加
                    pTexts += 30;
                }
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{PersonalCard["info"]["uid"]}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"共开 {Count} 盒 | 盈 {basicTools.SplitNumber(YPrice)} R | 亏 {basicTools.SplitNumber(Math.Abs(KPrice))} R | 累计 {basicTools.SplitNumber(YPrice + KPrice)} R{Environment.NewLine}" +
                    $"盲盒类型 - {DetailsData[0]["BlindBox_Name"]}{(!string.IsNullOrEmpty(DetailsDataString.Item2) ? $" | 时间范围 - {DetailsDataString.Item2}" : " | 时间范围 - 全部检索")}");
                //计数器
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }
    }
}
