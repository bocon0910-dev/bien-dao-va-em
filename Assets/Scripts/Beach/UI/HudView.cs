using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;

namespace Beach.UI
{
    /// HUD trên Canvas: ô tiền (góc trên-trái) + nút balo (cột phải). Kéo / chỉnh trong scene như mọi UI Unity.
    /// InventoryUI thấy HudView trong scene thì không vẽ HUD cũ nữa.
    public class HudView : MonoBehaviour
    {
        public static HudView Instance { get; private set; }

        [Header("Ô tiền")]
        public RectTransform moneyBox;
        public TMP_Text moneyText;
        [Tooltip("Bề ngang ô = chữ + chừng này px (chỗ cho đồng xu), tối đa maxMoneyWidth.")]
        public float moneyPad = 15f;
        public float maxMoneyWidth = 68f;

        [Header("Nút balo")]
        public Button bagButton;
        public Image bagImage;
        [Tooltip("Hình nút balo theo cấp balo (0 vải · 1 da · 2 leo núi · 3 thám hiểm).")]
        public Sprite[] bagByTier;
        public TMP_Text bagCount;
        public Color countColor = new Color32(255, 252, 244, 255);
        public Color countFullColor = new Color32(255, 132, 116, 255);
        [Tooltip("Nút balo mờ đi khi đang bận (câu cá, đang mở bảng khác).")]
        public CanvasGroup bagGroup;
        [Range(0f, 1f)] public float busyAlpha = 0.45f;

        int shown = -1;

        void OnEnable()
        {
            Instance = this;
            if (bagButton != null && Application.isPlaying) bagButton.onClick.AddListener(OnBag);
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (bagButton != null) bagButton.onClick.RemoveListener(OnBag);
        }

        void OnBag() => InventoryUI.RequestOpen();

        void Update()
        {
            if (!Application.isPlaying) return;
            if (shown != Progress.Version)
            {
                shown = Progress.Version;
                Set(moneyText, InventoryArt.Money(Progress.Money));
                if (moneyBox != null && moneyText != null)
                {
                    moneyText.ForceMeshUpdate();
                    float w = Mathf.Min(maxMoneyWidth, Mathf.Ceil(moneyText.preferredWidth) + moneyPad);
                    moneyBox.sizeDelta = new Vector2(w + 2f, moneyBox.sizeDelta.y);
                }
                int n = Backpack.Fish.Count, max = Backpack.Capacity;
                Set(bagCount, n + "/" + max);
                if (bagCount != null) bagCount.color = n >= max ? countFullColor : countColor;
                if (bagImage != null && bagByTier != null && bagByTier.Length > 0)
                    bagImage.sprite = bagByTier[Mathf.Clamp(Progress.BagTier, 0, bagByTier.Length - 1)];
            }
            if (bagGroup != null) bagGroup.alpha = InventoryUI.HudBusy ? busyAlpha : 1f;
        }

        static void Set(TMP_Text t, string s)
        {
            if (t == null) return;
            var px = t.GetComponent<PixelText>();
            if (px != null) px.Set(s); else t.text = s;
        }
    }
}
