using Newtonsoft.Json.Linq;
using PuppeteerSharp;
using System.Text;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.LivingData.LivingAI
{
    public class AIToolsClass
    {
        /// <summary>
        /// 获取用户的AI提示词
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="modelTypes"></param>
        /// <returns></returns>
        public static async Task<string> GetUserAITextAsync(string sign, ModelTypes modelTypes)
        {
            //获取用户UID
            string UserUid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
            if (string.IsNullOrEmpty(UserUid))
            {
                throw new("用户ID获取失败！");
            }
            //取UID
            ulong Unid = Convert.ToUInt64(UserUid);
            //是否在库
            if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
            {
                throw new("用户ID不在监听列表");
            }
            //是否有场次
            if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
            {
                throw new("用户ID没有直播数据");
            }
            //获取本场信息
            JToken GetObtainData = JToken.Parse(await LivingDataJsonClass.GetObtainSession(Unid));
            //是否正在直播
            if ((int)GetObtainData[0]["End_time"] == 0)
            {
                throw new("请等待主包直播结束");
            }
            //获取用户信息
            JToken UserData = await BiliTools.GetUserCapDataAsync(Unid.ToString());
            //构建文本
            StringBuilder Sb = new();
            Sb.Append($"本场时间为：{new DateTime(1970, 1, 1, 8, 0, 0, DateTimeKind.Utc).AddSeconds((double)GetObtainData[0]["Living_time"]).ToString("yyyy-MM-dd HH:mm")}，");
            Sb.Append($"虚拟主播：{GetObtainData[0]["Uname"]}，");
            Sb.Append($"粉丝：{GetObtainData[0]["Fans"]}人，");
            Sb.Append($"粉丝团：{GetObtainData[0]["FansClub"]}人，");
            Sb.Append($"舰队人数（舰长+提督+总督）：{UserData["guard_info"]["count"]}人，");
            Sb.Append($"本场弹幕数：{GetObtainData[0]["DM_Count"]}条，");
            Sb.Append($"本场礼物数：{GetObtainData[0]["Gold_Gift_Count"]}个，");
            Sb.Append($"本场入场数：{GetObtainData[0]["RC_Count"]}次，");
            Sb.Append($"本场点赞数：{GetObtainData[0]["User_Click"]}人，");
            Sb.Append($"本场互动数：{GetObtainData[0]["HD_Count"]}人，");
            Sb.Append($"本场超级弹幕数：{GetObtainData[0]["SC_Count"]}个，");
            Sb.Append($"本场营收：{GetObtainData[0]["Gold_Gift_Price"]}R，");
            StringBuilder Group = new();
            Sb.Append($"本场共新增了{GetObtainData[0]["CAP_Count"]}船员，");
            Sb.Append($"本场共{GetObtainData[0]["Cap_Count"]}船，");
            //营收左侧 上舰情况
            if ((int)GetObtainData[0]["CAP_Count"] > 0)
            {
                int CY_Count = (int)GetObtainData[0]["CY_Count"];
                int TD_Count = (int)GetObtainData[0]["TD_Count"];
                int ZD_Count = (int)GetObtainData[0]["ZD_Count"];
                if (CY_Count > 0)
                {
                    Group.Append($"舰长：{CY_Count} 船");
                }
                if (TD_Count > 0)
                {
                    Group.Append($"提督：{TD_Count} 船");
                }
                if (ZD_Count > 0)
                {
                    Group.Append($"总督：{ZD_Count} 船");
                }
                Sb.Append($"其中{Group}。");
            }
            //盲盒
            if ((double)GetObtainData[0]["BoxPrice"] > 0)
            {
                Sb.Append($"盲盒金额：{GetObtainData[0]["BoxPrice"]} R，" +
                    $"开出礼物金额：{GetObtainData[0]["BoxGift"]} R，");
            }
            Sb.Append($"下面是最近几场的直播情况：");
            JToken CKData = JToken.Parse(await LivingDataJsonClass.GetCreatChartsData(Unid));
            //总数
            int CKCount = CKData["startTimeArray"].Count();
            for (int i = 0; i < CKCount; i++)
            {
                string stTime = (string)CKData["startTimeArray"][i];
                string Ck = "1场";
                if (stTime.Any(char.IsWhiteSpace))
                {
                    string[] stTimeArr = stTime.Split(' ');
                    Ck = stTimeArr[1];
                    stTime = stTimeArr[0];
                }
                Sb.Append($"在{stTime}，累计直播了{Ck}，" +
                    $"持续了{CKData["lengthArray"][i]}小时，营收{CKData["giftPriceArray"][i]}R，" +
                    $"弹幕数：{CKData["dmcountArray"][i]}条，礼物数：{CKData["giftcountArray"][i]}个，入场数：{CKData["rccountArray"][i]}次," +
                    $"互动：{CKData["hdArray"][i]}人，看过人数：{CKData["kgArray"][i]}，超级弹幕：{CKData["sccountArray"][i]}个，" +
                    $"盲盒开出礼物金额：{CKData["mhgArray"][i]}R，粉丝：{ReverseJTokenValues(CKData["fansArray"])[i]}人，" +
                    $"粉丝团：{ReverseJTokenValues(CKData["fansClubArray"])[i]}人，上船：{CKData["upcapArray"][i]}船，" +
                    $"点赞人数：{CKData["dzArray"][i]}人，点赞数量：{CKData["dzcountArray"][i]}个。");
            }
            string Tips = await GetTipsTextAsync(modelTypes);
            if (!string.IsNullOrEmpty(Tips))
                Sb.Append(Tips);
            static JToken ReverseJTokenValues(JToken token)
            {
                if (token is JObject obj)
                {
                    JObject reversedObj = [];
                    foreach (var property in obj.Properties().Reverse())
                    {
                        reversedObj.Add(property.Name, ReverseJTokenValues(property.Value));
                    }
                    return reversedObj;
                }
                else if (token is JArray array)
                {
                    JArray reversedArray = new(array.Reverse().Select(ReverseJTokenValues));
                    return reversedArray;
                }
                else
                {
                    return token; // 对于其他类型的 JToken，直接返回其值
                }
            }
            return Sb.ToString();
        }

        /// <summary>
        /// 缺省设定
        /// </summary>
        private static readonly string DefSystem = "你现在是一名B站虚拟主播的运营分析师，请基于我提供的直播数据（包括但不限于：直播时间、虚拟主播名称、粉丝数、粉丝团人数、舰队人数〔舰长、提督、总督〕、弹幕数、礼物数、入场次数、点赞人数、互动人数、超级弹幕数、营收、盲盒数据、上船情况，以及最近几场直播的场次、时长、营收、互动数据、粉丝变动等），用简洁且有洞察力的语言进行数据分析。";

        /// <summary>
        /// 缺省提示词
        /// </summary>
        private static readonly string DefTips = "请基于以下数据生成结构化、精炼且有洞察力的分析报告：1.整体表现总结：用2–3句话概括整体趋势与主要波动方向，指出与历史平均的差距和原因；2.逐日分析：按“YYYY年MM月DD日”顺序，对每一天依次分析，当天亮点与不足、关键指标变化（观看互动、粉丝与舰队、收益等）及与前一日对比并解释原因；3.趋势观察：提炼这段时间的主要趋势及背后驱动因素；4.结论与建议：先给出基于数据的结论，再保留1–2条最核心、可执行的优化建议；要求：不罗列原始数据，没有的指标不要提及，不出现模糊时间，语言简洁、逻辑清晰、重点突出“为什么”而非单纯“是什么”，用分级标题（###）与小标题（加粗）明确结构，段落紧凑。";

        /// <summary>
        /// 模型枚举
        /// </summary>
        public enum ModelTypes
        {
            DeepSeek,
            Spark,
            None
        }

        /// <summary>
        /// 获取提示词
        /// </summary>
        /// <param name="modelTypes">模型类别</param>
        /// <returns></returns>
        internal static async Task<string> GetTipsTextAsync(ModelTypes modelTypes) 
        {
            try
            {
                string tips = string.Empty;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        tips = await GetSQLTipsAsync("deepsek-tips");
                        break;
                    case ModelTypes.Spark:
                        tips = await GetSQLTipsAsync("spark-tips");
                        break;
                    case ModelTypes.None:
                        break;
                }
                return tips;
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<string> GetSQLTipsAsync(string tps)
            {
                string tips = string.Empty;
                tips = await MySQLTools.Table.Queryable<Living_ai_model>()
                    .Where(s => s.Type == tps)
                    .Select(s => s.Text).FirstAsync();
                if (string.IsNullOrEmpty(tips))
                    tips = DefTips;
                return tips;
            }
        }

        /// <summary>
        /// 获取人物设定
        /// </summary>
        /// <param name="modelTypes">模型类别</param>
        /// <returns></returns>
        internal static async Task<string> GetSystemTextAsync(ModelTypes modelTypes)
        {
            try
            {
                string systems = string.Empty;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        systems = await GetSQLSystemsAsync("deepsek-system");
                        break;
                    case ModelTypes.Spark:
                        systems = await GetSQLSystemsAsync("spark-system");
                        break;
                }
                return systems;
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<string> GetSQLSystemsAsync(string sys)
            {
                string systems = string.Empty;
                systems = await MySQLTools.Table.Queryable<Living_ai_model>()
                    .Where(s => s.Type == sys)
                    .Select(s => s.Text).FirstAsync();
                if (string.IsNullOrEmpty(systems))
                    systems = DefSystem;
                return systems;
            }
        }

        /// <summary>
        /// 设置提示词
        /// </summary>
        /// <param name="modelTypes"></param>
        /// <param name="text"></param>
        /// <returns></returns>
        internal static async Task<string> SetTipsTextAsync(ModelTypes modelTypes,string text)
        {
            try
            {
                string tips = "未知";
                bool flag = false;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        tips = "deepsek-tips";
                        flag = await SetSQLTipsAsync(tips, text);
                        break;
                    case ModelTypes.Spark:
                        tips = "spark-tips";
                        flag = await SetSQLTipsAsync(tips, text);
                        break;
                }
                if (flag)
                    return $"设置 {tips} 成功";
                return $"设置 {tips} 失败";
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<bool> SetSQLTipsAsync(string tps,string text)
            {
                bool flag = false;
                string tips = await MySQLTools.Table.Queryable<Living_ai_model>().Where(t => t.Type == tps).Select(t => t.Text).FirstAsync();
                Living_ai_model living_Ai_Model = new()
                {
                    Text = text,
                    Type = tps,
                };
                if (tips != null)
                {
                    flag = await MySQLTools.Table.Storageable(living_Ai_Model).WhereColumns(it => it.Type == tps).ExecuteCommandAsync() == 1;
                }
                else 
                {
                    flag = await MySQLTools.Table.Updateable(living_Ai_Model).Where(it => it.Type == tps).ExecuteCommandAsync() == 1;
                }
                return flag;
            }
        }

        /// <summary>
        /// 设置人物设定
        /// </summary>
        /// <param name="modelTypes"></param>
        /// <param name="text"></param>
        /// <returns></returns>
        internal static async Task<string> SetSystemTextAsync(ModelTypes modelTypes, string text)
        {
            try
            {
                string systems = "未知";
                bool flag = false;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        systems = "deepsek-system";
                        flag = await SetSQLSystemAsync(systems, text);
                        break;
                    case ModelTypes.Spark:
                        systems = "spark-system";
                        flag = await SetSQLSystemAsync(systems, text);
                        break;
                }
                if (flag)
                    return $"设置 {systems} 成功";
                return $"设置 {systems} 失败";
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<bool> SetSQLSystemAsync(string sys, string text)
            {
                bool flag = false;
                string systems = await MySQLTools.Table.Queryable<Living_ai_model>().Where(t => t.Type == sys).Select(t => t.Text).FirstAsync();
                Living_ai_model living_Ai_Model = new()
                {
                    Text = text,
                    Type = sys,
                };
                if (systems == null)
                {
                    flag = await MySQLTools.Table.Storageable(living_Ai_Model).WhereColumns(it => it.Type == sys).ExecuteCommandAsync() == 1;
                }
                else
                {
                    flag = await MySQLTools.Table.Updateable(living_Ai_Model).Where(it => it.Type == sys).ExecuteCommandAsync() == 1;
                }
                return flag;
            }
        }

        /// <summary>
        /// 还原提示词
        /// </summary>
        /// <param name="modelTypes"></param>
        /// <returns></returns>
        internal static async Task<string> ResetTipsTextAsync(ModelTypes modelTypes)
        {
            try
            {
                string tips = "未知";
                bool flag = false;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        tips = "deepsek-tips";
                        flag = await ResetSQLTipsAsync(tips);
                        break;
                    case ModelTypes.Spark:
                        tips = "spark-tips";
                        flag = await ResetSQLTipsAsync(tips);
                        break;
                }
                if (flag)
                    return $"还原 {tips} 成功";
                return $"还原 {tips} 失败";
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<bool> ResetSQLTipsAsync(string tps)
            {
                bool flag = false;
                string tips = await MySQLTools.Table.Queryable<Living_ai_model>().Where(t => t.Type == tps).Select(t => t.Text).FirstAsync();
                Living_ai_model living_Ai_Model = new()
                {
                    Text = string.Empty,
                    Type = tps
                };
                if (string.IsNullOrEmpty(tips))
                {
                    flag = await MySQLTools.Table.Storageable(living_Ai_Model).WhereColumns(it => it.Type == tps).ExecuteCommandAsync() == 1;
                }
                else
                {
                    flag = await MySQLTools.Table.Updateable(living_Ai_Model).Where(it => it.Type == tps).ExecuteCommandAsync() == 1;
                }
                return flag;
            }
        }

        /// <summary>
        /// 还原人物设定
        /// </summary>
        /// <param name="modelTypes"></param>
        /// <returns></returns>
        internal static async Task<string> ResetSystemTextAsync(ModelTypes modelTypes)
        {
            try
            {
                string systems = "未知";
                bool flag = false;
                switch (modelTypes)
                {
                    case ModelTypes.DeepSeek:
                        systems = "deepsek-system";
                        flag = await ResetSQLSystemAsync(systems);
                        break;
                    case ModelTypes.Spark:
                        systems = "spark-system";
                        flag = await ResetSQLSystemAsync(systems);
                        break;
                }
                if (flag)
                    return $"还原 {systems} 成功";
                return $"还原 {systems} 失败";
            }
            catch (Exception px)
            {
                throw new(px.Message);
            }
            static async Task<bool> ResetSQLSystemAsync(string sys)
            {
                bool flag = false;
                string systems = await MySQLTools.Table.Queryable<Living_ai_model>().Where(t => t.Type == sys).Select(t => t.Text).FirstAsync();
                Living_ai_model living_Ai_Model = new()
                {
                    Text = string.Empty,
                    Type = sys,
                };
                if (string.IsNullOrEmpty(systems))
                {
                    flag = await MySQLTools.Table.Storageable(living_Ai_Model).WhereColumns(it => it.Type == sys).ExecuteCommandAsync() == 1;
                }
                else
                {
                    flag = await MySQLTools.Table.Updateable(living_Ai_Model).Where(it => it.Type == sys).ExecuteCommandAsync() == 1;
                }
                return flag;
            }
        }

        /// <summary>
        /// AI分析结果文本转图
        /// </summary>
        /// <param name="tips"></param>
        /// <param name="text"></param>
        /// <returns></returns>
        public static async Task<byte[]> GetAIPicturesAsync(string tips, string text)
        {
            string originalHtml = $"<!doctype html>\r\n<html lang=\"zh-CN\">\r\n<head>\r\n  <meta charset=\"UTF-8\">\r\n  <title>简单页面</title>\r\n</head>\r\n<body>\r\n  <p>{text}</p>\r\n</body>\r\n</html>";
            string title = tips;
            string date = DateTime.Now.ToString("yyyy-MM-dd");
            using var browser = await Puppeteer.LaunchAsync(Config.LOptions);
            using var page = await browser.NewPageAsync();
            await page.SetContentAsync(AddHtmlTitle(originalHtml, title, date));
            var imageBytes = await page.ScreenshotDataAsync(new ScreenshotOptions
            {
                FullPage = true,
                Type = ScreenshotType.Png
            });
            return imageBytes;
        }

        static string AddHtmlTitle(string originalHtml, string title, string date)
        {
            string titleHtml = $@"
    <style>
        /* 标题样式 */
        h1 {{
            text-align: center;
            font-size: 28px;
            font-family: 'Segoe UI', sans-serif;
            font-weight: 700;
            margin: 20px 0 8px;
            background: linear-gradient(to right, #22c1c3, #3a7bd5);
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
        }}
        /* 时间样式 */
        .date-text {{
            text-align: center;
            color: gray;
            font-size: 14px;
            font-family: 'Segoe UI', sans-serif;
            margin-bottom: 12px;
        }}
        /* 分隔线样式 */
        hr {{
            border: none;
            height: 2px;
            background: linear-gradient(to right, #22c1c3, #3a7bd5);
            margin: 16px auto;
            width: 60%;
            border-radius: 2px;
        }}
        /* 段落样式 */
        p {{
            white-space: pre-line;        
            font-family: 'Segoe UI', sans-serif;
            font-size: 20px;
            line-height: 1.8;
            text-align: justify;
            color: #333;
            margin: 12px 0;
        }}
    </style>
    <h1>{title}</h1>
    <div class='date-text'>时间：{date}</div>
    <hr />";

            int bodyIndex = originalHtml.IndexOf("<body>", StringComparison.OrdinalIgnoreCase);
            if (bodyIndex >= 0)
            {
                bodyIndex += "<body>".Length;
                return originalHtml.Insert(bodyIndex, titleHtml);
            }
            return titleHtml + originalHtml;
        }
    }
}
