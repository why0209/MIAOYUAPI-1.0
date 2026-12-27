using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听列表
    /// </summary>
    public class Living_vtbs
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
        /// 状态 1异常 0正常
        /// </summary>
        public int State { set; get; }

        /// <summary>
        /// 名称
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Uname { set; get; }
    }
}
