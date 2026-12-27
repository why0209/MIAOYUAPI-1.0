
namespace WebApplicationAPI.Request
{
    /// <summary>
    /// 网址基类
    /// </summary>
    public class BasicUrl
    {
        /// <summary>
        /// BILI基地址
        /// </summary>
        private static string BasicBiliAPI { get; } = $"{Config.PHPProxy}https://api.bilibili.com";

        /// <summary>
        /// BILI直播基地址
        /// </summary>
        private static string LiveBiliAPI { get; } = $"{Config.PHPProxy}https://api.live.bilibili.com";

        /// <summary>
        /// BILI动态基地址
        /// </summary>
        private static string BiliDynamicAPI { get; } = $"{Config.PHPProxy}https://api.vc.bilibili.com";

        /// <summary>
        /// BILI账户基地址
        /// </summary>
        private static string AccountBiliAPI { get; } = $"{Config.PHPProxy}https://account.bilibili.com";

        /// <summary>
        /// BILI藏品基地址
        /// </summary>
        private static string CollectionAPI { get; } = $"{Config.PHPProxy}https://baselabs.bilibili.com";

        /// <summary>
        /// BILI APP基地址
        /// </summary>
        private static string BiliAPPAPI { get; } = $"{Config.PHPProxy}https://app.bilibili.com";

        /// <summary>
        /// BILI GAME H5基地址
        /// </summary>
        private static string BiliHTMLAPIH5 { get; } = $"{Config.PHPProxy}https://line3-h5-mobile-api.biligame.com";

        /// <summary>
        /// BILI 登录基地址
        /// </summary>
        private static string BiliLogin { get; } = $"https://passport.bilibili.com";

        /// <summary>
        /// 网易云 登录基地址
        /// </summary>
        private static string ClouldMusicLogin { get; } = Deployment.Value("MusicUrl");

        /// <summary>
        /// 抖音 解析基地址
        /// </summary>
        private static string DouyinRestAPI { get; } = Deployment.Value("DouyinUrl");

        /// <summary>
        /// 抖音 备份解析基地址
        /// </summary>
        private static string DouyinRestBFAPI { get; } = Deployment.Value("DouyinBackupUrl");

        /// <summary>
        /// 抖音 付费解析基地址 2
        /// </summary>
        private static string DouyinRestPriceAPI2 { get; } = Deployment.Value("GatewayUrl");

        /// <summary>
        /// 短链接口
        /// </summary>
        public static string DouyinRestShortAPI { get; } = Deployment.Value("ShortUrl");

        /// <summary>
        /// 抖音 基地址
        /// </summary>
        public static string DouyinRest { get; } = $"https://douyin.com";

        /// <summary>
        /// 抖音LIVE 基地址
        /// </summary>
        private static string DouyinLive { get; } = $"https://live.douyin.com";

        /// <summary>
        /// 粉丝牌更新/新增 基地址
        /// </summary>
        private static string UFansPai { get; } = $"{Config.PHPProxy}{Deployment.Value("GatewayUrl")}/medal.php?type=";

        /// <summary>
        /// BILI 客户端APP秘钥
        /// </summary>
        public static string BiliAppSecret => Deployment.Required("BiliAppSecret");

        /// <summary>
        /// 网易云音乐请求头
        /// </summary>
        public static IDictionary<string, object> CouldHeaders = new Dictionary<string, object>();

        /// <summary>
        /// BILI请求头
        /// </summary>
        public static IDictionary<string, object> BiliHeaders = new Dictionary<string, object>()
        {
            {"Accept","application/json, text/plain, */*" },
            //{"Accept-Encoding","gzip, deflate, br" },
            {"Accept-Language","zh-CN,zh;q=0.9,en;q=0.8" },
            {"Origin","https://www.bilibili.com" },
            {"Referer","https://www.bilibili.com/" },
            {"Sec-Ch-Ua","\"Google Chrome\";v=\"130\", \"Chromium\";v=\"130\", \"Not?A_Brand\";v=\"24\"" },
            {"Sec-Ch-Ua-Mobile","?0" },
            {"Sec-Ch-Ua-Platform","Windows" },
            {"Sec-Fetch-Dest","empty" },
            {"Sec-Fetch-Mode","cors" },
            {"Sec-Fetch-Site","same-site" },
            {"User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36" }
        };

