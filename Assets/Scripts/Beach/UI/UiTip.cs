using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Ô chữ nhắc / thông báo nổi (toast) trên Canvas, giống UiKit.TipPanel cũ: khung tối viền xanh, chữ có bóng,
    /// mỗi dòng cách 12 px, ô tự co theo chữ. Show(...) hiện rồi tự mờ dần (mờ theo 4 nấc như bản cũ);
    /// Show(..., hold: 0) thì hiện mãi tới khi Hide().
    [ExecuteAlways, RequireComponent(typeof(CanvasGroup))]
    public class UiTip : MonoBehaviour
    {
        [Tooltip("Khung ô (Image 9-slice).")] public Image box;
        [Tooltip("Các dòng chữ (PixelText có bóng), dòng i đặt ở y = 2 + 12·i.")] public PixelText[] lines;
        [Tooltip("Lề hai bên chữ (tổng, px).")] public float padX = 12f;
        [Tooltip("Giữ nguyên rồi mới mờ (giây).")] public float hold = 1.2f;
        [Tooltip("Thời gian mờ dần (giây).")] public float fade = 0.4f;
        [Tooltip("Ẩn khi chưa Play (bỏ tick để xem / chỉnh trong Editor).")] public bool hideInEditor = false;

        float t = 999f, holdNow, fadeNow;
        CanvasGroup group;

        void OnEnable()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null)
            {
                Debug.LogError("[BienDao] " + name + " (UiTip) thiếu CanvasGroup trên cùng object – thêm component CanvasGroup vào đó. Tip bị tắt.", this);
                enabled = false;
                return;
            }
            group.blocksRaycasts = false; group.interactable = false;
            if (Application.isPlaying) group.alpha = 0f;
        }

        /// Hiện các dòng chữ màu `col`. holdSec &lt; 0: dùng `hold` mặc định; 0: hiện mãi.
        public void Show(string text, Color32 col, float holdSec = -1f) => Show(new[] { text }, col, holdSec);

        public void Show(string[] text, Color32 col, float holdSec = -1f)
        {
            float w = 0f; int n = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string s = i < text.Length ? text[i] : null;
                bool on = !string.IsNullOrEmpty(s);
                lines[i].gameObject.SetActive(on);
                if (lines[i].under != null) lines[i].under.gameObject.SetActive(on);
                if (!on) continue;
                lines[i].Set(s);
                var tmp = lines[i].GetComponent<TMP_Text>();
                tmp.color = col;
                tmp.ForceMeshUpdate();
                w = Mathf.Max(w, Mathf.Ceil(tmp.preferredWidth));
                n++;
            }
            var r = (RectTransform)transform;
            r.sizeDelta = new Vector2(w + padX, n * 12 + 5);
            holdNow = holdSec < 0f ? hold : holdSec;
            fadeNow = fade;
            t = 0f;
            if (group != null) group.alpha = 1f;
        }

        public void Hide() { t = 999f; if (group != null) group.alpha = 0f; }

        public bool Visible => group != null && group.alpha > 0f;

        void Update()
        {
            if (!Application.isPlaying) { if (group != null) group.alpha = hideInEditor ? 0f : 1f; return; }
            if (t >= 999f || holdNow <= 0f) return;
            t += Time.unscaledDeltaTime;
            float a = t < holdNow ? 1f : 1f - (t - holdNow) / Mathf.Max(0.01f, fadeNow);
            group.alpha = Mathf.Ceil(Mathf.Clamp01(a) * 4f) / 4f;
            if (a <= 0f) t = 999f;
        }
    }
}
