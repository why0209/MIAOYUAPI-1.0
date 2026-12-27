using SixLabors.Fonts;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;
using Newtonsoft.Json.Linq;
using System.Text;
using Flurl.Http;


namespace WebApplicationAPI.CreatPictures
{

    /// <summary>
    /// BILI
    /// </summary>
    public static class CreatBiliTools
    {
        /// <summary>
        /// 运行目录
        /// </summary>
        public static string Path { get; } = Config.CurrentDirectory;

        /// <summary>
        /// 字体名称
        /// </summary>
        public static string FontEmjoy { get; } = "Source Han Sans CN + Symbola + Nowar Sans Classic Normal";

        /// <summary>
        /// 字体名称 2
        /// </summary>
        public static string FontNscs { get; } = "Noto Sans CJK JP";

        /// <summary>
        /// 斜体字体名称
        /// </summary>
        public static string FontNameItalic { get; } = "FoundrySterling-BookItalic";

        /// <summary>
        /// 小米字体
        /// </summary>
        public static FontFamily FontNameXiaoMi { get; } = new FontCollection().Add($@"{Path}/Font/MiSans VF.ttf");

        /// <summary>
        /// 思源黑体
        /// </summary>
        public static FontFamily FontNameBlodPath { get; } = new FontCollection().Add($@"{Path}/Font/SourceHanSansCN-Medium-2.otf");

        /// <summary>
        /// 图片目录
        /// </summary>
        public static string PicturePath { get; } = $@"{Path}/Pictures/bili/";

        /// <summary>
        /// 图片目录 2
        /// </summary>
        public static string PictureMenuPath { get; } = $@"{Path}/Pictures/menu/";

        /// <summary>
        /// 总督
        /// </summary>
        public static Image<Rgba32> PZd { get; } = Image.Load<Rgba32>($@"{PicturePath}/zd.png");

        /// <summary>
        /// 提督
        /// </summary>
        public static Image<Rgba32> PTd { get; } = Image.Load<Rgba32>($@"{PicturePath}/td.png");

        /// <summary>
        /// 舰长
        /// </summary>
        public static Image<Rgba32> PJz { get; } = Image.Load<Rgba32>($@"{PicturePath}/jz.png");

        /// <summary>
        /// 黄标
        /// </summary>
        public static Image<Rgba32> PHGr { get; } = Image.Load<Rgba32>($@"{PicturePath}/persony.png");

        /// <summary>
        /// 蓝标
        /// </summary>
        public static Image<Rgba32> PBGr { get; } = Image.Load<Rgba32>($@"{PicturePath}/personb.png");

        /// <summary>
        /// 直播标识
        /// </summary>
        public static Image<Rgba32> PLive { get; } = Image.Load<Rgba32>($@"{PicturePath}/livling.png");

        /// <summary>
        /// 查成分头部
        /// </summary>
        public static Image<Rgba32> PTop { get; } = Image.Load<Rgba32>($@"{PicturePath}/Component.png");

        /// <summary>
        /// 查成分头部 锁定
        /// </summary>
        public static Image<Rgba32> PTopLocked { get; } = Image.Load<Rgba32>($@"{PicturePath}/Locked.png");

        /// <summary>
        /// 查航海头部
        /// </summary>
        public static Image<Rgba32> PCap { get; } = Image.Load<Rgba32>($@"{PicturePath}/Captain.png");

        /// <summary>
        /// 查视频头部
        /// </summary>
        public static Image<Rgba32> PVideo { get; } = Image.Load<Rgba32>($@"{PicturePath}/video.png");

        /// <summary>
        /// 查房管头部
        /// </summary>
        public static Image<Rgba32> PFg { get; } = Image.Load<Rgba32>($@"{PicturePath}/management.png");

        /// <summary>
        /// 查粉丝团头部
        /// </summary>
        public static Image<Rgba32> PFansClub { get; } = Image.Load<Rgba32>($@"{PicturePath}/fansclub.png");

        /// <summary>
        /// 查牌子头部
        /// </summary>
        public static Image<Rgba32> PPai { get; } = Image.Load<Rgba32>($@"{PicturePath}/brand.png");

