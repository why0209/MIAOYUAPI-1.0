using DeepSeek.Core.Models;
using DeepSeek.Core;
using Sdcb.SparkDesk;
using System.Diagnostics;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;

namespace WebApplicationAPI.LivingData.LivingAI
{
    public class AIMainClass
    {
        /// <summary>
        /// 获取用户的AI分析信息（星火大模型）
        /// </summary>
        /// <param name="sparktype"></param>
        /// <param name="sign"></param>
        /// <param name="appid"></param>
        /// <param name="apisecret"></param>
        /// <param name="apikey"></param>
        /// <param name="pic"></param>
        /// <returns></returns>
        public static async Task<object> GetSparkUserAIAsync(int sparktype, string sign, string appid, string apisecret, string apikey, bool pic)
        {
            string str;
            try
            {
                string Sb = await AIToolsClass.GetUserAITextAsync(sign, AIToolsClass.ModelTypes.Spark);
                ModelVersion modelVersion = sparktype switch
                {
                    2 => ModelVersion.V2_0,
                    3 => ModelVersion.Pro,
                    4 => ModelVersion.Max,
                    5 => ModelVersion.V4_0_Ultra,
                    _ => ModelVersion.Lite,
                };
                string system_Tips = await AIToolsClass.GetSystemTextAsync(AIToolsClass.ModelTypes.Spark);
                //星火大模型
                SparkDeskClient client = new(appid, apikey, apisecret);
                Sdcb.SparkDesk.ChatResponse response = await client.ChatAsync(modelVersion,
                [
                    ChatMessage.FromSystem(system_Tips),
                    ChatMessage.FromUser(Sb),
                ]);
                str = response.Text;
            }
            catch (Exception pX)
            {
                str = pX.Message;
            }
            if (pic)
                return await AIToolsClass.GetAIPicturesAsync($"直播分析报告（Spark）", str);
            return str;
        }

        /// <summary>
        /// 获取用户的AI分析信息（DeepSeek）
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="apikey"></param>
        /// <param name="model"></param>
        /// <param name="pic"></param>
        /// <returns></returns>
        public static async Task<object> GetDeepSeekUserAIAsync(string sign, string apikey, string model, bool pic)
        {
            string str;
            try
            {
                string Sb = await AIToolsClass.GetUserAITextAsync(sign, AIToolsClass.ModelTypes.DeepSeek);
                if (Debugger.IsAttached)
                    LogHelper.Info(Sb);
                var client = new DeepSeekClient(new HttpClient()
                {
                    Timeout = TimeSpan.FromSeconds(1200)
                }, apikey);
                string str_mode = model switch
                {
                    "deepseek-chat" => "deepseek-chat",
                    "deepseek-reasoner" => "deepseek-reasoner",
                    _ => "deepseek-chat",
                };
                string system_Tips = await AIToolsClass.GetSystemTextAsync(AIToolsClass.ModelTypes.DeepSeek);
                var modelResponse = await client.ListModelsAsync(new CancellationToken());
                var request = new ChatRequest
                {
                    Messages = [
                        Message.NewSystemMessage(system_Tips),
                        Message.NewUserMessage(Sb)
                    ],
                    Model = str_mode
                };
                var chatResponse = await client.ChatAsync(request, new CancellationToken()) ?? throw new(client.ErrorMsg);
                str = chatResponse?.Choices.First().Message?.Content;
            }
            catch (Exception pX)
            {
                str = pX.Message;
            }
            if (pic)
                return await AIToolsClass.GetAIPicturesAsync($"直播分析报告（DeepSeek）", str);
            return str;
        }

        /// <summary>
        /// 获取AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <returns></returns>
        public static async Task<string> GetAITips(string model)
        {
            string tips = model switch
            {
                "spark" => await AIToolsClass.GetTipsTextAsync(AIToolsClass.ModelTypes.Spark),
                "deepseek" => await AIToolsClass.GetTipsTextAsync(AIToolsClass.ModelTypes.DeepSeek),
                _ => await AIToolsClass.GetTipsTextAsync(AIToolsClass.ModelTypes.Spark),
            };
            return tips;
        }

