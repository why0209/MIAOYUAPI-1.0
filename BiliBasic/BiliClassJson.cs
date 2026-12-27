using Newtonsoft.Json.Linq;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// BILI JSON
    /// </summary>
    public class BiliClassJson
    {
        /// <summary>
        /// 查成分
        /// </summary>
        /// <param name="sign">用户</param>
        /// <returns></returns>
        public static async Task<string> BiliComponent(string sign)
        {
            //构建JSON数组
            JArray jsonArrayList = [];
            //BILI基础工具
            BasicTools basicTools = new();
            //用户状态
            string UserState = "状态";
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取拥有粉丝牌数据 注意Cookie状态
            JToken jTokenFansList = await BiliTools.GetUserFansPaiAsync(Uid);
            //判断Cookies是否失效
            if (jTokenFansList == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies失效，请替换配置文件中的Cookies！");
            }
            //获取用户主页信息
            JToken jCardPersonal = await BiliTools.GetBiliPersonalAsync(Uid);
            //获取用户关注列表
            JToken jCardByMid = await BiliTools.GetUserAttentionsAsync(Uid, Convert.ToInt32(jCardPersonal["card"]["attention"]));
            //判断用户是否锁关注
            if (!jCardByMid.Any() &&
                (ulong)jCardPersonal["card"]["attention"] != 0 &&
                (ulong)jCardPersonal["card"]["friend"] != 0)
            {
                UserState += " - 用户锁关注";
            }
            //判断用户是否关注他人
            if ((ulong)jCardPersonal["card"]["attention"] == 0 &&
                (ulong)jCardPersonal["card"]["friend"] == 0)
            {
                UserState += " - 用户未关注任何人";
            }
            List<ulong> matchsAttentionsList = jCardByMid
                .Select(token => (ulong)(token)).ToList();
            // 根据列表中数据去匹配查询表中的所有数据
            List<Vtbs> userDataList = await MySQLTools.Table.Queryable<Vtbs>()
                .Where(t => matchsAttentionsList.Contains(t.Uid)).ToListAsync();
            //关注的VTB列表
            List<ulong> userVtbList = userDataList.Select(j => j.Uid).ToList();
            if (userVtbList.Count == 0 && jCardByMid.Any())
            {
                UserState += " - 用户未关注任何VUP";
            }
            JArray iFansArray = (JArray)jTokenFansList["list"];
            //判断用户是否隐藏牌子
            if ((int)jTokenFansList["close_space_medal"] != 0 &&
                iFansArray.Count == 0)
            {
                UserState += " - 用户隐藏了牌子";
            }
            //判断用户仅显示一个牌子
            if ((int)jTokenFansList["only_show_wearing"] != 0)
            {
                UserState += " - 用户设置仅展示一个牌子";
            }
            //用户无任何牌子
            if ((int)jTokenFansList["count"] == 0 &&
                (int)jTokenFansList["only_show_wearing"] == 0 &&
                (int)jTokenFansList["close_space_medal"] == 0)
            {
                UserState += " - 用户未卡过任何牌子";
            }
            //按照等级排序
            List<JToken> sortedItems =
            [
                .. iFansArray
                                .OrderByDescending(item => (int)item["medal_info"]["level"]),
            ];
            //获取卡牌的VTBUID
            List<ulong> ulongs = sortedItems
                .Select(j => (ulong)j["medal_info"]["target_id"]).ToList();
            //剩余关注列表UID
            List<ulong> ulongs1 = userVtbList.Except(ulongs).ToList();
            //剩余关注列表
            List<Vtbs> userAcce = userDataList
                .Where(t => ulongs1.Contains(t.Uid)).ToList();
            //共显示的LIST信息
            List<ulong> mergedList = [.. ulongs, .. ulongs1];
            //获取卡牌未关注的UID 粉色
            List<ulong> uPaiNo = ulongs.Except(matchsAttentionsList).ToList();
            //获取不在VUP列表但有粉丝牌的UID 灰色
            List<ulong> uVUPNo = ulongs.Except(userVtbList).ToList();
            //查找粉丝牌信息
            List<Pais> pais = await MySQLTools.Table.Queryable<Pais>()
                .Where(t => mergedList.Contains(t.Uid)).ToListAsync();
            //遍历卡牌列表
            sortedItems.ForEach(t =>
            {
                ulong pLg = (ulong)t["medal_info"]["target_id"];
                Pais pais2 = pais.SingleOrDefault(x => x.Uid == pLg);
                jsonArrayList.Add(
                    new JObject()
                    {
                        { "uname", t["target_name"] },
                        { "uid", t["medal_info"]["target_id"]},
                        { "medal_name", t["medal_info"]["medal_name"] },
                        { "medal_level", basicTools.GetBackPrice(
                            (int)t["medal_info"]["level"],
                            t["medal_info"]["intimacy"],
                            t["medal_info"]["next_intimacy"],
                            ((int)t["medal_info"]["guard_level"]) != 0) },
                        { "level", (int)t["medal_info"]["level"] },
                        { "guard_level", t["medal_info"]["guard_level"] },
                        { "live_status", (int)t["live_status"] },
                        { "pink", uPaiNo.Contains(pLg) ? 1 : 0 },
                        { "black", uVUPNo.Contains(pLg) ? 1 : 0 },
                        { "tag", pais2 == null ? 2 : pais2?.Rz }
                    }
                 );
            });
            //遍历剩余列表
            userAcce.ForEach(t =>
            {
                Pais pais2 = pais.SingleOrDefault(x => x.Uid == t.Uid);
                jsonArrayList.Add(
                    new JObject()
                    {
                        { "uname", t.Uname },
                        { "uid", t.Uid },
                        { "medal_name", pais2?.Pname },
                        { "tag", pais2 == null ? 2 : pais2?.Rz }
                    });
            });
            return basicTools.SetTrueJArray(jsonArrayList, JObjectCode.Success, UserState == "状态" ? UserState += " - 正常" : UserState);
        }

        /// <summary>
        /// 查视频
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliSpaceVideos(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取第一页
            JToken SpaceVideo = await BiliTools.GetSpaceVideoAsync(Uid, 1);
            //Cookies失效
            if (SpaceVideo == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies失效，请替换配置文件中的Cookies！");
            }
            //必要数据 视频总数
            int VideoNums = (int)SpaceVideo["page"]["count"];
            //没有视频
            if (VideoNums == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Warn, "该用户没有视频！");
            }
            //没有页码数 需要计算
            int VideoPages = (int)Math.Ceiling((double)VideoNums / 30);
            //遍历剩余列表 从当前页开始遍历到最后
            for (int i = 1; i <= VideoPages; i++)
            {
                //如果VideoPages为1则不访问API
                if (i != 1)
                {
                    SpaceVideo = await BiliTools.GetSpaceVideoAsync(Uid, i);
                }
                JToken jToken = SpaceVideo["list"]["vlist"];
                int pLst = jToken.Count();
                for (int j = 0; j < pLst; j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"aid",jToken[j]["aid"] },
                        {"bvid",jToken[j]["bvid"] },
                        {"pic",jToken[j]["pic"] },
                        {"title",jToken[j]["title"] },
                        //评论
                        {"comment",jToken[j]["comment"] },
                        //播放数
                        {"play",jToken[j]["play"] },
                        //创建时间
                        {"created",jToken[j]["created"] },
                        //长度
                        {"length",jToken[j]["length"] }
                    });
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }

        /// <summary>
        /// 查装扮
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliDressUp(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取装扮信息
            JToken JDressUp = await BiliTools.GetUserDressUpAsync(Uid);
            //无装扮信息
            if (!JDressUp["list"].Any())
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有购买过或隐藏了装扮！");
            }
            //获取装扮
            JToken DressUpData = JDressUp["list"];
            int JDressUpCount = (int)JDressUp["count"];
            //取？张小图
            int SmallPic = 3;
            for (int i = 0; i < JDressUpCount; i++)
            {
                int SmallCount = DressUpData[i]["images"].Count();
                int pIcCount = SmallCount >= SmallPic ? SmallPic : SmallCount;
                JArray pJa = [];
                //遍历小图片
                for (int j = 0; j < pIcCount; j++)
                {
                    pJa.Add(DressUpData[i]["images"][j]["small_image"]);
                }
                jArray.Add(new JObject()
                {
                    {"title",DressUpData[i]["garb_title"] },
                    {"uid",DressUpData[i]["garb_id"] },
                    {"number",DressUpData[i]["fans_number"] },
                    {"title_bg_image",DressUpData[i]["title_bg_image"] },
                    {"images",pJa }
                });
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }

        /// <summary>
        /// 查房管
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliAnchors(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //是否有直播间？
            if ((int)PersonalCard?["room_id"] == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有直播间！");
            }
            //获取首页房管信息
            JToken JAnchors = await BiliTools.GetUserAnchorsAsync((string)PersonalCard["room_id"], 1, 10);
            //无房管信息
            if (!JAnchors["data"].Any())
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有设置房管！");
            }
            //房管总数
            int AnchorsNums = (int)JAnchors["page"]["total_count"];
            //翻页用
            int FollowsPage = AnchorsNums;
            //页码数
            int AnchorsPages = (int)JAnchors["page"]["total_page"];
            //遍历房管信息
            for (int i = 1; i <= AnchorsPages; i++)
            {
                //递减
                FollowsPage -= 10;
                //计算当前页数量
                int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 10 - AnchorsNums) : 10;
                if (i != 1)
                {
                    JAnchors = await BiliTools.GetUserAnchorsAsync((string)PersonalCard["room_id"], i, pPages);
                }
                //页面数据
                JToken JAnchor = JAnchors["data"];
                //遍历Data内数据
                for (int j = 0; j < pPages; j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid",JAnchor[j]["uid"] },
                        {"uname",JAnchor[j]["uname"] },
                        {"face",JAnchor[j]["face"] },
                        {"time",JAnchor[j]["ctime"] }
                    });
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }

        /// <summary>
        /// 查充电
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliBattery(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //记录标识
            string Sign = "Web";
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取充电列表
            JToken BatteryWeb = await BiliTools.GetUserBatteryAsync(Uid, 1, 100);
            //判断充电状态是否正常
            if ((int)BatteryWeb["up_info"]["upower_state"] == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有开启充电！");
            }
            //获取充电个数
            int BatteryWebCount = (int)BatteryWeb["member_total"];
            //获取页数
            int BatteryPages = (int)Math.Ceiling((double)BatteryWebCount / 100);
            //总充电数 翻页用
            int FollowsPage = BatteryWebCount;
            //总天数
            double Days = 0;
            //遍历充电列表
            for (int i = 1; i <= BatteryPages; i++)
            {
                //递减
                FollowsPage -= 100;
                //计算当前页数量
                int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 100 - BatteryWebCount) : 100;
                //第一页只获取数据 并且该接口只在第二次时加载 最大返回100条
                if (i != 1)
                {
                    BatteryWeb = await BiliTools.GetUserBatteryAsync(Uid, i, pPages);
                }
                //列表数量
                JToken BatteryList = BatteryWeb["rank_info"];
                int BatteryListCount = BatteryList.Count();
                for (int j = 0; j < BatteryListCount; j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid",BatteryList[j]["mid"] },
                        {"uname",BatteryList[j]["nickname"] },
                        {"face",BatteryList[j]["avatar"] },
                        {"day",BatteryList[j]["day"] },
                    });
                    Days += (double)BatteryList[j]["day"];
                }
            }
            JToken BatteryAPP = await BiliTools.GetUserBatteryAPPAsync(Uid);
            int BatteryAPPCount = (int)BatteryAPP["list"].Count();
            //如果WEB端没有数据
            if (BatteryWebCount <= 0)
            {
                Sign = "APP";
                //遍历APP
                JToken BatteryAPPList = BatteryAPP["list"];
                for (int i = 0; i < BatteryAPPCount; i++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid",BatteryAPPList[i]["pay_mid"] },
                        {"uname",BatteryAPPList[i]["uname"] },
                        {"face",BatteryAPPList[i]["avatar"] },
                        {"day",string.Empty },
                    });
                }
                if (BatteryAPPCount <= 0)
                {
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户近期暂无充电！");
                }
            }
            else
            {
                //互补
                Sign = "Web & APP";
                //遍历APP
                JToken BatteryAPPList = BatteryAPP["list"];
                //是否存在互补？
                bool pD = false;
                for (int i = 0; i < BatteryAPPCount; i++)
                {
                    ulong pUid = (ulong)BatteryAPPList[i]["pay_mid"];
                    bool isUIdPresent =
                        jArray.Any(item => item["uid"] != null && item["uid"].Value<ulong>() == pUid);
                    if (!isUIdPresent)
                    {
                        jArray.Add(new JObject()
                        {
                            {"uid",BatteryAPPList[i]["pay_mid"] },
                            {"uname",BatteryAPPList[i]["uname"] },
                            {"face",BatteryAPPList[i]["avatar"] },
                            {"day",string.Empty },
                        });
                        pD = true;
                    }
                    Sign = pD ? Sign : "Web";
                }
            }
            Sign += $" - 累计充电 - {basicTools.SplitNumber((double)BatteryAPP["total_count"])}" +
                $" | 当月充电 - {basicTools.SplitNumber((double)BatteryAPP["count"])}" +
                $"{(Days == 0 ? "" : $" | 累计天数 - {basicTools.SplitNumber(Days)}")}";
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success, Sign, Uid);
        }

        /// <summary>
        /// 查关注
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliFollow(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取关注时间列表第一页
            JToken FollowsTime = await BiliTools.GetUserFollowAsync(Uid, 1, 50);
            //锁关注
            if (FollowsTime == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Warn, "用户锁关注！");
            }
            //获取关注列表的第一页
            JToken Follows = await BiliTools.GetUserFollowsAsync(Uid, 1, 50);
            //获取总关注数
            int FollowsCount = (int)FollowsTime["total"];
            //没有关注任何人
            if (FollowsCount == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Warn, "用户未关注任何人！");
            }
            //根据总关注数 获取翻页数
            int FollowsPages = (int)Math.Ceiling((double)FollowsCount / 50);
            //总关注数 翻页用
            int FollowsPage = FollowsCount;
            //开始遍历
            for (int i = 1; i <= FollowsPages; i++)
            {
                //递减
                FollowsPage -= 50;
                //计算当前页数量
                int pPages = FollowsPage < 0 ? Math.Abs((i - 1) * 50 - FollowsCount) : 50;
                //第一页只获取数据 并且该接口只在第二次时加载 最大返回100条
                if (i != 1)
                {
                    Follows = await BiliTools.GetUserFollowsAsync(Uid, i, 50);
                }
                if (i != 1 && i == 2)
                {
                    FollowsTime = await BiliTools.GetUserFollowAsync(Uid, i, 50);
                }
                //当前页数量
                int pG = Follows["list"].Count();
                //遍历数量
                for (int j = 0; j < pG; j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid", Follows["list"][j]["mid"]},
                        {"uname",Follows["list"][j]["uname"] },
                        {"attribute",Follows["list"][j]["attribute"] },
                        {"face",$"https:{Follows["list"][j]["face"]}" },
                        {"mtime",$"{((string)FollowsTime["list"][j]["mid"] == (string)Follows["list"][j]["mid"] ? FollowsTime["list"][j]["mtime"] : 0)}" },
                        {"attestation_display",Follows["list"][j]["attestation_display"] }
                    });
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
        }

        /// <summary>
        /// 查藏品
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliCollections(string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取藏品列表
            JToken PersonalCard = await BiliTools.GetUserCollectionAsync(Uid);
            JToken DerivativeList = PersonalCard?["derivative_list"];
            //是否有藏品？
            if (DerivativeList == null)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有藏品！");
            }
            //遍历藏品
            for (int i = 0; i < DerivativeList.Count(); i++)
            {
                JToken ItemGalleryJump = DerivativeList[i]?["item_gallery_jump"];
                //是否存在藏品组？
                if (ItemGalleryJump == null)
                {
                    if (DerivativeList[i]?["image_list"] != null)
                    {
                        //存在
                        int Igt = DerivativeList[i]["image_list"].Count();
                        //遍历ImageList
                        for (int j = 0; j < Igt; j++)
                        {
                            jArray.Add(new JObject()
                            {
                                {"id", DerivativeList[i]["id"]},
                                {"nft_id", DerivativeList[i]["image_list"][j]["id"]},
                                {"name", DerivativeList[i]["name"]},
                                //发行商
                                {"publisher", ""},
                                {"image",DerivativeList[i]["image_list"][j]["url"] }
                            });
                        }
                    }
                    else
                    {
                        jArray.Add(new JObject()
                        {
                            {"id", DerivativeList[i]["id"]},
                            {"nft_id", 0},
                            {"name", DerivativeList[i]["name"]},
                            //发行商
                            {"publisher", ""},
                            {"image",DerivativeList[i]["image_default"]["url"] }
                        });
                    }
                }
                else
                {
                    //不存在
                    //获取藏品详情
                    JToken UserCollectionList = await BiliTools.GetUserCollectionDetailsAsync(Uid, (string)DerivativeList[i]["id"]);
                    //Cookies失效
                    if (UserCollectionList == null)
                    {
                        return basicTools.SetTrueJArray(null, JObjectCode.Error, "Cookies失效，请替换配置文件中的Cookies！");
                    }
                    for (int j = 0; j < UserCollectionList["nft_list"].Count(); j++)
                    {
                        jArray.Add(new JObject()
                        {
                            {"id", UserCollectionList["nft_list"][j]["serial_number"]},
                            {"nft_id", UserCollectionList["nft_list"][j]["nft_id"]},
                            {"name", UserCollectionList["nft_list"][j]["item_name"]},
                            //发行商
                            {"publisher", UserCollectionList["issuer_name"]},
                            {"image",UserCollectionList["nft_list"][j]["image"] }
                        });
                    }
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success, "成功", Uid);
        }

        /// <summary>
        /// 查粉丝团
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<string> BiliFansMumbersRank(string sign, int max = 450)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //第一次取出必要数据
            JToken FansMumbers = await BiliTools.GettFansMembersAsync(Uid, 1);
            //必要数据 粉丝团总数
            int FansNums = (int)FansMumbers["num"];
            //没有粉丝
            if (FansNums == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Warn, "该用户没有粉丝团成员！");
            }
            //最大限制 30的倍数
            if ((max % 30) != 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, $"限制器错误，不是30的倍数！");
            }
            int FansMax = max;
            //没有页码数 需要计算
            int FansNumFinall = FansNums >= FansMax ? FansMax : FansNums;
            int FansPages = (int)Math.Ceiling((double)FansNumFinall / 30);
            //遍历粉丝团
            for (int i = 1; i <= FansPages; i++)
            {
                if (i != 1)
                {
                    FansMumbers = await BiliTools.GettFansMembersAsync(Uid, i);
                }
                JToken LToken = FansMumbers["item"];
                for (int j = 0; j < LToken.Count(); j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid", LToken[j]["uid"]},
                        {"name",LToken[j]["name"] },
                        {"face",LToken[j]["face"] },
                        {"score",(ulong)LToken[j]["score"] >= 50000000 ?
                        (ulong)LToken[j]["score"] - 50000000 :
                        Math.Ceiling((double)((ulong)LToken[j]["score"] / 100))},
                        {"level",LToken[j]["level"] },
                        {"guard_level",LToken[j]["guard_level"] }
                    });
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success, "成功", $"{Uid}|{FansNums}");
        }

        /// <summary>
        /// 查船员
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="max"></param>
        /// <returns></returns>
        public static async Task<string> BiliCrew(string sign, int max = 450)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //是否有直播间？
            if ((int)PersonalCard?["room_id"] == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有直播间！");
            }
            //开始获取船员信息
            //房间号
            string Roomid = (string)PersonalCard?["room_id"];
            //第一次取出Top3和必要数据
            JToken PersonalCap = await BiliTools.GetUserCapAsync(Roomid, Uid, 1);
            //必要数据 船员总数
            int CapNums = (int)PersonalCap["info"]["num"];
            //最大限制 30的倍数
            if ((max % 30) != 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, $"限制器错误，不是30的倍数！");
            }
            //没有船员
            if (CapNums == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Warn, "该用户没有船员！");
            }
            int CapMax = max;
            //没有页码数 需要计算
            int CapNumFinall = CapNums >= CapMax ? CapMax : CapNums;
            int CapPages = (int)Math.Ceiling((double)CapNumFinall / 30);
            //Top3是否为空？
            if (PersonalCap?["top3"] != null)
            {
                int pLcp = PersonalCap["top3"].Count();
                //遍历三遍即可
                for (int i = 0; i < pLcp; i++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid", PersonalCap["top3"][i]["uid"]},
                        {"uname", PersonalCap["top3"][i]["username"]},
                        {"guard_level",PersonalCap["top3"][i]["guard_level"] },
                        {"medal_level", PersonalCap["top3"][i]["medal_info"]["medal_level"]},
                        {"accompany", PersonalCap["top3"][i]["accompany"] }
                    });
                }
            }
            //遍历剩余列表 从当前页开始遍历到最后
            for (int i = 1; i <= CapPages; i++)
            {
                //如果CapPages为1则不访问API
                if (i != 1)
                {
                    PersonalCap = await BiliTools.GetUserCapAsync(Roomid, Uid, i);
                }
                int pLst = PersonalCap["list"].Count();
                for (int j = 0; j < pLst; j++)
                {
                    jArray.Add(new JObject()
                    {
                        {"uid", PersonalCap["list"][j]["uid"]},
                        {"uname", PersonalCap["list"][j]["username"]},
                        {"guard_level",PersonalCap["list"][j]["guard_level"] },
                        {"medal_level", PersonalCap["list"][j]["medal_info"]["medal_level"]},
                        {"accompany", PersonalCap["list"][j]["accompany"] }
                    });
                }
            }
            return basicTools.SetTrueJArray(jArray, JObjectCode.Success, "成功", $"{Uid}|{CapNums}");
        }

        /// <summary>
        /// 查封禁
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<string> BiliRoomState(string sign)
        {
            BasicTools basicTools = new();
            //获取UID
            string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
            //UID不存在
            if (string.IsNullOrEmpty(Uid))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
            }
            //获取个人房间号信息
            JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
            //房间号
            string Roomid = (string)PersonalCard?["room_id"];
            //是否有直播间？
            if (Convert.ToInt32(Roomid) == 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户没有直播间！");
            }
            //状态数组
            JToken RoomInfo = await BiliTools.GetBannedInfoAsync(Roomid);
            //返回值不为0
            if ((int)RoomInfo["code"] != 0)
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, (string)RoomInfo["msg"]);
            }
            string LockTill = (string)RoomInfo["data"]["lock_till"];
            //判断lock_till
            switch ((string)RoomInfo["data"]["lock_till"])
            {
                case "-2":
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, "该用户直播间被封禁");
                case "0":
                    return basicTools.SetTrueJArray(null, JObjectCode.Success, "该用户直播间正常");
                default:
                    string BannedTime = basicTools.ToDateTime(Convert.ToInt64(LockTill));
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, $"该用户直播间被短期封禁！解封时间 - {BannedTime}");
            }
        }

        /// <summary>
        /// 查牌子
        /// </summary>
        /// <param name="type">类型</param>
        /// <param name="sign">内容</param>
        /// <returns></returns>
        public static async Task<string> BiliFansCard(int type, string sign)
        {
            BasicTools basicTools = new();
            JArray jArray = [];
            //判断类型
            switch (type)
            {
                //UID/名称
                case 0:
                    //获取UID
                    string Uid = await BiliTools.GetTrueBiliUIDAsync(sign);
                    //UID不存在
                    if (string.IsNullOrEmpty(Uid))
                    {
                        return basicTools.SetTrueJArray(null, JObjectCode.Error, "UID错误！");
                    }
                    //获取个人粉丝牌信息
                    JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                    //是否有牌？
                    if (string.IsNullOrEmpty($"{PersonalCard?["medal_name"]}"))
                    {
                        return basicTools.SetTrueJArray(null, JObjectCode.Warn, "该用户没有粉丝牌信息");
                    }
                    //添加信息
                    jArray.Add(new JObject()
                    {
                        {"uid", Uid },
                        {"uname", PersonalCard["info"]["uname"] },
                        {"roomid",PersonalCard["room_id"] },
                        {"medal_name", PersonalCard["medal_name"]}
                    });
                    return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
                //Card名称
                case 1:
                    //模糊查询
                    List<Pais> pais = await MySQLTools.Table.Queryable<Pais>().Where(t => t.Pname.Contains(sign)).ToListAsync();
                    //没有找到
                    if (pais.Count == 0)
                    {
                        return basicTools.SetTrueJArray(null, JObjectCode.Error, "没有找到该粉丝牌信息！");
                    }
                    //遍历粉丝牌
                    pais.ForEach(t =>
                    {
                        jArray.Add(new JObject()
                        {
                            {"uid", t.Uid },
                            {"uname", t.Uname },
                            {"roomid",t.Roomid },
                            {"medal_name", t.Pname}
                        });
                    });
                    return basicTools.SetTrueJArray(jArray, JObjectCode.Success);
                default:
                    return basicTools.SetTrueJArray(null, JObjectCode.Error, "类型错误！ 0 - UID/名称 1 - 粉丝牌");
            }
        }
    }
}