        /// <summary>
        /// 查充电头部
        /// </summary>
        public static Image<Rgba32> PCharge { get; } = Image.Load<Rgba32>($@"{PicturePath}/charge.png");

        /// <summary>
        /// 查关注头部
        /// </summary>
        public static Image<Rgba32> PFollow { get; } = Image.Load<Rgba32>($@"{PicturePath}/follow.png");

        /// <summary>
        /// 查藏品头部
        /// </summary>
        public static Image<Rgba32> PCollection { get; } = Image.Load<Rgba32>($@"{PicturePath}/collection.png");

        /// <summary>
        /// 查藏品头部
        /// </summary>
        public static Image<Rgba32> PDress { get; } = Image.Load<Rgba32>($@"{PicturePath}/dress.png");

        /// <summary>
        /// 菜单背景
        /// </summary>
        public static string MenuBg { get; } = $@"{PictureMenuPath}/bg.png";

        /// <summary>
        /// 正在直播标识
        /// </summary>
        public static Image<Rgba32> LivingTag { get; } = Image.Load<Rgba32>($@"{PicturePath}/living.png");

        /// <summary>
        /// 直播透明标识
        /// </summary>
        public static Image<Rgba32> LivingTmTag { get; } = Image.Load<Rgba32>($@"{PicturePath}/livingtmbg.png");

        /// <summary>
        /// 直播列表标识
        /// </summary>
        public static Image<Rgba32> LivingList { get; } = Image.Load<Rgba32>($@"{PicturePath}/livelist.png");

        /// <summary>
        /// 获取字体框数据
        /// </summary>
        /// <param name="text">文本</param>
        /// <param name="fontName">字体</param>
        /// <param name="FontSize">大小</param>
        /// <returns></returns>
        public static float GetFontsImage(string text, FontFamily fontName, float FontSize)
        {
            Font font = new(fontName, FontSize);
            FontRectangle FontsSize = TextMeasurer.MeasureSize(text, new TextOptions(font));
            return FontsSize.Width;
        }

        /// <summary>
        /// 调整字体大小
        /// </summary>
        /// <param name="text">文本</param>
        /// <param name="fontName">字体名称</param>
        /// <param name="fontSize">原始字体大小</param>
        /// <param name="maxWidth">最大宽度</param>
        /// <returns></returns>
        public static Font ResizeToFit(string text, FontFamily fontName, float fontSize, float maxWidth)
        {
            var textWidth = GetFontsImage(text, fontName, fontSize);
            while (textWidth >= maxWidth)
            {
                fontSize -= 0.1f;
                textWidth = GetFontsImage(text, fontName, fontSize);
            }
            return new Font(fontName, fontSize);
        }

        /// <summary>
        /// 生成时间/署名
        /// </summary>
        /// <param name="img"></param>
        /// <param name="HeightW"></param>
        /// <param name="ResultText"></param>
        /// <param name="color"></param>

        public static void CreatButtomTime(ref Image<Rgba32> img,int HeightW = 20,string ResultText = "",Color color = new Color())
        {
            RichTextOptions options = new(BiliFonts.FontNscs21)
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Origin = new PointF(img.Width / 2, img.Height - HeightW)
            };
            //如果颜色没被定义
            if (color == Color.FromRgba(0, 0, 0, 0))
            {
                color = Color.Black;
            }
            //是否有自定义内容？
            if (!string.IsNullOrEmpty(ResultText))
            {
                color = Color.Red;
            }
            //获取文字
            string Tips = Deployment.Value("TipsUrl") is { Length: > 0 } url ? url.GetStringAsync().GetAwaiter().GetResult() : string.Empty;
            // 在现有图片中央绘制文本
            img.Mutate(x => x.DrawText(
                options,
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {Tips}{ResultText}",
                color));
        }

        /// <summary>
        /// 生成顶部文本
        /// </summary>
        /// <param name="img"></param>
        /// <param name="text"></param>

