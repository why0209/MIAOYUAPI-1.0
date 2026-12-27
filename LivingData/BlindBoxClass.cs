namespace WebApplicationAPI.LivingData
{
    public class BlindBoxClass
    {
        public class DailyStatistics
        {
            public DateTime Date { get; set; } // 日期
            public double TotalProfitAmount { get; set; } // 总盈亏金额 (单位：千)
            public List<BlindBoxGroup> BlindBoxGroups { get; set; } // 盲盒分组统计列表
        }
        public class WeeklyStatistics
        {
            public int Year { get; set; } // 年份
            public int WeekOfYear { get; set; } // 一年中的第几周
            public double TotalProfitAmount { get; set; } // 总盈亏金额 (单位：千)
            public List<BlindBoxGroup> BlindBoxGroups { get; set; } // 盲盒分组统计列表
        }

        public class YearlyStatistics
        {
            public int Year { get; set; } // 年份
            public double TotalProfitAmount { get; set; } // 总盈亏金额 (单位：千)
            public List<BlindBoxGroup> BlindBoxGroups { get; set; } // 盲盒分组统计列表
        }
        public class MonthlyStatistics
        {
            public int Year { get; set; } // 年份
            public int Month { get; set; } // 月份
            public double TotalProfitAmount { get; set; } // 总盈亏金额 (单位：千)
            public List<BlindBoxGroup> BlindBoxGroups { get; set; } // 盲盒分组统计列表
        }

        public class BlindBoxGroup
        {
            public string BlindBox_Name { get; set; } // 盲盒种类
            public double Total_Gift_Price { get; set; } // 总收益金额
            public double Total_Price { get; set; } // 总投入金额
            public double Profit_Amount { get; set; } // 盈亏金额 (单位：千)
            public int BlindBox_Count { get; set; } // 盲盒开了多少个
        }


    }
}
