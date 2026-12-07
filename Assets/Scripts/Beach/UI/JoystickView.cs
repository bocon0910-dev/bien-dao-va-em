using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.OnScreen;

namespace Beach.UI
{
    /// Joystick ảo trên Canvas bằng Input System OnScreenStick (chuẩn của Unity): đế + núm là Image PNG, núm mang OnScreenStick
    /// (đường điều khiển "&lt;Joystick&gt;/stick"), vùng cầm là một vòng tròn trong suốt quanh núm. Bán kính kéo / vùng cầm / lề
    /// đáy chỉnh ở đây (Inspector). VirtualJoystick (logic) đọc giá trị của stick rồi đưa cho PlayerController như trước.
    ///
    /// Lưu ý toạ độ: OnScreenStick so vị trí chạm (toạ độ Canvas) với anchoredPosition của núm, nên núm PHẢI neo giữa Canvas
    /// (cha là ô rỗng nằm giữa Canvas) – script này tự đặt vị trí nghỉ theo chiều cao khung hình game hiện tại.
    [DefaultExecutionOrder(-200)]
    public class JoystickView : MonoBehaviour
    {
        public static JoystickView Instance { get; private set; }

        public CanvasGroup group;
        public Image baseImage, knobImage;
        [Tooltip("Núm kéo: mang OnScreenStick (cha trực tiếp là ô rỗng giữa Canvas).")] public OnScreenStick stick;
        [Tooltip("Vòng tròn trong suốt quanh núm – vùng cầm (con của núm).")] public RectTransform grabArea;
        public Sprite baseIdle, baseActive, knobIdle, knobActive;

        [Header("Kích thước / vị trí (px game)")]
        public float baseSize = 71f;
        [Tooltip("Núm đi xa tối đa bao nhiêu px so với tâm.")] public float movementRange = 22f;
        [Tooltip("Bấm trong vòng bán kính này mới tính là cầm joystick.")] public float grabRadius = 42f;
        [Tooltip("Đế cách đáy màn hình bao nhiêu px.")] public float marginBottom = 22f;

        [Header("Độ mờ")]
        [Range(0f, 1f)] public float idleAlpha = 0.75f;
        [Range(0f, 1f)] public float activeAlpha = 1f;
        [Tooltip("Mờ đi khi nhân vật đang bận (câu cá).")] [Range(0f, 1f)] public float busyAlpha = 0.35f;

        bool shown = true, active;
        float restY = float.NaN;
        static readonly FieldInfo startPosField = typeof(OnScreenStick).GetField("m_StartPos", BindingFlags.Instance | BindingFlags.NonPublic);

        void Awake()
        {
            Instance = this;
            ApplyGeometry();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Chiều cao khung hình game (px).
        float ViewHeight
        {
            get
            {
                if (Application.isPlaying && BeachLayout.ViewH > 0) return BeachLayout.ViewH;
                var ui = UiCanvas.Instance;
                return ui != null && ui.view != null ? ui.view.rect.height : 0f;
            }
        }

        float RestY => -ViewHeight / 2f + marginBottom + baseSize / 2f;

        /// Đặt đế / núm / vùng cầm theo các số trong Inspector.
        public void ApplyGeometry()
        {
            if (stick != null) stick.movementRange = movementRange;
            if (grabArea != null) grabArea.sizeDelta = new Vector2(grabRadius * 2f, grabRadius * 2f);
            if (baseImage != null) baseImage.rectTransform.sizeDelta = new Vector2(baseSize, baseSize);
            float h = ViewHeight;
            if (h <= 0f) return;
            Rest(RestY);
        }

        void Rest(float y)
        {
            restY = y;
            if (baseImage != null) baseImage.rectTransform.anchoredPosition = new Vector2(0f, y);
            if (stick != null)
            {
                var k = (RectTransform)stick.transform;
                k.anchoredPosition = new Vector2(0f, y);
                if (Application.isPlaying && startPosField != null) startPosField.SetValue(stick, new Vector3(0f, y, 0f));   // chỗ về của núm khi thả tay
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            float h = ViewHeight;
            if (h > 0f && !Mathf.Approximately(restY, RestY) && Raw == Vector2.zero) Rest(RestY);
        }

        /// Giá trị thô của stick: x phải, y LÊN, dài 0..1.
        public Vector2 Raw => stick != null && stick.control is Vector2Control v ? v.ReadValue() : Vector2.zero;

        /// VirtualJoystick gọi mỗi khung hình: hiện / ẩn, độ mờ, hình đang cầm / nghỉ.
        public void Present(bool show, float alpha, bool isActive)
        {
            if (group != null)
            {
                group.alpha = show ? alpha : 0f;
                group.blocksRaycasts = show;
                group.interactable = show;
            }
            if (!show && shown && stick != null)
            {
                // ẩn khi đang cầm: về giữa + xoá giá trị cũ (tắt / bật lại OnScreenStick)
                stick.enabled = false;
                ((RectTransform)stick.transform).anchoredPosition = new Vector2(0f, float.IsNaN(restY) ? ((RectTransform)stick.transform).anchoredPosition.y : restY);
                stick.enabled = true;
            }
            shown = show;
            if (!show) isActive = false;
            if (isActive != active || (baseImage != null && baseImage.sprite == null))
            {
                active = isActive;
                if (baseImage != null) baseImage.sprite = active ? baseActive : baseIdle;
                if (knobImage != null) knobImage.sprite = active ? knobActive : knobIdle;
            }
        }

        // ---- xem thử: chuột phải vào component JoystickView trong Inspector ----
        [ContextMenu("Xem thử: núm lệch lên phải (đang kéo)")]
        void PreviewDrag()
        {
            if (Application.isPlaying) return;
            ApplyGeometry();
            ((RectTransform)stick.transform).anchoredPosition += new Vector2(movementRange * 0.7f, movementRange * 0.7f);
            baseImage.sprite = baseActive; knobImage.sprite = knobActive;
        }

        [ContextMenu("Xem thử: về giữa (nghỉ)")]
        void PreviewRest()
        {
            if (Application.isPlaying) return;
            ApplyGeometry();
            baseImage.sprite = baseIdle; knobImage.sprite = knobIdle;
        }
    }
}
