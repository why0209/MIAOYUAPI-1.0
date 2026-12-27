using Newtonsoft.Json.Linq;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using WebApplicationAPI.CreatPictures;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// BILI 热榜
    /// </summary>
    public class BiliRankingClassPic
    {
        /// <summary>
        /// 虚拟分区直播热榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliLiveHost()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //遍历页数
            int Pn = Pages / 20;
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pVideo = 350;
            int pVideoL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pVideo, ref pVideoL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotAsync(i);
                for (int j = 0; j < jTokenHotList.Count(); j++)
                {
                    pCount++;
                    int groupIndex = (pCount - 1) % 20;
                    //换列
                    if (groupIndex == 0 && pCount != 1)
                    {
                        pVideoL += 900;
                        pVideo = 350 - FCount;
                    }
                    JToken jTokenData = jTokenHotList[j];
                    //绘制封面
                    Img.Mutate(
                        x => x.DrawImage(
                            CreatBiliTools.LoadFaceImageFromUrl((string)jTokenData["cover"], 360, 200),
                            new Point(pVideoL, pVideo),
                            1
                            ));
                    //绘制头像
                    Img.Mutate(
                        x => x.DrawImage(
                            CreatBiliTools.LoadFaceImageFromUrl((string)jTokenData["face"], 60),
                            new Point(pVideoL + 380, pVideo + 140),
                            1
                            ));
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pVideoL + 800, pVideo + 30),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{pCount}",
                            Color.FromRgba(255, 0, 0, 55)));
                    //标题
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy30)
                            {
                                Origin = new PointF(pVideoL + 380, pVideo + 3),
                                LineSpacing = 1.2f,
                                WrappingLength = 450,
                            },
                            (string)jTokenData["title"],
                            Color.Black));
                    //杂项
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontEmjoy20)
                            {
                                Origin = new PointF(pVideoL + 450, pVideo + 155),
                                LineSpacing = 1.2f,
                            },
                            $"{jTokenData["uname"]} - {jTokenData["uid"]}{Environment.NewLine}" +
                            $"在线 - {basicTools.SplitNumber((double)jTokenData["online"])} | " +
                            $"看过 - {basicTools.SplitNumber((double)jTokenData["watched_show"]["num"])}",
                            Color.Black
                            ));
                    //计数
                    pVideo += 260;
                }
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "VUP分区综合推荐排行前100");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 视频热榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliVideoValueRank()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pVideo = 350;
            int pVideoL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pVideo, ref pVideoL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //获取热榜列表
            JToken jTokenHotList = await BiliTools.GetVideoHotAsync();
            //遍历
            for (int j = 0; j < jTokenHotList.Count(); j++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 20;
                //换列
                if (groupIndex == 0 && pCount != 1)
                {
                    pVideoL += 900;
                    pVideo = 350 - FCount;
                }
                JToken jTokenData = jTokenHotList[j];
                //绘制封面
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)jTokenData["pic"], 360, 200),
                        new Point(pVideoL, pVideo),
                        1
                        ));
                //绘制头像
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)jTokenData["owner"]["face"], 60),
                        new Point(pVideoL + 380, pVideo + 140),
                        1
                        ));
                //排行
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic120)
                        {
                            Origin = new PointF(pVideoL + 800, pVideo + 30),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        $"NO.{pCount}",
                        Color.FromRgba(255, 0, 0, 55)));
                //标题
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy30)
                        {
                            Origin = new PointF(pVideoL + 380, pVideo + 3),
                            LineSpacing = 1.2f,
                            WrappingLength = 450,
                        },
                        (string)jTokenData["title"],
                        Color.Black));
                //杂项
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy20)
                        {
                            Origin = new PointF(pVideoL + 450, pVideo + 155),
                            LineSpacing = 1.2f,
                        },
                        $"{jTokenData["owner"]["name"]} - {jTokenData["owner"]["mid"]}{Environment.NewLine}" +
                        $"观看 - {basicTools.SplitNumber((double)jTokenData["stat"]["view"])} | " +
                        $"喜欢 - {basicTools.SplitNumber((double)jTokenData["stat"]["like"])}",
                        Color.Black
                        ));
                //计数
                pVideo += 260;
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "综合热门视频推荐排行前100");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 主播舰队排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliLiveDailyBoatValueRank()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_value");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["uface"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["uname"],
                        $"UID - {jTokenData["uid"]}{Environment.NewLine}" +
                        $"贡献值 - {basicTools.SplitNumber((double)jTokenData["score"])}");
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 120, pAnchors + 30 - 260),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{pCount}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "主播舰队排行榜");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 船员价值排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliLiveDailyBoatTacketRank()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_ticket");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["uface"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["uname"],
                        $"UID - {jTokenData["uid"]}{Environment.NewLine}" +
                        $"贡献值 - {basicTools.SplitNumber((double)jTokenData["score"])}");
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 120, pAnchors + 30 - 260),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{pCount}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "船员价值排行榜");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 船员人数排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliLiveDailyBoatNumberRank()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 50;
            //遍历页数
            int Pn = (int)Math.Ceiling((double)Pages / 20);
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotDailyAsync(i, "sail_boat_number");
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["uface"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["uname"],
                        $"UID - {jTokenData["uid"]}{Environment.NewLine}" +
                        $"峰值人数 - {basicTools.SplitNumber(Convert.ToDouble(((string)jTokenData["content"]["value"]).Replace(" 人", "")))}");
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 120, pAnchors + 30 - 260),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{pCount}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "船员人数排行榜");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 超能用户排行榜
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliLiveFeedingMonthlyRank()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //总条数
            int Pages = 100;
            //遍历页数
            int Pn = Pages / 50;
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, Pages, FCount);
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pn; i++)
            {
                JToken jTokenHotList = await BiliTools.GetLiveHotFeedingRankAsync(i);
                for (int j = 0; j < jTokenHotList["list"].Count(); j++)
                {
                    JToken jTokenData = jTokenHotList["list"][j];
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        (string)jTokenData["face"],
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        (string)jTokenData["uname"],
                        $"UID - {jTokenData["uid"]}{Environment.NewLine}" +
                        $"贡献值 - {basicTools.SplitNumber((double)jTokenData["score"])}");
                    //排行
                    Img.Mutate(x => x.DrawText(
                            new(BiliFonts.FontNameItalic120)
                            {
                                Origin = new PointF(pAnchorsL + 800 - 120, pAnchors + 30 - 260),
                                HorizontalAlignment = HorizontalAlignment.Right,
                            },
                            $"NO.{pCount}",
                            Color.FromRgba(255, 0, 0, 55)));
                }
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "超能用户排行榜");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }
    }
}
