using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// Douyin
    /// </summary>
    public class Douyin_Living_data
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// USER UID
        /// </summary>
        public ulong Uid { set; get; }

        /// <summary>
        /// UNAME UID
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Uname { set; get; }

        /// <summary>
        /// 礼物名称
        /// </summary>
        [SugarColumn(Length = 100, IsNullable = true, DefaultValue = "")]
        public string Gift_Name { set; get; }

        /// <summary>
        /// 礼物数量
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public int Gift_Num { set; get; }

        /// <summary>
        /// 礼物金额
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public int Gift_Price { set; get; }

        /// <summary>
        /// 礼物类型
        /// </summary>
        [SugarColumn(Length = 100, IsNullable = true, DefaultValue = "")]
        public string Gift_Type { set; get; }

        /// <summary>
        /// 文本
        /// </summary>
        [SugarColumn(IsNullable = true, DefaultValue = "")]
        public string Text { set; get; }

        /// <summary>
        /// 时间戳
        /// </summary>
        public ulong Time { set; get; }

        /// <summary>
        /// 类型
        /// </summary>
        public int Type { set; get; }
    }
}
