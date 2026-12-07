using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Thành tựu: 3 loại, mỗi loại 4 bậc (I → IV). Đạt mốc thì bấm "Nhận" lấy kim cương, nhận xong mới mở bậc sau.
    ///  - Nhà sưu tầm: số loài trong album (tính cả thú săn) 5 / 10 / 20 / 60.
    ///  - Bậc thầy câu cá: số con đã câu 20 / 50 / 200 / 1000.
    ///  - Thợ săn thủy quái: số thú săn đã hạ gục 10 / 20 / 50 / 100.
    /// Thưởng mỗi bậc: 5 / 10 / 20 / 50 kim cương. Tiến độ lấy từ dữ liệu sẵn có (album, Progress.HuntKills).
    /// </summary>
    public static class Achievements
    {
        public const int Tracks = 3, Tiers = 4;
        public static readonly string[] Names = { "Nhà sưu tầm", "Bậc thầy câu cá", "Thợ săn thủy quái" };
        public static readonly string[] Units = { "loài", "con", "con" };
        static readonly int[][] Targets =
        {
            new[] { 5, 10, 20, 60 },
            new[] { 20, 50, 200, 1000 },
            new[] { 10, 20, 50, 100 },
        };
        public static readonly int[] Rewards = { 5, 10, 20, 50 };
        static readonly string[] Roman = { "I", "II", "III", "IV" };

        /// Giá trị hiện tại của loại thành tựu.
        public static int Value(int track)
        {
            switch (track)
            {
                case 0: return Progress.DiscoveredCount;
                case 1: return Progress.FishCaughtCount;
                default: return Progress.HuntKills;
            }
        }

        /// Bậc đang hướng tới (0..3); = Tiers khi đã nhận đủ 4 bậc.
        public static int Tier(int track) => Mathf.Min(Progress.AchClaimed(track), Tiers);
        public static bool Finished(int track) => Tier(track) >= Tiers;
        public static int Target(int track) => Targets[track][Mathf.Min(Tier(track), Tiers - 1)];
        public static int Reward(int track) => Rewards[Mathf.Min(Tier(track), Tiers - 1)];
        public static string Title(int track) => Names[track] + " " + Roman[Mathf.Min(Tier(track), Tiers - 1)];

        public static bool CanClaim(int track) => !Finished(track) && Value(track) >= Target(track);

        public static bool AnyClaimable
        {
            get { for (int i = 0; i < Tracks; i++) if (CanClaim(i)) return true; return false; }
        }

        /// Nhận thưởng bậc hiện tại. Trả về số kim cương nhận được (0 = chưa đủ).
        public static int Claim(int track)
        {
            if (!CanClaim(track)) return 0;
            int r = Reward(track);
            Progress.ClaimAchievement(track, r);
            return r;
        }
    }
}
