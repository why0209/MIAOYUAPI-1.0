using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SqlSugar;
using System;
using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;
using WebApplicationAPI.LivingData.LivingV2;
using WebApplicationAPI.MySQLData;
using static WebApplicationAPI.LivingData.LivingSubCmd;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 监听主线程
    /// </summary>
    public class LivingMSGClient
    {
        /// <summary>
        /// WebSocket
        /// </summary>
        public ClientWebSocket client;

        /// <summary>
        /// 房间号
        /// </summary>
        public int RoomId;

        /// <summary>
        /// Live UID
        /// </summary>
        public ulong Uid;

        /// <summary>
        /// 用户ID
        /// </summary>
        public ulong UserID;

        /// <summary>
        /// Live Token
        /// </summary>
        public string Token;

        /// <summary>
        /// CKey 标识
        /// </summary>
        public string CKey;

        /// <summary>
        /// 包装类
        /// </summary>
        public Living_list bili_living_list;

        /// <summary>
        /// 标识
        /// </summary>
        public CancellationTokenSource stopCancellationTokenSource;

        /// <summary>
        /// 标识
        /// </summary>
        public CancellationToken stopCancellationToken;

        /// <summary>
        /// WSS地址
        /// </summary>

        public Uri chatServer;

        /// <summary>
        /// VTB名称
        /// </summary>

        public string Vtbuname;

        /// <summary>
        /// 协程
        /// </summary>

        private readonly Channel<JsonElement> _messageChannel;

        /// <summary>
        /// 监听
        /// </summary>
        public LivingMSGClient(
            CancellationTokenSource stopCancellationTokenSource,
            int roomid,
            ulong uid,
            ulong userid,
            string host,
            string token,
            string ckey,
            string vtb_uname,
            Living_list la)
        {

            chatServer = new Uri(host);
            RoomId = roomid;
            Uid = uid;
            Token = token;
            UserID = userid;
            CKey = ckey;
            Vtbuname = vtb_uname;
            stopCancellationToken = stopCancellationTokenSource.Token;
            bili_living_list = la;

            client = new ClientWebSocket();

            _messageChannel = Channel.CreateUnbounded<JsonElement>();
            //启用消费者
            StartMessageConsumer();

            client.Options.SetRequestHeader("Accept-Encoding", "gzip, deflate, br, zstd");
            client.Options.SetRequestHeader("Accept-Language", "zh-CN,zh;q=0.9,en;q=0.8");
            client.Options.SetRequestHeader("Cache-Control", "no-cache");
            client.Options.SetRequestHeader("Host", $"{chatServer.Host}:{chatServer.Port}");
            client.Options.SetRequestHeader("Origin", "https://live.bilibili.com");
            client.Options.SetRequestHeader("Pragma", "no-cache");
            client.Options.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36");
        }

        /// <summary>
        /// 连接弹幕WebSocket服务器并认证、心跳
        /// </summary>
        public void Connection()
        {
            client.ConnectAsync(chatServer, stopCancellationToken).GetAwaiter().GetResult();
            Auth();
            Receive();
            Heart();
        }

        /// <summary>
        /// 将接收的数据解析并写入到通道
        /// </summary>
        /// <param name="receiveByte">接收的字节数据</param>
        public async Task ParseReceiveDataAsync(byte[] receiveByte)
        {
            try
            {
                await Task.Run(() =>
                {
                    foreach (JsonElement receiveElement in LivingMessageManager.UnPack(receiveByte))
                    {
                        _messageChannel.Writer.TryWrite(receiveElement);
                    }
                });
            }
            catch (Exception ex)
            {
                LogHelper.Info($"解析接收数据时发生异常：{ex} | Ckey - {CKey}");
            }
        }


        /// <summary>
        /// 处理消息
        /// </summary>
        /// <param name="receiveElement"></param>
        /// <returns></returns>
        private void ProcessMessageAsync(JsonElement receiveElement)
        {
            try
            {
                var jObject = JObject.Parse(receiveElement.ToString());
                switch (jObject["cmd"]?.ToString())
                {
                    //弹幕
                    case "DANMU_MSG":
                    case "DANMU_MSG:4:0:2:2:2:0":
                        bool hasDanmuV2 = DanmuV2Parser.TryParseFromBase64(
                            jObject["dm_v2"]?.Value<string>(),
                            out DanmuV2Parser.DanmuV2Result danmuV2);
                        JObject? danmuInfoExtension = GetDanmuInfoExtension(jObject);
                        JToken? legacyDanmuUser = GetArrayItem(jObject["info"], 2);
                        var resolvedDanmuUser = ResolveUser(
                            danmuInfoExtension?["user"],
                            GetArrayItem(legacyDanmuUser, 0),
                            GetArrayItem(legacyDanmuUser, 1));
                        ulong danmuUid = hasDanmuV2 && danmuV2.Uid > 0
                            ? (ulong)danmuV2.Uid
                            : resolvedDanmuUser.Uid;
                        string danmuUname = hasDanmuV2 && !string.IsNullOrWhiteSpace(danmuV2.Uname)
                            ? danmuV2.Uname
                            : resolvedDanmuUser.Uname;
                        string messageText = hasDanmuV2 && !string.IsNullOrEmpty(danmuV2.Content)
                            ? danmuV2.Content
                            : GetArrayItem(jObject["info"], 1)?.ToString() ?? string.Empty;

                        if (danmuUid > 0 &&
                            TryGetDanmuReplyTarget(
                                jObject,
                                hasDanmuV2 ? danmuV2 : null,
                                out long replyMid,
                                out string? replyUname))
                        {
                            messageText = $"@{replyUname}({replyMid}) {messageText}";
                        }

                        JObject? danmuTime = GetArrayItem(jObject["info"], 9) as JObject;
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = danmuUid,
                            Uname = danmuUname,
                            Text = messageText,
                            Time = GetTokenUInt64(danmuTime?["ts"]),
                            Type = 1
                        }, CKey);
                        break;

                    //入场
                    case "INTERACT_WORD":
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = (ulong)jObject["data"]["uid"],
                            Uname = (string)jObject["data"]["uname"],
                            Time = (ulong)jObject["data"]["timestamp"],
                            Type = 5
                        }, CKey);
                        break;

                    //入场V2 & 关注
                    case "INTERACT_WORD_V2":
                        try
                        {
                            if (jObject["data"] is not JObject interactData ||
                                string.IsNullOrWhiteSpace(interactData["pb"]?.ToString()))
                            {
                                break;
                            }

                            JToken interactV2 = JToken.Parse(FastMsgParser.DecodeBase64Lite(interactData["pb"]!.ToString()));
                            int messageType = (int)GetTokenInt64(interactV2["msg_type"]);
                            if (messageType == 3)
                            {
                                bili_living_list.Share++;
                                BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                                break;
                            }

                            int? recordType = messageType switch
                            {
                                1 => 5,
                                2 or 4 or 5 => 7,
                                _ => null
                            };
                            if (!recordType.HasValue)
                            {
                                break;
                            }

                            BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                            {
                                Uid = GetTokenUInt64(interactV2["uid"]),
                                Uname = interactV2["uname"]?.ToString() ?? string.Empty,
                                Time = GetTokenUInt64(interactV2["timestamp"]),
                                Type = recordType.Value
                            }, CKey);
                        }
                        catch (Exception pX)
                        {
                            LogHelper.Info($"INTERACT_WORD_V2 ERROR - {pX}");
                        }
                        break;

                    //礼物
                    case "SEND_GIFT":
                        //礼物
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = (ulong)jObject["data"]["uid"],
                            Uname = (string)jObject["data"]["uname"],
                            Gift_Name = (string)jObject["data"]["giftName"],
                            Gift_Num = (int)jObject["data"]["num"],
                            Gift_Price = (int)jObject["data"]["discount_price"],
                            Gift_Type = (string)jObject["data"]["coin_type"],
                            Time = (ulong)jObject["data"]["timestamp"],
                            Type = 2
                        }, CKey);
                        //盲盒
                        if (!string.IsNullOrEmpty(jObject["data"]["blind_gift"]?.ToString()))
                        {
                            BiliListMessageProcessor<Living_blind_box>.EnqueueMessage(new Living_blind_box()
                            {
                                Vtb_Uid = (ulong)jObject["data"]["receive_user_info"]["uid"],
                                Vtb_Uname = (string)jObject["data"]["receive_user_info"]["uname"],
                                Vtb_Roomid = RoomId,
                                BlindBox_Name = (string)jObject["data"]["blind_gift"]["original_gift_name"],
                                BlindBox_Price = (int)jObject["data"]["blind_gift"]["original_gift_price"],
                                BlindBox_Gift_Name = (string)jObject["data"]["giftName"],
                                BlindBox_Gift_Price = (int)jObject["data"]["price"],
                                BlindBox_Gift_Count = (int)jObject["data"]["num"],
                                User_Uid = (ulong)jObject["data"]["uid"],
                                User_Uname = (string)jObject["data"]["uname"],
                                Time = (ulong)jObject["data"]["timestamp"],
                                Ckey = CKey
                            });
                        }
                        break;

                    case "SEND_GIFT_V2":
                        try
                        {
                            if (jObject["data"] is not JObject giftV2Data ||
                                string.IsNullOrWhiteSpace(giftV2Data["pb"]?.ToString()))
                            {
                                break;
                            }

                            List<SendGiftParser.SendGiftResult> gifts =
                                SendGiftParser.ParseFromBase64(giftV2Data["pb"]!.ToString());
                            foreach (SendGiftParser.SendGiftResult gift in gifts)
                            {
                                int giftNum = ClampInt32(gift.Num);
                                BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                                {
                                    Uid = gift.Uid,
                                    Uname = gift.Uname,
                                    Gift_Name = gift.GiftName,
                                    Gift_Num = giftNum,
                                    Gift_Price = ClampInt32(gift.DiscountPrice),
                                    Gift_Type = gift.CoinType,
                                    Time = gift.Timestamp > 0 ? (ulong)gift.Timestamp : 0,
                                    Type = 2
                                }, CKey);

                                if (gift.HasBlindGift)
                                {
                                    BiliListMessageProcessor<Living_blind_box>.EnqueueMessage(new Living_blind_box()
                                    {
                                        Vtb_Uid = gift.ReceiveUser_Uid,
                                        Vtb_Uname = gift.ReceiveUser_Uname,
                                        Vtb_Roomid = RoomId,
                                        BlindBox_Name = gift.BlindGift_OriginalGiftName,
                                        BlindBox_Price = ClampInt32(gift.BlindGift_OriginalGiftPrice),
                                        BlindBox_Gift_Name = gift.GiftName,
                                        BlindBox_Gift_Price = ClampInt32(gift.Price),
                                        BlindBox_Gift_Count = giftNum,
                                        User_Uid = gift.Uid,
                                        User_Uname = gift.Uname,
                                        Time = gift.Timestamp > 0 ? (ulong)gift.Timestamp : 0,
                                        Ckey = CKey
                                    });
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            LogHelper.Info($"SEND_GIFT_V2 ERROR - {ex}");
                        }
                        break;

                    //SC
                    case "SUPER_CHAT_MESSAGE":
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = (ulong)jObject["data"]["uid"],
                            Uname = (string)jObject["data"]["user_info"]["uname"],
                            Gift_Num = 1,
                            Gift_Price = (int)jObject["data"]["price"] * 1000,
                            Gift_Type = "gold",
                            Text = (string)jObject["data"]["message"],
                            Time = (ulong)jObject["data"]["ts"],
                            Type = 4
                        }, CKey);
                        break;

                    //上船
                    case "USER_TOAST_MSG_V2":
                        if (jObject["data"] is not JObject guardData ||
                            guardData["guard_info"] is not JObject guardInfo ||
                            guardData["pay_info"] is not JObject payInfo)
                        {
                            break;
                        }

                        var guardSender = ResolveUser(
                            guardData["sender_uinfo"],
                            guardData["uid"],
                            guardData["uname"]);
                        int guardNum = ClampInt32(GetTokenInt64(payInfo["num"]));
                        if (guardNum <= 0)
                        {
                            break;
                        }

                        int guardPrice = ClampInt32(GetTokenInt64(payInfo["price"]) / guardNum);
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = guardSender.Uid,
                            Uname = guardSender.Uname,
                            Gift_Name = guardInfo["role_name"]?.ToString() ?? string.Empty,
                            Gift_Num = guardNum,
                            Gift_Price = guardPrice,
                            Gift_Type = "gold",
                            Time = GetTokenUInt64(guardInfo["start_time"]),
                            Type = 3,
                        }, CKey);

                        bili_living_list.Cap_Count = ClampInt32(GetTokenInt64(guardInfo["room_guard_count"]));
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //红包 20％
                    case "POPULARITY_RED_POCKET_NEW":
                        BiliListMessage<Living_data>.EnqueueMessage(new Living_data()
                        {
                            Uid = (ulong)jObject["data"]["uid"],
                            Uname = (string)jObject["data"]["uname"],
                            Gift_Name = (string)jObject["data"]["gift_name"],
                            Gift_Num = (int)jObject["data"]["num"],
                            Gift_Price = (int)jObject["data"]["price"] * 20,
                            Gift_Type = "gold",
                            Time = (ulong)jObject["data"]["current_time"],
                            Type = 2,
                        }, CKey);
                        BiliListMessageProcessor<Living_red_envelope>.EnqueueMessage(new Living_red_envelope()
                        {
                            Vtb_Uid = Uid,
                            Vtb_Roomid = RoomId,
                            User_Uid = (ulong)jObject["data"]["uid"],
                            User_Uname = (string)jObject["data"]["uname"],
                            Red_Price = (int)jObject["data"]["price"] * 20,
                            Time = (ulong)jObject["data"]["current_time"],
                            Ckey = CKey
                        });
                        break;

                    //看过
                    case "WATCHED_CHANGE":
                        bili_living_list.Watched = (uint)jObject["data"]["num"];
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //粉丝团&粉丝
                    case "ROOM_REAL_TIME_MESSAGE_UPDATE":
                        bili_living_list.Fans = (uint)jObject["data"]["fans"];
                        bili_living_list.FansClub = (uint)jObject["data"]["fans_club"];
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //分享直播间
                    case "DM_INTERACTION":
                        if ((int)jObject["data"]["type"] == 105 && (int)jObject["data"]["status"] == 5)
                        {
                            bili_living_list.Share++;
                            BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        }
                        break;

                    //高能榜人数
                    case "ONLINE_RANK_COUNT":
                        //高能
                        uint Rank = (uint)jObject["data"]["count"];
                        if (Rank > bili_living_list.Rank)
                        {
                            bili_living_list.Rank = Rank;
                            BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        }
                        // 尝试获取在线人数的值
                        if (jObject["data"]?["online_count"] is JToken onlineCountToken && uint.TryParse(onlineCountToken.ToString(), out uint Online))
                        {
                            // 在线
                            if (Online > bili_living_list.Online)
                            {
                                bili_living_list.Online = Online;
                                BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                            }
                        }
                        break;

                    //PK开始（次数）
                    case "PK_BATTLE_START_NEW":
                        bili_living_list.PK++;
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //船员进场（次数）
                    case "ENTRY_EFFECT":
                        bili_living_list.CrewBack++;
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //点赞数量
                    case "LIKE_INFO_V3_UPDATE":
                        bili_living_list.Click = (uint)jObject["data"]["click_count"];
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //更改直播间标题
                    case "ROOM_CHANGE":
                        bili_living_list.Title = (string)jObject["data"]["title"];
                        bili_living_list.Area_v2_Name = (string)jObject["data"]["area_name"];
                        bili_living_list.Area_v2_Parent_Name = (string)jObject["data"]["parent_area_name"];
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //点赞人数
                    case "LIKE_INFO_V3_CLICK":
                        bili_living_list.User_Click++;
                        BiliListMessageProcessorUpdate.EnqueueMessage(bili_living_list);
                        break;

                    //事件
                    //观众被禁言 1
                    case "ROOM_BLOCK_MSG":
                        BiliListMessageProcessor<Living_room_event>.EnqueueMessage(new Living_room_event()
                        {
                            Vtb_Uid = Uid,
                            Vtb_Roomid = RoomId,
                            User_Uid = (ulong)jObject["data"]["uid"],
                            User_Name = (string)jObject["data"]["uname"],
                            Time = (ulong)GetTimeStamp(),
                            Type = 1,
                            Ckey = CKey,
                        });
                        break;

                    //直播间警告 2
                    case "WARNING":
                        BiliListMessageProcessor<Living_room_event>.EnqueueMessage(new Living_room_event()
                        {
                            Vtb_Uid = Uid,
                            Vtb_Roomid = RoomId,
                            Text = (string)jObject["msg"],
                            Time = (ulong)GetTimeStamp(),
                            Type = 2,
                            Ckey = CKey,
                        });
                        break;

                    //切断直播间 3
                    case "CUT_OFF":
                        BiliListMessageProcessor<Living_room_event>.EnqueueMessage(new Living_room_event()
                        {
                            Vtb_Uid = Uid,
                            Vtb_Roomid = RoomId,
                            Text = (string)jObject["msg"],
                            Time = (ulong)GetTimeStamp(),
                            Type = 3,
                            Ckey = CKey,
                        });
                        break;

                    //下播事件
                    case "PREPARING":
                        LivingDataMain.StopTask(Uid, $"BILI LISTEN {Vtbuname}({Uid}) 的直播结束了！已停止录制", true);
                        break;
                }
            }
            catch (ArgumentNullException Ex) when (Ex.ParamName == "value")
            {
                LogHelper.Info($"BILI 解析JToken出现问题！{receiveElement}");
            }
            catch (Exception pE)
            {
                LogHelper.Info($"BILI 未知错误！" + pE);
            }
        }

        private static (ulong Uid, string Uname) ResolveUser(
            JToken? uinfo,
            JToken? legacyUid,
            JToken? legacyUname)
        {
            JObject? uinfoObject = uinfo as JObject;
            ulong uid = GetTokenUInt64(uinfoObject?["uid"]);
            if (uid == 0)
            {
                uid = GetTokenUInt64(legacyUid);
            }

            JObject? userBase = uinfoObject?["base"] as JObject;
            string? uname = userBase?["name"]?.Value<string>();
            if (string.IsNullOrWhiteSpace(uname))
            {
                uname = legacyUname?.ToString();
            }

            return (uid, uname ?? string.Empty);
        }

        private static long GetTokenInt64(JToken? token)
        {
            return token != null && long.TryParse(token.ToString(), out long value)
                ? value
                : 0;
        }

        private static ulong GetTokenUInt64(JToken? token)
        {
            return token != null && ulong.TryParse(token.ToString(), out ulong value)
                ? value
                : 0;
        }

        private static int ClampInt32(long value)
        {
            return value > int.MaxValue
                ? int.MaxValue
                : value < int.MinValue ? int.MinValue : (int)value;
        }

        private static JToken? GetArrayItem(JToken? token, int index)
        {
            return token is JArray array && index >= 0 && index < array.Count
                ? array[index]
                : null;
        }

        private static JObject? GetDanmuInfoExtension(JObject danmu)
        {
            JToken? infoHeader = GetArrayItem(danmu["info"], 0);
            return GetArrayItem(infoHeader, 15) as JObject;
        }

        private static bool TryGetDanmuReplyTarget(
            JObject danmu,
            DanmuV2Parser.DanmuV2Result? danmuV2,
            out long replyMid,
            out string? replyUname)
        {
            replyMid = 0;
            replyUname = null;

            JObject? infoExtension = GetDanmuInfoExtension(danmu);
            JObject? extra = TryParseJsonObject(infoExtension?["extra"]) ?? infoExtension;
            long legacyReplyMid = GetTokenInt64(extra?["reply_mid"]);
            string? legacyReplyUname = extra?["reply_uname"]?.Value<string>();

            replyMid = danmuV2.HasValue && danmuV2.Value.ReplyMid > 0
                ? danmuV2.Value.ReplyMid
                : legacyReplyMid;
            replyUname = danmuV2.HasValue && !string.IsNullOrWhiteSpace(danmuV2.Value.ReplyUname)
                ? danmuV2.Value.ReplyUname
                : legacyReplyUname;

            return replyMid > 0 && !string.IsNullOrWhiteSpace(replyUname);
        }

        private static JObject? TryParseJsonObject(JToken? token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return null;
            }
            if (token.Type == JTokenType.Object)
            {
                return (JObject)token;
            }
            if (token.Type != JTokenType.String)
            {
                return null;
            }

            string? json = token.Value<string>();
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                return JObject.Parse(json);
            }
            catch (Newtonsoft.Json.JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// 启动消费者，从 Channel 中读取消息并处理
        /// </summary>
        private void StartMessageConsumer()
        {
            Task.Run(async () =>
            {
                await foreach (JsonElement message in _messageChannel.Reader.ReadAllAsync())
                {
                    ProcessMessageAsync(message);
                }
            });
        }

        /// <summary>
        /// 认证包
        /// </summary>
        private void Auth()
        {
            var a = new
            {
                uid = UserID,
                roomid = RoomId,
                protover = 3,
                buvid = Config.BiliParams.Where(t => t.Name == "buvid3").First().Value,
                support_ack = true,
                queue_uuid = RegenerateQueueUUID(),
                scene = "room",
                platform = "web",
                type = 2,
                key = Token,
            };
            Send(JsonConvert.SerializeObject(a, Formatting.Indented), Operation.AUTH);
        }

        /// <summary>
        /// 获取queue_uuid
        /// </summary>
        private string RegenerateQueueUUID()
        {
            const string chars = "0123456789abcdefghijklmnopqrstuvwxyz";
            return new string(Enumerable.Range(0, 8).Select(_ => chars[Random.Shared.Next(chars.Length)]).ToArray());
        }

        /// <summary>
        /// 心跳包
        /// </summary>
        private async void Heart()
        {
            while (!stopCancellationToken.IsCancellationRequested)
            {
                Send("[object Object]", Operation.HEARTBEAT);
                await Task.Delay(30000);
            }
        }

        /// <summary>
        /// 发送头包
        /// </summary>
        /// <param name="data"></param>
        /// <param name="operation"></param>
        /// <param name="brotltCompress"></param>
        public async void Send(string data, Operation operation, bool brotltCompress = false)
        {
            if (client.State == WebSocketState.Open && !stopCancellationToken.IsCancellationRequested)
            {
                await client.SendAsync(LivingMessageManager.Pack(data, operation, brotltCompress), WebSocketMessageType.Binary, true, stopCancellationToken);
            }
        }

        /// <summary>
        /// 服务
        /// </summary>
        public async void Receive()
        {
            List<byte> data = [];
            byte[] buffer = new byte[1024 * 1024 * 4];
            WebSocketReceiveResult result;
            while (!stopCancellationToken.IsCancellationRequested)
            {
                try
                {
                    result = await client.ReceiveAsync(new ArraySegment<byte>(buffer), stopCancellationToken);
                }
                catch (TaskCanceledException)
                {
                    break;
                }
                catch (WebSocketException)
                {
                    LivingDataMain.StopTask(Uid, $"BILI {Vtbuname}({Uid}) 的监听由于意外断开！请等待重新连接...");
                    break;
                }
                data.AddRange(buffer.Take(result.Count));
                if (result.EndOfMessage)
                {
                    await ParseReceiveDataAsync([.. data]);
                    data = [];
                }
            }
            _messageChannel.Writer.Complete();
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
    }
}
