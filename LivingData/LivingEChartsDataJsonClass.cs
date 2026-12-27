using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Globalization;

namespace WebApplicationAPI.LivingData
{
    public class LivingEChartsDataJsonClass
    {
        /// <summary>
        /// 将字典转换为包含所有参数和时间的指定格式JSON
        /// </summary>
        /// <param name="chartData">字典格式的图表数据</param>
        /// <returns>JToken格式的最终数据</returns>
        public static JObject ConvertToCustomJsonFormatWithTime(Dictionary<string, string> chartData)
        {
            var result = new JObject();
            var fields = new List<string>
            {
                "Watched", "Fans", "Gold_Gift_Price", "Hours", "DM_Count", "Gold_Gift_Count", 
                "RC_Count", "HD_Count" ,"Online", "SC_Count", "FansClub" ,"User_Click", "Cap_Count"
            };
            var timeSeries = new JObject();
            foreach (var data in chartData)
            {
                var groupKey = data.Key;
                var liveStats = JArray.Parse(data.Value);
                var timeData = new JArray();
                foreach (var field in fields)
                {
                    var seriesData = new JArray();
                    foreach (var liveStat in liveStats)
                    {
                        seriesData.Add(liveStat[field]);
                        if (field == "Watched")
                        {
                            DateTime groupDate = DateTime.Parse(liveStat["GroupKey"].ToString());
                            string formattedDate;
                            switch (groupKey)
                            {
                                case "Week":
                                    var calendar = CultureInfo.CurrentCulture.Calendar;
                                    int weekOfYear = calendar.GetWeekOfYear(groupDate, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
                                    formattedDate = $"{groupDate.Year}-{weekOfYear:D2}";
                                    break;
                                case "Month":
                                    formattedDate = groupDate.ToString("yyyy-MM");
                                    break;
                                case "Year":
                                    formattedDate = groupDate.ToString("yyyy");
                                    break;
                                default:
                                    formattedDate = groupDate.ToString("yyyy-MM-dd");
                                    break;
                            }
                            timeData.Add(formattedDate);
                        }
                    }
                    var reversedSeriesData = new JArray(seriesData.Reverse());
                    result[$"{field}_{groupKey}"] = reversedSeriesData;
                }
                var reversedSeriesTime = new JArray(timeData.Reverse());
                timeSeries[$"{groupKey}"] = reversedSeriesTime;
            }
            result["Time"] = timeSeries;
            return result;
        }

        /// <summary>
        /// 获取图表内容数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Dictionary<string, string>> GetAllChartData(ulong sign)
        {
            string getJsonDtata = await LivingDataJsonClass.GetObtainSession(sign, 10000);
            List<LiveStat> liveStats = JsonConvert.DeserializeObject<List<LiveStat>>(getJsonDtata);
            Func<LiveStat, DateTimeOffset> groupByDay = stat => DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Date;
            Func<LiveStat, DateTimeOffset> groupByWeek = stat =>
            {
                var livingTime = DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8));
                var dayOfWeek = (int)livingTime.DayOfWeek;
                int daysToSubtract = dayOfWeek == 0 ? 6 : dayOfWeek - 1;
                return livingTime.AddDays(-daysToSubtract).Date;
            };
            Func<LiveStat, DateTimeOffset> groupByMonth = stat => new DateTimeOffset(DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Year,
            DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Month, 1, 0, 0, 0, TimeSpan.FromHours(8));
            Func<LiveStat, DateTimeOffset> groupByYear = stat => new DateTimeOffset(DateTimeOffset.FromUnixTimeSeconds(stat.Living_time).ToOffset(TimeSpan.FromHours(8)).Year, 1, 1, 0, 0, 0, TimeSpan.FromHours(8));
            var result = new Dictionary<string, string>
            {
                { "Day", GenerateChartDataWithoutEndTime(liveStats, groupByDay) },
                { "Week", GenerateChartDataWithoutEndTime(liveStats, groupByWeek) },
                { "Month", GenerateChartDataWithoutEndTime(liveStats, groupByMonth) },
                { "Year", GenerateChartDataWithoutEndTime(liveStats, groupByYear) }
            };
            return result;
        }

