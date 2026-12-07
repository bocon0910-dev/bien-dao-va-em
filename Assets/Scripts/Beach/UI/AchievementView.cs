using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Pixel;

namespace Beach.UI
{
    /// Thành tựu trên Canvas: nút cúp (cột phải, ngay trên nút balo) + chấm đỏ, ô kim cương (dưới ô xu), bảng "Thành tựu"
    /// (3 dòng) và ô thông báo nhận thưởng. AchievementUI (logic) nạp nội dung và nhận lệnh bấm.
    public class AchievementView : MonoBehaviour
    {
        public static AchievementView Instance { get; private set; }

        [System.Serializable]
        public class RowUi
        {
            public Image back;
            public Image icon;
            public PixelText title;
            public Image barBack, fill, shine;
            public PixelText progress;
            public Button claim;
            public Image claimImage;
            public PixelText claimLabel;
            public Image claimDiamond;
        }

        [Header("Nút cúp")]
        public Button trophyButton;
        public CanvasGroup trophyGroup;
        [Tooltip("Chấm đỏ: có thưởng chờ nhận.")] public Image alertDot;
        [Range(0f, 1f)] public float busyAlpha = 0.45f;

        [Header("Ô kim cương")]
        public RectTransform diamondBox;
        public TMP_Text diamondText;
        public float diamondPad = 15f, maxDiamondWidth = 68f;

        [Header("Bảng thành tựu")]
        public UiPanel panel;
        public Button closeButton;
        [Tooltip("Chạm lớp tối ngoài bảng = đóng.")] public Button outsideButton;
        public RowUi[] rows;
        public Sprite rowNormal, rowGold, buttonOn, buttonOff;
        public UiTip toast;
        public Color titleColor = new Color32(255, 214, 80, 255), doneColor = new Color32(120, 236, 150, 255);
        public Color textColor = new Color32(255, 252, 244, 255), claimOffTextColor = new Color32(130, 134, 150, 255);
        public Color fillColor = new Color32(120, 196, 236, 255), fillReadyColor = new Color32(255, 214, 80, 255);
        public Color barBackColor = new Color32(10, 12, 24, 255);
        public Color32 buttonOnColor = new Color32(62, 150, 84, 255), buttonOffColor = new Color32(60, 62, 76, 255);
        [Range(0f, 1f)] public float shineAmount = 0.4f;
        public Color diamondColor = new Color32(140, 226, 255, 255), warnColor = new Color32(255, 140, 120, 255);

        public System.Action TrophyClicked, CloseClicked;
        public System.Action<int> ClaimClicked;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            if (trophyButton != null) trophyButton.onClick.AddListener(OnTrophy);
            if (closeButton != null) closeButton.onClick.AddListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.AddListener(OnClose);
            for (int i = 0; i < rows.Length; i++)
            {
                int k = i;
                if (rows[i].claim != null) rows[i].claim.onClick.AddListener(() => OnClaim(k));
            }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (trophyButton != null) trophyButton.onClick.RemoveListener(OnTrophy);
            if (closeButton != null) closeButton.onClick.RemoveListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(OnClose);
            foreach (var r in rows) if (r.claim != null) r.claim.onClick.RemoveAllListeners();
        }

        void OnTrophy() => TrophyClicked?.Invoke();
        void OnClose() { if (!panel.JustOpened()) CloseClicked?.Invoke(); }
        void OnClaim(int i) { if (!panel.JustOpened()) ClaimClicked?.Invoke(i); }

        // ---- HUD ----
        public void SetAlert(bool on) { if (alertDot != null) alertDot.enabled = on; }
        public void SetTrophyBusy(bool dimmed) { if (trophyGroup != null) trophyGroup.alpha = dimmed ? busyAlpha : 1f; }

