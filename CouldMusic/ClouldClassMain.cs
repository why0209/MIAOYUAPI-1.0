using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using SixLabors.ImageSharp.Processing;
using Flurl.Http;
using Newtonsoft.Json.Linq;
using WebApplicationAPI.Request;
using PuppeteerSharp;
using WebApplicationAPI.MeyuBasic;
using Color = SixLabors.ImageSharp.Color;
using Size = SixLabors.ImageSharp.Size;
using Image = SixLabors.ImageSharp.Image;
using Point = SixLabors.ImageSharp.Point;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.MySQLData;
using SqlSugar;
using PointF = SixLabors.ImageSharp.PointF;
using Font = SixLabors.Fonts.Font;

namespace WebApplicationAPI.CouldMusic
{
    /// <summary>
    /// 网易云
    /// </summary>
    public class ClouldClassMain
    {
        /// <summary>
        /// 临时二维码
        /// </summary>
        public static string img_base64 { get; set; }

        /// <summary>
        /// 获取歌曲下载
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetSongDownDataAsync(string sign)
        {
            //尝试获取短链
            string GetDesktopUrl = BiliOtherClass.GetParameterFromUrl(sign ,"id");
            //是短链
            if (!string.IsNullOrEmpty(GetDesktopUrl))
            {
                sign = GetDesktopUrl;
            }
            var GetData = await CouldTools.GetSongDownAsync(sign);
            if (GetData == null)
            {
                return CreatBiliTools.ReturnInfo("歌曲获取失败！", JObjectCode.Warn);
            }
            JToken GetSongDown = GetData.Item1;
            double SongId = GetData.Item2;
            //获取歌曲名称
            JToken GetSongName = await CouldTools.GetSongDataAsync(SongId.ToString());
            //歌曲名
            string SongName = (string)GetSongName["songs"][0]["name"];
            //歌手
            JToken ArtsData = GetSongName["songs"][0]["ar"];
            List<string> Arts = ArtsData.Select(x => x["name"].ToString()).ToList();
            string SArts = string.Join("&", Arts);
            //封面
            string Face = (string)GetSongName?["songs"]?[0]?["al"]?["picUrl"];
            //下载地址
            string Url = (string)GetSongDown["data"]["url"];
            //时长
            double Times = (double)GetSongDown["data"]["time"] / 1000.0;
            int roundedSeconds = (int)Math.Round(Times, MidpointRounding.AwayFromZero);
            int minutes = roundedSeconds / 60;
            int remainingSeconds = roundedSeconds % 60;
            string timeFormatted = minutes.ToString("00") + ":" + remainingSeconds.ToString("00");
            //返回图片
            Image<Rgba32> Img = new(1000, 500, Color.White);
            if (string.IsNullOrEmpty(Face))
            {
                Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
                Face = My.Picurl;
            }
            byte[] bytesImg = MeyuClass.LoadImageBytesFromUrl(Face);
            using (Image<Rgba32> ImgBg = Image.Load<Rgba32>(bytesImg))
            {
                if (ImgBg != null)
                {
                    //绘制背景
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
            using Image<Rgba32> ReImg = new(920, 420, Color.Black);
            using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
            //绘制圆角矩形
            Img.Mutate(
                x => x.DrawImage(
                    ReImgs,
                    new Point(40, 40),
                    0.4f
                    ));
            //绘制头像
            Img.Mutate(x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl(bytesImg, 200),
                    new Point(80, 110),
                    1
                )
            );
            //绘制文字
            Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                        SongName, CreatBiliTools.FontNameXiaoMi, 55, 630))
                {
                    Origin = new PointF(310, 125)
                },
                SongName,
                Color.White));
            //绘制歌手
            Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                        $"歌手 : {SArts}", CreatBiliTools.FontNameXiaoMi, 30, 630))
                {
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(315, 235),
                },
                $"歌手 : {SArts}",
                Color.White));
            //绘制其他
            Img.Mutate(x => x.DrawText(
                new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                {
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(315, 270),
                },
                $"时长 : {timeFormatted}",
                Color.White));
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    BiliOtherClass.GetQRCodeTrans(Url, 150),
                    new Point(800, 300),
                    1
                    ));
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img, 60, string.Empty, Color.White);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 获取歌词数据
        /// </summary>
        /// <param name="sign">内容</param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetSongLyrDataAsync(string sign)
        {
            var GetData = await CouldTools.GetSonglyricAsync(sign);
            if (GetData == null)
            {
                return CreatBiliTools.ReturnInfo("歌词获取失败！", JObjectCode.Warn);
            }
            JToken GetSongLyr = GetData.Item1;
            double SongId = GetData.Item2;
            //获取歌曲名称
            JToken GetSongName = await CouldTools.GetSongDataAsync(SongId.ToString());
            //歌曲名
            string SongName = (string)GetSongName["songs"][0]["name"];
            //歌手
            JToken ArtsData = GetSongName["songs"][0]["ar"];
            List<string> Arts = ArtsData.Select(x => x["name"].ToString()).ToList();
            string SArts = string.Join("&", Arts);
            //封面
            string Face = (string)GetSongName["songs"][0]["al"]["picUrl"];
            //总数量
            string LyrData = (string)GetSongLyr["lrc"]["lyric"];
            string[] LyrSplit = LyrData.Split('\n');
            //BILI基础工具
            BasicTools basicTools = new();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 80;
            int FCount = 120;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, LyrSplit.Count(), FCount);
            int pCount = 0;
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历成图
            for (int i = 0; i < LyrSplit.Count(); i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pAnchorsL += 900;
                    pAnchors = 350 - FCount;
                }
                //绘制文本
                string LyrText = LyrSplit[i];
                Img.Mutate(x => x.DrawText(
                    new(CreatBiliTools.ResizeToFit(
                        LyrText, CreatBiliTools.FontNameXiaoMi, 21, 750))
                    {
                        TextAlignment = TextAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Origin = new PointF(pAnchorsL, pAnchors)
                    },
                    LyrText,
                    Color.Black));
                //文字每次加
                pAnchors += 30;
            }
            //绘制头像/上方文字区域
            Img.Mutate(x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl((string)Face),
                    new Point(70, 30),
                    1
                )
            );
            //绘制歌曲/歌手
            Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                        $"歌曲 : {SongName}", CreatBiliTools.FontNameXiaoMi, 30, 650))
                {
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(235, 90),
                },
                $"歌曲 : {SongName}",
                Color.Black));
            Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                    $"歌手 : {SArts}", CreatBiliTools.FontNameXiaoMi, 30, 650))
                {
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(235, 125)
                },
                $"歌手 : {SArts}",
                Color.Black));
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            //CreatBiliTools.CreatTopRank(ref Img, $"{sign}の歌词");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 搜索内容
        /// </summary>
        /// <param name="sign">内容</param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> SearchSongsDataAsync(string sign)
        {
            JToken GetSongsData = await CouldTools.GetSearchDataAsync(sign);
            if (GetSongsData == null)
            {
                return CreatBiliTools.ReturnInfo("歌曲列表获取失败！", JObjectCode.Warn);
            }
            //总数量
            JToken SongsData = GetSongsData["result"]["songs"];
            //BILI基础工具
            BasicTools basicTools = new();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pAnchors = 350;
            int pAnchorsL = 80;
            int FCount = 220;
            CreatBiliTools.CreatImgBasic(ref pWidth, ref pHight, ref pAnchors, ref pAnchorsL, SongsData.Count(), FCount);
            int pCount = 0;
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历成图
            for (int i = 0; i < SongsData.Count(); i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 200;
                //绘制文字
                if (groupIndex == 0 && pCount != 1)
                {
                    pAnchorsL += 900;
                    pAnchors = 350 - FCount;
                }
                //绘制文本
                JToken SongData = SongsData[i];
                //多歌手
                List<string> Arts = SongData["artists"].Select(x => x["name"].ToString()).ToList();
                string SongText = $"{SongData["name"]}({SongData["id"]}) - {string.Join("&", Arts)}";
                Img.Mutate(x => x.DrawText(
                    new(CreatBiliTools.ResizeToFit(
                        SongText, CreatBiliTools.FontNameXiaoMi, 21, 750))
                    {
                        TextAlignment = TextAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Origin = new PointF(pAnchorsL, pAnchors)
                    },
                    SongText,
                    Color.Black));
                //文字每次加
                pAnchors += 30;
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, $"{sign}の搜索结果");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 获取用户数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetUserDataAsync(string sign)
        {
            //获取UID
            string Uid = await CouldTools.GetTrueCouldUIDAsync(sign);
            if (string.IsNullOrEmpty(Uid))
            {
                return CreatBiliTools.ReturnInfo("UID不存在！", JObjectCode.Warn);
            }
            //获取用户数据
            JToken UserData = await CouldTools.GetUserDataAsync(Uid);
            if (UserData == null)
            {
                return CreatBiliTools.ReturnInfo("用户数据获取失败", JObjectCode.Warn);
            }

            //StreamReader streamReader = new("detail.json");
            //string jsonStr = streamReader.ReadToEnd();
            //streamReader.Close();
            //streamReader.Dispose();

            //JToken UserData = JToken.Parse(jsonStr);
            //返回图片
            Image<Rgba32> Img = new(1000, 500, Color.White);
            //绘制背景
            string BgUrl = (string)UserData?["profile"]?["backgroundUrl"];
            if (string.IsNullOrEmpty(BgUrl))
            {
                Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
                BgUrl = My.Picurl;
            }
            using (Image<Rgba32> ImgBg = MeyuClass.LoadImageFromUrl(BgUrl))
            {
                if (ImgBg != null)
                {
                    //绘制背景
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
            using Image<Rgba32> ReImg = new(920, 420, Color.Black);
            using Image<Rgba32> ReImgs = ReImg.Clone(x => x.ConvertToAvatar(new Size(ReImg.Width, ReImg.Height), 25));
            //绘制圆角矩形
            Img.Mutate(
                x => x.DrawImage(
                    ReImgs,
                    new Point(40, 40),
                    0.4f
                    ));
            //绘制头像
            Img.Mutate(x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl((string)UserData["profile"]["avatarUrl"], 200),
                    new Point(80, 110),
                    1
                )
            );
            string NickName = (string)UserData["profile"]["nickname"];
            //绘制文字
            Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                        NickName, CreatBiliTools.FontNameXiaoMi, 55, 630))
                {
                    Origin = new PointF(310, 65)
                },
                NickName,
                Color.White));
            BasicTools basicTools = new();
            //创建时间
            long creatTime = (long)UserData["profile"]["createTime"];
            //VIP等级
            string vipLevel = (string)UserData["profile"]?["vipType"];
            //绘制文字
            Img.Mutate(x => x.DrawText(
                new(new Font(CreatBiliTools.FontNameXiaoMi, 30))
                {
                    Origin = new PointF(315, 125),
                    LineSpacing = 1.3f
                },
                $"UID : {UserData["profile"]["userId"]}{Environment.NewLine}" +
                $"等级 : LV. {UserData["level"]}{Environment.NewLine}" +
                $"已听曲目 : {basicTools.SplitNumber((long)UserData["listenSongs"])}首{Environment.NewLine}" +
                $"关注 : {basicTools.SplitNumber((double)UserData["profile"]["follows"])}人 | 粉丝 : {basicTools.SplitNumber((double)UserData["profile"]["followeds"])}人{Environment.NewLine}" +
                $"村龄 : {basicTools.SplitNumber((double)UserData["createDays"])}天{Environment.NewLine}" +
                $"歌单 : {basicTools.SplitNumber((double)UserData["profile"]["playlistCount"])}张{Environment.NewLine}" +
                $"{(creatTime != -1 ? $"注册时间 : {ConvertFrom13BitTimestamp(creatTime)}" : "")}",
                Color.White));
            //是否有一言
            string OneText = (string)UserData["profile"]?["signature"];
            if (!string.IsNullOrEmpty(OneText))
            {
                Img.Mutate(x => x.DrawText(
                new(CreatBiliTools.ResizeToFit(
                        $"- {OneText} -", CreatBiliTools.FontNameXiaoMi, 18, 920))
                {
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Origin = new PointF(Img.Width / 2, Img.Height - 80)
                },
                $"- {OneText} -",
                Color.White));
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img, 60, string.Empty, Color.White);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 二维码登录
        /// </summary>
        public static async Task<Image<Rgba32>> Login(string apikey = "")
        {
            if (!Config.IsValidApiKey(apikey))
            {
                return CreatBiliTools.ReturnInfo("APIKey不正确！", JObjectCode.Error);
            }
            string NewCookies = string.Empty;
            if (string.IsNullOrEmpty(img_base64))
            {
#pragma warning disable CS4014 // 由于此调用不会等待，因此在调用完成前将继续执行当前方法
                Task.Run(async () =>
                {
                    try
                    {
                        //尝试获取Key秘钥
                        string CloudLoginKey = (string)JToken.Parse(await $"{BasicUrl.GetClouldMusicQRKey}?timestamp={Get13BitTimestamp()}".GetStringAsync())["data"]["unikey"];
                        //获取QR
                        img_base64 = (string)JToken.Parse(await $"{BasicUrl.GetClouldMusicQR}?key={CloudLoginKey}&qrimg=true&timestamp={Get13BitTimestamp()}".GetStringAsync())["data"]["qrimg"];
                        //判断QR状态
                        JToken QRState = null;
                        //跳出循环标识
                        bool pJump = true;
                        while (pJump)
                        {
                            IFlurlResponse flurlResponse = await $"{BasicUrl.CheckClouldMusicQR}?key={CloudLoginKey}&timestamp={Get13BitTimestamp()}".GetAsync();
                            QRState = JToken.Parse(await flurlResponse.GetStringAsync());
                            switch ((int)QRState["code"])
                            {
                                case 800:
                                    img_base64 = string.Empty;
                                    pJump = false;
                                    LogHelper.Info("COULDMUSIC - 二维码状态失效！请重新获取");
                                    break;
                                case 803:
                                    LogHelper.Info("COULDMUSIC - 正在写入Cookies");
                                    //获取Cookies
                                    var cookies = flurlResponse.Cookies;
                                    Config.CouldParams = cookies.Select(cookie =>
                                        new CookieParam
                                        {
                                            Name = cookie.Name,
                                            Value = cookie.Value,
                                            Domain = cookie.Domain,
                                            Path = cookie.Path,
                                            Expires = cookie.Expires.Value.ToUnixTimeSeconds(),
                                            Secure = cookie.Secure,
                                            HttpOnly = cookie.HttpOnly
                                        }
                                    ).ToArray();
                                    //写入
                                    JToken CookieJson = JToken.FromObject(Config.CouldParams);
                                    File.WriteAllText(CreatJson.Could_Cookies, CookieJson.ToString());
                                    LogHelper.Info("COULDMUSIC - 正在写入Headers");
                                    //获取Headers
                                    foreach (var (Name, Value) in flurlResponse.Headers)
                                    {
                                        BasicUrl.CouldHeaders.TryAdd(Name, Value);
                                    }
                                    //写入
                                    JToken HeaderJson = JToken.FromObject(BasicUrl.CouldHeaders);
                                    File.WriteAllText(CreatJson.Could_Headers, HeaderJson.ToString());
                                    img_base64 = string.Empty;
                                    pJump = false;
                                    break;
                            }
                            Thread.Sleep(1000);
                        }
                        LogHelper.Info("COULDMUSIC - 写入成功！");
                    }
                    catch (Exception px)
                    {
                        LogHelper.Info(px.Message);
                        throw;
                    }
                });
#pragma warning restore CS4014 // 由于此调用不会等待，因此在调用完成前将继续执行当前方法
            }
            //返回图片
            Image<Rgba32> Img = new(180, 180, Color.White);
            //判断是否为空
            while (string.IsNullOrEmpty(img_base64))
            {
                Thread.Sleep(3);
            }
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    Image.Load(Convert.FromBase64String(img_base64.Split(',')[1])),
                    new Point(0, 0),
                    1
                    ));
            return Img;
        }

        /// <summary>
        /// 获取13位时间戳
        /// </summary>
        /// <returns></returns>
        static long Get13BitTimestamp()
        {
            DateTimeOffset currentTime = DateTimeOffset.Now;
            long unixTimestampMilliseconds = currentTime.ToUnixTimeMilliseconds();
            return unixTimestampMilliseconds;
        }

        /// <summary>
        /// 13位时间戳转时间
        /// </summary>
        /// <param name="timestamp"></param>
        /// <returns></returns>
        static string ConvertFrom13BitTimestamp(long timestamp)
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");
        }

        /// <summary>
        /// 获取13位时间戳年份
        /// </summary>
        /// <param name="timestamp"></param>
        /// <returns></returns>
        public static int YearsSinceTimestamp(long timestamp)
        {
            DateTime dateTime = DateTimeOffset.FromUnixTimeMilliseconds(timestamp).LocalDateTime;
            TimeSpan timeDifference = DateTime.Now - dateTime;
            int years = (int)(timeDifference.TotalDays / 365.25);
            return years;
        }
    }
}
