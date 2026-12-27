using Google.Protobuf.WellKnownTypes;
using Newtonsoft.Json.Linq;
using SixLabors.Fonts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using WebApplicationAPI.CreatPictures;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.DDBOT
{
    public class BOTAutoPicClass
    {
        /// <summary>
        /// DDBOT PIC 自定义
        /// </summary>
        /// <param name="json"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> DefImage(string json)
        {
            try
            {
                JToken Data = JObject.Parse(json);
                Image<Rgba32> Img = new((int)Data["width"], (int)Data["height"], HexToRgba(Data["color"].ToString()));
                string data = Data?["data"]?.ToString();
                if (!string.IsNullOrEmpty(data))
                {
                    //遍历Data数据
                    for (int i = 0; i < Data?["data"]?.Count(); i++)
                    {
                        JToken Datas = Data?["data"][i];
                        switch (Datas["type"]?.ToString())
                        {
                            //矩形
                            case "rectangle":
                                ConvertToAvatarImg(ref Img,
                                    (int)Datas["width"],
                                    (int)Datas["height"],
                                    (int)Datas["x"],
                                    (int)Datas["y"],
                                    Datas["color"].ToString(),
                                    (int)Datas["roundness"],
                                    (int)Datas["gauss"]);
                                break;
                            //图片
                            case "pic":
                                //区分本地和网络图片
                                string path = Datas["path"]?.ToString();
                                if (!string.IsNullOrEmpty(path))
                                {
                                    //网络
                                    if (IsNetworkPath(path))
                                    {
                                        using HttpClient client = new();
                                        byte[] imageData = await client.GetByteArrayAsync(path);
                                        using Image<Rgba32> imageBg = CreatBiliTools.LoadFaceImageFromUrl(imageData, (int)Datas["width"], (int)Datas["height"], (int)Datas["roundness"]);
                                        if (imageBg != null)
                                        {
                                            Img.Mutate(
                                                x => x.DrawImage(
                                                    imageBg,
                                                    new Point((int)Datas["x"], (int)Datas["y"]),
                                                    (int)Datas["transparency"] / 100f
                                                    )
                                                );
                                        }
                                    }
                                    //本地
                                    else
                                    {
                                        using Image<Rgba32> imageBg = CreatBiliTools.LoadFaceImageFromPath(path, (int)Datas["width"], (int)Datas["height"], (int)Datas["roundness"]);
                                        if (imageBg != null)
                                        {
                                            Img.Mutate(
                                                x => x.DrawImage(
                                                    imageBg,
                                                    new Point((int)Datas["x"], (int)Datas["y"]),
                                                    (int)Datas["transparency"] / 100f
                                                    )
                                                );
                                        }
                                    }
                                }
                                break;
                            //文本
                            case "text":
                                string text = Datas?["text"]?.ToString();
                                if (!string.IsNullOrEmpty(text))
                                {
                                    RichTextOptions richTextOptions = new(new Font(new FontCollection().Add(@$"{CreatBiliTools.Path}/Font/{Datas["font"].ToString()}"), (int)Datas["size"]))
                                    {
                                        Origin = new PointF((int)Datas["x"], (int)Datas["y"]),
                                        LineSpacing = (float)Datas["spacing"],
                                        HorizontalAlignment = (HorizontalAlignment)(int)Datas["alignment"],
                                    };
                                    if ((int)Datas["wrap"] > 0)
                                        text = CreatBiliTools.WrapText(text, (int)Datas["warp"], richTextOptions);
                                    Img.Mutate(x => x.DrawText(richTextOptions, text, HexToRgba(Datas["color"].ToString())));
                                }
                                break;
                        }
                    }
                }
                if (Data?["round"]?.Value<bool>() == true)
                {
                    CreatBiliTools.ImageRounded(ref Img);
                }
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

        private static void ConvertToAvatarImg(ref Image<Rgba32> Img, int Width, int Height, int X, int Y, string color, int roundness = 25, int gauss = 0)
        {
            Rectangle rectangle = new(X, Y, Width, Height);
            using Image<Rgba32> croppedImageClone = Img.Clone(ctx => ctx.Crop(rectangle));
            Image<Rgba32> croppedImage = croppedImageClone.Clone();
            using Image<Rgba32> croppedImageBrond = new(rectangle.Width, rectangle.Height);
            if (roundness != 0)
                CreatBiliTools.ImageRounded(ref croppedImage, roundness);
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
            using Image<Rgba32> image = new(rectangle.Width, rectangle.Height, HexToRgba(color));
            var brush = new ImageBrush(image);
            Img.Mutate(x => x.Fill(brush, rectangle).GaussianBlur(gauss, rectangle));
            Img.Mutate(
                x => x.DrawImage(
                    croppedImageBrond,
                    new Point(rectangle.X, rectangle.Y),
                    1
            ));
        }

        /// <summary>
        /// #颜色转Color
        /// </summary>
        /// <param name="hex"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        static Rgba32 HexToRgba(string hex)
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 8)
            {
                byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                byte b = Convert.ToByte(hex.Substring(4, 2), 16);
                byte a = Convert.ToByte(hex.Substring(6, 2), 16);

                return new Rgba32(r, g, b, a);
            }
            else if (hex.Length == 6)
            {
                byte r = Convert.ToByte(hex.Substring(0, 2), 16);
                byte g = Convert.ToByte(hex.Substring(2, 2), 16);
                byte b = Convert.ToByte(hex.Substring(4, 2), 16);

                return new Rgba32(r, g, b, 255);
            }
            else
            {
                throw new ArgumentException("Invalid hex color format. Must be #RRGGBB or #RRGGBBAA.");
            }
        }

        /// <summary>
        /// 是否是网络图片
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        static bool IsNetworkPath(string path)
        {
            if (Uri.TryCreate(path, UriKind.Absolute, out Uri uriResult))
            {
                return uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps;
            }
            return false;
        }
    }
}
