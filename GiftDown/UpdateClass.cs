using Flurl;
using Flurl.Http;
using Newtonsoft.Json;
using WebApplicationAPI;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.GiftDown
{
    /// <summary>
    /// 上传文件
    /// </summary>
    internal class UpdateClass
    {
        /// <summary>
        /// 礼物地址
        /// </summary>
        private static readonly string GiftsUrl = "https://api.live.bilibili.com/xlive/web-room/v1/giftPanel/giftConfig";

        /// <summary>
        /// 首次启动
        /// </summary>
        public static async Task FirstStartAsync()
        {
            string path = $@"{Config.CurrentDirectory}\Gifts";
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);
            bool isEmpty = !new DirectoryInfo(path).EnumerateFileSystemInfos().Any();
            if (isEmpty)
                await GetGifts();
        }

        /// <summary>
        /// 定时任务
        /// </summary>
        /// <returns></returns>
        public static void GetGiftsTimer()
        {
            GetGifts().Wait();
        }

        /// <summary>
        /// 获取礼物PNG
        /// </summary>
        public static async Task GetGifts()
        {
            try
            {
                //获取数据
                string giftJson = await GiftsUrl
                .WithHeaders(BasicUrl.BiliHeadersReferer("https://live.bilibili.com/"))
                .SetQueryParams(new Dictionary<string, object>()
                {
                    {"platform", "pc"},
                }).GetStringAsync();
#pragma warning disable CS8600 // 将 null 字面量或可能为 null 的值转换为非 null 类型。
                roomGiftList giftData = JsonConvert.DeserializeObject<roomGiftList>(giftJson);
#pragma warning restore CS8600 // 将 null 字面量或可能为 null 的值转换为非 null 类型。
#pragma warning disable CS8602 // 解引用可能出现空引用。
                List[] gift_config = giftData.data.list;
#pragma warning restore CS8602 // 解引用可能出现空引用。
                //文件夹名称
                string filebag_path = $@"{Config.CurrentDirectory}\Gifts";
                //批量下载PNG 扩展礼物
                foreach (var config in gift_config)
                {
                    //名称
                    string gift_name = config.name;
                    //地址
                    string gift_image = config.img_basic;
                    //现役礼物
                    if (config.bag_gift == 0)
                    {
                        //下载到指定文件夹
                        await DownClass.DownloadImageAsync(gift_image, filebag_path, $"{gift_name}.png");
                    }
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info(pX.ToString());
            }
        }
    }
}
