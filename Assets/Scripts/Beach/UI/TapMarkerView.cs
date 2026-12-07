using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Dấu chạm / đường đi của TapMove, dựng sẵn trong scene:
    ///  - Thế giới (SpriteRenderer, hình PNG đã nướng): vòng đích nở ra mờ dần (7 khung), chấm giữa, 40 chấm đường đi.
    ///  - Giao diện (Canvas): nút vuông "Về bờ" (cột phải, dưới nút album) và dòng "Đang về bờ" + 3 chấm nhảy ở đầu màn hình.
    /// TapMove (logic) chọn khung / vị trí / bật tắt mỗi khung hình; ở đây chỉ chứa các đối tượng + thông số chỉnh tay.
    public class TapMarkerView : MonoBehaviour
    {
        public static TapMarkerView Instance { get; private set; }

        [Header("Thế giới")]
        public SpriteRenderer ring;
        public SpriteRenderer center;
        [Tooltip("40 chấm nối từ người / thuyền tới đích.")] public SpriteRenderer[] dots;
        [Tooltip("Các khung vòng đích, từ nhỏ-đậm tới to-mờ.")] public Sprite[] ringFrames;
        public Sprite centerDot, pathDot;
        [Tooltip("Một nhịp vòng nở ra (giây).")] public float ringPeriod = 0.9f;
        [Tooltip("Khoảng cách giữa các chấm đường đi (px).")] public float dotGap = 7f;

        [Header("Nút Về bờ (Canvas)")]
        public Button homeButton;
        public Image homeImage;
        public Sprite homeIdle, homeActive;
        public CanvasGroup homeGroup;

        [Header("Dòng Đang về bờ (Canvas)")]
        public GameObject labelRoot;
        [Tooltip("3 chấm nhảy lần lượt cạnh dòng chữ.")] public RectTransform[] labelDots;
        [Tooltip("Tốc độ nhảy (rad/s), lệch pha giữa hai chấm kề, và độ cao (px).")] public float hopSpeed = 7f, hopPhase = 0.9f, hopHeight = 3f;

        /// TapMove đặt: nút Về bờ được bấm.
        public System.Action onHomeClick;
        float[] labelDotY;

        void OnEnable()
        {
            Instance = this;
            if (Application.isPlaying && homeButton != null) homeButton.onClick.AddListener(OnHome);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (homeButton != null) homeButton.onClick.RemoveListener(OnHome);
        }

        void OnHome() => onHomeClick?.Invoke();

        /// Lúc bắt đầu chơi: ẩn mọi dấu / nút (trong scene chúng hiện sẵn để chỉnh tay).
        public void HideAll()
        {
            if (ring != null) ring.enabled = false;
            if (center != null) center.enabled = false;
            if (dots != null) foreach (var d in dots) if (d != null) d.enabled = false;
            SetHome(false, false);
            SetLabel(false, 0f);
        }

        public void SetHome(bool shown, bool active)
        {
            if (homeGroup != null) { homeGroup.alpha = shown ? 1f : 0f; homeGroup.blocksRaycasts = shown; homeGroup.interactable = shown; }
            if (shown && homeImage != null) homeImage.sprite = active ? homeActive : homeIdle;
        }

        /// Hiện / ẩn dòng "Đang về bờ"; khi hiện thì 3 chấm nhảy theo thời gian t.
        public void SetLabel(bool on, float t)
        {
            if (labelRoot == null) return;
            if (labelRoot.activeSelf != on) labelRoot.SetActive(on);
            if (!on || labelDots == null) return;
            if (labelDotY == null || labelDotY.Length != labelDots.Length)
            {
                labelDotY = new float[labelDots.Length];
                for (int i = 0; i < labelDots.Length; i++) labelDotY[i] = labelDots[i].anchoredPosition.y - 0f;
            }
            for (int i = 0; i < labelDots.Length; i++)
            {
                float hop = Mathf.Round(Mathf.Max(0f, Mathf.Sin(t * hopSpeed - i * hopPhase)) * hopHeight);
                var p = labelDots[i].anchoredPosition; p.y = labelDotY[i] + hop; labelDots[i].anchoredPosition = p;
            }
        }

        // ---- xem thử: chuột phải vào component TapMarkerView trong Inspector ----
        [ContextMenu("Xem thử: hiện nút Về bờ (đang tự chạy)")]
        void PreviewHome() { if (!Application.isPlaying) { SetHome(true, true); if (labelRoot != null) labelRoot.SetActive(true); } }

        [ContextMenu("Xem thử: ẩn nút Về bờ")]
        void PreviewHomeOff() { if (!Application.isPlaying) { SetHome(true, false); } }
    }
}
