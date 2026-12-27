using System.Diagnostics;
using System.Text;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Timer;

namespace WebApplicationAPI
{
    /// <summary>
    /// 加载
    /// </summary>
    public class LoadClass
    {
        /// <summary>
        /// 版本号
        /// </summary>
        public static string Version { get; set; } = "1.2.5";

        /// <summary>
        /// 程序启动前的动作
        /// </summary>
        public static void LoadMainBefore() 
        {
            //免责声明
            //Disclaimers();
            //初始化日志
            LogHelper.ConfigureLog();
            //初始化配置文件
            CreatJson.VerifyBasicFile();
            //初始化数据库
            MySQLClass.MySqlLoader();
            //设置成图内存
            PicturesMain.ImgMemory();
            //注册定时事件
            TimerManager.StartJob();
            //注册自定义编码提供程序
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            LogHelper.Info($"当前 MIAOYU API 版本 - v{Version}，最大监听数量 {Deployment.MaxListenCount}");
        }

        /// <summary>
        /// 免责声明
        /// </summary>
        private static void Disclaimers() 
        {
            Console.WriteLine("YU API 使用条款须知\r\n感谢您使用YU API。为了保障您的权益并明确相关责任，请仔细阅读以下免责声明：\r\n\r\n1. 免责声明范围\r\nYU API（以下简称“本软件”）由个人开发并提供服务。本软件目前仅依靠用户赞助进行维护和运营，未涉及任何其他商业活动或资金来源。\r\n\r\n2. 非商业用途\r\n本软件仅供用户进行交流和学习使用，任何商业用途均需获得开发者的明确授权。用户不得将本软件用于任何形式的商业活动，包括但不限于出售、出租、或以其他方式获取经济利益。\r\n\r\n3. 资金相关\r\n本软件的运营资金来源仅限于用户的自愿赞助。开发者不会以任何方式向用户收取费用，也不提供任何形式的付费服务。用户赞助的资金将用于软件的维护和改进，但开发者不对赞助金额的使用作出详细披露。\r\n\r\n4. 服务提供\r\n本软件旨在为用户提供便捷的API服务。尽管我们尽力确保服务的稳定性和准确性，但我们不对服务的持续性、无误性或特定需求的满足作出任何保证。\r\n\r\n5. 风险承担\r\n用户明确同意使用本软件服务所存在的风险将完全由用户个人承担。本软件对用户因使用或无法使用本软件而导致的直接或间接损失不承担任何责任，包括但不限于数据丢失、业务中断或其他商业损失。\r\n\r\n6. 数据安全\r\n我们致力于保护用户的数据安全，但不保证数据在传输和存储过程中的绝对安全。用户应妥善管理和备份其数据，对于因数据泄露、丢失或损坏所引起的任何损失，本软件不承担任何责任。\r\n\r\n7. 第三方链接\r\n本软件可能包含指向其他网站或资源的链接。这些链接仅为用户提供便利，本软件对这些外部资源的内容、隐私政策或做法不负任何责任。\r\n\r\n8. 使用限制\r\n用户不得利用本软件从事任何违反法律法规的活动，包括但不限于发布或传输非法、有害、威胁性、侵权、诽谤或其他不良信息。\r\n\r\n9. 反编译声明\r\n严禁用户对本软件进行反编译、反汇编或其他任何形式的逆向工程。任何试图破解、修改或破坏本软件正常功能的行为将被视为严重违约和违法行为。此类行为不仅会导致您失去使用本软件的权利，还将承担相应的法律责任。开发者保留追究相关法律责任的权利，以保护软件的知识产权和其他用户的正当权益。\r\n\r\n10. 免责声明变更\r\n本软件保留随时修改本免责声明的权利。修改后的内容将会在本页面进行更新，用户应定期访问以了解最新条款。\r\n\r\n严重性说明\r\n未经授权将本软件用于商业用途、进行违法活动、反编译或其他违反本免责声明的行为，将视为严重违约和违法行为，可能会导致您失去使用本软件的权利。开发者保留追究相关法律责任的权利，以维护自身合法权益和其他用户的正当权益。");
            Console.WriteLine("\r\n您是否同意该条款？（Y/N）");
            string WriteText = Console.ReadLine();
            if (!WriteText.Equals("y", StringComparison.CurrentCultureIgnoreCase))
                Process.GetCurrentProcess().Kill();
            Console.WriteLine("您已同意上述条款");
            Thread.Sleep(3000);
            Console.Clear();
        }
    }
}
