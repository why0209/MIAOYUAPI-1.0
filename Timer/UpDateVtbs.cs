using Newtonsoft.Json.Linq;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MySQLData;
using WebApplicationAPI.Request;

namespace WebApplicationAPI.Timer
{
    /// <summary>
    /// VTBS MOE
    /// </summary>
    public class UpDateVtbs
    {
        /// <summary>
        /// 更新VTBS.MOE内容
        /// </summary>
        public static void UpdateVtbsData()
        {
            //获取VTBS.MOE信息
            JToken jToken = HttpsRequest.GetRequestJSON(BasicUrl.VtbsMoeList);
            int totalTicks = jToken.Count();
            for (int i = 0; i < jToken.Count(); i++)
            {
                ulong Uid = Convert.ToUInt64(jToken?[i]?["mid"]?.ToString());
                Vtbs Vtbs = new()
                {
                    Uid = Uid,
                    Uname = jToken?[i]?["uname"]?.ToString(),
                    Roomid = Convert.ToUInt64(jToken?[i]?["roomid"]?.ToString())
                };
                //是否存在？
                //若大于0 更新
                if (MySQLTools.Table.Queryable<Vtbs>().Any(t => t.Uid == Uid) && Uid != 0)
                {
                    //不更新Roomid
                    MySQLTools.Table.Updateable(Vtbs).
                         Where(t => t.Uid == Uid).
                         ExecuteCommand();
                }
                else
                {
                    //新增
                    MySQLTools.Table.Insertable(Vtbs).ExecuteCommand();
                }
            }
        }

        /// <summary>
        /// 清理VTB列表（账号已注销/刷新名称）
        /// </summary>
        public static void ClearVtbsData()
        {
            if (!LivingDataMain.Living_list.IsEmpty)
            {
                //获取当前列表内所有VTB信息
                string Uids = string.Join(",", LivingDataMain.Living_list.Keys);
                //批量查询
                JToken UidData = BiliTools.GetBiliUserListAsync(Uids).Result;
                //查询值不为空时
                if (UidData.Any())
                {
                    //遍历查询集
                    foreach (JToken item in UidData)
                    {
                        string Uname = (string)item["name"];
                        ulong Unid = (ulong)item["mid"];
                        //如果Name="账号已注销" 则移除监控
                        if (Uname == "账号已注销")
                        {
                            //删除
                            if (LivingDataMain.Living_list.TryRemove(Unid, out int removedValue))
                            {
                                LivingDataMain.StopTask(Unid, $"BILI自动任务 - {Uname}({Unid}) 已被用户移出监听列表并停止录制！");
                                if (MySQLTools.Table.Deleteable<Living_vtbs>().Where(t => t.Uid == Unid).ExecuteCommandHasChange())
                                {
                                    LogHelper.Info($"BILI自动任务 - {Uname}({Unid}) 已从库中移除！");
                                }
                                else
                                {
                                    LogHelper.Info($"BILI自动任务 - {Uname}({Unid}) 移除失败！请检查数据库！");
                                }
                            }
                            else
                            {
                                LogHelper.Info($"BILI自动任务 - {Uname}({Unid}) 移出失败！当前UID不存在于列表！");
                            }
                        }
                        //若未注销账户 则更新名称
                        else 
                        {
                            MySQLTools.Table.Updateable<Living_vtbs>().SetColumns(t => t.Uname, Uname).Where(t => t.Uid == Unid).ExecuteCommand();
                        }
                    }
                }
            }
        }
    }
}
