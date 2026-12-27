using SqlSugar;

namespace WebApplicationAPI.MySQLData
{
    public class User_following
    {
        /// <summary>
        /// Id
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int Id { set; get; }

        /// <summary>
        /// USER UID
        /// </summary>
        [SugarColumn(IsPrimaryKey = true)]
        public ulong Uid { set; get; }

        /// <summary>
        /// USER FOLLOW UID
        /// </summary>
        [SugarColumn(ColumnDataType = "text")]
        public string Following { set; get; }
    }
}
