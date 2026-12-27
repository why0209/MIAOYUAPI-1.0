using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// Vtbs表内容
    /// </summary>
    public class Vtbs
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// VTB UID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public ulong Uid { set; get; }

        /// <summary>
        /// VTB名称
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Uname { set; get; }

        /// <summary>
        /// 房间号
        /// </summary>
        public ulong Roomid { set; get; }
    }
}
