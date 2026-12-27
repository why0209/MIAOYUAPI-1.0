using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 粉丝牌
    /// </summary>
    public class Pais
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
        /// VTB 名称
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Uname { set; get; }

        /// <summary>
        /// VTB 房间号
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Roomid { set; get; }

        /// <summary>
        /// VTB 粉丝牌名称
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public string Pname { set; get; }

        /// <summary>
        /// VTB 粉丝牌ID
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public double Pnid { set; get; }

        /// <summary>
        /// 认证标识（0个人 1机构 2无）
        /// </summary>
        [SugarColumn(IsNullable = true)]
        public int Rz { set; get; }
    }
}
