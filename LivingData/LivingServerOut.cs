using System.Net.WebSockets;
using System.Net;
using System.Text;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Collections.Concurrent;

namespace WebApplicationAPI.LivingData
{
    public class LivingServerOut
    {
        private readonly HttpListener _httpListener;
        private ConcurrentDictionary<Guid, WebSocket> webSockets = new();
        private string wsType = string.Empty;

        public LivingServerOut(string uriPrefix,string port)
        {
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add($"http://127.0.0.1:{port}/");
            wsType = uriPrefix;
        }

        public async void StartAsync()
        {
            _httpListener.Start();
            LogHelper.Info($"{wsType} - 反向WebSocket服务启动");
            try
            {
                while (true)
                {
                    HttpListenerContext context = await _httpListener.GetContextAsync();
                    if (context.Request.IsWebSocketRequest)
                    {
                        ProcessWebSocketRequestAsync(context);
                    }
                    else
                    {
                        context.Response.StatusCode = 400;
                        context.Response.Close();
                    }
                }
            }
            catch (HttpListenerException ex)
            {
                LogHelper.Info($"{wsType} - 反向WebSocket服务停止: {ex.Message}");
            }
        }

        /// <summary>
        /// 发送包
        /// </summary>
        /// <param name="messageToSend"></param>
        public async void SendMessages(JToken messageToSend)
        {
            string messageString = messageToSend.ToString(Formatting.Indented);
            byte[] buffer = Encoding.UTF8.GetBytes(messageString);

            foreach (var kvp in webSockets)
            {
                WebSocket webSocket = kvp.Value;
                if (webSocket.State == WebSocketState.Open)
                {
                    try
                    {
                        await webSocket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None);
                    }
                    catch (WebSocketException ex)
                    {
                        //LogHelper.Info($"{wsType} - WebSocket 发送消息失败: {ex.Message}");
                        webSockets.TryRemove(kvp.Key, out _);
                        webSocket.Dispose();
                    }
                }
            }
        }

        private async void ProcessWebSocketRequestAsync(HttpListenerContext context)
        {
            Guid guid = Guid.NewGuid();
            try
            {
                var webSocketContext = await context.AcceptWebSocketAsync(subProtocol: null);
                var webSocket = webSocketContext.WebSocket;

                if (webSockets.TryAdd(guid, webSocket))
                {
                    LogHelper.Info($"{wsType} - WebSocket 连接已添加: " + guid.ToString());
                    await HandleWebSocketMessages(webSocket, guid);
                }
                else
                {
                    LogHelper.Info($"{wsType} - WebSocket 连接添加失败");
                    webSocket?.Dispose();
                }
            }
            catch (Exception e)
            {
                LogHelper.Info($"{wsType} - WebSocket 连接处理失败: {e.Message}");
            }
        }

        private async Task HandleWebSocketMessages(WebSocket webSocket, Guid guid)
        {
            try
            {
                var buffer = new byte[4096];
                while (webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, string.Empty, CancellationToken.None);
                    }
                    else if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        LogHelper.Info($"{wsType} - 接收到消息: {message}");
                    }
                }
            }
            catch (Exception e)
            {
                //LogHelper.Info($"{wsType} - 处理 WebSocket 消息时出错: {e.Message}");
            }
            finally
            {
                if (webSockets.TryRemove(guid, out var ws))
                {
                    LogHelper.Info($"{wsType} - WebSocket 连接已移除: " + guid.ToString());
                    ws?.Dispose();
                }
            }
        }

        /// <summary>
        /// 停止
        /// </summary>
        public void Stop()
        {
            _httpListener.Stop();
            foreach (var webSocket in webSockets.Values)
            {
                webSocket?.CloseAsync(WebSocketCloseStatus.NormalClosure, "Service stopping", CancellationToken.None);
            }
        }
    }
}