        /// <summary>
        /// 默认请求头
        /// </summary>
        public static Dictionary<string, string> UserAgentHeaders = new()
        {
            {"User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36" }
        };

        /// <summary>
        /// 个人主页
        /// </summary>
        public static string PersonCard { get; } = $"{BasicBiliAPI}/x/web-interface/card";

        /// <summary>
        /// 获取Wrid秘钥
        /// </summary>
        public static string GetWbiKey { get; } = $"{BasicBiliAPI}/x/web-interface/nav";

        /// <summary>
        /// 个人主页视频
        /// </summary>
        public static string SpaceVideos { get; } = $"{BasicBiliAPI}/x/space/wbi/arc/search";

        /// <summary>
        /// 个人主页信息
        /// </summary>
        public static string SpaceUser { get; } = $"{BasicBiliAPI}/x/web-interface/card";

        /// <summary>
        /// 新版个人主页信息
        /// </summary>
        public static string NewSpaceUser { get; } = $"{BasicBiliAPI}/x/space/wbi/acc/info";

        /// <summary>
        /// 模糊查找
        /// </summary>
        public static string SearchPerson { get; } = $"{BasicBiliAPI}/x/web-interface/search/type";

        /// <summary>
        /// 粉丝牌查询
        /// </summary>
        public static string FansPai { get; } = $"{LiveBiliAPI}/xlive/web-ucenter/user/MedalWall";

        /// <summary>
        /// 个人粉丝牌查询
        /// </summary>
        public static string FanPai { get; } = $"{LiveBiliAPI}/live_user/v1/Master/info";

        /// <summary>
        /// 舰长信息
        /// </summary>
        public static string UserCapData { get; } = $"{LiveBiliAPI}/xlive/web-room/v1/index/getInfoByRoom";

        /// <summary>
        /// 用户关注列表
        /// </summary>
        public static string UserAttentionsList { get; } = $"{AccountBiliAPI}/api/member/getCardByMid";

        /// <summary>
        /// 船员列表
        /// </summary>
        public static string UserCapList { get; } = $"{LiveBiliAPI}/xlive/app-room/v2/guardTab/topList";

        /// <summary>
        /// 藏品列表
        /// </summary>
        public static string UserCollection { get; } = $"{BasicBiliAPI}/x/vas/digital_derivative/list";

        /// <summary>
        /// 藏品详情
        /// </summary>
        public static string UserCollectionDetails { get; } = $"{CollectionAPI}/x/gallery/nft/collect/user/list";

        /// <summary>
        /// 查房管
        /// </summary>
        public static string UserAnchors { get; } = $"{LiveBiliAPI}/xlive/web-room/v1/roomAdmin/get_by_room";

        /// <summary>
        /// 查粉丝团
        /// </summary>
        public static string UserFansMembers { get; } = $"{LiveBiliAPI}/xlive/general-interface/v1/rank/getFansMembersRank";

        /// <summary>
        /// 查装扮
        /// </summary>
        public static string UserDressUp { get; } = $"{BiliAPPAPI}/x/v2/space/garb/list";

        /// <summary>
        /// 查关注（关注时间）
        /// </summary>
        public static string UserFollow { get; } = $"{BasicBiliAPI}/x/relation/followings";

        /// <summary>
        /// 查关注
        /// </summary>
        public static string UserFollows { get; } = $"{BiliHTMLAPIH5}/game/center/h5/user/relationship/following_list";

        /// <summary>
        /// 查充电 WEB
        /// </summary>
        public static string UserBattery { get; } = $"{BasicBiliAPI}/x/upower/up/member/rank/v2";

        /// <summary>
        /// 查充电 APP
        /// </summary>
        public static string UserBatteryAPP { get; } = $"{BasicBiliAPI}/x/ugcpay-rank/v1/elec/month/up";

        /// <summary>
        /// VTB列表
        /// </summary>
        public static string VtbsMoeList { get; } = $"{Config.PHPProxy}{Deployment.Value("GatewayUrl")}/vtbs.php";

        /// <summary>
        /// 粉丝牌更新地址
        /// </summary>
        public static string FansUpdateUrl = $"{UFansPai}update";

