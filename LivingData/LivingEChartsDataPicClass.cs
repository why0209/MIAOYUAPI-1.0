using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.CreatPictures;
using WebApplicationAPI.MySQLData;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;

namespace WebApplicationAPI.LivingData
{
    public class LivingEChartsDataPicClass
    {
        /// <summary>
        /// 获取金额详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetPriceECharts(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                ////是否正在直播
                //if (await MySQLTools.Table.Queryable<Living_list>()
                //                        .Where(t => t.Uid == Unid)
                //                        .OrderByDescending(t => t.Id)
                //                        .Select(t => t.End_time)
                //                        .FirstAsync() == 0)
                //{
                //    throw new LivingDataException("用户ID正在直播");
                //}
                JObject customJson = 
                    LivingEChartsDataJsonClass.ConvertToCustomJsonFormatWithTime(await LivingEChartsDataJsonClass.GetAllChartData(Unid));
                //数量
                int Days_Count = customJson["Time"]["Day"].Count();
                int Weeks_Count = customJson["Time"]["Week"].Count();
                int Month_Count = customJson["Time"]["Month"].Count();
                int Year_Count = customJson["Time"]["Year"].Count();
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetAllChartBytesAsync(customJson.ToString(),"price"));
                //获取个人房间号信息
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{Uid}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    "*近场次直播金额详情走势（主播视角营收，未计算官方/社团/工会抽成等数据）");
                //水印
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic160)
                        {
                            Origin = new PointF(1400, 50),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        $"LIVE PRICE",
                        Color.FromRgba(255, 0, 0, 25)));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 300)
                    },
                    $"近{Days_Count}日走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 665)
                    },
                    $"近{Weeks_Count}周走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1030)
                    },
                    $"近{Month_Count}月走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1395)
                    },
                    $"近{Year_Count}年走势",
                    Color.Black));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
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
        /// 获取粉丝数量详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetFansECharts(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //是否正在直播
                //if (await MySQLTools.Table.Queryable<Living_list>()
                //                        .Where(t => t.Uid == Unid)
                //                        .OrderByDescending(t => t.Id)
                //                        .Select(t => t.End_time)
                //                        .FirstAsync() == 0)
                //{
                //    throw new LivingDataException("用户ID正在直播");
                //}
                JObject customJson =
                    LivingEChartsDataJsonClass.ConvertToCustomJsonFormatWithTime(await LivingEChartsDataJsonClass.GetAllChartData(Unid));
                //数量
                int Days_Count = customJson["Time"]["Day"].Count();
                int Weeks_Count = customJson["Time"]["Week"].Count();
                int Month_Count = customJson["Time"]["Month"].Count();
                int Year_Count = customJson["Time"]["Year"].Count();
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetAllChartBytesAsync(customJson.ToString(), "fans"));
                //获取个人房间号信息
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{Uid}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    "*近场次粉丝数详情走势（比较前数据的增长、减少）");
                //水印
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic160)
                        {
                            Origin = new PointF(1400, 50),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        $"LIVE FANS",
                        Color.FromRgba(255, 0, 0, 25)));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 260)
                    },
                    $"近{Days_Count}日走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 665)
                    },
                    $"近{Weeks_Count}周走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1070)
                    },
                    $"近{Month_Count}月走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1470)
                    },
                    $"近{Year_Count}年走势",
                    Color.Black));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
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
        /// 获取持续时长详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetHoursECharts(string sign)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                ////是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //是否正在直播
                //if (await MySQLTools.Table.Queryable<Living_list>()
                //                        .Where(t => t.Uid == Unid)
                //                        .OrderByDescending(t => t.Id)
                //                        .Select(t => t.End_time)
                //                        .FirstAsync() == 0)
                //{
                //    throw new LivingDataException("用户ID正在直播");
                //}
                JObject customJson =
                    LivingEChartsDataJsonClass.ConvertToCustomJsonFormatWithTime(await LivingEChartsDataJsonClass.GetAllChartData(Unid));
                //数量
                int Days_Count = customJson["Time"]["Day"].Count();
                int Weeks_Count = customJson["Time"]["Week"].Count();
                int Month_Count = customJson["Time"]["Month"].Count();
                int Year_Count = customJson["Time"]["Year"].Count();
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetAllChartBytesAsync(customJson.ToString(), "hours"));
                //获取个人房间号信息
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{Uid}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    "*近场次持续时间详情走势");
                //水印
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic160)
                        {
                            Origin = new PointF(1400, 50),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        $"LIVE DYRATION",
                        Color.FromRgba(255, 0, 0, 25)));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 300)
                    },
                    $"近{Days_Count}日走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 665)
                    },
                    $"近{Weeks_Count}周走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1030)
                    },
                    $"近{Month_Count}月走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1395)
                    },
                    $"近{Year_Count}年走势",
                    Color.Black));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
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
        /// 获取各个数量详情
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type"></param>
        /// <param name="en_tag"></param>
        /// <param name="tag"></param>
        /// <returns></returns>
        public static async Task<Image<Rgba32>> GetCountECharts(string sign, string type,string en_tag,string tag)
        {
            try
            {
                //获取UID
                string Uid = await BiliTools.GetTrueLiveBiliUIDAsync(sign);
                if (string.IsNullOrEmpty(Uid))
                {
                    throw new LivingDataException("用户ID获取失败！");
                }
                //取UID
                ulong Unid = Convert.ToUInt64(Uid);
                //是否在库
                //if (!await MySQLTools.Table.Queryable<Living_vtbs>().Where(t => t.Uid == Unid).AnyAsync())
                //{
                //    throw new LivingDataException("用户ID不在监听列表");
                //}
                //是否有场次
                if (!await MySQLTools.Table.Queryable<Living_list>().Where(t => t.Uid == Unid).AnyAsync())
                {
                    throw new LivingDataException("用户ID没有直播数据");
                }
                //是否正在直播
                //if (await MySQLTools.Table.Queryable<Living_list>()
                //                        .Where(t => t.Uid == Unid)
                //                        .OrderByDescending(t => t.Id)
                //                        .Select(t => t.End_time)
                //                        .FirstAsync() == 0)
                //{
                //    throw new LivingDataException("用户ID正在直播");
                //}
                JObject customJson =
                    LivingEChartsDataJsonClass.ConvertToCustomJsonFormatWithTime(await LivingEChartsDataJsonClass.GetAllChartData(Unid));
                //数量
                int Days_Count = customJson["Time"]["Day"].Count();
                int Weeks_Count = customJson["Time"]["Week"].Count();
                int Month_Count = customJson["Time"]["Month"].Count();
                int Year_Count = customJson["Time"]["Year"].Count();
                Image<Rgba32> Img = Image.Load<Rgba32>(await LivingDataRequest.GetAllChartBytesAsync(customJson.ToString(), $"{type}count"));
                //获取个人房间号信息
                JToken PersonalCard = await BiliTools.GetUserFanPaiAsync(Uid);
                //绘制标题部分
                CreatBiliTools.CreatTitleText(ref Img,
                    (string)PersonalCard["info"]["face"],
                    $"{PersonalCard["info"]["uname"]}{Environment.NewLine}" +
                    $"UID:{Uid}" +
                    $"{(string.IsNullOrEmpty((string)PersonalCard["medal_name"]) ? "" : $" - 「{PersonalCard["medal_name"]}」")}",
                    $"*近场次{tag}数量详情走势");
                //水印
                Img.Mutate(x => x.DrawText(
                        new(BiliFonts.FontNameItalic160)
                        {
                            Origin = new PointF(1400, 50),
                            HorizontalAlignment = HorizontalAlignment.Right,
                        },
                        $"LIVE {en_tag}",
                        Color.FromRgba(255, 0, 0, 25)));
                //大标题部
                Img.Mutate(x => x.DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 300)
                    },
                    $"近{Days_Count}日走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 665)
                    },
                    $"近{Weeks_Count}周走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1030)
                    },
                    $"近{Month_Count}月走势",
                    Color.Black)
                .DrawText(
                    new(new Font(CreatBiliTools.FontNameBlodPath, 42))
                    {
                        Origin = new PointF(80, 1395)
                    },
                    $"近{Year_Count}年走势",
                    Color.Black));
                //绘制底部时间
                CreatBiliTools.CreatButtomTime(ref Img, 35);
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
    }
}
