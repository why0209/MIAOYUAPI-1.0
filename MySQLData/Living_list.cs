using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听基本信息列表
    /// </summary>
    public class Living_list
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// VTB UID
        /// </summary>
        public ulong Uid { set; get; }

        /// <summary>
        /// VTB UNAME
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Uname { set; get; }

        /// <summary>
        /// 起始直播时间戳
        /// </summary>
        public ulong Living_time { set; get; }

        /// <summary>
        /// 终止直播时间戳
        /// </summary>
        public ulong End_time { set; get; }

        /// <summary>
        /// 看过人数
        /// </summary>
        public uint Watched { set; get; }

        /// <summary>
        /// 粉丝团人数
        /// </summary>
        public uint FansClub { set; get; }

        /// <summary>
        /// 分享次数
        /// </summary>
        [SugarColumn(DefaultValue = "0")]
        public uint Share { set; get; }

        /// <summary>
        /// 在线人数
        /// </summary>
        [SugarColumn(DefaultValue = "0")]
        public uint Online { set; get; }

        /// <summary>
        /// 粉丝人数
        /// </summary>
        public uint Fans { set; get; }

        /// <summary>
        /// 高能榜人数
        /// </summary>
        public uint Rank { set; get; }

        /// <summary>
        /// PK次数
        /// </summary>
        public uint PK { set; get; }

        /// <summary>
        /// 船员入场次数
        /// </summary>
        public uint CrewBack { set; get; }

        /// <summary>
        /// 点赞总数
        /// </summary>
        public uint Click { set; get; }

        /// <summary>
        /// 点赞人数
        /// </summary>
        public uint User_Click { set; get; }

        /// <summary>
        /// 舰队人数
        /// </summary>
        [SugarColumn(DefaultValue = "0")]
        public int Cap_Count { set; get; }

        /// <summary>
        /// 标题
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Title { set; get; }

        /// <summary>
        /// 场次主封面
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Cover { set; get; }

        /// <summary>
        /// 场次关键帧封面
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Frame { set; get; }

        /// <summary>
        /// 用户头像
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Face { set; get; }

        /// <summary>
        /// V2分区
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Area_v2_Name { set; get; }

        /// <summary>
        /// V2子分区
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Area_v2_Parent_Name { set; get; }

        /// <summary>
        /// 场次Key
        /// </summary>
        [SugarColumn(IsPrimaryKey = true, Length = 100)]
        public string Ckey { set; get; }

        /// <summary>
        /// 场次标记
        /// </summary>
        [SugarColumn(DefaultValue = "0")]
        public int Flag { set; get; }
    }
}
