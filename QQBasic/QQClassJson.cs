using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using System.Text;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.Request;
using System.Text.Json;

namespace WebApplicationAPI.QQBasic
{
    /// <summary>
    /// QQ JSON
    /// </summary>
    public class QQClassJson
    {
        /// <summary>
        /// QQ空间刷新Cookies
        /// </summary>
        /// <param name="apikey"></param>
        /// <returns></returns>
        public static async Task<string> QQZoneRefeshCookiesAsync(string apikey = "")
        {
            string NewCookies = string.Empty;
            //BILI基础工具
            BasicTools basicTools = new();
            if (!Config.IsValidApiKey(apikey))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "APIKey不正确！");
            }
            if (Config.QQZoneCookieParams == null || Config.QQZoneCookieParams.Length == 0)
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
                await page.SetCookieAsync(Config.QQZoneCookieParams);
                var response = await page.GoToAsync(QQClass.QQZoneUrl);
                //获取Cookies
                if (response.Ok)
                {
                    var cookies = await page.GetCookiesAsync();
                    //单独写入.JSON文件
                    JToken CookieJson = JToken.FromObject(cookies);
                    File.WriteAllText(CreatJson.QQ_Zone_Cookies, CookieJson.ToString());
                    Config.QQZoneCookieParams = cookies;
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

        /// <summary>
        /// QQVIPCLUB刷新Cookies
        /// </summary>
        /// <param name="apikey"></param>
        /// <returns></returns>
        public static async Task<string> QQVipRefeshCookiesAsync(string apikey = "")
        {
            string NewCookies = string.Empty;
            //BILI基础工具
            BasicTools basicTools = new();
            if (!Config.IsValidApiKey(apikey))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "APIKey不正确！");
            }
            if (Config.QQVipCookieParams == null || Config.QQVipCookieParams.Length == 0)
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
                await page.SetCookieAsync(Config.QQVipCookieParams);
                var response = await page.GoToAsync(QQClass.QQVipUrl);
                //获取Cookies
                if (response.Ok)
                {
                    var cookies = await page.GetCookiesAsync();
                    //单独写入.JSON文件
                    JToken CookieJson = JToken.FromObject(cookies);
                    File.WriteAllText(CreatJson.QQ_Vip_Cookies, CookieJson.ToString());
                    Config.QQVipCookieParams = cookies;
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

        /// <summary>
        /// 获取QQVIP信息
        /// </summary>
        /// <param name="qq"></param>
        /// <returns></returns>
        public static async Task<string> GetQQVipInfo(string qq) 
        {
            BasicTools basicTools = new();
            if (Config.QQVipCookieParams == null || Config.QQVipCookieParams.Length == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies集合为空！请先扫码登录");
            }
            if (!QQClass.CheckQQValue(qq))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "QQ号码不合法");
            }
            string skey = Config.QQVipCookieParams.Where(t => t.Name == "skey").FirstOrDefault().Value.Replace("@", "");
            string p_skey = Config.QQVipCookieParams.Where(t => t.Name == "p_skey").FirstOrDefault().Value;
            string body = JsonSerializer.Serialize(new
            {
                sClientIp = "127.0.0.1",
                sSessionKey = skey,
                iKeyType = 1,
                iAppId = 0,
                iUin = qq
            });
            int g_tk = QQClass.GetQQGTK(p_skey);
            JToken jToken = await QQClass.GetQQvipInfoAsync(g_tk, body);
            //过期
            if (jToken == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies可能过期，请重新登录！");
            }
            JToken jData = jToken["data"]["mRes"];
            JArray jArray =
            [
                new JObject()
                {
                    {"qq", qq},
                    {"name",jData["sNickName"] },
                    {"avatar",jData["sFaceUrl"] },
                    {"qqlevel",jData["iQQLevel"] },
                    {"iNextLevelDay",jData["iNextLevelDay"] },
                    {"iTotalActiveDay",jData["iTotalActiveDay"] },
                    {"iRealDays",jData["iRealDays"] },
                    {"lineTime",Math.Round((((double)jData["iNoHideOnlineTime"] + (double)jData["iPCQQOnlineTime"]) / 60.0 / 60.0), 2) },
                }
            ];
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }

        /// <summary>
        /// 获取QQ名称
        /// </summary>
        /// <param name="qq"></param>
        /// <returns></returns>
        public static async Task<string> GetQQInfo(string qq)
        {
            BasicTools basicTools = new();
            if (Config.QQZoneCookieParams == null || Config.QQZoneCookieParams.Length == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies集合为空！请先扫码登录");
            }
            if (!QQClass.CheckQQValue(qq))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "QQ号码不合法");
            }
            string p_skey = Config.QQZoneCookieParams.Where(t => t.Name == "p_skey").FirstOrDefault().Value;
            int g_tk = QQClass.GetQQGTK(p_skey);
            JToken jToken = await QQClass.GetQQInfoAsync(g_tk, qq);
            //过期
            if (jToken == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies可能过期，请重新登录！");
            }
            JToken jData = jToken[qq];
            JArray jArray =
            [
                new JObject()
                {
                    {"qq", qq},
                    {"avatar",jData[0] },
                    {"name",jData[6] },
                }
            ];
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }
    }
}
