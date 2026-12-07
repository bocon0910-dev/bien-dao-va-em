using UnityEngine;
using Beach.Pixel;

namespace Beach.Fishing
{
    /// "Xem thử" thanh kéo cá ngay trong Scene view, không cần Play: kéo các thanh trượt trong Inspector để thấy
    /// thanh hiện ra thế nào (vạch trắng, vùng xanh, cục phình đỏ, cá mệt…). Vùng xanh lấy theo FightTuning + độ hiếm
    /// → chỉnh FightTuning là thấy ngay. Chỉ để xem: tự tắt khi Play (game vẽ thanh thật trên đầu nhân vật).
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class FightArcPreview : MonoBehaviour
    {
        [Header("Lấy độ rộng vùng xanh từ thông số kéo cá")]
        public FightTuning tuning;
        public Rarity rarity = Rarity.Common;
        [Tooltip("Bỏ tick để tự chỉnh độ rộng vùng xanh bằng thanh bên dưới.")]
        public bool useTuningGreen = true;

        [Header("Trạng thái giả lập")]
        [Range(0f, 1f)] public float marker = 0.5f;
        [Range(0.05f, 0.6f)] public float green = 0.3f;
        [Range(0.2f, 0.8f)] public float greenCenter = 0.5f;
        [Tooltip("Thanh thời gian (vòng trong): 0 sổng · 1 được cá.")]
        [Range(0f, 1f)] public float progress = 0.5f;
        [Tooltip("Vị trí các cục phình đỏ (0..1).")]
        public float[] bulges = { 0.15f };
        [Range(0f, 1f)] public float hitGlow;
        [Tooltip("Cá mệt: viền dịu xanh.")]
        [Range(0f, 1f)] public float calm;
        public bool streak;
        public bool blink;
        [Tooltip("-1 tắt · 0..3 mũi tên \"chạm\" · 4..7 mũi tên \"thả\" (màn hướng dẫn).")]
        [Range(-1, 7)] public int guide = -1;

        PixelCanvas canvas;
        Texture2D tex;
        SpriteRenderer sr;

        void OnEnable()
        {
            if (Application.isPlaying) { GetComponent<SpriteRenderer>().enabled = false; return; }
            sr = GetComponent<SpriteRenderer>();
            canvas = new PixelCanvas(FishArt.ArcW, FishArt.ArcH);
            tex = PixelCanvas.NewTexture(FishArt.ArcW, FishArt.ArcH);
            tex.hideFlags = HideFlags.DontSave;
            var s = PixelCanvas.MakeSprite(tex, FishArt.ArcW / 2f, FishArt.ArcH / 2f);
            s.hideFlags = HideFlags.DontSave;
            sr.sprite = s;
            Redraw();
        }

        void OnDisable()
        {
            if (sr != null && !Application.isPlaying) sr.sprite = null;
            if (tex != null) DestroyImmediate(tex);
        }

        void OnValidate() { if (!Application.isPlaying && tex != null) Redraw(); }

        public void Redraw()
        {
            if (canvas == null || tex == null) return;
            float g = useTuningGreen && tuning != null ? tuning.For(rarity).greenWidth : green;
            if (useTuningGreen && tuning != null) green = g;
            bool inGreen = Mathf.Abs(marker - greenCenter) <= g / 2f;
            var b = bulges ?? new float[0];
            FishArt.DrawFightArc(canvas, marker, g, progress, inGreen, progress < 0.2f ? -1 : 0, blink, streak, b, b.Length, hitGlow, calm, guide, greenCenter);
            tex.SetPixels32(canvas.Px);
            tex.Apply(false);
        }
    }
}
