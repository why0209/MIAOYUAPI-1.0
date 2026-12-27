using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// 监听事件
    /// </summary>
    public class Living_room_event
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
        [SugarColumn(IsNullable = true)]
        public ulong User_Uid { set; get; }

        /// <summary>
        /// USER NAME
        /// </summary>
        [SugarColumn(IsNullable = true, DefaultValue = "")]
        public string User_Name { set; get; }

        /// <summary>
        /// 文本
        /// </summary>
        [SugarColumn(IsNullable = true, DefaultValue = "")]
        public string Text { set; get; }

        /// <summary>
        /// 事件类型
        /// </summary>
        public int Type { set; get; }

        /// <summary>
        /// 时间
        /// </summary>
        public ulong Time { set; get; }

        /// <summary>
        /// 场次Key
        /// </summary>
        [SugarColumn(Length = 100)]
        public string Ckey { set; get; }
    }
}
