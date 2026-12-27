using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using WebApplicationAPI.CreatPictures;
using SqlSugar;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.MenuBasic
{
    /// <summary>
    /// MENU PIC
    /// </summary>
    public class MenuPic
    {
        /// <summary>
        /// 菜单图片
        /// </summary>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> MenuListAsync() 
        {
            int Height = 300;
            //预计算图片高度
            foreach (var data in MenuListKey.KeyValueMenuList) 
            {
                List<string> strings = data.Value;
                int Ht = 150 * (int)Math.Ceiling((double)strings.Count / 4) + 80;
                Height += Ht + 40;
            }
            Image<Rgba32> Img = new(1890, Height, Color.White);
            //绘制背景
            Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
            using Image<Rgba32> imageBg = CreatBiliTools.LoadFaceImageFromUrl(My.Picurl, 1890, Height);
            if (imageBg != null)
            {
                Img.Mutate(
                    x => x.DrawImage(
                        imageBg,
                        new Point(0, 0),
                        1
                        )
                    );
            }
            //裁剪配色
            int startX = 150;
            int startY = 20;
            int cropWidth = 1200;
            int cropHeight = 250;
            using Image<Rgba32> croppedImage = Img.Clone(ctx => ctx.Crop(new Rectangle(startX, startY, cropWidth, cropHeight)));
            int whitePixelCount = 0;
            int blackPixelCount = 0;
            Color TextColor = Color.White;
            Color TextColorBg = Color.FromRgba(0, 0, 0, 50);
            for (int y = 0; y < croppedImage.Height; y++)
            {
                for (int x = 0; x < croppedImage.Width; x++)
                {
                    if (IsWhiteOrGray(croppedImage[x, y]))
                    {
                        whitePixelCount++;
                    }
                    else if (IsBlackOrGray(croppedImage[x, y]))
                    {
                        blackPixelCount++;
                    }
                }
            }
            // 根据像素数量决定文字颜色
            if (whitePixelCount > blackPixelCount)
            {
                TextColor = Color.Black;
                TextColorBg = Color.FromRgba(10, 10, 10, 50);
            }
            //绘制顶部文字
            Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontNameItalic120)
                    {
                        Origin = new PointF(150, 20),
                        Dpi = 130
                    },
                    "MIAOYU API",
                    TextColorBg)
            .DrawText(
                    new(BiliFonts.FontNameItalic120)
                    {
                        Origin = new PointF(145, 15),
                        Dpi = 130
                    },
                    "MIAOYU API",
                    TextColor));
            //绘制顶部小文字
            Img.Mutate(x => x.DrawText(
                    new(BiliFonts.FontNscs30)
                    {
                        Origin = new PointF(170, 230),
                        Dpi = 100
                    },
                    $"v {LoadClass.Version}",
                    TextColorBg)
            .DrawText(
                    new(BiliFonts.FontNscs30)
                    {
                        Origin = new PointF(167, 227),
                        Dpi = 100
                    },
                    $"v {LoadClass.Version}",
                    TextColor));
            //每个圆角矩形上下间隔
            int ReLine = 40;
            int ReWidth = 300;
            //遍历
            foreach (var data in MenuListKey.KeyValueMenuList)
            {
                List<string> strings = data.Value;
                Image<Rgba32> ReImg = CreatBiliTools.LoadRoundedRectangle(strings.Count);
                //绘制圆角矩形
                Img.Mutate(
                    x => x.DrawImage(
                        ReImg,
                        new Point(100, ReWidth),
                        0.6f
                        ));
                //绘制表头文字
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNscs48)
                        {
                            Origin = new PointF(150, ReWidth + 12),
                        },
                        data.Key,
                        Color.White));
                //文字初始X,Y
                int LinrAdd = 1690 / 4;
                int FontX = 230;
                int FontY = ReWidth + 140;
                Random random = new();
                //遍历子项
                for (int i = 0; i < strings.Count; i++)
                {
                    //每四个一换行
                    if (i % 4 == 0 && i != 0)
                    {
                        FontY += 150;
                        FontX = 230;
                    }
                    //绘制表头文字
                    Img.Mutate(x => x.DrawText(
                        new(CreatBiliTools.ResizeToFit(
                            strings[i], CreatBiliTools.FontNameBlodPath, 50, 250))
                        {
                            Origin = new PointF(FontX, FontY)
                        },
                        strings[i],
                        Color.White));
                    ////绘制表头文字
                    //Img.Mutate(x => x.DrawText(
                    //        new(BiliFonts.FontEmjoy50)
                    //        {
                    //            Origin = new PointF(FontX, FontY),
                    //        },
                    //        strings[i],
                    //        Color.White));
                    //随机图
                    int randomNumber = random.Next(0, 9);
                    //绘制表头图片 随机
                    Img.Mutate(
                        x => x.DrawImage(
                            CreatBiliTools.LoadFaceImageFromPath($@"{CreatBiliTools.PictureMenuPath}/teath/{randomNumber}.png", 100),
                            new Point(FontX - 110, FontY - 40),
                            1
                            )
                        );
                    FontX += LinrAdd;
                }
                //计算下一个矩形的位置
                ReWidth += ReImg.Height + ReLine;
            }
            return Img;
        }

        static bool IsWhiteOrGray(Rgba32 pixel)
        {
            return (pixel.R >= 200 && pixel.G >= 200 && pixel.B >= 200) &&
                   (Math.Abs(pixel.R - pixel.G) < 10 && Math.Abs(pixel.G - pixel.B) < 10 && Math.Abs(pixel.R - pixel.B) < 10);
        }

        static bool IsBlackOrGray(Rgba32 pixel)
        {
            return (pixel.R <= 55 && pixel.G <= 55 && pixel.B <= 55) &&
                   (Math.Abs(pixel.R - pixel.G) < 10 && Math.Abs(pixel.G - pixel.B) < 10 && Math.Abs(pixel.R - pixel.B) < 10);
        }
    }
}
