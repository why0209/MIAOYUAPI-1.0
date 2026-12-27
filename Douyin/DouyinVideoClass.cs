using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.LivingData;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.Processing;
using WebApplicationAPI.MeyuBasic;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.BiliBasic;
using SqlSugar;
using WebApplicationAPI.MySQLData;
using System.Text.RegularExpressions;
using System.Web;

namespace WebApplicationAPI.Douyin
{
    /// <summary>
    /// 抖音视频解析接口
    /// </summary>
    public class DouyinVideoClass
    {
        ///// <summary>
        ///// 获取抖音解析信息
        ///// </summary>
        ///// <returns></returns>
        //public static async Task<Image<Rgba32>> GetDouyinHybrid(string sign, bool tiktok = false)
        //{
        //    try
        //    {

        //        //string jsonStr = streamReader.ReadToEnd();
        //        //streamReader.Close();
        //        //streamReader.Dispose();
        //        //JToken DouyinData = JToken.Parse(jsonStr)["data"];
        //        JToken DouyinData = await DouyinRequestClass.GetDouyinHybridAsync(sign) ?? throw new DouyinDataException("抖音解析失败");
        //        string VideoType = ((string)DouyinData["platform"]).ToUpper();
        //        bool Tiktok = VideoType == "TIKTOK";
        //        if (Tiktok && !tiktok)
        //        {
        //            throw new DouyinDataException("Tiktok内容拒绝解析");
        //        }
        //        //头像
        //        string FaceUrl = (string)DouyinData["author"]["avatar_thumb"]["url_list"][0];
        //        //简介
        //        string Desc = ((string)DouyinData["desc"]).Replace("\n", "");
        //        //名称
        //        string Name = (string)DouyinData["author"]["nickname"];
        //        //音频
        //        string? Music = string.Empty;
        //        //这里老出错
        //        //try
        //        //{
        //        //    if (!string.IsNullOrEmpty((string)DouyinData?["music"]) && (bool)DouyinData?["music"]?["play_url"]?["url_list"].Any())
        //        //    {
        //        //        Music = DouyinData?["music"]?["play_url"]?["url_list"]?[0]?.ToString();
        //        //    }
        //        //}
        //        //catch (Exception pE)
        //        //{
        //        //    LogHelper.Info($"抖音解析音频时出错！{pE}");
        //        //}
        //        BasicTools basicTools = new();
        //        //视频详情计数
        //        JToken VideoCountData = DouyinData["statistics"];
        //        //喜欢
        //        double DiggCount = (double)VideoCountData["digg_count"];
        //        //评论
        //        double CommentCount = (double)VideoCountData["comment_count"];
        //        //点赞
        //        double CollectCount = (double)VideoCountData["collect_count"];
        //        //转发
        //        double ShareCount = (double)VideoCountData["share_count"];
        //        //合并文字
        //        string VideoCountText = $"喜欢 - {basicTools.SplitNumber(DiggCount)} 评论 - {basicTools.SplitNumber(CommentCount)} " +
        //            $"点赞 - {basicTools.SplitNumber(CollectCount)} 转发 - {basicTools.SplitNumber(ShareCount)}";
        //        Image<Rgba32> Img = null;
        //        //判断类型
        //        switch ((string)DouyinData["type"])
        //        {
        //            case "video":
        //                Img = new(1000, 500, Color.White);
        //                string FaceCover = (string)DouyinData["cover_data"]["cover"]["url_list"][0];
        //                if (Tiktok)
        //                {
        //                    FaceCover = FaceCover.Replace("https://", "http://");
        //                    FaceUrl = FaceUrl.Replace("https://", "http://");
        //                    if (!string.IsNullOrEmpty(Music))
        //                        Music = Music.Replace("https://", "http://");
        //                }
        //                string DownUrl = (string)DouyinData["video_data"]["nwm_video_url"];
        //                byte[] bytesImg = MeyuClass.LoadImageBytesFromUrl(FaceCover);
        //                using (Image<Rgba32> ImgBg = Image.Load<Rgba32>(bytesImg))
        //                {
        //                    if (ImgBg != null)
        //                    {
        //                        ImgBg.Mutate(x => x.Resize(new ResizeOptions
        //                        {
        //                            Size = new Size(1000, 500),
        //                            Mode = ResizeMode.Crop
        //                        }));
        //                        Img.Mutate(
        //                            x => x.DrawImage(
        //                                ImgBg,
        //                                new Point(0, 0),
        //                            1
        //                        ));
        //                        //模糊
        //                        Img.Mutate(x => x.GaussianBlur(10, Img.Bounds));
        //                    }
        //                }
        //                //绘制圆角矩形
        //                using (Image<Rgba32> ReImg = new(920, 420, Color.Black))
        //                {
        //                    using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
        //                    //绘制圆角矩形
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            ReImgs,
        //                            new Point(40, 40),
        //                            0.4f
        //                            ));
        //                    ////持续时间
        //                    //string DurationTime = FormatSecondsToMinutesAndSeconds((int)DouyinData["music"]["video_duration"]);
        //                    ////时长
        //                    //Img.Mutate(x => x.DrawText(
        //                    //        new(BiliFonts.FontNameItalic120)
        //                    //        {
        //                    //            Origin = new PointF(940, 200),
        //                    //            HorizontalAlignment = HorizontalAlignment.Right,
        //                    //        },
        //                    //        DurationTime,
        //                    //        Color.FromRgba(255, 182, 193, 70)));
        //                    //种类
        //                    Img.Mutate(x => x.DrawText(
        //                            new(BiliFonts.FontNameItalic120)
        //                            {
        //                                Origin = new PointF(940, 200),
        //                                HorizontalAlignment = HorizontalAlignment.Right,
        //                            },
        //                            VideoType,
        //                            Color.FromRgba(255, 182, 193, 70)));
        //                    //封面
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            CreatBiliTools.LoadFaceImageFromUrl(bytesImg, 400, 240),
        //                            new Point(70, 70),
        //                            1
        //                            ));
        //                    if (Desc.Length > 86)
        //                        Desc = Desc[..86] + "...";
        //                    //简介
        //                    Img.Mutate(x => x.DrawText(
        //                        new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
        //                        {
        //                            TextAlignment = TextAlignment.Start,
        //                            VerticalAlignment = VerticalAlignment.Top,
        //                            Origin = new PointF(500, 70),
        //                            WrappingLength = 420,
        //                            LineSpacing = 1.3f
        //                        },
        //                        Desc,
        //                        Color.White));
        //                    //头像
        //                    Img.Mutate(x => x.DrawImage(
        //                            CreatBiliTools.LoadFaceImageFromUrl(FaceUrl, 70),
        //                            new Point(70, 355),
        //                            1
        //                        )
        //                    );
        //                    //名称
        //                    Img.Mutate(x => x.DrawText(
        //                        new(CreatBiliTools.ResizeToFit(
        //                            $"@{Name}", CreatBiliTools.FontNameXiaoMi, 21, 600))
        //                        {
        //                            TextAlignment = TextAlignment.Center,
        //                            VerticalAlignment = VerticalAlignment.Center,
        //                            Origin = new PointF(150, 375)
        //                        },
        //                        $"@{Name}",
        //                        Color.White));
        //                    //二维码
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            BiliOtherClass.GetQRCodeTrans(DownUrl, 120),
        //                            new Point(820, 320),
        //                            1
        //                            ));
        //                    if (!Tiktok)
        //                    {
        //                        double FansCount = (double)DouyinData["author"]["follower_count"];
        //                        double FavoritingCount = (double)DouyinData["author"]["favoriting_count"];
        //                        string FansAndFavoriting = $"粉丝 - {basicTools.SplitNumber(FansCount)} 收藏 - {basicTools.SplitNumber(FavoritingCount)}";
        //                        //收藏/粉丝
        //                        Img.Mutate(x => x.DrawText(
        //                            new(CreatBiliTools.ResizeToFit(
        //                                FansAndFavoriting, CreatBiliTools.FontNameXiaoMi, 21, 600))
        //                            {
        //                                TextAlignment = TextAlignment.Center,
        //                                VerticalAlignment = VerticalAlignment.Center,
        //                                Origin = new PointF(150, 405)
        //                            },
        //                            FansAndFavoriting,
        //                            Color.White));
        //                        Img.Mutate(x => x.DrawText(
        //                            new(CreatBiliTools.ResizeToFit(
        //                                FansAndFavoriting, CreatBiliTools.FontNameXiaoMi, 21, 600))
        //                            {
        //                                TextAlignment = TextAlignment.Center,
        //                                VerticalAlignment = VerticalAlignment.Center,
        //                                Origin = new PointF(150, 405)
        //                            },
        //                            FansAndFavoriting,
        //                            Color.White));
        //                    }
        //                    Img.Mutate(x => x.DrawText(
        //                        new(CreatBiliTools.ResizeToFit(
        //                            VideoCountText, CreatBiliTools.FontNameXiaoMi, 21, 600))
        //                        {
        //                            TextAlignment = TextAlignment.Center,
        //                            VerticalAlignment = VerticalAlignment.Center,
        //                            Origin = new PointF(70, 335)
        //                        },
        //                        VideoCountText,
        //                        Color.White));
        //                    //音乐链接不为空
        //                    if (!string.IsNullOrEmpty(Music))
        //                    {
        //                        //二维码
        //                        Img.Mutate(
        //                            x => x.DrawImage(
        //                                BiliOtherClass.GetQRCodeTrans(Music, 120),
        //                                new Point(700, 320),
        //                                1
        //                                ));
        //                    }
        //                    //绘制底部时间
        //                    CreatBiliTools.CreatButtomTime(ref Img, 60, string.Empty, Color.White);
        //                    //图片圆角
        //                    CreatBiliTools.ImageRounded(ref Img);
        //                }
        //                break;
        //            case "image":
        //                JToken PicturesData = DouyinData["image_data"]["no_watermark_image_list"];
        //                int PicturesCount = PicturesData.Count();
        //                //上方空隙拓展
        //                int ZizeHeightOut = 150;
        //                //下方空隙拓展
        //                int ZizeHeightButton = 30;
        //                //计算画布大小
        //                int Width = 400;
        //                int Height = 800;
        //                //左右空隙
        //                int ZizeWidth = 20;
        //                //上下空隙
        //                int ZizeHeight = 20;
        //                //如果数量>=5
        //                if (PicturesCount >= 5)
        //                {
        //                    Width = 2000 + ZizeWidth * 5 + ZizeWidth;
        //                    Height = (int)Math.Ceiling(PicturesCount / 5f) * 800 + ZizeHeight * (int)Math.Ceiling(PicturesCount / 5f) + ZizeHeight + ZizeHeightOut + ZizeHeightButton;
        //                }
        //                else
        //                {
        //                    Width = PicturesCount * 400 + ZizeWidth * PicturesCount + ZizeWidth;
        //                    Height += ZizeHeight * 2 + ZizeHeightOut + ZizeHeightButton;
        //                }
        //                Img = new(Width, Height, Color.White);
        //                Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
        //                using (Image<Rgba32> ImgBg = MeyuClass.LoadImageFromUrl(My.Picurl))
        //                {
        //                    if (ImgBg != null)
        //                    {
        //                        //绘制背景
        //                        ImgBg.Mutate(x => x.Resize(new ResizeOptions
        //                        {
        //                            Size = new Size(Width, Height),
        //                            Mode = ResizeMode.Crop
        //                        }));
        //                        Img.Mutate(
        //                            x => x.DrawImage(
        //                                ImgBg,
        //                                new Point(0, 0),
        //                            1
        //                        ));
        //                        //模糊
        //                        Img.Mutate(x => x.GaussianBlur(10, Img.Bounds));
        //                    }
        //                }
        //                //绘制圆角矩形
        //                using (Image<Rgba32> ReImg = new(400, 200, Color.Black))
        //                {
        //                    using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
        //                    //绘制圆角矩形
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            ReImgs,
        //                            new Point(Img.Width / 2 - 200, Img.Height - 33),
        //                            0.6f
        //                            ));
        //                }
        //                //绘制标头
        //                using (Image<Rgba32> ReImg = new(400, 150, Color.Black))
        //                {
        //                    using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
        //                    //绘制圆角矩形
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            ReImgs,
        //                            new Point(Img.Width / 2 - 200, 10),
        //                            0.6f
        //                            ));
        //                    if (Desc.Length > 80)
        //                        Desc = Desc[..80] + "...";
        //                    //简介
        //                    Img.Mutate(x => x.DrawText(
        //                        new(new Font(CreatBiliTools.FontNameXiaoMi, 20))
        //                        {
        //                            TextAlignment = TextAlignment.Start,
        //                            VerticalAlignment = VerticalAlignment.Top,
        //                            Origin = new PointF(Img.Width / 2 - 180, 25),
        //                            WrappingLength = 370,
        //                            LineSpacing = 1.3f
        //                        },
        //                        Desc,
        //                        Color.White));
        //                    Img.Mutate(x => x.DrawText(
        //                        new(CreatBiliTools.ResizeToFit(
        //                            VideoCountText, CreatBiliTools.FontNameXiaoMi, 20, 370))
        //                        {
        //                            TextAlignment = TextAlignment.Center,
        //                            VerticalAlignment = VerticalAlignment.Center,
        //                            Origin = new PointF(Img.Width / 2 - 180, 140)
        //                        },
        //                        VideoCountText,
        //                        Color.White));
        //                }
        //                //遍历图集
        //                int X = ZizeWidth;
        //                int Y = ZizeHeight + +ZizeHeightOut;
        //                for (int i = 1; i <= PicturesCount; i++)
        //                {
        //                    string PicUrl = (string)PicturesData[i - 1];
        //                    Image<Rgba32> FmPic = CreatBiliTools.LoadFaceImageFromUrl(PicUrl, 400, 800);
        //                    CreatBiliTools.ImageRounded(ref FmPic);
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            FmPic,
        //                            new Point(X, Y),
        //                            1
        //                       ));
        //                    //顺序
        //                    //Img.Mutate(x => x.DrawText(
        //                    //        new(new Font(CreatBiliTools.FontNameXiaoMi, 300))
        //                    //        {
        //                    //            Origin = new PointF(X + 200, Y + 400),
        //                    //            VerticalAlignment = VerticalAlignment.Center,
        //                    //            HorizontalAlignment = HorizontalAlignment.Center,
        //                    //        },
        //                    //        i.ToString(),
        //                    //         Color.FromRgba(255, 182, 193, 70)));
        //                    //绘制二维码
        //                    using (Image<Rgba32> ReImg = new(170, 165, Color.Black))
        //                    {
        //                        using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
        //                        //绘制圆角矩形
        //                        Img.Mutate(
        //                            x => x.DrawImage(
        //                                ReImgs,
        //                                new Point(X + 220, Y + 625),
        //                                0.4f
        //                                ));
        //                    }
        //                    //二维码
        //                    Img.Mutate(
        //                        x => x.DrawImage(
        //                            BiliOtherClass.GetQRCodeTrans(PicUrl, 160),
        //                            new Point(X + 225, Y + 627),
        //                            1
        //                            ));
        //                    X += 400 + ZizeWidth;
        //                    if (i % 5 == 0)
        //                    {
        //                        Y += 800 + ZizeHeight;
        //                        X = ZizeWidth;
        //                    }
        //                }
        //                //绘制底部时间
        //                CreatBiliTools.CreatButtomTime(ref Img, 20, string.Empty, Color.White);
        //                //图片圆角
        //                CreatBiliTools.ImageRounded(ref Img);
        //                break;
        //        }
        //        if (Img == null)
        //        {
        //            throw new DouyinDataException("暂不支持该类型");
        //        }
        //        return Img;
        //    }
        //    //自定义错误
        //    catch (DouyinDataException pX)
        //    {
        //        return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
        //    }
        //    //其他错误
        //    catch (Exception pX)
        //    {
        //        LogHelper.Info(pX.Message);
        //        return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
        //    }
        //}

