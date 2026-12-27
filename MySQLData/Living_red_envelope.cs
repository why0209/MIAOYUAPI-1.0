using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听红包
    /// </summary>
    public class Living_red_envelope
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// VTB UID
        /// </summary>
        public ulong Vtb_Uid { set; get; }

        /// <summary>
        /// VTB ROOM UID
        /// </summary>
        public int Vtb_Roomid { set; get; }

        /// <summary>
        /// USER UID
        /// </summary>
        public ulong User_Uid { set; get; }

        /// <summary>
        /// USER UNAME
        /// </summary>
        [SugarColumn(Length = 100)]
        public string User_Uname { set; get; }

        /// <summary>
        /// 红包金额
        /// </summary>
        public int Red_Price { set; get; }

        /// <summary>
        /// 时间戳
        /// </summary>
        public ulong Time { set; get; }

        /// <summary>
        /// 场次Key
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Ckey { set; get; }
    }
}
