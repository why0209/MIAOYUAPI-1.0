using SqlSugar;
using System.Collections.Concurrent;
using System.Timers;

namespace WebApplicationAPI.LivingData
{
    public class BiliListMessageProcessor<T> where T : class, new()
    {
        private static readonly ConcurrentQueue<T> messageQueue = new();
        private static readonly SemaphoreSlim semaphore = new(0);
        private static CancellationTokenSource cancellationTokenSource;
        private static bool isProcessing = false;
        public static int ListCount = 0;

        /// <summary>
        /// MySQL
        /// </summary>
        private static ConnectionConfig connConfig = new()
        {
            ConnectionString = Config.MySQL,
            DbType = DbType.MySql,
            IsAutoCloseConnection = true
        };

        /// <summary>
        /// 将消息添加到队列
        /// </summary>
        public static void EnqueueMessage(T message)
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

        const int batchSizeHigh = 1000;
        const int batchSizeLow = 500;
        const int highTrafficFlushInterval = 500;
        const int lowTrafficFlushInterval = 3000;

        /// <summary>
        /// 处理队列并批量插入数据库
        /// </summary>
        private static async Task InsertQueueAsync(CancellationToken cancellationToken)
        {
            List<T> batchList = [];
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
                        var batchToInsert = new List<T>(batchList);
                        batchList.Clear();
                        lastInsertTime = now;

                        ListCount = batchToInsert.Count;

                        if (batchToInsert.Count >= batchSizeHigh)
                        {
                            LogHelper.Info($"MySQL 高峰插入 - {batchToInsert.Count} 条");
                            _ = Task.Run(() => InsertBatchAsync(batchToInsert));
                        }
                        else
                        {
                            //Console.WriteLine($"MySQL 平峰插入 - {batchToInsert.Count} 条");
                            await InsertBatchAsync(batchToInsert);
                        }
                    }
                }

                DateTime currentTime = DateTime.UtcNow;
                if (batchList.Count > 0 && (currentTime - lastInsertTime).TotalMilliseconds >= lowTrafficFlushInterval)
                {
                    //Console.WriteLine($"MySQL 剩余数据插入 - {batchList.Count} 条");
                    await InsertBatchAsync(batchList);
                    ListCount = batchList.Count;
                    batchList.Clear();
                    lastInsertTime = currentTime;
                }
            }
            isProcessing = false;
        }

        /// <summary>
        /// 批量插入数据库
        /// </summary>
        private static async Task InsertBatchAsync(List<T> batchList)
        {
            try
            {
                using SqlSugarClient db = new(connConfig);
                ListCount = await db.Insertable(batchList).ExecuteCommandAsync();
            }
            catch (Exception ex)
            {
                LogHelper.Info($"MySQL 批量插入失败: {ex}");
            }
        }

        /// <summary>
        /// 停止后台任务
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
