using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Memory;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.CreatPictures
{
    /// <summary>
    /// 图片初始类
    /// </summary>
    public class PicturesMain
    {
        /// <summary>
        /// 设置成图内存
        /// </summary>
        public static void ImgMemory() 
        {
            LogHelper.TyrError(() =>
            {
                if (!string.IsNullOrEmpty(Config.ImgMemory))
                {
                    LogHelper.Info("正在设置成图最大内存...");
                    Configuration.Default.MemoryAllocator = MemoryAllocator.Create(new MemoryAllocatorOptions()
                    {
                        MaximumPoolSizeMegabytes = Convert.ToInt32(Config.ImgMemory)
                    });
                }
            });
        }

        ///// <summary>
        ///// 设置图片质量
        ///// </summary>
        //public static void ImgQuality()
        //{
        //    LogHelper.TyrError(() =>
        //    {
        //        if (!string.IsNullOrEmpty(Config.ImgMemory))
        //        {
        //            //判断是否在1-100之间
        //            if (!(Config.Quality > 0 && Config.Quality <= 100))
        //            {
        //                LogHelper.Info("图片质量填写错误！已设置为100！");
        //                Config.Quality = 100;
        //            }
        //        }
        //    });
        //}
    }
}
