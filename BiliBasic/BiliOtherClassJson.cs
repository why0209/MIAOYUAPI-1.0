using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Text;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.Request;
using static WebApplicationAPI.BiliBasic.BiliEnum;

namespace WebApplicationAPI
{
    /// <summary>
    /// BILI OTHER JSON
    /// </summary>
    public class BiliOtherClassJson
    {
        /// <summary>
        /// 解析视频
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<string> BiliAnalysisVideo(string data)
        {
            //构建JSON数组
            JArray jsonArrayList = [];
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
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, "解析失败！");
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
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "解析失败！");
            }
            //解析内容
            JToken jTokenList = await BiliTools.GetanAlysisAvOrBvAsync(AvOrBv, Qsg);
            if (jTokenList == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "解析失败！");
            }
            //成功
            jsonArrayList.Add(jTokenList);
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 每日番剧
        /// </summary>
        /// <returns></returns>
        public static async Task<string> BiliAnimeUpdates()
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //获取番剧列表
            JToken jToken = await BiliTools.GetAnimeUpdatesAsync();
            //列表状态
            if (jToken == null || !jToken.Any())
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "今日无更新番剧！");
            }
            jsonArrayList.Add(jToken);
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 获取携带WRID页面内容
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static async Task<string> BiliGetWridUrlData(string url)
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //获取番剧列表
            JToken jToken = await BiliTools.GetWridDataAsync(url);
            //列表状态
            if (jToken == null || !jToken.Any())
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "解析WRID发生错误！");
            }
            jsonArrayList.Add(jToken);
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success);
        }

        /// <summary>
        /// 刷新Cookies
        /// </summary>
        /// <param name="apikey"></param>
        /// <returns></returns>
        public static async Task<string> BiliRefeshCookiesAsync(string apikey = "") 
        {
            //BILI基础工具
            BasicTools basicTools = new();
            if (!Config.IsValidApiKey(apikey))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "APIKey不正确！");
            }
            if (Config.BiliParams == null || Config.BiliParams.Length == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies集合为空！请先扫码登录");
            }
            using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
            using var page = await browser.NewPageAsync();
            try
            {
                //设置Headers
                await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                //设置Cookies
                await page.SetCookieAsync(Config.BiliParams);
                var response = await page.GoToAsync("https://www.bilibili.com/");
                //获取Cookies
                if (response.Ok)
                {
                    var cookies = await page.GetCookiesAsync();
                    //单独写入.JSON文件
                    JToken CookieJson = JToken.FromObject(cookies);
                    File.WriteAllText(CreatJson.Bili_Cookies, CookieJson.ToString());
                    Config.BiliParams = cookies;
                    await BiliOtherClass.DisabledChromeAsync(page, browser);
                    return basicTools.SetTrueJArray(null, JObjectCode.Success, "刷新成功！");
                }
                else 
                {
                    await BiliOtherClass.DisabledChromeAsync(page, browser);
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, "刷新失败！");
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                await BiliOtherClass.DisabledChromeAsync(page, browser);
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "刷新失败！");
            }
        }
    }
}
