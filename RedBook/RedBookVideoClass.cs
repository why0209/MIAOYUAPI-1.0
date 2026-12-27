using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.LivingData;
using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.Processing;
using WebApplicationAPI.MeyuBasic;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.BiliBasic;
using SqlSugar;
using WebApplicationAPI.MySQLData;
using System.Text.RegularExpressions;
using WebApplicationAPI.Douyin;

namespace WebApplicationAPI.RedBook
{
    /// <summary>
    /// 小红书视频解析接口
    /// </summary>
    public class RedBookVideoClass
    {
        /// <summary>
        /// 获取小红书解析信息
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetRedBookHybrid(string sign)
        {
            try
            {
                string url = string.Empty;
                //提取纯链
                Match match1 = Regex.Match(sign, @"http://xhslink\.com/a/\S+?\b");
                if (match1.Success)
                {
                    url = match1.Value;
                }
                if (string.IsNullOrEmpty(url))
                {
                    throw new DouyinDataException("小红书分享链接无效");
                }
                JToken RedBookData = await RedRequestClass.GetRedBookHybridAsync(url) ?? throw new DouyinDataException("小红书解析失败");
                
                string VideoType = (string)RedBookData["type"];
                //头像
                //string FaceUrl = (string)RedBookData["face"];
                //简介
                string Desc = ((string)RedBookData["title"]).Replace("\n", "");
                //名称
                string Name = (string)RedBookData["author"];
                //音频
                string? Music = string.Empty;
                //这里老出错
                try
                {
                    Music = RedBookData["music"]["music_url"].ToString();
                }
                catch (Exception pE)
                {
                    //LogHelper.Info($"抖音解析音频时出错！{pE}");
                }
                //BasicTools basicTools = new();
                //视频详情计数
                //JToken VideoCountData = DouyinData["statistics"];
                //喜欢
                string DiggCount = (string)RedBookData["like"];
                ////评论
                //double CommentCount = (double)DouyinData["another"]["data"]["comment"];
                ////点赞
                //double CollectCount = (double)DouyinData["another"]["data"]["collect"];
                ////转发
                //double ShareCount = (double)DouyinData["another"]["data"]["share"];
                ////评论
                //double CommentCount = (double)DouyinData["comment"];
                ////点赞
                //double CollectCount = (double)DouyinData["collect"];
                ////转发
                //double ShareCount = (double)DouyinData["share"];
                //合并文字
                string VideoCountText = $"喜欢 - {DiggCount}";
                Image<Rgba32> Img = null;
                //判断类型
                switch (VideoType)
                {
                    case "视频":
                        Img = new(1000, 500, Color.White);
                        string FaceCover = (string)RedBookData["cover"];
                        string DownUrl = (string)RedBookData["url"];
                        //取短链
                        JToken ShortData = await DouyinRequestClass.GetDouyinShortUrlAsync($"{Deployment.Value("GatewayUrl")}/douyin?url={DownUrl}");
                        DownUrl = (string)ShortData["data"]["long"];
                        byte[] bytesImg = MeyuClass.LoadImageBytesFromUrl(FaceCover);
                        using (Image<Rgba32> ImgBg = Image.Load<Rgba32>(bytesImg))
                        {
                            if (ImgBg != null)
                            {
                                ImgBg.Mutate(x => x.Resize(new ResizeOptions
                                {
                                    Size = new Size(1000, 500),
                                    Mode = ResizeMode.Crop
                                }));
                                Img.Mutate(
                                    x => x.DrawImage(
                                        ImgBg,
                                        new Point(0, 0),
                                    1
                                ));
                                //模糊
                                Img.Mutate(x => x.GaussianBlur(10, Img.Bounds));
                            }
                        }
                        //绘制圆角矩形
                        using (Image<Rgba32> ReImg = new(920, 420, Color.Black))
                        {
                            using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
                            //绘制圆角矩形
                            Img.Mutate(
                                x => x.DrawImage(
                                    ReImgs,
                                    new Point(40, 40),
                                    0.4f
                                    ));
                            //种类
                            Img.Mutate(x => x.DrawText(
                                    new(BiliFonts.FontNameItalic120)
                                    {
                                        Origin = new PointF(940, 200),
                                        HorizontalAlignment = HorizontalAlignment.Right,
                                    },
                                    "BOOK",
                                    Color.FromRgba(255, 182, 193, 70)));
                            //封面
                            Img.Mutate(
                                x => x.DrawImage(
                                    CreatBiliTools.LoadFaceImageFromUrl(bytesImg, 400, 240),
                                    new Point(70, 70),
                                    1
                                    ));
                            if (Desc.Length > 86)
                                Desc = Desc[..86] + "...";
                            //简介
                            Img.Mutate(x => x.DrawText(
                                new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                                {
                                    TextAlignment = TextAlignment.Start,
                                    VerticalAlignment = VerticalAlignment.Top,
                                    Origin = new PointF(500, 70),
                                    WrappingLength = 420,
                                    LineSpacing = 1.3f
                                },
                                Desc,
                                Color.White));
                            //名称
                            Img.Mutate(x => x.DrawText(
                                new(CreatBiliTools.ResizeToFit(
                                    $"@{Name}", CreatBiliTools.FontNameXiaoMi, 21, 600))
                                {
                                    TextAlignment = TextAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Center,
                                    Origin = new PointF(150, 375)
                                },
                                $"@{Name}",
                                Color.White));
                            //二维码
                            Img.Mutate(
                                x => x.DrawImage(
                                    BiliOtherClass.GetQRCodeTrans(DownUrl, 130),
                                    new Point(820, 315),
                                    1
                                    ));
                            Img.Mutate(x => x.DrawText(
                                new(CreatBiliTools.ResizeToFit(
                                    VideoCountText, CreatBiliTools.FontNameXiaoMi, 21, 600))
                                {
                                    TextAlignment = TextAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Center,
                                    Origin = new PointF(70, 335)
                                },
                                VideoCountText,
                                Color.White));
                            //音乐链接不为空
                            if (!string.IsNullOrEmpty(Music))
                            {
                                //二维码
                                Img.Mutate(
                                    x => x.DrawImage(
                                        BiliOtherClass.GetQRCodeTrans(Music, 120),
                                        new Point(700, 320),
                                        1
                                        ));
                            }
                            //绘制底部时间
                            CreatBiliTools.CreatButtomTime(ref Img, 60, string.Empty, Color.White);
                            //图片圆角
                            CreatBiliTools.ImageRounded(ref Img);
                        }
                        break;
                    case "图文":
                        JToken PicturesData = RedBookData["images"];
                        int PicturesCount = PicturesData.Count();
                        //上方空隙拓展
                        int ZizeHeightOut = 150;
                        //下方空隙拓展
                        int ZizeHeightButton = 30;
                        //计算画布大小
                        int Width = 400;
                        int Height = 800;
                        //左右空隙
                        int ZizeWidth = 20;
                        //上下空隙
                        int ZizeHeight = 20;
                        //如果数量>=5
                        if (PicturesCount >= 5)
                        {
                            Width = 2000 + ZizeWidth * 5 + ZizeWidth;
                            Height = (int)Math.Ceiling(PicturesCount / 5f) * 800 + ZizeHeight * (int)Math.Ceiling(PicturesCount / 5f) + ZizeHeight + ZizeHeightOut + ZizeHeightButton;
                        }
                        else
                        {
                            Width = PicturesCount * 400 + ZizeWidth * PicturesCount + ZizeWidth;
                            Height += ZizeHeight * 2 + ZizeHeightOut + ZizeHeightButton;
                        }
                        Img = new(Width, Height, Color.White);
                        Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
                        using (Image<Rgba32> ImgBg = MeyuClass.LoadImageFromUrl(My.Picurl))
                        {
                            if (ImgBg != null)
                            {
                                //绘制背景
                                ImgBg.Mutate(x => x.Resize(new ResizeOptions
                                {
                                    Size = new Size(Width, Height),
                                    Mode = ResizeMode.Crop
                                }));
                                Img.Mutate(
                                    x => x.DrawImage(
                                        ImgBg,
                                        new Point(0, 0),
                                    1
                                ));
                                //模糊
                                Img.Mutate(x => x.GaussianBlur(10, Img.Bounds));
                            }
                        }
                        //绘制圆角矩形
                        using (Image<Rgba32> ReImg = new(400, 200, Color.Black))
                        {
                            using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
                            //绘制圆角矩形
                            Img.Mutate(
                                x => x.DrawImage(
                                    ReImgs,
                                    new Point(Img.Width / 2 - 200, Img.Height - 33),
                                    0.6f
                                    ));
                        }
                        //绘制标头
                        using (Image<Rgba32> ReImg = new(400, 150, Color.Black))
                        {
                            using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
                            //绘制圆角矩形
                            Img.Mutate(
                                x => x.DrawImage(
                                    ReImgs,
                                    new Point(Img.Width / 2 - 200, 10),
                                    0.6f
                                    ));
                            if (Desc.Length > 70)
                                Desc = Desc[..70] + "...";
                            //简介
                            Img.Mutate(x => x.DrawText(
                                new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
                                {
                                    TextAlignment = TextAlignment.Start,
                                    VerticalAlignment = VerticalAlignment.Top,
                                    Origin = new PointF(Img.Width / 2 - 180, 25),
                                    WrappingLength = 370,
                                    LineSpacing = 1.3f
                                },
                                Desc,
                                Color.White));
                            Img.Mutate(x => x.DrawText(
                                new(CreatBiliTools.ResizeToFit(
                                    VideoCountText, CreatBiliTools.FontNameXiaoMi, 20, 370))
                                {
                                    TextAlignment = TextAlignment.Center,
                                    VerticalAlignment = VerticalAlignment.Center,
                                    Origin = new PointF(Img.Width / 2 - 180, 140)
                                },
                                VideoCountText,
                                Color.White));
                        }
                        //遍历图集
                        int X = ZizeWidth;
                        int Y = ZizeHeight + +ZizeHeightOut;
                        for (int i = 1; i <= PicturesCount; i++)
                        {
                            string PicUrl = (string)PicturesData[i - 1];
                            Image<Rgba32> FmPic = CreatBiliTools.LoadFaceImageFromUrl(PicUrl, 400, 800);
                            CreatBiliTools.ImageRounded(ref FmPic);
                            Img.Mutate(
                                x => x.DrawImage(
                                    FmPic,
                                    new Point(X, Y),
                                    1
                               ));
                            //顺序
                            //Img.Mutate(x => x.DrawText(
                            //        new(new Font(CreatBiliTools.FontNameXiaoMi, 300))
                            //        {
                            //            Origin = new PointF(X + 200, Y + 400),
                            //            VerticalAlignment = VerticalAlignment.Center,
                            //            HorizontalAlignment = HorizontalAlignment.Center,
                            //        },
                            //        i.ToString(),
                            //         Color.FromRgba(255, 182, 193, 70)));
                            ////绘制二维码
                            //using (Image<Rgba32> ReImg = new(170, 165, Color.Black))
                            //{
                            //    using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
                            //    //绘制圆角矩形
                            //    Img.Mutate(
                            //        x => x.DrawImage(
                            //            ReImgs,
                            //            new Point(X + 220, Y + 625),
                            //            0.4f
                            //            ));
                            //}
                            ////二维码
                            //Img.Mutate(
                            //    x => x.DrawImage(
                            //        BiliOtherClass.GetQRCodeTrans(PicUrl, 160),
                            //        new Point(X + 225, Y + 627),
                            //        1
                            //        ));
                            X += 400 + ZizeWidth;
                            if (i % 5 == 0)
                            {
                                Y += 800 + ZizeHeight;
                                X = ZizeWidth;
                            }
                        }
                        //绘制底部时间
                        CreatBiliTools.CreatButtomTime(ref Img, 20, string.Empty, Color.White);
                        //图片圆角
                        CreatBiliTools.ImageRounded(ref Img);
                        break;
                }
                if (Img == null)
                {
                    throw new DouyinDataException("暂不支持该类型");
                }
                return Img;
            }
            //自定义错误
            catch (DouyinDataException pX)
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
