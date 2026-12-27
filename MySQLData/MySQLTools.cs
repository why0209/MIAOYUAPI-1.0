using BarrageGrab.Entity.Protobuf.Douyin;
using Microsoft.Extensions.FileSystemGlobbing;
using Newtonsoft.Json.Linq;
using MySqlConnector;
using SqlSugar;
using System.Text;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MySQLData.WebApplicationAPI.MySQLData;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.MySQLData
{
    /// <summary>
    /// MySQL辅助工具
    /// </summary>
    public class MySQLTools
    {
        /// <summary>
        /// Table
        /// </summary>
        public static SqlSugarScope Table;

        /// <summary>
        /// Live Table
        /// </summary>
        public static SqlSugarScope Live_Table;

        /// <summary>
        /// Live Table Name
        /// </summary>
        public static string Live_Table_Name;

        /// <summary>
        /// BILI QUEST DB
        /// </summary>
        //public static SqlSugarScope Bili_Live_Table;

        // 直接连接业务库，避免要求部署账号访问 MySQL 系统库。
        private static void EnsureDatabase(string connectionString)
        {
            try
            {
                using var existing = new MySqlConnection(connectionString);
                existing.Open();
            }
            catch (MySqlException ex) when (ex.Number == 1049) // Unknown database
            {
                var builder = new MySqlConnectionStringBuilder(connectionString);
                string database = builder.Database.Replace("`", "``");
                builder.Database = string.Empty;
                using var server = new MySqlConnection(builder.ConnectionString);
                server.Open();
                using var create = server.CreateCommand();
                create.CommandText = $"CREATE DATABASE IF NOT EXISTS `{database}` CHARACTER SET utf8mb4";
                create.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 创建库和表
        /// </summary>
        public static void CreatDbAndTable()
        {
            ConnectionConfig connConfig = new()
            {
                ConnectionString = Config.MySQL,
                DbType = DbType.MySql,
                IsAutoCloseConnection = true
            };
            Table = new SqlSugarScope(connConfig);

            //创建监听数据库表
            ConnectionConfig connConfig_live = new()
            {
                ConnectionString = Config.MySQLLivingData,
                DbType = DbType.MySql,
                IsAutoCloseConnection = true
            };
            Live_Table = new SqlSugarScope(connConfig_live);

            ////创建BILI_QUEST_DB 混合查询
            //ConnectionConfig connConfig_Mix_Bili = new()
            //{
            //    DbType = DbType.QuestDB,
            //    ConnectionString = Config.Quest,
            //    InitKeyType = InitKeyType.Attribute,
            //    IsAutoCloseConnection = true
            //};
            //Bili_Live_Table = new SqlSugarScope(connConfig_Mix_Bili);

            // 配置 Aop 以打印 SQL 语句
            //Table.Aop.OnLogExecuting = (sql, pars) =>
            //{
            //    Console.WriteLine(sql); // 打印 SQL 语句
            //    foreach (var param in pars) // 打印 SQL 参数
            //    {
            //        Console.WriteLine($"{param.ParameterName} = {param.Value}");
            //    }
            //};

            EnsureDatabase(Config.MySQL);
            EnsureDatabase(Config.MySQLLivingData);

            Table.CodeFirst.InitTables(
                typeof(Vtbs),
                typeof(Pais),
                typeof(Meyu),
                typeof(Living_vtbs),
                typeof(Living_list),
                typeof(Living_blind_box),
                typeof(Living_red_envelope),
                typeof(Living_room_event),
                typeof(Douyin_Living_vtbs),
                typeof(Douyin_Living_list),
                typeof(User_following),
                typeof(Living_ai_model));

            //Bili_Live_Table.CodeFirst.InitTables(typeof(Living_data_mix));

            //创建索引
            CreatIndex();

            Live_Table_Name = Live_Table.Ado.Connection.Database;

            BiliListMessage<Living_data>.StartProcessing();
            BiliListMessageProcessor<Living_blind_box>.StartProcessing();
            BiliListMessageProcessor<Living_red_envelope>.StartProcessing();
            BiliListMessageProcessor<Living_room_event>.StartProcessing();
            BiliListMessageProcessorUpdate.StartProcessing();
        }

        /// <summary>
        /// 获取VTBS.MOE内容
        /// </summary>
        public static async void GetVtbsData()
        {
            if (!string.IsNullOrEmpty(Deployment.Value("GatewayUrl")) && Table.Queryable<Vtbs>().Count() <= 0)
            {
                //获取VTBS.MOE信息
                JToken jToken = await HttpsRequest.GetRequestAsync(BasicUrl.VtbsMoeList);
                List<Vtbs> dataList = [];
                for (int i = 0; i < jToken.Count(); i++)
                {
                    ulong Uid = Convert.ToUInt64(jToken?[i]?["mid"]?.ToString());
                    if (Uid != 0)
                    {
                        dataList.Add(new Vtbs()
                        {
                            Uid = Uid,
                            Uname = jToken?[i]?["uname"]?.ToString(),
                            Roomid = Convert.ToUInt64(jToken?[i]?["roomid"]?.ToString())
                        });
                    }
                }
                //去重
                dataList = dataList.GroupBy(p => p.Uid)
                    .Select(group => group.First())
                    .ToList();
                //插入
                if (dataList.Count > 0) await Table.Fastest<Vtbs>().BulkCopyAsync(dataList);
            }
        }

        /// <summary>
        /// 获取粉丝牌内容
        /// </summary>
        public static async void GetFansPaiDataAsync()
        {
            if (Table.Queryable<Pais>().Count() <= 0)
            {
                //获取.JSON文件信息
                if (!File.Exists(Path.Combine(Config.CurrentDirectory, "bestpai.json"))) return;
                using StreamReader pSr = new(@$"{Config.CurrentDirectory}/bestpai.json", Encoding.Default);
                string pFe = pSr.ReadToEnd();
                JToken jToken = JToken.Parse(pFe);
                List<Pais> dataList = [];
                for (int i = 0; i < jToken["RECORDS"].Count(); i++)
                {
                    ulong Uid = (ulong)jToken["RECORDS"][i]["uid"];
                    if (Uid != 0)
                    {
                        dataList.Add(new Pais()
                        {
                            Uid = (ulong)jToken["RECORDS"][i]["uid"],
                            Roomid = (string)jToken["RECORDS"][i]["roomid"],
                            Pname = (string)jToken["RECORDS"][i]["pname"],
                            Pnid = (double)jToken["RECORDS"][i]["pid"],
                            Uname = (string)jToken["RECORDS"][i]["puname"],
                            Rz = (int)jToken["RECORDS"][i]["rz"]
                        });
                    }
                }
                //去重
                dataList = dataList.GroupBy(p => p.Uid)
                    .Select(group => group.First())
                    .ToList();
                //插入
                if (dataList.Count > 0) await Table.Fastest<Pais>().BulkCopyAsync(dataList);
            }
        }

        /// <summary>
        /// 获取MEYU图库
        /// </summary>
        /// <param name="pb">是否强制执行</param>
        public static async void GeMeyuDataAsync(bool pb)
        {
            if (Table.Queryable<Meyu>().Count() <= 0 || pb)
            {
                //获取.JSON文件信息
                if (!File.Exists(Path.Combine(Config.CurrentDirectory, "meyu.json"))) return;
                using StreamReader pSr = new(@$"{Config.CurrentDirectory}/meyu.json", Encoding.Default);
                string pFe = pSr.ReadToEnd();
                JToken jToken = JToken.Parse(pFe);
                List<Meyu> dataList = [];
                //遍历
                for (int i = 0; i < jToken.Count(); i++)
                {
                    dataList.Add(new Meyu()
                    {
                        Title = (string)jToken[i]["name"],
                        Picurl = (string)jToken[i]["pic_url"],
                    });
                }
                //去重
                dataList = dataList.GroupBy(p => p.Picurl)
                    .Select(group => group.First())
                    .ToList();
                if (dataList.Count == 0) return;
                Table.DbMaintenance.TruncateTable<Meyu>();
                //插入
                await Table.Fastest<Meyu>().BulkCopyAsync(dataList);
            }
        }

        /// <summary>
        /// 初始化监听列表
        /// </summary>
        public static void LoadListenList()
        {
            if (Table.Queryable<Living_vtbs>().Count() > 0)
            {
                //查询
                List<Living_vtbs> vtbs = Table.Queryable<Living_vtbs>().ToList();
                foreach (Living_vtbs item in vtbs) 
                {
                    if (!LivingDataMain.Living_list.ContainsKey(item.Uid))
                    {
                        LivingDataMain.Living_list.TryAdd(item.Uid, item.State);
                    }
                }
                LogHelper.Info($"BILI 监听列表数量 - {LivingDataMain.Living_list.Count}");
            }
        }

        /// <summary>
        /// 初始化抖音监听列表
        /// </summary>
        public static void LoadDouyinListenList()
        {
            if (Table.Queryable<Douyin_Living_vtbs>().Count() > 0)
            {
                //查询
                List<Douyin_Living_vtbs> vtbs = Table.Queryable<Douyin_Living_vtbs>().ToList();
                foreach (Douyin_Living_vtbs item in vtbs)
                {
                    if (!Douyin.LivingDataMain.Living_list.ContainsKey(item.Roomid))
                    {
                        Douyin.LivingDataMain.Living_list.TryAdd(item.Roomid, item.State);
                    }
                }
                LogHelper.Info($"DOUYIN 监听列表数量 - {Douyin.LivingDataMain.Living_list.Count}");
            }
        }

        /// <summary>
        /// 索引静态集合
        /// </summary>
        private static Dictionary<string,string> TableIndex = new Dictionary<string, string>() 
        {
            {"Skey","Meyu|Picurl|true" },

            {"Pkey","Pais|Uid|false" },

            {"Vkey","Vtbs|Uid|true" },
            
            {"VFollowing","User_following|Uid|true" },

            {"VtbUidKey","Living_blind_box|Vtb_Uid|false" },
            {"BlindBoxNameKey","Living_blind_box|BlindBox_Name|false" },
            {"UserUidKey","Living_blind_box|User_Uid|false" },
            {"BlindBoxGiftNameKey","Living_blind_box|BlindBox_Gift_Name|false" },
            {"idx_living_blind_box_vtbuid_ckey","Living_blind_box|Vtb_Uid、Ckey|false" },

            {"idx_living_list_uid_endtime_ckey","Living_list|Uid、End_time、Ckey|false" },
            //没有Uid的Where条件
            //{"idx_living_uid","Living_list|Uid|false" },
            {"idx_living_list_covering","Living_list|Uid、End_time、Ckey、Uname、Living_time、Watched、FansClub、Fans、`Rank`|false" },
            {"idx_living_list_endtime","Living_list|End_time|false" },

            {"idx_living_room_event_ckey_type_time","Living_room_event|Ckey、Type、Time|false" },
            {"idx_living_room_event_time","Living_room_event|Time|false" },
            //手动创建
            //{"idx_living_room_event_ckey_type_text","Living_room_event|Ckey、Type、Text、Time|false" },
        };

        /// <summary>
        /// 创建索引
        /// </summary>
        private static void CreatIndex()
        {
            //遍历创建索引
            foreach (var item in TableIndex)
            {
                //索引是否存在
                if (!Table.DbMaintenance.IsAnyIndex(item.Key))
                {
                    List<string> values = [.. item.Value.Split('|')];
                    //复合索引
                    string[] Indexs = values[1].Split('、');
                    Table.DbMaintenance.CreateIndex(values[0], Indexs, item.Key, Convert.ToBoolean(values[2]));
                }
            }
        }
    }
}
