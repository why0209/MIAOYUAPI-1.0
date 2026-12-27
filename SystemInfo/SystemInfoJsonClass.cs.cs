

namespace WebApplicationAPI.SystemInfo
{
    /// <summary>
    /// 监控
    /// </summary>
    public class SystemInfoJsonClass
    {
        /// <summary>
        /// 获取MySQL状态
        /// </summary>
        /// <param name="apikey"></param>
        /// <returns></returns>
        internal static string GetMySQLStateAsync(string apikey)
        {
            return SystemInfoClass.MySQLStateAsync(apikey);
        }

        /// <summary>
        /// 获取系统状态
        /// </summary>
        /// <param name="apikey"></param>
        /// <returns></returns>
        internal static string GetSystemInfoAsync(string apikey)
        {
            return SystemInfoClass.SystemInfo(apikey);
        }
    }
}
