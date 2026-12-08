using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;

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

        PlayerController player;
        Camera cam;
        Action onYes;
        ConfirmView view;          // bảng Canvas đặt trong scene (UI/View/ConfirmDialog)
        int picked;
        bool wasLocked;
        float openT;

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            Instance = this;
            open = false;
            player = p; cam = camera;
            view = ConfirmView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Thiếu ConfirmView: kéo prefab Assets/Prefabs/Shared/UI.prefab (UI/View/ConfirmDialog) vào scene. Hộp thoại Có/Không bị tắt.");
                enabled = false;
                return;
            }
            view.Chosen = c => picked = c;
            view.Hide();
        }

        /// Mở hộp thoại. yesLabel thường là "Sửa" / "Mua"; enabled = false thì nút Có bị xám (vd: không đủ xu).
        public void Ask(string line1, string line2, string yesLabel, bool enabled, Action yes)
        {
            if (view == null) return;      // thiếu ConfirmView (đã báo lỗi ở Build): không mở gì cả
            onYes = enabled ? yes : null;
            picked = 0;
            view.Show(line1, line2, yesLabel, enabled);
            if (!open) GameAudio.Play(Sfx.UiOpen);
            open = true;
            wasLocked = player.Locked;
            player.Locked = true;
            openT = 0;
            UiKit.Consume();
        }

        void Close()
        {
            if (open) GameAudio.Play(Sfx.UiClose);
            open = false;
            player.Locked = wasLocked;
            view.Hide();
        }

        void Update()
        {
            if (!open) return;
            openT += Time.deltaTime;

            if (openT < 0.05f) { UiKit.Consume(); return; }
            var kb = Keyboard.current;
            bool yesKey = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame);
            bool noKey = kb != null && kb.escapeKey.wasPressedThisFrame;
            UiKit.Consume();

            int choice = picked;   // 1 có, -1 không (bảng Canvas: nút bấm đặt picked)
            picked = 0;
            if (yesKey) choice = 1;
            else if (noKey) choice = -1;
            if (choice == 0) return;
            var yes = onYes;
            Close();
            if (choice == 1) yes?.Invoke();
        }
    }
}
