using Newtonsoft.Json.Linq;
using SixLabors.ImageSharp.Drawing;
using System.Text.RegularExpressions;
using WebApplicationAPI.Request;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace WebApplicationAPI.CouldMusic
{
    /// <summary>
    /// 网易云请求
    /// </summary>
    public class CouldTools
    {
        /// <summary>
        /// 获取用户UID
        /// </summary>
        /// <returns></returns>
        public static async Task<string> GetTrueCouldUIDAsync(string data)
        {
            //UID查找
            JToken jTokenUid = await HttpsRequest.CouldRequestAsync(BasicUrl.GetClouldUserBand, new Dictionary<string, object>()
            {
                {"uid",data }
             });
            if (!((int)jTokenUid?["code"] == 200 && jTokenUid?["bindings"].Count() > 0))
            {
                //模糊查找
                JToken jTokenName = await HttpsRequest.CouldRequestAsync(BasicUrl.GetClouldUserUid, new Dictionary<string, object>()
                    {
                        {"nicknames",data }
                    });
                string getUid = jTokenName?["nicknames"]?[data]?.ToString();
                if (!string.IsNullOrEmpty(getUid))
                {
                    return getUid;
                }
                return "";
            }
            else
            {
                return data;
            }
        }

        /// <summary>
        /// 获取用户数据
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<JToken> GetUserDataAsync(string sign) 
        {
            //获取数据
            JToken jTokenData = await HttpsRequest.CouldRequestAsync(BasicUrl.GetClouldUserData, new Dictionary<string, object>()
            {
                { "uid",sign }
             });
            if ((string)jTokenData["code"] == "200")
            {
                return jTokenData;
            }
            return null;
        }

        /// <summary>
        /// 获取搜索列表
        /// </summary>
        /// <param name="sign"></param>
        /// <param name="type"></param>
        /// <returns></returns>
        public static async Task<JToken> GetSearchDataAsync(string sign,int type = 1)
        {
            //获取数据
            JToken jTokenData = await HttpsRequest.GetRequestAsync(BasicUrl.GetSongsList, new Dictionary<string, object>()
            {
                { "keywords",sign },
                { "type",type }
             });
            if ((int)jTokenData["code"] == 200)
            {
                return jTokenData;
            }
            return null;
        }

        /// <summary>
        /// 获取歌曲详情
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<JToken> GetSongDataAsync(string sign)
        {
            //获取数据
            JToken jTokenData = await HttpsRequest.GetRequestAsync(BasicUrl.GetSongData, new Dictionary<string, object>()
            {
                { "ids",sign },
             });
            if ((int)jTokenData["code"] == 200)
            {
                return jTokenData;
            }
            return null;
        }

        /// <summary>
        /// 解析歌曲下载
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Tuple<JToken, double>> GetSongDownAsync(string sign)
        {
            if (Regex.IsMatch(sign, @"^\d+$"))
            {
                JToken jTokenData = await GetSongDownDataAsync(sign);
                if (jTokenData != null)
                {
                    return Tuple.Create(jTokenData, Convert.ToDouble(sign));
                }
            }
            else
            {
                JToken jSearchData = await GetSearchDataAsync(sign);
                if (jSearchData != null)
                {
                    double songid = (double)jSearchData["result"]["songs"][0]["id"];
                    JToken jTokenData = await GetSongDownDataAsync(songid.ToString());
                    if (jTokenData != null)
                    {
                        return Tuple.Create(jTokenData, songid);
                    }
                }
            }
            return null;
        }

        private static async Task<JToken> GetSongDownDataAsync(string id)
        {
            JToken jTokenData = await HttpsRequest.CouldRequestAsync(BasicUrl.GetSongDownData, new Dictionary<string, object>()
            {
                { "id", id }
            });
            if ((int)jTokenData?["code"] == 200 && !string.IsNullOrEmpty(jTokenData?["data"]?["url"]?.ToString()))
            {
                return jTokenData;
            }
            return null;
        }

        /// <summary>
        /// 获取歌曲歌词
        /// </summary>
        /// <param name="sign"></param>
        /// <returns></returns>
        public static async Task<Tuple<JToken, double>> GetSonglyricAsync(string sign)
        {
            if (Regex.IsMatch(sign, @"^\d+$"))
            {
                JToken jTokenData = await GetLyricDataAsync(sign);
                if (jTokenData != null)
                {
                    return Tuple.Create(jTokenData, Convert.ToDouble(sign));
                }
            }
            else
            {
                JToken jSearchData = await GetSearchDataAsync(sign);
                if (jSearchData != null)
                {
                    double songid = (double)jSearchData["result"]["songs"][0]["id"];
                    JToken jTokenData = await GetLyricDataAsync(songid.ToString());
                    if (jTokenData != null)
                    {
                        return Tuple.Create(jTokenData, songid);
                    }
                }
            }
            return null;
        }

        private static async Task<JToken> GetLyricDataAsync(string id)
        {
            JToken jTokenData = await HttpsRequest.GetRequestAsync(BasicUrl.GetSongLyric, new Dictionary<string, object>()
            {
                { "id", id }
            });
            if ((int)jTokenData["code"] == 200 && !string.IsNullOrEmpty(jTokenData?["lrc"]?.ToString()))
            {
                return jTokenData;
            }
            return null;
        }
    }
}
