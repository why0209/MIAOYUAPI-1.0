using BarrageGrab.Entity.Protobuf.Douyin;
using Flurl.Http;
using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Text;
using System.Text.RegularExpressions;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.Douyin
{
    public class DouyinRequestClass
    {
        /// <summary>
        /// 临时Cookies
        /// </summary>
        public static CookieParam[] CookieJar;

        /// <summary>
        /// 获取抖音解析结果
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetDouyinHybridAsync(string data)
        {
            //解析
            JToken jTokenHybrid = await HttpsRequest.GetRequestAsync(BasicUrl.DouyinRestBFHybrid, new Dictionary<string, object>()
            {
                {"url", data},
                {"minimal",true }
            });
            if (jTokenHybrid["code"]?.ToString() == "200")
            {
                return jTokenHybrid["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取抖音解析结果（自写）
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetDouyinHybrid2Async(string data)
        {
            //解析
            JToken jTokenHybrid = await HttpsRequest.PostRequestAsync(BasicUrl.DouyinGatewayEndpoint, new Dictionary<string, object>()
            {
                {"url", data}
            });
            if (jTokenHybrid["code"]?.ToString() == "200")
            {
                return jTokenHybrid["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取抖音视频锻炼解析结果（付费）
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetDouyinShortUrlAsync(string data)
        {
            //解析
            return await HttpsRequest.PostRequestAsync(BasicUrl.DouyinRestShortAPI, new Dictionary<string, object>()
            {
                {"url", data}
            });
        }

        /// <summary>
        /// 获取个人信息数据
        /// </summary>
        /// <param name="secid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetPersonDataAsync(string secid)
        {
            //解析
            JToken jTokenHybrid = await HttpsRequest.GetRequestAsync(BasicUrl.DouyinPerson, new Dictionary<string, object>()
            {
                {"sec_user_id", secid}
            });
            if (jTokenHybrid["code"]?.ToString() == "200")
            {
                return jTokenHybrid["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取抖音直播数据（开始时间）
        /// </summary>
        /// <param name="ids">直播间ID</param>
        /// <returns>直播数据，若获取失败则返回null</returns>
        public static async Task<JToken> GetLiveDataAsync(string ids)
        {
            JToken data = await FetchLiveDataAsync(BasicUrl.DouyinLiveData, ids);
            data ??= await FetchLiveDataAsync(BasicUrl.DouyinLiveBFData, ids);
            return data;
        }


        /// <summary>
        /// 发送请求获取直播数据
        /// </summary>
        /// <param name="url">请求的URL</param>
        /// <param name="ids">直播间ID</param>
        /// <returns>直播数据，若请求失败则返回null</returns>
        private static async Task<JToken> FetchLiveDataAsync(string url, string ids)
        {
            // 发起HTTP请求
            JToken jTokenHybrid = await HttpsRequest.GetRequestAsync(url, new Dictionary<string, object>
            {
                { "room_id", ids }
            });
            // 检查请求是否成功
            if (jTokenHybrid?["code"]?.ToString() == "200")
            {
                return jTokenHybrid["data"];
            }
            return null;
        }

        /// <summary>
        /// 获取直播状态（遍历）
        /// </summary>
        /// <param name="ulongs"></param>
        /// <param name="Creattime"></param>
        /// <returns></returns>
        public static async Task<JToken> GetLiveStateAsync(List<ulong> ulongs, bool Creattime = false)
        {
            JArray jArray = [];
            foreach (var item in ulongs)
            {
                try
                {
                    JToken pD = await GetDouyinRoomStateAsync(item);
                    //获取临时Cookies
                    if (pD == null)
                    {
                        await GetDefCookiesAsync($"https://live.douyin.com/{item}");
                    }
                    if (pD["data"]["data"].Count() > 0)
                    {
                        //状态 2-开播 4-下播
                        int State = (int)pD["data"]["data"][0]["status"];
                        JObject keyValuePairs = new()
                        {
                            { "ids", pD["data"]["data"][0]["id_str"] },
                            { "roomid",item },
                            { "secid", pD["data"]["user"]["sec_uid"]},
                            { "status", State },
                            { "title", pD["data"]["data"][0]["title"] },
                            { "nickname", pD["data"]["user"]["nickname"] },
                            { "face", ((string)pD["data"]["user"]["avatar_thumb"]["url_list"][0]).Replace("100x100","1080x1080") },
                        };
                        //开播参数
                        if (State == 2)
                        {
                            keyValuePairs.Add("cover", (string)pD["data"]["data"][0]["cover"]["url_list"][0]);
                            keyValuePairs.Add("online", (string)pD["data"]["data"][0]["room_view_stats"]["display_value"]);
                        }
                        //获取当前开始时间
                        if (Creattime)
                        {
                            JToken CreattimeData = await GetLiveDataAsync((string)pD["data"]["data"][0]["id_str"]);
                            if (CreattimeData != null)
                            {
                                keyValuePairs.Add("creattime", CreattimeData["data"]["room"]["create_time"]);
                            }
                        }
                        jArray.Add(keyValuePairs);
                    }
                }
                catch (Exception pX)
                {
                    LogHelper.Info($"DOUYIN 获取直播状态列表出错！{pX}");
                }
            }
            return jArray;
        }

        /// <summary>
        /// 获取直播间状态
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetDouyinRoomStateAsync(ulong data)
        {
            try
            {
                if (CookieJar == null)
                {
                    await GetDefCookiesAsync($"https://live.douyin.com/{data}");
                }
                JToken RoomState = await HttpsRequest.DouyinRequestAsync(BasicUrl.DouyinRoomState, new Dictionary<string, object>()
                {
                    { "aid", 6383 },
                    { "app_name", "douyin_web" },
                    { "live_id", 1 },
                    { "device_platform", "web" },
                    { "language", "zh-CN" },
                    { "enter_from", "page_refresh" },
                    { "cookie_enabled", true },
                    { "screen_width", 2138 },
                    { "screen_height", 1203 },
                    { "browser_language", "zh-CN" },
                    { "browser_platform", "Win32" },
                    { "browser_name", "Chrome" },
                    { "browser_version", "119.0.0.0" },
                    { "web_rid", data },
                }, CookieJar);
                if (RoomState["status_code"]?.ToString() == "0")
                {
                    return RoomState;
                }
                if (RoomState == null)
                {
                    CookieJar = null;
                }
                throw new Exception("Error");
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 获取临时Cookies
        /// </summary>
        public static async Task GetDefCookiesAsync(string url)
        {
            using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
            using var page = await browser.NewPageAsync();
            await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
            var responsego = await page.GoToAsync(url, new NavigationOptions
            {
                Timeout = 180000,
                WaitUntil = [WaitUntilNavigation.Networkidle2]
            });
            if (responsego.Ok)
                CookieJar = await page.GetCookiesAsync();
            await page.CloseAsync();
            await browser.CloseAsync();
            LogHelper.Info("DOUYIN - 临时Cookies刷新成功！");
        }

        /// <summary>
        /// 获取查直播图表Bytes
        /// </summary>
        /// <param name="Unid"></param>
        /// <returns></returns>
        public static async Task<byte[]> GetChartBytesAsync(ulong Unid)
        {
            try
            {
                string data = await LivingDataJsonClass.GetCreatChartsData(Unid);
                var client = new HttpClient();
                var content = new StringContent(data, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(LivingDataRequest.DyChartBytes, content);
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                throw new LivingDataException("图表获取失败！请检查网络~");
            }
        }

        /// <summary>
        /// 获取跳转后的真实ROOMID
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<string> GetRefeshTrueAsync(string data)
        {
            string roomId = ExtractRoomId(data);
            if (string.IsNullOrEmpty(roomId))
            {
                var currentUrl = ExtractUrl(data);
                if (string.IsNullOrEmpty(currentUrl))
                {
                    return string.Empty;
                }
                var response = await currentUrl.WithHeaders(BasicUrl.UserAgentHeaders)
                           .WithCookies(Config.DouyinParams)
                           .SendAsync(HttpMethod.Head);
                currentUrl = response.ResponseMessage.RequestMessage.RequestUri.ToString();
                using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
                using var page = await browser.NewPageAsync();
                await page.SetExtraHttpHeadersAsync(BasicUrl.UserAgentHeaders);
                var responsego = await page.GoToAsync(currentUrl, new NavigationOptions
                {
                    Timeout = 180000,
                    WaitUntil = [WaitUntilNavigation.Networkidle0]
                });
                currentUrl = page.Url;
                roomId = ExtractRoomId(currentUrl);
                await page.CloseAsync();
                await browser.CloseAsync();
            }
            return roomId;
        }

        /// <summary>
        /// 提取Roomid
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        private static string ExtractRoomId(string data)
        {
            Regex regex = new Regex(@"https://live\.douyin\.com/(\d+)");
            Match match = regex.Match(data);
            return match.Success ? match.Groups[1].Value : string.Empty;
        }

        /// <summary>
        /// 提取链接
        /// </summary>
        /// <param name="message"></param>
        /// <returns></returns>
        public static string ExtractUrl(string message)
        {
            string pattern = @"https?://\S+";
            Regex regex = new Regex(pattern);
            Match match = regex.Match(message);
            if (match.Success)
            {
                return match.Value;
            }
            else
            {
                return string.Empty;
            }
        }
    }
}
