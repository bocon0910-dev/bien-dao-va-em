using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Joystick ảo cố định ở giữa, phía dưới màn hình (pixel art) – vừa tầm ngón cái khi cầm dọc.
    ///  - Chạm / bấm chuột vào trong vùng joystick rồi kéo để đi; kéo hết cỡ thì chạy.
    ///  - Mỗi ngón tay được theo dõi riêng, nên vẫn bấm được nút khác bằng ngón còn lại.
    ///  - Mờ đi khi nhân vật đang bận (câu cá), ẩn khi một bảng UI đang mở.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public class VirtualJoystick : MonoBehaviour
    {
        /// Hướng đi (map: x phải, y XUỐNG), độ dài 0..1.
        public static Vector2 Value { get; private set; }

        public const int BaseSize = 71, KnobSize = 31;
        const float DeadZone = 0.18f;

        Camera cam;
        JoystickView view;                 // joystick Canvas (OnScreenStick) đặt trong scene (UI/SafeArea/Joystick)

        static VirtualJoystick instance;

        /// Điểm màn hình (toạ độ thật) có nằm trong vùng joystick không – các cú chạm ở đây không tính là "tap".
        public static bool InZone(Vector2 screen)
        {
            if (instance == null || instance.cam == null || instance.view == null || instance.Hidden) return false;
            return (UiKit.ScreenPx(instance.cam, screen) - instance.Center).magnitude <= instance.GrabR;
        }

        public void Build(Camera camera, Material unlit)
        {
            cam = camera;
            instance = this;
            Value = Vector2.zero;
            view = JoystickView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Thiếu JoystickView: kéo prefab Assets/Prefabs/Shared/UI.prefab (UI/SafeArea/Joystick) vào scene. Joystick bị tắt.");
                enabled = false;
            }
        }

        /// Tâm joystick so với tâm màn hình (px, y xuống).
        Vector2 Center => new Vector2(0, UiKit.HalfH(cam) - view.marginBottom - view.baseSize / 2f);
        float GrabR => view.grabRadius;

        bool Hidden => !GameSettings.UseJoystick || InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                       || ConfirmDialog.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || (AquariumUI.Inside && AquariumUI.EditOpen);

        void Update()
        {
            if (cam == null) return;
            Vector2 center = Center;
            UpdateView(center);
        }

        /// Bản Canvas: OnScreenStick lo việc cầm / kéo; ở đây chỉ đọc giá trị, áp vùng chết và đổi hình / độ mờ.
        void UpdateView(Vector2 center)
        {
            if (Hidden)
            {
                Value = Vector2.zero;
                view.Present(false, 0f, false);
                return;
            }
            // chạm / bấm vào vùng cầm: cú bấm này thuộc về joystick (các hệ thống chạy sau bỏ qua)
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                    if (t.press.wasPressedThisFrame && (UiKit.ScreenPx(cam, t.position.ReadValue()) - center).magnitude <= GrabR) { UiKit.Consume(); break; }
            var m = Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame && (UiKit.ScreenPx(cam, m.position.ReadValue()) - center).magnitude <= GrabR) UiKit.Consume();

            Vector2 raw = view.Raw;                                  // y LÊN (Canvas) → đổi sang y XUỐNG (map) như Value cũ
            Vector2 v = new Vector2(raw.x, -raw.y);
            if (v.sqrMagnitude > 1f) v.Normalize();
            Value = v.magnitude < DeadZone ? Vector2.zero : v;
            bool active = raw.sqrMagnitude > 0f;
            view.Present(true, FishingController.Busy ? view.busyAlpha : active ? view.activeAlpha : view.idleAlpha, active);
        }

        // =====================================================================
        //  PIXEL ART (chỉ để công cụ Editor nướng PNG – lúc chơi dùng JoystickView)
        // =====================================================================
        public static PixelCanvas BaseArt(bool active)
        {
            int S = BaseSize;
            var c = new PixelCanvas(S, S);
            float r = S / 2f;
            Color32 fill = C(18, 22, 44, 170), ring = active ? C(120, 170, 240) : C(78, 108, 168), ringHi = active ? C(190, 220, 255) : C(130, 160, 214);
            Color32 inner = C(30, 38, 70, 190), arrow = active ? C(200, 226, 255) : C(120, 146, 196);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r - 1f) continue;
                    Color32 col = fill;
                    if (d > r - 4f) col = dy < -dx * 0.6f ? ringHi : ring;            // vành ngoài, sáng ở góc trên-trái
                    else if (d < r - 13f && d > r - 15f) col = inner;                   // vòng trong
                    else if (d <= r - 15f && Noise.Bayer(x, y) < 0.25f) col = inner;   // lòng chấm dither
                    c.Set(x, y, col);
                }
            // 4 mũi tên chỉ hướng
            int m = S / 2;
            for (int k = 0; k < 4; k++)
            {
                for (int w = -k; w <= k; w++)
                {
                    c.Set(m + w, 6 + k, arrow);          // lên
                    c.Set(m + w, S - 7 - k, arrow);      // xuống
                    c.Set(6 + k, m + w, arrow);          // trái
                    c.Set(S - 7 - k, m + w, arrow);      // phải
                }
            }
            c.Outline(C(8, 8, 18, 220));
            return c;
        }

        public static PixelCanvas KnobArt(bool active)
        {
            int S = KnobSize;
            var c = new PixelCanvas(S, S);
            float r = S / 2f;
            Color32 body = active ? C(236, 194, 82) : C(196, 204, 226), shade = active ? C(184, 132, 44) : C(132, 142, 174);
            Color32 hi = active ? C(255, 240, 180) : C(240, 244, 255), grip = active ? C(214, 160, 60) : C(166, 176, 204);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r - 1f) continue;
                    // khối cầu: sáng trên-trái, tối dưới-phải
                    float lit = (-dx - dy) / (r * 1.4f) + (Noise.Bayer(x, y) - 0.5f) * 0.3f;
                    Color32 col = lit > 0.35f ? hi : lit < -0.35f ? shade : body;
                    if (d < r * 0.5f && d > r * 0.5f - 1.2f) col = grip;                // vòng bám ở đỉnh
                    c.Set(x, y, col);
                }
            c.Set(S / 2 - 3, S / 2 - 4, C(255, 255, 255));
            c.Outline(C(10, 8, 20));
            return c;
        }
    }
}
