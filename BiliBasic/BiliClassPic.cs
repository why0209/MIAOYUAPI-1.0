 using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;
using SqlSugar;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.MySQLData;
using static WebApplicationAPI.BiliBasic.BiliEnum;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// BILI PIC
    /// </summary>
    public class BiliClassPic
    {
        #region 查成分
        /// <summary>
        /// 查成分
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliComponent(string sign)
        {
            //BILI基础工具
            BasicTools basicTools = new();
            List<string> UserStateMessage = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取拥有粉丝牌数据 注意Cookie状态
            JToken jTokenFansList = await BiliTools.GetUserFansPaiAsync(Uid);
            //判断Cookies是否失效
            if (jTokenFansList == null)
            {
                return CreatBiliTools.ReturnInfo("Cookies失效，请替换配置文件中的Cookies！", JObjectCode.Error);
            }
            //获取用户主页信息
            JToken jCardPersonal = await BiliTools.GetBiliPersonalAsync(Uid);
            //获取用户关注列表
            JToken jCardByMid = await BiliTools.GetUserAttentionsAsync(Uid, Convert.ToInt32(jCardPersonal["card"]["attention"]));
            //上锁
            bool isLocked = false;
            //判断用户是否锁关注
            if (!jCardByMid.Any() &&
                (ulong)jCardPersonal["card"]["attention"] != 0 &&
                (ulong)jCardPersonal["card"]["friend"] != 0)
            {
                UserStateMessage.Add("用户锁关注");
                isLocked = true;
            }
            //判断用户是否关注他人
            if ((ulong)jCardPersonal["card"]["attention"] == 0 &&
                (ulong)jCardPersonal["card"]["friend"] == 0)
            {
                UserStateMessage.Add("用户未关注任何人");
            }
            List<ulong> matchsAttentionsList = jCardByMid
                .Select(token => (ulong)token).ToList();
            // 根据列表中数据去匹配查询表中的所有数据
            List<Vtbs> userDataList = await MySQLTools.Table.Queryable<Vtbs>()
                .Where(t => matchsAttentionsList.Contains(t.Uid)).ToListAsync();
            //关注的VTB列表
            List<ulong> userVtbList = userDataList.Select(j => j.Uid).ToList();
            if (userVtbList.Count == 0 && jCardByMid.Any())
            {
                UserStateMessage.Add("用户未关注任何VUP");
            }
            JArray iFansArray = (JArray)jTokenFansList["list"];
            //判断用户是否隐藏牌子
            if ((int)jTokenFansList["close_space_medal"] != 0 &&
                iFansArray.Count == 0)
            {
                UserStateMessage.Add("用户隐藏了牌子");
            }
            //判断用户仅显示一个牌子
            if ((int)jTokenFansList["only_show_wearing"] != 0)
            {
                UserStateMessage.Add("用户设置仅展示一个牌子");
            }
            //用户无任何牌子
            if ((int)jTokenFansList["count"] == 0 &&
                (int)jTokenFansList["only_show_wearing"] == 0 &&
                (int)jTokenFansList["close_space_medal"] == 0)
            {
                UserStateMessage.Add("用户未卡过任何牌子");
            }
            //按照等级排序
            List<JToken> sortedItems =
            [
                .. iFansArray
                                .OrderByDescending(item => (int)item["medal_info"]["level"]),
            ];
            //获取卡牌的VTBUID
            List<ulong> ulongs = sortedItems
                .Select(j => (ulong)j["medal_info"]["target_id"]).ToList();
            //剩余关注列表UID
            List<ulong> ulongs1 = userVtbList.Except(ulongs).ToList();
            //剩余关注列表
            List<Vtbs> userAcce = userDataList
                .Where(t => ulongs1.Contains(t.Uid)).ToList();
            //共显示的LIST信息
            List<ulong> mergedList = [.. ulongs, .. ulongs1];
            //获取卡牌未关注的UID 粉色
            List<ulong> uPaiNo = ulongs.Except(matchsAttentionsList).ToList();
            //获取不在VUP列表但有粉丝牌的UID 棕色
            List<ulong> uVUPNo = ulongs.Except(userVtbList).ToList();
            //查找粉丝牌信息
            List<Pais> pais = await MySQLTools.Table.Queryable<Pais>()
                .Where(t => mergedList.Contains(t.Uid)).ToListAsync();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, mergedList.Count, 0);
            //计数器
            int pCount = 0;
            double Price = 0;
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            Image<Rgba32> pBtop = isLocked ? CreatBiliTools.PTopLocked : CreatBiliTools.PTop;
            //绘制头部图片
            CreatBiliTools.CreatTitleImage(ref Img, pBtop);
            //标识位置
            List<int> BsPostion = [25, 50, 75];
            //浮标
            int TsP = 0;
            //遍历卡牌列表
            sortedItems.ForEach(t =>
            {
                ulong pLg = (ulong)t["medal_info"]["target_id"];
                Pais pais2 = pais.SingleOrDefault(x => x.Uid == pLg);
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pTextL += 900;
                    pText = 350;
                }
                RichTextOptions options = new(BiliFonts.FontEmjoy21)
                {
                    TextAlignment = TextAlignment.Center,
                    //文字位置
                    Origin = new PointF(pTextL, pText)
                };
                //文字颜色判断
                Color pCr = Color.Black;
                //有粉丝牌但取关？
                if (uVUPNo.Contains(pLg))
                {
                    pCr = Color.Brown;
                }
                //卡牌未关注？
                if (uPaiNo.Contains(pLg))
                {
                    pCr = Color.Pink;
                }
                //判断舰长、提督、总督
                int guard = (int)t["medal_info"]["guard_level"];
                Image<Rgba32> pIgGroup;
                switch (guard)
                {
                    case 1:
                        pIgGroup = CreatBiliTools.PZd;
                        pCr = Color.Red;
                        break;
                    case 2:
                        pIgGroup = CreatBiliTools.PTd;
                        pCr = Color.Purple;
                        break;
                    case 3:
                        pIgGroup = CreatBiliTools.PJz;
                        pCr = Color.Blue;
                        break;
                    default:
                        pIgGroup = null;
                        break;
                }
                //自行卡牌
                if (pLg == Convert.ToUInt64(Uid))
                {
                    pCr = Color.YellowGreen;
                }
                //绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"{t["target_name"]}({t["medal_info"]["target_id"]}) " +
                    $"- {t["medal_info"]["medal_name"]} " +
                    $"- LV.{t["medal_info"]["level"]} " +
                    $"- {basicTools.GetBackPrice(
                            (int)t["medal_info"]["level"],
                            t["medal_info"]["intimacy"],
                            t["medal_info"]["next_intimacy"],
                            guard != 0)}",
                    pCr));
                if (pIgGroup != null)
                {
                    Img.Mutate(
                        x => x.DrawImage(
                            pIgGroup,
                            new Point(pTextL - BsPostion[TsP], pText - 5),
                            1f
                            )
                      );
                    TsP++;
                }
                //认证标识
                if (pais2 != null && pais2?.Rz != null && pais2?.Rz != 2)
                {
                    Img.Mutate(
                        x => x.DrawImage(
                            BasicTools.RzGroup(pais2.Rz),
                            new Point(pTextL - BsPostion[TsP], pText - 5),
                            1f
                            )
                      );
                    TsP++;
                }
                //是否正在直播？
                if ((int)t["live_status"] == 1)
                {
                    Img.Mutate(
                        x => x.DrawImage(
                            CreatBiliTools.PLive,
                            new Point(pTextL - BsPostion[TsP], pText - 5),
                            1f
                            )
                    );
                }
                TsP = 0;
                //文字每次加
                pText += 30;
                //计算金额
                Price += (int)t["medal_info"]["level"] >= 21 ? basicTools.GetPrice((int)t["medal_info"]["level"], guard != 0) : 0;
            });
            //遍历剩余列表
            userAcce.ForEach(t =>
            {
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pTextL += 900;
                    pText = 350;
                }
                RichTextOptions options = new(BiliFonts.FontEmjoy21)
                {
                    TextAlignment = TextAlignment.Center,
                    //文字位置
                    Origin = new PointF(pTextL, pText)
                };
                //文字每次加
                pText += 30;
                Pais pais2 = pais.SingleOrDefault(x => x.Uid == t.Uid);
                string pTst = $"{t.Uname}({t.Uid})";
                if (pais2 != null && !string.IsNullOrEmpty(pais2.Pname))
                {
                    pTst += $" - {pais2.Pname}";
                }
                //绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    pTst,
                    Color.Black));
                //认证标识
                if (pais2 != null && pais2?.Rz != null && pais2?.Rz != 2)
                {
                    Img.Mutate(
                        x => x.DrawImage(
                            BasicTools.RzGroup(pais2.Rz),
                            new Point(pTextL - 25, pText - 36),
                            1f
                            )
                      );
                }
            });
            //绘制头像/上方文字区域
            Img.Mutate(x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl((string)jCardPersonal["card"]["face"]),
                    new Point(70, 30),
                    1
                )
            );
            //绘制名称/UID/账号等级
            Img.Mutate(x => x.DrawText(
                new(BiliFonts.FontNscs30)
                {
                    Origin = new PointF(235, 40),
                    LineSpacing = 1.2f
                },
                $"{jCardPersonal["card"]["name"]}{Environment.NewLine}" +
                $"UID:{Uid} - LV.{jTokenFansList["level"]}",
                Color.Black));
            double pDe = Math.Round(userVtbList.Count / (double)jCardPersonal["card"]["friend"] * 100, 2);
            //绘制百分比
            Img.Mutate(x => x.DrawText(
                new(BiliFonts.FontNscs30)
                {
                    Origin = new PointF(235, 105),
                    LineSpacing = 1.2f,
                    Dpi = 150
                },
                $"{(double.IsNaN(pDe) ? 0 : pDe)}% - {basicTools.SplitNumber(userVtbList.Count)}/{basicTools.SplitNumber((double)jCardPersonal["card"]["friend"])}",
                Color.Black));
            string vipType = "普通会员";
            //是否有会员
            if ((int)jCardPersonal["card"]["vip"]["status"] == 1)
            {
                vipType = (string)jCardPersonal["card"]["vip"]["label"]["text"];
            }
            //是否认证
            int prType = (int)jCardPersonal["card"]["official_verify"]["type"];
            if (prType != -1)
            {
                Img.Mutate(
                    x => x.DrawImage(
                        BasicTools.RzGroup(prType),
                        new Point(200, 160),
                        1f
                        )
                  );
            }
            //绘制详细内容
            Img.Mutate(x => x.DrawText(
                new(BiliFonts.FontNscs21)
                {
                    Origin = new PointF(80, 195),
                    LineSpacing = 1.3f
                },
                $"蓝 - 舰长 | 紫 - 提督 | 红 - 总督 |粉 - 卡牌未关注 | 棕 - 不在VUP列表{Environment.NewLine}" +
                $"粉丝 : {basicTools.SplitNumber((double)jCardPersonal["card"]["fans"])}" +
                $"{(Price != 0 ? $" | 勋章>20级累计金额(参考) : {basicTools.SplitNumber(Price)} R" : "")}" +
                $"{Environment.NewLine}状态 - {(UserStateMessage.Count == 0 ? "正常" : string.Join("、", UserStateMessage))}" +
                $"{Environment.NewLine}会员等级 : {vipType}",
                Color.Black));
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        #endregion

        #region 查船员

        /// <summary>
        /// 查船员
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>

        public static async Task<Image<Rgba32>> BiliCrew(string sign, int max)
        {
            BasicTools basicTools = new();
            //开始获取船员信息
            //取出必要数据
            JToken PersonalCap = JToken.Parse(await BiliClassJson.BiliCrew(sign, max));
            //错误
            if ((int)PersonalCap["code"] != 0)
            {
                return CreatBiliTools.ReturnInfo((string)PersonalCap["msg"], JObjectCode.Warn);
            }
            string Uid = PersonalCap["uid"].ToString().Split('|')[0];
            //真实航海总数
            int CapTureNum = Convert.ToInt32(PersonalCap["uid"].ToString().Split('|')[1]);
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //必要数据 船员总数
            int CapNums = PersonalCap["data"].Count();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            int FCount = 80;
            //总/提/舰
            int Zd = 0;
            int Td = 0;
            int Jz = 0;
            double Price = 0;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, CapNums, FCount);
            //计数器
            int pCount = 0;
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //绘制头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PCap);
            //遍历列表 从当前页开始遍历到最后
            for (int i = 0; i < CapNums; i++)
            {
                double pPrice = basicTools.GetPrice((int)PersonalCap["data"][i]["medal_level"], true);
                Price += pPrice;
                CreatBiliTools.CreatCap(ref pCount, ref pTextL, ref pText, PersonalCap["data"][i]["guard_level"], Uid,
                    PersonalCap["data"][i]["uid"], ref Img, BiliFonts.FontEmjoy21,
                    $"{pCount + 1} - {PersonalCap["data"][i]["uname"]}({PersonalCap["data"][i]["uid"]}) " +
                    $"- LV.{PersonalCap["data"][i]["medal_level"]} " +
                    $"- {PersonalCap["data"][i]["accompany"]} 天 " +
                    $"- {basicTools.SplitNumber(pPrice)} R"
                , FCount, ref Zd, ref Td, ref Jz);
            }
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"总督 - {basicTools.SplitNumber(Zd)} | 提督 - {basicTools.SplitNumber(Td)} | 舰长 - {basicTools.SplitNumber(CapTureNum - Td - Zd)} | 总航海 - {basicTools.SplitNumber(CapTureNum)} | 总船员收益数(参考) : {basicTools.SplitNumber(Price)} R" +
                $"{Environment.NewLine}{(CapTureNum >= max ? $"航海总数超出限制！" : "")}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        //public static async Task<Image<Rgba32>> BiliCrew(string sign)
        //{
        //    BasicTools basicTools = new();
        //    //获取UID
        //    string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
        //    //UID不存在
        //    if (string.IsNullOrEmpty(Uid))
        //    {
        //        return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
        //    }
        //    //获取个人房间号信息
        //    JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
        //    //是否有直播间？
        //    if ((int)PersonalCard?["room_id"] == 0)
        //    {
        //        return CreatBiliTools.ReturnInfo("该用户没有直播间！", JObjectCode.Error);
        //    }
        //    //开始获取船员信息
        //    //房间号
        //    string Roomid = (string)PersonalCard?["room_id"];
        //    //取出必要数据
        //    JToken PersonalCap = await BiliTools.GetUserCapAsync(Roomid, Uid, 1);
        //    //必要数据 船员总数
        //    int CapNums = (int)PersonalCap["info"]["num"];
        //    //页码数
        //    int CapPages = (int)PersonalCap["info"]["page"];
        //    //没有船员
        //    if (CapNums == 0)
        //    {
        //        return CreatBiliTools.ReturnInfo("该用户没有船员！", JObjectCode.Warn);
        //    }
        //    //定义初始宽度高度
        //    int pWidth = 900;
        //    int pHight = 350;
        //    int pText = 350;
        //    int pTextL = 80;
        //    int FCount = 100;
        //    //总/提/舰
        //    int Zd = 0;
        //    int Td = 0;
        //    int Jz = 0;
        //    double Price = 0;
        //    CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, CapNums, FCount);
        //    //计数器
        //    int pCount = 0;
        //    Image<Rgba32> Img = new(pWidth, pHight, Color.White);
        //    //绘制头部图片
        //    CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PCap);
        //    //Top3是否为空？
        //    if (PersonalCap?["top3"] != null)
        //    {
        //        int pLcp = PersonalCap["top3"].Count();
        //        //遍历三遍即可
        //        for (int i = 0; i < pLcp; i++)
        //        {
        //            double pPrice = basicTools.GetPrice((int)PersonalCap["top3"][i]["medal_info"]["medal_level"]);
        //            Price += pPrice;
        //            CreatBiliTools.CreatCap(ref pCount, ref pTextL, ref pText, PersonalCap["top3"][i]["guard_level"], Uid,
        //                PersonalCap["top3"][i]["uid"], ref Img, BiliFonts.FontEmjoy21,
        //                $"{pCount + 1} - {PersonalCap["top3"][i]["username"]}({PersonalCap["top3"][i]["uid"]}) " +
        //                $"- LV.{PersonalCap["top3"][i]["medal_info"]["medal_level"]} " +
        //                $"- {PersonalCap["top3"][i]["accompany"]} 天 " +
        //                $"- {basicTools.SplitNumber(pPrice)} R"
        //                , FCount, ref Zd, ref Td, ref Jz);
        //        }
        //    }
        //    //遍历剩余列表 从当前页开始遍历到最后
        //    for (int i = 1; i <= CapPages; i++)
        //    {
        //        //如果CapPages为1则不访问API
        //        if (i != 1)
        //        {
        //            PersonalCap = await BiliTools.GetUserCapAsync(Roomid, Uid, i);
        //        }
        //        int pLst = PersonalCap["list"].Count();
        //        for (int j = 0; j < pLst; j++)
        //        {
        //            double pPrice = basicTools.GetPrice((int)PersonalCap["list"][j]["medal_info"]["medal_level"]);
        //            Price += pPrice;
        //            CreatBiliTools.CreatCap(ref pCount, ref pTextL, ref pText, PersonalCap["list"][j]["guard_level"], Uid,
        //                PersonalCap["list"][j]["uid"], ref Img, BiliFonts.FontEmjoy21,
        //                $"{pCount + 1} - {PersonalCap["list"][j]["username"]}({PersonalCap["list"][j]["uid"]}) " +
        //                $"- LV.{PersonalCap["list"][j]["medal_info"]["medal_level"]} " +
        //                $"- {PersonalCap["list"][j]["accompany"]} 天 " +
        //                $"- {basicTools.SplitNumber(pPrice)} R"
        //            , FCount, ref Zd, ref Td, ref Jz);
        //        }
        //    }
        //    //绘制标题部分
        //    CreatBiliTools.CreatTitleText(ref Img,
        //        (string)PersonalCard["info"]["face"],
        //        $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
        //        $"UID:{Uid}" +
        //        $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
        //        $"总督 - {basicTools.SplitNumber(Zd)} | 提督 - {basicTools.SplitNumber(Td)} | 舰长 - {basicTools.SplitNumber(Jz)} | 总航海 - {basicTools.SplitNumber(Zd + Td + Jz)} | 总船员收益数(参考) : {basicTools.SplitNumber(Price)} R");
        //    //绘制底部时间
        //    CreatBiliTools.CreatButtomTime(ref Img);
        //    //图片圆角
        //    CreatBiliTools.ImageRounded(ref Img);
        //    return Img;
        //}

        #endregion

        #region 查房管

        /// <summary>
        /// 查房管
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliAnchors(string sign)
        {
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //是否有直播间？
            if ((int)PersonalCard?["room_id"] == 0)
            {
                return CreatBiliTools.ReturnInfo("该用户没有直播间！", JObjectCode.Error);
            }
            //获取首页房管信息
            JToken JAnchors = await BiliTools.GetUserAnchorsAsync((string)PersonalCard["room_id"], 1, 10);
            //无房管信息
            if (!JAnchors["data"].Any())
            {
                return CreatBiliTools.ReturnInfo("该用户没有设置房管！", JObjectCode.Error);
            }
            //总房管数
            int AnchorsNums = (int)JAnchors["page"]["total_count"];
            //翻页用
            int FollowsPage = AnchorsNums;
            //页码数
            int AnchorsPages = (int)JAnchors["page"]["total_page"];
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 100;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, AnchorsNums, FCount);
            //绘制
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //绘制头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PFg);
            //遍历房管信息
            for (int i = 1; i <= AnchorsPages; i++)
            {
                //递减
                FollowsPage -= 10;
                //计算当前页数量
                int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 10 - AnchorsNums) : 10;
                if (i != 1)
                {
                    JAnchors = await BiliTools.GetUserAnchorsAsync((string)PersonalCard["room_id"], i, pPages);
                }
                JToken JAnchorsData = JAnchors["data"];
                //遍历
                for (int j = 0; j < pPages; j++)
                {
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)JAnchorsData[j]["face"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)JAnchorsData[j]["uname"],
                        $"UID - {JAnchorsData[j]["uid"]}{Environment.NewLine}" +
                        $"任命时间 - {JAnchorsData[j]["ctime"]}");
                }
            }
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"房管 - {AnchorsNums} 人");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        #endregion

        #region 查视频

        /// <summary>
        /// 查视频
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="MaxVideo"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliSpaceVideos(string sign, int MaxVideo)
        {
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取第一页
            JToken SpaceVideo = await BiliTools.GetSpaceVideoAsync(Uid, 1);
            //Cookies失效
            if (SpaceVideo == null)
            {
                return CreatBiliTools.ReturnInfo("Cookies失效，请替换配置文件中的Cookies！", JObjectCode.Error);
            }
            //必要数据 视频总数
            int VideoNums = (int)SpaceVideo["page"]["count"];
            //没有视频
            if (VideoNums == 0)
            {
                return CreatBiliTools.ReturnInfo("该用户没有视频！", JObjectCode.Warn);
            }
            int FinalVideo = 0;
            FinalVideo = VideoNums > MaxVideo ? MaxVideo : VideoNums;
            //没有页码数 需要计算
            int VideoPages = (int)Math.Ceiling((double)FinalVideo / 30);
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pVideo = 350;
            int pVideoL = 40;
            int FCount = 100;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pVideo, ref pVideoL, FinalVideo, FCount);
            int pCount = 0;
            //播放
            double Play = 0;
            //评论
            double Comment = 0;
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //绘制头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PVideo);
            //遍历剩余列表 从当前页开始遍历到最后
            for (int i = 1; i <= VideoPages; i++)
            {
                //如果VideoPages为1则不访问API
                if (i != 1)
                {
                    SpaceVideo = await BiliTools.GetSpaceVideoAsync(Uid, i);
                }
                JToken jToken = SpaceVideo["list"]["vlist"];
                int pLst = jToken.Count();
                for (int j = 0; j < pLst; j++)
                {
                    pCount++;
                    int groupIndex = (pCount - 1) % 20;
                    //换列
                    if (groupIndex == 0 && pCount != 1)
                    {
                        pVideoL += 900;
                        pVideo = 350 - FCount;
                    }
                    //绘制
                    Img.Mutate(
                        x => x.DrawImage(
                            CreatBiliTools.LoadFaceImageFromUrl((string)jToken[j]["pic"], 360, 200),
                            new Point(pVideoL, pVideo),
                            1
                            ));
                    //标题
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy30)
                            {
                                Origin = new PointF(pVideoL + 380, pVideo + 3),
                                LineSpacing = 1.1f,
                                WrappingLength = 450,
                            },
                            (string)jToken[j]["title"],
                            Color.Black));
                    //时长
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pVideoL + 800, pVideo + 100),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            (string)jToken[j]["length"],
                            Color.FromRgba(255, 182, 193, 55)));
                    //杂项
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy20)
                            {
                                Origin = new PointF(pVideoL + 380, pVideo + 155 - 22),
                                LineSpacing = 1.2f,
                            },
                            $"{basicTools.ToDateTime((long)jToken[j]["created"])} - {jToken[j]["bvid"]}{Environment.NewLine}" +
                            $"播放 - {basicTools.SplitNumber((double)jToken[j]["play"])} | 评论 - {basicTools.SplitNumber((double)jToken[j]["comment"])}{Environment.NewLine}" +
                            $"{basicTools.GetAttributeDescription((int)jToken[j]["attribute"])}",
                            Color.Black)
                    );
                    //播放
                    Play += (double)jToken[j]["play"];
                    //评论
                    Comment += (double)jToken[j]["comment"];
                    //计数
                    pVideo += 260;
                }
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"视频 - {basicTools.SplitNumber(VideoNums)} | 播放 - {basicTools.SplitNumber(Play)} | 评论 - {basicTools.SplitNumber(Comment)}" +
                $"{(VideoNums > MaxVideo ? $" - 视频总数超出限制！当前限制为 - {MaxVideo}" : "")}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
        #endregion

        #region 查粉团

        /// <summary>
        /// 查粉丝团
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliFansMumbersRank(string sign, int max)
        {
            BasicTools basicTools = new();
            //开始获取粉丝团信息
            //取出必要数据
            JToken FansMumbers = JToken.Parse(await BiliClassJson.BiliFansMumbersRank(sign, max));
            //错误
            if ((int)FansMumbers["code"] != 0)
            {
                return CreatBiliTools.ReturnInfo((string)FansMumbers["msg"], JObjectCode.Warn);
            }
            string Uid = FansMumbers["uid"].ToString().Split('|')[0];
            //真实成员数
            int FansAllNums = Convert.ToInt32(FansMumbers["uid"].ToString().Split('|')[1]);
            //必要数据
            int FansNums = FansMumbers["data"].Count();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            int FCount = 80;
            int pCount = 0;
            //总/提/舰
            int Zd = 0;
            int Td = 0;
            int Jz = 0;
            double Price = 0;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, FansNums, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //绘制头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PFansClub);
            //遍历粉丝团
            for (int i = 0; i < FansNums; i++)
            {
                JToken LToken = FansMumbers["data"][i];
                double pPrice = basicTools.GetPrice((int)LToken["level"],((int)LToken["guard_level"]) != 0);
                bool Big21 = (int)LToken["level"] >= 21;
                Price += Big21 ? pPrice : 0;
                CreatBiliTools.CreatFans(ref pCount, ref pTextL, ref pText, LToken["guard_level"], Uid,
                    LToken["uid"], ref Img, BiliFonts.FontEmjoy21,
                    $"{pCount + 1} - {Convert.ToString(LToken["name"])}({LToken["uid"]}) " +
                    $"- LV.{LToken["level"]} " +
                    $"- SE.{basicTools.SplitNumber((double)LToken["score"])}" +
                    $"{(Big21 ? $"- {basicTools.SplitNumber(pPrice)} R" : "")}", FCount, ref Zd, ref Td, ref Jz);
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"总粉丝团成员 - {basicTools.SplitNumber(FansAllNums)} | 总督 - {basicTools.SplitNumber(Zd)} | 提督 - {basicTools.SplitNumber(Td)} | 舰长 - {basicTools.SplitNumber(Jz)} | 航海 - {basicTools.SplitNumber(Zd + Td + Jz)}{Environment.NewLine}" +
                $"总收益数 勋章>20级(参考) : {basicTools.SplitNumber(Price)} R" +
                $"{(FansAllNums >= max ? $" - 粉丝团总数超出限制！当前限制为 - {max}" : "")}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        //public static async Task<Image<Rgba32>> BiliFansMumbersRank(string sign)
        //{
        //    BasicTools basicTools = new();
        //    //获取UID
        //    string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
        //    //UID不存在
        //    if (string.IsNullOrEmpty(Uid))
        //    {
        //        return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Error);
        //    }
        //    //第一次取出必要数据
        //    JToken FansMumbers = await BiliTools.GettFansMembersAsync(Uid, 1);
        //    //必要数据 粉丝团总数
        //    int FansNums = (int)FansMumbers["num"];
        //    //没有粉丝
        //    if (FansNums == 0)
        //    {
        //        return CreatBiliTools.ReturnInfo("该用户没有粉丝团成员！", JObjectCode.Error);
        //    }
        //    //最大限制 30的倍数
        //    int FansMax = 15 * 30;
        //    //没有页码数 需要计算
        //    int FansNumFinall = FansNums >= FansMax ? FansMax : FansNums;
        //    int FansPages = (int)Math.Ceiling((double)(FansNumFinall) / 30);
        //    //定义初始宽度高度
        //    int pWidth = 900;
        //    int pHight = 350;
        //    int pText = 350;
        //    int pTextL = 80;
        //    int FCount = 80;
        //    int pCount = 0;
        //    //总/提/舰
        //    int Zd = 0;
        //    int Td = 0;
        //    int Jz = 0;
        //    double Price = 0;
        //    CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, FansNumFinall, FCount);
        //    Image<Rgba32> Img = new(pWidth, pHight, Color.White);
        //    //绘制头部图片
        //    CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PFansClub);
        //    //遍历粉丝团
        //    for (int i = 1; i <= FansPages; i++)
        //    {
        //        if (i != 1)
        //        {
        //            FansMumbers = await BiliTools.GettFansMembersAsync(Uid, i);
        //        }
        //        JToken LToken = FansMumbers["item"];
        //        for (int j = 0; j < LToken.Count(); j++)
        //        {
        //            double pPrice = basicTools.GetPrice((int)LToken[j]["level"]);
        //            bool Big21 = (int)LToken[j]["level"] >= 21;
        //            Price += Big21 ? pPrice : 0;
        //            CreatBiliTools.CreatFans(ref pCount, ref pTextL, ref pText, LToken[j]["guard_level"], Uid,
        //                LToken[j]["uid"], ref Img, BiliFonts.FontEmjoy21,
        //                $"{pCount + 1} - {Convert.ToString(LToken[j]["name"])}({LToken[j]["uid"]}) " +
        //                $"- LV.{LToken[j]["level"]} " +
        //                $"- SE.{((ulong)LToken[j]["score"] >= 50000000 ? basicTools.SplitNumber((ulong)LToken[j]["score"] - 50000000) : basicTools.SplitNumber(Math.Ceiling((double)((ulong)LToken[j]["score"] / 100))))}" +
        //                $"{(Big21 ? $"- {basicTools.SplitNumber(pPrice)} R" : "")}", FCount, ref Zd, ref Td, ref Jz);
        //        }
        //    }
        //    //获取个人房间号信息
        //    JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
        //    //绘制标题部分
        //    CreatBiliTools.CreatTitleText(ref Img,
        //        (string)PersonalCard["info"]["face"],
        //        $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
        //        $"UID:{Uid}" +
        //        $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
        //        $"总粉丝团成员 - {basicTools.SplitNumber(FansNums)} | 总督 - {basicTools.SplitNumber(Zd)} | 提督 - {basicTools.SplitNumber(Td)} | 舰长 - {basicTools.SplitNumber(Jz)} | 航海 - {basicTools.SplitNumber(Zd + Td + Jz)}{Environment.NewLine}" +
        //        $"总收益数 勋章>20级(参考) : {basicTools.SplitNumber(Price)} R" +
        //        $"{(FansNums >= FansMax ? $" - 粉丝团总数超出限制！当前限制为 - {FansMax}" : "")}");
        //    //绘制底部时间
        //    CreatBiliTools.CreatButtomTime(ref Img);
        //    //图片圆角
        //    CreatBiliTools.ImageRounded(ref Img);
        //    return Img;
        //}

        #endregion

        #region 查牌子

        /// <summary>
        /// 查牌子
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="sign">内容</param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliFansCard(int type, string sign)
        {
            //判断类型
            switch (type)
            {
                //UID/名称
                case 0:
                    //获取UID
                    string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
                    //UID不存在
                    if (string.IsNullOrEmpty(Uid))
                    {
                        return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
                    }
                    //获取个人粉丝牌信息
                    JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                    //是否有牌？
                    if (string.IsNullOrEmpty($"{PersonalCard?["medal_name"]}"))
                    {
                        return CreatBiliTools.ReturnInfo("该用户没有粉丝牌信息", JObjectCode.Warn);
                    }
                    //绘图
                    Image<Rgba32> Img = new(900, 260, Color.White);
                    //头部图片
                    CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PPai);
                    //是否有认证标识？
                    List<Pais> paist = await MySQLTools.Table.Queryable<Pais>().Where(t => t.Uid == Convert.ToUInt64(Uid)).ToListAsync();
                    if (paist.Count == 1 &&
                        paist[0].Rz != 2)
                    {
                        int pRz = paist[0].Rz;
                        Img.Mutate(
                            x => x.DrawImage(
                                BasicTools.RzGroup(pRz),
                                new Point(190, 160),
                                1f
                                )
                         );
                    }
                    Pais Paist = new()
                    {
                        Uid = Convert.ToUInt64(Uid),
                        Uname = (string)PersonalCard["info"]["uname"],
                        Roomid = (string)PersonalCard["room_id"],
                        Pname = (string)PersonalCard["medal_name"],
                        Pnid = 0,
                        Rz = (int)PersonalCard["info"]["official_verify"]["type"] == -1 ? 2 :
                        (int)PersonalCard["info"]["official_verify"]["type"],
                    };
                    //插入还是更新
                    if (paist.Count != 0)
                    {
                        await MySQLTools.Table.Updateable(Paist).
                            Where(t => t.Uid == Convert.ToUInt64(Uid)).
                            IgnoreColumns(t => t.Pnid).
                            ExecuteCommandAsync();
                    }
                    else
                    {
                        await MySQLTools.Table.Insertable(Paist).ExecuteCommandAsync();
                    }
                    //绘制标题部分
                    CreatBiliTools.CreatTitleText(ref Img,
                        (string)PersonalCard["info"]["face"],
                        $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                        $"UID:{Uid}" +
                        $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                        $"房间号 - {PersonalCard["room_id"]}");
                    //绘制底部时间
                    CreatBiliTools.CreatButtomTime(ref Img);
                    //图片圆角
                    CreatBiliTools.ImageRounded(ref Img);
                    return Img;
                //Card名称
                case 1:
                    //模糊查询
                    List<Pais> pais = await MySQLTools.Table.Queryable<Pais>().Where(t => t.Pname.Contains(sign)).Take(1000).ToListAsync();
                    //没有找到
                    if (pais.Count == 0)
                    {
                        return CreatBiliTools.ReturnInfo("没有找到该粉丝牌信息！", JObjectCode.Error);
                    }
                    //定义初始宽度高度
                    int pWidth = 900;
                    int pHight = 350;
                    int pText = 350;
                    int pTextL = 80;
                    int FCount = 100;
                    CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, pais.Count, FCount);
                    //计数器
                    int pCount = 0;
                    //绘图
                    Image<Rgba32> Imgs = new(pWidth, pHight, Color.White);
                    //绘制头部图片
                    CreatBiliTools.CreatTitleImage(ref Imgs, CreatBiliTools.PPai);
                    //遍历粉丝牌
                    pais.ForEach(t =>
                    {
                        pCount++;
                        int groupIndex = (pCount - 1) % 200;
                        //绘制文字
                        if (groupIndex == 0 && pCount != 1)
                        {
                            pTextL += 900;
                            pText = 350 - FCount;
                        }
                        RichTextOptions options = new(BiliFonts.FontEmjoy21)
                        {
                            TextAlignment = TextAlignment.Center,
                            //文字位置
                            Origin = new PointF(pTextL, pText)
                        };
                        Color pRs = Color.Black;
                        //判断是否对应
                        if (sign == t.Pname)
                        {
                            pRs = Color.Red;
                        }
                        //绘制文本
                        Imgs.Mutate(x => x.DrawText(
                            options,
                            $"{pCount} - {t.Uname}({t.Uid}) - {t.Pname}",
                            pRs));
                        //认证标识
                        int pRz = t.Rz;
                        if (pRz != 2)
                        {
                            Imgs.Mutate(
                                x => x.DrawImage(
                                    BasicTools.RzGroup(pRz),
                                    new Point(pTextL - 25, pText - 5),
                                    1f
                                    )
                              );
                        }
                        //文字每次加
                        pText += 30;
                    });
                    //绘制头部
                    Imgs.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy50)
                        {
                            Origin = new PointF(80, 75),
                            LineSpacing = 1.2f
                        },
                        $"粉丝勋章 「{sign}」 的搜索结果{Environment.NewLine}" +
                        $"共计 {pCount} 个",
                        Color.Black));
                    //绘制底部
                    CreatBiliTools.CreatButtomTime(ref Imgs);
                    //图片圆角
                    CreatBiliTools.ImageRounded(ref Imgs);
                    return Imgs;
                default:
                    return CreatBiliTools.ReturnInfo("类型错误！\n0 - UID/名称 1 - 粉丝牌", JObjectCode.Error);
            }
        }

        #endregion

        #region 查充电

        /// <summary>
        /// 查充电
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliBattery(string sign)
        {
            //获取JSON数组
            string Json = await BiliClassJson.BiliBattery(sign);
            JToken jToken = JToken.Parse(Json);
            //错误
            if ((int)jToken["code"] != 0)
            {
                return CreatBiliTools.ReturnInfo((string)jToken["msg"], JObjectCode.Warn);
            }
            JToken jArray = jToken["data"];
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            int FCount = 100;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, jArray.Count(), FCount);
            //计数器
            int pCount = 0;
            //绘图
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PCharge);
            //遍历成图
            for (int i = 0; i < jArray.Count(); i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pTextL += 900;
                    pText = 350 - FCount;
                }
                RichTextOptions options = new(BiliFonts.FontEmjoy21)
                {
                    TextAlignment = TextAlignment.Center,
                    //文字位置
                    Origin = new PointF(pTextL, pText)
                };
                //绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"{pCount} - {jArray[i]["uname"]}({jArray[i]["uid"]})" +
                    $"{(string.IsNullOrEmpty((string)jArray[i]["day"]) ? "" : $" - {(string)jArray[i]["day"]} 天")}",
                    Color.Black));
                //文字每次加
                pText += 30;
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync((string)jToken["uid"]);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{jToken["uid"]}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"{jToken["msg"]}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        #endregion

        #region 查关注

        /// <summary>
        /// 查关注
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliFollow(string sign, int max)
        {
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取关注时间列表第一页
            JToken FollowsTime = await BiliTools.GetUserFollowAsync(Uid, 1, 50);
            //锁关注
            if (FollowsTime == null)
            {
                return CreatBiliTools.ReturnInfo("用户锁关注！", JObjectCode.Warn);
            }
            //获取关注列表的第一页
            JToken Follows = await BiliTools.GetUserFollowsAsync(Uid, 1, 50);
            //获取总关注数
            int FollowsCount = (int)FollowsTime["total"];
            //没有关注任何人
            if (FollowsCount == 0)
            {
                return CreatBiliTools.ReturnInfo("用户未关注任何人！", JObjectCode.Warn);
            }
            //最大限制 50的倍数
            int FollowsMax = max;
            if ((max % 50) != 0)
            {
                return CreatBiliTools.ReturnInfo("限制器错误，不是50的倍数！", JObjectCode.Warn);
            }
            //没有页码数 需要计算
            int FollowsNumFinall = FollowsCount >= FollowsMax ? FollowsMax : FollowsCount;
            //根据总关注数 获取翻页数
            int FollowsPages = (int)Math.Ceiling((double)FollowsNumFinall / 50);
            //总关注数 翻页用
            int FollowsPage = FollowsNumFinall;
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            int FCount = 100;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, FollowsNumFinall, FCount);
            //计数器
            int pCount = 0;
            //绘图
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PFollow);
            //开始遍历
            for (int i = 1; i <= FollowsPages; i++)
            {
                //递减
                FollowsPage -= 50;
                //计算当前页数量
                int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 50 - FollowsCount) : 50;
                //第一页只获取数据 并且该接口只在第二次时加载 最大返回100条
                if (i != 1)
                {
                    Follows = await BiliTools.GetUserFollowsAsync(Uid, i, 50);
                }
                if (i != 1 && i == 2)
                {
                    FollowsTime = await BiliTools.GetUserFollowAsync(Uid, i, 50);
                }
                //当前页数量
                int pG = Follows["list"].Count();
                //遍历数量
                for (int j = 0; j < pG; j++)
                {
                    pCount++;
                    int groupIndex = (pCount - 1) % 200;
                    //绘制文字
                    if (groupIndex == 0 && pCount != 1)
                    {
                        pTextL += 900;
                        pText = 350 - FCount;
                    }
                    RichTextOptions options = new(BiliFonts.FontEmjoy21)
                    {
                        TextAlignment = TextAlignment.Center,
                        //文字位置
                        Origin = new PointF(pTextL, pText)
                    };
                    Color pCr = Color.Black;
                    //判断互关？
                    int guard = (int)Follows["list"][j]["attribute"];
                    if (guard == 6)
                    {
                        pCr = Color.DarkRed;
                    }
                    //认证标识
                    int pRz = (int)Follows["list"][j]["attestation_display"]["type"];
                    if (pRz == 2 || pRz == 3)
                    {
                        Img.Mutate(
                            x => x.DrawImage(
                                BasicTools.RzGroup2(pRz),
                                new Point(pTextL - 25, pText - 5),
                                1f
                                )
                          );
                    }
                    //绘制文本
                    Img.Mutate(x => x.DrawText(
                        options,
                        $"{pCount} - {Follows["list"][j]["uname"]}({Follows["list"][j]["mid"]})" +
                        $"{((string)FollowsTime["list"][j]["mid"] == (string)Follows["list"][j]["mid"] ? $" - {basicTools.ToDateTime((long)FollowsTime["list"][j]["mtime"])}" : "")}",
                        pCr));
                    //文字每次加
                    pText += 30;
                }
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"总关注数 - {FollowsCount}" +
                $"{(FollowsCount >= max ? $" - 关注总数超出限制！当前限制为 - {max}" : "")}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
        #endregion

        #region 查藏品

        /// <summary>
        /// 查藏品
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliCollections(string sign)
        {
            //获取JSON数组
            string Json = await BiliClassJson.BiliCollections(sign);
            JToken jToken = JToken.Parse(Json);
            //错误
            if ((int)jToken["code"] != 0)
            {
                return CreatBiliTools.ReturnInfo((string)jToken["msg"], JObjectCode.Error);
            }
            JToken jArray = jToken["data"];
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 100;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, jArray.Count(), FCount);
            //绘制
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //头部图片
            CreatBiliTools.CreatTitleImage(ref Img, CreatBiliTools.PCollection);
            for (int i = 0; i < jArray.Count(); i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 20;
                //换列
                if (groupIndex == 0 && pCount != 1)
                {
                    pAnchorsL += 900;
                    pAnchors = 350 - FCount;
                }
                //绘制
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)jArray[i]["image"], 200, 200),
                        new Point(pAnchorsL, pAnchors),
                        1
                        )
                    );
                //名称
                Img.Mutate(
                    x => x.DrawText(
                        new(BiliFonts.FontEmjoy30)
                        {
                            Origin = new PointF(pAnchorsL + 250, pAnchors),
                            LineSpacing = 1.2f,
                            WrappingLength = 450,
                        },
                        (string)jArray[i]["name"],
                        Color.Black)
                    );
                //杂项
                Img.Mutate(
                    x => x.DrawText(
                        new(BiliFonts.FontEmjoy20)
                        {
                            Origin = new PointF(pAnchorsL + 250, pAnchors + 160),
                            LineSpacing = 1.2f,
                        },
                        $"ID - {jArray[i]["id"]}{(string.IsNullOrEmpty((string)jArray[i]["publisher"]) ? "" : $" | 发行商 - {jArray[i]["publisher"]}")}{Environment.NewLine}" +
                        $"NFT_ID - {jArray[i]["nft_id"]}",
                        Color.Black)
                    );
                pAnchors += 260;
            }
            //头部
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync((string)jToken["uid"]);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{(string)jToken["uid"]}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"藏品数 - {pCount}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
        #endregion

        #region 查装扮

        /// <summary>
        /// 查装扮
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliDressUp(string sign)
        {
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取装扮信息
            JToken JDressUp = await BiliTools.GetUserDressUpAsync(Uid);
            //无装扮信息
            if (!JDressUp["list"].Any())
            {
                return CreatBiliTools.ReturnInfo("该用户没有购买过或隐藏了装扮！", JObjectCode.Warn);
            }
            //获取装扮
            JToken DressUpData = JDressUp["list"];
            int JDressUpCount = (int)JDressUp["count"];
            //取？张小图
            int SmallPic = 4;
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 100;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, JDressUpCount, FCount);
            //绘制
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //绘制头部图片
            Img.Mutate(
                x => x.DrawImage(
                    CreatBiliTools.PDress,
                    new Point(0, 0),
                    0.3f
                    )
                );
            for (int i = 0; i < JDressUpCount; i++)
            {
                pCount++;
                int SmallCount = DressUpData[i]["images"].Count();
                int pIcCount = SmallCount >= SmallPic ? SmallPic : SmallCount;
                int groupIndex = (pCount - 1) % 20;
                //换列
                if (groupIndex == 0 && pCount != 1)
                {
                    pAnchorsL += 900;
                    pAnchors = 350 - FCount;
                }
                //绘制主图
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)DressUpData[i]["images"][0]["small_image"], 200, 200),
                        new Point(pAnchorsL, pAnchors),
                        1
                        )
                    );
                //绘制辅图
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)DressUpData[i]["title_bg_image"], 350, 100),
                        new Point(pAnchorsL + 250, pAnchors + 100),
                        1
                        )
                    );
                //标题
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy30)
                        {
                            Origin = new PointF(pAnchorsL + 250, pAnchors + 3),
                            LineSpacing = 1.2f,
                            WrappingLength = 450,
                        },
                        $"{(string.IsNullOrEmpty((string)DressUpData[i]["garb_title"]) ? "船员" : DressUpData[i]["garb_title"])}",
                        Color.Black));
                //NO./装扮ID
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNscs20)
                        {
                            Origin = new PointF(pAnchorsL + 400, pAnchors + 125),
                            LineSpacing = 1.3f,
                        },
                        $"{(string.IsNullOrEmpty((string)DressUpData[i]["fans_number"]) ? "NO.888888" : DressUpData[i]["fans_number"])}{Environment.NewLine}" +
                        $"ID - {DressUpData[i]["garb_id"]}",
                        Color.Black));
                pAnchors += 260;
            }
            //头部
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"装扮数 - {pCount}");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
        #endregion

        #region 查封禁

        /// <summary>
        /// 查封禁
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliRoomState(string sign)
        {
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //房间号
            ulong Roomid = (ulong)PersonalCard?["room_id"];
            //是否有直播间？
            if (Roomid == 0)
            {
                return CreatBiliTools.ReturnInfo("该用户没有直播间！", JObjectCode.Warn);
            }
            //状态数组
            JToken RoomInfo = await BiliTools.GetBannedInfoAsync(Roomid.ToString());
            //返回值不为0
            if ((int)RoomInfo["code"] != 0)
            {
                return CreatBiliTools.ReturnInfo((string)RoomInfo["msg"], JObjectCode.Error);
            }
            string LockTill = (string)RoomInfo["data"]["lock_till"];
            //判断lock_till
            switch ((string)RoomInfo["data"]["lock_till"])
            {
                case "-2":
                    //查询出最新的场次信息
                    ulong Last_Time =
                        await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Convert.ToUInt64(Uid)).MaxAsync(t => t.End_time);
                    JToken GetDate = await BiliTools.GetBiliGetStatusWithRoomid([Roomid]);
                    //解封时间
                    string Lock_Time_String = GetDate[Roomid.ToString()]["lock_status"]?.ToString();
                    DateTime lockTime = DateTime.Parse(Lock_Time_String);
                    long Lock_Time = ((DateTimeOffset)lockTime).ToUnixTimeSeconds();
                    long Now_Time = ((DateTimeOffset)DateTime.Now).ToUnixTimeSeconds();
                    //距离当前解封
                    TimeSpan Last_TimeDifference = TimeSpan.FromSeconds(Lock_Time - Now_Time);
                    //绘图
                    Image<Rgba32> Img = new(900, 350, Color.White);
                    //查询到场次信息
                    if (Last_Time != 0)
                    {
                        //获取解封时间戳
                        long differenceInSeconds = Lock_Time - (long)Last_Time;
                        TimeSpan TimeDifference = TimeSpan.FromSeconds(differenceInSeconds);
                        //被封禁时间
                        string Banned_Time = basicTools.ToDateTime(Convert.ToInt64(Last_Time));
                        //绘制文本
                        Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy21)
                            {
                                Origin = new PointF(80, 250),
                                LineSpacing = 1.2f
                            },
                            $"封禁时间 {Banned_Time} - " +
                            $"{Lock_Time_String}{Environment.NewLine}" +
                            $"封禁时长为 - {basicTools.SplitNumber(TimeDifference.TotalHours)} 小时 | " +
                            $"距离解封还有 - {basicTools.SplitNumber(Last_TimeDifference.TotalHours)} 小时",
                            Color.Black));
                    }
                    else
                    {
                        //绘制文本
                        Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy21)
                            {
                                Origin = new PointF(80, 250),
                                LineSpacing = 1.2f
                            },
                            $"解封时间 - {Lock_Time_String}{Environment.NewLine}" +
                            $"距离解封还有 - {basicTools.SplitNumber(Last_TimeDifference.TotalHours)} 小时",
                            Color.Black));
                    }
                    //绘制标题部分
                    CreatBiliTools.CreatTitleText(ref Img,
                        (string)PersonalCard["info"]["face"],
                        $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                        $"UID:{Uid}" +
                        $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                        $"房间号 - {PersonalCard["room_id"]}");
                    //绘制底部时间
                    CreatBiliTools.CreatButtomTime(ref Img);
                    //图片圆角
                    CreatBiliTools.ImageRounded(ref Img);
                    return Img;
                case "0":
                    return CreatBiliTools.ReturnInfo("该用户直播间正常！", JObjectCode.Warn);
                //状态码不存在就是永封
                default:
                    string BannedTime = basicTools.ToDateTime(Convert.ToInt64(LockTill));
                    return CreatBiliTools.ReturnInfo($"该用户直播间被永久封禁！", JObjectCode.Error);
            }
        }

        #endregion

        #region 查主包榜单

        /// <summary>
        /// 查主包榜单
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> UserRanking(string sign, int type)
        {
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID错误！", JObjectCode.Warn);
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //是否有直播间？
            if ((int)PersonalCard?["room_id"] == 0)
            {
                return CreatBiliTools.ReturnInfo("该用户没有直播间！", JObjectCode.Warn);
            }
            ulong Uuid = Convert.ToUInt64(Uid);
            JToken UserRankData = await BiliTools.GetUserRankingList(Uuid, type);
            if (UserRankData == null || !UserRankData.Any())
            {
                return CreatBiliTools.ReturnInfo("排行数据获取失败！", JObjectCode.Warn);
            }
            int PageCount = UserRankData.Count();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pText = 350;
            int pTextL = 80;
            int FCount = 100;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pText, ref pTextL, PageCount, FCount);
            //计数器
            int pCount = 0;
            //绘图
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            Color pCr = Color.Black;
            //开始遍历
            for (int i = 0; i < PageCount; i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pTextL += 900;
                    pText = 350 - FCount;
                }
                RichTextOptions options = new(BiliFonts.FontEmjoy21)
                {
                    TextAlignment = TextAlignment.Center,
                    Origin = new PointF(pTextL, pText)
                };
                JToken RankData = UserRankData[i];
                //绘制文本
                Img.Mutate(x => x.DrawText(
                    options,
                    $"{pCount} - {RankData["uname"]}({RankData["uid"]})",
                    pCr));
                //文字每次加
                pText += 30;
            }
            string pTextH = type == 0 ? "金额榜" : "陪伴榜";
            //绘制标题部分
            CreatBiliTools.CreatTitleText(ref Img,
                (string)PersonalCard["info"]["face"],
                $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                $"UID:{Uid}" +
                $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                $"{pTextH} 降序 ↓");
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
        #endregion
    }
}
