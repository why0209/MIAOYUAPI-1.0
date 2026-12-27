using WebApplicationAPI.GiftDown;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// MySQL基类
    /// </summary>
    public class MySQLClass
    {
        /// <summary>
        /// MySQL初始化
        /// </summary>
        public static void MySqlLoader()
        {
            LogHelper.TyrError(() =>
            {
                LogHelper.Info("正在初始化MySQL...");
                MySQLTools.CreatDbAndTable();
                MySQLTools.GetVtbsData();
                MySQLTools.GetFansPaiDataAsync();
                MySQLTools.GeMeyuDataAsync(false);
                if (Deployment.DownloadGifts)
                {
                    LogHelper.Info("正在初始化礼物数据...");
                    UpdateClass.FirstStartAsync().GetAwaiter().GetResult();
                }
#if !DEBUG
                LogHelper.Info("正在初始化 BILI 监听列表...");
                MySQLTools.LoadListenList();
                LivingDataMain.RepairVenue();
#endif
            });
        }
    }
}
