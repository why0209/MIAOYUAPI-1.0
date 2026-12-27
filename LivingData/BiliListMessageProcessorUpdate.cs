using NetTaste;
using SqlSugar;
using System.Collections.Concurrent;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.LivingData
{
    public class BiliListMessageProcessorUpdate
    {
        private static readonly ConcurrentQueue<Living_list> messageQueue = new();
        private static readonly SemaphoreSlim semaphore = new(0);
        private static CancellationTokenSource cancellationTokenSource;
        private static bool isProcessing = false;
        private static readonly object lockObj = new();
        public static int ListCount = 0;
        public static int UpdateListCount = 0;

        /// <summary>
        /// MySQL 配置
        /// </summary>
        private static readonly ConnectionConfig connConfig = new()
        {
            ConnectionString = Config.MySQL,
            DbType = DbType.MySql,
            IsAutoCloseConnection = true
        };

        /// <summary>
        /// 将消息添加到队列
        /// </summary>
        public static void EnqueueMessage(Living_list message)
        {
            messageQueue.Enqueue(message);
            semaphore.Release();
        }

        /// <summary>
        /// 启动后台任务
        /// </summary>
        public static void StartProcessing()
        {
            if (!isProcessing)
            {
                isProcessing = true;
                cancellationTokenSource = new CancellationTokenSource();
                Task.Run(() => InsertQueueAsync(cancellationTokenSource.Token));
            }
        }

        private const int batchSizeHigh = 1000; // 高峰期批量插入阈值
        private const int batchSizeLow = 500; // 低峰期批量插入阈值
        private const int highTrafficFlushInterval = 500; // 高峰期：500ms 触发
        private const int lowTrafficFlushInterval = 3000; // 低流量：3秒后强制插入

        /// <summary>
        /// 处理全局队列，批量插入数据库 (顺序执行)
        /// </summary>
        private static async Task InsertQueueAsync(CancellationToken cancellationToken)
        {
            List<Living_list> batchList = [];
            DateTime lastInsertTime = DateTime.UtcNow;
            while (!cancellationToken.IsCancellationRequested)
            {
                await semaphore.WaitAsync(cancellationToken);
                while (messageQueue.TryDequeue(out var item))
                {
                    batchList.Add(item);
                    DateTime now = DateTime.UtcNow;
                    if (batchList.Count >= batchSizeHigh ||
                        (batchList.Count >= batchSizeLow && (now - lastInsertTime).TotalMilliseconds >= highTrafficFlushInterval) ||
                        ((now - lastInsertTime).TotalMilliseconds >= lowTrafficFlushInterval))
                    {
                        lastInsertTime = now;
                        ListCount = batchList.Count;
                        ProcessBatch(batchList);
                        batchList.Clear();
                    }
                }
                if (batchList.Count > 0 && (DateTime.UtcNow - lastInsertTime).TotalMilliseconds >= lowTrafficFlushInterval)
                {
                    ListCount = batchList.Count;
                    ProcessBatch(batchList);
                    batchList.Clear();
                    lastInsertTime = DateTime.UtcNow;
                }
            }
            isProcessing = false;
        }

        /// <summary>
        /// 批量更新数据库 (保证顺序执行)
        /// </summary>
        private static void ProcessBatch(List<Living_list> batchList)
        {
            if (batchList.Count == 0) return;
            try
            {
                lock (lockObj)
                {
                    using SqlSugarClient db = new(connConfig);
                    //优化插入条数 减轻MySQL负担
                    Dictionary<int, Living_list> result = [];
                    batchList.ForEach(item => 
                    {
                        result[item.Id] = item;
                    });
                    List<Living_list> outList = [.. result.Values];
                    UpdateListCount = db.Updateable(outList).IgnoreColumns(it => it.End_time).ExecuteCommand();
                }
                //Console.WriteLine($"MySQL 批量更新 - {batchList.Count} 条");
            }
            catch (Exception ex)
            {
                LogHelper.Info($"MySQL BILI 批量更新失败: {ex}");
            }
        }

        /// <summary>
        /// 手动停止后台任务
        /// </summary>
        public static void StopProcessing()
        {
            if (isProcessing)
            {
                cancellationTokenSource.Cancel();
                isProcessing = false;
            }
        }
    }
}
