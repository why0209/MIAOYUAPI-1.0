using BarrageGrab.Entity.Models.Douyin;
using BarrageGrab.Entity.Protobuf.Douyin;
using Flurl.Http;
using Google.Protobuf;
using Microsoft.AspNetCore.Rewrite;
using Newtonsoft.Json.Linq;
using RestSharp;
using System.Collections.Concurrent;
using System.IO.Compression;
using System.Net;
using System.Net.WebSockets;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using WebApplicationAPI.Douyin;
using WebApplicationAPI.MySQLData;

namespace WebApplicationAPI.DouyinLivingData
{
    /// <summary>
    /// 抖音监听
    /// </summary>
    public class DouyinLivingDataClass
    {
        /// <summary>
        /// 抖音直播间Url
        /// </summary>
        private static string LiveUrl_Douyin { get; } = "https://live.douyin.com";

        /// <summary>
        /// 直播间标识
        /// </summary>
        private string LiveId = string.Empty;

        /// <summary>
        /// 入库Key
        /// </summary>
        private string PKey = string.Empty;

        /// <summary>
        /// 用户名
        /// </summary>
        private string Nickname = string.Empty;

        /// <summary>
        /// ROOMID
        /// </summary>
        private ulong uRoomid = 0;

        /// <summary>
        /// Ids
        /// </summary>
        private ulong Ids = 0;

        /// <summary>
        /// 标识
        /// </summary>
        public CancellationTokenSource stopCancellationTokenSource;

        /// <summary>
        /// 标识
        /// </summary>
        public CancellationToken stopCancellationToken;

        /// <summary>
        /// websocket客户端
        /// </summary>
        private ClientWebSocket? clientWebSocket;

        /// <summary>
        /// 反向监听服务
        /// </summary>
        private LivingData.LivingServerOut livingServerOut;

        /// <summary>
        /// 直播信息
        /// </summary>
        private JToken UserData;

        /// <summary>
        /// User-Agent
        /// </summary>
        private string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36";

        #region Wss
        private string _wss = string.Empty;
        private string Wss
        {
            get
            {
                if (String.IsNullOrWhiteSpace(_wss))
                {
                    _wss = GetWss();
                }
                return _wss;
            }
            set
            {
                this._wss = value;
            }
        }
        #endregion

        #region GenerateMsToken
        static Random random = new Random();
        private string GenerateMsToken(int length = 107)
        {
            string baseStr = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789=_";
            StringBuilder str = new StringBuilder();
            int len = baseStr.Length;
            for (int i = 0; i < length; i++)
            {
                str.Append(baseStr[random.Next(0, len)]);
            }
            return str.ToString();
        }
        #endregion

        #region private string? GetWss()
        /// <summary>
        /// GetWss
        /// </summary>
        /// <returns></returns>
        private string GetWss()
        {
            string USER_UNIQUE_ID = DouyinDanmakuUtils.GetUserUniqueId();
            string Signature = DouyinDanmakuUtils.GetSignature(DouyinDanmakuUtils.GetResXmsStub(Ids.ToString(), USER_UNIQUE_ID));
            Dictionary<string, object> parameters = new()
            {
            { "app_name", "douyin_web" },
            { "version_code", "180800" },
            { "webcast_sdk_version", "1.0.14-beta.0" },
            { "update_version_code", "1.0.14-beta.0" },
            { "compress", "gzip" },
            { "device_platform", "web" },
            { "cookie_enabled", "true" },
            { "screen_width", "2048" },
            { "screen_height", "1152" },
            { "browser_language", "zh-CN" },
            { "browser_platform", "Win32" },
            { "browser_name", "Mozilla" },
            { "browser_version", "5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/119.0.0.0 Safari/537.36" },
            { "browser_online", "true" },
            { "tz_name", "Asia/Shanghai" },
            { "cursor", Deployment.Value("DouyinCursor") },
            { "internal_ext", Deployment.Value("DouyinInternalExt").Replace("{roomId}", Ids.ToString()) },
            { "host", "https://live.douyin.com" },
            { "aid", "6383" },
            { "live_id", "1" },
            { "did_rule", "3" },
            { "endpoint", "live_pc" },
            { "support_wrds", "1" },
            { "user_unique_id", USER_UNIQUE_ID },
            { "im_path", "/webcast/im/fetch/" },
            { "identity", "audience" },
            { "need_persist_msg_count", "15" },
            { "insert_task_id", "" },
            { "live_reason", "" },
            { "room_id", Ids },
            { "heartbeatDuration", "0" },
            { "signature", Signature }
            };
            var queryParams = string.Join("&", parameters.Select(kv => $"{kv.Key}={kv.Value}"));
            return $"wss://webcast5-ws-web-lf.douyin.com/webcast/im/push/v2/?{queryParams}";
        }

