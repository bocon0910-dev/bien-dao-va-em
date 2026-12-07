using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Gốc giao diện Canvas: phóng to đúng hệ số NGUYÊN như camera pixel (1 pixel giao diện = 1 pixel game → luôn nét),
    /// và giữ ô "View" đúng bằng khung hình game (RefW × chiều cao camera) ở giữa màn hình – mọi giao diện đặt trong View
    /// theo đơn vị pixel game. "SafeArea" trong View chừa tai thỏ / thanh trạng thái điện thoại ở mép trên.
    /// Chạy cả khi chưa Play (Game view hiện đúng tỉ lệ để chỉnh tay).
    [ExecuteAlways]
    [RequireComponent(typeof(Canvas))]
    public class UiCanvas : MonoBehaviour
    {
        public static UiCanvas Instance { get; private set; }

        [Tooltip("Ô đúng bằng khung hình game (tự đặt kích thước).")]
        public RectTransform view;
        [Tooltip("Vùng an toàn trong View (tự chừa mép trên khi điện thoại có tai thỏ).")]
        public RectTransform safeArea;
        [Tooltip("Ẩn Canvas này lúc đảo đang dựng (màn loading). Bỏ tick cho Canvas của chính màn loading.")]
        public bool hideUntilReady = true;

        Canvas canvas;
        GraphicRaycaster raycaster;
        static readonly List<RaycastResult> hits = new List<RaycastResult>();

        void OnEnable()
        {
            if (hideUntilReady || Instance == null) Instance = this;      // Instance = Canvas giao diện chính
            canvas = GetComponent<Canvas>();
            raycaster = GetComponent<GraphicRaycaster>();
            Apply();
        }

        void OnDisable() { if (Instance == this) Instance = null; }

        void LateUpdate() => Apply();

        /// Hệ số phóng: lúc chơi = zoom của game; trong Editor (chưa Play) ước theo bề ngang Game view.
        public static int Zoom => Application.isPlaying && BeachLayout.ViewZoom > 0 ? BeachLayout.ViewZoom : Mathf.Max(1, Screen.width / 180);

        void Apply()
        {
            if (canvas == null) return;
            // lúc chơi: ẩn giao diện tới khi đảo dựng xong + màn loading đóng (không đè lên màn loading)
            bool show = !Application.isPlaying || !hideUntilReady || BeachGame.UiReady;
            if (canvas.enabled != show) canvas.enabled = show;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            // hình giao diện 16 px = 1 đơn vị như mọi sprite của game (mặc định Unity 100 → viền 9-slice bị phóng ~6 lần)
            canvas.referencePixelsPerUnit = BeachLayout.PPU;
            int z = Zoom;
            canvas.scaleFactor = z;
            if (view == null) return;

            var cam = Camera.main;
            // lúc chơi: đúng khung hình game (BeachLayout.FitView); chưa Play: theo camera trong scene
            float viewH = Application.isPlaying ? BeachLayout.ViewH
                        : cam != null && cam.orthographic ? Mathf.Round(cam.orthographicSize * BeachLayout.PPU * 2f) : Screen.height / (float)z;
            float viewW = Application.isPlaying ? BeachLayout.RefW : Mathf.Min(Screen.width / (float)z, 216f);
            view.anchorMin = view.anchorMax = new Vector2(0.5f, 0.5f);
            view.pivot = new Vector2(0.5f, 0.5f);
            view.anchoredPosition = Vector2.zero;
            view.sizeDelta = new Vector2(Mathf.Round(viewW), viewH);

            if (safeArea != null)
            {
                float inset = 0f;
                if (Screen.height > 0) inset = Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / Screen.height * viewH;
                safeArea.anchorMin = Vector2.zero; safeArea.anchorMax = Vector2.one;
                safeArea.offsetMin = Vector2.zero;
                safeArea.offsetMax = new Vector2(0f, -Mathf.Round(inset));
            }
        }

        /// Chạm / bấm tại điểm màn hình này có trúng giao diện Canvas không (để thế giới game KHÔNG nhận nhầm cú chạm đó).
        public static bool Blocks(Vector2 screen)
        {
            var c = Instance;
            if (c == null || c.raycaster == null || !c.isActiveAndEnabled) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screen };
            hits.Clear();
            c.raycaster.Raycast(ped, hits);
            return hits.Count > 0;
        }
    }
}
