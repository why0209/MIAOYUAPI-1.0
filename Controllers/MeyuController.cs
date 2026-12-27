using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using Microsoft.AspNetCore.Mvc;
using WebApplicationAPI.MeyuBasic;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// MEYU B站图片
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]

    public class MeyuController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> MeyuiDelegate();

        /// <summary>
        /// 委托
        /// </summary>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> MeyuiDelegateRedom(bool sign);

        /// <summary>
        /// 图库随机
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <param name="sign">是否开启标识</param>
        /// <returns></returns>

        [HttpGet("MeyuPicturesRedom")]
        public async Task<ActionResult> MeyuPicturesRedomAsync(bool json, bool sign)
        {
            return json ? Content(await MeyuJson.MeyuPicturesRedomAsync(), "application/json") :
                await FileResultRedom(sign, MeyuPic.MeyuPicturesRedomAsync);
        }


        /// <summary>
        /// 图库总数
        /// </summary>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("MeyuPicturesCount")]
        public async Task<ActionResult> MeyuPicturesCountAsync(bool json)
        {
            return json ?
                Content(await MeyuJson.MeyuPicturesCountAsync(), "application/json") :
                await FileResult(MeyuPic.MeyuPicturesCountAsync);
        }

        /// <summary>
        /// 图库更新
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>

        [HttpGet("MeyuPicturesUpdate")]
        public ActionResult MeyuPicturesUpdate(string apikey)
        {
            return Content(MeyuJson.MeyuPicturesUpdate(apikey), "application/json");
        }

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="biliDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResult(MeyuiDelegate biliDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await biliDelegate();
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 返回图片类型（随机）
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="biliDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResultRedom(bool sign, MeyuiDelegateRedom biliDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await biliDelegate(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
