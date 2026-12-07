using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Một bảng giao diện trên Canvas (balo, bán cá, hộp xác nhận…): lớp tối phía sau + thân bảng trượt nhẹ lên khi mở
    /// (giống bảng cũ: 0,12 giây, chậm dần). Lúc chưa Play bảng hiện sẵn để chỉnh tay; lúc chơi bắt đầu ẨN.
    /// Ẩn = CanvasGroup trong suốt + không nhận chạm (GameObject vẫn bật).
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public class UiPanel : MonoBehaviour
    {
        [Tooltip("Thân bảng (khung + nội dung) – trượt khi mở.")]
        public RectTransform body;
        [Tooltip("Lớp tối phủ phía sau (tuỳ chọn).")]
        public Image dim;
        [Range(0f, 1f)] public float dimAlpha = 0.55f;
        [Tooltip("Thời gian hiện ra (giây).")] public float openTime = 0.12f;
        [Tooltip("Khoảng trượt lên lúc mở (px).")] public float slide = 8f;
        [Tooltip("Hiện bảng này trong Scene / Game view khi CHƯA Play (để xem và chỉnh tay). Lúc chơi luôn bắt đầu ẩn.")]
        public bool previewInEditor = true;

        CanvasGroup group;
        Vector2 home;
        float t;
        bool shown, ready;

        public bool Shown => shown;
        /// Bảng vừa mở chưa tới chừng này giây (chặn cú chạm mở bảng lỡ bấm luôn nút bên trong).
        public bool JustOpened(float s = 0.05f) => shown && t < s;

        void Awake() => Init();

        void Init()
        {
            if (ready) return;
            ready = true;
            group = GetComponent<CanvasGroup>();
            if (body != null) home = body.anchoredPosition;
            if (Application.isPlaying) Hide();
        }

        public void Show()
        {
            Init();
            shown = true;
            t = 0f;
            group.alpha = 1f; group.interactable = true; group.blocksRaycasts = true;
            Apply();
        }

        public void Hide()
        {
            Init();
            shown = false;
            group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
            if (body != null) body.anchoredPosition = home;
        }

        void Update()
        {
            if (!Application.isPlaying)
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                float a = previewInEditor ? 1f : 0f;
                if (group.alpha != a) group.alpha = a;
                return;
            }
            if (!shown) return;
            t += Time.unscaledDeltaTime;
            Apply();
        }

        void Apply()
        {
            float k = openTime > 0f ? Mathf.Clamp01(t / openTime) : 1f;
            if (body != null) body.anchoredPosition = home - new Vector2(0f, Mathf.Round((1 - k) * (1 - k) * slide));
            if (dim != null) { var c = dim.color; c.a = dimAlpha * k; dim.color = c; }
        }
    }
}
