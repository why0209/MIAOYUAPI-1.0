using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.MySQLData;
using Newtonsoft.Json.Linq;
using SqlSugar;

namespace WebApplicationAPI.MeyuBasic
{
    /// <summary>
    /// MEYU JSON
    /// </summary>
    public class MeyuJson
    {
        /// <summary>
        /// 图片总数
        /// </summary>
        /// <returns></returns>
        public static async Task<string> MeyuPicturesCountAsync()
        {
            //基础工具
            BasicTools basicTools = new();
            int Count = await MySQLTools.Table.Queryable<Meyu>().CountAsync();
            return basicTools.SetTrueJArray(
            [
                new JObject()
                {
                    {"count",Count }
                }
            ], JObjectCode.Success);
        }

        /// <summary>
        /// 更新图库
        /// </summary>
        /// <param name="pKey"></param>
        /// <returns></returns>
        public static string MeyuPicturesUpdate(string pKey = "")
        {
            //基础工具
            BasicTools basicTools = new();
            if (Config.IsValidApiKey(pKey))
            {
                MeyuClass.MeyuUpdate();
                return basicTools.SetTrueJArray(null, JObjectCode.Success);
            }
            return basicTools.SetTrueJArray(null, JObjectCode.Error ,"APIKey不正确！");
        }

        /// <summary>
        /// 随机图片
        /// </summary>
        /// <returns></returns>
        public static async Task<string> MeyuPicturesRedomAsync()
        {
            //基础工具
            BasicTools basicTools = new();
            Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
            JObject pairs = JObject.FromObject(My);
            return basicTools.SetTrueJArray(
            [
                pairs
            ], JObjectCode.Success);
        }
    }
}
