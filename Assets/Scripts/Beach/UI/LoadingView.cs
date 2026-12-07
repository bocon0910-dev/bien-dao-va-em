using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Màn loading trên Canvas riêng ("LoadingCanvas"): nền, cảnh đêm (đổi khung theo bước), tên game, thanh tải, chữ.
    /// LoadingScreen (logic các bước Loading → Bite → Pull → Lift → Tap → Fade) tìm component này và điều khiển.
    /// Lúc chơi: tự tắt cho tới khi LoadingScreen gọi Begin(); chưa Play: ẩn (alpha 0) trừ khi bật previewInEditor.
    [ExecuteAlways]
    public class LoadingView : MonoBehaviour
    {
        public enum Kind { Idle, Bite, Pull, Lift }

        [Header("Hình + vật thể")]
        public LoadingArtAsset art;
        public CanvasGroup group;
        public Image scene, barBack, barFill;
        public PixelText title, hint, fishLabel, tapText;

        [Header("Thanh tải")]
        [Tooltip("Bề ngang ruột thanh tải (px) khi đầy.")] public int barWidth = 80;

        [Header("Thời gian (giây)")]
        public float minSeconds = 5f;
        public float fadeSeconds = 0.35f;
        public float idleFrame = 0.32f, biteFrame = 0.12f, biteTime = 0.9f, pullFrame = 0.15f, pullTime = 1.3f, liftFrame = 0.25f, liftTime = 0.7f;
        [Tooltip("Chữ \"Bấm để tiếp tục\": chu kỳ nhấp nháy và thời gian hiện trong chu kỳ.")]
        public float tapBlinkPeriod = 1.1f, tapBlinkOn = 0.72f;

        [Header("Xem thử")]
        [Tooltip("Hiện màn loading trong Game view khi chưa Play (mặc định ẩn để khỏi che các màn khác).")]
        public bool previewInEditor;

        int fishIndex;

        void Awake() { if (Application.isPlaying) gameObject.SetActive(false); }   // chờ LoadingScreen.Begin()
        void OnEnable() => ApplyPreview();
        void OnValidate() => ApplyPreview();
        void Update() { if (!Application.isPlaying) ApplyPreview(); }

        void ApplyPreview()
        {
            if (Application.isPlaying || group == null) return;
            group.alpha = previewInEditor ? 1f : 0f;
        }

        /// Hiện màn loading, chọn ngẫu nhiên một con cá lớn. Trả về false nếu chưa có hình (khi đó dùng cách vẽ cũ).
        public bool Begin()
        {
            if (art == null) { AssetLink.Missing("LoadingCanvas → Art"); return false; }
            if (art == null || art.idle == null || art.idle.Length == 0 || art.fish == null || art.fish.Length == 0) return false;
            gameObject.SetActive(true);
            if (group != null) group.alpha = 1f;
            fishIndex = Random.Range(0, art.fish.Length);
            fishLabel.Set(art.fish[fishIndex].label ?? "");
            SetFrame(Kind.Idle, 0);
            SetProgress(0f);
            ShowRows(true, false, false);
            return true;
        }

        public int FrameCount(Kind k)
        {
            if (art == null) return 1;
            Sprite[] a = Frames(k);
            return a == null || a.Length == 0 ? 1 : a.Length;
        }

        Sprite[] Frames(Kind k)
        {
            switch (k)
            {
                case Kind.Idle: return art.idle;
                case Kind.Bite: return art.bite;
                case Kind.Pull: return art.pull;
                default: return art.fish[Mathf.Clamp(fishIndex, 0, art.fish.Length - 1)].lift;
            }
        }

        public void SetFrame(Kind k, int i)
        {
            var a = Frames(k);
            if (a == null || a.Length == 0 || scene == null) return;
            scene.sprite = a[Mathf.Abs(i) % a.Length];
        }

        /// 0..1.
        public void SetProgress(float p)
        {
            if (barFill == null) return;
            float w = Mathf.Round(barWidth * Mathf.Clamp01(p));
            var r = barFill.rectTransform;
            r.sizeDelta = new Vector2(w, r.sizeDelta.y);
            barFill.enabled = barBack != null && barBack.enabled && w > 0;
        }

        /// Mỗi bước chỉ hiện đúng các dòng của bước đó.
        public void ShowRows(bool loading, bool fish, bool tap)
        {
            if (barBack != null) barBack.enabled = loading;
            if (barFill != null) barFill.enabled = loading;
            Row(hint, loading);
            Row(fishLabel, fish);
            Row(tapText, tap);
        }

        public void SetTapVisible(bool on) => Row(tapText, on);

        static void Row(PixelText t, bool on)
        {
            if (t != null) t.GetComponent<TMPro.TMP_Text>().enabled = on;
        }

        public void SetAlpha(float a) { if (group != null) group.alpha = a; }

        public void End() => gameObject.SetActive(false);

        [ContextMenu("Xem thử – đang tải")]
        void PreviewLoading()
        {
            if (Application.isPlaying) return;
            if (art == null) { Debug.LogWarning("[BienDao] LoadingCanvas → ô Art đang trống – kéo file LoadingArt vào."); return; }
            previewInEditor = true;
            fishIndex = 0;
            if (art != null && art.idle != null && art.idle.Length > 0) SetFrame(Kind.Idle, 0);
            SetProgress(0.6f);
            ShowRows(true, false, false);
            ApplyPreview();
        }

        [ContextMenu("Xem thử – giơ cá")]
        void PreviewLift()
        {
            if (Application.isPlaying) return;
            if (art == null) { Debug.LogWarning("[BienDao] LoadingCanvas → ô Art đang trống – kéo file LoadingArt vào."); return; }
            previewInEditor = true;
            fishIndex = 0;
            if (art != null && art.fish != null && art.fish.Length > 0)
            {
                fishLabel.Set(art.fish[0].label ?? "");
                SetFrame(Kind.Lift, 0);
            }
            ShowRows(false, true, true);
            ApplyPreview();
        }
    }
}
