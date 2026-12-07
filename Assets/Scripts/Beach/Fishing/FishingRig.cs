using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Beach.Fishing
{
    /// <summary>
    /// Ô tham chiếu tới các object hình của bộ câu cá (phao, cá, dây, vòng kéo, gợn chạm, lấp lánh, đèn...).
    /// Menu BienDao/Đưa vào scene/Bộ câu cá tạo sẵn chúng: phần ở thế giới nằm dưới World/FishingRig,
    /// phần bám camera nằm dưới Main Camera/FishingHud. FishingController chỉ ĐIỀU KHIỂN (bật/tắt, vị trí, khung hình).
    /// Ô nào còn trống thì FishingController tự dựng cả bộ bằng code như cũ (fallback).
    /// </summary>
    public class FishingRig : MonoBehaviour
    {
        [Header("Trên đầu nhân vật")]
        [Tooltip("Icon cần câu trên đầu khi đứng sát mép nước.")] public SpriteRenderer badge;
        [Tooltip("Bong bóng (...) chờ cá / (!) cá cắn.")] public SpriteRenderer bubble;
        [Tooltip("Chữ nổi (chỉ dùng khi chưa có thẻ trên Canvas).")] public SpriteRenderer floatText;

        [Header("Phao và cá")]
        [Tooltip("Phao câu.")] public SpriteRenderer bobber;
        [Tooltip("Vầng sáng của phao.")] public SpriteRenderer bobberGlow;
        [Tooltip("Bóng cá dưới nước khi cá đã cắn câu.")] public SpriteRenderer fishShadow;
        [Tooltip("Con cá bay lên / giơ khoe.")] public SpriteRenderer caughtFish;
        [Tooltip("Vầng sáng của con cá (cá hiếm).")] public SpriteRenderer caughtFishGlow;
        [Tooltip("Lấp lánh quanh cá khoe (14 cái, dùng vòng tròn).")] public SpriteRenderer[] sparkles;

        [Header("Hình vẽ động (object có sẵn, texture gán lúc chạy)")]
        [Tooltip("Cần + dây câu. Hình vẽ lại mỗi khung vào texture động, nên sprite do code gán lúc chạy; object/renderer thì có sẵn ở đây.")]
        public SpriteRenderer rodAndLine;
        [Tooltip("Thanh vòng cung kéo cá. Cũng là texture động vẽ lại ~30 lần/giây; renderer có sẵn ở đây.")]
        public SpriteRenderer fightArc;
        [Tooltip("Icon tâm trạng cá (giận / ngủ) trên đỉnh thanh vòng cung.")] public SpriteRenderer fightMood;

        [Header("Ánh sáng")]
        [Tooltip("Đèn đỏ quanh phao.")] public Light2D bobberLight;
        [Tooltip("Đèn rọi khi khoe cá.")] public Light2D catchSpotlight;

        [Header("Bám camera (Main Camera/FishingHud)")]
        [Tooltip("Dòng nhắc 'Chạm hoặc giữ để kéo!'.")] public SpriteRenderer tapHint;
        [Tooltip("Gợn tròn chỗ chạm màn hình (6 cái, dùng vòng tròn).")] public SpriteRenderer[] tapRipples;
        [Tooltip("Thẻ thông tin cá khi khoe.")] public SpriteRenderer catchCard;

        /// Đủ mọi ô chưa? Thiếu 1 ô là controller bỏ rig và dùng fallback.
        public bool IsComplete(int sparkleCount, int rippleCount)
        {
            if (badge == null || bubble == null || floatText == null || bobber == null || bobberGlow == null || fishShadow == null
                || caughtFish == null || caughtFishGlow == null || rodAndLine == null || fightArc == null || fightMood == null
                || bobberLight == null || catchSpotlight == null || tapHint == null || catchCard == null) return false;
            return AllSet(sparkles, sparkleCount) && AllSet(tapRipples, rippleCount);
        }

        static bool AllSet(SpriteRenderer[] a, int n)
        {
            if (a == null || a.Length < n) return false;
            for (int i = 0; i < n; i++) if (a[i] == null) return false;
            return true;
        }
    }
}
