using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using WebApplicationAPI.QQBasic;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// QQ 其他
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    
    public class QQOtherController : ControllerBase
    {
        ///// <summary>
        ///// QQ空间扫码获取Cookies
        ///// </summary>
        ///// <param name="apikey">APIKey秘钥</param>
        ///// <returns></returns>

        //[HttpGet("QQZoneQRCodeLogin")]
        //public async Task<ActionResult> QQZoneQRCodeLogin(string apikey)
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = QQClassPic.QQZoneRCode(apikey);
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        ///// <summary>
        ///// QQVIPCLUB扫码获取Cookies
        ///// </summary>
        ///// <param name="apikey">APIKey秘钥</param>
        ///// <returns></returns>

        //[HttpGet("QQVipQRCodeLogin")]
        //public async Task<ActionResult> QQVipQRCodeLogin(string apikey)
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = QQClassPic.QQVipRCode(apikey);
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        ///// <summary>
        ///// QQ空间刷新Cookies
        ///// </summary>
        ///// <param name="apikey">APIKey秘钥</param>
        ///// <returns></returns>

        //[HttpGet("QQZoneRefeshCookies")]
        //public async Task<ActionResult> QQZoneRefeshCookiesAsync(string apikey)
        //{
        //    return Content(await QQClassJson.QQZoneRefeshCookiesAsync(apikey), "application/json");
        //}

        ///// <summary>
        ///// QQVIPCLUB刷新Cookies
        ///// </summary>
        ///// <param name="apikey">APIKey秘钥</param>
        ///// <returns></returns>

        //[HttpGet("QQVipRefeshCookies")]
        //public async Task<ActionResult> QQVipRefeshCookiesAsync(string apikey)
        //{
        //    return Content(await QQClassJson.QQVipRefeshCookiesAsync(apikey), "application/json");
        //}

        ///// <summary>
        ///// 获取QQVIP信息
        ///// </summary>
        ///// <param name="sign">QQ号</param>
        ///// <returns></returns>

        //[HttpGet("QQVipInfo")]
        //public async Task<ActionResult> QQVipInfoAsync(string sign)
        //{
        //    return Content(await QQClassJson.GetQQVipInfo(sign), "application/json");
        //}

        ///// <summary>
        ///// 获取QQ名称
        ///// </summary>
        ///// <param name="sign">QQ号</param>
        ///// <returns></returns>

        //[HttpGet("QQInfo")]
        //public async Task<ActionResult> QQInfoAsync(string sign)
        //{
        //    return Content(await QQClassJson.GetQQInfo(sign), "application/json");
        //}
    }
}
