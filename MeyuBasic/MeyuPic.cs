using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.BiliBasic;
using SqlSugar;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;

namespace WebApplicationAPI.MeyuBasic
{
    /// <summary>
    /// MEYU PIC
    /// </summary>
    public class MeyuPic
    {
        /// <summary>
        /// 图库总数
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> MeyuPicturesCountAsync()
        {
            BasicTools basicTools = new();
            int Count = await MySQLTools.Table.Queryable<Meyu>().CountAsync();
            return CreatBiliTools.ReturnInfo(basicTools.SplitNumber(Count), JObjectCode.Warn);
        }

        /// <summary>
        /// 随机图库
        /// </summary>
        /// <param name="sigle">是否封装</param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> MeyuPicturesRedomAsync(bool sigle)
        {
            BasicTools basicTools = new();
            Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
            Image<Rgba32> Img = MeyuClass.LoadImageFromUrl(My.Picurl);
            //失效图片
            if (Img == null)
            {
                //删除
                await MySQLTools.Table.Deleteable<Meyu>().Where(t => t.Picurl == My.Picurl).ExecuteCommandAsync();
                //返回
                return CreatBiliTools.ReturnInfo("该图片已失效！", JObjectCode.Error);
            }
            //封装
            if (sigle)
            {
                int Width = Img.Width;
                int Height = Img.Height;
                //判断图片方向
                MeyuClass.PictureDirection(ref Width, ref Height);
                // 重设宽高并设置填充类型
                Img.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Width, Height),
                    Mode = ResizeMode.Crop,
                    PadColor = Color.White,
                    Compand = true,
                    Position = AnchorPositionMode.Center,
                    Sampler = KnownResamplers.Lanczos3
                }));
                // 使用 GradientBrush 创建线性渐变
                var brush = new LinearGradientBrush(
                    new PointF(0, Height),
                    new PointF(0, 0),
                    GradientRepetitionMode.Repeat,
                    new ColorStop(1f, Color.Transparent),
                    new ColorStop(0.7f, Color.Transparent),
                    new ColorStop(0.05f, Color.White));
                // 将渐变应用于图像
                Img.Mutate(x => x.Fill(brush));
                //底部文字
                MeyuClass.CreatButtomTime(ref Img, My.Title);
            }
            return Img;
        }
    }
}
