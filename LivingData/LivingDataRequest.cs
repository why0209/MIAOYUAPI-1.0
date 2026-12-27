using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp;
using System.Text;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 监听请求
    /// </summary>
    public class LivingDataRequest
    {
        /// <summary>
        /// 图表基地址
        /// </summary>
        public static string NodeBasicUrl => Deployment.Value("ChartUrl") is { Length: > 0 } url
            ? url.TrimEnd('/') : "http://127.0.0.1:3000";

        /// <summary>
        /// 图表获取地址
        /// </summary>
        public static string ChartBytes 
        { 
            get 
            {
                return $"{NodeBasicUrl}/generate-charts";
            }
        }

        /// <summary>
        /// 图表获取地址
        /// </summary>
        public static string DyChartBytes
        {
            get
            {
                return $"{NodeBasicUrl}/dy-generate-charts";
            }
        }

        /// <summary>
        /// 状态获取地址
        /// </summary>
        public static string ChartState
        {
            get
            {
                return $"{NodeBasicUrl}/state-charts";
            }
        }

        /// <summary>
        /// 盲盒大盘获取地址
        /// </summary>
        public static string BlindBoxState
        {
            get
            {
                return $"{NodeBasicUrl}/blindbox-charts";
            }
        }

        /// <summary>
        /// 获取Token、Wss地址
        /// </summary>
        /// <param name="Roomid"></param>
        public static async Task<JToken> GetTokenDataAsync(int Roomid) 
        {
            return await BiliTools.GetLiveToken(Roomid);
        }

        /// <summary>
        /// 获取查直播图表Bytes
        /// </summary>
        /// <param name="Unid"></param>
        /// <returns></returns>
        public static async Task<byte[]> GetChartBytesAsync(ulong Unid) 
        {
            try
            {
                string data = await LivingDataJsonClass.GetCreatChartsData(Unid);
                var client = new HttpClient();
                var content = new StringContent(data, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(ChartBytes, content);
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                throw new LivingDataException("图表获取失败！请检查网络~");
            }
        }

        /// <summary>
        /// 获取状态图表
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<byte[]> GetStateChartBytesAsync(JToken data)
        {
            try
            {
                // 图表只需要三项使用率，不发送完整的主机信息。
                var state = data["data"][0];
                var payload = System.Text.Json.JsonSerializer.Serialize(new
                {
                    data = new[] { new { CPU = (double)state["CPU"], RAM = (double)state["RAM"], DISK = (double)state["DISK"] } }
                });
                using var client = new HttpClient();
                using var content = new StringContent(payload, Encoding.UTF8, "application/json");
                using var response = await client.PostAsync(ChartState, content);
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                throw new LivingDataException("图表获取失败！请检查网络~");
            }
        }

        /// <summary>
        /// 获取盲盒大盘图表
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static async Task<byte[]> GetBlindBoxBytesAsync(string data)
        {
            try
            {
                var client = new HttpClient();
                var content = new StringContent(data, Encoding.UTF8, "application/json");
                var response = await client.PostAsync(BlindBoxState, content);
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                throw new LivingDataException("图表获取失败！请检查网络~");
            }
        }

        /// <summary>
        /// 根据类型获取图表信息
        /// </summary>
        /// <param name="data"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        /// <exception cref="LivingDataException"></exception>
        public static async Task<byte[]> GetAllChartBytesAsync(string data, string type)
        {
            try
            {
                var client = new HttpClient();
                var content = new StringContent(data, Encoding.UTF8, "application/json");
                var response = await client.PostAsync($"{NodeBasicUrl}/generate-{type}charts", content);
                return await response.Content.ReadAsByteArrayAsync();
            }
            catch
            {
                throw new LivingDataException("图表获取失败！请检查网络~");
            }
        }
    }
}
