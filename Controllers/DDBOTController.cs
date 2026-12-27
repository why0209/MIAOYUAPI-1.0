using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.DDBOT;
using Newtonsoft.Json.Linq;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// 抖音
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class DDBOTController : ControllerBase
    {
        /// <summary>
        /// DDBOT 订阅列表
        /// </summary>
        /// <param name="form">JSON</param>
        /// <returns></returns>

        [HttpPost("List")]
        public async Task<ActionResult> ListAsync([FromBody] dynamic form)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await BOTPicClass.ListAsync(form.ToString());
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// DDBOT 自定义绘图
        /// </summary>
        /// <param name="form">JSON</param>
        /// <returns></returns>

        [HttpPost("Auto")]
        public async Task<ActionResult> AutoAsync([FromBody] dynamic form)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await BOTAutoPicClass.DefImage(form.ToString());
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
