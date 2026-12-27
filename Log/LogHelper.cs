using log4net.Config;
using log4net.Repository;
using log4net;
using System.Diagnostics;

namespace WebApplicationAPI
{
    /// <summary>
    /// Logger日志
    /// </summary>
    public static class LogHelper
    {
        private static readonly string RepositoryName = "NETCoreRepository";
        private static readonly string ConfigFile = "log4net.config";

        private static ILog RollingLog { get; set; }
        private static ILog ConsoleLog { get; set; }
        private static ILog FileLog { get; set; }
        private static ILoggerRepository Repository { get; set; }

        /// <summary>
        /// 初始配置
        /// </summary>
        public static void ConfigureLog()
        {
            Repository = LogManager.CreateRepository(RepositoryName);
            XmlConfigurator.Configure(Repository, new FileInfo(ConfigFile));
            RollingLog = LogManager.GetLogger(RepositoryName, "RollingLog");
            ConsoleLog = LogManager.GetLogger(RepositoryName, "ConsoleLog");
            FileLog = LogManager.GetLogger(RepositoryName, "FileLog");
        }

        /// <summary>
        /// 提示
        /// </summary>
        /// <param name="message"></param>
        public static void Info(string message)
        {
            FileLog.Info(message);
            ConsoleLog.Info(message);
        }

        /// <summary>
        /// 错误
        /// </summary>
        /// <param name="ex"></param>
        public static void Error(Exception ex)
        {
            // 只记录异常的消息
            string logMsg = ex.Message;
            RollingLog.Error(logMsg);
            ConsoleLog.Error(logMsg);

            // 如果确实需要在某些情况下记录完整的异常（包括堆栈信息），可以考虑添加一个日志级别的检查
            // 例如，在调试模式下记录更详细的信息
            if (Debugger.IsAttached)
            {
                // 在调试模式下，记录完整的异常信息
                RollingLog.Debug(ex.ToString());
                ConsoleLog.Debug(ex.ToString());
            }

            // 延时后结束进程的逻辑保持不变
            Thread.Sleep(3000);
            Process.GetCurrentProcess().Kill();
        }

        /// <summary>
        /// 错误
        /// </summary>
        /// <param name="ex"></param>
        /// <param name="paramStr"></param>
        public static void Error(Exception ex, string paramStr)
        {
            // 在记录时同样只包含异常的消息和额外的参数信息，不包含堆栈跟踪
            string logMsg = $"{ex.Message}\r\nparam：{paramStr}";
            RollingLog.Error(logMsg);
            ConsoleLog.Error(logMsg);

            // 调试模式下记录更详细的信息
            if (Debugger.IsAttached)
            {
                RollingLog.Debug($"{ex}\r\nparam：{paramStr}");
                ConsoleLog.Debug($"{ex}\r\nparam：{paramStr}");
            }

            // 延时后结束进程的逻辑保持不变
            Thread.Sleep(3000);
            Process.GetCurrentProcess().Kill();
        }

        /// <summary>
        /// 致命错误处理
        /// </summary>
        /// <param name="ex"></param>
        public static void TyrError(Action ex) 
        {
            try
            {
                ex();
            }
            catch (Exception pEx)
            {
                Error(pEx);
            }
        }

        /// <summary>
        /// 警告处理
        /// </summary>
        /// <param name="ex"></param>
        public static void TyrInfo(Action ex)
        {
            try
            {
                ex();
            }
            catch (Exception pEx)
            {
                Info(pEx.Message);
            }
        }
    }
}
