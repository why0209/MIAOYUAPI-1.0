using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.BiliBasic;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// BILI 排行数据
    /// </summary>
    
    [ApiController]
    [Route("api/[controller]")]
    public class BiliRankingController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliRankDelegate();

        /// <summary>
        /// 虚拟分区直播热榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliLiveHot")]
        public async Task<ActionResult> BiliLiveHotAsync(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BiliLiveHost(), "application/json") : 
                await FileResult(BiliRankingClassPic.BiliLiveHost);
        }

        /// <summary>
        /// 视频热榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliVideoHot")]
        public async Task<ActionResult> BiliVideHotAsync(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BilVideoHost(), "application/json") :
                await FileResult(BiliRankingClassPic.BiliVideoValueRank);
        }

        /// <summary>
        /// 超能用户排行榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliLiveFeedingRank")]
        public async Task<ActionResult> BiliLiveFeedingMonthlyRankAsync(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BiliLiveFeedingMonthlyRank(), "application/json") :
                await FileResult(BiliRankingClassPic.BiliLiveFeedingMonthlyRank);
        }

        /// <summary>
        /// 主播舰队排行榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliLiveDailyBoatValueRank")]
        public async Task<ActionResult> BiliLiveDailyBoatValueRank(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BiliLiveDailyBoatValueRank(), "application/json") : 
                await FileResult(BiliRankingClassPic.BiliLiveDailyBoatValueRank);
        }

        /// <summary>
        /// 船员价值排行榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliLiveDailyBoatTacketRank")]
        public async Task<ActionResult> BiliLiveDailyBoatTacketRank(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BiliLiveDailyBoatTacketRank(), "application/json") :
                await FileResult(BiliRankingClassPic.BiliLiveDailyBoatTacketRank);
        }

        /// <summary>
        /// 船员人数排行榜
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliLiveDailyBoatNumberRank")]
        public async Task<ActionResult> BiliLiveDailyBoatNumberRank(bool json)
        {
            return json ? Content(await BiliRankingClassJson.BiliLiveDailyBoatNumberRank(), "application/json") : 
                await FileResult(BiliRankingClassPic.BiliLiveDailyBoatNumberRank);
        }

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="biliDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResult(BiliRankDelegate biliDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await biliDelegate();
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
