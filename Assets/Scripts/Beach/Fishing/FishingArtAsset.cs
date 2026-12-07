using UnityEngine;

namespace Beach.Fishing
{
    /// Hình câu cá đã xuất ra PNG (menu BienDao/Dựng lại (đã chạy)/Xuất hình câu cá) – Assets/Art/Fishing. Sửa tay PNG thoải mái,
    /// bấm xuất lại sẽ GHI ĐÈ. Thiếu file / thiếu tư thế → báo lỗi, không vẽ thay thế.
    public class FishingArtAsset : ScriptableObject
    {
        [Tooltip("Tư thế câu: [hướng * 6 + tư thế]. Hướng: Xuống, Lên, Phải, Trái. Tư thế: Hold, Windup, Pull1, Pull2, Lift1, Lift2 (theo BeachArt.Pose).")]
        public Sprite[] poses;
        public Sprite bobber, bobberGlow;
        [Tooltip("Bong bóng chờ cá: 1 / 2 / 3 chấm.")] public Sprite[] bubbleDots;
        [Tooltip("Bong bóng \"!\" cá cắn: thường / nháy.")] public Sprite alert, alertFlash;
        [Tooltip("Icon cần câu trên đầu: thường / sáng.")] public Sprite rodBadge, rodBadgeGlow;
        public Sprite[] sparkle;
        [Tooltip("Mặt cá khi kéo: đang giận / đang mệt ngủ.")] public Sprite[] moodAngry, moodSleep;
        [Tooltip("Gợn tròn chỗ chạm màn hình.")] public Sprite[] tapRipple;
        [Tooltip("Khuôn đèn phao (đỏ) và đèn rọi khi khoe cá.")] public Sprite bobberLightCookie, showLightCookie;

        static readonly AssetLink.Slot<FishingController, FishingArtAsset> slot = new AssetLink.Slot<FishingController, FishingArtAsset>(
            o => o.FishingArt, "Systems/Fishing → Fishing Art", AssetLink.EditorFile<FishingArtAsset>("Assets/Resources/Fishing/FishingArt.asset"));
        /// File đang gán ở Systems/Fishing → Fishing Art (null = ô trống, đã báo lỗi).
        public static FishingArtAsset Get => slot.Value;

        public Sprite[,] Poses()
        {
            var r = new Sprite[4, 6];
            for (int d = 0; d < 4; d++) for (int p = 0; p < 6; p++) r[d, p] = poses[d * 6 + p];
            return r;
        }

        /// Tư thế câu từ file đã xuất; thiếu → lỗi đỏ ghi rõ ô cần gán, trả null.
        public static Sprite[,] LoadPoses()
        {
            var g = Get;
            if (g == null) return null;                                   // Get đã báo ô trống
            if (g.poses == null || g.poses.Length != 24) { AssetLink.Missing("Systems/Fishing → Fishing Art → Poses (cần đủ 24 hình: 4 hướng × 6 tư thế)"); return null; }
            return g.Poses();
        }
    }
}
