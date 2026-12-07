using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Hộp xác nhận Có / Hủy trên Canvas (bảng MẪU cho mọi bảng khác). ConfirmDialog (logic) gọi Show(...) và nhận lựa chọn.
    /// Chỉnh tay mọi thứ trong scene: khung, nút, chữ, màu. Chạm ra ngoài bảng (lớp tối) = Hủy.
    public class ConfirmView : MonoBehaviour
    {
        public static ConfirmView Instance { get; private set; }

        public UiPanel panel;
        public PixelText line1, line2;
        public Color line2Color = new Color32(255, 214, 80, 255);
        [Tooltip("Dòng 2 khi không đủ điều kiện (vd. thiếu xu).")]
        public Color line2WarnColor = new Color32(255, 130, 116, 255);

        [Header("Nút")]
        public Button yesButton;
        public Button noButton;
        [Tooltip("Chạm lớp tối ngoài bảng = Hủy.")]
        public Button outsideButton;
        public Image yesImage;
        public Sprite yesOn, yesOff;
        public PixelText yesLabel;
        public Color yesLabelOn = new Color32(255, 252, 244, 255), yesLabelOff = new Color32(130, 134, 150, 255);
        public Color yesShadowOn = new Color32(27, 67, 37, 255), yesShadowOff = new Color32(27, 27, 34, 255);

        /// 1 = Có, -1 = Hủy (ConfirmDialog đặt).
        public System.Action<int> Chosen;
        bool yesEnabled;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            if (yesButton != null) yesButton.onClick.AddListener(OnYes);
            if (noButton != null) noButton.onClick.AddListener(OnNo);
            if (outsideButton != null) outsideButton.onClick.AddListener(OnNo);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (yesButton != null) yesButton.onClick.RemoveListener(OnYes);
            if (noButton != null) noButton.onClick.RemoveListener(OnNo);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(OnNo);
        }

        void OnYes() { if (yesEnabled && !panel.JustOpened()) Chosen?.Invoke(1); }
        void OnNo() { if (!panel.JustOpened()) Chosen?.Invoke(-1); }

        public void Show(string l1, string l2, string yesText, bool enabled)
        {
            yesEnabled = enabled;
            line1.Set(l1);
            line2.Set(l2 ?? "");
            line2.GetComponent<TMPro.TMP_Text>().color = enabled ? line2Color : line2WarnColor;
            if (yesImage != null) yesImage.sprite = enabled ? yesOn : yesOff;
            yesLabel.Set(yesText);
            yesLabel.GetComponent<TMPro.TMP_Text>().color = enabled ? yesLabelOn : yesLabelOff;
            if (yesLabel.under != null) yesLabel.under.color = enabled ? yesShadowOn : yesShadowOff;
            panel.Show();
        }

        public void Hide() => panel.Hide();

        // ---- xem thử: chuột phải vào component ConfirmView trong Inspector ----
        [ContextMenu("Xem thử: đủ tiền")]
        void PreviewOk() => Preview(true);
        [ContextMenu("Xem thử: thiếu tiền (nút Có xám)")]
        void PreviewNo() => Preview(false);

        void Preview(bool ok)
        {
            if (Application.isPlaying && ConfirmDialog.Instance != null)
            {
                ConfirmDialog.Instance.Ask("Sửa thuyền?", ok ? "300 xu" : "Thiếu 120 xu", "Sửa", ok, () => Debug.Log("[BienDao] Xem thử: đã bấm Có"));
                return;
            }
            // chưa Play: đổi nội dung mẫu ngay trong scene để xem
            line1.Set("Sửa thuyền?");
            line2.Set(ok ? "300 xu" : "Thiếu 120 xu");
            line2.GetComponent<TMPro.TMP_Text>().color = ok ? line2Color : line2WarnColor;
            if (yesImage != null) yesImage.sprite = ok ? yesOn : yesOff;
            yesLabel.Set("Sửa");
            yesLabel.GetComponent<TMPro.TMP_Text>().color = ok ? yesLabelOn : yesLabelOff;
            if (yesLabel.under != null) yesLabel.under.color = ok ? yesShadowOn : yesShadowOff;
            panel.previewInEditor = true;
        }
    }
}
