using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using WebApplicationAPI.MenuBasic;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// YU API 菜单
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class MenuController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliDelegate();

        /// <summary>
        /// 菜单
        /// </summary>
        /// <param name="json"></param>
        /// <returns></returns>

        [HttpGet("MenuList")]
        public async Task<ActionResult> MenuListAsync(bool json)
        {
            return json? Content(MenuJson.MenuList(), "application/json") : await FileResultAsync(MenuPic.MenuListAsync);
        }

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="biliDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResultAsync(BiliDelegate biliDelegate)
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
