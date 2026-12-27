using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.BiliBasic;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// BILI 其他
    /// </summary>
    
    [ApiController]
    [Route("api/[controller]")]
    public class BiliOtherController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliDelegate(string sign);


        /// <summary>
        /// 视频解析
        /// </summary>
        /// <param name="data">内容</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>
        [HttpPost("BiliAnalysisVideo")]
        [HttpGet("BiliAnalysisVideo")]
        public async Task<ActionResult> BiliAnalysisVideoAsync(string data,bool json)
        {
            return json ? Content(await BiliOtherClassJson.BiliAnalysisVideo(data), "application/json") :
                await FileResult(data, BiliOtherClassPic.BiliAnalysisVideo);
        }

        /// <summary>
        /// 视频分享图片
        /// </summary>
        /// <param name="data">内容</param>
        /// <returns></returns>
        [HttpPost("BiliShareVideo")]
        [HttpGet("BiliShareVideo")]
        public async Task<ActionResult> BiliShareVideoAsync(string data)
        {
            return await FileResult(data, BiliOtherClassPic.BiliShareVideo);
        }

        /// <summary>
        /// WRID解析
        /// </summary>
        /// <param name="data">内容</param>
        /// <returns></returns>

        [HttpGet("BiliGetWridUrlData")]
        public async Task<ActionResult> BiliGetWridUrlDataAsync(string data)
        {
            return Content(await BiliOtherClassJson.BiliGetWridUrlData(data), "application/json");
        }

        /// <summary>
        /// 每日番剧
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliAnimeUpdates")]
        public async Task<ActionResult> BiliAnimeUpdatesAsync(bool json)
        {
            if (json)
            {
                return Content(await BiliOtherClassJson.BiliAnimeUpdates(), "application/json");
            }
            else 
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await BiliOtherClassPic.BiliAnimeUpdates();
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 扫码登录
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>

        [HttpGet("BiliQRCodeLogin")]
        public async Task<ActionResult> BiliAnalysisVideoAsync(string apikey)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = BiliOtherClassPic.BiliQRCode(apikey);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 刷新Cookies
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>

        [HttpGet("BiliRefeshCookies")]
        public async Task<ActionResult> BiliRefeshCookiesAsync(string apikey)
        {
            return Content(await BiliOtherClassJson.BiliRefeshCookiesAsync(apikey), "application/json");
        }

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="biliDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResult(string sign, BiliDelegate biliDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await biliDelegate(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }


        /// <summary>
        /// 临时用户主页
        /// </summary>
        /// <param name="mid">用户UID</param>
        /// <returns></returns>

        [HttpGet("UserSpace")]
        public async Task<ActionResult> BiliUserSpace(string mid)
        {
            return Content(await BiliTools.GetNewSpaceUserInfo(mid), "application/json");
        }
    }
}
