using TMPro;
using UnityEngine;

namespace Beach.UI
{
    /// Chữ pixel có viền / bóng đổ đúng 1 pixel như chữ vẽ bằng code cũ: một chữ "lót" (TMP) đặt NGAY TRƯỚC chữ chính
    /// trong Hierarchy (vẽ phía sau), dùng font viền (BienDaoPixel-Outline / Outline8) hoặc lệch 1 px xuống (bóng đổ).
    /// Component này chép nội dung chữ chính sang chữ lót mỗi khi đổi – chỉ cần sửa chữ chính.
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class PixelText : MonoBehaviour
    {
        [Tooltip("Chữ lót phía sau (viền hoặc bóng).")]
        public TMP_Text under;
        [Tooltip("Bóng đổ: chữ lót lệch xuống 1 px (cùng font). Viền: chữ lót dùng font viền, không lệch.")]
        public bool shadow;

        TMP_Text main;
        string last;

        void OnEnable() { main = GetComponent<TMP_Text>(); last = null; Sync(); }
        void LateUpdate() => Sync();

        void Sync()
        {
            if (main == null || under == null) return;
            if (last == main.text && under.enabled == main.enabled) return;
            last = main.text;
            under.text = main.text;
            under.enabled = main.enabled;
            under.fontSize = main.fontSize;
            under.alignment = main.alignment;
            var a = main.rectTransform; var b = under.rectTransform;
            b.anchorMin = a.anchorMin; b.anchorMax = a.anchorMax; b.pivot = a.pivot; b.sizeDelta = a.sizeDelta;
            b.anchoredPosition = a.anchoredPosition + (shadow ? new Vector2(0, -1) : Vector2.zero);
        }

        /// Đổi chữ ngay (không chờ LateUpdate).
        public void Set(string s)
        {
            if (main == null) main = GetComponent<TMP_Text>();
            main.text = s;
            Sync();
        }
    }
}
