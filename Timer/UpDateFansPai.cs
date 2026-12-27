using HtmlAgilityPack;
using Newtonsoft.Json.Linq;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.Timer
{
    /// <summary>
    /// 更新/新增 粉丝牌
    /// </summary>
    public class UpDateFansPai
    {
        /// <summary>
        /// 更新/新增
        /// </summary>
        public static void UpDateAndNewAsync() 
        {
            DateAnalysisAsync(HttpsRequest.GetRequestString(BasicUrl.FansUpdateUrl), $"更新粉丝牌数据...");
            DateAnalysisAsync(HttpsRequest.GetRequestString(BasicUrl.FansNewUrl), $"新增粉丝牌数据...");
        }

        /// <summary>
        /// PHP已解析
        /// </summary>
        /// <param name="data"></param>
        /// <param name="text"></param>
        private static void DateAnalysisAsync(string data, string text) 
        {
            JToken Data = JToken.Parse(data);
            int DataCount = Data.Count();
            for (int i = 0; i < DataCount; i++)
            {
                ulong Uids = (ulong)Data[i]["UID"];
                Pais pPs = new()
                {
                    Uid = Uids,
                    Uname = (string)Data[i]["UName"],
                    Pname = (string)Data[i]["PaiName"],
                    Roomid = "0",
                    Pnid = (double)Data[i]["PaiId"],
                    Rz = (int)Data[i]["Vo"]
                };
                //是否存在？
                //若大于0 更新
                if (MySQLTools.Table.Queryable<Pais>().Any(t => t.Uid == Uids) && Uids != 0)
                {
                    //不更新Roomid
                    MySQLTools.Table.Updateable(pPs).
                         Where(t => t.Uid == Uids).
                         IgnoreColumns(t => t.Roomid).
                         ExecuteCommand();
                }
                else
                {
                    //新增
                    MySQLTools.Table.Insertable(pPs).ExecuteCommand();
                }
            }
        }

        ///// <summary>
        ///// 解析
        ///// </summary>
        ///// <param name="data"></param>
        ///// <param name="text"></param>
        //private static void DateAnalysisAsync(string data, string text)
        //{
        //    HtmlDocument pNds = new();
        //    pNds.LoadHtml(data);
        //    HtmlNode pGe = pNds.DocumentNode.SelectSingleNode("/html/body/div/table/tbody");
        //    int totalTicks = pGe.SelectNodes("//tr").Count - 1;
        //    //解析数据
        //    for (int i = 0; i < totalTicks; i++)
        //    {
        //        try
        //        {
        //            HtmlNodeCollection pHe = pGe?.SelectNodes("//tr")[i + 1]?.SelectNodes("td");
        //            string pId = StringNull(pHe[1]?.SelectNodes("a")[0]?.GetAttributeValue("title", "0").Trim(), "0").Replace("ID:", "");
        //            string pName = StringNull(pHe[1]?.SelectNodes("a")[0]?.InnerText.Trim(), "0");
        //            string pTitle = StringNull(pHe[2]?.SelectNodes("a")?[0]?.GetAttributeValue("title", "0").Trim(), "0")?.Replace("UID:", "");
        //            string pUid = StringNull(pHe[2]?.SelectNodes("a")?[0]?.InnerText?.Trim(), "");
        //            //认证
        //            string pRz = StringNull(pHe[2]?.SelectNodes("div")?[0]?.GetAttributeValue("class", string.Empty).Trim(), "2") switch
        //            {
        //                "vo1" => "1",
        //                "vo0" => "0",
        //                _ => "2",
        //            };
        //            ulong Uid = Convert.ToUInt64(pTitle);
        //            Pais pPs = new()
        //            {
        //                Uid = Uid,
        //                Uname = string.IsNullOrEmpty(pUid) ? "账号已注销" : pUid,
        //                Pname = pName,
        //                Roomid = "0",
        //                Pnid = Convert.ToDouble(pId),
        //                Rz = Convert.ToInt32(pRz)
        //            };
        //            //是否存在？
        //            //若大于0 更新
        //            if (MySQLTools.Table.Queryable<Pais>().Any(t => t.Uid == Uid) && Uid != 0)
        //            {
        //                //不更新Roomid
        //                MySQLTools.Table.Updateable(pPs).
        //                     Where(t => t.Uid == Uid).
        //                     IgnoreColumns(t => t.Roomid).
        //                     ExecuteCommand();
        //            }
        //            else
        //            {
        //                //新增
        //                MySQLTools.Table.Insertable(pPs).ExecuteCommand();
        //            }
        //        }
        //        catch (Exception px)
        //        {
        //            LogHelper.Info(px.ToString());
        //        }
        //    }
        //}

        ///// <summary>
        ///// 集体判空
        ///// </summary>
        ///// <param name="pNc">传递过来的值</param>
        ///// <param name="oNs">如果为空则返回该值</param>
        ///// <returns></returns>
        //private static string StringNull(string pNc, string oNs)
        //{
        //    return string.IsNullOrEmpty(pNc) ? oNs : pNc;
        //}
    }
}
