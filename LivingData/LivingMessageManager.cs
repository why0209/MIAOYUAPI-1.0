using System.IO.Compression;
using System.Text.Json;
using System.Text;
using static WebApplicationAPI.LivingData.LivingSubCmd;

namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 消息控制器
    /// </summary>
    internal class LivingMessageManager
    {
        private const int HeaderLength = 16;

        private static readonly Range HeaderPackLen = new(0, 4);
        private static readonly Range HeaderSize = new(4, 6);
        private static readonly Range HeaderVer = new(6, 8);
        private static readonly Range HeaderOperation = new(8, 12);
        private static readonly Range HeaderSqeId = new(12, 16);

        private class Header
        {
            public readonly byte[] ReceiveBytes;
            public int PackHeaderPackLen => BitConverter.ToInt32(ReceiveBytes[HeaderPackLen].Reverse().ToArray());
            public short PackHeaderSize => BitConverter.ToInt16(ReceiveBytes[HeaderSize].Reverse().ToArray());
            public short PackHeaderVer => BitConverter.ToInt16(ReceiveBytes[HeaderVer].Reverse().ToArray());
            public int PackHeaderOperation => BitConverter.ToInt32(ReceiveBytes[HeaderOperation].Reverse().ToArray());
            public int PackHeaderSqeId => BitConverter.ToInt32(ReceiveBytes[HeaderSqeId].Reverse().ToArray());

            public Header(byte[] receiveBytes)
            {
                ReceiveBytes = receiveBytes;
            }

            public Header(int packDataLen, Operation PackHeaderOperation)
            {

                byte[] header = Array.Empty<byte>();

                header = [.. header, .. BitConverter.GetBytes(HeaderLength + packDataLen).Reverse()];
                header = [.. header, .. BitConverter.GetBytes((short)HeaderLength).Reverse()];
                header = [.. header, .. BitConverter.GetBytes((short)ProtoVer.HEARTBEAT).Reverse()];
                header = [.. header, .. BitConverter.GetBytes((int)PackHeaderOperation).Reverse()];
                header = [.. header, .. BitConverter.GetBytes(1).Reverse()];

                ReceiveBytes = header;
            }
        }

        public static byte[] Pack(string data, Operation operation, bool brotltCompress = false)
        {
            byte[] dataBytes = Encoding.UTF8.GetBytes(data);

            Header header = new(dataBytes.Length, operation);

            if (brotltCompress)
            {
                using MemoryStream stream = new();
                using (BrotliStream brotliStream = new(stream, CompressionMode.Compress))
                {
                    brotliStream.Write(dataBytes, 0, dataBytes.Length);
                }
                dataBytes = stream.ToArray();
            }

            return [.. header.ReceiveBytes, .. dataBytes];
        }

        public static IEnumerable<JsonElement> UnPack(byte[] receiveBytes)
        {
            Header header = new(receiveBytes[..HeaderLength]);
            byte[] messageBytes;
            if (header.PackHeaderOperation == (int)Operation.SEND_MSG_REPLY || header.PackHeaderOperation == (int)Operation.AUTH_REPLY || header.PackHeaderOperation == (int)Operation.HEARTBEAT_REPLY)
            {
                if (header.PackHeaderVer == (short)ProtoVer.BROTLI)
                {
                    byte[] dataBytes = [.. receiveBytes[header.PackHeaderSize..]];
                    messageBytes = Decompress(dataBytes, CompressType.Brotli);
                    foreach (JsonElement messageElement in UnPack(messageBytes))
                    {
                        yield return messageElement;
                    }
                }
                else if (header.PackHeaderVer == (short)ProtoVer.NORMAL)
                {
                    messageBytes = (byte[])receiveBytes.Clone();
                    int offset = 0;
                    while (true)
                    {
                        byte[] tempBytes = messageBytes[(offset + header.PackHeaderSize)..(offset + header.PackHeaderPackLen)];
                        using MemoryStream tempStream = new(tempBytes);
                        using JsonDocument tempDocument = JsonDocument.Parse(tempStream);
                        yield return tempDocument.RootElement.Clone();

                        offset += header.PackHeaderPackLen;
                        if (offset < messageBytes.Length)
                        {
                            header = new(messageBytes[(offset)..(offset + HeaderLength)]);
                        }
                        else
                        {
                            break;
                        }
                    };
                }
                else if (header.PackHeaderVer == (short)ProtoVer.HEARTBEAT)
                {
                    if (header.PackHeaderOperation == (short)Operation.AUTH_REPLY)
                    {
                        byte[] dataBytes = [.. receiveBytes[header.PackHeaderSize..]];
                        messageBytes = (byte[])dataBytes.Clone();
                        while (messageBytes.Length > 0)
                        {
                            byte[] tempBytes = messageBytes[..(header.PackHeaderPackLen - header.PackHeaderSize)];
                            using JsonDocument tempDocument = JsonDocument.Parse(tempBytes);
                            yield return tempDocument.RootElement.Clone();

                            messageBytes = messageBytes[tempBytes.Length..];
                        };
                    }
                    else if (header.PackHeaderOperation == (short)Operation.HEARTBEAT_REPLY)
                    {
                        byte[] dataBytes = [.. receiveBytes[header.PackHeaderSize..(header.PackHeaderSize + 4)]];
                        messageBytes = (byte[])dataBytes.Clone();
                        using JsonDocument tempDocument = JsonDocument.Parse($"{{\"cmd\":\"_HEARTBEAT\",\"data\":{{\"popularity\":{BitConverter.ToInt32(messageBytes.Reverse().ToArray())}}}}}");
                        yield return tempDocument.RootElement.Clone();
                    }
                }
                else
                {
                    LogHelper.Info("收到未知类型包...");
                }
            }
        }

        public enum CompressType
        {
            Gzip = 1,
            Deflate = 2,
            Brotli = 3
        }

        public static byte[] Decompress(byte[] dataBytes, CompressType compressType)
        {
            switch (compressType)
            {
                case CompressType.Brotli:
                    {
                        using MemoryStream dataStream = new();
                        using MemoryStream messageStream = new();
                        dataStream.Write(dataBytes, 0, dataBytes.Length);
                        dataStream.Position = 0;
                        using BrotliStream brotliStream = new(dataStream, CompressionMode.Decompress);
                        brotliStream.CopyTo(messageStream);
                        messageStream.Position = 0;
                        return messageStream.ToArray();
                    }
                default:
                    throw new NotSupportedException("不支持的压缩类型");
            }
        }
    }
}
