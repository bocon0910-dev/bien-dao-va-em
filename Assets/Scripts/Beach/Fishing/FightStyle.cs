using UnityEngine;

namespace Beach.Fishing
{
    /// Cân bằng kéo cá – mọi con số nằm trong file dữ liệu FightTuning (Assets/Resources/Data/FightTuning.asset),
    /// chỉnh trong Inspector. Lớp này chỉ đọc số + tính các công thức.
    ///  - Mỗi cú cá húc hất vạch trắng lùi một góc trên cung. Với CẦN ĐÚNG VÙNG, cá cỡ trung bình: jerkDeg theo độ hiếm.
    ///  - Cá to hơn trung bình n% thì húc mạnh hơn n/2 %.
    ///  - Cần mạnh hơn cần đúng vùng → húc nhẹ đi (thấp nhất minRodScale); cần yếu hơn → húc mạnh lên (tối đa maxRodScale, trần maxJerkDeg).
    public static class FightStyle
    {
        static readonly AssetLink.Slot<FishingController, FightTuning> slot = new AssetLink.Slot<FishingController, FightTuning>(
            o => o.Tuning, "Systems/Fishing → Fight Tuning", AssetLink.EditorFile<FightTuning>("Assets/Resources/Data/FightTuning.asset"));
        static FightTuning empty;

        /// File thông số đang gán ở Systems/Fishing → Fight Tuning. Ô trống → lỗi đỏ + số mặc định tạm.
        public static FightTuning T
        {
            get
            {
                var t = slot.Value;
                if (t != null) return t;
                return empty != null ? empty : empty = ScriptableObject.CreateInstance<FightTuning>();
            }
        }

        public static RarityFight R(Rarity r) => T.For(r);
        public static RarityFight R(int r) => T.For(r);

        public static float ArcDeg => T.arcDeg;
        public static float MaxJerkDeg => T.maxJerkDeg;

        /// Sức con cá: sức loài × (1 + nửa phần to hơn / nhỏ hơn cỡ trung bình).
        public static float FishPower(Catch k)
        {
            var s = k.Species;
            float avg = Mathf.Max(1f, (s.MinCm + s.MaxCm) * 0.5f);
            return s.Strength * Mathf.Max(0.5f, 1f + 0.5f * (k.Cm / avg - 1f));
        }

        static readonly System.Collections.Generic.Dictionary<int, float> zoneLegend = new System.Collections.Generic.Dictionary<int, float>();

        /// Sức cần "đúng vùng" = zoneRodK × sức con Huyền thoại mạnh nhất vùng.
        public static float ZoneRodPower(int zone)
        {
            if (!zoneLegend.TryGetValue(zone, out float best))
            {
                best = 0f;
                foreach (var s in FishData.All)
                    if (!s.Hunted && s.Zone == zone && s.Rarity == Rarity.Legendary) best = Mathf.Max(best, s.Strength);
                zoneLegend[zone] = best;
            }
            return best * T.zoneRodK;
        }

        public static float RodScale(int zone, float rodPower)
        {
            float zr = ZoneRodPower(zone);
            if (zr <= 0f) return 1f;
            return Mathf.Clamp(zr / Mathf.Max(1f, rodPower), T.minRodScale, T.maxRodScale);
        }

        /// Góc (độ) một cú húc hất vạch trắng lùi – chưa tính dao động ngẫu nhiên ±20% mỗi cú.
        public static float JerkDegrees(Catch k, float rodPower)
        {
            var s = k.Species;
            float size = FishPower(k) / Mathf.Max(0.01f, s.Strength);
            return Mathf.Min(T.maxJerkDeg, R(s.Rarity).jerkDeg * T.holdJerkMul * size * RodScale(s.Zone, rodPower));
        }

        /// Mỗi cú giật kéo vạch bao xa (tỉ lệ thanh).
        public static float JerkPower(Catch k, float rodPower) => JerkDegrees(k, rodPower) / T.arcDeg;

        public static int BurstJerks(Rarity rarity) => R(rarity).RollBurst();
        public static int WaveBursts(Rarity rarity, int wave) => R(rarity).RollWaveBursts(wave);

        /// Hệ số độ mạnh cú giật theo cơn điên thứ wave.
        public static float WaveMul(Rarity rarity, int wave) { var r = R(rarity); return r.firstWaveMul * Mathf.Pow(r.waveFade, wave); }
        public static bool SleepRateDrain(Rarity rarity) => R(rarity).sleepRateDrain;
        public static float RageGap(Rarity rarity) { var g = R(rarity).rageGap; return Random.Range(g.x, g.y); }
        public static float TiredFill(Rarity rarity) => R(rarity).tiredFill;
        public static float TiredSeconds() => Random.Range(T.tiredSeconds.x, T.tiredSeconds.y);

        public static float SwimByWave(int calm) { var a = T.swimByWave; return a[Mathf.Clamp(calm, 0, a.Length - 1)]; }
        public static float RangeByWave(int calm) { var a = T.rangeByWave; return a[Mathf.Clamp(calm, 0, a.Length - 1)]; }
        public static int WaveSteps => Mathf.Min(T.swimByWave.Length, T.rangeByWave.Length);
    }
}
