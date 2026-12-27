using Quartz;
using WebApplicationAPI.GiftDown;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.Timer
{
    /// <summary>
    /// 更新
    /// </summary>
    public class UpdateJob : IJob
    {
        /// <summary>
        /// 定时任务
        /// </summary>
        /// <param name="context"></param>
        /// <returns></returns>
        public Task Execute(IJobExecutionContext context)
        {
            return Task.Run(() =>
            {
                LogHelper.TyrInfo(() => 
                {
                    if (Deployment.Value("GatewayUrl").Length > 0)
                    {
                        LogHelper.Info("正在更新/新增VTB.MOE数据...");
                        UpDateVtbs.UpdateVtbsData();
                        LogHelper.Info("更新/新增VTB.MOE数据成功！");
                        LogHelper.Info("正在更新/新增粉丝牌数据...");
                        UpDateFansPai.UpDateAndNewAsync();
                        LogHelper.Info("更新/新增粉丝牌数据成功！");
                    }
                    UpDateVtbs.ClearVtbsData();
                    if (Deployment.DownloadGifts)
                    {
                        LogHelper.Info("正在更新/新增礼物数据...");
                        UpdateClass.GetGiftsTimer();
                        LogHelper.Info("更新/新增礼物数据成功！");
                    }
                });
            });
        }
    }
}
