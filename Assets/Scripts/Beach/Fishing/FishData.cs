using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    public enum Rarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4 }

    public class FishSpecies
    {
        public int Id;
        public string Name;
        public Rarity Rarity;
        public float Weight;            // trọng số xuất hiện
        public float MinCm, MaxCm;      // chiều dài (cá đuối: sải cánh)
        public float KgAtMax;           // cân nặng khi đạt MaxCm
        public float BiteWindow;        // số giây để bấm KÉO sau khi hiện (!)
        public int MinPrice;            // giá bán = MinPrice + PricePerKg * kg
        public float PricePerKg;
        /// Sức kéo của loài ở cỡ trung bình (so với sức cần – xem FightStyle). Bảng StrengthTable.
        public float Strength;
        public bool Giant;
        public FishArt.Shape Shape;
        /// > 0: cá mập săn bằng lao (không câu được), giá bán gốc theo loài.
        public int HuntPrice;
        public bool Hunted => HuntPrice > 0;
        /// Vùng sống: 0 bờ / nước nông, 1 biển khơi, 2 biển sâu, 3 vực thẳm.
        public int Zone;
        /// Một câu giới thiệu (album).
        public string Info;
    }

    public struct Catch
    {
        public FishSpecies Species;
        public int Cm;
        public float Kg;
        public string Place;            // nơi bắt được
        public bool Big;
    }

    /// Sprite cá đã vẽ ở đúng kích thước của một con cụ thể.
    public struct FishSprite
    {
        public Sprite Sprite, Glow;
        public int W, H;
    }

    public static class FishData
    {
        static FishSpecies[] all;

        public static FishSpecies[] All
        {
            get
            {
                if (all == null) Build();
                return all;
            }
        }

        /// Số vùng câu cá (trùng SeaZones): 0 nước nông + bờ/bến, 1 biển khơi, 2 biển sâu, 3 vực thẳm.
        public const int Zones = 4;

        /// Vùng cá của đảo băng: 4 hồ băng · 5 Vịnh Băng · 6 Biển Tuyết · 7 Vực Giá.
        public const int IceLake = 4, IceSea0 = 5;

        /// Bộ cá dùng khi câu ở vùng biển seaZone của đảo hiện tại (offshore = đang ở trên thuyền).
        /// Vùng chưa có loài nào thì dùng tạm bộ cá nước nông.
        public static int FishZoneFor(int seaZone, bool offshore)
        {
            int z = Islands.IsIce ? IceSea0 + (offshore ? seaZone : 0) : (offshore ? seaZone : 0);
            return HasZone(z) ? z : 0;
        }

        /// Bộ cá hồ băng (chưa có loài nào thì dùng tạm bộ cá gần bờ của đảo).
        public static int LakeZone() => HasZone(IceLake) ? IceLake : FishZoneFor(0, false);

        public static bool HasZone(int z)
        {
            foreach (var s in All) if (s.Zone == z && !s.Hunted) return true;
            return false;
        }

        static void Build()
        {
            // Dữ liệu loài nằm trong Assets/Resources/Data/FishDatabase.asset (Inspector). Id = vị trí trong danh sách.
            var src = Beach.Data.FishDatabase.Load().fish;
            all = new FishSpecies[src.Count];
            for (int i = 0; i < all.Length; i++)
            {
                var e = src[i];
                all[i] = new FishSpecies
                {
                    Id = i, Name = e.name, Rarity = e.rarity, Weight = e.weight, MinCm = e.minCm, MaxCm = e.maxCm, KgAtMax = e.kgAtMax,
                    BiteWindow = e.biteWindow, MinPrice = e.minPrice, PricePerKg = e.pricePerKg, Giant = e.giant,
                    Shape = Beach.Data.FishShapeMap.Get(e.shape), HuntPrice = e.huntPrice, Zone = e.zone, Info = e.info,
                    Strength = e.strength > 0f ? e.strength : DefaultStrength[(int)e.rarity]
                };
            }
            int nh = 0; foreach (var s in all) if (s.Hunted) nh++;
            huntIds = new int[nh];
            for (int i = 0, k = 0; i < all.Length; i++) if (all[i].Hunted) huntIds[k++] = i;
        }

        static int[] huntIds;

        /// Sức kéo mặc định theo độ hiếm (khi loài để Strength = 0). Sức từng loài nằm trong FishDatabase.
        static readonly float[] DefaultStrength = { 40f, 60f, 90f, 140f, 200f };

        /// Loài cá mập săn bằng lao: 0 thường, 1 đầu búa, 2 trắng lớn.
        public static FishSpecies HuntedShark(int kind) { if (all == null) Build(); return all[huntIds[Mathf.Clamp(kind, 0, huntIds.Length - 1)]]; }

        static FishSpecies Hunt(string name, Rarity r, float min, float max, float kgAtMax, int price, FishArt.Shape shape)
        {
            var s = Make(name, r, 0f, min, max, kgAtMax, 1f, 0, 0f, shape, true);
            s.HuntPrice = price;
            return s;
        }

        static FishSpecies Z(int zone, string info, FishSpecies s)
        {
            s.Zone = zone;
            s.Info = info;
            return s;
        }

        /// Các loài của một vùng (theo thứ tự trong bảng) – dùng cho album.
        public static List<FishSpecies> InZone(int zone)
        {
            var r = new List<FishSpecies>();
            foreach (var s in All) if (s.Zone == zone) r.Add(s);
            return r;
        }

        static FishSpecies Make(string name, Rarity r, float w, float min, float max, float kgAtMax, float window,
                                int minPrice, float perKg, FishArt.Shape shape, bool giant = false)
        {
            return new FishSpecies
            {
                Name = name, Rarity = r, Weight = w, MinCm = min, MaxCm = max, KgAtMax = kgAtMax, BiteWindow = window,
                MinPrice = minPrice, PricePerKg = perKg, Shape = shape, Giant = giant
            };
        }

        /// luck: cấp May mắn của cần câu (0..10) – tăng tỉ lệ cá hiếm và cá nặng.
        /// giantBoost: hệ số nhân tỉ lệ cá khổng lồ (vùng nước sâu như nhà bè).
        /// zone: vùng biển (0 = bờ, bến, nước nông) – mỗi vùng có bộ cá riêng.
        /// onlyRarity ≥ 0: chỉ chọn trong các loài có độ hiếm đó (vùng không có loài nào như vậy thì chọn như thường).
        /// Bảo đảm cá lớn: mỗi lần trượt (cá dưới Sử thi) +1% tỉ lệ Sử thi và +1% Huyền thoại; trượt đủ PityGuarantee lần thì 50/50.
        public const float PityStep = 0.01f;
        public const int PityGuarantee = 15;

        /// pity: số lần trượt liên tiếp (Progress.PityCount). Chọn độ hiếm trước (tỉ lệ gốc của vùng + bảo đảm), rồi chọn loài.
        public static Catch Roll(string place, float luck, float giantBoost = 1f, int zone = 0, int onlyRarity = -1, int pity = 0)
        {
            float boost = 1f + 0.08f * luck;
            if (onlyRarity < 0 && pity > 0) onlyRarity = PityRarity(zone, boost, giantBoost, pity);
            float total = 0;
            FishSpecies sp = null;
            bool any = false;
            if (onlyRarity >= 0) foreach (var s in All) if (s.Zone == zone && !s.Hunted && (int)s.Rarity == onlyRarity) any = true;
            if (!any) onlyRarity = -1;
            foreach (var s in All)
                if (s.Zone == zone && !s.Hunted && (onlyRarity < 0 || (int)s.Rarity == onlyRarity)) { total += RollWeight(s, boost, giantBoost); if (sp == null) sp = s; }
            float pick = Random.value * total;
            foreach (var s in All)
            {
                if (s.Hunted || s.Zone != zone) continue;   // cá mập săn không câu được; chỉ cá của vùng này
                if (onlyRarity >= 0 && (int)s.Rarity != onlyRarity) continue;
                pick -= RollWeight(s, boost, giantBoost);
                if (pick <= 0) { sp = s; break; }
            }
            float t = Mathf.Pow(Random.value, 1.7f - 0.08f * luck);   // cấp 0: cá nhỏ hay gặp; cấp 10: nghiêng về cá to
            int cm = Mathf.RoundToInt(Mathf.Lerp(sp.MinCm, sp.MaxCm, t));
            return Make(sp, cm, place, t > 0.85f, Random.Range(0.92f, 1.08f));
        }

        static int PityRarity(int zone, float boost, float giantBoost, int pity)
        {
            var rw = new float[5];
            foreach (var s in All) if (s.Zone == zone && !s.Hunted) rw[(int)s.Rarity] += RollWeight(s, boost, giantBoost);
            float tot = rw[0] + rw[1] + rw[2] + rw[3] + rw[4];
            if (tot <= 0f) return -1;
            bool hasE = rw[3] > 0f, hasL = rw[4] > 0f;
            if (!hasE && !hasL) return -1;
            float pE, pL;
            if (pity >= PityGuarantee) { pE = hasE ? (hasL ? 0.5f : 1f) : 0f; pL = hasL ? 1f - pE : 0f; }
            else
            {
                pE = hasE ? Mathf.Min(1f, rw[3] / tot + PityStep * pity) : 0f;
                pL = hasL ? Mathf.Min(1f - pE, rw[4] / tot + PityStep * pity) : 0f;
            }
            float u = Random.value;
            if (u < pE) return (int)Rarity.Epic;
            if (u < pE + pL) return (int)Rarity.Legendary;
            // còn lại: Thường / Không phổ biến / Hiếm theo đúng tỉ lệ gốc giữa chúng
            float low = rw[0] + rw[1] + rw[2];
            if (low <= 0f) return hasL ? (int)Rarity.Legendary : (int)Rarity.Epic;
            float v = Random.value * low;
            for (int r = 0; r < 3; r++) { v -= rw[r]; if (v <= 0f && rw[r] > 0f) return r; }
            return 0;
        }

        static float RollWeight(FishSpecies s, float boost, float giantBoost) =>
            s.Weight * Mathf.Pow(boost, (int)s.Rarity) * (s.Giant ? giantBoost : 1f);

        /// "Sức" của con cá: sức loài theo cỡ (FightStyle.FishPower). So với Progress.RodPower.
        public static float Power(Catch k) => FightStyle.FishPower(k);

        public static Catch Make(FishSpecies sp, int cm, string place, bool big, float kgJitter = 1f)
        {
            float ratio = cm / sp.MaxCm;
            return new Catch
            {
                Species = sp, Cm = cm, Place = place, Big = big,
                Kg = sp.KgAtMax * ratio * ratio * ratio * kgJitter   // nặng theo lập phương chiều dài
            };
        }

        public static int Price(Catch k)
        {
            if (k.Species.Hunted)
            {
                // cá mập săn: giá theo loài, con to đắt hơn (±20%)
                float t = Mathf.InverseLerp(k.Species.MinCm, k.Species.MaxCm, k.Cm);
                return Mathf.RoundToInt(k.Species.HuntPrice * (0.8f + 0.4f * t) / 10f) * 10;
            }
            float p = k.Species.MinPrice + k.Species.PricePerKg * k.Kg;
            if (k.Big) p *= 1.2f;
            return Mathf.Max(1, Mathf.RoundToInt(p));
        }

        // ---------------- hình ảnh theo kích thước ----------------
        /// Chiều dài hiển thị (pixel) theo cm thật – nén lại để cá nhỏ vẫn nhìn rõ, cá khủng thì thật sự khủng.
        public static int DisplayLength(float cm) => Mathf.Clamp(Mathf.RoundToInt(4.2f * Mathf.Pow(cm, 0.45f)), 10, 80);

        static readonly Dictionary<long, FishSprite> sized = new Dictionary<long, FishSprite>();
        static readonly Dictionary<long, PixelCanvas> icons = new Dictionary<long, PixelCanvas>();

        public static FishSprite Sized(FishSpecies sp, int cm)
        {
            int L = DisplayLength(cm);
            long key = sp.Id * 1000L + L;
            if (sized.TryGetValue(key, out var f)) return f;
            // hình đã xuất ra PNG (3 cỡ mỗi loài): lấy cỡ gần nhất; chưa xuất thì vẽ như cũ
            if (FishSpriteAsset.TryGet(sp.Id, L, out f)) { sized[key] = f; return f; }
            var c = sp.Shape(L, out var glow);
            f = new FishSprite
            {
                Sprite = c.ToSprite(c.W / 2f, c.H / 2f),
                Glow = glow != null ? glow.ToSprite(glow.W / 2f, glow.H / 2f) : null,
                W = c.W, H = c.H
            };
            sized[key] = f;
            return f;
        }

        /// Hình cá thu nhỏ vừa khung maxW x maxH (dùng cho ô balo, thẻ, cửa hàng).
        public static PixelCanvas Icon(FishSpecies sp, int maxW, int maxH)
        {
            long key = sp.Id * 1000000L + maxW * 1000L + maxH;
            if (icons.TryGetValue(key, out var c)) return c;
            int L = DisplayLength((sp.MinCm + sp.MaxCm) * 0.5f);
            c = sp.Shape(L, out _);
            while (L > 8 && (c.W > maxW || c.H > maxH))
            {
                L--;
                c = sp.Shape(L, out _);
            }
            icons[key] = c;
            return c;
        }

        // ---------------- chữ ----------------
        /// "350 g" nếu dưới 1 kg, ngược lại "3,2 kg" / "412 kg".
        public static string WeightText(float kg)
        {
            if (kg < 1f) return Mathf.Max(10, Mathf.RoundToInt(kg * 100f) * 10) + " g";
            if (kg >= 100f) return Mathf.RoundToInt(kg) + " kg";
            return kg.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " kg";
        }

        public static string LengthText(int cm)
        {
            if (cm < 100) return cm + " cm";
            return (cm / 100f).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " m";
        }

        public static Color32 RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return C(112, 222, 120);
                case Rarity.Rare: return C(92, 170, 255);
                case Rarity.Epic: return C(204, 116, 255);
                case Rarity.Legendary: return C(255, 204, 64);
                default: return C(206, 210, 222);
            }
        }

        public static string RarityName(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return "Khá hiếm";
                case Rarity.Rare: return "Hiếm";
                case Rarity.Epic: return "Cực hiếm";
                case Rarity.Legendary: return "Huyền thoại";
                default: return "Thường";
            }
        }
    }
}