        /// <summary>
        /// 粉丝牌新增地址
        /// </summary>
        public static string FansNewUrl = $"{UFansPai}new";

        /// <summary>
        /// 虚拟分区直播热榜地址
        /// </summary>
        public static string LiveHot = $"{LiveBiliAPI}/xlive/web-interface/v1/second/getList";

        /// <summary>
        /// 超能用户排行地址
        /// </summary>
        public static string LiveHotFeedingMonthlyRank = $"{LiveBiliAPI}/xlive/general-interface/v1/rank/getFeedingMonthlyRank";

        /// <summary>
        /// 主播舰队/船员价值/船员人数排行地址
        /// </summary>
        public static string LiveHotDailyRank = $"{LiveBiliAPI}/xlive/general-interface/v1/guard/DailyRank";

        /// <summary>
        /// 房间状态
        /// </summary>
        public static string BannedRoomInfo = $"{LiveBiliAPI}/room/v1/Room/getBannedInfo";

        /// <summary>
        /// 房间状态
        /// </summary>
        public static string RoomState = $"{LiveBiliAPI}/room/v1/Room/room_init";

        /// <summary>
        /// 解析BV/AV
        /// </summary>
        public static string AnalysisBvOrAv = $"{BasicBiliAPI}/x/web-interface/view";

        /// <summary>
        /// 视频热榜
        /// </summary>
        public static string VideoHot = $"{BasicBiliAPI}/x/web-interface/ranking/v2?rid=0&type=all";

        /// <summary>
        /// 番剧更新列表
        /// </summary>
        public static string AnimeUpdates = $"{BasicBiliAPI}/pgc/web/timeline";

        /// <summary>
        /// BILI 批量获取直播状态 基地址
        /// </summary>
        public static string BiliGetStatus { get; } = $"{LiveBiliAPI}/room/v1/Room/get_status_info_by_uids";

        /// <summary>
        /// BILI 直播Token
        /// </summary>
        public static string BiliGetLiveToken { get; } = $"{LiveBiliAPI}/xlive/web-room/v1/index/getDanmuInfo";

        /// <summary>
        /// 申请二维码(web端)
        /// </summary>
        public static string QRCodeLogin = $"{BiliLogin}/x/passport-login/web/qrcode/generate";

        /// <summary>
        /// 扫码登录(web端)
        /// </summary>
        public static string QRCodePoll = $"{BiliLogin}/x/passport-login/web/qrcode/poll";

        /// <summary>
        /// AI视频总结
        /// </summary>

        public static string VideoAI = $"{BasicBiliAPI}/x/web-interface/view/conclusion/get";

        /// <summary>
        /// 视频直连解析
        /// </summary>

        public static string VideoUrl = $"{BasicBiliAPI}/x/player/wbi/playurl";

        /// <summary>
        /// 获取动态信息ID
        /// </summary>

        public static string BiliDynamicID = $"{BiliDynamicAPI}/dynamic_svr/v1/dynamic_svr/space_history";

        /// <summary>
        /// 批量查用户信息
        /// </summary>

        public static string UserBiliDynamicList = $"{BiliDynamicAPI}/account/v1/user/cards";

        /// <summary>
        /// 获取QR KEY
        /// </summary>

        public static string GetClouldMusicQRKey = $"{ClouldMusicLogin}/login/qr/key";

        /// <summary>
        /// 根据Nick获取Uid
        /// </summary>

        public static string GetClouldUserUid = $"{ClouldMusicLogin}/get/userids";

        /// <summary>
        /// 根据Uid获取用户信息
        /// </summary>

        public static string GetClouldUserData = $"{ClouldMusicLogin}/user/detail";

        /// <summary>
        /// 根据Uid获取绑定信息
        /// </summary>

        public static string GetClouldUserBand = $"{ClouldMusicLogin}/user/binding";

        /// <summary>
        /// 获取搜索列表
        /// </summary>

        public static string GetSongsList = $"{ClouldMusicLogin}/search";

        /// <summary>
        /// 获取歌词
        /// </summary>

        public static string GetSongLyric = $"{ClouldMusicLogin}/lyric";

        /// <summary>
        /// 获取歌曲详情
        /// </summary>

