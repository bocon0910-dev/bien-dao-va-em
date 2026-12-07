using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Hộp thoại NPC trên Canvas (thuyền trưởng, Lão Khải…): khung vàng, chân dung (thường / đang nói), tên, 3 dòng chữ hiện dần,
    /// tam giác "chạm để tiếp". QuestUI (logic) giữ phần chạm / chữ hiện dần / chuyển trang và gọi Draw(...).
    /// Mọi hình / chữ là đối tượng trong scene: chỉnh vị trí, màu, cỡ trực tiếp.
    public class DialogView : MonoBehaviour
    {
        public static DialogView Instance { get; private set; }

        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Chân dung NPC (thường / đang nói) cho hộp thoại.")]
        [SerializeField] PortraitAsset portraits;
        public PortraitAsset Portraits => portraits;

        public UiPanel panel;
        public Image portrait;
        public PixelText nameText;
        [Tooltip("Tối đa 3 dòng chữ (dòng i đặt ở y = 15 + 12·i).")]
        public PixelText[] lines;
        [Tooltip("Tam giác nhỏ góc dưới phải: chạm để tiếp (nháy).")]
        public Image moreArrow;

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        public void Show() => panel.Show();
        public void Hide() => panel.Hide();

        /// Vẽ lại: `shown` ký tự đã hiện (tính qua các dòng), `more` = hiện tam giác chạm-để-tiếp.
        public void Draw(string who, string[] text, int shown, Sprite face, bool more)
        {
            if (portrait != null) { portrait.sprite = face; portrait.enabled = face != null; }
            if (nameText != null) nameText.Set(who);
            int left = shown;
            for (int i = 0; i < lines.Length; i++)
            {
                string l = "";
                if (text != null && i < text.Length && left > 0)
                {
                    l = text[i].Length <= left ? text[i] : text[i].Substring(0, left);
                    left -= text[i].Length;
                }
                lines[i].Set(l);
            }
            if (moreArrow != null) moreArrow.enabled = more;
        }

        // ---- xem thử: chuột phải vào component DialogView trong Inspector ----
        [ContextMenu("Xem thử hộp thoại")]
        void Preview()
        {
            if (Application.isPlaying)
            {
                QuestUI.Talk("Lão Khải", new[] { "Xem thử hộp thoại: chạm để đọc tiếp nhé!" }, "khai");
                return;
            }
            Draw("Lão Khải", new[] { "Xem thử hộp thoại:", "chạm để đọc tiếp nhé!" }, 99, PortraitAsset.Get("khai", false), true);
            if (panel != null) panel.previewInEditor = true;
        }
    }
}
