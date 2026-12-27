using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    public class Living_ai_model
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// Text
        /// </summary>
        [SugarColumn(ColumnDataType = "text")]
        public string Text { set; get; }

        /// <summary>
        /// 类型
        /// </summary>
        public string Type { set; get; }
    }
}
