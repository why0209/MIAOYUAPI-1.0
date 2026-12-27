using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// BILI MIX
    /// </summary>
    [SugarIndex(null, nameof(Uid), OrderByType.Asc)]
    [SugarIndex(null, nameof(Vtb_Uid), OrderByType.Asc)]
    [SugarIndex(null, nameof(Ckey), OrderByType.Asc)]
    [SugarIndex(null, nameof(Gift_Type), OrderByType.Asc)]
    [SugarIndex(null, nameof(Gift_Name), OrderByType.Asc)]
    [SugarIndex(null, nameof(Time), OrderByType.Asc)]
    [SugarIndex(null, nameof(Type), OrderByType.Asc)]
    public class Living_data_mix
    {
        /// <summary>
        /// ID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, IsIdentity = true)]
        public long Id { get; set; }

        /// <summary>
        /// USER UID
        /// </summary>
        public long Uid { set; get; }

        /// <summary>
        /// UNAME NAME
        /// </summary>
        public string Uname { set; get; }

        /// <summary>
        /// VTB UID
        /// </summary>
        public long Vtb_Uid { set; get; }

        /// <summary>
        /// VTB NAME
        /// </summary>
        public string Vtb_Uname { set; get; }

        /// <summary>
        /// 礼物名称
        /// </summary>
        [SugarColumn(ColumnDataType = "symbol")]
        public string Gift_Name { set; get; }

        /// <summary>
        /// 礼物数量
        /// </summary>
        public int Gift_Num { set; get; }

        /// <summary>
        /// 礼物金额
        /// </summary>
        public decimal Gift_Price { set; get; }

        /// <summary>
        /// 礼物类型
        /// </summary>
        [SugarColumn(ColumnDataType = "symbol")]
        public string Gift_Type { set; get; }

        /// <summary>
        /// 文本
        /// </summary>
        public string Text { set; get; }

        /// <summary>
        /// 类型
        /// </summary>
        public int Type { set; get; }

        /// <summary>
        /// Ckey
        /// </summary>
        public string Ckey { set; get; }

        /// <summary>
        /// 时间戳
        /// </summary>
        [TimeDbSplitField(DateType.Year)]
        [SugarColumn(IsOnlyIgnoreUpdate = true)]
        public DateTime Time { get; set; }
    }
}
