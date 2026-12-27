using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.Request;
using SixLabors.ImageSharp.Processing;

namespace WebApplicationAPI.Douyin
{
    /// <summary>
    /// 抖音登录
    /// </summary>
    public class DouyinLoginClass
    {
        /// <summary>
        /// 临时二维码
        /// </summary>
        public static string img_base64 { get; set; }

        /// <summary>
        /// 扫码登录
        /// </summary>
        /// <returns></returns>
        public static Image<Rgba32> DouyinQRCode(string pKey = "")
        {
            if (!Config.IsValidApiKey(pKey))
            {
                return CreatBiliTools.ReturnInfo("APIKey不正确！", JObjectCode.Error);
            }
            string NewCookies = string.Empty;
            if (string.IsNullOrEmpty(img_base64))
            {
                Task pTk = new(async () =>
                {
                    try
                    {
                        using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
                        using var page = await browser.NewPageAsync();
                        //设置Headers
                        await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                        var response = await page.GoToAsync(BasicUrl.DouyinRest, 500000);
                        LogHelper.Info("DOUYIN - 正在获取二维码...");
                        var overlayTask = page.WaitForXPathAsync("/html/body/div[4]");
                        var timeoutTask = Task.Delay(5000);
                        var finishedTask = await Task.WhenAny(overlayTask, timeoutTask);
                        if (finishedTask == overlayTask)
                        {
                            var overlay = await overlayTask;
                            await overlay.EvaluateFunctionAsync("element => element.remove()");
                        }
                        //XPath找到图片
                        var imageSrc = await page.EvaluateFunctionAsync<string>(
                            @"(xpath) => {
                const element = document.evaluate(xpath, document, null, XPathResult.FIRST_ORDERED_NODE_TYPE, null).singleNodeValue;
                return element ? element.src : null;
            }",
                            "//*[@id=\"web-login-container\"]/article/article/article/div[2]/div/div[1]/img");
                        img_base64 = imageSrc;
                        LogHelper.Info("DOUYIN - 请使用抖音移动端扫描二维码");
                        await page.WaitForNavigationAsync(new NavigationOptions
                        {
                            Timeout = 180000,
                            WaitUntil = [WaitUntilNavigation.Load]
                        });
                        if (response.Ok)
                        {
                            LogHelper.Info("DOUYIN - 正在写入Cookies");
                            var cookies = await page.GetCookiesAsync();
                            //单独写入.JSON文件
                            JToken CookieJson = JToken.FromObject(cookies);
                            File.WriteAllText(CreatJson.Douyin_Cookies, CookieJson.ToString());
                            //写入到Cookie集合
                            Config.DouyinParams = cookies;
                            LogHelper.Info("DOUYIN - 写入Cookies成功！");
                        }
                        else
                        {
                            LogHelper.Info($"DOUYIN - 请求失败！{response.Status}");
                        }
                        await BiliOtherClass.DisabledChromeAsync(page, browser);
                    }
                    catch (Exception pX)
                    {
                        LogHelper.Info(pX.Message);
                    }
                    img_base64 = string.Empty;
                });
                pTk.Start();
            }
            //返回图片
            Image<Rgba32> Img = new(500, 500, Color.White);
            //判断是否为空
            while (string.IsNullOrEmpty(img_base64))
            {
                Thread.Sleep(3);
            }
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    Image.Load(Convert.FromBase64String(img_base64.Split(',')[1])),
                    new SixLabors.ImageSharp.Point(0, 0),
                    1
                    ));
            return Img;
        }
    }
}
