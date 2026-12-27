using Flurl.Http;
using Newtonsoft.Json.Linq;
using SqlSugar;
using System;
using System.Security.Cryptography;
using System.Text;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.Douyin;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Request;
using static WebApplicationAPI.BiliBasic.BiliEnum;

namespace WebApplicationAPI
{
    /// <summary>
    /// BILI辅助类
    /// </summary>
    public class BiliTools
    {
        /// <summary>
        /// 获取用户关注信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserAttentionsAsync(string data,int gzCount)
        {
            ulong uid = Convert.ToUInt64(data);
            List<ulong> uids = [];
            if (gzCount == 0)
                return JToken.FromObject(uids);
            //查库是否存在该用户
            string Uids = await MySQLTools.Table.Queryable<User_following>().Where(t => t.Uid == uid).Select(t => t.Following).FirstAsync();
            //不存在
            if (Uids == null || string.IsNullOrEmpty(Uids.Trim()))
            {
                uids = await GetAcctionFollowAsync(uid);
                if (uids.Count <= 0)
                {
                    return JToken.FromObject(uids);
                }
                //处理完成后入库
                User_following user_Following = new()
                {
                    Uid = uid,
                    Following = string.Join(",", uids)
                };
                await MySQLTools.Table.Storageable(user_Following).WhereColumns(it => it.Uid).ExecuteCommandAsync();
            }
            else 
            {
                List<ulong> uds = Uids.Split(',')
                                       .Select(uid => Convert.ToUInt64(uid))
                                       .ToList();
                if (gzCount != uds.Count)
                {
                    uids = await GetAcctionFollowAsync(uid);
                    if (uids.Count <= 0)
                    {
                        return JToken.FromObject(uds);
                    }
                    //处理完成后入库
                    User_following user_Following = new()
                    {
                        Following = string.Join(",", uids)
                    };
                    await MySQLTools.Table.Updateable(user_Following).Where(t => t.Uid == uid).ExecuteCommandAsync();
                }
                else 
                {
                    uids = uds;
                }
            }
            return JToken.FromObject(uids);
        }

        private static async Task<List<ulong>> GetAcctionFollowAsync(ulong uid) 
        {
            List<ulong> uids = [];
            JToken FollowsTime = await GetUserFollowAsync(uid.ToString(), 1, 50);
            if (FollowsTime == null)
            {
                return uids;
            }
            JToken Follows = await GetUserFollowsAsync(uid.ToString(), 1, 50);
            int FollowsCount = (int)FollowsTime["total"];
            if (FollowsCount == 0)
            {
                return uids;
            }
            int FollowsPages = (int)Math.Ceiling((double)FollowsCount / 50);
            int FollowsPage = FollowsCount;
            for (int i = 1; i <= FollowsPages; i++)
            {
                FollowsPage -= 50;
                //int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 50 - FollowsCount) : 50;
                if (i != 1)
                {
                    Follows = await GetUserFollowsAsync(uid.ToString(), i, 50);
                }
                //当前页数量
                int pG = Follows["list"].Count();
                for (int j = 0; j < pG; j++)
                {
                    uids.Add(Convert.ToUInt64(Follows["list"][j]["mid"]));
                }
            }
            return uids;
        }

        /// <summary>
        /// 批量获取用户信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetBiliUserListAsync(string data)
        {
            int groupSize = 50;
            string[] dataArray = data.Split(',');
            List<List<string>> groupedData = [];
            int totalGroups = (dataArray.Length + groupSize - 1) / groupSize;
            for (int i = 0; i < totalGroups; i++)
            {
                int start = i * groupSize;
                int end = Math.Min(start + groupSize, dataArray.Length);
                List<string> group = new(dataArray[start..end]);
                groupedData.Add(group);
            }
            //返回结果集合
            JArray combinedResults = [];
            //遍历脱敏后的数据
            foreach (List<string> t in groupedData)
            {
                //脱敏关注列表
                JToken jTokenAttention = await HttpsRequest.GetRequestAsync(BasicUrl.UserBiliDynamicList, new Dictionary<string, object>()
                {
                    {"uids", string.Join(",",t)},
                    {"build",0 },
                    {"mobi_app","web" }
                });
                if (jTokenAttention["code"]?.ToString() == "0")
                {
                    JToken dataToken = jTokenAttention?["data"];
                    if (dataToken != null)
                    {
                        combinedResults.Merge(dataToken);
                    }
                }
            }
            return combinedResults;
        }

