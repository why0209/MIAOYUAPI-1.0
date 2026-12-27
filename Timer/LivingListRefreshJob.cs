using Quartz;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.Timer
{
    /// <summary>
    /// 监听列表刷新任务
    /// </summary>
    public class LivingListRefreshJob : IJob
    {
        /// <inheritdoc/>
        public async Task Execute(IJobExecutionContext context)
        {
            var scheduler = context.Scheduler;
            var triggerKey = context.Trigger.Key;
            try
            {
                await scheduler.PauseTrigger(triggerKey);
                await LivingDataMain.ApiRefeshStartAsync();
            }
            catch (Exception ex)
            {
                LogHelper.Info(ex.Message);
            }
            finally
            {
                var nextFireTime = DateBuilder.FutureDate(15, IntervalUnit.Second);
                var newTrigger = TriggerBuilder.Create()
                    .WithIdentity(triggerKey)
                    .StartAt(nextFireTime)
                    .ForJob(context.JobDetail)
                    .Build();
                await scheduler.RescheduleJob(triggerKey, newTrigger);
                await scheduler.ResumeTrigger(triggerKey);
            }
        }
    }
}
