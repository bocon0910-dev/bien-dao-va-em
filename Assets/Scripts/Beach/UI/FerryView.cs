using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Beach.UI
{
    /// Bảng lão thuyền trưởng (mở tuyến Đảo Băng / đi phà) trên Canvas. FerryUI giữ logic, bảng này chỉ hiển thị + báo nút bấm.
    /// Nằm sẵn trong scene (UI/View/Ferry): chỉnh khung, chữ, màu, nút ngay trong Hierarchy. Chuột phải component → "Xem thử …".
    /// Cũng giữ hai khuôn ánh sáng PNG của đèn tàu phá băng neo cạnh ông.
    public class FerryView : MonoBehaviour
    {
        public static FerryView Instance { get; private set; }

        [System.Serializable]
        public struct Look { public Sprite sprite; public Color32 label, shadow; }

        public UiPanel panel;
        public Button closeButton, outsideButton, actionButton;
        public Image actionImage;
        public PixelText actionLabel;
        public UiTip toast;

        [Header("Chưa mở tuyến")]
        public GameObject lockedGroup;
        public PixelText fishLine, moneyLine, haveLine;
        public Image tickFish, tickMoney;
        public Sprite tickOk, tickNo;
        public Color32 okColor = new Color32(130, 236, 140, 255), noColor = new Color32(255, 130, 110, 255);

        [Header("Đã mở tuyến")]
        public GameObject openGroup;
        public PixelText greetLine;

        [Header("Nút hành động")]
        public Look lookOpen, lookOpenOff, lookTravel;

        [Header("Ánh sáng tàu phá băng (PNG)")]
        public Sprite lampCookie;     // bán kính 26
        public Sprite deckCookie;     // bán kính 40

        public System.Action CloseClicked, ActionClicked;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            if (closeButton != null) closeButton.onClick.AddListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.AddListener(OnClose);
            if (actionButton != null) actionButton.onClick.AddListener(OnAction);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (closeButton != null) closeButton.onClick.RemoveListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(OnClose);
            if (actionButton != null) actionButton.onClick.RemoveListener(OnAction);
        }

        void OnClose() { if (!panel.JustOpened()) CloseClicked?.Invoke(); }
        void OnAction() { if (!panel.JustOpened()) ActionClicked?.Invoke(); }

        public void Show() => panel.Show();
        public void Hide() => panel.Hide();
        public void Toast(string text, Color32 col) { if (toast != null) toast.Show(text, col); }

        void Apply(Look l)
        {
            actionImage.sprite = l.sprite;
            var t = actionLabel.GetComponent<TMP_Text>(); t.color = l.label;
            if (actionLabel.under != null) actionLabel.under.color = l.shadow;
        }

        static void Line(PixelText t, string s, Color32 col)
        {
            t.Set(s);
            t.GetComponent<TMP_Text>().color = col;
        }

        public void ShowLocked(string fish, bool okFish, string money, bool okMoney, string have, bool canOpen)
        {
            lockedGroup.SetActive(true); openGroup.SetActive(false);
            Line(fishLine, fish, okFish ? okColor : noColor);
            Line(moneyLine, money, okMoney ? okColor : noColor);
            haveLine.Set(have);
            tickFish.sprite = okFish ? tickOk : tickNo;
            tickMoney.sprite = okMoney ? tickOk : tickNo;
            Apply(canOpen ? lookOpen : lookOpenOff);
            actionLabel.Set("Mở tuyến");
        }

        public void ShowOpen(string greeting, string travel)
        {
            lockedGroup.SetActive(false); openGroup.SetActive(true);
            greetLine.Set(greeting);
            Apply(lookTravel);
            actionLabel.Set(travel);
        }

        // ---- xem thử: chuột phải vào component FerryView trong Inspector ----
        [ContextMenu("Xem thử: chưa mở tuyến")]
        void PreviewLocked() { Preview(false); Open(); }
        [ContextMenu("Xem thử: đã mở tuyến")]
        void PreviewOpen() { Preview(true); Open(); }

        void Open() { if (Application.isPlaying) panel.Show(); else panel.previewInEditor = true; }

        /// Điền nội dung mẫu (builder cũng gọi để bảng trong scene có sẵn nội dung).
        public void Preview(bool unlocked)
        {
            if (unlocked) ShowOpen("Lên tàu đi cháu!", "Đi Đảo Băng");
            else ShowLocked("Câu được 12/30 loài", false, "Phí 30.000 xu", false, "(Bạn có 1.250 xu)", false);
        }
    }
}
