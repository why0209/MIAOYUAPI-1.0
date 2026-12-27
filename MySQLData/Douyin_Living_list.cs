using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听基本信息列表
    /// </summary>
    public class Douyin_Living_list
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// UID
        /// </summary>
        public ulong Uid { set; get; }

        /// <summary>
        /// IDS
        /// </summary>
        public ulong Ids { set; get; }

        /// <summary>
        /// ROOMID
        /// </summary>
        public ulong Roomid { set; get; }

        /// <summary>
        /// VTB UNAME
        /// </summary>
        public string Uname { set; get; }

        /// <summary>
        /// SEC UID
        /// </summary>
        public string SecUid { set; get; }

        /// <summary>
        /// 起始直播时间戳
        /// </summary>
        public ulong Living_time { set; get; }

        /// <summary>
        /// 终止直播时间戳
        /// </summary>
        public ulong End_time { set; get; }

        /// <summary>
        /// 累计直播间人数
        /// </summary>
        public uint Watched { set; get; }

        /// <summary>
        /// 粉丝团人数
        /// </summary>
        public uint FansClub { set; get; }

        /// <summary>
        /// 点赞总数
        /// </summary>
        public uint Click { set; get; }

        /// <summary>
        /// 分享总数
        /// </summary>
        public uint Share { set; get; }

        /// <summary>
        /// 关注总数
        /// </summary>
        public uint Follow { set; get; }

        /// <summary>
        /// 标题
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Title { set; get; }

        /// <summary>
        /// 场次主封面
        /// </summary>
        [SugarColumn(Length = 500)]
        public string Cover { set; get; }

        /// <summary>
        /// 场次Key
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, Length = 100)]
        public string Ckey { set; get; }
    }
}
