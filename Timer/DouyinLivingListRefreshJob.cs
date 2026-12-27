using Quartz;

namespace WebApplicationAPI.Timer
{
    public class DouyinLivingListRefreshJob : IJob
    {
        public async Task Execute(IJobExecutionContext context)
        {
            var scheduler = context.Scheduler;
            var triggerKey = context.Trigger.Key;
            try
            {
                await scheduler.PauseTrigger(triggerKey);
                await Douyin.LivingDataMain.ApiRefeshStartAsync();
            }
            catch (Exception ex)
            {
                LogHelper.Info(ex.Message);
            }
            finally
            {
                var nextFireTime = DateBuilder.FutureDate(20, IntervalUnit.Second);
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
