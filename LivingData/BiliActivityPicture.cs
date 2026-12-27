using Newtonsoft.Json.Linq;
using SixLabors.Fonts;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.CreatPictures;
using SixLabors.ImageSharp.Processing;

namespace WebApplicationAPI.LivingData
{
    public class BiliActivityPicture
    {
        /// <summary>
        /// 【VirtuaReal成员研学之旅】资格赛积分排行
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetVirtuaReal()
        {
            try
            {
                //获取数据
                List<FollowData> ActivityLiveStar = await BiliActivityClass.GetActivityLiveStarJsonAsync();
                //判定是否为空
                if (ActivityLiveStar.Count == 0)
                {
                    throw new LivingDataException("活动信息获取失败");
                }
                //总人数
                int AllCount = ActivityLiveStar.Count;
                Image<Rgba32> Img = null;
                //定义初始宽度高度
                int pWidth = 900;
                int pHight = 350;
                int pAnchors = 350;
                int pAnchorsL = 40;
                int FCount = 210;
                int pCount = 0;
                CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, AllCount, FCount);
                Img = new(pWidth, pHight, Color.White);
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
                    $"总人数 - {AllCount}",
                    Color.Black));
                //遍历
                for (int i = 0; i < AllCount; i++)
                {
                    FollowData jTokenData = ActivityLiveStar[i];
                    //积分
                    long Coin = jTokenData.Score;
                    //直播状态
                    string LivingData = jTokenData.Living ? "正在直播" : "未直播";
                    CreatBiliTools.CreatImageAnchors(ref Img,
                        ref pCount,
                        ref pAnchorsL,
                        ref pAnchors,
                        FCount,
                        jTokenData.Face,
                        BiliFonts.FontEmjoy30,
                        BiliFonts.FontEmjoy20,
                        jTokenData.Uname,
                        $"UID - {jTokenData.Uid} | 状态 - {LivingData}{Environment.NewLine}" +
                        $"积分 - {basicTools.SplitNumber(Coin)}");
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
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img);
                //绘制顶部标题
                CreatBiliTools.CreatTopRank(ref Img, "【VirtuaReal成员研学之旅】资格赛积分排行");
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
    }
}
