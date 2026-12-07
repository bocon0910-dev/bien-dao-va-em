using UnityEngine;

namespace Beach
{
    /// Hình ngoài khơi đã xuất ra PNG (menu BienDao/Dựng lại (đã chạy)/Xuất hình ngoài khơi): kỳ quan (bộ xương, xác tàu, xoáy nước…) ở
    /// Assets/Resources/Offshore/Wonders.asset và đảo hải đăng ở Assets/Resources/Offshore/Lighthouse.asset (PNG: Assets/Art/Offshore).
    /// Chưa xuất thì game tạm vẽ bằng code.
    public class OffshoreArtAsset : ScriptableObject
    {
        [Header("Kỳ quan (Wonders.asset)")]
        [Tooltip("Các mảnh bộ xương Mosasaurus (ô 256×256 đã cắt viền trống).")] public Sprite[] boneTiles;
        [Tooltip("Vị trí góc trên-trái từng mảnh trên bản đồ (px, y xuống), cùng thứ tự boneTiles.")] public Vector2Int[] bonePos;
        public Sprite wreck, chestClosedA, chestClosedB, chestOpen;
        [Tooltip("Xoáy nước 8 khung.")] public Sprite[] whirl;
        [Tooltip("Vòng sóng báo trước xoáy: 6 khung.")] public Sprite[] whirlWarn;
        [Tooltip("Vòng vàng quanh rương: 8 khung.")] public Sprite[] treasureRing;
        [Tooltip("Biểu tượng rương ở mép màn hình: 4 khung.")] public Sprite[] chestIcon;

        [Header("Đảo hải đăng (Lighthouse.asset)")]
        public Sprite isleGround, tower;
        [Tooltip("Lão Khải: 3 khung.")] public Sprite[] khai;
        [Tooltip("Lửa trại: 3 khung.")] public Sprite[] campfire;
        [Tooltip("Biểu tượng hải đăng ở mép màn hình: 4 khung.")] public Sprite[] lighthouseIcon;
        [Tooltip("Khuôn đèn lửa trại.")] public Sprite fireCookie;

        static OffshoreArtAsset wonders, isle;
        static bool lookedW, lookedI;

        /// Kỳ quan; null nếu chưa xuất đủ (khi đó dùng code vẽ).
        public static OffshoreArtAsset Wonders
        {
            get
            {
                if (!lookedW)
                {
                    wonders = Resources.Load<OffshoreArtAsset>("Offshore/Wonders"); lookedW = true;
                    if (wonders != null && !wonders.WondersOk()) wonders = null;
                }
                return wonders;
            }
        }

        /// Đảo hải đăng; null nếu chưa xuất đủ.
        public static OffshoreArtAsset Isle
        {
            get
            {
                if (!lookedI)
                {
                    isle = Resources.Load<OffshoreArtAsset>("Offshore/Lighthouse"); lookedI = true;
                    if (isle != null && !isle.IsleOk()) isle = null;
                }
                return isle;
            }
        }

        static bool Full(Sprite[] a, int n)
        {
            if (a == null || a.Length != n) return false;
            foreach (var s in a) if (s == null) return false;
            return true;
        }

        bool WondersOk() => Full(boneTiles, boneTiles != null ? boneTiles.Length : 0) && bonePos != null && bonePos.Length == boneTiles.Length
                            && wreck != null && chestClosedA != null && chestClosedB != null && chestOpen != null
                            && Full(whirl, 8) && Full(whirlWarn, 6) && Full(treasureRing, 8) && Full(chestIcon, BeachArt.IconFrames);

        bool IsleOk() => isleGround != null && tower != null && Full(khai, 3) && Full(campfire, 3)
                         && Full(lighthouseIcon, BeachArt.LighthouseIconFrames) && fireCookie != null;
    }
}