        #endregion

        //礼物计数缓存
        ConcurrentDictionary<string, Tuple<int, DateTime>> giftCountCache = new ConcurrentDictionary<string, Tuple<int, DateTime>>();

        private async void ParseData(BarrageGrab.Entity.Protobuf.Douyin.Response response)
        {
            try
            {
                if (response.MessagesList != null && response.MessagesList.Count > 0)
                {
                    await Task.Run(() =>
                    {
                        foreach (var message in response.MessagesList)
                        {
                            switch (message.Method)
                            {
                                #region WebcastMemberMessage 进入
                                case "WebcastMemberMessage":
                                    {
                                        MemberMessage memberMsg = MemberMessage.Parser.ParseFrom(message.Payload);
                                        MySQLTools.Live_Table.Insertable(new Douyin_Living_data()
                                        {
                                            Uid = memberMsg.User.Id,
                                            Uname = memberMsg.User.NickName,
                                            //SecUid = memberMsg.User.SecUid,
                                            Time = (ulong)GetTimeStamp(),
                                            Type = 5
                                        }).AS(PKey).ExecuteCommand();
                                        break;
                                    }
                                #endregion

                                #region WebcastSocialMessage 关注 & 分享
                                case "WebcastSocialMessage":
                                    {
                                        SocialMessage socialMessage = SocialMessage.Parser.ParseFrom(message.Payload);

                                        #region 分享
                                        if (socialMessage.Action == 3)
                                        {
                                            //分享总数
                                            MySQLTools.Table.Updateable<Douyin_Living_list>().
                                            SetColumns(t => t.Share == t.Share + 1).
                                            Where(t => t.Ckey == PKey).
                                            ExecuteCommand();
                                        }
                                        #endregion

                                        #region 关注
                                        else
                                        {
                                            //关注总数
                                            MySQLTools.Table.Updateable<Douyin_Living_list>().
                                            SetColumns(t => t.Follow == t.Follow + 1).
                                            Where(t => t.Ckey == PKey).
                                            ExecuteCommand();
                                        }
                                        #endregion

                                        break;
                                    }
                                #endregion

                                #region WebcastChatMessage 弹幕
                                case "WebcastChatMessage":
                                    {
                                        ChatMessage chatMessage = ChatMessage.Parser.ParseFrom(message.Payload);
                                        MySQLTools.Live_Table.Insertable(new Douyin_Living_data()
                                        {
                                            Uid = chatMessage.User.Id,
                                            Uname = chatMessage.User.NickName,
                                            //SecUid = chatMessage.User.SecUid,
                                            Text = chatMessage.Content,
                                            Time = (ulong)GetTimeStamp(),
                                            Type = 1
                                        }).AS(PKey).ExecuteCommand();
                                        break;
                                    }
                                #endregion

                                #region WebcastLikeMessage 点赞
                                case "WebcastLikeMessage":
                                    {
                                        LikeMessage likeMessage = LikeMessage.Parser.ParseFrom(message.Payload);
                                        //点赞总数
                                        MySQLTools.Table.Updateable<Douyin_Living_list>().
                                        SetColumns(t => t.Click, (uint)likeMessage.Total).
                                        Where(t => t.Ckey == PKey).
                                        ExecuteCommand();
                                        //点赞人信息
                                        MySQLTools.Live_Table.Insertable(new Douyin_Living_data()
                                        {
                                            Uid = likeMessage.User.Id,
                                            Uname = likeMessage.User.NickName,
                                            //SecUid = likeMessage.User.SecUid,
                                            Time = (ulong)GetTimeStamp(),
                                            Type = 6
                                        }).AS(PKey).ExecuteCommand();
                                        break;
                                    }
                                #endregion

                                #region WebcastGiftMessage 礼物
                                case "WebcastGiftMessage":
                                    {
                                        GiftMessage giftMessage = GiftMessage.Parser.ParseFrom(message.Payload);

                                        #region 计算礼物数
                                        string key = giftMessage.Common.RoomId.ToString() + "-" + giftMessage.GiftId.ToString() + "-" + giftMessage.GroupId.ToString();

                                        int currCount = (int)giftMessage.RepeatCount;
                                        int lastCount = 0;
                                        if (giftMessage.Gift.Combo)
                                        {
                                            if (giftMessage.RepeatEnd == 1)
                                            {
                                                if (giftMessage.GroupId > 0 && giftCountCache.ContainsKey(key))
                                                {
                                                    giftCountCache.TryRemove(key, out _);
                                                }
                                                return;
                                            }
                                            var backward = currCount <= lastCount;
                                            if (currCount <= 0) currCount = 1;

                                            if (giftCountCache.ContainsKey(key))
                                            {
                                                lastCount = giftCountCache[key].Item1;
                                                backward = currCount <= lastCount;
                                                if (!backward)
                                                {
                                                    lock (giftCountCache)
                                                    {
                                                        giftCountCache[key] = Tuple.Create(currCount, DateTime.Now);
                                                    }
                                                }
                                            }
                                            else
                                            {
                                                if (giftMessage.GroupId > 0 && !backward)
                                                {
                                                    giftCountCache.TryAdd(key, Tuple.Create(currCount, DateTime.Now));
                                                }
                                            }
                                            //比上次小，则说明先后顺序出了问题，直接丢掉，应为比它大的消息已经处理过了
                                            if (backward) return;
                                        }

                                        var count = currCount - lastCount;
                                        #endregion

                                        //礼物
                                        MySQLTools.Live_Table.Insertable(new Douyin_Living_data()
                                        {
                                            Uid = giftMessage.User.Id,
                                            Uname = giftMessage.User.NickName,
                                            //SecUid = giftMessage.User.SecUid,
                                            Gift_Name = giftMessage.Gift.Name,
                                            Gift_Num = count,
                                            Gift_Price = (int)giftMessage.Gift.DiamondCount,
                                            Gift_Type = "gold",
                                            Time = (ulong)GetTimeStamp(),
                                            Type = 2
                                        }).AS(PKey).ExecuteCommand();
                                        break;
                                    }
                                #endregion

                                #region WebcastRoomUserSeqMessage 统计
                                case "WebcastRoomUserSeqMessage":
                                    {
                                        RoomUserSeqMessage roomUserSeqMessage = RoomUserSeqMessage.Parser.ParseFrom(message.Payload);
                                        MySQLTools.Table.Updateable<Douyin_Living_list>().
                                        SetColumns(t => t.Watched, (uint)roomUserSeqMessage.TotalUser).
                                        Where(t => t.Ckey == PKey).
                                        ExecuteCommand();
                                        break;
                                    }
                                #endregion

                                #region WebcastControlMessage 直播间状态变更
                                case "WebcastControlMessage":
                                    {
                                        ControlMessage controlMessage = ControlMessage.Parser.ParseFrom(message.Payload);
                                        if (controlMessage.Status == 3)
                                        {
                                            //修改结束时间
                                            MySQLTools.Table.Updateable<Douyin_Living_list>().
                                                SetColumns(t => t.End_time, (ulong)GetTimeStamp()).
                                                Where(t => t.Roomid == uRoomid && t.End_time == 0).
                                                ExecuteCommand();
                                            LivingDataMain.StopTask(uRoomid, $"DOUYIN {Nickname} 的直播结束了！已停止录制");
                                        }

                                        break;
                                    }
                                #endregion

                                #region WebcastFansclubMessage 粉丝团
                                case "WebcastFansclubMessage":
                                    {
                                        FansclubMessage fansclubMessage = FansclubMessage.Parser.ParseFrom(message.Payload);
                                        Match match = Regex.Match(fansclubMessage.Content, @"成为粉丝团第(\d+)名成员");
                                        if (match.Success)
                                        {
                                            MySQLTools.Table.Updateable<Douyin_Living_list>().
                                            SetColumns(t => t.FansClub, Convert.ToUInt64(match.Groups[1].Value)).
                                            Where(t => t.Ckey == PKey).
                                            ExecuteCommand();
                                        }
                                        break;
                                    }
                                    #endregion
                            }
                        }
                    });
                }
            }
            catch (Exception pX)
            {
                LogHelper.Info(pX.ToString());
            }
        }

