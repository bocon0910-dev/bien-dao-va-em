using UnityEngine;

namespace Beach
{
    /// Hình thú dữ đã xuất ra PNG (menu BienDao/Dựng lại (đã chạy)/Xuất hình thú dữ). Hai loại file cùng kiểu này:
    ///  - Resources/Predators/Kind0..5 : mỗi loài MỘT tấm atlas PNG (Assets/Art/Predators/Kinds/KindN.png) – bơi, nổi, cắn, xác, (orca) nhảy vọt. Game tải theo loài khi cần.
    ///  - Resources/Predators/Common  : lao găm/bay, thanh máu, mũi tên chỉ hướng, dây kéo xác, phao tiêu, khuôn đèn phao.
    /// Chưa xuất thì game tạm vẽ bằng code.
    public class PredatorArtAsset : ScriptableObject
    {
        [Header("Theo loài (Kind0..5)")]
        [Tooltip("Bóng bơi chìm: [(tilt+1) * 4 + khung].")] public Sprite[] swim;
        [Tooltip("Thân nổi cắt mặt nước: [(tilt+1) * 2 + khung].")] public Sprite[] surf;
        [Tooltip("Ngóc lên cắn: 2 khung.")] public Sprite[] bite;
        [Tooltip("Ngóc lên cắn (thấp 0.6): 2 khung.")] public Sprite[] biteLow;
        [Tooltip("Xác nổi ngửa bụng: [tilt+1].")] public Sprite[] carcass;
        [Tooltip("Orca nhảy vọt: 4 khung (chỉ Kind5).")] public Sprite[] breach;

        [Header("Chung (Common)")]
        [Tooltip("Lao đang bay: 16 hướng.")] public Sprite[] harpoonFly;
        [Tooltip("Lao găm trên lưng: [0] nghiêng trái, [1] nghiêng phải.")] public Sprite[] harpoonStuck;
        [Tooltip("Thanh máu cá mập: 11 nấc.")] public Sprite[] hpBar;
        [Tooltip("Mũi tên chỉ hướng: [màu (0 vàng, 1 đỏ) * 8 + hướng].")] public Sprite[] arrows;
        public Sprite ropeDot;
        [Tooltip("Phao tiêu: [0 đỏ, 1 xanh].")] public Sprite[] buoyBody, buoyLamp;
        public Sprite buoyLightCookie;

        static readonly PredatorArtAsset[] kinds = new PredatorArtAsset[8];
        static readonly bool[] lookedK = new bool[8];
        static PredatorArtAsset common;
        static bool lookedC;

        /// Hình của loài `k` (null nếu chưa xuất hoặc thiếu).
        public static PredatorArtAsset Kind(int k)
        {
            if (k < 0 || k >= kinds.Length) return null;
            if (!lookedK[k])
            {
                lookedK[k] = true;
                var a = Resources.Load<PredatorArtAsset>("Predators/Kind" + k);
                if (a != null && a.swim != null && a.swim.Length == 3 * BeachArt.PredSwimFrames && a.surf != null && a.surf.Length == 3 * BeachArt.PredSurfaceFrames
                    && a.bite != null && a.bite.Length == BeachArt.PredBiteFrames && a.biteLow != null && a.biteLow.Length == BeachArt.PredBiteFrames
                    && a.carcass != null && a.carcass.Length == 3 && (k != 5 || (a.breach != null && a.breach.Length == BeachArt.PredBreachFrames)))
                    kinds[k] = a;
            }
            return kinds[k];
        }

        /// Hình dùng chung (null nếu chưa xuất hoặc thiếu).
        public static PredatorArtAsset Common
        {
            get
            {
                if (!lookedC)
                {
                    lookedC = true;
                    var a = Resources.Load<PredatorArtAsset>("Predators/Common");
                    if (a != null && a.harpoonFly != null && a.harpoonFly.Length == BeachArt.HarpoonDirs && a.harpoonStuck != null && a.harpoonStuck.Length == 2
                        && a.hpBar != null && a.hpBar.Length == 11 && a.arrows != null && a.arrows.Length == 16 && a.ropeDot != null
                        && a.buoyBody != null && a.buoyBody.Length == 2 && a.buoyLamp != null && a.buoyLamp.Length == 2 && a.buoyLightCookie != null)
                        common = a;
                }
                return common;
            }
        }

        public Sprite[,] Swim() => To2D(swim, 3, BeachArt.PredSwimFrames);
        public Sprite[,] Surf() => To2D(surf, 3, BeachArt.PredSurfaceFrames);

        static Sprite[,] To2D(Sprite[] a, int n, int m)
        {
            var r = new Sprite[n, m];
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = a[i * m + j];
            return r;
        }
    }
}
