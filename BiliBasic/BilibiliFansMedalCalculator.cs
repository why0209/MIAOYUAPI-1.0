namespace WebApplicationAPI.BiliBasic
{
    public class BilibiliFansMedalCalculator
    {
        public static class LevelBasedCalculator
        {
            private static readonly SortedDictionary<int, long> LevelIntimacyAnchors = new()
            {
                {1, 0}, {2, 3}, {3, 8}, {4, 16}, {5, 28}, {6, 44}, {7, 69}, {8, 95}, {9, 123}, {10, 154},
                {11, 195}, {12, 254}, {13, 335}, {14, 434}, {15, 540}, {16, 663}, {17, 802}, {18, 965}, {19, 1211}, {20, 1620},
                {21, 1980}, {22, 2770}, {23, 3740}, {24, 4840}, {25, 6380}, {26, 9240}, {27, 11880}, {28, 14880}, {29, 19200}, {30, 24000},
                {31, 32760}, {32, 42380}, {33, 54470}, {34, 71240}, {35, 89570}, {36, 129000}, {37, 169500}, {38, 198000}, {39, 244500}, {40, 300000},
                {41, 375000}, {42, 489000}, {43, 648000}, {44, 859500}, {45, 1132500}, {46, 1477500}, {47, 1905000}, {48, 2427000}, {49, 3058500}, {50, 3804000},
                {51, 4674000}, {52, 5685450}, {53, 6774150}, {54, 8044800}, {55, 9523950}, {56, 11240700}, {57, 13228200}, {58, 15523200}, {59, 18166650}, {60, 21204150},
                {61, 24686400}, {62, 28660550}, {63, 33216000}, {64, 38394300}, {65, 44280300}, {66, 50957700}, {67, 58518150}, {68, 67603050}, {69, 76702800},
                {120, 11262850167L}
            };

            public static decimal CalculateCostByLevel(int targetLevel, bool isVoyageUser = false)
            {
                ValidateLevel(targetLevel);
                long total = GetLevelIntimacy(targetLevel);
                return CostCalculator.CalculateCostFromIntimacy(total, isVoyageUser);
            }

            public static long GetLevelIntimacy(int level)
            {
                ValidateLevel(level);
                if (LevelIntimacyAnchors.TryGetValue(level, out var exact)) return exact;

                int minKey = LevelIntimacyAnchors.First().Key;
                int maxKey = LevelIntimacyAnchors.Last().Key;

                if (level > maxKey)
                {
                    long i69 = LevelIntimacyAnchors[69];
                    long i120 = LevelIntimacyAnchors[120];
                    double r = Math.Pow((double)i120 / i69, 1.0 / (120 - 69));
                    double val = i69 * Math.Pow(r, level - 69);
                    if (double.IsInfinity(val) || double.IsNaN(val)) return i120;
                    return (long)Math.Round(Math.Max(val, i120));
                }

                if (level < minKey)
                {
                    var upper = GetUpperAnchor(level);
                    if (upper.HasValue)
                    {
                        double slope = AverageSlopeNear(upper.Value.level);
                        return Math.Max(0, upper.Value.intimacy - (long)((upper.Value.level - level) * slope));
                    }
                    return 0;
                }

                var lower = GetLowerAnchor(level);
                var upperA = GetUpperAnchor(level);
                if (lower.HasValue && !upperA.HasValue)
                    return lower.Value.intimacy + (long)((level - lower.Value.level) * AverageSlopeNear(lower.Value.level));
                if (!lower.HasValue && upperA.HasValue)
                    return Math.Max(0, upperA.Value.intimacy - (long)((upperA.Value.level - level) * AverageSlopeNear(upperA.Value.level)));
                if (!lower.HasValue && !upperA.HasValue) return 0;

                var (L1, I1d) = (lower!.Value.level, (double)lower.Value.intimacy);
                var (L2, I2d) = (upperA!.Value.level, (double)upperA.Value.intimacy);
                const double eps = 1e-9;
                I1d = Math.Max(I1d, eps);
                I2d = Math.Max(I2d, eps);
                double t = (level - L1) / (double)(L2 - L1);
                double logI = Math.Log(I1d) + t * (Math.Log(I2d) - Math.Log(I1d));
                long estimate = (long)Math.Round(Math.Exp(logI));
                estimate = Math.Max((long)I1d, Math.Min((long)I2d, estimate));
                return estimate;
            }

            private static (int level, long intimacy)? GetLowerAnchor(int level)
            {
                var kv = LevelIntimacyAnchors.LastOrDefault(p => p.Key <= level);
                return kv.Key == 0 ? null : (kv.Key, kv.Value);
            }

            private static (int level, long intimacy)? GetUpperAnchor(int level)
            {
                var kv = LevelIntimacyAnchors.FirstOrDefault(p => p.Key >= level);
                return kv.Key == 0 ? null : (kv.Key, kv.Value);
            }

            private static double AverageSlopeNear(int levelAnchor)
            {
                var keys = LevelIntimacyAnchors.Keys.ToList();
                int idx = keys.IndexOf(levelAnchor);
                if (idx < 0) return 0;
                var samples = new List<double>();
                if (idx > 0)
                {
                    int l = keys[idx - 1], r = keys[idx];
                    double dy = (double)(LevelIntimacyAnchors[r] - LevelIntimacyAnchors[l]);
                    double dx = r - l;
                    if (dx > 0) samples.Add(dy / dx);
                }
                if (idx < keys.Count - 1)
                {
                    int l = keys[idx], r = keys[idx + 1];
                    double dy = (double)(LevelIntimacyAnchors[r] - LevelIntimacyAnchors[l]);
                    double dx = r - l;
                    if (dx > 0) samples.Add(dy / dx);
                }
                return samples.Count == 0 ? 0 : samples.Average();
            }

            private static void ValidateLevel(int level)
            {
                ArgumentOutOfRangeException.ThrowIfLessThan(level <= 0 ? 1 : level, 1);
            }
        }

        public static class IntimacyBasedCalculator
        {
            public static decimal CalculateCostByIntimacy(long intimacy, bool isVoyageUser = false)
            {
                if (intimacy < 0) throw new ArgumentOutOfRangeException(nameof(intimacy));
                return CostCalculator.CalculateCostFromIntimacy(intimacy, isVoyageUser);
            }

            public static int EstimateLevel(long intimacy)
            {
                if (intimacy <= 0) return 1;
                int lo = 1, hi = 1000000, ans = 1;
                while (lo <= hi)
                {
                    int mid = (lo + hi) >> 1;
                    long need = LevelBasedCalculator.GetLevelIntimacy(mid);
                    if (intimacy >= need)
                    {
                        ans = mid;
                        lo = mid + 1;
                    }
                    else
                    {
                        hi = mid - 1;
                    }
                }
                return Math.Max(ans, 1);
            }
        }

        internal static class CostCalculator
        {
            internal static decimal CalculateCostFromIntimacy(long intimacy, bool isVoyageUser)
            {
                decimal perYuan = isVoyageUser ? 15m : 10m;
                if (intimacy < 0) intimacy = 0;
                decimal cost = intimacy / perYuan;
                return Math.Round(cost, 2, MidpointRounding.AwayFromZero);
            }
        }
    }
}
