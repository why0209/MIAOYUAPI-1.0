using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using Newtonsoft.Json.Linq;
using WebApplicationAPI.Request;
using WebApplicationAPI.CreatPictures;
using SixLabors.ImageSharp.Processing;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using PuppeteerSharp;
using System.Security.Cryptography;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// BILI OTHER PIC
    /// </summary>
    public class BiliOtherClassPic
    {
        /// <summary>
        /// 视频分享
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliShareVideo(string data) 
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //是否为短链
            if (BiliOtherClass.IsShortBiliUrl(data))
            {
                //提取短链
                data = BiliOtherClass.GetBILIShortUrlValue(data);
                //短链解析失败
                if (string.IsNullOrEmpty(data))
                {
                    return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
                }
                //获取真实地址
                data = await HttpsRequest.BiliRequestGetHeadAsync(data);
            }
            //获取BV/AV号
            string AvOrBv, Qsg;
            (AvOrBv, Qsg) = BiliOtherClass.GetRequestAnalysis(data);
            //判空
            if (string.IsNullOrEmpty(Qsg) && string.IsNullOrEmpty(AvOrBv))
            {
                return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
            }
            //解析内容
            JToken jTokenList = await BiliTools.GetanAlysisAvOrBvAsync(AvOrBv, Qsg);
            if (jTokenList == null)
            {
                return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
            }
            //获取AID
            string aid = (string)jTokenList["aid"];
            //获取分享地址
            string ShareImage = await BiliTools.GetShareVideoPicAsync(aid);
            if (string.IsNullOrEmpty(ShareImage))
            {
                return CreatBiliTools.ReturnInfo("获取图片失败！", JObjectCode.Error);
            }
            //绘图
            using HttpClient Client = new();
            byte[] ImgData = Client.GetByteArrayAsync(ShareImage).Result;
            Image<Rgba32> Img = Image.Load<Rgba32>(ImgData);
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 视频解析
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliAnalysisVideo(string data)
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //是否为短链
            if (BiliOtherClass.IsShortBiliUrl(data))
            {
                //提取短链
                data = BiliOtherClass.GetBILIShortUrlValue(data);
                //短链解析失败
                if (string.IsNullOrEmpty(data))
                {
                    return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
                }
                //获取真实地址
                data = await HttpsRequest.BiliRequestGetHeadAsync(data);
            }
            //获取BV/AV号
            string AvOrBv, Qsg;
            (AvOrBv, Qsg) = BiliOtherClass.GetRequestAnalysis(data);
            //判空
            if (string.IsNullOrEmpty(Qsg) && string.IsNullOrEmpty(AvOrBv))
            {
                return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
            }
            //解析内容
            JToken jTokenList = await BiliTools.GetanAlysisAvOrBvAsync(AvOrBv, Qsg);
            if (jTokenList == null)
            {
                return CreatBiliTools.ReturnInfo("解析失败！", JObjectCode.Error);
            }
            int ImageHeight = 1600;
            //AI总结
            JToken GetAIReport = await BiliTools.GetSpaceVideoAI(
                (string)jTokenList["bvid"],
                (string)jTokenList["pages"][0]["cid"],
                (string)jTokenList["owner"]["mid"]);
            //视频直连
            string VideoUrl = await BiliTools.GetSpaceVideoUrl((string)jTokenList["aid"], (string)jTokenList["pages"][0]["cid"]);
            Image<Rgba32> Img = null;
            //是否有AI总结
            if ((int)GetAIReport["code"] == 0)
            {
                //记录文字高度
                int ptextWidth = ImageHeight - 20;
                //预计增加的高度
                //主标题
                string Summary = (string)GetAIReport["model_result"]["summary"];
                //是否有主标题？
                if (!string.IsNullOrEmpty(Summary))
                {
                    CreatBiliTools.WarpLineImg(
                        ref Img,
                        ref ptextWidth,
                        ref ImageHeight,
                        Summary,
                        BiliFonts.FontNscs48);
                }
                //小标题
                JToken outline = GetAIReport["model_result"]["outline"];
                //遍历小标题
                for (int i = 0; i < outline.Count(); i++)
                {
                    //小标题部分
                    CreatBiliTools.WarpLineImg(
                        ref Img,
                        ref ptextWidth,
                        ref ImageHeight,
                        $"· {outline[i]["title"]}",
                        BiliFonts.FontNscs40);
                    //细描述部分 part_outline
                    JToken part_outline = outline[i]["part_outline"];
                    for (int j = 0; j < part_outline.Count(); j++)
                    {
                        //取详情
                        CreatBiliTools.WarpLineImg(
                            ref Img,
                            ref ptextWidth,
                            ref ImageHeight,
                            $"{CreatBiliTools.ConvertSecondsToTimeFormat((int)part_outline[j]["timestamp"])} {part_outline[j]["content"]}",
                            BiliFonts.FontNscs30);
                    }
                }
                //AI水印
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic160)
                        {
                            Origin = new PointF(20, 1420),
                        },
                        "AI SUMMARY x BILIBILI",
                        Color.FromRgba(255, 182, 193, 100)));
            }
            else
            {
                //成功
                Img = new(1920, 1435, Color.White);
            }
            //是否分P？
            string pPkts = string.Empty;
            if ((int)jTokenList["videos"] > 1)
            {
                pPkts = $" - 共 {jTokenList["videos"]} P";
            }
            //绘制封面
            Img.Mutate(
                x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl((string)jTokenList["owner"]["face"], 230, 230),
                    new SixLabors.ImageSharp.Point(0, 0),
                    1
                    ));
            //绘制头像
            Img.Mutate(
                x => x.DrawImage(
                    CreatBiliTools.LoadFaceImageFromUrl((string)jTokenList["pic"], 1920, 1170),
                    new SixLabors.ImageSharp.Point(0, 230),
                    1
                    ));
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    BiliOtherClass.GetQRCode(string.IsNullOrEmpty(VideoUrl) ? $"https://www.bilibili.com/{jTokenList["bvid"]}" : VideoUrl, 150),
                    new SixLabors.ImageSharp.Point(1770, 80),
                    1
                    ));
            //三行标题
            Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontNscs48)
                    {
                        Origin = new PointF(240, 15),
                        LineSpacing = 1.4f,
                    },
                    $"{jTokenList["title"]}{Environment.NewLine}" +
                    $"{jTokenList["owner"]["name"]}(UID：{jTokenList["owner"]["mid"]}){Environment.NewLine}" +
                    $"{basicTools.SplitNumber((double)jTokenList["stat"]["view"])} 观看 | 发布时间 - {basicTools.ToDateTime((long)jTokenList["pubdate"])}",
                    Color.Black
                    ));
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            return Img;
        }

        /// <summary>
        /// 每日番剧
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> BiliAnimeUpdates()
        {
            //BILI基础工具
            BasicTools basicTools = new();
            //获取番剧列表
            JToken jToken = await BiliTools.GetAnimeUpdatesAsync();
            //列表状态
            if (jToken == null || !jToken.Any())
            {
                return CreatBiliTools.ReturnInfo("今日无更新番剧！", JObjectCode.Error);
            }
            int Pages = jToken.Count();
            //定义初始宽度高度
            int pWidth = 900;
            int pHight = 350;
            int pVideo = 350;
            int pVideoL = 40;
            int FCount = 220;
            int pCount = 0;
            CreatBiliTools.CreatImgBasicPic(ref pWidth, ref pHight, ref pVideo, ref pVideoL, Pages, FCount);
            //成功
            Image<Rgba32> Img = new(pWidth, pHight, Color.White);
            //遍历
            for (int i = 1; i <= Pages; i++)
            {
                pCount++;
                int groupIndex = (pCount - 1) % 20;
                //换列
                if (groupIndex == 0 && pCount != 1)
                {
                    pVideoL += 900;
                    pVideo = 350 - FCount;
                }
                JToken jTokenList = jToken[i - 1];
                //绘制封面
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)jTokenList["ep_cover"], 360, 200),
                        new SixLabors.ImageSharp.Point(pVideoL, pVideo),
                        1
                        ));
                //绘制头像
                Img.Mutate(
                    x => x.DrawImage(
                        CreatBiliTools.LoadFaceImageFromUrl((string)jTokenList["cover"], 60),
                        new SixLabors.ImageSharp.Point(pVideoL + 380, pVideo + 140),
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
                        (string)jTokenList["title"],
                        Color.Black));
                //杂项
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontEmjoy20)
                        {
                            Origin = new PointF(pVideoL + 450, pVideo + 155),
                            LineSpacing = 1.2f,
                        },
                        $"更新时间 - {jTokenList["pub_time"]}{Environment.NewLine}" +
                        $"{jTokenList["pub_index"]}",
                        Color.Black
                        ));
                //计数
                pVideo += 260;
            }
            //绘制底部时间
            CreatBiliTools.CreatButtomTime(ref Img);
            //绘制顶部标题
            CreatBiliTools.CreatTopRank(ref Img, "每日番剧");
            //图片圆角
            CreatBiliTools.ImageRounded(ref Img);
            return Img;
        }

        /// <summary>
        /// 扫码登录
        /// </summary>
        /// <returns></returns>
        public static Image<Rgba32> BiliQRCode(string pKey = "")
        {
            if (!Config.IsValidApiKey(pKey))
            {
                return CreatBiliTools.ReturnInfo("APIKey不正确！", JObjectCode.Error);
            }
            string NewCookies = string.Empty;
            if (string.IsNullOrEmpty(BiliOtherClass.img_base64))
            {
                Task pTk = new(async () =>
                {
                    try
                    {
                        using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
                        using var page = await browser.NewPageAsync();
                        //设置Headers
                        await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                        var response = await page.GoToAsync("https://passport.bilibili.com/login");
                        LogHelper.Info("正在获取二维码...");
                        //XPath找到图片
                        var imageSrc = await page.EvaluateFunctionAsync<string>(
                            @"(xpath) => {
        const element = document.evaluate(xpath, document, null, XPathResult.FIRST_ORDERED_NODE_TYPE, null).singleNodeValue;
        return element ? element.getAttribute('src') : null;
    }",
                            "//img[@alt='Scan me!']");
                        BiliOtherClass.img_base64 = imageSrc;
                        LogHelper.Info("请使用BILI移动端扫描二维码");
                        await page.WaitForNavigationAsync(new NavigationOptions
                        {
                            Timeout = 180000,
                            WaitUntil = [WaitUntilNavigation.Networkidle0]
                        });
                        if (response.Ok)
                        {
                            LogHelper.Info("正在写入Cookies");
                            var cookies = await page.GetCookiesAsync();
                            //单独写入.JSON文件
                            JToken CookieJson = JToken.FromObject(cookies);
                            File.WriteAllText(CreatJson.Bili_Cookies, CookieJson.ToString());
                            //写入到Cookie集合
                            Config.BiliParams = cookies;
                            LogHelper.Info("写入Cookies成功！");
                        }
                        else
                        {
                            LogHelper.Info($"请求失败！{response.Status}");
                        }
                        await BiliOtherClass.DisabledChromeAsync(page, browser);
                    }
                    catch (Exception pX)
                    {
                        LogHelper.Info(pX.Message);
                    }
                    BiliOtherClass.img_base64 = string.Empty;
                });
                pTk.Start();
            }

            //判断是否为空
            while (string.IsNullOrEmpty(BiliOtherClass.img_base64))
            {
                Thread.Sleep(3);
            }

            // 加载原始二维码
            Image<Rgba32> originalQR = Image.Load<Rgba32>(
                Convert.FromBase64String(BiliOtherClass.img_base64.Split(',')[1]));

            // 定义最终图片尺寸（建议350x350或更大）
            int finalSize = 400;  // 可以根据需要调整，推荐300-500之间
            int padding = 30;      // 白边宽度
            int qrSize = finalSize - (padding * 2);  // 二维码实际大小

            // 创建带白边的大图
            Image<Rgba32> Img = new(finalSize, finalSize, Color.White);

            // 缩放原始二维码到指定大小（使用最近邻插值保持二维码清晰）
            originalQR.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(qrSize, qrSize),
                Mode = ResizeMode.Stretch,
                Sampler = KnownResamplers.NearestNeighbor  // 关键：保持二维码边缘清晰
            }));

            // 将缩放后的二维码绘制到中心位置
            Img.Mutate(x => x.DrawImage(
                originalQR,
                new SixLabors.ImageSharp.Point(padding, padding),
                1
            ));

            // 释放原始二维码
            originalQR.Dispose();

            return Img;

            //await CreatJson.SetCookiesDicAsync();

            //string pQr = BiliOtherClass.qrcode_key;
            //string pQrData = string.Empty;
            //if (string.IsNullOrEmpty(pQr))
            //{
            //    JToken pTn = JToken.Parse(await BasicUrl.QRCodeLogin
            //        .WithHeaders(BasicUrl.BiliHeaders)
            //        .GetStringAsync());
            //    //存储Qrcode_Key
            //    BiliOtherClass.qrcode_key = (string)pTn["data"]["qrcode_key"];
            //    //设置二维码内容
            //    pQrData = (string)pTn["data"]["url"];
            //    //扫描二维码
            //    LogHelper.Info("请使用BILI移动端扫描二维码");
            //    //开线程去处理
            //    Task task = new(async () =>
            //    {
            //        //180秒后就失效
            //        int pSn = 1;
            //        while (pSn < 180)
            //        {
            //            var url = await BasicUrl.QRCodePoll
            //            .SetQueryParams(new Dictionary<string, object>()
            //            {
            //                {"qrcode_key", BiliOtherClass.qrcode_key},
            //            })
            //            .WithHeaders(BasicUrl.BiliHeaders)
            //            .GetAsync();
            //            //二维码状态
            //            JToken pTnk = JToken.Parse(await url.GetStringAsync());
            //            int QRCode = (int)pTnk["data"]["code"];
            //            if (QRCode == 0)
            //            {
            //                LogHelper.Info($"当前状态 - 已确认");
            //                //await CreatJson.SetCookiesDicAsync(url.Cookies);
            //                break;
            //            }
            //            //二维码失效
            //            else if (QRCode == 86038)
            //            {
            //                LogHelper.Info($"当前状态 - 二维码已失效");
            //                break;
            //            }
            //            pSn++;
            //            Thread.Sleep(1000);
            //        }
            //        BiliOtherClass.qrcode_key = string.Empty;
            //    });
            //    task.Start();
            //}
            //else
            //{
            //    pQrData = $"https://passport.bilibili.com/h5-app/passport/login/scan?navhide=1\u0026qrcode_key={pQr}\u0026from=";
            //}
            ////成功
            //Image<Rgba32> Img = new(150, 150, Color.White);
            ////绘制二维码
            //Img.Mutate(
            //    x => x.DrawImage(
            //        Image.Load(Convert.FromBase64String(imageSrc.Split(',')[1])),
            //        new SixLabors.ImageSharp.Point(0, 0),
            //        1
            //        ));
            //return Img;
        }
    }
}
