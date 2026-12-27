using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.CouldMusic;

namespace WebApplicationAPI.Controllers
{

    /// <summary>
    /// 网易云
    /// </summary>
    
    [ApiController]
    [Route("api/[controller]")]

    public class CloudMusicController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> CouldDelegate(string sign);

        /// <summary>
        /// 扫码登录
        /// </summary>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>

        [HttpGet("CloudQRCodeLogin")]
        public async Task<ActionResult> MenuListAsync(string apikey)
        {
            return await FileResult(apikey, ClouldClassMain.Login);
        }

        /// <summary>
        /// 获取用户信息
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("GetUserData")]
        public async Task<ActionResult> GetUserDataAsync(string sign)
        {
            return await FileResult(sign, ClouldClassMain.GetUserDataAsync);
        }

        /// <summary>
        /// 搜索歌曲列表
        /// </summary>
        /// <param name="songname">歌曲名</param>
        /// <returns></returns>

        [HttpGet("SearchSongsData")]
        public async Task<ActionResult> SearchSongsDataAsync(string songname)
        {
            return await FileResult(songname, ClouldClassMain.SearchSongsDataAsync);
        }

        /// <summary>
        /// 获取歌曲歌词
        /// </summary>
        /// <param name="sign">歌曲ID/歌曲名</param>
        /// <returns></returns>

        [HttpGet("GetSongLyrData")]
        public async Task<ActionResult> GetSongLyrDataAsync(string sign)
        {
            return await FileResult(sign, ClouldClassMain.GetSongLyrDataAsync);
        }

        /// <summary>
        /// 获取歌曲下载地址
        /// </summary>
        /// <param name="sign">歌曲ID/歌曲名</param>
        /// <returns></returns>

        [HttpGet("GetSongDownData")]
        public async Task<ActionResult> GetSongDownDataAsync(string sign)
        {
            return await FileResult(sign, ClouldClassMain.GetSongDownDataAsync);
        }

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="couldDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResult(string sign, CouldDelegate couldDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await couldDelegate(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