        /// <summary>
        /// 生成分组数据并返回Json格式的字符串
        /// </summary>
        /// <param name="liveStats">直播统计数据列表</param>
        /// <param name="groupByFunc">分组函数</param>
        /// <returns>Json格式的字符串</returns>
        private static string GenerateChartData(List<LiveStat> liveStats, Func<LiveStat, DateTimeOffset> groupByFunc)
        {
            return JsonConvert.SerializeObject(liveStats
                .OrderByDescending(stat => stat.Living_time)
                .GroupBy(stat => stat.End_time == 0 ? DateTimeOffset.MaxValue : groupByFunc(stat))
                .Where(group => group.Key == DateTimeOffset.MaxValue || liveStats
                    .Where(stat => stat.End_time != 0)
                    .Select(stat => groupByFunc(stat))
                    .Distinct()
                    .OrderByDescending(date => date)
                    .Take(10)
                    .Contains(group.Key.Date))
                .Select(group => new LiveStat
                {
                    Uid = group.Max(item => item.Uid),
                    Uname = group.Max(item => item.Uname),
                    Living_time = group.Min(item => item.Living_time),
                    End_time = group.Min(item => item.End_time),
                    Watched = group.Sum(item => item.Watched),
                    FansClub = group.Max(item => item.FansClub),
                    Fans = group.Max(item => item.Fans),
                    Rank = group.Max(item => item.Rank),
                    PK = group.Sum(item => item.PK),
                    Online = group.Max(item => item.Online),
                    Cap_Count = group.Max(item => item.Cap_Count),
                    Share = group.Max(item => item.Share),
                    CrewBack = group.Sum(item => item.CrewBack),
                    Click = group.Sum(item => item.Click),
                    User_Click = group.Sum(item => item.User_Click),
                    Title = group.Max(item => item.Title),
                    Cover = group.Max(item => item.Cover),
                    Frame = group.Max(item => item.Frame),
                    Ckey = group.Max(item => item.Ckey),
                    BoxGift = group.Sum(item => item.BoxGift),
                    BoxPrice = group.Sum(item => item.BoxPrice),
                    BoxYk = group.Sum(item => item.BoxYk),
                    Warrning_Text = group.Max(item => item.Warrning_Text),
                    Block_Count = group.Sum(item => item.Block_Count),
                    DM_Count = group.Sum(item => item.DM_Count),
                    RC_Count = group.Sum(item => item.RC_Count),
                    SC_Count = group.Sum(item => item.SC_Count),
                    CAP_Count = group.Sum(item => item.CAP_Count),
                    HD_Count = group.Sum(item => item.HD_Count),
                    CY_Count = group.Sum(item => item.CY_Count),
                    TD_Count = group.Sum(item => item.TD_Count),
                    ZD_Count = group.Sum(item => item.ZD_Count),
                    Gold_Gift_Count = group.Sum(item => item.Gold_Gift_Count),
                    Gold_Gift_Price = group.Sum(item => item.Gold_Gift_Price),
                    Free_Gift_Count = group.Sum(item => item.Free_Gift_Count),
                    Hours = group.Key == DateTimeOffset.MaxValue ? group.Sum(item => DateTimeOffset.UtcNow.ToUnixTimeSeconds() - item.Living_time) / 3600.0 : group.Sum(item => item.End_time - item.Living_time) / 3600.0,
                    GroupKey = group.Key == DateTimeOffset.MaxValue ? "End_time_0" : group.Key.ToString(),
                    GroupCount = group.Count()
                })
                .OrderByDescending(item => item.GroupKey == "End_time_0" ? DateTimeOffset.MaxValue : DateTimeOffset.Parse(item.GroupKey))
                .ToList(), Formatting.Indented);
        }


        /// <summary>
        /// 生成分组数据并返回Json格式的字符串
        /// </summary>
        /// <param name="liveStats">直播统计数据列表</param>
        /// <param name="groupByFunc">分组函数</param>
        /// <returns>Json格式的字符串</returns>
        private static string GenerateChartDataWithoutEndTime(List<LiveStat> liveStats, Func<LiveStat, DateTimeOffset> groupByFunc)
        {
            return JsonConvert.SerializeObject(liveStats
                .Where(stat => stat.End_time != 0) // 过滤掉 End_time 为 0 的数据
.OrderByDescending(stat => stat.Living_time)
    .GroupBy(stat => groupByFunc(stat))
    .Where(group => liveStats
        .Where(stat => stat.End_time != 0)
        .Select(stat => groupByFunc(stat))
        .Distinct()
        .OrderByDescending(date => date)
        .Take(10)
        .Contains(group.Key.Date))
    .Select(group => new LiveStat
    {
        Uid = group.Max(item => item.Uid),
        Uname = group.Max(item => item.Uname),
        Living_time = group.Min(item => item.Living_time),
        End_time = group.Min(item => item.End_time),
        Watched = group.Sum(item => item.Watched),
        FansClub = group.Max(item => item.FansClub),
        Fans = group.Max(item => item.Fans),
        Rank = group.Max(item => item.Rank),
        PK = group.Sum(item => item.PK),
        Online = group.Max(item => item.Online),
        Cap_Count = group.Max(item => item.Cap_Count),
        Share = group.Max(item => item.Share),
        CrewBack = group.Sum(item => item.CrewBack),
        Click = group.Sum(item => item.Click),
        User_Click = group.Sum(item => item.User_Click),
        Title = group.Max(item => item.Title),
        Cover = group.Max(item => item.Cover),
        Frame = group.Max(item => item.Frame),
        Ckey = group.Max(item => item.Ckey),
        BoxGift = group.Sum(item => item.BoxGift),
        BoxPrice = group.Sum(item => item.BoxPrice),
        BoxYk = group.Sum(item => item.BoxYk),
        Warrning_Text = group.Max(item => item.Warrning_Text),
        Block_Count = group.Sum(item => item.Block_Count),
        DM_Count = group.Sum(item => item.DM_Count),
        RC_Count = group.Sum(item => item.RC_Count),
        SC_Count = group.Sum(item => item.SC_Count),
        CAP_Count = group.Sum(item => item.CAP_Count),
        HD_Count = group.Sum(item => item.HD_Count),
        CY_Count = group.Sum(item => item.CY_Count),
        TD_Count = group.Sum(item => item.TD_Count),
        ZD_Count = group.Sum(item => item.ZD_Count),
        Gold_Gift_Count = group.Sum(item => item.Gold_Gift_Count),
        Gold_Gift_Price = group.Sum(item => item.Gold_Gift_Price),
        Free_Gift_Count = group.Sum(item => item.Free_Gift_Count),
        Hours = group.Sum(item => item.End_time - item.Living_time) / 3600.0,
        GroupKey = group.Key.ToString(),
        GroupCount = group.Count()
    })
    .OrderByDescending(item => DateTimeOffset.Parse(item.GroupKey))
    .ToList(), Formatting.Indented);
        }
    }
}