        public void SetDiamonds(string s)
        {
            if (diamondText == null) return;
            var px = diamondText.GetComponent<PixelText>();
            if (px != null) px.Set(s); else diamondText.text = s;
            if (diamondBox != null)
            {
                diamondText.ForceMeshUpdate();
                float w = Mathf.Min(maxDiamondWidth, Mathf.Ceil(diamondText.preferredWidth) + diamondPad);
                diamondBox.sizeDelta = new Vector2(w + 2f, diamondBox.sizeDelta.y);
            }
        }

        // ---- bảng ----
        public void SetRow(int i, string titleText, bool done, bool can, float frac, string progressText, string claimText)
        {
            var r = rows[i];
            r.back.sprite = can ? rowGold : rowNormal;
            r.title.Set(titleText); Tint(r.title, done ? doneColor : titleColor);
            r.progress.Set(progressText); Tint(r.progress, done ? doneColor : textColor);

            int bw = Mathf.RoundToInt(r.barBack.rectTransform.sizeDelta.x);
            int fw = Mathf.RoundToInt((bw - 2) * Mathf.Clamp01(done ? 1f : frac));
            Color fc = done ? doneColor : can ? fillReadyColor : fillColor;
            r.barBack.color = barBackColor;
            r.fill.gameObject.SetActive(fw > 0); r.shine.gameObject.SetActive(fw > 0);
            if (fw > 0)
            {
                r.fill.rectTransform.sizeDelta = new Vector2(fw, 3); r.fill.color = fc;
                r.shine.rectTransform.sizeDelta = new Vector2(fw, 1); r.shine.color = Color.Lerp(fc, Color.white, shineAmount);
            }

            r.claim.gameObject.SetActive(!done);
            if (done) return;
            Color32 bc = can ? buttonOnColor : buttonOffColor;
            r.claimImage.sprite = can ? buttonOn : buttonOff;
            int lw = PixelFont.Measure(claimText);
            int iw = r.claimDiamond != null ? (int)r.claimDiamond.rectTransform.sizeDelta.x + 2 : 0;
            int bwBtn = (int)((RectTransform)r.claim.transform).sizeDelta.x;
            int lx = (bwBtn - lw - iw) / 2;
            var lt = r.claimLabel.GetComponent<RectTransform>();
            lt.anchoredPosition = new Vector2(lx, lt.anchoredPosition.y);
            r.claimLabel.Set(claimText);
            Tint(r.claimLabel, can ? textColor : claimOffTextColor);
            if (r.claimLabel.under != null)
            {
                r.claimLabel.under.color = new Color32((byte)(bc.r * 0.45f), (byte)(bc.g * 0.45f), (byte)(bc.b * 0.45f), 255);
                r.claimLabel.under.rectTransform.anchoredPosition = lt.anchoredPosition + new Vector2(0, -1);
            }
            if (r.claimDiamond != null)
            {
                var dr = r.claimDiamond.rectTransform;
                dr.anchoredPosition = new Vector2(lx + lw + 2, dr.anchoredPosition.y);
            }
        }

        public void ShowToast(string text, bool good) => toast.Show(text, good ? (Color32)diamondColor : (Color32)warnColor);

        static void Tint(PixelText t, Color c) => t.GetComponent<TMP_Text>().color = c;

        // ---- xem thử: chuột phải vào component AchievementView trong Inspector ----
        [ContextMenu("Xem thử bảng thành tựu")]
        void Preview()
        {
            if (Application.isPlaying) { AchievementUI.RequestOpen(); return; }
            SetAlert(true);
            SetDiamonds("25");
            SetRow(0, "Nhà sưu tầm II", false, true, 1f, "10/10 loài", "Nhận 10");
            SetRow(1, "Bậc thầy câu cá I", false, false, 0.4f, "8/20 con", "Nhận 5");
            SetRow(2, "Thợ săn thủy quái IV", true, false, 1f, "Hoàn thành!", "");
            if (panel != null) panel.previewInEditor = true;
        }
    }
}
