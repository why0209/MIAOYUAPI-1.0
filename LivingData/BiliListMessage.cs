using SqlSugar;
using System.Collections.Concurrent;
using System.Timers;

namespace WebApplicationAPI.LivingData
{
    public class BiliListMessage<T> where T : class, new()
    {
        // 修改：队列存储 (T, CKey)
        private static readonly ConcurrentQueue<(T, string)> messageQueue = new();
        private static readonly SemaphoreSlim semaphore = new(0);
        private static CancellationTokenSource cancellationTokenSource;
        private static bool isProcessing = false;
        public static int ListCount = 0;

        /// <summary>
        /// MySQL 连接配置
        /// </summary>
        private static ConnectionConfig connConfig = new()
        {
            ConnectionString = Config.MySQLLivingData,
            DbType = DbType.MySql,
            IsAutoCloseConnection = true
        };

        /// <summary>
        /// 将消息添加到队列（需要传入 CKey）
        /// </summary>
        public static void EnqueueMessage(T message, string cKey)
        {
            messageQueue.Enqueue((message, cKey));  // 存入 (数据, CKey)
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
            List<(T, string)> batchList = [];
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
                        var batchToInsert = new List<(T, string)>(batchList);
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
                            await InsertBatchAsync(batchToInsert);
                        }
                    }
                }

                DateTime currentTime = DateTime.UtcNow;
                if (batchList.Count > 0 && (currentTime - lastInsertTime).TotalMilliseconds >= lowTrafficFlushInterval)
                {
                    await InsertBatchAsync(batchList);
                    ListCount = batchList.Count;
                    batchList.Clear();
                    lastInsertTime = currentTime;
                }
            }
            isProcessing = false;
        }

        /// <summary>
        /// 批量插入数据库（按 CKey 分组）
        /// </summary>
        private static async Task InsertBatchAsync(List<(T, string)> batchList)
        {
            try
            {
                using SqlSugarClient db = new(connConfig);

                // 按 CKey 分组
                var groupedData = batchList.GroupBy(x => x.Item2);

                foreach (var group in groupedData)
                {
                    string cKey = group.Key; // 获取外部传入的 CKey
                    var dataToInsert = group.Select(x => x.Item1).ToList(); // 提取数据

                    ListCount = await db.Insertable(dataToInsert)
                                         .AS(cKey)  // 使用传入的 CKey
                                         .ExecuteCommandAsync();
                }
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
