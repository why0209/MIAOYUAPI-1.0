using System;
using System.Globalization;

namespace WebApplicationAPI.LivingData
{
    public static class DateConditionParser
    {
        /// <summary>
        /// 解析日期条件，返回中国时区(UTC+8)下的 Unix 时间戳 (秒, 10位)。
        /// 返回的 end 是“闭区间右端”，等价于原逻辑里的 endExclusive-1 秒，
        /// 用于 SqlFunc.Between(l.End_time, start, end)（Between 含等号）。
        /// </summary>
        public static (long start, long end, string unitCondition) ParseConditionMySQL(string dateCondition)
        {
            int currentYear = DateTime.Now.Year;

            // 默认：当年整年
            var defaultStart = new DateTime(currentYear, 1, 1, 0, 0, 0);
            var defaultEndExclusive = new DateTime(currentYear + 1, 1, 1, 0, 0, 0);
            var defaultClosed = ToClosedRange(defaultStart, defaultEndExclusive);
            if (string.IsNullOrEmpty(dateCondition))
                return (0, 0, string.Empty);

            // 有区间符 ~
            if (dateCondition.Contains("~"))
            {
                var range = dateCondition.Split('~');
                if (range.Length == 2)
                {
                    var left = range[0].Trim();
                    var right = range[1].Trim();

                    // 1) 带小时的完整日期区间
                    if (left.Contains(":") && right.Contains(":"))
                    {
                        // yyyy-MM-dd:HH
                        if (TryParseDateTime(left, "yyyy-MM-dd:HH", null, out var s1) &&
                            TryParseDateTime(right, "yyyy-MM-dd:HH", null, out var e1))
                            return BuildHourRange(s1, e1, $"{s1:yyyy-MM-dd} {s1:HH}点 ~ {e1:yyyy-MM-dd} {e1:HH}点");

                        // yyyyMMdd:HH
                        if (TryParseDateTime(left, "yyyyMMdd:HH", null, out var s2) &&
                            TryParseDateTime(right, "yyyyMMdd:HH", null, out var e2))
                            return BuildHourRange(s2, e2, $"{s2:yyyyMMdd}日 {s2:HH}点 ~ {e2:yyyyMMdd}日 {e2:HH}点");

                        // MM-dd:HH（补年）
                        if (TryParseDateTime(left, "MM-dd:HH", currentYear, out var s3) &&
                            TryParseDateTime(right, "MM-dd:HH", currentYear, out var e3))
                            return BuildHourRange(s3, e3, $"{s3:MM-dd} {s3:HH}点 ~ {e3:MM-dd} {e3:HH}点");

                        // MMdd:HH（补年）
                        if (TryParseDateTime(left, "MMdd:HH", currentYear, out var s4) &&
                            TryParseDateTime(right, "MMdd:HH", currentYear, out var e4))
                            return BuildHourRange(s4, e4, $"{s4:MM-dd} {s4:HH}点 ~ {e4:MM-dd} {e4:HH}点");
                    }

                    // 2) 完整日期区间（天）
                    if (TryParseDateTime(left, "yyyy-MM-dd", null, out var sd1) &&
                        TryParseDateTime(right, "yyyy-MM-dd", null, out var ed1))
                        return BuildDayRange(sd1, ed1, $"{sd1:yyyy-MM-dd}日 ~ {ed1:yyyy-MM-dd}日");

                    if (TryParseDateTime(left, "yyyyMMdd", null, out var sd2) &&
                        TryParseDateTime(right, "yyyyMMdd", null, out var ed2))
                        return BuildDayRange(sd2, ed2, $"{sd2:yyyy-MM-dd}日 ~ {ed2:yyyy-MM-dd}日");

                    // 3) 年份区间（yyyy ~ yyyy）
                    if (TryParseYear(left, out var sy) && TryParseYear(right, out var ey))
                    {
                        var yStart = new DateTime(sy, 1, 1, 0, 0, 0);
                        var yEndEx = new DateTime(ey + 1, 1, 1, 0, 0, 0);
                        var closed = ToClosedRange(yStart, yEndEx);
                        return (closed.start, closed.end, $"{sy}年 ~ {ey}年");
                    }

                    // 4) 年月区间（yyyyMM / yyyy-MM）
                    if (TryParseDateTime(left, "yyyyMM", null, out var ym1s) &&
                         TryParseDateTime(right, "yyyyMM", null, out var ym1e) ||
                        TryParseDateTime(left, "yyyy-MM", null, out ym1s) &&
                         TryParseDateTime(right, "yyyy-MM", null, out ym1e))
                    {
                        var mStart = new DateTime(ym1s.Year, ym1s.Month, 1, 0, 0, 0);
                        var mEndEx = FirstDayOfNextMonth(ym1e.Year, ym1e.Month);
                        var closed = ToClosedRange(mStart, mEndEx);
                        return (closed.start, closed.end, $"{ym1s:yyyyMM} ~ {ym1e:yyyyMM}");
                    }

                    // 5) 无年份的日期区间（MMdd / MM-dd，按当年）
                    if (TryParseDateTime(left, "MMdd", currentYear, out var md1s) &&
                         TryParseDateTime(right, "MMdd", currentYear, out var md1e) ||
                        TryParseDateTime(left, "MM-dd", currentYear, out md1s) &&
                         TryParseDateTime(right, "MM-dd", currentYear, out md1e))
                    {
                        return BuildDayRange(md1s, md1e, $"{md1s:MM-dd}日 ~ {md1e:MM-dd}日");
                    }

                    // 6) 再兜底：带小时的月份日期区间（重复冗余分支，保证覆盖）
                    if (left.Contains(":") && right.Contains(":"))
                    {
                        if (TryParseDateTime(left, "MMdd:HH", currentYear, out var s5) &&
                            TryParseDateTime(right, "MMdd:HH", currentYear, out var e5))
                            return BuildHourRange(s5, e5, $"{s5:MM-dd} {s5:HH}点 ~ {e5:MM-dd} {e5:HH}点");

                        if (TryParseDateTime(left, "MM-dd:HH", currentYear, out var s6) &&
                            TryParseDateTime(right, "MM-dd:HH", currentYear, out var e6))
                            return BuildHourRange(s6, e6, $"{s6:MM-dd} {s6:HH}点 ~ {e6:MM-dd} {e6:HH}点");

                        if (TryParseDateTime(left, "yyyyMMdd:HH", null, out var s7) &&
                            TryParseDateTime(right, "yyyyMMdd:HH", null, out var e7))
                            return BuildHourRange(s7, e7, $"{s7:yyyyMMdd}日 {s7:HH}点 ~ {e7:yyyyMMdd}日 {e7:HH}点");

                        if (TryParseDateTime(left, "yyyy-MM-dd:HH", null, out var s8) &&
                            TryParseDateTime(right, "yyyy-MM-dd:HH", null, out var e8))
                            return BuildHourRange(s8, e8, $"{s8:yyyy-MM-dd} {s8:HH}点 ~ {e8:yyyy-MM-dd} {e8:HH}点");
                    }
                }
            }
            else
            {
                var s = dateCondition.Trim();

                // 单一：带小时
                if (s.Contains(":"))
                {
                    if (TryParseDateTime(s, "yyyyMMdd:HH", null, out var f1))
                        return BuildHourPoint(f1, $"{f1:yyyyMMdd}日 {f1:HH}点");

                    if (TryParseDateTime(s, "yyyy-MM-dd:HH", null, out var f2))
                        return BuildHourPoint(f2, $"{f2:yyyy-MM-dd} {f2:HH}点");

                    if (TryParseDateTime(s, "MMdd:HH", currentYear, out var f3))
                        return BuildHourPoint(f3, $"{f3:MM-dd} {f3:HH}点");

                    if (TryParseDateTime(s, "MM-dd:HH", currentYear, out var f4))
                        return BuildHourPoint(f4, $"{f4:MM-dd} {f4:HH}点");
                }

                // 单一：完整日
                if (TryParseDateTime(s, "yyyy-MM-dd", null, out var d1))
                    return BuildDayPoint(d1, $"{d1:yyyyMMdd}日");

                if (TryParseDateTime(s, "yyyyMMdd", null, out var d2))
                    return BuildDayPoint(d2, $"{d2:yyyyMMdd}日");

                // 单一：4位数字 → 可能是 MMdd 或 年份
                if (s.Length == 4 && int.TryParse(s, out var num4))
                {
                    int month = num4 / 100;
                    int day = num4 % 100;
                    if (month >= 1 && month <= 12 && day >= 1 && day <= 31)
                    {
                        var d = new DateTime(currentYear, month, day, 0, 0, 0);
                        return BuildDayPoint(d, $"{d:MM-dd}日");
                    }
                    else
                    {
                        var yStart = new DateTime(num4, 1, 1, 0, 0, 0);
                        var yEndEx = new DateTime(num4 + 1, 1, 1, 0, 0, 0);
                        var closed = ToClosedRange(yStart, yEndEx);
                        return (closed.start, closed.end, $"{num4}年");
                    }
                }

                // 单一：年月
                if (TryParseDateTime(s, "yyyyMM", null, out var ym) ||
                    TryParseDateTime(AppendDay(s, "-01"), "yyyy-MM-dd", null, out ym))
                {
                    var mStart = new DateTime(ym.Year, ym.Month, 1, 0, 0, 0);
                    var mEndEx = FirstDayOfNextMonth(ym.Year, ym.Month);
                    var closed = ToClosedRange(mStart, mEndEx);
                    return (closed.start, closed.end, $"{ym:yyyyMM}月");
                }

                // 单一：无年份的日（当年）
                if (TryParseDateTime(s, "MMdd", currentYear, out var md) ||
                    TryParseDateTime(s, "MM-dd", currentYear, out md))
                {
                    return BuildDayPoint(md, $"{md:MM-dd}日");
                }

                // 单一：再次兜底的带小时无年份
                if (s.Contains(":"))
                {
                    if (TryParseDateTime(s, "MMdd:HH", currentYear, out var f5))
                        return BuildHourPoint(f5, $"{f5:MM-dd} {f5:HH}点");

                    if (TryParseDateTime(s, "MM-dd:HH", currentYear, out var f6))
                        return BuildHourPoint(f6, $"{f6:MM-dd} {f6:HH}点");
                }
            }

            // 兜底：返回当年
            return (0, 0, string.Empty);
        }

