using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using SixLabors.ImageSharp.Processing;
using System.Text;
using WebApplicationAPI.Request;
using PuppeteerSharp.Media;

namespace WebApplicationAPI
{
    /// <summary>
    /// QQ PIC
    /// </summary>
    public class QQClassPic
    {
        /// <summary>
        /// QQ VIP扫码登录
        /// </summary>
        /// <param name="pKey"></param>
        /// <returns></returns>
        public static Image<Rgba32> QQVipRCode(string pKey = "") 
        {
            if (!Config.IsValidApiKey(pKey))
            {
                return CreatBiliTools.ReturnInfo("APIKey不正确！", JObjectCode.Error);
            }
            string NewCookies = string.Empty;
            if (QQClass.img_base64_Vip == null)
            {
                Task pTk = new(async () =>
                {
                    try
                    {
                        using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
                        using var page = await browser.NewPageAsync();
                        //设置Headers
                        await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                        var response = await page.GoToAsync(QQClass.QQVipUrl);
                        LogHelper.Info("正在获取二维码...");
                        string loginButtonSelector = ".ui-navbar-status-login";
                        await page.ClickAsync(loginButtonSelector);
                        var elementSelector = "body > div:nth-child(1)";
                        var elementHandle = await page.WaitForSelectorAsync(elementSelector,
                            new WaitForSelectorOptions
                            {
                                Timeout = 10000
                            });
                        // 获取元素的位置和大小
                        var boundingBox = await elementHandle.BoundingBoxAsync();
                        // 截取指定元素的区域
                        var screenshotOptions = new ScreenshotOptions
                        {
                            Clip = new Clip
                            {
                                X = boundingBox.X,
                                Y = boundingBox.Y,
                                Width = boundingBox.Width,
                                Height = boundingBox.Height
                            }
                        };
                        //截图
                        QQClass.img_base64_Vip = await page.ScreenshotDataAsync(screenshotOptions);
                        LogHelper.Info("请使用QQ移动端扫描二维码");
                        await page.WaitForNavigationAsync(new NavigationOptions
                        {
                            Timeout = 180000,
                        });
                        if (response.Ok)
                        {
                            LogHelper.Info("正在写入Cookies");
                            var cookies = await page.GetCookiesAsync();
                            //单独写入.JSON文件
                            JToken CookieJson = JToken.FromObject(cookies);
                            File.WriteAllText(CreatJson.QQ_Vip_Cookies, CookieJson.ToString());
                            //写入到Cookie集合
                            Config.QQVipCookieParams = cookies;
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
                    // 清空字节数组
                    QQClass.img_base64_Vip = null;
                });
                pTk.Start();
            }
            //返回图片
            Image<Rgba32> Img = new(1000, 600, Color.White);
            //判断是否为空
            while (QQClass.img_base64_Vip == null)
            {
                Thread.Sleep(3);
            }
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    Image.Load(QQClass.img_base64_Vip),
                    new SixLabors.ImageSharp.Point(0, 0),
                    1
                    ));
            return Img;
        }

        /// <summary>
        /// QQ空间扫码登录
        /// </summary>
        /// <returns></returns>
        public static Image<Rgba32> QQZoneRCode(string pKey = "") 
        {
            if (!Config.IsValidApiKey(pKey))
            {
                return CreatBiliTools.ReturnInfo("APIKey不正确！", JObjectCode.Error);
            }
            string NewCookies = string.Empty;
            if (QQClass.img_base64_Zone == null)
            {
                Task pTk = new(async () =>
                {
                    try
                    {
                        using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
                        using var page = await browser.NewPageAsync();
                        //设置Headers
                        await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                        var response = await page.GoToAsync(QQClass.QQZoneUrl);
                        LogHelper.Info("正在获取二维码...");
                        // 使用 CSS 选择器等待指定元素加载完成
                        var elementSelector = "body > div:nth-child(1)"; // 替换成你的完整元素选择器
                        var elementHandle = await page.WaitForSelectorAsync(elementSelector, 
                            new WaitForSelectorOptions { 
                                Timeout = 10000 
                            });
                        // 获取元素的位置和大小
                        var boundingBox = await elementHandle.BoundingBoxAsync();
                        // 截取指定元素的区域
                        var screenshotOptions = new ScreenshotOptions
                        {
                            Clip = new Clip
                            {
                                X = boundingBox.X,
                                Y = boundingBox.Y,
                                Width = boundingBox.Width,
                                Height = boundingBox.Height
                            }
                        };
                        //截图
                        QQClass.img_base64_Zone = await page.ScreenshotDataAsync(screenshotOptions);
                        LogHelper.Info("请使用QQ移动端扫描二维码");
                        await page.WaitForNavigationAsync(new NavigationOptions
                        {
                            Timeout = 180000,
                        });
                        if (response.Ok)
                        {
                            LogHelper.Info("正在写入Cookies");
                            var cookies = await page.GetCookiesAsync();
                            //单独写入.JSON文件
                            JToken CookieJson = JToken.FromObject(cookies);
                            File.WriteAllText(CreatJson.QQ_Zone_Cookies, CookieJson.ToString());
                            //写入到Cookie集合
                            Config.QQZoneCookieParams = cookies;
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
                    // 清空字节数组
                    QQClass.img_base64_Zone = null;
                });
                pTk.Start();
            }
            //返回图片
            Image<Rgba32> Img = new(800, 600, Color.White);
            //判断是否为空
            while (QQClass.img_base64_Zone == null)
            {
                Thread.Sleep(3);
            }
            //绘制二维码
            Img.Mutate(
                x => x.DrawImage(
                    Image.Load(QQClass.img_base64_Zone),
                    new SixLabors.ImageSharp.Point(0, 0),
                    1
                    ));
            return Img;
        }
    }
}
