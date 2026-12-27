using System.Text;

namespace WebApplicationAPI.LivingData.LivingV2
{
    public static class DanmuV2Parser
    {
        public struct DanmuV2Result
        {
            public long Uid;
            public string Uname;
            public string Content;
            public bool ShowReply;
            public long ReplyMid;
            public string ReplyUname;
            public string ReplyUnameColor;
        }

        public static bool TryParseFromBase64(string? base64, out DanmuV2Result result)
        {
            result = CreateEmptyResult();
            if (string.IsNullOrWhiteSpace(base64))
            {
                return false;
            }

            try
            {
                return TryParse(Convert.FromBase64String(base64), out result);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static bool TryParse(ReadOnlySpan<byte> buffer, out DanmuV2Result result)
        {
            result = CreateEmptyResult();
            var reader = new ProtoReader(buffer);

            while (!reader.End)
            {
                if (!reader.TryReadTag(out int field, out int wire))
                {
                    return false;
                }

                switch (field)
                {
                    case 6:
                        if (wire != 2 || !reader.TryReadString(out result.Content))
                        {
                            return false;
                        }
                        break;

                    case 20:
                        if (wire != 2 ||
                            !reader.TryReadBytes(out ReadOnlySpan<byte> user) ||
                            !TryParseUser(user, ref result))
                        {
                            return false;
                        }
                        break;

                    case 23:
                        if (wire != 2 ||
                            !reader.TryReadBytes(out ReadOnlySpan<byte> reply) ||
                            !TryParseReply(reply, ref result))
                        {
                            return false;
                        }
                        break;

                    default:
                        if (!reader.TrySkip(wire))
                        {
                            return false;
                        }
                        break;
                }
            }

            return true;
        }

        private static bool TryParseUser(ReadOnlySpan<byte> buffer, ref DanmuV2Result result)
        {
            var reader = new ProtoReader(buffer);
            while (!reader.End)
            {
                if (!reader.TryReadTag(out int field, out int wire))
                {
                    return false;
                }

                switch (field)
                {
                    case 1:
                        if (wire != 0 ||
                            !reader.TryReadUInt64(out ulong uid) ||
                            uid > long.MaxValue)
                        {
                            return false;
                        }
                        result.Uid = (long)uid;
                        break;

                    case 2:
                        if (wire != 2 || !reader.TryReadString(out result.Uname))
                        {
                            return false;
                        }
                        break;

                    default:
                        if (!reader.TrySkip(wire))
                        {
                            return false;
                        }
                        break;
                }
            }

            return true;
        }

        private static bool TryParseReply(ReadOnlySpan<byte> buffer, ref DanmuV2Result result)
        {
            var reader = new ProtoReader(buffer);
            while (!reader.End)
            {
                if (!reader.TryReadTag(out int field, out int wire))
                {
                    return false;
                }

                switch (field)
                {
                    case 1:
                        if (wire != 0 || !reader.TryReadUInt64(out ulong showReply))
                        {
                            return false;
                        }
                        result.ShowReply = showReply != 0;
                        break;

                    case 2:
                        if (wire != 0 ||
                            !reader.TryReadUInt64(out ulong replyMid) ||
                            replyMid > long.MaxValue)
                        {
                            return false;
                        }
                        result.ReplyMid = (long)replyMid;
                        break;

                    case 3:
                        if (wire != 2 || !reader.TryReadString(out result.ReplyUname))
                        {
                            return false;
                        }
                        break;

                    case 4:
                        if (wire != 2 || !reader.TryReadString(out result.ReplyUnameColor))
                        {
                            return false;
                        }
                        break;

                    default:
                        if (!reader.TrySkip(wire))
                        {
                            return false;
                        }
                        break;
                }
            }

            return true;
        }

        private static DanmuV2Result CreateEmptyResult()
        {
            return new DanmuV2Result
            {
                Uname = string.Empty,
                Content = string.Empty,
                ReplyUname = string.Empty,
                ReplyUnameColor = string.Empty
            };
        }

        private ref struct ProtoReader
        {
            private readonly ReadOnlySpan<byte> _buffer;
            private int _position;

            public ProtoReader(ReadOnlySpan<byte> buffer)
            {
                _buffer = buffer;
                _position = 0;
            }

            public bool End => _position >= _buffer.Length;

            public bool TryReadTag(out int field, out int wire)
            {
                field = 0;
                wire = 0;
                if (!TryReadUInt64(out ulong tag) || tag == 0)
                {
                    return false;
                }

                ulong fieldValue = tag >> 3;
                if (fieldValue == 0 || fieldValue > int.MaxValue)
                {
                    return false;
                }

                field = (int)fieldValue;
                wire = (int)(tag & 7);
                return true;
            }

            public bool TryReadUInt64(out ulong value)
            {
                value = 0;
                int shift = 0;

                while (shift < 64 && _position < _buffer.Length)
                {
                    byte current = _buffer[_position++];
                    value |= (ulong)(current & 0x7F) << shift;
                    if ((current & 0x80) == 0)
                    {
                        return true;
                    }
                    shift += 7;
                }

                return false;
            }

            public bool TryReadBytes(out ReadOnlySpan<byte> value)
            {
                value = default;
                if (!TryReadUInt64(out ulong rawLength) || rawLength > int.MaxValue)
                {
                    return false;
                }

                int length = (int)rawLength;
                if (length > _buffer.Length - _position)
                {
                    return false;
                }

                value = _buffer.Slice(_position, length);
                _position += length;
                return true;
            }

            public bool TryReadString(out string value)
            {
                value = string.Empty;
                if (!TryReadBytes(out ReadOnlySpan<byte> bytes))
                {
                    return false;
                }

                value = Encoding.UTF8.GetString(bytes);
                return true;
            }

            public bool TrySkip(int wire)
            {
                switch (wire)
                {
                    case 0:
                        return TryReadUInt64(out _);
                    case 1:
                        return TryAdvance(8);
                    case 2:
                        return TryReadBytes(out _);
                    case 5:
                        return TryAdvance(4);
                    default:
                        return false;
                }
            }

            private bool TryAdvance(int count)
            {
                if (count > _buffer.Length - _position)
                {
                    return false;
                }

                _position += count;
                return true;
            }
        }
    }
}
