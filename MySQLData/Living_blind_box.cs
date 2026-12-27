using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听盲盒
    /// </summary>
    public class Living_blind_box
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
        /// VTB UNAME
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Vtb_Uname { set; get; }

        /// <summary>
        /// VTB ROOM UID
        /// </summary>
        public int Vtb_Roomid { set; get; }

        /// <summary>
        /// 盲盒名称
        /// </summary>
        [SugarColumn(Length = 100)]
        public string BlindBox_Name { set; get; }

        /// <summary>
        /// 盲盒金额
        /// </summary>
        public int BlindBox_Price { set; get; }

        /// <summary>
        /// 盲盒爆出礼物名称
        /// </summary>
        [SugarColumn(Length = 100)]
        public string BlindBox_Gift_Name { set; get; }

        /// <summary>
        /// 盲盒爆出礼物金额
        /// </summary>
        public int BlindBox_Gift_Price { set; get; }

        /// <summary>
        /// 盲盒爆出礼物数量
        /// </summary>
        [SugarColumn(DefaultValue = "1")]
        public int BlindBox_Gift_Count { set; get; }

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