        public static void CreatTopRank(ref Image<Rgba32> img, string text)
        {
            RichTextOptions options = new(ResizeToFit(text, FontNameXiaoMi, 60, img.Width - 20))
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Origin = new PointF(img.Width / 2, 60)
            };
            // 在现有图片中央绘制文本
            img.Mutate(x => x.DrawText(
                options,
                text,
                Color.Black));
        }

        /// <summary>
        /// 成图初始化
        /// </summary>
        /// <param name="Width"></param>
        /// <param name="Hight"></param>
        /// <param name="Text"></param>
        /// <param name="TextL"></param>
        /// <param name="Count"></param>
        /// <param name="FCount"></param>
        /// <param name="WidthF"></param>
        public static void CreatImgBasic(ref int Width, ref int Hight, ref int Text, ref int TextL, int Count, int FCount,int WidthF = 900)
        {
            //定义初始宽度高度
            Width = WidthF;
            Hight = 350 - FCount;
            Text = 350 - FCount;
            TextL = 80;
            //计算宽度/高度
            Width *= (int)Math.Ceiling(Count == 0 ? 1 : (double)Count / 200);
            //预留冗余
            int pHt = 15 * Count + 15 * Count + Hight + 40;
            Hight = pHt >= 6400 - FCount ? 6400 - FCount : pHt;
        }

        /// <summary>
        /// 成图初始化
        /// </summary>
        /// <param name="Width"></param>
        /// <param name="Hight"></param>
        /// <param name="Text"></param>
        /// <param name="TextL"></param>
        /// <param name="Count"></param>
        /// <param name="FCount"></param>
        /// <param name="WidthF"></param>
        /// <param name="Columns"></param>
        public static void CreatImgBasicBot(ref int Width, ref int Hight, ref int Text, ref int TextL, int Count, int FCount, int Columns = 0, int WidthF = 900)
        {
            Width = WidthF;
            Hight = 350 - FCount;
            Text = 350 - FCount;
            TextL = 80;
            int pCount = (Columns - 1) * 200 + Count;
            int columnWidth = (int)Math.Ceiling((double)pCount / 200);
            Width *= columnWidth;
            int pHt = 15 * Count + 15 * Count + Hight + 40;
            Hight = pHt >= 6400 - FCount ? 6400 - FCount : pHt;
        }


        /// <summary>
        /// 绘制标题图片
        /// </summary>
        /// <param name="Img"></param>
        /// <param name="TitleImg"></param>
        public static void CreatTitleImage(ref Image<Rgba32> Img, Image<Rgba32> TitleImg)
        {
            Img.Mutate(
                x => x.DrawImage(
                    TitleImg,
                    new Point(0, 0),
                    0.3f
                    )
                );
        }

        /// <summary>
        /// 绘制标题文字
        /// </summary>
        /// <param name="Img"></param>
        /// <param name="Face">头像</param>
        /// <param name="UF">UID/粉丝牌</param>
        /// <param name="FText">底部文字</param>
        public static void CreatTitleText(ref Image<Rgba32> Img, string Face, string UF, string FText)
        {
            //绘制名称/UID/粉丝牌
            Img.Mutate(x => x.DrawText(
                new(BiliFonts.FontNscs30)
                {
                    Origin = new PointF(235, 75),
                    LineSpacing = 1.2f
                },
                UF,
                Color.Black));
            Img.Mutate(x => x.DrawText(
                new(BiliFonts.FontNscs21)
                {
                    Origin = new PointF(80, 195),
                    LineSpacing = 1.3f
                },
                FText,
                Color.Black));
            //绘制头像/上方文字区域
            Img.Mutate(x => x.DrawImage(LoadFaceImageFromUrl(Face),
                    new Point(70, 30),
                    1
                ));
        }

        /// <summary>
        /// 成图初始化 图片类
        /// </summary>
        /// <param name="Width"></param>
        /// <param name="Hight"></param>
        /// <param name="Video"></param>
        /// <param name="VideoL"></param>
        /// <param name="Count"></param>
        /// <param name="FCount"></param>
        public static void CreatImgBasicPic(ref int Width, ref int Hight, ref int Video, ref int VideoL, int Count, int FCount)
        {
            //定义初始宽度高度
            Width = 900;
            Hight = 350 - FCount;
            Video = 350 - FCount;
            VideoL = 40;
            //计算宽度/高度 20为到多少换列
            Width *= (int)Math.Ceiling(Count == 0 ? 1 : (double)Count / 20);
            //预留冗余 200为图片高度 60为图片和图片上下间距 10为底部冗余
            int pHt = 200 * Count + 60 * Count + Hight - 10;
            Hight = pHt >= 5550 - FCount ? 5550 - FCount : pHt;
        }

        /// <summary>
        /// 查航海实现类
        /// </summary>
        /// <param name="pCount"></param>
        /// <param name="TextL"></param>
        /// <param name="Text"></param>
        /// <param name="guard_level"></param>
        /// <param name="uid"></param>
        /// <param name="Juid"></param>
        /// <param name="Img"></param>
        /// <param name="font"></param>
        /// <param name="text"></param>
        /// <param name="FCount"></param>
        /// <param name="Zd"></param>
        /// <param name="Td"></param>
        /// <param name="Jz"></param>
        public static void CreatCap(
            ref int pCount,
            ref int TextL,
            ref int Text,
            JToken guard_level,
            string uid,
            JToken Juid,
            ref Image<Rgba32> Img,
            Font font,
            string text,
            int FCount,
            ref int Zd,
            ref int Td,
            ref int Jz
            )
        {
            pCount++;
            int groupIndex = (pCount - 1) % 200;
            //绘制文字
            if (groupIndex == 0 && pCount != 1)
            {
                TextL += 900;
                Text = 350 - FCount;
            }
            Color pCr = Color.Black;
            //判断舰长、提督、总督
            int guard = (int)guard_level;
            switch (guard)
            {
                case 1:
                    pCr = Color.Red;
                    Zd++;
                    break;
                case 2:
                    pCr = Color.Purple;
                    Td++;
                    break;
                default:
                    Jz++;
                    break;
            }
            //自行上船
            if ((ulong)Juid == Convert.ToUInt64(uid))
            {
                pCr = Color.YellowGreen;
            }
            RichTextOptions options = new(font)
            {
                TextAlignment = TextAlignment.Center,
                //文字位置
                Origin = new PointF(TextL, Text)
            };
            //文字每次加
            Text += 30;
            //绘制文本
            Img.Mutate(x => x.DrawText(
                options,
                text,
                pCr));
        }

        /// <summary>
        /// 查房管实现类
        /// </summary>
        /// <param name="Img"></param>
        /// <param name="pCount"></param>
        /// <param name="pAnchorsL"></param>
        /// <param name="pAnchors"></param>
        /// <param name="FCount"></param>
        /// <param name="Face"></param>
        /// <param name="font"></param>
        /// <param name="font3"></param>
        /// <param name="Uname"></param>
        /// <param name="Zx"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="TextYOffical"></param>
        /// <param name="SmYOffical"></param>
        public static void CreatImageAnchors(
            ref Image<Rgba32> Img,
            ref int pCount,
            ref int pAnchorsL,
            ref int pAnchors,
            int FCount,
            string Face,
            Font font,
            Font font3,
            string Uname,
            string Zx,
            int Width = 200,
            int Height = 200,
            int TextYOffical = 0,
            int SmYOffical = 0)
        {
            pCount++;
            int groupIndex = (pCount - 1) % 20;
            //换列
            if (groupIndex == 0 && pCount != 1)
            {
                pAnchorsL += 900;
                pAnchors = 350 - FCount;
            }
            Point point = new(pAnchorsL, pAnchors);
            //头像不为空
            if (!string.IsNullOrEmpty(Face))
            {
                //绘制
                Img.Mutate(
                    x => x.DrawImage(
                        LoadFaceImageFromUrl(Face, Width, Height),
                        point,
                        1
                        )
                    );
            }
            Point point2 = new(pAnchorsL + 250 + TextYOffical, pAnchors);
            //名称
            Img.Mutate(
            x => x.DrawText(
                    new(font)
                    {
                        Origin = point2,
                        LineSpacing = 1.2f,
                        WrappingLength = 450,
                    },
                    Uname,
                    Color.Black)
                );
            Point point3 = new(pAnchorsL + 250 + TextYOffical, pAnchors + 160 + SmYOffical);
            //杂项
            Img.Mutate(
            x => x.DrawText(
                    new(font3)
                    {
                        Origin = point3,
                        LineSpacing = 1.2f,
                    },
                    Zx,
                    Color.Black)
                );
            pAnchors += 260;
        }

        /// <summary>
        /// 查粉丝团实现类
        /// </summary>
        /// <param name="pCount"></param>
        /// <param name="TextL"></param>
        /// <param name="Text"></param>
        /// <param name="guard_level"></param>
        /// <param name="uid"></param>
        /// <param name="Juid"></param>
        /// <param name="Img"></param>
        /// <param name="font"></param>
        /// <param name="text"></param>
        /// <param name="FCount"></param>
        /// <param name="Zd"></param>
        /// <param name="Td"></param>
        /// <param name="Jz"></param>
        public static void CreatFans(
            ref int pCount,
            ref int TextL,
            ref int Text,
            JToken guard_level,
            string uid,
            JToken Juid,
            ref Image<Rgba32> Img,
            Font font,
            string text,
            int FCount,
            ref int Zd,
            ref int Td,
            ref int Jz
            )
        {
            pCount++;
            int groupIndex = (pCount - 1) % 200;
            //绘制文字
            if (groupIndex == 0 && pCount != 1)
            {
                TextL += 900;
                Text = 350 - FCount;
            }
            Color pCr = Color.Black;
            //判断舰长、提督、总督
            int guard = (int)guard_level;
            Image<Rgba32> pIgGroup;
            switch (guard)
            {
                case 1:
                    pIgGroup = PZd;
                    pCr = Color.Red;
                    Zd++;
                    break;
                case 2:
                    pIgGroup = PTd;
                    pCr = Color.Purple;
                    Td++;
                    break;
                case 3:
                    pIgGroup = PJz;
                    pCr = Color.Blue;
                    Jz++;
                    break;
                default:
                    pIgGroup = null;
                    break;
            }
            //自行上船
            if ((ulong)Juid == Convert.ToUInt64(uid))
            {
                pCr = Color.YellowGreen;
            }
            RichTextOptions options = new(font)
            {
                TextAlignment = TextAlignment.Center,
                //文字位置
                Origin = new PointF(TextL, Text)
            };
            if (pIgGroup != null)
            {
                Point point = new(TextL - 30, Text - 5);
                Img.Mutate(
                    x => x.DrawImage(
                        pIgGroup,
                        point,
                        1f
                        )
                  );
            }
            //文字每次加
            Text += 30;
            //绘制文本
            Img.Mutate(x => x.DrawText(
                options,
                text,
                pCr));
        }

        /// <summary>
        /// 返回图片的错误信息
        /// </summary>
        /// <param name="text"></param>
        /// <param name="jObjectCode"></param>
        /// <returns></returns>
        public static Image<Rgba32> ReturnInfo(string text, JObjectCode jObjectCode)
        {
            string pBg = PicturePath;
            pBg += jObjectCode switch
            {
                JObjectCode.Warn => "info.png",
                JObjectCode.Error => "error.png",
                _ => "info.png",
            };
            using Image<Rgba32> Img = Image.Load<Rgba32>(pBg);
            Font font = SystemFonts.CreateFont(FontEmjoy, 35);
            RichTextOptions options = new(font)
            {
                TabWidth = 1,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                WrappingLength = Img.Width - 10,
                Origin = new PointF(Img.Width / 2, Img.Height / 2)
            };
            // 在现有图片中央绘制文本
            Img.Mutate(x => x.DrawText(
                options, text, Color.White));
            return Img.Clone();
        }

        /// <summary>
        /// 加载网络图片（头像）
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromUrl(string imageUrl)
        {
            using HttpClient client = new();
            try
            {
                byte[] imageData = client.GetByteArrayAsync(imageUrl).Result;
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                return image.Clone(x => x.ConvertToAvatar(new Size(150, 150), 75));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 图片圆角
        /// </summary>
        /// <param name="image"></param>
        /// <param name="RoundedCorners"></param>
        /// <returns></returns>
        public static void ImageRounded(ref Image<Rgba32> image, int RoundedCorners = 25)
        {
            //添加圆角效果
            image.Mutate(x => x
                .BackgroundColor(Color.Transparent) // 设置圆角部分的背景色
                .ApplyRoundedCorners(RoundedCorners) // 应用圆角效果
            );
        }

        /// <summary>
        /// 加载网络图片（头像）
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <param name="Size"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromUrl(string imageUrl, int Size)
        {
            using HttpClient client = new();
            try
            {
                byte[] imageData = client.GetByteArrayAsync(imageUrl).Result;
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                return image.Clone(x => x.ConvertToAvatar(new Size(Size, Size), Size / 2));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载网络图片（头像）
        /// </summary>
        /// <param name="imageData"></param>
        /// <param name="Size"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromUrl(byte[] imageData, int Size)
        {
            try
            {
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                return image.Clone(x => x.ConvertToAvatar(new Size(Size, Size), Size / 2));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载网络图片
        /// </summary>
        /// <param name="imageData"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="Radius"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromUrl(byte[] imageData, int Width, int Height, int Radius = 15)
        {
            try
            {
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Width, Height),
                    Mode = ResizeMode.Crop
                }));
                return image.Clone(x => x.ConvertToAvatar(new Size(Width, Height), Radius));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载圆角矩形
        /// </summary>
        /// <param name="Rd">个数</param>
        /// <returns></returns>
        public static Image<Rgba32> LoadRoundedRectangle(int Rd)
        {
            try
            {
                int Width = 1690;
                //要切的行数
                int Line = (int)Math.Ceiling((double)Rd / 4);
                int TopType = 80;
                int LinrAdd = Width / 4;
                int NewLine = 150;
                int Height = NewLine * Line + TopType;
                using Image<Rgba32> image = new(Width, Height, Color.Black);
                //头线
                image.Mutate(ctx => ctx
                    .DrawLine(Pens.Solid(Color.White, 1),
                    [new PointF() { X = 0, Y = TopType }, new PointF() { X = Width, Y = TopType }]));
                int AddX = LinrAdd;
                //竖线
                for (int i = 0; i < 3; i++)
                {
                    image.Mutate(ctx => ctx
                    .DrawLine(Pens.Solid(Color.White, 1),
                    [new PointF() { X = AddX, Y = TopType }, new PointF() { X = AddX, Y = Height }]));
                    AddX += LinrAdd;
                }
                int AddY = NewLine;
                //横线
                for (int i = 1; i < Line; i++)
                {
                    image.Mutate(ctx => ctx
                        .DrawLine(Pens.Solid(Color.White, 1),
                        [new PointF() { X = 0, Y = TopType + AddY }, new PointF() { X = Width, Y = TopType + AddY }]));
                    AddY += NewLine;
                }
                return image.Clone(x => x.ConvertToAvatar(new Size(Width, Height), 25));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载本地图片
        /// </summary>
        /// <param name="path"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromPath(string path, int Width, int Height)
        {
            try
            {
                using Image<Rgba32> image = Image.Load<Rgba32>(path);
                // 重设宽高并设置填充类型
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Width, Height),
                    Mode = ResizeMode.Crop, // 填充类型，可以根据需要选择
                    PadColor = Color.FromRgba(255, 182, 193, 200),
                    Compand = true, // 开启 gamma 校正，确保颜色的正确显示
                    Position = AnchorPositionMode.Center, // 填充位置，可以根据需要选择
                    Sampler = KnownResamplers.Lanczos3
                }));
                return image.Clone();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载本地图片
        /// </summary>
        /// <param name="path"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <param name="Round"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromPath(string path, int Width, int Height, int Round)
        {
            try
            {
                using Image<Rgba32> image = Image.Load<Rgba32>(path);
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Width, Height),
                    Mode = ResizeMode.Crop,
                }));
                return image.Clone(x => x.ConvertToAvatar(new Size(Width, Height), Round));
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载本地图片
        /// </summary>
        /// <param name="path"></param>
        /// <param name="Size"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromPath(string path, int Size)
        {
            try
            {
                using Image<Rgba32> image = Image.Load<Rgba32>(path);
                // 重设宽高并设置填充类型
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Size, Size),
                    Mode = ResizeMode.Crop, // 填充类型，可以根据需要选择
                    PadColor = Color.FromRgba(255, 182, 193, 200),
                    Compand = true, // 开启 gamma 校正，确保颜色的正确显示
                    Position = AnchorPositionMode.Center, // 填充位置，可以根据需要选择
                    Sampler = KnownResamplers.Lanczos3
                }).ConvertToAvatar(new Size(Size, Size), Size / 2));
                return image.Clone();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 换行
        /// </summary>
        /// <param name="text"></param>
        /// <param name="maxWidth"></param>
        /// <param name="textOptions"></param>
        /// <returns></returns>
        public static string WrapText(string text, float maxWidth, RichTextOptions textOptions)
        {
            var result = new StringBuilder();
            var currentLine = new StringBuilder();
            foreach (var character in text)
            {
                var potentialLine = new StringBuilder(currentLine.ToString());
                potentialLine.Append(character);
                var advanceWidth = TextMeasurer.MeasureAdvance(potentialLine.ToString(), textOptions).Width;
                if (advanceWidth <= maxWidth)
                {
                    currentLine.Append(character);
                }
                else
                {
                    if (currentLine.Length > 0)
                    {
                        result.AppendLine(currentLine.ToString());
                        currentLine.Clear();
                    }
                    currentLine.Append(character);
                }
            }
            if (currentLine.Length > 0)
            {
                result.AppendLine(currentLine.ToString());
            }
            return result.ToString();
        }

        /// <summary>
        /// 图片上换行
        /// </summary>
        /// <param name="image"></param>
        /// <param name="ptextWidth"></param>
        /// <param name="ImageHeight"></param>
        /// <param name="text"></param>
        /// <param name="font"></param>
        /// <param name="richTextOptions"></param>
        public static void WarpLineImg(ref Image<Rgba32> image, ref int ptextWidth, ref int ImageHeight, string text, Font font, RichTextOptions richTextOptions = null)
        {
            richTextOptions ??= new(font)
            {
                Origin = new PointF(20, ptextWidth),
                LineSpacing = 1.4f,
            };
            text = WrapText(text, 1890, richTextOptions);
            //字体高度
            float TextHeight = TextMeasurer.MeasureAdvance(text[..1], richTextOptions).Height;
            int Space = Math.Max(text.Split('\n').Length - 1, 1);
            int pWidth = Space * (int)TextHeight + (int)(richTextOptions.LineSpacing * 10);
            ImageHeight += pWidth;
            ptextWidth += pWidth;
            // 检查 image 是否为 null 或尺寸是否需要调整
            if (image == null || image.Width < 1920 || image.Height < ImageHeight)
            {
                var tempImage = image;
                image = new Image<Rgba32>(Math.Max(1920, tempImage?.Width ?? 0), Math.Max(ImageHeight, tempImage?.Height ?? 0), Color.White);
                if (tempImage != null)
                {
                    image.Mutate(ctx => ctx.DrawImage(tempImage, 1f));
                    tempImage.Dispose();
                }
            }
            image.Mutate(x => x.DrawText(
                    richTextOptions,
                    text,
                    Color.Black
                    ));
        }

        /// <summary>
        /// 加载网络图片（封面）
        /// </summary>
        /// <param name="imageUrl"></param>
        /// <param name="Width"></param>
        /// <param name="Height"></param>
        /// <returns></returns>
        public static Image<Rgba32> LoadFaceImageFromUrl(string imageUrl, int Width, int Height)
        {
            using HttpClient client = new();
            try
            {
                byte[] imageData = client.GetByteArrayAsync(imageUrl).Result;
                using Image<Rgba32> image = Image.Load<Rgba32>(imageData);
                // 重设宽高并设置填充类型
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(Width, Height),
                    Mode = ResizeMode.Crop, // 填充类型，可以根据需要选择
                    PadColor = Color.FromRgba(255, 182, 193, 200),
                    Compand = true, // 开启 gamma 校正，确保颜色的正确显示
                    Position = AnchorPositionMode.Center, // 填充位置，可以根据需要选择
                    Sampler = KnownResamplers.Lanczos3
                }));
                return image.Clone();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// mm:ss转换
        /// </summary>
        /// <param name="seconds"></param>
        /// <returns></returns>
        public static string ConvertSecondsToTimeFormat(int seconds)
        {
            if (seconds < 3600)
            {
                // 时间少于1小时，只显示 mm:ss
                int minutes = seconds / 60;
                int remainingSeconds = seconds % 60;
                return $"{minutes:00}:{remainingSeconds:00}";
            }
            else
            {
                // 时间达到或超过1小时，显示 hh:mm:ss
                int hours = seconds / 3600;
                int minutes = (seconds % 3600) / 60;
                int remainingSeconds = seconds % 60;
                return $"{hours:00}:{minutes:00}:{remainingSeconds:00}";
            }
        }

        #region 头像圆角扩展方法 
        /// <summary>
        /// 倒圆角
        /// </summary>
        /// <param name="context"></param>
        /// <param name="size"></param>
        /// <param name="cornerRadius"></param>
        /// <returns></returns>
        public static IImageProcessingContext ConvertToAvatar(this IImageProcessingContext context, Size size, float cornerRadius)
        {
            return context.Resize(new ResizeOptions
            {
                Size = size,
                Mode = ResizeMode.Crop,
            }).ApplyRoundedCorners(cornerRadius);
        }


        // This method can be seen as an inline implementation of an `IImageProcessor`:
        // (The combination of `IImageOperations.Apply()` + this could be replaced with an `IImageProcessor`)
        public static IImageProcessingContext ApplyRoundedCorners(this IImageProcessingContext context, float cornerRadius)
        {
            Size size = context.GetCurrentSize();
            IPathCollection corners = BuildCorners(size.Width, size.Height, cornerRadius);

            context.SetGraphicsOptions(new GraphicsOptions()
            {
                Antialias = true,
                // Enforces that any part of this shape that has color is punched out of the background
                AlphaCompositionMode = PixelAlphaCompositionMode.DestOut
            });

            // Mutating in here as we already have a cloned original
            // use any color (not Transparent), so the corners will be clipped
            foreach (IPath path in corners)
            {
                context = context.Fill(Color.Red, path);
            }

            return context;
        }

        public static IPathCollection BuildCorners(int imageWidth, int imageHeight, float cornerRadius)
        {
            // First create a square
            var rect = new RectangularPolygon(-0.5f, -0.5f, cornerRadius, cornerRadius);

            // Then cut out of the square a circle so we are left with a corner
            //IPath cornerTopLeft = rect.Clip(new EllipsePolygon(cornerRadius - 0.5f, cornerRadius - 0.5f, cornerRadius));

            IPath cornerTopLeft = rect.Clip(new EllipsePolygon(cornerRadius, cornerRadius, cornerRadius));

            // Corner is now a corner shape positions top left
            // let's make 3 more positioned correctly, we can do that by translating the original around the center of the image.

            float rightPos = imageWidth - cornerTopLeft.Bounds.Width + 1;
            float bottomPos = imageHeight - cornerTopLeft.Bounds.Height + 1;

            // Move it across the width of the image - the width of the shape
            IPath cornerTopRight = cornerTopLeft.RotateDegree(90).Translate(rightPos, 0);
            IPath cornerBottomLeft = cornerTopLeft.RotateDegree(-90).Translate(0, bottomPos);
            IPath cornerBottomRight = cornerTopLeft.RotateDegree(180).Translate(rightPos, bottomPos);

            return new PathCollection(cornerTopLeft, cornerBottomLeft, cornerTopRight, cornerBottomRight);
        }

        #endregion
    }
}
