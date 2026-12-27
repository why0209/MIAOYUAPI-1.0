using Quartz;
using Quartz.Impl;

namespace WebApplicationAPI.Timer
{
    /// <summary>
    /// 定时任务
    /// </summary>
    public class TimerManager
    {
        private static ISchedulerFactory schedulerFactory;
        private static IScheduler scheduler;

        /// <summary>
        /// 启动定时任务
        /// </summary>
        public static void StartJob()
        {
            schedulerFactory = new StdSchedulerFactory();
            scheduler = schedulerFactory.GetScheduler().Result;
            scheduler.Start();
            StartUpdateJob(scheduler);
            LivingListRefreshJob(scheduler);
            //DouyinLivingListRefreshJob(scheduler);
        }

        /// <summary>
        /// 定时更新
        /// </summary>
        /// <param name="scheduler"></param>
        private static void StartUpdateJob(IScheduler scheduler)
        {
            //随机触发时间
            string dt12 = DateTime.Now.ToString("hh");
            int dt24 = Convert.ToInt32(dt12) + 12;
            dt24 = dt24 == 24 ? 0 : dt24;
            int dtMiu = DateTime.Now.Minute;

            LogHelper.Info($"正在初始化定时更新任务 - {dt12}/{dt24} {dtMiu}...");
            IJobDetail job = JobBuilder.Create<UpdateJob>().Build();
            ITrigger trigger = TriggerBuilder.Create()
                .WithIdentity("UpdateTrigger", "DailyGroup")
                .StartNow()
                .WithCronSchedule($"0 {dtMiu} {dt12},{dt24} * * ? ")
                .Build();
            scheduler.ScheduleJob(job, trigger).Wait();
        }

        /// <summary>
        /// API列表刷新任务 15秒刷新一次
        /// </summary>
        /// <param name="scheduler"></param>
        private static void LivingListRefreshJob(IScheduler scheduler) 
        {
            IJobDetail job = JobBuilder.Create<LivingListRefreshJob>().Build();
            ITrigger trigger = TriggerBuilder.Create()
                .WithIdentity("LivingListRefreshJob", "Bili")
                .WithSimpleSchedule(x => x
                .WithIntervalInSeconds(15)
                .RepeatForever())
                .Build();
            scheduler.ScheduleJob(job, trigger).Wait();
        }

        /// <summary>
        /// DOUYIN API列表刷新任务 20秒刷新一次
        /// </summary>
        /// <param name="scheduler"></param>
        private static void DouyinLivingListRefreshJob(IScheduler scheduler)
        {
            IJobDetail job = JobBuilder.Create<DouyinLivingListRefreshJob>().Build();
            ITrigger trigger = TriggerBuilder.Create()
                .WithIdentity("DouyinLivingListRefreshJob", "Douyin")
                .WithSimpleSchedule(x => x
                .WithIntervalInSeconds(20)
                .RepeatForever())
                .Build();
            scheduler.ScheduleJob(job, trigger).Wait();
        }
    }
}
