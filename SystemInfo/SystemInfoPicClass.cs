using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SqlSugar;
using WebApplicationAPI.MeyuBasic;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.CreatPictures;
using SixLabors.Fonts;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MenuBasic;
using Flurl.Http;

namespace WebApplicationAPI.SystemInfo
{
    /// <summary>
    /// 系统状态
    /// </summary>
    public static class SystemInfoPicClass
    {
        /// <summary>
        /// 系统状态
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> SystemInfoPicAsync(string apikey, string botqq = "0", string botname = "Bot", string botversion = "DDBOT 版本：1.1.4（自编译版）",string charts = "")
        {
            //获取系统状态JSON
            JToken GetSystemInfo = JToken.Parse(SystemInfoClass.SystemInfo(apikey));
            if ((int)GetSystemInfo["code"] != 0)
            {
                throw new Exception("系统状态获取失败！");
            }
            //默认高
            int Height = 950;
            //存放到数组
            List<string> echarts = [];
            //多图表？
            bool HasMoreCharts = false;
            //多组状态
            if (charts.Length > 0)
            {
                //按照|分割
                echarts = [.. charts.Split('|')];
                //高度
                Height = echarts.Count * 335 + 950;
                //更正状态
                HasMoreCharts = true;
            }
            //绘图
            Image<Rgba32> Img = new(840, Height, Color.White);
            //绘制背景
            Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
            using (Image<Rgba32> ImgBg = MeyuClass.LoadImageFromUrl(My.Picurl))
            {
                if (ImgBg != null)
                {
                    //绘制背景
                    ImgBg.Mutate(x => x.Resize(new ResizeOptions
                    {
                        Size = new Size(840, Height),
                        Mode = ResizeMode.Crop
                    }));
                    Img.Mutate(
                        x => x.DrawImage(
                            ImgBg,
                            new Point(0, 0),
                            1
                    ));
                }
            }
            ConvertToAvatarImg(ref Img, 400, 34, 40);
            //绘制头像
            Img.Mutate(
                x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl($"https://q1.qlogo.cn/g?b=qq&nk={botqq}&s=640", 200),
                    new Point(80, 130),
                    1
            ));
            //绘制文字 彩色字
            int startX = 300;
            int startY = 70;
            string[] BotName = botname.Select(c => c.ToString()).ToArray();
            for (int i = 0; i < BotName.Length; i++)
            {
                byte greenValue = (byte)(128 * i / (BotName.Length - 1));
                Color color = Color.FromRgb(255, greenValue, 0);// 红黄渐变
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 70))
                    {
                        Origin = new PointF(startX, startY)
                    },
                    BotName[i],
                    color));
                var metrics = TextMeasurer.MeasureSize(BotName[i], new TextOptions(new Font(CreatBiliTools.FontNameXiaoMi, 70)));
                startX += (int)metrics.Width;
            }
            //获取系统运行时间
            long tickCount = Environment.TickCount64;
            TimeSpan uptime = TimeSpan.FromMilliseconds(tickCount);
            //绘制基本信息
            Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 25))
                    {
                        Origin = new PointF(310, 140),
                        TextAlignment = TextAlignment.Start,
                        LineSpacing = 1.5f,
                        WrappingLength = 500
                    },
                    $"---------------运行时长-------------{Environment.NewLine}" +
                    $"已运行：{uptime.Days}天 {uptime.Hours}小时 {uptime.Minutes}分钟 {uptime.Seconds}秒{Environment.NewLine}" +
                    $"---------------版本相关-------------{Environment.NewLine}" +
                    $"{botversion}{Environment.NewLine}" +
                    $"MIAOYU API 版本：{LoadClass.Version}{Environment.NewLine}" +
                    $"运行环境及架构：{GetSystemInfo["data"][0]["OSPlatformID"]} {GetSystemInfo["data"][0]["OSArchitecture"]}{Environment.NewLine}" +
                    $".NET Core 版本：{GetSystemInfo["data"][0]["FrameworkVersion"]}{Environment.NewLine}",
                    Color.White));
            //默认本地状态位置
            //+50
            ConvertToAvatarImg(ref Img, 300, 34, 480);
            //绘制状态图表
            Image<Rgba32> StateImg = Image.Load<Rgba32>(await LivingDataRequest.GetStateChartBytesAsync(GetSystemInfo));
            Img.Mutate(
                x => x.DrawImage(
                    StateImg,
                    new Point(17, 445),
                    1
            ));
            Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameXiaoMi, 16))
                    {
                        //+63
                        Origin = new PointF(420, 757),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                    },
                    $" - {(string)GetSystemInfo["data"][0]["Tag"]} - ",
                    Color.White));
            //绘制CPU文字
            Img.Mutate(x => x.DrawText(
                new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                {
                    //+50
                    Origin = new PointF(180, 695),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    LineSpacing = 1.3f
                },
                $"{GetSystemInfo["data"][0]["CPU_ID"][0]["CPU_HART"]}核 {GetSystemInfo["data"][0]["CPU_ID"][0]["CPU_PROCRESSORS"]}线程{Environment.NewLine}" +
                $"频率 {GetSystemInfo["data"][0]["CPU_ID"][0]["CPU_MHZ"]}MHz{Environment.NewLine}",
                Color.White));
            //绘制内存文字
            Img.Mutate(x => x.DrawText(
                new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                {
                    //+50
                    Origin = new PointF(420, 695),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    LineSpacing = 1.3f
                },
                $"已用 {GetSystemInfo["data"][0]["RAM_UsedSize"]}M{Environment.NewLine}" +
                $"共计 {GetSystemInfo["data"][0]["RAM_TotalSize"]}M",
                Color.White));
            //绘制硬盘文字
            Img.Mutate(x => x.DrawText(
                new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                {
                    //+50
                    Origin = new PointF(660, 695),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center,
                    LineSpacing = 1.3f
                },
                $"已用 {GetSystemInfo["data"][0]["DISK_UsedSize"]}GB{Environment.NewLine}" +
                $"共计 {GetSystemInfo["data"][0]["DISK_TotalSize"]}GB",
                Color.White));
            int ChartsHeight = 480;
            //是否存在更多图表？
            if (HasMoreCharts)
            {
                //遍历图表
                for (int i = 0; i < echarts.Count; i++)
                {
                    try
                    {
                        ChartsHeight += 340;
                        //默认云表位置
                        ConvertToAvatarImg(ref Img, 300, 34, ChartsHeight);
                        //尝试获取
                        string AnotherSystemInfoJson = await echarts[i].GetStringAsync();
                        JToken GetAnotherSystemInfo = JToken.Parse(AnotherSystemInfoJson);
                        if ((int)GetAnotherSystemInfo["code"] != 0)
                        {
                            continue;
                        }
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 16))
                            {
                                //+63
                                Origin = new PointF(420, ChartsHeight + 276),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                TextAlignment = TextAlignment.Center,
                            },
                            $" - {GetAnotherSystemInfo["data"][0]["Tag"]} - ",
                            Color.White));
                        //绘制CPU文字
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                            {
                                //+50
                                Origin = new PointF(180, ChartsHeight + 215),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                TextAlignment = TextAlignment.Center,
                                LineSpacing = 1.3f
                            },
                            $"{GetAnotherSystemInfo["data"][0]["CPU_ID"][0]["CPU_HART"]}核 {GetAnotherSystemInfo["data"][0]["CPU_ID"][0]["CPU_PROCRESSORS"]}线程{Environment.NewLine}" +
                            $"频率 {GetAnotherSystemInfo["data"][0]["CPU_ID"][0]["CPU_MHZ"]}MHz{Environment.NewLine}",
                            Color.White));
                        //绘制内存文字
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                            {
                                //+50
                                Origin = new PointF(420, ChartsHeight + 215),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                TextAlignment = TextAlignment.Center,
                                LineSpacing = 1.3f
                            },
                            $"已用 {GetAnotherSystemInfo["data"][0]["RAM_UsedSize"]}M{Environment.NewLine}" +
                            $"共计 {GetAnotherSystemInfo["data"][0]["RAM_TotalSize"]}M",
                            Color.White));
                        //绘制硬盘文字
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 22))
                            {
                                //+50
                                Origin = new PointF(660, ChartsHeight + 215),
                                HorizontalAlignment = HorizontalAlignment.Center,
                                TextAlignment = TextAlignment.Center,
                                LineSpacing = 1.3f
                            },
                            $"已用 {GetAnotherSystemInfo["data"][0]["DISK_UsedSize"]}GB{Environment.NewLine}" +
                            $"共计 {GetAnotherSystemInfo["data"][0]["DISK_TotalSize"]}GB",
                            Color.White));
                        //绘制状态图表
                        Image<Rgba32> StateImgAnother = Image.Load<Rgba32>(await LivingDataRequest.GetStateChartBytesAsync(GetAnotherSystemInfo));
                        Img.Mutate(
                            x => x.DrawImage(
                                StateImgAnother,
                                new Point(17, ChartsHeight - 35),
                                1
                        ));
                    }
                    catch
                    {
                        //绘制获取失败文字
                        Img.Mutate(x => x.DrawText(
                            new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                            {
                                Origin = new PointF(420, ChartsHeight + 128),
                                HorizontalAlignment = HorizontalAlignment.Center
                            },
                            $"状态获取失败 请检查服务器状态",
                            Color.White));
                    }
                }
            }
            ConvertToAvatarImg(ref Img, 100, 34, ChartsHeight + 335);
            //底部
            Img.Mutate(x => x.DrawText(new
                (new Font(CreatBiliTools.FontNameXiaoMi, 32))
            {
                Origin = new PointF(50, ChartsHeight + 342),
                LineSpacing = 1.3f,
            },
                $"系统{Environment.NewLine}接口数量",
                Color.White));
            //获取接口数量
            int totalCount = MenuListKey.KeyValueMenuList.Sum(pair => pair.Value.Count);
            Img.Mutate(x => x.DrawText(new
                (new Font(CreatBiliTools.FontNameXiaoMi, 32))
            {
                Origin = new PointF(780, ChartsHeight + 342),
                LineSpacing = 1.3f,
                HorizontalAlignment = HorizontalAlignment.Right,
                TextAlignment = TextAlignment.End,
            },
                $"{GetSystemInfo["data"][0]["OSDescription"]}{Environment.NewLine}{totalCount}",
                Color.White));
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 制作透明圆角矩形
        /// </summary>
        /// <param name="Img"></param>
        /// <param name="Height"></param>
        /// <param name="X"></param>
        /// <param name="Y"></param>
        public static void ConvertToAvatarImg(ref Image<Rgba32> Img, int Height, int X, int Y)
        {
            //建立绝对位置
            Rectangle rectangle = new(X, Y, 770, Height);
            //克隆一个背景图
            using Image<Rgba32> croppedImageClone = Img.Clone(ctx => ctx.Crop(rectangle));
            //从背景图中扣下来一块拷贝为一个新的图层
            Image<Rgba32> croppedImage = croppedImageClone.Clone();
            //这里是只有四个角的图像
            using Image<Rgba32> croppedImageBrond = new(rectangle.Width, rectangle.Height);
            //给这个图层导圆角
            CreatBiliTools.ImageRounded(ref croppedImage);
            //获取交集 透明部分用 croppedImageClone 的部分填充 不透明变透明
            for (int y = 0; y < croppedImageClone.Height; y++)
            {
                for (int x = 0; x < croppedImageClone.Width; x++)
                {
                    if (croppedImage[x, y].A == 0)
                    {
                        croppedImageBrond[x, y] = croppedImageClone[x, y];
                    }
                }
            }
            //这里是模糊半透 圆角用之前的图直接盖住
            using Image<Rgba32> image = new(rectangle.Width, rectangle.Height, new Rgba32(0, 0, 0, 70));
            var brush = new ImageBrush(image);
            Img.Mutate(x => x.Fill(brush, rectangle).GaussianBlur(3, rectangle));
            Img.Mutate(
                x => x.DrawImage(
                    croppedImageBrond,
                    new Point(rectangle.X, rectangle.Y),
                    1
            ));
        }
    }
}
