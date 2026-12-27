using Google.Protobuf.WellKnownTypes;
using StackExchange.Redis;

namespace WebApplicationAPI.Redis
{
    /// <summary>
    /// Redis 帮助类
    /// </summary>
    public class RedisHelper
    {
        /// <summary>
        /// 线程安全
        /// </summary>
        private static Lazy<ConnectionMultiplexer> lazyConnection = new(() =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Config.Redis))
                {
                    return null;
                }
                return ConnectionMultiplexer.Connect(Config.Redis);
            }
            catch
            {
                return null;
            }
        });

        /// <summary>
        /// 文件夹名
        /// </summary>
        
        private static string folderName = "yuapi";

        /// <summary>
        /// RedisConnection
        /// </summary>
        public static ConnectionMultiplexer RedisConnection => lazyConnection.Value;

        /// <summary>
        /// 根据数据库编号获取数据库实例
        /// </summary>
        /// <param name="db"></param>
        /// <returns></returns>
        public static IDatabase GetDatabase(int db = -1) // 默认值 -1 表示使用默认数据库
        {
            return RedisConnection.GetDatabase(db);
        }

        /// <summary>
        /// 获取数据
        /// </summary>
        /// <param name="key"></param>
        /// <param name="db"></param>
        /// <returns></returns>
        public static string Get(string key, int db = -1)
        {
            try
            {
                return GetDatabase(db).StringGet($"{folderName}:{key}");
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 设置键值对，并可选择设置过期时间。
        /// </summary>
        /// <param name="key">键名</param>
        /// <param name="value">值</param>
        /// <param name="expireDays">过期时间（天数），默认为0，表示不设置过期时间</param>
        /// <param name="db">数据库编号，默认为-1，使用默认数据库</param>
        /// <returns>是否设置成功</returns>
        public static bool Set(string key, string value, int expireDays = 0, int db = -1)
        {
            try
            {
                var database = GetDatabase(db);
                TimeSpan? expiry = expireDays > 0 ? TimeSpan.FromDays(expireDays) : (TimeSpan?)null;
                return database.StringSet($"{folderName}:{key}", value, expiry);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 数据是否存在
        /// </summary>
        /// <param name="key"></param>
        /// <param name="db"></param>
        /// <returns></returns>
        public static bool KeyExists(string key, int db = -1)
        {
            try
            {
                return GetDatabase(db).KeyExists($"{folderName}:{key}");
            }
            catch
            {
                return false;
            }
        }

        ///// <summary>
        ///// 删除Key
        ///// </summary>
        ///// <param name="key"></param>
        ///// <param name="db"></param>
        ///// <returns></returns>
        //public static bool KeyDelete(string key, int db = -1)
        //{
        //    try
        //    {
        //        LogHelper.Info($"删除缓存 - {key}");
        //        return GetDatabase(db).KeyDelete(key);
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Info($"在 Redis 中删除键出错: {ex.Message}");
        //        return false;
        //    }
        //}

        ///// <summary>
        ///// 添加元素
        ///// </summary>
        ///// <param name="key"></param>
        ///// <param name="value"></param>
        ///// <param name="db"></param>
        ///// <returns></returns>
        //public static long ListRightPush(string key, string value, int db = -1)
        //{
        //    try
        //    {
        //        return GetDatabase(db).ListRightPush(key, value);
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Info($"向 Redis 列表中添加元素出错: {ex.Message}");
        //        return 0;
        //    }
        //}

        ///// <summary>
        ///// 提取元素
        ///// </summary>
        ///// <param name="key"></param>
        ///// <param name="db"></param>
        ///// <returns></returns>
        //public static string ListLeftPop(string key, int db = -1)
        //{
        //    try
        //    {
        //        return GetDatabase(db).ListLeftPop(key);
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Info($"从 Redis 列表中弹出元素出错: {ex.Message}");
        //        return null;
        //    }
        //}

        ///// <summary>
        ///// 设置哈希路由
        ///// </summary>
        ///// <param name="key"></param>
        ///// <param name="field"></param>
        ///// <param name="value"></param>
        ///// <param name="db"></param>
        ///// <returns></returns>
        //public static bool HashSet(string key, string field, string value, int db = -1)
        //{
        //    try
        //    {
        //        return GetDatabase(db).HashSet(key, field, value);
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Info($"在 Redis 哈希表中设置元素出错: {ex.Message}");
        //        return false;
        //    }
        //}

        ///// <summary>
        ///// 获取哈希路由
        ///// </summary>
        ///// <param name="key"></param>
        ///// <param name="field"></param>
        ///// <param name="db"></param>
        ///// <returns></returns>
        //public static string HashGet(string key, string field, int db = -1)
        //{
        //    try
        //    {
        //        return GetDatabase(db).HashGet(key, field);
        //    }
        //    catch (Exception ex)
        //    {
        //        LogHelper.Info($"从 Redis 哈希表中获取元素出错: {ex.Message}");
        //        return null;
        //    }
        //}
    }
}
