using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp;
using System.Globalization;
using System.Text.RegularExpressions;
using WebApplicationAPI.CreatPictures;
using static WebApplicationAPI.BiliBasic.BilibiliFansMedalCalculator;
using static WebApplicationAPI.BiliBasic.BiliEnum;

namespace WebApplicationAPI.BiliBasic
{
    /// <summary>
    /// 基础工具
    /// </summary>
    public class BasicTools
    {
        /// <summary>
        /// 千位分隔符
        /// </summary>
        /// <param name="value"></param>
        /// <returns></returns>
        public string SplitNumber(double value)
        {
            string str = value.ToString("N");
            if (str.IndexOf(".") > 0)
            {
                str = Regex.Replace(str.Trim(), "0+?$", " ");
                str = Regex.Replace(str.Trim(), "[.]$", " ");
            }
            return str;
        }

        /// <summary>
        /// 获取标识位
        /// </summary>
        /// <param name="attrbit"></param>
        /// <returns></returns>
        public string GetAttributeDescription(int attrbit)
        {
            List<string> attributes = [];
            bool isNormal = true;
            foreach (var item in attrbitList)
            {
                if ((attrbit & (1 << item.Key)) != 0)
                {
                    attributes.Add(item.Value);
                    isNormal = false;
                }
            }
            if (isNormal)
            {
                return "稿件正常";
            }
            else
            {
                return string.Join(", ", attributes);
            }
        }

        /// <summary>
        /// 动态标识位
        /// </summary>
        private static readonly Dictionary<int, string> attrbitList = new()
        {
            {0, "禁止排行"},
            {1, "禁止动态"},
            {4, "禁止搜索"},
            {6, "禁止推荐"},
            {12, "私单恰饭"},
            {21, "限制游客"}
        };

        /// <summary>
        /// 10位时间戳转为C#格式时间
        /// </summary>
        /// <returns></returns>
        public string ToDateTime(long timeStamp)
        {
            Int64 begtime = timeStamp * 10000000;
            DateTime dt_1970 = new(1970, 1, 1, 8, 0, 0);
            long tricks_1970 = dt_1970.Ticks;//1970年1月1日刻度
            long time_tricks = tricks_1970 + begtime;//日志日期刻度
            DateTime dt = new(time_tricks);//转化为DateTime
            return dt.ToString("yyyy-MM-dd HH:mm:ss");
        }

        /// <summary>
        /// 判断直播状态
        /// </summary>
        /// <param name="num"></param>
        /// <returns></returns>
        public string LiveState(int num)
        {
            string state = string.Empty;
            switch (num)
            {
                case 0:
                    state = "未直播";
                    break;
                case 1:
                    state = "正在直播";
                    break;
                case 2:
                    state = "轮播中";
                    break;
            }
            return state;
        }

        /// <summary>
        /// 判断舰长/总督/提督
        /// </summary>
        /// <returns></returns>
        public Image ImageGroup(int pGr)
        {
            return pGr switch
            {
                1 => CreatBiliTools.PZd,
                2 => CreatBiliTools.PTd,
                3 => CreatBiliTools.PJz,
                _ => null,
            };
        }

        /// <summary>
        /// 认证标识
        /// </summary>
        /// <returns></returns>
        public static Image RzGroup(int pGr)
        {
            return pGr switch
            {
                0 => CreatBiliTools.PHGr,
                1 => CreatBiliTools.PBGr,
                _ => null,
            };
        }

        /// <summary>
        /// 认证标识 2
        /// </summary>
        /// <returns></returns>
        public static Image RzGroup2(int pGr)
        {
            return pGr switch
            {
                2 => CreatBiliTools.PHGr,
                3 => CreatBiliTools.PBGr,
                _ => null,
            };
        }

        /// <summary>
        /// 牌子对应等级消费金额
        /// </summary>
        /// <param name="num"></param>
        /// <param name="cap"></param>
        /// <returns></returns>
        public double GetPrice(int num, bool cap = false)
        {
            var price = LevelBasedCalculator.CalculateCostByLevel(num, cap);
            return (double)price;
        }

        /// <summary>
        /// 判断是金额还是成长值
        /// </summary>
        /// <param name="num"></param>
        /// <param name="intimacy"></param>
        /// <param name="next_intimacy"></param>
        /// <param name="cap"></param>
        /// <returns></returns>
        public string GetBackPrice(int num, JToken intimacy, JToken next_intimacy, bool cap = false)
        {
            if (num >= 21 || ((int)intimacy == 0 && (int)next_intimacy == 0))
            {
                var price = LevelBasedCalculator.CalculateCostByLevel(num, cap);
                return $"{FormatMoney(price)} R";
            }
            return $"{intimacy} / {next_intimacy}";
            static string FormatMoney(decimal number) => number.ToString("#,0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 设置正确的JArray头部
        /// </summary>
        /// <param name="jArray"></param>
        /// <param name="jArrayCode"></param>
        /// <param name="msg"></param>
        /// <param name="uid"></param>
        /// <returns></returns>
        public string SetTrueJArray(JArray jArray, JObjectCode jArrayCode, string msg = "成功", string uid = "0")
        {
            int Code = 0;
            switch (jArrayCode)
            {
                //正确
                case JObjectCode.Success:
                    Code = 0;
                    break;
                case JObjectCode.Warn:
                    Code = 1;
                    break;
                case JObjectCode.Error:
                    Code = 2;
                    break;
            }
            //构建JSON数组
            JObject pJy = new()
                {
                    { "code",Code },
                    { "msg",msg },
                    { "uid",uid },
                    { "data",jArray ?? [] }
                };
            return pJy.ToString();
        }
    }
}