        // —— 辅助函数们 —— //

        private static (long start, long end) ToClosedRange(DateTime startLocal, DateTime endExclusiveLocal)
        {
            // 均按“中国时区”解释，再换算成 Unix 秒
            long s = ToUnixSecondsChina(startLocal);
            long eExclusive = ToUnixSecondsChina(endExclusiveLocal);
            long eClosed = Math.Max(s, eExclusive - 1); // 防御：避免负区间
            return (s, eClosed);
        }

        private static (long start, long end, string unit) BuildHourRange(DateTime startHour, DateTime endHour, string unit)
        {
            var endEx = endHour.AddHours(1); // 右开：到 endHour 的下一小时
            var rng = ToClosedRange(startHour, endEx);
            return (rng.start, rng.end, unit);
        }

        private static (long start, long end, string unit) BuildDayRange(DateTime startDay, DateTime endDay, string unit)
        {
            var endEx = endDay.Date.AddDays(1); // 右开：到次日 00:00
            var rng = ToClosedRange(startDay.Date, endEx);
            return (rng.start, rng.end, unit);
        }

        private static (long start, long end, string unit) BuildHourPoint(DateTime pointHour, string unit)
        {
            var start = pointHour;                // 当小时起
            var endEx = pointHour.AddHours(1);    // 到下一小时
            var rng = ToClosedRange(start, endEx);
            return (rng.start, rng.end, unit);
        }

