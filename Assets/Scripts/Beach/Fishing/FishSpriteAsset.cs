using System;
using UnityEngine;

namespace Beach.Fishing
{
    /// Hình cá đã xuất ra PNG (Assets/Art/Fish/*.png): mỗi loài 3 cỡ – nhỏ, vừa, lớn (+ hình sáng/glow nếu có).
    /// Tạo bằng menu BienDao/Dựng lại (đã chạy)/Xuất hình cá (3 cỡ mỗi loài). Chỉ số = Id loài. Game chọn cỡ có chiều dài gần nhất.
    public class FishSpriteAsset : ScriptableObject
    {
        public const int Sizes = 3;

        [Serializable]
        public class Entry
        {
            public string name;
            /// Chiều dài hiển thị (px) của 3 cỡ: tại MinCm, giữa, MaxCm.
            public int[] lengths = new int[Sizes];
            public Sprite[] body = new Sprite[Sizes];
            /// Có thể null (loài không có glow).
            public Sprite[] glow = new Sprite[Sizes];
        }

        public Entry[] species = new Entry[0];

        static FishSpriteAsset inst;
        static bool tried;

        /// Tải lười (không gọi từ khởi tạo field của MonoBehaviour). null nếu chưa xuất.
        public static FishSpriteAsset Instance
        {
            get
            {
                if (!tried) { tried = true; inst = Resources.Load<FishSpriteAsset>("Fishing/FishSprites"); }
                return inst;
            }
        }

        /// Cỡ gần nhất với chiều dài L (px). false = chưa có hình xuất cho loài này (dùng cách vẽ cũ).
        public static bool TryGet(int speciesId, int L, out FishSprite fs)
        {
            fs = default;
            var a = Instance;
            if (a == null || speciesId < 0 || speciesId >= a.species.Length) return false;
            var e = a.species[speciesId];
            if (e == null || e.body == null || e.lengths == null) return false;
            int best = -1, bestD = int.MaxValue;
            for (int i = 0; i < Sizes && i < e.body.Length && i < e.lengths.Length; i++)
            {
                if (e.body[i] == null) continue;
                int d = Mathf.Abs(e.lengths[i] - L);
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return false;
            var s = e.body[best];
            fs = new FishSprite
            {
                Sprite = s,
                Glow = e.glow != null && best < e.glow.Length ? e.glow[best] : null,
                W = Mathf.RoundToInt(s.rect.width), H = Mathf.RoundToInt(s.rect.height)
            };
            return true;
        }
    }
}