        public static string GetSongData = $"{ClouldMusicLogin}/song/detail";

        /// <summary>
        /// 获取歌曲下载地址
        /// </summary>

        public static string GetSongDownData = $"{ClouldMusicLogin}/song/download/url";

        /// <summary>
        /// 获取QR 二维码
        /// </summary>

        public static string GetClouldMusicQR = $"{ClouldMusicLogin}/login/qr/create";

        /// <summary>
        /// 校验QR 二维码
        /// </summary>

        public static string CheckClouldMusicQR = $"{ClouldMusicLogin}/login/qr/check";

        /// <summary>
        /// 抖音混合数据接口
        /// </summary>

        public static string DouyinRestHybrid = $"{DouyinRestAPI}/api/hybrid/video_data";

        /// <summary>
        /// 抖音混合数据接口(备份)
        /// </summary>

        public static string DouyinRestBFHybrid = $"{DouyinRestBFAPI}/api/hybrid/video_data";

        /// <summary>
        /// 抖音混合数据接口(自写)
        /// </summary>

        public static string DouyinGatewayEndpoint
        {
            get
            {
                return $"{DouyinRestPriceAPI2}/douyin/douyin.php";
            }
        }

        /// <summary>
        /// BILI 批量获取直播状态 基地址（带房间号）
        /// </summary>
        public static string BiliGetStatusWithRoomid { get; } = $"{LiveBiliAPI}/room/v2/Room/get_by_ids";

        /// <summary>
        /// 小红书混合数据接口(共用)
        /// </summary>

        public static string RedBookRestHybrid = Deployment.Value("RedBookUrl");

        /// <summary>
        /// 抖音个人信息数据
        /// </summary>

        public static string DouyinPerson = $"{DouyinRestAPI}/api/douyin/web/handler_user_profile";

        /// <summary>
        /// 抖音直播信息数据
        /// </summary>




        public static string DouyinLiveData = $"{DouyinRestAPI}/api/douyin/web/fetch_user_live_videos_by_room_id";

        /// <summary>
        /// 抖音直播信息数据（备份）
        /// </summary>
        public static string DouyinLiveBFData = $"{DouyinRestBFAPI}/api/douyin/web/fetch_user_live_videos_by_room_id";

        /// <summary>
        /// 抖音房间状态
        /// </summary>

        public static string DouyinRoomState = $"{DouyinLive}/webcast/room/web/enter/";

        /// <summary>
        /// 查土豪/陪伴榜单
        /// </summary>

        public static string LiveVulgarTycoon = $"{LiveBiliAPI}/xlive/fuxi-interface/RankingController/getRanking";


        /// <summary>
        /// 批量获取用户信息
        /// </summary>

        public static string LiveUserMessgae = $"{LiveBiliAPI}/xlive/fuxi-interface/UserService/getUserInfo";


        /// <summary>
        /// 获取视频图片分享接口
        /// </summary>

        public static string ShareVideoPic = $"{BasicBiliAPI}/x/share/placard";

        /// <summary>
        /// 全站庆会信息
        /// </summary>

        public static string LivePartyData = $"{LiveBiliAPI}/xlive/general-interface/v2/party/square";

        /// <summary>
        /// BILI请求头 自定义来源
        /// </summary>
        /// <param name="referer"></param>
        /// <returns></returns>
        public static IDictionary<string, object> BiliHeadersReferer(string referer)
        {
            return new Dictionary<string, object>()
            {
                {"Accept","application/json, text/plain, */*" },
                {"Accept-Language","zh-CN,zh;q=0.9,en;q=0.8" },
                {"Origin",$"{referer}" },
                {"Referer",$"{referer}/" },
                {"Sec-Ch-Ua","\"Google Chrome\";v=\"130\", \"Chromium\";v=\"130\", \"Not?A_Brand\";v=\"24\"" },
                {"Sec-Ch-Ua-Mobile","?0" },
                {"Sec-Ch-Ua-Platform","Windows" },
                {"Sec-Fetch-Dest","empty" },
                {"Sec-Fetch-Mode","cors" },
                {"Sec-Fetch-Site","same-site" },
                {"User-Agent","Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36" }
            };
        }
    }
}
