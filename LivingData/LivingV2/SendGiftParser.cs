using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace WebApplicationAPI.LivingData.LivingV2
{
    public static class SendGiftParser
    {
        public struct SendGiftResult
        {
            // 顶层
            public ulong Uid;
            public string Uname;

            // BlindGift
            public bool HasBlindGift;
            public string BlindGift_OriginalGiftName;
            public long BlindGift_OriginalGiftPrice;

            // GiftItem
            public string GiftName;
            public long Num;
            public long Price;
            public long DiscountPrice;
            public string CoinType;
            public long Timestamp;

            // ReceiveUserInfo
            public ulong ReceiveUser_Uid;
            public string ReceiveUser_Uname;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<SendGiftResult> ParseFromBase64(string base64)
        {
            byte[] buf = Convert.FromBase64String(base64);
            return Parse(buf.AsSpan());
        }

        public static List<SendGiftResult> Parse(ReadOnlySpan<byte> buf)
        {
            var common = new SendGiftResult
            {
                Uname = string.Empty,
                BlindGift_OriginalGiftName = string.Empty
            };
            var gifts = new List<SendGiftResult>();
            bool enabled = false;
            ulong senderUinfoUid = 0;
            string senderUinfoUname = string.Empty;
            int pos = 0;
            int bufLen = buf.Length;

            while (pos < bufLen)
            {
                uint tag = ReadVarint32(buf, ref pos);
                switch (tag >> 3)
                {
                    case 1:
                        common.Uid = ReadVarint64(buf, ref pos);
                        continue;

                    case 2:
                        common.Uname = ReadString(buf, ref pos);
                        continue;

                    // ---- BlindGift (field 9) 内联 ----
                    case 9:
                        {
                            common.HasBlindGift = true;
                            uint bLen = ReadVarint32(buf, ref pos);
                            int bEnd = pos + (int)bLen;
                            uint got = 0;

                            while (pos < bEnd)
                            {
                                uint bt = ReadVarint32(buf, ref pos);
                                switch (bt >> 3)
                                {
                                    case 3:
                                        common.BlindGift_OriginalGiftName = ReadString(buf, ref pos);
                                        if ((got |= 1) == 3) goto blindDone;
                                        continue;
                                    case 6:
                                        common.BlindGift_OriginalGiftPrice = (long)ReadVarint64(buf, ref pos);
                                        if ((got |= 2) == 3) goto blindDone;
                                        continue;
                                    default:
                                        SkipField(buf, ref pos, bt & 7);
                                        continue;
                                }
                            }
                        blindDone:
                            pos = bEnd;
                            continue;
                        }

                    // ---- GiftItem (field 10) 内联 ----
                    case 10:
                        {
                            var gift = new SendGiftResult
                            {
                                GiftName = string.Empty,
                                CoinType = string.Empty,
                                ReceiveUser_Uname = string.Empty
                            };
                            ulong receiverUinfoUid = 0;
                            string receiverUinfoUname = string.Empty;
                            uint gLen = ReadVarint32(buf, ref pos);
                            int gEnd = pos + (int)gLen;

                            while (pos < gEnd)
                            {
                                uint gt = ReadVarint32(buf, ref pos);
                                switch (gt >> 3)
                                {
                                    case 2:
                                        gift.GiftName = ReadString(buf, ref pos);
                                        continue;
                                    case 3:
                                        gift.Num = (long)ReadVarint64(buf, ref pos);
                                        continue;
                                    case 5:
                                        gift.Price = (long)ReadVarint64(buf, ref pos);
                                        continue;
                                    case 6:
                                        gift.DiscountPrice = (long)ReadVarint64(buf, ref pos);
                                        continue;
                                    case 8:
                                        gift.CoinType = ReadString(buf, ref pos);
                                        continue;
                                    case 10:
                                        gift.Timestamp = (long)ReadVarint64(buf, ref pos);
                                        continue;

                                    // ---- ReceiveUserInfo (field 29) 内联 ----
                                    case 29:
                                        {
                                            uint rLen = ReadVarint32(buf, ref pos);
                                            int rEnd = pos + (int)rLen;

                                            while (pos < rEnd)
                                            {
                                                uint rt = ReadVarint32(buf, ref pos);
                                                switch (rt >> 3)
                                                {
                                                    case 1:
                                                        gift.ReceiveUser_Uname = ReadString(buf, ref pos);
                                                        continue;
                                                    case 2:
                                                        gift.ReceiveUser_Uid = ReadVarint64(buf, ref pos);
                                                        continue;
                                                    default:
                                                        SkipField(buf, ref pos, rt & 7);
                                                        continue;
                                                }
                                            }
                                            continue;
                                        }

                                    case 33:
                                        ReadUserInfo(buf, ref pos, out receiverUinfoUid, out receiverUinfoUname);
                                        continue;

                                    default:
                                        SkipField(buf, ref pos, gt & 7);
                                        continue;
                                }
                            }
                            if (receiverUinfoUid > 0)
                            {
                                gift.ReceiveUser_Uid = receiverUinfoUid;
                            }
                            if (!string.IsNullOrEmpty(receiverUinfoUname))
                            {
                                gift.ReceiveUser_Uname = receiverUinfoUname;
                            }
                            gifts.Add(gift);
                            continue;
                        }

                    case 11:
                        enabled = ReadVarint64(buf, ref pos) != 0;
                        continue;

                    case 15:
                        ReadUserInfo(buf, ref pos, out senderUinfoUid, out senderUinfoUname);
                        continue;

                    default:
                        SkipField(buf, ref pos, tag & 7);
                        continue;
                }
            }

            if (!enabled)
            {
                gifts.Clear();
                return gifts;
            }

            if (senderUinfoUid > 0)
            {
                common.Uid = senderUinfoUid;
            }
            if (!string.IsNullOrEmpty(senderUinfoUname))
            {
                common.Uname = senderUinfoUname;
            }

            for (int i = 0; i < gifts.Count; i++)
            {
                SendGiftResult gift = gifts[i];
                gift.Uid = common.Uid;
                gift.Uname = common.Uname;
                gift.HasBlindGift = common.HasBlindGift;
                gift.BlindGift_OriginalGiftName = common.BlindGift_OriginalGiftName;
                gift.BlindGift_OriginalGiftPrice = common.BlindGift_OriginalGiftPrice;
                gifts[i] = gift;
            }

            return gifts;
        }

        private static void ReadUserInfo(
            ReadOnlySpan<byte> buf,
            ref int pos,
            out ulong uid,
            out string uname)
        {
            uid = 0;
            uname = string.Empty;

            uint userLen = ReadVarint32(buf, ref pos);
            int userEnd = pos + (int)userLen;

            while (pos < userEnd)
            {
                uint userTag = ReadVarint32(buf, ref pos);
                switch (userTag >> 3)
                {
                    case 1:
                        uid = ReadVarint64(buf, ref pos);
                        continue;
                    case 2:
                        {
                            uint baseLen = ReadVarint32(buf, ref pos);
                            int baseEnd = pos + (int)baseLen;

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
                            continue;
                        }
                    default:
                        SkipField(buf, ref pos, userTag & 7);
                        continue;
                }
            }

            pos = userEnd;
        }

        // ==================== protobuf 基础读取 ====================

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint ReadVarint32(ReadOnlySpan<byte> buf, ref int pos)
        {
            uint result = 0;
            int shift = 0;
            byte b;
            do
            {
                b = buf[pos++];
                result |= (uint)(b & 0x7F) << shift;
                shift += 7;
            } while ((b & 0x80) != 0);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong ReadVarint64(ReadOnlySpan<byte> buf, ref int pos)
        {
            ulong result = 0;
            int shift = 0;
            byte b;
            do
            {
                b = buf[pos++];
                result |= (ulong)(b & 0x7F) << shift;
                shift += 7;
            } while ((b & 0x80) != 0);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static string ReadString(ReadOnlySpan<byte> buf, ref int pos)
        {
            uint len = ReadVarint32(buf, ref pos);
            string s = Encoding.UTF8.GetString(buf.Slice(pos, (int)len));
            pos += (int)len;
            return s;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void SkipField(ReadOnlySpan<byte> buf, ref int pos, uint wire)
        {
            if (wire == 0)
            {
                while (buf[pos++] >= 0x80) { }
            }
            else if (wire == 2)
            {
                uint len = ReadVarint32(buf, ref pos);
                pos += (int)len;
            }
            else if (wire == 5)
            {
                pos += 4;
            }
            else if (wire == 1)
            {
                pos += 8;
            }
        }
    }
}
