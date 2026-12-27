using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;
using WebApplicationAPI.CreatPictures;
using SqlSugar;
using WebApplicationAPI.MySQLData;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.DDBOT
{
    public class BOTPicClass
    {
        /// <summary>
        /// DDBOT LIST
        /// </summary>
        /// <param name="json"></param>
        public static async Task<Image<Rgba32>> ListAsync(string json)
        {
            try
            {
                JObject GetListData = await BOTJsonClass.ListJson(json);
                if (GetListData.Count == 0)
                {
                    throw new LivingDataException("暂无任何订阅");
                }
                List<int> ListDataCountSum = [];
                int LCount = 1;
                bool Aw = false;
                //遍历
                foreach (var item in GetListData)
                {
                    int Ig = 0;
                    if (Aw)
                    {
                        LCount++;
                    }
                    //换列
                    foreach (var item2 in item.Value)
                    {
                        Ig++;
                        foreach (var item1 in item2.Children().Children())
                        {
                            if (item.Key == "Bilibili" || item.Key == "Youtube")
                            {
                                Ig += 2;
                            }
                            else
                            {
                                Ig++;
                            }
                        }
                    }
                    ListDataCountSum.Add(Ig);
                    Aw = true;
                }
                //定义初始宽度高度
                int pWidths = 650;
                int pHights = 350;
                int pTexts = 350;
                int pTextLs = 80;
                int FCounts = 150;

                int TpTextLs = 0;
                int TpTexts = 0;
                int LCCount = 0;

                Color TextColor = Color.White;
                int UserBoxDataCount = ListDataCountSum.Max();
                bool First = false;
                //计数器
                int pCounts = 0;
                CreatBiliTools.CreatImgBasicBot(ref pWidths, ref pHights, ref pTexts, ref pTextLs, UserBoxDataCount, FCounts, LCount, 650);
                //绘图
                Image<Rgba32> Img = new(pWidths, pHights + 50, Color.White);
                Meyu My = await MySQLTools.Table.Queryable<Meyu>().Take(1).OrderBy(st => SqlFunc.GetRandom()).FirstAsync();
                using Image<Rgba32> imageBg = CreatBiliTools.LoadFaceImageFromUrl(My.Picurl, pWidths, pHights + 50);
                if (imageBg != null)
                {
                    Img.Mutate(
                        x => x.DrawImage(
                            imageBg,
                            new Point(0, 0),
                            0.8f
                            )
                        );
                }
                ConvertToAvatarImg(ref Img, Img.Height - 35, 10, 30);
                //遍历
                foreach (var item in GetListData)
                {
                    //最外层 Bilibili、Weibo...
                    string Type = item.Key;
                    pCounts = 0;
                    if (First)
                    {
                        pTextLs += 650;
                        pTexts = 350 - FCounts;
                    }
                    TpTextLs = pTextLs;
                    TpTexts = pTexts;
                    First = true;
                    foreach (var item1 in item.Value)
                    {
                        //A-Z
                        TextColor = Color.Red;
                        //判断换行
                        pCounts++;
                        if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                        {
                            pTextLs += 650;
                            pTexts = 350 - FCounts;
                        }
                        //A-Z绘制
                        Img.Mutate(x => x.DrawText(new(BiliFonts.FontNameItalic60)
                        {
                            Origin = new PointF(pTextLs - 15, pTexts - 10),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        item1.ToObject<JProperty>().Name,
                        Color.FromRgba(0, 255, 0, 200)));
                        //文字每次加
                        pTexts += 30;
                        foreach (var item3 in item1.Children().Children())
                        {
                            LCCount++;
                            if (Type == "Bilibili" || Type == "Youtube")
                            {
                                //判断换行
                                pCounts++;
                                if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                                {
                                    pTextLs += 650;
                                    pTexts = 350 - FCounts;
                                }
                                //文字每次加
                                pTexts += 30;
                            }
                            //A-Z
                            TextColor = Color.White;
                            //判断换行
                            pCounts++;
                            if ((pCounts - 1) % 200 == 0 && pCounts != 1)
                            {
                                pTextLs += 650;
                                pTexts = 350 - FCounts;
                            }
                            JToken data = item3.ToObject<JProperty>().Value;
                            string[] liveornews = data["WatchType"].ToString().Split('/');
                            liveornews = Array.ConvertAll(liveornews, s =>
                            {
                                if (s == "live") return "直播";
                                if (s == "news") return "动态";
                                return s;
                            });
                            //是否是Bili
                            if (Type == "Bilibili")
                            {
                                //绘制头像
                                Img.Mutate(x => x.DrawImage(
                                        CreatBiliTools.LoadFaceImageFromUrl(data["Pic"].ToString(), 50),
                                        new Point(pTextLs, pTexts - 20),
                                        1
                                    )
                                );
                                //绘制直播/动态
                                //计算字宽
                                //float widthOfFirstText = TextMeasurer.MeasureSize($"{item3.ToObject<JProperty>().Name}({data["Uid"]})", new RichTextOptions(BiliFonts.FontEmjoy21)
                                //{
                                //    TextAlignment = TextAlignment.Center,
                                //    Origin = new PointF(pTextLs + 60, pTexts)
                                //}).Width;
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy50)
                                {
                                    TextAlignment = TextAlignment.Center,
                                    HorizontalAlignment = HorizontalAlignment.Right,
                                    Origin = new PointF(pTextLs + 550, pTexts - 10)
                                },
                                $"{string.Join(' ', liveornews)}",
                                Color.FromRgba(135, 206, 250, 255)));
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy21)
                                {
                                    TextAlignment = TextAlignment.Start,
                                    Origin = new PointF(pTextLs + 60, pTexts - 15),
                                    LineSpacing = 1.2f,

                                },
                                $"{item3.ToObject<JProperty>().Name}{Environment.NewLine}UID: {data["Uid"]}",
                                TextColor));
                            }
                            else if (Type == "Youtube")
                            {
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy25)
                                {
                                    TextAlignment = TextAlignment.Center,
                                    HorizontalAlignment = HorizontalAlignment.Right,
                                    Origin = new PointF(pTextLs + 550, pTexts)
                                },
                                $"{string.Join(' ', liveornews)}",
                                Color.FromRgba(135, 206, 250, 255)));
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy21)
                                {
                                    TextAlignment = TextAlignment.Start,
                                    Origin = new PointF(pTextLs, pTexts - 15),
                                    LineSpacing = 1.2f
                                },
                                $"{item3.ToObject<JProperty>().Name}{Environment.NewLine}UID: {data["Uid"]}",
                                TextColor));
                            }
                            else
                            {
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy25)
                                {
                                    TextAlignment = TextAlignment.Center,
                                    HorizontalAlignment = HorizontalAlignment.Right,
                                    Origin = new PointF(pTextLs + 550, pTexts)
                                },
                                $"{string.Join(' ', liveornews)}",
                                Color.FromRgba(135, 206, 250, 255)));
                                //绘制文本
                                Img.Mutate(x => x.DrawText(new(BiliFonts.FontEmjoy21)
                                {
                                    TextAlignment = TextAlignment.Center,
                                    Origin = new PointF(pTextLs, pTexts)
                                },
                                $"{item3.ToObject<JProperty>().Name}({data["Uid"]})",
                                TextColor));
                            }
                            //文字每次加
                            pTexts += 30;
                        }
                    }
                    RichTextOptions richTextOptions = new(BiliFonts.FontNameItalic100)
                    {
                        Origin = new PointF(TpTextLs, TpTexts - 90),
                        HorizontalAlignment = HorizontalAlignment.Left,
                    };
                    Img.Mutate(x => x.DrawText(richTextOptions, Type, Color.FromRgba(255, 165, 0, 255)));
                    float widthOfFirstText = TextMeasurer.MeasureSize(Type, richTextOptions).Width;
                    Img.Mutate(x => x.DrawText(new(BiliFonts.FontNameItalic60)
                    {
                        Origin = new PointF(TpTextLs + widthOfFirstText + 30, TpTexts - 60),
                        HorizontalAlignment = HorizontalAlignment.Left,
                    }, LCCount.ToString(), Color.FromRgba(255, 99, 71, 255)));
                    LCCount = 0;
                }
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 50, "", Color.White);
                //绘制顶部标题
                CreatTopRank(ref Img, "DDBOT 订阅列表");
                //图片圆角
                CreatBiliTools.ImageRounded(ref Img);
                return Img;
            }
            //自定义错误
            catch (LivingDataException pX)
            {
                return CreatBiliTools.ReturnInfo(pX.Message, JObjectCode.Warn);
            }
            //其他错误
            catch (Exception pX)
            {
                LogHelper.Info(pX.Message);
                return CreatBiliTools.ReturnInfo("发生致命错误！请查看日志~", JObjectCode.Error);
            }
        }

        /// <summary>
        /// 生成顶部文本
        /// </summary>
        /// <param name="img"></param>
        /// <param name="text"></param>

        public static void CreatTopRank(ref Image<Rgba32> img, string text)
        {
            RichTextOptions options = new(CreatBiliTools.ResizeToFit(text, CreatBiliTools.FontNameXiaoMi, 50, img.Width - 20))
            {
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Origin = new PointF(img.Width / 2, 75)
            };
            // 在现有图片中央绘制文本
            img.Mutate(x => x.DrawText(
                options,
                text,
                Color.White));
        }

        private static void ConvertToAvatarImg(ref Image<Rgba32> Img, int Height, int X, int Y)
        {
            Rectangle rectangle = new(X, Y, Img.Width - 20, Height - 25);
            using Image<Rgba32> croppedImageClone = Img.Clone(ctx => ctx.Crop(rectangle));
            Image<Rgba32> croppedImage = croppedImageClone.Clone();
            using Image<Rgba32> croppedImageBrond = new(rectangle.Width, rectangle.Height);
            CreatBiliTools.ImageRounded(ref croppedImage);
            for (int y = 0; y < croppedImageClone.Height; y++)
            {
                for (int x = 0; x < croppedImageClone.Width; x++)
                {
                    if (croppedImage[x, y].A == 0)
                    {
                        croppedImageBrond[x, y] = croppedImageClone[x, y];
                    }
                }
            }
            using Image<Rgba32> image = new(rectangle.Width, rectangle.Height, new Rgba32(0, 0, 0, 110));
            var brush = new ImageBrush(image);
            Img.Mutate(x => x.Fill(brush, rectangle).GaussianBlur(3, rectangle));
            Img.Mutate(
                x => x.DrawImage(
                    croppedImageBrond,
                    new Point(rectangle.X, rectangle.Y),
                    1
            ));
        }
    }
}
