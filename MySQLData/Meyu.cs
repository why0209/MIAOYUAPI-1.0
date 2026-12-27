using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 么鱼动态图片
    /// </summary>
    public class Meyu
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// 标题
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Title { set; get; }

        /// <summary>
        /// 地址
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, Length = 100)]
        public string Picurl { set; get; }
    }
}
