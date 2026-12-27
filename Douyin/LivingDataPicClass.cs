using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MySQLData;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.MySQLData.WebApplicationAPI.MySQLData;
using WebApplicationAPI.BiliBasic;
using Image = SixLabors.ImageSharp.Image;
using SqlSugar;

namespace WebApplicationAPI.Douyin
{
    public class LivingDataPicClass
    {
        /// <summary>
        /// 获取直播场次列表
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetDouyinLiveList(string sign, int max = 50)
        {
            try
            {
                //获取用户基础数据
                var UserMesg = await LivingDataJsonClass.GetUserDataAsync(sign) ??
                    throw new LivingDataException("用户不在监听列表");
                ulong Unid = UserMesg.Roomid;
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Douyin_Living_list>().Where(t => t.Roomid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户没有直播数据");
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
                int DMCount, RCCount, GiftCount,FollowCount,ShareCount;
                DMCount = RCCount = GiftCount = FollowCount = ShareCount = 0;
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
                    FollowCount += (int)VtbData["Follow"];
                    ShareCount += (int)VtbData["Share"];
                    string Cover = (string)VtbData["Cover"];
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
                        $"营收 - {basicTools.SplitNumber((double)VtbData["Gold_Gift_Price"])} R | 关注 - {basicTools.SplitNumber(FollowCount)} 人 | 分享 - {basicTools.SplitNumber(ShareCount)} 次", 350, 200, 120, -26);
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
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    UserMesg.Pic,
                    $"{UserMesg.Uname}{Environment.NewLine}" +
                    $"ROOMID:{Unid}" ,
                    $"弹幕 - {basicTools.SplitNumber(DMCount)} 条 | 入场 - {basicTools.SplitNumber(RCCount)} 次 | 礼物 - {basicTools.SplitNumber(GiftCount)} 个{Environment.NewLine}" +
                    $"营收 - {basicTools.SplitNumber(Gold_Gift_Price)} R | 关注 - {basicTools.SplitNumber(FollowCount)} 人 | 分享 - {basicTools.SplitNumber(ShareCount)} 次");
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

        private static readonly string[] sourceArray = [".jpg", ".jpeg", ".png", ".gif", ".bmp"];

        /// <summary>
        /// 获取图表
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetChartsBackGround(string sign)
        {
            try
            {
                //获取用户基础数据
                var UserMesg = await LivingDataJsonClass.GetUserDataAsync(sign) ?? 
                    throw new LivingDataException("用户不在监听列表");
                ulong Unid = UserMesg.Roomid;
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Douyin_Living_list>().Where(t => t.Roomid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户没有直播数据");
                }
                //获取图表
                Image<Rgba32> Img = Image.Load<Rgba32>(await DouyinRequestClass.GetChartBytesAsync(Unid));
                //获取本场信息
                JToken GetObtainData = JToken.Parse(await LivingDataJsonClass.GetObtainSession(Unid));
                JToken GetUserMesg = JToken.FromObject(UserMesg);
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
                        CreatBiliTools.LoadFaceImageFromUrl((string)GetUserMesg["Pic"], 200),
                        new Point(725, 60),
                        1
                    )
                );
                //基础工具
                BasicTools basicTools = new();
                //绘制XXX的本场数据
                Img.Mutate(x => x.DrawText(
                    new(CreatBiliTools.ResizeToFit(
                        $"{GetUserMesg["Uname"]}の本场数据", CreatBiliTools.FontNameBlodPath, 55, 690))
                    {
                        Origin = new PointF(50, 40)
                    },
                    $"{GetUserMesg["Uname"]}の本场数据",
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
                    $"UID ：{GetUserMesg["Uid"]}{Environment.NewLine}" +
                    $"标题 ：「{GetObtainData[0]["Title"]}」{Environment.NewLine}" +
                    $"时间 ：{new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)GetObtainData[0]["Living_time"]):yyyy-MM-dd HH:mm} - " +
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
                    "分享",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(1050, 1720)
                    },
                    "关注",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 45)
                    },
                    "粉丝团",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 445)
                    },
                    "XXX",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 885)
                    },
                    "点赞「人数」",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 1320)
                    },
                    "点赞「数量」",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(2050, 1700)
                    },
                    "词云",
                    Color.Black));
                //定义增长/衰减
                //词云
                using Image<Rgba32> Words = Image.Load<Rgba32>(await LivingData.LivingDataPicClass.GetWrods((string)GetObtainData[0]["Ckey"], (int)GetObtainData[0]["End_time"] == 0));
                Img.Mutate(x => x.DrawImage(
                    Words,
                    new Point(2050, 1740),
                    1
                    )
                );
                // 判断粉丝
                string fansText = (double)GetObtainData[0]["FansClub"] == 0 ? "涨粉团 ：0人" : $"粉丝团 ：{basicTools.SplitNumber((double)GetObtainData[0]["FansClub"])}人";
                string giftP, dmP, rcP, dzP, zbP, fsP, shP, gzP, ysP, hdP;
                giftP = dmP = rcP = dzP = zbP = fsP = shP = gzP = ysP = hdP = string.Empty;
                // 判断是否增长，判空
                if (GetObtainData.Count() > 1 && GetObtainData[1] != null)
                {
                    // 礼物个数
                    giftP = (int)GetObtainData[0]["Gold_Gift_Count"] >= (int)GetObtainData[1]["Gold_Gift_Count"] ? "↑" : "↓";
                    // 弹幕
                    dmP = (int)GetObtainData[0]["DM_Count"] >= (int)GetObtainData[1]["DM_Count"] ? "↑" : "↓";
                    // 入场
                    rcP = (int)GetObtainData[0]["RC_Count"] >= (int)GetObtainData[1]["RC_Count"] ? "↑" : "↓";
                    //点赞
                    dzP = (int)GetObtainData[0]["DZ_Count"] >= (int)GetObtainData[1]["DZ_Count"] ? "↑" : "↓";
                    //互动
                    hdP = (int)GetObtainData[0]["HD_Count"] >= (int)GetObtainData[1]["HD_Count"] ? "↑" : "↓";
                    //累计直播间人数
                    zbP = (int)GetObtainData[0]["Watched"] >= (int)GetObtainData[1]["Watched"] ? "↑" : "↓";
                    //粉丝团
                    fsP = (int)GetObtainData[0]["FansClub"] >= (int)GetObtainData[1]["FansClub"] ? "↑" : "↓";
                    //分享
                    shP = (int)GetObtainData[0]["Share"] >= (int)GetObtainData[1]["Share"] ? "↑" : "↓";
                    //关注
                    gzP = (int)GetObtainData[0]["Follow"] >= (int)GetObtainData[1]["Follow"] ? "↑" : "↓";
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
                   $"{fansText}{fsP}{Environment.NewLine}" +
                   $"弹幕 ：{basicTools.SplitNumber((double)GetObtainData[0]["DM_Count"])}条 {dmP}{Environment.NewLine}" +
                   $"入场 ：{basicTools.SplitNumber((double)GetObtainData[0]["RC_Count"])}次 {rcP}{Environment.NewLine}" + 
                   $"互动 ：{basicTools.SplitNumber((double)GetObtainData[0]["HD_Count"])}次 {hdP}",
                   Color.Black)
                .DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(420, 270),
                       LineSpacing = 1.5f
                   },
                   $"礼物 ：{basicTools.SplitNumber((double)GetObtainData[0]["Gold_Gift_Count"])}个 {giftP}{Environment.NewLine}" +
                   $"{Environment.NewLine}" +
                   $"观看 ：{basicTools.SplitNumber((double)GetObtainData[0]["Watched"])}人 {zbP}{Environment.NewLine}" +
                   $"分享 ：{basicTools.SplitNumber((double)GetObtainData[0]["Share"])}次 {shP}{Environment.NewLine}",
                   Color.Black)
                .DrawText(
                   new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                   {
                       Origin = new PointF(750, 270),
                       LineSpacing = 1.5f
                   },
                   $"{Environment.NewLine}" +
                   $"点赞 ：{basicTools.SplitNumber((double)GetObtainData[0]["DZ_Count"])}人 {dzP}{Environment.NewLine}" +
                   $"关注 ：{basicTools.SplitNumber((double)GetObtainData[0]["Follow"])}人 {gzP}{Environment.NewLine}",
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
                                              .Where(file => sourceArray.Contains(Path.GetExtension(file).ToLower()))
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
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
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
        public static async Task<Image<Rgba32>> GetLiveState()
        {
            try
            {
                var GetVtbsDataSQL = await MySQLTools.Table.Queryable<Douyin_Living_vtbs>()
                    .LeftJoin<Douyin_Living_list>((cl, st) => cl.Roomid == st.Roomid)
                    .Where((cl, st) => st.Id == SqlFunc.Subqueryable<Douyin_Living_list>()
                        .Where(sub => sub.Roomid == cl.Roomid)
                        .Max(sub => sub.Id) || st.Id == null)
                    .Select((cl, st) => new
                    {
                        cl.Roomid,
                        cl.Uname,
                        cl.Pic,
                        Watched = (uint?)(st.Watched == null ? 0 : st.Watched),
                        Living_time = (int?)(st.Living_time == null ? 0 : st.Living_time),
                        End_time = (int?)(st.End_time == null ? 1 : st.End_time)
                    })
                    .ToListAsync();
                //判定是否为空
                if (GetVtbsDataSQL.Count == 0)
                {
                    throw new LivingDataException("请先添加主包到直播列表中！");
                }
                JToken GetVtbsData = JToken.FromObject(GetVtbsDataSQL);
                //总人数
                int AllCount = GetVtbsData.Count();
                //重置健值
                //排序
                List<JToken> sortedTokens = [.. GetVtbsData
                    .Where(t => t["End_time"] != null && (int)t["End_time"] == 0)
                    .OrderByDescending(t => (long)t["Living_time"])
                    .ThenByDescending(t => (long)t["Roomid"])];
                JObject sortedObject = [];
                for (int i = 0; i < sortedTokens.Count; i++)
                {
                    sortedObject.Add(i.ToString(), sortedTokens[i]);
                }
                GetVtbsData = JToken.FromObject(sortedObject);
                //判定是否为空
                if (!GetVtbsData.Any())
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
                //遍历
                for (int i = 0; i < Pages; i++)
                {
                    JToken jTokenData = GetVtbsData[i.ToString()];
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["Pic"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["Uname"],
                        $"ROOMID - {jTokenData["Roomid"]}{Environment.NewLine}" +
                        $"{((long)jTokenData["Living_time"] != 0 ? $"开播时间 - {basicTools.ToDateTime((long)jTokenData["Living_time"])}{((double)jTokenData["Watched"] == 0 ? "" : $" | 看过人数 - {basicTools.SplitNumber((double)jTokenData["Watched"])}")}" : "")}");
                    //正在直播
                    if ((int)jTokenData["End_time"] == 0)
                    {
                        //排行
                        Img.Mutate(x => x.DrawText(
                                new(BiliFonts.FontNameItalic120)
                                {
                                    Origin = new PointF(pAnchorsL + 800 - 100, pAnchors + 30 - 260),
                                    HorizontalAlignment = HorizontalAlignment.Right,
                                },
                                $"NO.{i + 1}",
                                Color.FromRgba(255, 0, 0, 55)));
                    }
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
        /// 添加到监听列表
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> AddTolisteningList(string sign)
        {
            JToken Personal = null;
            try
            {
                //是否超过最大监听数量？
                if (LivingDataMain.Living_list.Count >= LivingDataMain.MaxListenCount)
                {
                    throw new LivingDataException("添加失败！超过最大监听数量！");
                }
                //获取ROOMID
                string Roomid = await DouyinRequestClass.GetRefeshTrueAsync(sign);
                if (string.IsNullOrEmpty(Roomid))
                {
                    throw new LivingDataException("获取房间号失败！");
                }
                //取ROOMID
                ulong Rnid = Convert.ToUInt64(Roomid);
                //库中是否存在？
                if (LivingDataMain.Living_list.ContainsKey(Rnid))
                {
                    throw new LivingDataException("添加失败！当前房间号已存在于列表！");
                }
                //获取房间信息
                JToken RoomData = await DouyinRequestClass.GetDouyinRoomStateAsync(Rnid) ?? throw new LivingDataException("添加失败！获取房间信息失败!");
                //房间号状态
                if ((int)RoomData["status_code"] != 0)
                {
                    throw new LivingDataException("添加失败！房间号异常！");
                }
                //获取必要信息
                string Sec_Uid = (string)RoomData["data"]["user"]["sec_uid"];
                //获取个人状态信息
                Personal = await DouyinRequestClass.GetPersonDataAsync(Sec_Uid);
                ulong Uid = (ulong)Personal["user"]["uid"];
                string DouyinID = (string)Personal["user"]["unique_id"];
                string Name = (string)Personal["user"]["nickname"];
                string Pic = (string)Personal["user"]["avatar_larger"]["url_list"][0];
                //尝试添加
                if (LivingDataMain.Living_list.TryAdd(Rnid, 0))
                {
                    LogHelper.Info($"DOUYIN {Name}({Uid}) 已添加到监听列表");
                }
                else
                {
                    throw new LivingDataException("添加失败！当前UID已存在于列表！");
                }
                //库中也添加
                int UCount = await MySQLTools.Table.Insertable(new Douyin_Living_vtbs()
                {
                    Uid = Uid,
                    Roomid = Rnid,
                    Douyinid = DouyinID,
                    Uname = Name,
                    Pic = Pic,
                    SecUid = Sec_Uid
                }).ExecuteCommandAsync();
                if (UCount > 0)
                {
                    return CreatInfoImg(Personal, "AD.OK", "添加成功");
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
                if (Personal != null)
                {
                    return CreatInfoImg(Personal, "AD.FAIL", pX.Message);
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
        /// 从监听列表中移除
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> RemoveFormlisteningList(string sign)
        {
            //获取个人房间号信息
            JToken Personal = null;
            try
            {
                //获取用户基础数据
                var UserMesg = await LivingDataJsonClass.GetUserDataAsync(sign) ??
                    throw new LivingDataException("用户不在监听列表");
                ulong Unid = UserMesg.Roomid;
                //删除
                if (LivingDataMain.Living_list.TryRemove(Unid, out int removedValue))
                {
                    LivingDataMain.StopTask(Unid, $"DOUYIN {Unid} 已被用户移出监听列表并停止录制！");
                    if (await MySQLTools.Table.Deleteable<Douyin_Living_vtbs>().Where(t => t.Roomid == Unid).ExecuteCommandHasChangeAsync())
                    {
                        //获取必要信息
                        string Sec_Uid = UserMesg.SecUid;
                        //获取个人状态信息
                        Personal = await DouyinRequestClass.GetPersonDataAsync(Sec_Uid);
                        ulong Uid = (ulong)Personal["user"]["uid"];
                        string DouyinID = (string)Personal["user"]["unique_id"];
                        string Name = (string)Personal["user"]["nickname"];
                        string Pic = (string)Personal["user"]["avatar_larger"]["url_list"][0];
                        LogHelper.Info($"{Unid} 已从库中移除！");
                        return CreatInfoImg(Personal, "DEL.OK", "移出成功！");
                    }
                    else
                    {
                        throw new LivingDataException("移除失败！请检查数据库！");
                    }
                }
                else
                {
                    throw new LivingDataException("移出失败！当前ROOMID不存在于列表！");
                }
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                //返回图片错误
                if (Personal != null)
                {
                    return CreatInfoImg(Personal, "DEL.FAIL", pX.Message);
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
            string DyID = string.Empty;
            try
            {
                //抖音号
                DyID = (string)PersonalCard["user"]["unique_id"];
            }
            catch
            {

            }
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["user"]["avatar_larger"]["url_list"][0],
                $"{PersonalCard["user"]["nickname"]}{Environment.NewLine}" +
                $"UID:{PersonalCard["user"]["uid"]}",
                $"{(string.IsNullOrEmpty(DyID) ? "" : $"抖音号 - {DyID} | ")}IP属地 - {((string)PersonalCard["user"]["ip_location"]).Split('：')[1]} | 状态 - 「{state}」");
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
    }
}