        /// <summary>
        /// 获取用户粉丝牌列表
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserFansPaiAsync(string data)
        {
            //粉丝牌列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.FansPai, new Dictionary<string, object>()
            {
                {"target_id", data}
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取直播列表中用户UID
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<string> GetTrueLiveBiliUIDAsync(string data)
        {
            string Uid = string.Empty;
            try
            {
                Living_vtbs Live_Data =
                    await MySQLTools.Table.Queryable<Living_vtbs>()
                    .FirstAsync(it => SqlFunc.ToString(it.Uid) == SqlFunc.Replace(data, "UID:", "") || it.Uname.Contains(data));
                if (Live_Data != null)
                {
                    Uid = Live_Data.Uid.ToString();
                }
            }
            catch (Exception)
            {

                throw;
            }
            return Uid;
        }

        /// <summary>
        /// 获取用户UID
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetTrueBiliUIDAsync(string data)
        {
            //UID查找
            JToken jTokenUid = await HttpsRequest.BiliRequestAsync(BasicUrl.PersonCard, new Dictionary<string, object>()
            {
                {"mid",data },
                {"photo",true }
             });
            if (jTokenUid["code"]?.ToString() != "0" && string.IsNullOrEmpty(jTokenUid?["data"]?.ToString()))
            {
                //模糊查找
                JToken jTokenName = await HttpsRequest.BiliRequestAsync(BasicUrl.SearchPerson, new Dictionary<string, object>()
                    {
                        {"search_type","bili_user" },
                        {"keyword", data}
                    });
                if (jTokenName["data"]["numResults"]?.ToString() != "0")
                {
                    return jTokenName?["data"]?["result"]?[0]?["mid"]?.ToString();
                }
                return "";
            }
            else
            {
                return jTokenUid?["data"]?["card"]?["mid"]?.ToString();
            }
        }

        /// <summary>
        /// 获取用户主页信息
        /// </summary>
        /// <returns></returns>
        public static async Task<JToken> GetBiliPersonalAsync(string data)
        {
            //个人主页信息
            JToken jTokenUid = await HttpsRequest.BiliRequestAsync(BasicUrl.PersonCard, new Dictionary<string, object>()
                {
                    {"mid",data },
                    {"photo",true }
                });
            if (jTokenUid["code"]?.ToString() == "0" && jTokenUid?["data"] != null)
            {
                return jTokenUid["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取个人粉丝牌信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserFanPaiAsync(string data)
        {
            //粉丝牌列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.FanPai, new Dictionary<string, object>()
            {
                {"uid", data}
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取用户旗下船员数量信息
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserCapDataAsync(string data)
        {
            //获取房间号
            JToken PersonalCard = await GetUserFanPaiAsync(data);
            //房间号
            string Roomid = (string)PersonalCard?["room_id"];
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserCapData, new Dictionary<string, object>()
            {
                {"room_id", Roomid}
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取用户旗下船员数量信息（Roomid）
        /// </summary>
        /// <param name="roomid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserRoomidCapDataAsync(string roomid)
        {
            string pDy = await CalculateWrid.RequestWridApiAsync(new Dictionary<string, object>()
            {
                {"room_id", roomid}
            });
            //新主页用户内容
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.UserCapData}?{pDy}", $"https://live.bilibili.com/{roomid}");
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取船员信息
        /// </summary>
        /// <param name="roomid">房间号</param>
        /// <param name="uid">UID</param>
        /// <param name="page">页码</param>
        /// <returns></returns>
        public static async Task<JToken> GetUserCapAsync(string roomid, string uid, int page)
        {
            //船员列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserCapList, new Dictionary<string, object>()
            {
                {"roomid", roomid},
                {"page", page},
                {"ruid", uid},
                //每页最多30
                {"page_size", "30"},
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取粉丝团信息
        /// </summary>
        /// <param name="uid">UID</param>
        /// <param name="page">页码</param>
        /// <returns></returns>
        public static async Task<JToken> GettFansMembersAsync(string uid, int page)
        {
            //粉丝团列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserFansMembers, new Dictionary<string, object>()
            {
                {"ruid", uid},
                {"page", page},
                {"page_size", "30"},
                {"platform", "android"},
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取新主页用户内容
        /// </summary>
        /// <param name="uid"></param>
        /// <returns></returns>
        public static async Task<string> GetNewSpaceUserInfo(string uid)
        {
            JToken jTokenAttention = new JObject
            {
                { "code", "-1" },
                { "msg", "解析错误" },
            };
            try
            {
                //string get_Webid = await $"https://space.bilibili.com/{uid}/video".
                //    WithHeaders(BasicUrl.BiliHeaders).
                //    WithCookies(Config.BiliParams).
                //    GetStringAsync();
                //string s_Webid = string.Empty;
                //Match g_Webid = Regex.Match(get_Webid, @"<script\s+id=""__RENDER_DATA__""\s+type=""application/json"">\s*(.*?)\s*<\/script>", RegexOptions.Singleline);
                //if (g_Webid.Success)
                //{
                //    s_Webid = (string)JToken.Parse(Uri.UnescapeDataString(g_Webid.Groups[1].Value))["access_id"];
                //}
                //else
                //{
                //    throw new Exception();
                //}
                Dictionary<string, object> keyValuePairs = new()
                {
                    {"mid", uid},
                    {"token",string.Empty },
                    {"platform", "web" },
                    {"web_location",1550101 },
                    {"dm_img_list","[]" },
                    {"dm_img_str", Deployment.Value("BiliImage")},
                    {"dm_cover_img_str", Deployment.Value("BiliCover")},
                    {"dm_img_inter", Deployment.Value("BiliInteraction")},
                    //{"w_webid",s_Webid }
                };
                //新建计算参数
                string pDy = await CalculateWrid.RequestWridApiAsync(keyValuePairs);
                //新主页用户内容
                jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.NewSpaceUser}?{pDy}");
            }
            catch
            {

            }
            return jTokenAttention.ToString();
        }

        /// <summary>
        /// 获取视频AI信息
        /// </summary>
        /// <param name="bvid"></param>
        /// <param name="cid"></param>
        /// <param name="up_mid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetSpaceVideoAI(string bvid, string cid, string up_mid)
        {
            Dictionary<string, object> keyValuePairs = new()
            {
                {"bvid", bvid},
                {"cid", cid },
                {"up_mid",up_mid },
                {"web_location","333.788" }
            };
            //新建计算参数
            string pDy = await CalculateWrid.RequestWridApiAsync(keyValuePairs);
            //AI内容
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.VideoAI}?{pDy}");
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取视频直连信息
        /// </summary>
        /// <param name="aid"></param>
        /// <param name="cid"></param>
        /// <returns></returns>
        public static async Task<string> GetSpaceVideoUrl(string aid, string cid)
        {
            Dictionary<string, object> keyValuePairs = new()
            {
                {"avid", aid},
                {"cid", cid },
                {"qn",120 },
                {"fnver",0},
                {"fourk",1 },
                {"platform","html5" },
                {"high_quality",1 },
                {"fnval&128",128 },
                {"fnval",1 }
            };
            //新建计算参数
            string pDy = await CalculateWrid.RequestWridApiAsync(keyValuePairs);
            //直连内容
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.VideoUrl}?{pDy}");
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                //取短链
                JToken ShortData = await DouyinRequestClass.GetDouyinShortUrlAsync(
                    $"{Deployment.Value("GatewayUrl")}/douyin?url={(string)jTokenAttention["data"]["durl"][0]["url"]}");
                return (string)ShortData["data"]["long"];
            }
            else
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 获取主页视频信息
        /// </summary>
        /// <param name="uid">UID</param>
        /// <param name="page">页码</param>
        /// <returns></returns>
        public static async Task<JToken> GetSpaceVideoAsync(string uid, int page)
        {
            Dictionary<string, object> keyValuePairs = new()
            {
                {"mid", uid},
                {"ps", 30 },
                {"tid","0" },
                {"pn",page },
                {"keyword","" },
                {"order","pubdate" },
                {"platform","web" },
                {"web_location",1550101 },
                {"order_avoided","true"},
            };
            //新建计算参数
            string pDy = await CalculateWrid.RequestWridApiAsync(keyValuePairs);
            //视频列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.SpaceVideos}?{pDy}");
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 活动页
        /// </summary>
        /// <param name="Rid">活动ID</param>
        /// <param name="Rec">翻几页</param>
        /// <param name="Refer">来源</param>
        /// <returns></returns>
        public static async Task<JToken> GetUserRankingActivityList(int Rid, int Rec = 2, string Refer = "https://www.bilibili.com/blackboard/era/biEFZcvddmE13l6D.html")
        {
            try
            {
                JArray UserDataArray = [];
                int Count = 0;
                int Cursor = 0;
                do
                {
                    Cursor = Count * 50;
                    var ListRequestBody = new JObject
                    {
                        { "id", Rid },
                        { "type", 1 },
                        { "cursor", Cursor },
                        { "length", 50 },
                        { "teamDimensionValue", 1 }
                    };
                    JToken ListData = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveVulgarTycoon, new Dictionary<string, object>()
                    {
                        {"_ts_rpc_args_", new JArray(ListRequestBody).ToString()}
                    });
                    if ((int)ListData["_ts_rpc_return_"]["code"] != 0)
                        break;
                    JToken GetUids = ListData["_ts_rpc_return_"]["data"]["list"];
                    Dictionary<int, (ulong Uid, ulong Score)> UidsList = GetUids
                        .Select(x => new
                        {
                            Number = (int)x["number"],
                            Uid = (ulong)x["uid"],
                            Score = (ulong)x["score"]
                        })
                        .ToDictionary(x => x.Number, x => (x.Uid, x.Score));
                    string Uids = string.Join(",", UidsList.Values.Select(x => x.Uid).ToList());
                    JToken UserData = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveUserMessgae, new Dictionary<string, object>()
                    {
                        {"_ts_rpc_args_",
                            $"[[{Uids}],true,\"\"]"
                        }
                    });
                    if ((int)UserData["_ts_rpc_return_"]["code"] != 0)
                        break;
                    Dictionary<string, JObject> userDataDict = UserData["_ts_rpc_return_"]["data"].ToObject<Dictionary<string, JObject>>();
                    List<JObject> sortedUserData = UidsList.Values
                        .Select(value =>
                        {
                            JObject userData = userDataDict[value.Uid.ToString()];
                            userData["score"] = value.Score;
                            return userData;
                        })
                        .ToList();
                    UserDataArray.Add(sortedUserData);
                    if (UidsList.Count < 50)
                        break;
                    Count++;
                } while (Count < Rec);
                return UserDataArray;
            }
            catch (Exception px)
            {
                LogHelper.Info(px.Message);
                return null;
            }
        }

        /// <summary>
        /// 获取任意携带Wrid参数
        /// </summary>
        /// <param name="url"></param>
        /// <returns></returns>
        public static async Task<JToken> GetWridDataAsync(string url)
        {
            Uri uri = new(url);
            //计算参数
            string pDy = await CalculateWrid.RequestWridApiAsync(CalculateWrid.ParseQueryParameters(uri.Query));
            //内容列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"https://{uri.Host}{uri.LocalPath}?{pDy}");
            if (jTokenAttention["code"]?.ToString() == "0")
            {
                return jTokenAttention;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取藏品列表
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserCollectionAsync(string data)
        {
            //藏品列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserCollection, new Dictionary<string, object>()
            {
                {"offset", 0},
                {"page_size",100 },
                {"viewer_id",data }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取动态详情 UID
        /// </summary>
        /// <param name="uid"></param>
        /// <returns></returns>
        public static async Task<JObject> GetDynamicAsync(string uid)
        {
            //动态详情
            JObject jTokenAttention = (JObject)await HttpsRequest.BiliRequestAsync(BasicUrl.BiliDynamicID, new Dictionary<string, object>()
            {
                {"host_uid",uid},
                {"offset_dynamic_id",0 },
                {"need_top", 0 }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"]["cards"][0].ToObject<JObject>();
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取藏品详情
        /// </summary>
        /// <param name="data"></param>
        /// <param name="iteam_id"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserCollectionDetailsAsync(string data, string iteam_id)
        {
            //藏品列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserCollectionDetails, new Dictionary<string, object>()
            {
                {"item_id", iteam_id},
                {"mid",data },
                {"pn",1 },
                {"ps",100 }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取房管信息
        /// </summary>
        /// <param name="roomid">房间号</param>
        /// <param name="page">页码</param>
        /// <param name="pn">每页多少个</param>
        /// <returns></returns>
        public static async Task<JToken> GetUserAnchorsAsync(string roomid, int page, int pn)
        {
            //房管列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserAnchors, new Dictionary<string, object>()
            {
                {"roomid", roomid},
                {"page_size",10 },
                {"page", page}
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取装扮信息
        /// </summary>
        /// <param name="uid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserDressUpAsync(string uid)
        {
            //装扮列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserDressUp, new Dictionary<string, object>()
            {
                {"vmid", uid},
                {"pn",1 },
                {"ps",100000 }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取关注时间列表
        /// </summary>
        /// <param name="uid"></param>
        /// <param name="pn">第几页</param>
        /// <param name="ps">每页几个</param>
        /// <returns></returns>
        public static async Task<JToken> GetUserFollowAsync(string uid, int pn, int ps)
        {
            //关注列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserFollow, new Dictionary<string, object>()
            {
                {"vmid", uid},
                {"pn",pn },
                {"ps",ps }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取关注列表
        /// </summary>
        /// <param name="uid"></param>
        /// <param name="pn">第几页</param>
        /// <param name="ps">每页几个</param>
        /// <returns></returns>
        public static async Task<JToken> GetUserFollowsAsync(string uid, int pn, int ps)
        {
            //关注列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserFollows, new Dictionary<string, object>()
            {
                {"vmid", uid},
                {"pn",pn },
                {"ps",ps }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取充电列表 WEB
        /// </summary>
        /// <param name="uid"></param>
        /// <param name="pn"></param>
        /// <param name="ps"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserBatteryAsync(string uid, int pn, int ps)
        {
            //充电列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserBattery, new Dictionary<string, object>()
            {
                {"up_mid", uid},
                {"pn",pn },
                {"ps",ps }
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取直播热榜列表
        /// </summary>
        /// <param name="page"></param>
        /// <returns></returns>
        public static async Task<JToken> GetLiveHotAsync(int page)
        {
            //热榜列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveHot, new Dictionary<string, object>()
            {
                {"platform", "web"},
                {"parent_area_id",9 },
                {"area_id",0 },
                {"sort_type","sort_type_291" },
                {"page",page },
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"]["list"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取视频热榜列表
        /// </summary>
        /// <returns></returns>
        public static async Task<JToken> GetVideoHotAsync()
        {
            //热榜列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.VideoHot, new Dictionary<string, object>() { });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"]["list"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 超能用户排行
        /// </summary>
        /// <param name="page"></param>
        /// <returns></returns>
        public static async Task<JToken> GetLiveHotFeedingRankAsync(int page)
        {
            //热榜列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveHotFeedingMonthlyRank, new Dictionary<string, object>()
            {
                {"page_size", 50},
                {"page",page },
                {"source",2 },
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }


        /// <summary>
        /// 房间状态列表
        /// </summary>
        /// <param name="roomid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetBannedInfoAsync(string roomid)
        {
            //房间状态
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.BannedRoomInfo, new Dictionary<string, object>()
            {
                {"roomid", roomid},
            });
            return jTokenAttention;
        }

        /// <summary>
        /// 房间状态
        /// </summary>
        /// <param name="roomid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetRoomState(string roomid)
        {
            //房间状态
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.RoomState, new Dictionary<string, object>()
            {
                {"id", roomid},
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 主播舰队/船员价值/船员人数排行
        /// </summary>
        /// <param name="page"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static async Task<JToken> GetLiveHotDailyAsync(int page, string type)
        {
            //热榜列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveHotDailyRank, new Dictionary<string, object>()
            {
                {"type", type},
                {"area_id",string.Empty },
                {"page",page },
                {"is_trend",1 },
                {"page_size", 20},
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 解析AV号BV号信息
        /// </summary>
        /// <param name="data"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static async Task<JToken> GetanAlysisAvOrBvAsync(string data, string type)
        {
            //视频详细列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.AnalysisBvOrAv, new Dictionary<string, object>()
            {
                {type, data},
            });
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取番剧更新列表
        /// </summary>
        /// <returns></returns>
        public static async Task<JToken> GetAnimeUpdatesAsync()
        {
            //番剧详细列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.AnimeUpdates, new Dictionary<string, object>()
            {
                {"types", "1"},
                {"before", "0"},
                {"after", "0"},
            });
            if (jTokenAttention["code"]?.ToString() == "0")
            {
                return jTokenAttention["result"][0]["episodes"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 申请扫码登录(web端)
        /// </summary>
        /// <returns></returns>
        public static async Task<JToken> GetQRCodeLoginAsync()
        {
            //二维码信息
            JToken jToken = await HttpsRequest.GetRequestAsync(BasicUrl.QRCodeLogin);
            if (jToken["code"]?.ToString() == "0")
            {
                return jToken["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取扫码登录
        /// </summary>
        /// <param name="qk"></param>
        /// <returns></returns>
        public static async Task<JToken> GetQRCodePollAsync(string qk)
        {
            //二维码信息
            JToken jToken = await HttpsRequest.GetRequestAsync(BasicUrl.QRCodePoll, new Dictionary<string, object>()
            {
                {"qrcode_key", qk},
            });
            if (jToken["code"]?.ToString() == "0")
            {
                return jToken["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取视频分享图片地址
        /// </summary>
        /// <param name="aid"></param>
        /// <returns></returns>
        public static async Task<string> GetShareVideoPicAsync(string aid)
        {
            Random random = new();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            string GenerateRandomString(int length)
            {
                return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
            }
            JToken jToken = await HttpsRequest.POSTRequestJSON(BasicUrl.ShareVideoPic, new Dictionary<string, object>()
            {
                {"buvid", GenerateRandomString(36)},
                {"oid", aid},
                {"platform", "ios"},
                {"share_id", "main.ugc-video-detail.0.0.pv"}
            });
            if (jToken["code"]?.ToString() == "0")
            {
                return (string)jToken["data"]["picture"];
            }
            else
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// 获取充电列表 APP
        /// </summary>
        /// <param name="uid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserBatteryAPPAsync(string uid)
        {
            Dictionary<string, object> parameters = new()
            {
                {"access_key", Deployment.Required("BiliAccessKey")},
                {"appkey", Deployment.Required("BiliAppKey")},
                {"build",6270200 },
                {"c_locale","zh_CN" },
                {"channel","yingyongbao" },
                {"mobi_app","android" },
                {"platform","android" },
                {"s_locale","zh_CN" },
                {"statistics","{\"appId\":1,\"platform\":3,\"version\":\"6.27.0\",\"abtest\":\"\"}" },
                {"ts",DateTimeOffset.Now.ToUnixTimeSeconds() },
                {"up_mid",uid }
            };
            using MD5 md5 = MD5.Create();
            byte[] hashBytes = md5.ComputeHash(Encoding.UTF8.GetBytes(new FormUrlEncodedContent(
                parameters.ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value.ToString())
                ).ReadAsStringAsync().Result));
            string wbiSign = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            //追加Sign
            parameters.Add("sign", wbiSign);
            //充电列表
            JToken jTokenAttention = await HttpsRequest.BiliRequestAsync(BasicUrl.UserBatteryAPP, parameters);
            if (jTokenAttention["code"]?.ToString() == "0" && jTokenAttention?["data"] != null)
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 获取直播Token
        /// </summary>
        /// <param name="roomid"></param>
        /// <returns></returns>
        public static async Task<JToken> GetLiveToken(int roomid)
        {
            //Token
            string pDy = await CalculateWrid.RequestWridApiAsync(new Dictionary<string, object>()
            {
                {"id", roomid},
                {"type",0 }
            });
            JToken jTokenAttention = await HttpsRequest.BiliRequestWithWridAsync($"{BasicUrl.BiliGetLiveToken}?{pDy}", $"https://live.bilibili.com/{roomid}");
            if (jTokenAttention["code"]?.ToString() == "0")
            {
                return jTokenAttention["data"];
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 查榜单
        /// </summary>
        /// <param name="vtbid"></param>
        /// <param name="type">0 土豪榜 1 陪伴榜</param>
        /// <param name="rec"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserRankingList(ulong vtbid, int type = 0, int rec = 2)
        {
            try
            {
                int Rid = type == 0 ? 13244 : 13245;
                JArray UserDataArray = [];
                int Count = 0;
                int Cursor = 0;
                do
                {
                    Cursor = Count * 50;
                    //JObject对象
                    var ListRequestBody = new JObject
                    {
                        { "id", Rid },
                        { "type", 2 },
                        { "cursor", Cursor },
                        { "length", 50 },
                        { "ruid", vtbid.ToString() }
                    };
                    JToken ListData = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveVulgarTycoon, new Dictionary<string, object>()
                    {
                        {"_ts_rpc_args_", new JArray(ListRequestBody).ToString()}
                    });
                    if ((int)ListData["_ts_rpc_return_"]["code"] != 0)
                        break;
                    JToken GetUids = ListData["_ts_rpc_return_"]["data"]["list"];
                    Dictionary<int, ulong> UidsList = GetUids
                                .Select(x => new
                                {
                                    Number = (int)x["number"],
                                    Uid = (ulong)x["uid"]
                                })
                                .ToDictionary(x => x.Number, x => x.Uid);
                    string Uids = string.Join(",", UidsList.Values.ToList());
                    JToken UserData = await HttpsRequest.BiliRequestAsync(BasicUrl.LiveUserMessgae, new Dictionary<string, object>()
                    {
                        {"_ts_rpc_args_",
                            $"[[{Uids}],false,\"\"]"
                        }
                    });
                    if ((int)UserData["_ts_rpc_return_"]["code"] != 0)
                        break;
                    Dictionary<string, JObject> userDataDict = UserData["_ts_rpc_return_"]["data"].ToObject<Dictionary<string, JObject>>();
                    List<JObject> sortedUserData = UidsList.Values
                        .Select(uid => userDataDict[uid.ToString()])
                        .ToList();
                    UserDataArray.Add(sortedUserData);
                    if (UidsList.Count < 50)
                        break;
                    Count++;
                } while (Count < rec);
                return UserDataArray;
            }
            catch (Exception px)
            {
                LogHelper.Info(px.Message);
                return null;
            }
        }

        /// <summary>
        /// 批量获取直播间状态（带房间号）
        /// </summary>
        /// <param name="roomids"></param>
        /// <returns></returns>
        internal static async Task<JToken> GetBiliGetStatusWithRoomid(List<ulong> roomids)
        {
            var Result = await BasicUrl.BiliGetStatusWithRoomid
                .WithHeader("Content-Type", "application/json")
                .PostJsonAsync(new Dictionary<string, object>
                {
                    { "ids", roomids }
                });
            JToken GetData = JToken.Parse(await Result.GetStringAsync())["data"];
            return GetData;
        }
    }
}
