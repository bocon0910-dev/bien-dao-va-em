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
        /// Dữ liệu thành tựu – file Assets/Data/AchievementDatabase.asset, ô Systems/Achievements → Achievement Database.
        static Beach.Data.AchievementEntry Entry(int track)
        {
            var l = Beach.Data.AchievementDatabase.Load().tracks;
            return l[Mathf.Clamp(track, 0, l.Count - 1)];
        }
        static int At(int[] a, int tier) => a == null || a.Length == 0 ? 0 : a[Mathf.Clamp(tier, 0, a.Length - 1)];
        public static string Name(int track) => Entry(track).name;
        public static string Unit(int track) => Entry(track).unit;
        static readonly string[] Roman = { "I", "II", "III", "IV" };

        /// Giá trị hiện tại của loại thành tựu.
        public static int Value(int track)
        {
            switch (Entry(track).source)
            {
                case Beach.Data.AchievementSource.Collection: return Progress.DiscoveredCount;
                case Beach.Data.AchievementSource.FishCaught: return Progress.FishCaughtCount;
                default: return Progress.HuntKills;
            }
        }

        /// Bậc đang hướng tới (0..3); = Tiers khi đã nhận đủ 4 bậc.
        public static int Tier(int track) => Mathf.Min(Progress.AchClaimed(track), Tiers);
        public static bool Finished(int track) => Tier(track) >= Tiers;
        public static int Target(int track) => At(Entry(track).targets, Mathf.Min(Tier(track), Tiers - 1));
        public static int Reward(int track) => At(Entry(track).rewards, Mathf.Min(Tier(track), Tiers - 1));
        public static string Title(int track) => Name(track) + " " + Roman[Mathf.Min(Tier(track), Tiers - 1)];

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
