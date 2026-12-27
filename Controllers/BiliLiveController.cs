using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// BILI 直播
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class BiliLiveController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliDelegate(string sign);


        ///// <summary>
        ///// 获取图表数据
        ///// </summary>
        ///// <param name="sign"></param>
        ///// <returns></returns>
        //[HttpGet("GetChartDataAsync")]
        //public async Task<ActionResult> GetChartDataAsync(ulong sign) 
        //{
        //    return Content(await LivingDataJsonClass.GetChartData(sign), "application/json");
        //}

        /// <summary>
        /// 添加到监听列表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("AddTolisteningList")]
        public async Task<ActionResult> AddTolisteningListAsync(string sign, bool json)
        {
            if (json)
            {
                return Content(await LivingDataJsonClass.AddTolisteningList(sign), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await LivingDataPicClass.AddTolisteningList(sign);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 从监听列表中移除
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("RemoveFormlisteningList")]
        public async Task<ActionResult> RemoveFormlisteningListAsync(string sign, bool json)
        {
            if (json)
            {
                return Content(await LivingDataJsonClass.RemoveFormlisteningList(sign), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await LivingDataPicClass.RemoveFormlisteningList(sign);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        ///// <summary>
        ///// 获取场次信息
        ///// </summary>
        ///// <param name="sign">用户ID</param>
        ///// <param name="max"></param>
        ///// <returns></returns>

        //[HttpGet("GetObtainSession")]
        //public async Task<ActionResult> GetObtainSessionAsync(ulong sign, int max)
        //{
        //    return Content(await LivingDataJsonClass.GetObtainSession(sign, max), "application/json");
        //}

        ///// <summary>
        ///// 获取图标内容数据
        ///// </summary>
        ///// <param name="sign">用户ID</param>
        ///// <returns></returns>

        //[HttpGet("GetChartData")]
        //public async Task<ActionResult> GetChartDataAsync(ulong sign)
        //{
        //    return Content(await LivingDataJsonClass.GetChartData(sign), "application/json");
        //}


        ///// <summary>
        ///// 获取频次数据
        ///// </summary>
        ///// <param name="sign"></param>
        ///// <param name="ifLive"></param>
        ///// <returns></returns>

        //[HttpGet("GetFrequency")]
        //public async Task<ActionResult> GetFrequencyAsync(string sign,bool ifLive = true)
        //{
        //    return Content(await LivingDataJsonClass.GetFrequency(sign, ifLive), "application/json");
        //}

        /// <summary>
        /// 获取当前直播场次图表数据
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>

        [HttpGet("BiliLiveCharts")]
        public async Task<ActionResult> BiliLiveChartsAsync(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetChartsBackGround(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取直播切断记录
        /// </summary>
        /// <param name="sign">用户UID</param>
        /// <returns></returns>
        [HttpGet("GetUserCutOff")]
        public async Task<ActionResult> UserCutOffList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserOffWarrningList(sign, 3);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取直播BAN记录
        /// </summary>
        /// <param name="sign">用户UID</param>
        /// <returns></returns>
        [HttpGet("GetUserBanned")]
        public async Task<ActionResult> UserBannedList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserBanList(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取直播警告记录
        /// </summary>
        /// <param name="sign">用户UID</param>
        /// <returns></returns>
        [HttpGet("GetUserWarrning")]
        public async Task<ActionResult> UserWarrningList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserOffWarrningList(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取直播红包记录
        /// </summary>
        /// <param name="sign">用户UID</param>
        /// <returns></returns>
        [HttpGet("GetRedRecord")]
        public async Task<ActionResult> UserRedRecordList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserRedRecordList(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        ///// <summary>
        ///// 获取所有直播图表数据
        ///// </summary>
        ///// <param name="sign">用户ID</param>
        ///// <returns></returns>
        //[HttpGet("BiliAllLiveCharts")]
        //public async Task<ActionResult> BiliAllLiveCharts(string sign)
        //{
        //    using MemoryStream pMs = new();
        //    Image<Rgba32> image = await LivingDataPicClass.GetAllChartsBackGround(sign);
        //    await image.SaveAsPngAsync(pMs);
        //    image?.Dispose();
        //    image = null;
        //    return File(pMs.ToArray(), "image/png");
        //}

        /// <summary>
        /// 获取用户直播场次列表
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="max">获取的最大场次数量</param>
        /// <returns></returns>
        [HttpGet("BiliLiveList")]
        public async Task<ActionResult> GetBiliLiveList(string sign, int max = 50)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBiliLiveList(sign, max);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取直播状态列表
        /// </summary>
        /// <param name="json"></param>
        /// <param name="uids">优先展示用户ID</param>
        /// <returns></returns>

        [HttpGet("GetLiveState")]
        public async Task<ActionResult> GetLiveStateListAsync(bool json, string uids = "")
        {
            if (json)
            {
                return Content(await LivingDataJsonClass.GetLiveStateList(), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await LivingDataPicClass.GetLiveState(uids);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 获取全部直播状态列表
        /// </summary>
        /// <returns></returns>

        [HttpGet("GetAllLiveState")]
        public async Task<ActionResult> GetAllLiveStateListAsync()
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetAllLiveState();
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取全区直播活动列表
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetAllPartyState")]
        public async Task<ActionResult> GetAllPartyListAsync()
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetPartyLiveState();
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒排行
        /// </summary>
        /// <param name="sign">默认为0 全查询;用户ID</param>
        /// <param name="type">
        /// 空 盲盒金额 - 升序
        /// 1,盲盒金额 - 升序
        /// 2,盲盒盈亏比 - 降序
        /// 3,盲盒盈亏比 - 升序
        /// 4,盲盒数量 - 降序
        /// 5,盲盒数量 - 升序
        /// 6,最欧盲盒金额 - 降序
        /// 7,最欧盲盒金额 - 升序
        /// 8,最非盲盒金额 - 降序
        /// 9,最非盲盒金额 - 升序
        /// </param>
        /// <returns></returns>
        [HttpGet("GetVtbBlindBoxList")]
        public async Task<ActionResult> VtbBlindBoxList(string sign = "0", string type = "")
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.VtbBlindBoxList(sign, type);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒排行（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetUserBlindBoxList")]
        public async Task<ActionResult> UserBlindBoxList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserBlindBoxList(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒数量排行（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="back">回撤N条</param>
        /// <returns></returns>
        [HttpGet("GetUserBlindBoxCountList")]
        public async Task<ActionResult> UserBlindBoxCountList(string sign, int back = -1)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserBlindBoxCountList(sign, back);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒礼物排行（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="back">回撤N条</param>
        /// <returns></returns>
        [HttpGet("GetUserBlindBoxGiftList")]
        public async Task<ActionResult> UserBlindBoxGiftList(string sign, int back = -1)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserBlindBoxGiftList(sign, back);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取用户金额排行数据（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetBiggerPriceUserList")]
        public async Task<ActionResult> BiggerUserList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBiggerUser(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取用户入场排行数据（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetBiggerIntoUserList")]
        public async Task<ActionResult> BiggerIntoUserList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBiggerIntoUser(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取用户弹幕排行数据（细分到单一主包用户）
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetBiggerMsgUserList")]
        public async Task<ActionResult> BiggerIntoMsgUserList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBiggerMsgUser(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取用户盲盒详情排行数据
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <param name="sign2">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetDetailsUserBlindBoxList")]
        public async Task<ActionResult> UserDetailsBlindBoxList(string sign, string sign2)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserDetailsBlindBoxList(sign, sign2);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }


        /// <summary>
        /// 获取盲盒大盘数据
        /// </summary>
        /// <param name="sign">0为全查/其他为单一主播查询</param>
        /// <returns></returns>
        [HttpGet("GetBigBlindBoxList")]
        public async Task<ActionResult> BigBlindBoxList(string sign)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBlindBoxCharts(sign);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 获取用户礼物详情排行数据
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <param name="sign2">用户ID</param>
        /// <returns></returns>
        [HttpGet("GetUserGiftList")]
        public async Task<ActionResult> UserGiftList(string sign, string sign2)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserDetailsGiftList(sign, sign2);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒类型
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <param name="date">时间范围</param>
        /// <returns></returns>
        [HttpGet("UserBlindBoxType")]
        public async Task<ActionResult> UserBlindBoxType(string sign, string date = "")
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.GetBlindBoxType(sign, date);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 主包盲盒类型排行
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <param name="type">盲盒名称</param>
        /// <param name="date">时间范围</param>
        /// <returns></returns>
        [HttpGet("UserBlindBoxTypeList")]
        public async Task<ActionResult> UserBlindBoxType(string sign, string type = "", string date = "")
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await LivingDataPicClass.UserDetailsBlindBoxListType(sign, type, date);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }
    }
}