        #region private string? GetTwid()
        private string? GetTtwid()
        {
            try
            {
                int defailedCount = 0;
                string? temp_ttwid = string.Empty;

                while (true)
                {
                    try
                    {
                        using (RestClient client = new(LiveId))
                        {
                            RestRequest request = new($"/{LiveId}", Method.Get);
                            request.AddHeader("User-Agent", UserAgent);
                            request.AddCookie("__ac_nonce", "0" + GenerateMsToken(20), "/", "live.douyin.com"); //__ac_nonce 可以是任意值
                            RestResponse response = client.Execute(request);
                            if (response.StatusCode == HttpStatusCode.OK)
                            {
                                if (response.Cookies != null && response.Cookies.Count > 0)
                                {
                                    temp_ttwid = response.Cookies.Where(cookie => "ttwid".Equals(cookie.Name)).FirstOrDefault()?.Value;
                                }
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(temp_ttwid))
                        {
                            break;
                        }
                        else
                        {
                            throw new Exception("空值，再来一次");
                        }
                    }
                    catch (Exception)
                    {
                        defailedCount++;
                        temp_ttwid = null;
                    }
                    //实在带不动了，算了
                    if (defailedCount > 5)
                    {
                        break;
                    }
                }
                return temp_ttwid;
            }
            catch (Exception)
            {
                return null;
            }
        }
        #endregion


        #region Ttwid
        private string? _ttwid = string.Empty;
        private string? Ttwid
        {
            get
            {
                if (String.IsNullOrWhiteSpace(_ttwid))
                {
                    _ttwid = GetTtwid();
                }

                return _ttwid;
            }
            set
            {
                this._ttwid = value;
            }
        }
        #endregion

        private async void ConnectWss()
        {
            clientWebSocket = new ClientWebSocket();
            //string cookieHeader = string.Join("; ", DouyinRequestClass.CookieJar.Select(param => $"{param.Name}={param.Value}"));
            //string cookieHeader = string.Join("; ", Config.DouyinParams.Select(param => $"{param.Name}={param.Value}"));
            //clientWebSocket.Options.SetRequestHeader("cookie", cookieHeader);
            clientWebSocket.Options.SetRequestHeader("cookie", $"ttwid={Ttwid}");
            clientWebSocket.Options.SetRequestHeader("user-Agent", UserAgent);
            clientWebSocket.Options.SetRequestHeader("origin", "https://live.douyin.com");
            stopCancellationToken = stopCancellationTokenSource.Token;
            try
            {
                await clientWebSocket.ConnectAsync(new Uri(Wss), stopCancellationToken);
                Heart();
                byte[] buffer = new byte[1024 * 10000];
                WebSocketReceiveResult result = await clientWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stopCancellationToken);
                Response response = null;
                while (!stopCancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        var package = PushFrame.Parser.ParseFrom(new MemoryStream(buffer, 0, result.Count));
                        response = Response.Parser.ParseFrom(Decompress(package.Payload.ToByteArray()));
                        if (response.NeedAck)
                        {
                            PushFrame ack = new PushFrame
                            {
                                LogId = package.LogId,
                                PayloadType = "ack",
                                Payload = ByteString.CopyFromUtf8(response.InternalExt)
                            };
                            await clientWebSocket.SendAsync(new ArraySegment<byte>(ack.ToByteArray()), WebSocketMessageType.Binary, true, stopCancellationToken);
                        }
                        result = await clientWebSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stopCancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        // 主动结束才推送
                        livingServerOut.SendMessages(new JObject
                        {
                            { "type", 1 },
                            { "state", 2 },
                            { "data", UserData }
                        });
                        break;
                    }
                    catch (WebSocketException)
                    {
                        // 结束线程
                        LivingDataMain.StopTask(uRoomid, $"{Nickname} 的监听由于意外断开！");
                        break;
                    }
                    catch (Exception ex)
                    {
                        LogHelper.Info($"{ex.Message}");
                    }
                    ParseData(response);
                }
            }
            catch (WebSocketException)
            {
                LivingDataMain.StopTask(uRoomid, $"{Nickname} 的监听由于连接错误而断开！");
            }
            // 从停用列表中移除
            LivingDataMain.Stop_Living_refesh.Remove(uRoomid);
            LogHelper.Info($"DOUYIN {Nickname} 已结束");
        }

