using System.Text;
using System.Text.Json;

namespace WebApplicationAPI.LivingData.LivingV2
{
    public static class FastMsgParser
    {
        private static readonly JsonSerializerOptions _opts = new()
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = false
        };

        public static string DecodeBase64Lite(string base64)
        {
            ReadOnlySpan<byte> buf = Convert.FromBase64String(base64);
            int pos = 0;
            ulong legacyUid = 0, uinfoUid = 0, msgType = 0, ts = 0;
            string legacyUname = string.Empty;
            string uinfoUname = string.Empty;
            while (pos < buf.Length)
            {
                uint tag = ReadVarint32(buf, ref pos);
                uint field = tag >> 3, wire = tag & 7;

                switch (field)
                {
                    case 1: legacyUid = ReadVarint64(buf, ref pos); break;
                    case 2: legacyUname = ReadString(buf, ref pos); break;
                    case 5: msgType = ReadVarint64(buf, ref pos); break;
                    case 7: ts = ReadVarint64(buf, ref pos); break;
                    case 22: ReadUserInfo(buf, ref pos, out uinfoUid, out uinfoUname); break;
                    default: SkipField(buf, ref pos, wire); break;
                }
            }

            ulong uid = uinfoUid > 0 ? uinfoUid : legacyUid;
            string uname = !string.IsNullOrEmpty(uinfoUname) ? uinfoUname : legacyUname;
            var o = new
            {
                uid = uid.ToString(),
                uname,
                msg_type = msgType.ToString(),
                timestamp = ts.ToString()
            };
            return JsonSerializer.Serialize(o, _opts);
        }

        private static void ReadUserInfo(
            ReadOnlySpan<byte> buf,
            ref int pos,
            out ulong uid,
            out string uname)
        {
            uid = 0;
            uname = string.Empty;

            uint userLength = ReadVarint32(buf, ref pos);
            int userEnd = pos + (int)userLength;

            while (pos < userEnd)
            {
                uint userTag = ReadVarint32(buf, ref pos);
                switch (userTag >> 3)
                {
                    case 1:
                        uid = ReadVarint64(buf, ref pos);
                        break;
                    case 2:
                        uint baseLength = ReadVarint32(buf, ref pos);
                        int baseEnd = pos + (int)baseLength;
                        while (pos < baseEnd)
                        {
                            uint baseTag = ReadVarint32(buf, ref pos);
                            if ((baseTag >> 3) == 1)
                            {
                                uname = ReadString(buf, ref pos);
                            }
                            else
                            {
                                SkipField(buf, ref pos, baseTag & 7);
                            }
                        }
                        pos = baseEnd;
                        break;
                    default:
                        SkipField(buf, ref pos, userTag & 7);
                        break;
                }
            }

            pos = userEnd;
        }

        private static uint ReadVarint32(ReadOnlySpan<byte> buf, ref int pos)
        {
            uint r = 0; int s = 0;
            while (true)
            {
                byte b = buf[pos++];
                r |= (uint)(b & 0x7F) << s;
                if ((b & 0x80) == 0) break;
                s += 7;
            }
            return r;
        }
        private static ulong ReadVarint64(ReadOnlySpan<byte> buf, ref int pos)
        {
            ulong r = 0; int s = 0;
            while (true)
            {
                byte b = buf[pos++];
                r |= (ulong)(b & 0x7F) << s;
                if ((b & 0x80) == 0) break;
                s += 7;
            }
            return r;
        }
        private static string ReadString(ReadOnlySpan<byte> buf, ref int pos)
        {
            uint len = ReadVarint32(buf, ref pos);
            string s = Encoding.UTF8.GetString(buf.Slice(pos, (int)len));
            pos += (int)len;
            return s;
        }
        private static void SkipField(ReadOnlySpan<byte> buf, ref int pos, uint wire)
        {
            switch (wire)
            {
                case 0: ReadVarint64(buf, ref pos); break;   // varint
                case 1: pos += 8; break;   // 64-bit
                case 2:                              // len-delimited
                    uint len = ReadVarint32(buf, ref pos);
                    pos += (int)len;
                    break;
                case 5: pos += 4; break;   // 32-bit
                default: throw new NotSupportedException($"wire={wire}");
            }
        }
    }
}
