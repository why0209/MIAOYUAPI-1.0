using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using WebApplicationAPI.LivingData.LivingAI;

namespace WebApplicationAPI.Controllers
{
    /// <summary>
    /// BILI 直播AI分析
    /// </summary>

    [ApiController]
    [Route("api/[controller]")]

    public class BiliLiveAIController : ControllerBase
    {

        /// <summary>
        /// AI分析主包最近场次（讯飞星火大模型）
        /// </summary>
        /// <param name="type">模型类型
        /// 2 => ModelVersion.V2_0
        /// 3 => ModelVersion.Pro
        /// 4 => ModelVersion.Max
        /// 5 => ModelVersion.V4_0_Ultra
        /// 默认 => ModelVersion.Lite</param>
        /// <param name="sign">主包ID</param>
        /// <param name="appid">产品ID</param>
        /// <param name="apisecret">APIID</param>
        /// <param name="apikey">API秘钥</param>
        /// <param name="pic">是否转图</param>
        /// <returns></returns>

        [HttpGet("GetSparkUserAI")]
        public async Task<ActionResult> GetSparkUserAIAsync(int type, string sign, string appid, string apisecret, string apikey, bool pic = false)
        {
            var obj = await AIMainClass.GetSparkUserAIAsync(type, sign, appid, apisecret, apikey, pic);
            return obj switch
            {
                string str => Content(str, "application/text; charset=utf-8"),
                byte[] bytes => File(bytes, "image/png"),
                _ => BadRequest("Unsupported return type")
            };
        }

        /// <summary>
        /// AI分析主包最近场次（DeepSeek）
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <param name="apikey">API秘钥</param>
        /// <param name="model">模型类型：deepseek-chat、deepseek-reasoner</param>
        /// <param name="pic">是否转图</param>
        /// <returns></returns>

        [HttpGet("GetDeepSeekUserAI")]
        public async Task<ActionResult> GetDeepSeekUserAIAsync(string sign, string apikey, string model = "deepseek-chat", bool pic = false)
        {
            var obj = await AIMainClass.GetDeepSeekUserAIAsync(sign, apikey, model, pic);
            return obj switch
            {
                string str => Content(str, "application/text; charset=utf-8"),
                byte[] bytes => File(bytes, "image/png"),
                _ => BadRequest("Unsupported return type")
            };
        }

        /// <summary>
        /// 获取AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <returns></returns>
        [HttpGet("GetAITips")]
        public async Task<ActionResult> GetAITipsAsync(string model)
        {
            return Content(await AIMainClass.GetAITips(model), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 获取AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <returns></returns>
        [HttpGet("GetAISystem")]
        public async Task<ActionResult> GetAISystemAsync(string model)
        {
            return Content(await AIMainClass.GetAISystem(model), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 设置AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="text">提示词</param>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>
        [HttpPost("SetAITips")]
        public async Task<ActionResult> SetAITipsAsync(string model, string text, string apikey)
        {
            return Content(await AIMainClass.SetAITips(model, text, apikey), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 设置AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="text">设定词</param>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>
        [HttpPost("SetAISystem")]
        public async Task<ActionResult> SetAISystemAsync(string model, string text, string apikey)
        {
            return Content(await AIMainClass.SetAISystem(model, text, apikey), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 还原AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>
        [HttpGet("ResetAITips")]
        public async Task<ActionResult> ResetAITipsAsync(string model, string apikey)
        {
            return Content(await AIMainClass.ResetAITips(model, apikey), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 还原AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="apikey">APIKey秘钥</param>
        /// <returns></returns>
        [HttpGet("ResetAISystem")]
        public async Task<ActionResult> ResetAISystemAsync(string model, string apikey)
        {
            return Content(await AIMainClass.ResetAISystem(model, apikey), "application/text; charset=utf-8");
        }

        /// <summary>
        /// 获取AI基础数据内容
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <returns></returns>
        [HttpGet("GetLivingData")]
        public async Task<ActionResult> GetLivingData(string sign)
        {
            return Content(await AIMainClass.GetLivingData(sign), "application/text; charset=utf-8");
        }
    }
}
