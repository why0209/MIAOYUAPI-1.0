using Newtonsoft.Json.Linq;
using ToolGood.Words;
using WebApplicationAPI.LivingData;

namespace WebApplicationAPI.DDBOT
{
    public class BOTJsonClass
    {
        public static async Task<JObject> ListJson(string json)
        {
            try
            {
                JObject GetVtbsData = JObject.Parse(json);
                if (GetVtbsData.Count == 0)
                {
                    throw new LivingDataException("暂无任何订阅");
                }
                var result = new JObject();
                foreach (var kv in GetVtbsData)
                {
                    if (kv.Key == "Bilibili")
                    {
                        if (kv.Value["Ids"] is JArray UidJArray)
                        {
                            List<string> uids = [];
                            foreach (JToken item in UidJArray)
                            {
                                uids.Add(item["Uid"].ToString());
                            }
                            JArray userDetailsData = await BiliTools.GetBiliUserListAsync(string.Join(',', uids)) as JArray;
                            JArray biliSiteData = kv.Value["Ids"] as JArray;
                            var bilibiliData = new JObject();
                            ProcessBilibiliData(biliSiteData, userDetailsData, bilibiliData);
                            result["Bilibili"] = bilibiliData;
                        }
                    }
                    else
                    {
                        if (kv.Value["Ids"] is JArray siteData)
                        {
                            var otherSiteData = new JObject();
                            ProcessData(siteData, otherSiteData);
                            result[kv.Key] = otherSiteData;
                        }
                    }
                }
                foreach (var platform in result)
                {
                    JObject platformData = (JObject)platform.Value;
                    var sortedKeys = platformData.Properties()
                        .OrderBy(p => p.Name == "#" ? "zzzzzz" : p.Name)
                        .ThenBy(p => p.Name)
                        .ToList();
                    JObject sortedPlatformData = [];
                    foreach (var key in sortedKeys)
                    {
                        sortedPlatformData[key.Name] = key.Value;
                    }
                    result[platform.Key] = sortedPlatformData;
                }
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        static void ProcessBilibiliData(JArray siteData, JArray userDetailsData, JObject bilibiliData)
        {
            var sortedSiteData = siteData.OrderBy(entry => entry["Name"].ToString()).ToList();
            foreach (var entry in sortedSiteData)
            {
                string uname = entry["Name"].ToString();
                string type = entry["WatchType"].ToString();
                long uid = (long)entry["Uid"];
                char firstChar = uname[0];
                string pic = "";
                long mid = uid;
                var userDetail = userDetailsData
                    .FirstOrDefault(u => (long)u["mid"] == mid);
                if (userDetail != null)
                {
                    pic = userDetail["face"].ToString();
                    uname = userDetail["name"].ToString();
                    firstChar = uname[0];
                }
                var groupKey = GetGroupKey(firstChar);
                AddToGroup(bilibiliData, groupKey, uname, uid, pic, type);
            }
        }

        static void ProcessData(JArray siteData, JObject otherSiteData)
        {
            var sortedSiteData = siteData.OrderBy(entry => entry["Name"].ToString()).ToList();
            foreach (var entry in sortedSiteData)
            {
                string uname = entry["Name"]?.ToString();
                string type = entry["WatchType"]?.ToString();
                var uidToken = entry["Uid"];
                string uidStr = uidToken?.ToString();
                object finalUid;
                if (!string.IsNullOrWhiteSpace(uidStr) && long.TryParse(uidStr, out long uidLong))
                {
                    finalUid = uidLong;
                }
                else
                {
                    finalUid = uidStr;
                }
                char firstChar = string.IsNullOrEmpty(uname) ? '\0' : uname[0];
                var groupKey = GetGroupKey(firstChar);
                AddToGroup(otherSiteData, groupKey, uname, finalUid, "", type);
            }
        }


        static string GetGroupKey(char firstChar)
        {
            if (WordsHelper.HasChinese(firstChar.ToString()))
            {
                string pinyin = WordsHelper.GetFirstPinyin(firstChar.ToString());
                return char.ToUpper(pinyin[0]).ToString();
            }
            else if (char.IsLetter(firstChar) && char.IsAscii(firstChar))
            {
                return char.ToUpper(firstChar).ToString();
            }
            else
            {
                return "#";
            }
        }

        static void AddToGroup(JObject siteDataObject, string groupKey, string uname, object uid, string pic, string type)
        {
            if (siteDataObject[groupKey] == null)
            {
                siteDataObject[groupKey] = new JObject();
            }
            var groupObject = (JObject)siteDataObject[groupKey];
            long? uidValue = null;
            if (uid is long v)
            {
                uidValue = v;
            }
            else if (uid is string v1)
            {
                if (long.TryParse(v1, out long parsedUid))
                {
                    uidValue = parsedUid;
                }
                else
                {
                    uidValue = null;
                }
            }
            groupObject[uname] = new JObject
            {
                ["Uid"] = JToken.FromObject(uidValue ?? (object)uid.ToString()),
                ["Pic"] = pic,
                ["WatchType"] = type
            };
            var sortedGroupObject = new JObject(groupObject.Properties()
                .OrderBy(prop =>
                {
                    if (long.TryParse(prop.Value["Uid"]?.ToString(), out long uidForSort))
                    {
                        return uidForSort;
                    }
                    else
                    {
                        return long.MaxValue;
                    }
                })
                .ThenBy(prop => prop.Name)
                .Select(prop => new JProperty(prop.Name, prop.Value)));
            siteDataObject[groupKey] = sortedGroupObject;
        }
    }
}
