using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.RedBook;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// 小红书
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class RedBookController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> DouyinDelegate(string sign);

        /// <summary>
        /// 小红书解析
        /// </summary>
        /// <param name="sign">内容</param>
        /// <returns></returns>

        [HttpGet("RedBookHybrid")]
        [HttpPost("RedBookHybrid")]
        public async Task<ActionResult> MenuListAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await RedBookVideoClass.GetRedBookHybrid(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
