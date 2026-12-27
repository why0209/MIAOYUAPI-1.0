using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// BILI 直播详查
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class BiliLiveEChartsController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliDelegate(string sign);

        /// <summary>
        /// 金额详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("Price")]
        public async Task<ActionResult> PriceAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetPriceECharts(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 粉丝详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("Fans")]
        public async Task<ActionResult> FansAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetFansECharts(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 持续时间详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("Hours")]
        public async Task<ActionResult> HoursAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetHoursECharts(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 弹幕数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("BarrageCount")]
        public async Task<ActionResult> DMCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "dm", "BARRAGE", "弹幕");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 礼物数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("GiftCount")]
        public async Task<ActionResult> GiftCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "gift", "GIFT", "礼物");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 入场数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("AdmissionCount")]
        public async Task<ActionResult> RCCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "rc", "ADMISSION", "入场");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 互动数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("InteractionCount")]
        public async Task<ActionResult> HDCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "hd", "INTERACTION", "互动");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 看过数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("WatchedCount")]
        public async Task<ActionResult> KGCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "kg", "WATCHED", "看过");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 在线数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("OnlineCount")]
        public async Task<ActionResult> ZXCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "zx", "ONLINE", "在线");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 超级弹幕数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("SuperChatCount")]
        public async Task<ActionResult> SCCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "sc", "SUPERCHAT", "超级弹幕");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 粉丝团数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("FansClubCount")]
        public async Task<ActionResult> FCCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "fst", "CLUB", "粉丝团");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 点赞数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("ClickCount")]
        public async Task<ActionResult> DZCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "dz", "CLICK", "点赞");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 舰队数量详查图表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("CapCount")]
        public async Task<ActionResult> CapCountAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingEChartsDataPicClass.GetCountECharts(sign, "jd", "CAP", "舰队");
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