        private static (long start, long end, string unit) BuildDayPoint(DateTime pointDay, string unit)
        {
            var start = pointDay.Date;               // 当天 00:00:00
            var endEx = pointDay.Date.AddDays(1);    // 到次日 00:00:00
            var rng = ToClosedRange(start, endEx);
            return (rng.start, rng.end, unit);
        }

        private static DateTime FirstDayOfNextMonth(int year, int month)
            => month == 12 ? new DateTime(year + 1, 1, 1, 0, 0, 0) : new DateTime(year, month + 1, 1, 0, 0, 0);

        private static string AppendDay(string ym, string daySuffix) => ym.Length == 7 ? ym + daySuffix : ym;

        private static bool TryParseYear(string s, out int year)
        {
            year = 0;
            if (string.IsNullOrEmpty(s) || s.Length != 4)
                return false;
            if (!int.TryParse(s, out var y))
                return false;
            if (y < 1 || y > 9999)
                return false;
            year = y;
            return true;
        }

        /// <summary>
        /// 解析固定格式的日期字符串为“本地时间”（按需要补全年份）。
        /// - format: 诸如 "yyyy-MM-dd", "yyyyMMdd:HH", "MM-dd", "MMdd:HH" 等
        /// - defaultYear: 若为 null 则不改动；若提供且 format 无年份，则用该年补全
        /// </summary>
        private static bool TryParseDateTime(string s, string format, int? defaultYear, out DateTime dt)
        {
            var styles = DateTimeStyles.None;
            var ci = CultureInfo.InvariantCulture;

            if (!DateTime.TryParseExact(s, format, ci, styles, out var parsed))
            {
                dt = default;
                return false;
            }

            // 如果 format 本身没有年份（如 "MM-dd", "MMdd", "MM-dd:HH", "MMdd:HH"）
            // 则用 defaultYear 填补。否则按解析出的年份。
            bool formatHasYear =
                format.Contains("yyyy", StringComparison.OrdinalIgnoreCase) ||
                format.Contains("yyy", StringComparison.OrdinalIgnoreCase); // 保险

            if (!formatHasYear)
            {
                if (defaultYear is int y)
                    dt = new DateTime(y, parsed.Month, parsed.Day, parsed.Hour, parsed.Minute, parsed.Second);
                else
                    dt = parsed; // 没给 defaultYear 就保持不变（几乎不会走到这里）
            }
            else
            {
                dt = parsed;
            }

            // 统一当作“本地中国时间”的“未指定 Kind”处理（避免被当成本机 Local 或 UTC）
            dt = DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
            return true;
        }

        /// <summary>
        /// 把“按中国时区理解的本地时间”换算成 Unix 秒。
        /// </summary>
        private static long ToUnixSecondsChina(DateTime localChinaTime)
        {
            // localChinaTime.Kind 视为 Unspecified（或 Local/UTC 都行），但我们强制按中国时区解释
            var tz = GetChinaTimeZone();
            var offset = tz.GetUtcOffset(localChinaTime);
            var dto = new DateTimeOffset(localChinaTime, offset);
            return dto.ToUnixTimeSeconds();
        }

        /// <summary>
        /// 获取中国时区（跨平台兼容）。
        /// </summary>
        private static TimeZoneInfo GetChinaTimeZone()
        {
            // Windows: "China Standard Time"
            // Linux/macOS: "Asia/Shanghai"
            try { return TimeZoneInfo.FindSystemTimeZoneById("China Standard Time"); }
            catch
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Shanghai"); }
                catch
                {
                    // 兜底：固定 +08:00（无夏令时）
                    return TimeZoneInfo.CreateCustomTimeZone("GMT+08", TimeSpan.FromHours(8), "GMT+08", "GMT+08");
                }
            }
        }
    }
}