        /// <summary>
        /// 获取AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <returns></returns>
        public static async Task<string> GetAISystem(string model)
        {
            string systems = model switch
            {
                "spark" => await AIToolsClass.GetSystemTextAsync(AIToolsClass.ModelTypes.Spark),
                "deepseek" => await AIToolsClass.GetSystemTextAsync(AIToolsClass.ModelTypes.DeepSeek),
                _ => await AIToolsClass.GetSystemTextAsync(AIToolsClass.ModelTypes.Spark),
            };
            return systems;
        }

        /// <summary>
        /// 设置AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="text">提示词内容</param>
        /// <param name="apikey">apikey秘钥</param>
        /// <returns></returns>
        public static async Task<string> SetAITips(string model, string text, string apikey)
        {
            if (!Config.IsValidApiKey(apikey))
                return "APIKey不正确！";
            string tips = model switch
            {
                "spark" => await AIToolsClass.SetTipsTextAsync(AIToolsClass.ModelTypes.Spark, text),
                "deepseek" => await AIToolsClass.SetTipsTextAsync(AIToolsClass.ModelTypes.DeepSeek, text),
                _ => await AIToolsClass.SetTipsTextAsync(AIToolsClass.ModelTypes.Spark, text),
            };
            return tips;
        }

        /// <summary>
        /// 设置AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="text">提示词内容</param>
        /// <param name="apikey">apikey秘钥</param>
        /// <returns></returns>
        public static async Task<string> SetAISystem(string model, string text, string apikey)
        {
            if (!Config.IsValidApiKey(apikey))
                return "APIKey不正确！";
            string tips = model switch
            {
                "spark" => await AIToolsClass.SetSystemTextAsync(AIToolsClass.ModelTypes.Spark, text),
                "deepseek" => await AIToolsClass.SetSystemTextAsync(AIToolsClass.ModelTypes.DeepSeek, text),
                _ => await AIToolsClass.SetSystemTextAsync(AIToolsClass.ModelTypes.Spark, text),
            };
            return tips;
        }

        /// <summary>
        /// 还原AI提示词
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="apikey">apikey秘钥</param>
        /// <returns></returns>
        public static async Task<string> ResetAITips(string model, string apikey)
        {
            if (!Config.IsValidApiKey(apikey))
                return "APIKey不正确！";
            string tips = model switch
            {
                "spark" => await AIToolsClass.ResetTipsTextAsync(AIToolsClass.ModelTypes.Spark),
                "deepseek" => await AIToolsClass.ResetTipsTextAsync(AIToolsClass.ModelTypes.DeepSeek),
                _ => await AIToolsClass.ResetTipsTextAsync(AIToolsClass.ModelTypes.Spark),
            };
            return tips;
        }

        /// <summary>
        /// 还原AI人物设定
        /// </summary>
        /// <param name="model">spark=>讯飞星火大模型,deepseek=>DeepSeek</param>
        /// <param name="apikey">apikey秘钥</param>
        /// <returns></returns>
        public static async Task<string> ResetAISystem(string model, string apikey)
        {
            if (!Config.IsValidApiKey(apikey))
                return "APIKey不正确！";
            string tips = model switch
            {
                "spark" => await AIToolsClass.ResetSystemTextAsync(AIToolsClass.ModelTypes.Spark),
                "deepseek" => await AIToolsClass.ResetSystemTextAsync(AIToolsClass.ModelTypes.DeepSeek),
                _ => await AIToolsClass.ResetSystemTextAsync(AIToolsClass.ModelTypes.Spark),
            };
            return tips;
        }

        /// <summary>
        /// 获取AI基础数据内容
        /// </summary>
        /// <param name="sign">主包ID</param>
        /// <returns></returns>
        public static async Task<string> GetLivingData(string sign)
        {
            string str;
            try
            {
                str = await AIToolsClass.GetUserAITextAsync(sign, AIToolsClass.ModelTypes.None);
            }
            catch (Exception pX)
            {
                str = pX.Message;
            }
            return str;
        }
    }
}
