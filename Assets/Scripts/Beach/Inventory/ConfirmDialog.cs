using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Hộp thoại hỏi Có / Không (ví dụ "Sửa thuyền với 300 xu?").
    /// Khi đang mở: chặn input của mọi hệ thống khác, khoá nhân vật, ẩn joystick.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class ConfirmDialog : MonoBehaviour
    {
        public static ConfirmDialog Instance { get; private set; }
        /// Đang mở hộp thoại này HOẶC một hộp thoại chặn khác (lời thuyền trưởng – ExternalModal): mọi hệ thống khác bỏ qua input.
        public static bool IsOpen => open || ExternalModal;
        static bool open;
        /// Hộp thoại khác đang mở và cần chặn input như ConfirmDialog (QuestUI đặt).
        public static bool ExternalModal;
        /// Tâm nút Có (px so với tâm màn hình) – bàn tay hướng dẫn chỉ vào.
        public static Vector2 YesCenter => new Vector2(-W / 2f + YesRect.x + YesRect.width / 2f, -10 - H / 2f + YesRect.y + YesRect.height / 2f);
        public static bool Asking => open;

        const int W = 148, H = 64;
        static readonly RectInt YesRect = new RectInt(W - 62, H - 22, 54, 16);
        static readonly RectInt NoRect = new RectInt(8, H - 22, 54, 16);

        PlayerController player;
        Camera cam;
        UiKit.Surface panel;
        SpriteRenderer dim;
        Action onYes;
        ConfirmView view;          // bảng Canvas đặt trong scene (UI/View/ConfirmDialog); không có thì vẽ bảng cũ
        int picked;
        bool wasLocked;
        float openT;

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            Instance = this;
            open = false;
            player = p; cam = camera;
            view = ConfirmView.Instance;
            if (view != null) { view.Chosen = c => picked = c; view.Hide(); return; }
            panel = new UiKit.Surface("ConfirmPanel", W, H, cam.transform, unlit, 3420);
            dim = UiKit.Dim(cam.transform, unlit, 3410);
        }

        /// Mở hộp thoại. yesLabel thường là "Sửa" / "Mua"; enabled = false thì nút Có bị xám (vd: không đủ xu).
        public void Ask(string line1, string line2, string yesLabel, bool enabled, Action yes)
        {
            onYes = enabled ? yes : null;
            picked = 0;
            if (view != null) view.Show(line1, line2, yesLabel, enabled);
            else panel.Draw(Art(line1, line2, yesLabel, enabled));
            open = true;
            wasLocked = player.Locked;
            player.Locked = true;
            openT = 0;
            UiKit.Consume();
        }

        public static PixelCanvas Art(string line1, string line2, string yesLabel, bool enabled)
        {
            var c = new PixelCanvas(W, H);
            InventoryArt.Window(c, C(200, 160, 70));
            PixelFont.DrawShadowed(c, line1, (W - PixelFont.Measure(line1)) / 2, 4, InventoryArt.TextMain, InventoryArt.Shadow);
            if (!string.IsNullOrEmpty(line2))
                PixelFont.DrawShadowed(c, line2, (W - PixelFont.Measure(line2)) / 2, 17, enabled ? InventoryArt.Gold : C(255, 130, 116), InventoryArt.Shadow);
            InventoryArt.Button(c, NoRect, C(70, 74, 92), "Hủy", InventoryArt.TextMain);
            InventoryArt.Button(c, YesRect, enabled ? C(62, 150, 84) : C(60, 62, 76), yesLabel, enabled ? InventoryArt.TextMain : C(130, 134, 150));
            return c;
        }

        void Close()
        {
            open = false;
            player.Locked = wasLocked;
            if (view != null) view.Hide();
        }

        void Update()
        {
            if (view == null) panel.Sr.enabled = dim.enabled = open;
            if (!open) return;
            openT += Time.deltaTime;
            if (view == null)
            {
                float k = Mathf.Clamp01(openT / 0.12f);
                panel.Place(0, -10 + Mathf.Round((1 - k) * (1 - k) * 8f));
                dim.color = new Color(1, 1, 1, 0.55f * k);
            }

            if (openT < 0.05f) { UiKit.Consume(); return; }
            var kb = Keyboard.current;
            bool yesKey = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
            bool noKey = kb != null && kb.escapeKey.wasPressedThisFrame;
            Vector2 scr = default;
            bool pointer = view == null && FishingController.PointerPressed(out scr);
            UiKit.Consume();

            int choice = picked;   // 1 có, -1 không (bảng Canvas: nút bấm đặt picked)
            picked = 0;
            if (yesKey) choice = 1;
            else if (noKey) choice = -1;
            else if (choice == 0 && pointer)
            {
                Vector2 sp = UiKit.ScreenPx(cam, scr);
                Vector2 pp = sp - new Vector2(-W / 2f, -10 - H / 2f);
                if (UiKit.In(pp, YesRect, 3)) choice = 1;
                else if (UiKit.In(pp, NoRect, 3) || !UiKit.In(pp, new RectInt(0, 0, W, H))) choice = -1;
            }
            if (choice == 0) return;
            var yes = onYes;
            Close();
            if (choice == 1) yes?.Invoke();
        }
    }
}
