using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.SystemInfo;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// 系统信息
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]
    public class SystemInfoController : ControllerBase
    {
        /// <summary>
        /// 获取MySQL状态
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>

        [HttpGet("GetMySQLState")]
        public ActionResult GetMySQLStateAsync(string apikey)
        {
            return Content(SystemInfoJsonClass.GetMySQLStateAsync(apikey), "text/plain; charset=utf-8");
        }

        /// <summary>
        /// 获取状态
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <param name="json">是否JSON</param>
        /// <param name="botqq">BOT QQ号码</param>
        /// <param name="botname">BOT 名称</param>
        /// <param name="botversion">BOT 所属框架</param>
        /// <param name="charts">多服务器的图表数据地址 使用|分割</param>
        /// <returns></returns>

        [HttpGet("GetSystemInfo")]
        public async Task<ActionResult> GetSystemInfoAsync(string apikey, bool json, string botqq = "0", string botname = "Bot", string botversion = "DDBOT 版本：1.1.4（自编译版）",string charts = "")
        {
            if (json)
            {
                return await Task.Run(() =>
                {
                    return Content(SystemInfoJsonClass.GetSystemInfoAsync(apikey), "application/json");
                });
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await SystemInfoPicClass.SystemInfoPicAsync(apikey, botqq, botname, botversion, charts);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }
    }
}
