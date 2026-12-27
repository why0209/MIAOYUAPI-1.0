using Microsoft.AspNetCore.Mvc;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// B查相关，可查询B站用户的一些信息
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class BiliController : ControllerBase
    {
        /// <summary>
        /// 委托
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        private delegate Task<Image<Rgba32>> BiliDelegate(string sign);

        /// <summary>
        /// 查成分
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliComponent")]
        public async Task<ActionResult> BiliComponentAsync(string sign, bool json)
        {
            return json ?
                Content(await BiliClassJson.BiliComponent(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliComponent);
        }

        /// <summary>
        /// 查牌子
        /// </summary>
        /// <param name="type">查询类型 0 - UID/名称 1 - 粉丝牌</param>
        /// <param name="sign">UID/粉丝牌名</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliFanscard")]
        public async Task<ActionResult> BiliFansCardAsync(int type, string sign, bool json)
        {
            if (json)
            {
                return Content(await BiliClassJson.BiliFansCard(type, sign), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await BiliClassPic.BiliFansCard(type, sign);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 查视频
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <param name="max">获取最大视频数量</param>
        /// <returns></returns>

        [HttpGet("BiliSpacevideo")]
        public async Task<ActionResult> BiliSpaceVideosAsync(string sign, bool json, int max = 10)
        {
            if (json)
            {
                return Content(await BiliClassJson.BiliSpaceVideos(sign), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await BiliClassPic.BiliSpaceVideos(sign, max);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 查房管
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliAnchor")]
        public async Task<ActionResult> BiliAnchorsAsync(string sign, bool json)
        {
            return json ?
                Content(await BiliClassJson.BiliAnchors(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliAnchors);
        }

        /// <summary>
        /// 查粉丝团
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <param name="max">获取最大粉丝团成员数量 30的倍数</param>
        /// <returns></returns>

        [HttpGet("BiliFan")]
        public async Task<ActionResult> BiliFansMembersAsync(string sign, bool json, int max = 450)
        {
            if (json)
            {
                return Content(await BiliClassJson.BiliFansMumbersRank(sign, max), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await BiliClassPic.BiliFansMumbersRank(sign, max);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 查藏品
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliCollection")]
        public async Task<ActionResult> BiliUserCollectionAsync(string sign, bool json)
        {
            return json ?
                Content(await BiliClassJson.BiliCollections(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliCollections);
        }

        /// <summary>
        /// 查关注
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <param name="max">获取最大关注数量 50的倍数</param>
        /// <returns></returns>

        [HttpGet("BiliFollow")]
        public async Task<ActionResult> BiliUserFollowAsync(string sign, bool json, int max = 200)
        {
            if (json)
            {
                return Content(await BiliClassJson.BiliFollow(sign), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image;
                image = await BiliClassPic.BiliFollow(sign, max);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 查充电
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliBattery")]
        public async Task<ActionResult> BiliUserBatteryAsync(string sign, bool json)
        {
            return json ?
                Content(await BiliClassJson.BiliBattery(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliBattery);
        }

        /// <summary>
        /// 查航海
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <param name="max">获取最大航海数量 30的倍数（不算前三名）</param>
        /// <returns></returns>

        [HttpGet("BiliCap")]
        public async Task<ActionResult> BiliCapAsync(string sign, bool json, int max = 450)
        {
            if (json)
            {
                return Content(await BiliClassJson.BiliCrew(sign, max), "application/json");
            }
            else
            {
                using MemoryStream pMs = new();
                Image<Rgba32> image = await BiliClassPic.BiliCrew(sign, max);
                await image.SaveAsPngAsync(pMs);
                image?.Dispose();
                image = null;
                return File(pMs.ToArray(), "image/png");
            }
        }

        /// <summary>
        /// 查装扮
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliDress")]
        public async Task<ActionResult> BiliDressAsync(string sign, bool json)
        {
            return json ?
                Content(await BiliClassJson.BiliDressUp(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliDressUp);
        }

        /// <summary>
        /// 查榜单
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type">0 土豪榜 1 陪伴榜</param>
        /// <returns></returns>
        
        [HttpGet("BiliUserRanking")]
        public async Task<ActionResult> BiliUserRankingAsync(string sign,int type = 0)
        {
            using MemoryStream pMs = new();
            Image<Rgba32> image = await BiliClassPic.UserRanking(sign, type);
            await image.SaveAsPngAsync(pMs);
            image?.Dispose();
            image = null;
            return File(pMs.ToArray(), "image/png");
        }

        /// <summary>
        /// 查房间状态
        /// </summary>
        /// <param name="sign">用户ID</param>
        /// <param name="json">是否JSON</param>
        /// <returns></returns>

        [HttpGet("BiliRoomState")]
        public async Task<ActionResult> BiliRoomStateAsync(string sign, bool json)
        {
            return json ? Content(await BiliClassJson.BiliRoomState(sign), "application/json") :
                await FileResult(sign, BiliClassPic.BiliRoomState);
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

        ///// <summary>
        ///// 获取QQ号码
        ///// </summary>
        //[HttpGet("GetQQ")]
        //public ActionResult GetQQ()
        //{
        //    var data = new
        //    {
        //        Name = "Alice",
        //        Age = 22,
        //        Gender = new
        //        {
        //            Number = "45",
        //            Code = 100
        //        }
        //    };
        //    var json = JsonConvert.SerializeObject(data);
        //    return Content(json, "application/json");
        //}

        ///// <summary>
        ///// 查成分
        ///// </summary>
        ///// <param name="uid">用户UID</param>
        ///// <returns></returns>
        //[HttpGet("Usergp")]
        //public ActionResult Usergp(string uid)
        //{
        //    using (Image<Rgba32> Img = ImageControl.CreatBg(500,500))
        //    {
        //        Img.Mutate(
        //            x => x.BackgroundColor(Color.White)
        //            );
        //        Img.Mutate(
        //            x => x.DrawText(
        //                "你好",
        //                new Font(

        //                    50),
        //                Color.Black,
        //                new PointF(1, 2)
        //                )
        //            );
        //        using (MemoryStream pMs = new())
        //        {
        //            Img.SaveAsPng(pMs);
        //            return File(pMs.ToArray(), "image/png");
        //        }
        //    }
        //}
    }
}
