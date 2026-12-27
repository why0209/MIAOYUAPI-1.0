using Newtonsoft.Json.Linq;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using WebApplicationAPI.MenuBasic;

namespace WebApplicationAPI
{
    /// <summary>
    /// MENU JSON
    /// </summary>
    public class MenuJson
    {
        /// <summary>
        /// 菜单
        /// </summary>
        /// <returns></returns>
        public static string MenuList() 
        {
            //基础工具
            BasicTools basicTools = new();
            return basicTools.SetTrueJArray(
            [
               JObject.FromObject(MenuListKey.KeyValueMenuList)
            ], JObjectCode.Success);
        }
    }
}
