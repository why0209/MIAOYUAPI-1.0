namespace WebApplicationAPI.MySQLData
{
    using SqlSugar;

    namespace WebApplicationAPI.MySQLData
    {
        /// <summary>
        /// 监听基本信息列表
        /// </summary>
        public class Douyin_Living_vtbs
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
            /// ROOMID
            /// </summary>
            public ulong Roomid { set; get; }

            /// <summary>
            /// DOUYIN ID
            /// </summary>
            [SugarColumn(Length = 100)]
            public string Douyinid { set; get; }

            /// <summary>
            /// VTB UNAME
            /// </summary>
            public string Uname { set; get; }

            /// <summary>
            /// VTB PIC
            /// </summary>
            public string Pic { set; get; }

            /// <summary>
            /// SEC UID
            /// </summary>
            public string SecUid { set; get; }

            /// <summary>
            /// 状态 1异常 0正常
            /// </summary>
            public int State { set; get; }
        }
    }

}