        /// <summary>
        /// 获取抖音解析信息
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetDouyinHybrid(string sign)
        {
            try
            {
                string url = string.Empty;
                //提取纯链
                Match match1 = Regex.Match(sign, @"https:\/\/(v\.douyin|qishui\.douyin)\.com\/s?\/?([a-zA-Z0-9]+)/?");
                Match match2 = Regex.Match(sign, @"\d{5,}");
                if (match1.Success)
                {
                    url = match1.Value;
                }
                else if (match2.Success)
                {
                    url = HttpUtility.UrlEncode(sign);
                }
                if (string.IsNullOrEmpty(url))
                {
                    throw new DouyinDataException("抖音分享链接无效");
                }
                JToken DouyinData = await DouyinRequestClass.GetDouyinHybrid2Async(url) ?? throw new DouyinDataException("抖音解析失败");
                
                string VideoType = (string)DouyinData["type"];
                //头像
                string FaceUrl = (string)DouyinData["face"];
                //简介
                string Desc = ((string)DouyinData["title"]).Replace("\n", "");
                //名称
                string Name = (string)DouyinData["author"];
                //音频
                string? Music = string.Empty;
                //这里老出错
                try
                {
                    Music = DouyinData["music"]["music_url"].ToString();
                }
                catch
                {
                    //LogHelper.Info($"抖音解析音频时出错！{pE}");
                }
                BasicTools basicTools = new();
                //视频详情计数
                //JToken VideoCountData = DouyinData["statistics"];
                //喜欢
                double DiggCount = (double)DouyinData["like"];
                ////评论
                //double CommentCount = (double)DouyinData["another"]["data"]["comment"];
                ////点赞
                //double CollectCount = (double)DouyinData["another"]["data"]["collect"];
                ////转发
                //double ShareCount = (double)DouyinData["another"]["data"]["share"];
                //评论
                double CommentCount = (double)DouyinData["comment"];
                //点赞
                double CollectCount = (double)DouyinData["collect"];
                //转发
                double ShareCount = (double)DouyinData["share"];
                //合并文字
                string VideoCountText = $"{(VideoType != "音乐" ? $"喜欢 - {basicTools.SplitNumber(DiggCount)}" : string.Empty)} 评论 - {basicTools.SplitNumber(CommentCount)} " +
                    $"收藏 - {basicTools.SplitNumber(CollectCount)} 转发 - {basicTools.SplitNumber(ShareCount)}";
                Image<Rgba32> Img = null;
                //判断类型
                switch (VideoType)
                {
                    case "视频":
                    case "音乐":
                        Img = new(1000, 500, Color.White);
                        string FaceCover = (string)DouyinData["cover"];
                        string DownUrl = (string)DouyinData["url"];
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
                            if (VideoType == "视频")
                            {
                                double FansCount = (double)DouyinData["user_fans"];
                                double FavoritingCount = (double)DouyinData["user_favoriting"];
                                double LikeCount = (double)DouyinData["user_like"];
                                string FansAndFavoriting = $"粉丝 - {basicTools.SplitNumber(FansCount)} 获赞 - {basicTools.SplitNumber(LikeCount)} 收藏 - {basicTools.SplitNumber(FavoritingCount)}";
                                //收藏/粉丝
                                Img.Mutate(x => x.DrawText(
                                    new(CreatBiliTools.ResizeToFit(
                                        FansAndFavoriting, CreatBiliTools.FontNameXiaoMi, 21, 600))
                                    {
                                        TextAlignment = TextAlignment.Center,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Origin = new PointF(150, 405)
                                    },
                                    FansAndFavoriting,
                                    Color.White));
                                Img.Mutate(x => x.DrawText(
                                    new(CreatBiliTools.ResizeToFit(
                                        FansAndFavoriting, CreatBiliTools.FontNameXiaoMi, 21, 600))
                                    {
                                        TextAlignment = TextAlignment.Center,
                                        VerticalAlignment = VerticalAlignment.Center,
                                        Origin = new PointF(150, 405)
                                    },
                                    FansAndFavoriting,
                                    Color.White));
                            }
                            //种类
                            Img.Mutate(x => x.DrawText(
                                    new(BiliFonts.FontNameItalic120)
                                    {
                                        Origin = new PointF(940, 200),
                                        HorizontalAlignment = HorizontalAlignment.Right,
                                    },
                                    VideoType == "视频" ? "DOUYIN" : "MUSIC",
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
                            //头像
                            Img.Mutate(x => x.DrawImage(
                                    CreatBiliTools.LoadFaceImageFromUrl(FaceUrl, 70),
                                    new Point(70, 355),
                                    1
                                )
                            );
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
                    case "混合":
                        JToken PicturesData = DouyinData["images"];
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
                            if (VideoType == "混合")
                            {
                                string Type = (string)PicturesData[i - 1]["type"];
                                string Image = (string)PicturesData[i - 1]["image"];
                                Image<Rgba32> FmPic = CreatBiliTools.LoadFaceImageFromUrl(Image, 400, 800);
                                CreatBiliTools.ImageRounded(ref FmPic);
                                Img.Mutate(
                                    x => x.DrawImage(
                                        FmPic,
                                        new Point(X, Y),
                                        1
                                   ));
                                if (Type == "video")
                                {
                                    string VideoUrl = (string)PicturesData[i - 1]["video"];
                                    //绘制二维码
                                    using (Image<Rgba32> ReImg = new(170, 165, Color.Black))
                                    {
                                        using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
                                        //绘制圆角矩形
                                        Img.Mutate(
                                            x => x.DrawImage(
                                                ReImgs,
                                                new Point(X + 220, Y + 625),
                                                0.4f
                                                ));
                                    }
                                    //二维码
                                    Img.Mutate(
                                        x => x.DrawImage(
                                            BiliOtherClass.GetQRCodeTrans(VideoUrl, 160),
                                            new Point(X + 225, Y + 627),
                                            1
                                    ));
                                }
                            }
                            else 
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
                            }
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