        /// <summary>
        /// 生成时间戳
        /// </summary>
        /// <returns></returns>
        private static long GetTimeStamp()
        {
            DateTime timestampDateTime = DateTime.UtcNow;
            return (long)(timestampDateTime - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        /// <summary>
        /// 心跳包
        /// </summary>
        private async void Heart()
        {
            while (!stopCancellationToken.IsCancellationRequested)
            {
                clientWebSocket?.SendAsync(new ArraySegment<byte>([0x3a, 0x02, 0x68, 0x62]), WebSocketMessageType.Binary, true, stopCancellationToken);
                await Task.Delay(10000);
            }
        }

        #region private byte[] Decompress(byte[] zippedData)
        private byte[] Decompress(byte[] zippedData)
        {
            MemoryStream ms = new(zippedData);
            GZipStream compressedzipStream = new(ms, CompressionMode.Decompress);
            MemoryStream outBuffer = new();
            byte[] block = new byte[1024];
            while (true)
            {
                int bytesRead = compressedzipStream.Read(block, 0, block.Length);
                if (bytesRead <= 0)
                    break;
                else
                    outBuffer.Write(block, 0, bytesRead);
            }
            compressedzipStream.Close();
            return outBuffer.ToArray();
        }
        #endregion

        #region private DouyinUser? GetUser(User data)
        private DouyinUser? GetUser(User data)
        {
            if (data == null)
            {
                return null;
            }

            DouyinUser user = new DouyinUser()
            {
                DisplayId = data.DisplayId,
                ShortId = (long)data.ShortId,
                Gender = (int)data.Gender,
                Id = (long)data.Id,
                Level = (int)data.Level,
                PayLevel = (int)(data.PayGrade?.Level ?? -1),
                NickName = data.NickName ?? "用户" + data.DisplayId,
                Avatar = data.AvatarThumb?.UrlListList?.FirstOrDefault() ?? "",
                SecUid = data.SecUid,
                FollowerCount = (long)(data.FollowInfo?.FollowerCount ?? 0),
                FollowingCount = (long)(data.FollowInfo?.FollowingCount ?? 0),
                FollowStatus = (long)(data.FollowInfo?.FollowStatus ?? 0)
            };

            if (data.FansClub != null && data.FansClub.Data != null)
            {
                user.FansClub = new DouyinFansClub()
                {
                    ClubName = data.FansClub.Data.ClubName,
                    Level = data.FansClub.Data.Level
                };
            }

            return user;
        }
        #endregion


        /// <summary>
        /// 启动
        /// </summary>
        /// <param name="liveId"></param>
        /// <param name="pKey"></param>
        /// <param name="roomid"></param>
        /// <param name="nickname"></param>
        /// <param name="cancellationTokenSource"></param>
        /// <param name="livingOut"></param>
        /// <param name="userData"></param>
        /// <param name="ids"></param>
        public void Start(string liveId, string pKey, ulong roomid, string nickname, CancellationTokenSource cancellationTokenSource, LivingData.LivingServerOut livingOut, JToken userData,ulong ids)
        {
            LiveId = liveId;
            PKey = pKey;
            stopCancellationTokenSource = cancellationTokenSource;
            Nickname = nickname;
            uRoomid = roomid;
            livingServerOut = livingOut;
            UserData = userData;
            Ids = ids;
            ConnectWss();
        }
    }
}
