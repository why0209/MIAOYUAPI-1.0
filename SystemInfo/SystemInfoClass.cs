using Newtonsoft.Json.Linq;
using static WebApplicationAPI.BiliBasic.BiliEnum;
using WebApplicationAPI.BiliBasic;
using CZGL.SystemInfo;
using System.Runtime.InteropServices;
using System.Management;
using CZGL.SystemInfo.Linux;
using System.Text;
using WebApplicationAPI.LivingData;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.SystemInfo
{
    /// <summary>
    /// 系统状态 基类
    /// </summary>
    public class SystemInfoClass
    {
        /// <summary>
        /// 获取MySQL状态
        /// </summary>
        /// <returns></returns>
        public static string MySQLStateAsync(string apikey)
        {
            BasicTools basicTools = new();
            if (!Config.IsValidApiKey(apikey)) return "APIKey不正确！";
            StringBuilder MySQLConfig = new();
            MySQLConfig.AppendLine($"MySQL Living_data 插入：{basicTools.SplitNumber(BiliListMessage<Living_data>.ListCount)}t/s");
            MySQLConfig.AppendLine($"MySQL Living_list 更新：{basicTools.SplitNumber(BiliListMessageProcessorUpdate.UpdateListCount)} / {basicTools.SplitNumber(BiliListMessageProcessorUpdate.ListCount)}t/s");
            MySQLConfig.AppendLine($"MySQL Living_blind_box 插入：{basicTools.SplitNumber(BiliListMessageProcessor<Living_blind_box>.ListCount)}t/s");
            MySQLConfig.AppendLine($"MySQL Living_red_envelope 插入：{basicTools.SplitNumber(BiliListMessageProcessor<Living_red_envelope>.ListCount)}t/s");
            MySQLConfig.AppendLine($"MySQL Living_room_event 插入：{basicTools.SplitNumber(BiliListMessageProcessor<Living_room_event>.ListCount)}t/s");
            MySQLConfig.AppendLine($"总场次：{MySQLTools.Live_Table.DbMaintenance.GetTableInfoList().Count}");
            return MySQLConfig.ToString();
        }

        /// <summary>
        /// 获取运行状态信息
        /// </summary>
        /// <param name="apikey"></param>
        /// <param name="tag"></param>
        /// <returns></returns>
        public static string SystemInfo(string apikey, string tag = "本地")
        {
            //BILI基础工具
            BasicTools basicTools = new();
            if (!Config.IsValidApiKey(apikey))
            {
                return basicTools.SetTrueJArray(null, JObjectCode.Error, "APIKey不正确！");
            }
            //系统基础信息
            JObject systemBasic = new(){
                    {"FrameworkDescription", SystemPlatformInfo.FrameworkDescription},
                    {"FrameworkVersion", SystemPlatformInfo.FrameworkVersion},
                    {"OSArchitecture", SystemPlatformInfo.OSArchitecture},
                    {"OSPlatformID", SystemPlatformInfo.OSPlatformID},
                    {"OSVersion", SystemPlatformInfo.OSVersion},
                    {"OSDescription", SystemPlatformInfo.OSDescription},
                    {"ProcessArchitecture", SystemPlatformInfo.ProcessArchitecture},
                    {"ProcessorCount", SystemPlatformInfo.ProcessorCount},
                    {"IsUserInteractive", SystemPlatformInfo.IsUserInteractive},
                    {"MemoryPageSize", SystemPlatformInfo.MemoryPageSize},
                    {"Tag",tag }
                };
            //获取硬盘状态
            //DESK
            DiskInfo[] pD = DiskInfo.GetDisks();
            JArray diskInfo = [];
            //总量
            double TotalSize = 0;
            //使用
            double UsedSize = 0;
            foreach (DiskInfo item in pD)
            {
                if (item.DriveInfo.IsReady)
                {
                    double Total = Math.Round(item.TotalSize / Math.Pow(1024, 3), 1);
                    double Used = Math.Round(item.UsedSize / Math.Pow(1024, 3), 1);
                    JObject disk = new()
                    {
                        {"ID", item.Id},
                        {"FileSystem", item.FileSystem},
                        {"DriveType", item.DriveType.ToString()},
                        {"FreeSpace", Math.Round(item.FreeSpace / Math.Pow(1024, 3),1)},
                        {"TotalSize", Total},
                        {"UsedSize", Used}
                    };
                    TotalSize += Total;
                    UsedSize += Used;
                    diskInfo.Add(disk);
                }
            }
            systemBasic.Add("Disk", diskInfo);
            //DISK
            systemBasic.Add("DISK", $"{(int)(UsedSize / TotalSize * 100)}");
            //DISK USED
            systemBasic.Add("DISK_UsedSize", $"{Math.Round(UsedSize, 1)}");
            //DISK TotalSize
            systemBasic.Add("DISK_TotalSize", $"{Math.Round(TotalSize, 1)}");
            //CPU
            CPUTime v1 = CPUHelper.GetCPUTime();
            Thread.Sleep(1000);
            var v2 = CPUHelper.GetCPUTime();
            var value = CPUHelper.CalculateCPULoad(v1, v2);
            systemBasic.Add("CPU", $"{(int)(value * 100)}");
            //RAM
            var memory = MemoryHelper.GetMemoryValue();
            systemBasic.Add("RAM", $"{memory.UsedPercentage}");
            //内存
            systemBasic.Add("RAM_UsedSize", $"{Math.Round(memory.UsedPhysicalMemory / (1024d * 1024), 2)}");
            systemBasic.Add("RAM_TotalSize", $"{Math.Round(memory.TotalPhysicalMemory / (1024d * 1024), 2)}");
            //判断系统类型
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                //WIN
                //CPU ID
                JArray CpuIDInfo = [];
                var searcher = new ManagementObjectSearcher("select * from Win32_Processor");
                foreach (var item in searcher.Get())
                {
                    JObject Cpuid = new()
                    {
                        {"CPU_ID",(string)item["Name"] },
                        {"CPU_MHZ",item["CurrentClockSpeed"].ToString() },
                        {"CPU_HART",item["NumberOfCores"].ToString() },
                        {"CPU_PROCRESSORS",item["NumberOfLogicalProcessors"].ToString() }
                    };
                    CpuIDInfo.Add(Cpuid);
                }
                systemBasic.Add("CPU_ID", CpuIDInfo);
            }
            //LINUX
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                JArray CpuIDInfo = [];
                string[] cpuInfoLines = File.ReadAllLines("/proc/cpuinfo");
                string cpuModel = "";
                double cpuMhz = 0.0;
                int coreCount = 0;
                HashSet<int> processorIds = [];
                foreach (string line in cpuInfoLines)
                {
                    if (line.StartsWith("model name"))
                    {
                        string[] parts = line.Split(':');
                        cpuModel = parts[1].Trim();
                    }
                    else if (line.StartsWith("cpu MHz"))
                    {
                        string[] parts = line.Split(':');
                        cpuMhz = double.Parse(parts[1].Trim());
                    }
                    else if (line.StartsWith("processor"))
                    {
                        string[] parts = line.Split(':');
                        int processorId = int.Parse(parts[1].Trim());
                        if (!processorIds.Contains(processorId))
                        {
                            processorIds.Add(processorId);
                            coreCount++;
                        }
                    }
                }
                JObject Cpuid = new()
                {
                    {"CPU_ID",cpuModel },
                    {"CPU_MHZ",Math.Round(cpuMhz,2) },
                    {"CPU_HART",coreCount },
                    {"CPU_PROCRESSORS",SystemPlatformInfo.ProcessorCount }
                 };
                CpuIDInfo.Add(Cpuid);
                systemBasic.Add("CPU_ID", CpuIDInfo);
            }
            return basicTools.SetTrueJArray([
            systemBasic,
                    ], JObjectCode.Success, "获取成功！");
        }
    }
}
