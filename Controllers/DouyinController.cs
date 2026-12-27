using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.Douyin;

namespace WebApplicationAPI.Controllers
{

    /// <summary>
    /// 抖音
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class DouyinController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> DouyinDelegate(string sign);

        ///// <summary>
        ///// 扫码登录
        ///// </summary>
        ///// <param name="apikey">APIKey秘钥</param>
        ///// <returns></returns>
        //[HttpGet("DouyinQRCode")]
        //public async Task<ActionResult> DouyinQRAsync(string apikey)
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = DouyinLoginClass.DouyinQRCode(apikey);
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        /// <summary>
        /// 抖音解析
        /// </summary>
        /// <param name="sign">内容</param>
        /// <returns></returns>

        [HttpGet("DouyinHybrid")]
        [HttpPost("DouyinHybrid")]
        public async Task<ActionResult> MenuListAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await DouyinVideoClass.GetDouyinHybrid(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        ///// <summary>
        ///// 添加到监听列表
        ///// </summary>
        ///// <param name="data">直播间完整链接</param>
        ///// <returns></returns>
        //[HttpGet("AddTolisteningList")]
        //public async Task<ActionResult> AddTolisteningListAsync(string data)
        //{
        //    return await FileResult(data, LivingDataPicClass.AddTolisteningList);
        //}

        ///// <summary>
        ///// 从监听列表中移除
        ///// </summary>
        ///// <param name="data">房间号/房间号链接/个人主页链接/个人主页/名称</param>
        ///// <returns></returns>
        //[HttpGet("RemoveFormlisteningList")]
        //public async Task<ActionResult> RemoveFormlisteningListAsync(string data)
        //{
        //    return await FileResult(data, LivingDataPicClass.RemoveFormlisteningList);
        //}

        ///// <summary>
        ///// 获取当前直播场次图表数据
        ///// </summary>
        ///// <param name="data">房间号/房间号链接/个人主页链接/个人主页/名称</param>
        ///// <returns></returns>
        //[HttpGet("DouyinLiveChartsAsync")]
        //public async Task<ActionResult> DouyinLiveChartsAsync(string data)
        //{
        //    return await FileResult(data, LivingDataPicClass.GetChartsBackGround);
        //}

        ///// <summary>
        ///// 获取直播状态列表
        ///// </summary>
        ///// <returns></returns>
        //[HttpGet("GetLiveState")]
        //public async Task<ActionResult> GetLiveStateListAsync()
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = await LivingDataPicClass.GetLiveState();
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        ///// <summary>
        ///// 获取用户直播场次列表
        ///// </summary>
        ///// <param name="sign">房间号/房间号链接/个人主页链接/个人主页/名称</param>
        ///// <param name="max">获取的最大场次数量</param>
        ///// <returns></returns>
        //[HttpGet("DouyinLiveList")]
        //public async Task<ActionResult> GetDouyinLiveList(string sign, int max = 50)
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = await LivingDataPicClass.GetDouyinLiveList(sign, max);
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        ///// <summary>
        ///// 测试用
        ///// </summary>
        
        //[HttpGet("DouyinTest")]
        //public void GetDouyinTest()
        //{
        //    TestClass.Test();
        //}

        /// <summary>
        /// 返回图片类型
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="douyinDelegate"></param>
        /// <returns></returns>
        private async Task<ActionResult> FileResult(string sign, DouyinDelegate douyinDelegate)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await douyinDelegate(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
