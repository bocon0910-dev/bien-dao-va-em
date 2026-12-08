using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Pixel;

namespace Beach.UI
{
    /// Bảng mua thuyền của chú Sáu trên Canvas (BoatShopUI giữ logic, bảng này chỉ hiển thị + báo nút bấm).
    /// Mọi thứ nằm sẵn trong scene (UI/View/BoatShop): khung, 4 thẻ thuyền, nút, chữ, màu – chỉnh tay được.
    /// Chuột phải component → "Xem thử …" để xem mà không cần ra bến.
    public class BoatShopView : MonoBehaviour
    {
        public static BoatShopView Instance { get; private set; }

        /// Một kiểu nút: hình + màu chữ + màu bóng chữ.
        [System.Serializable]
        public struct Look { public Sprite sprite; public Color32 label, shadow; }

        /// Dữ liệu một thẻ thuyền (BoatShopUI điền từ Progress / BoatTypes).
        public struct CardData
        {
            public int boat; public string name; public int hp, speed, bonusPct; public string reach, price;
            public bool owned, equipped, broken, canBuy, ad;   // ad: mở bằng xem quảng cáo (nút "Xem QC" thay cho giá)
        }

        /// Các phần của một thẻ thuyền.
        [System.Serializable]
        public class Card
        {
            public Image border, icon;
            public PixelText nameText, brokenText, hpText, speedText, bonusText, reachText, equippedText;
            public Button button; public Image buttonImage;
            public PixelText buttonLabel, priceText; public Image coin;
            [System.NonSerialized] public int boat;
        }

        public UiPanel panel;
        public Button closeButton, outsideButton;
        public PixelText moneyText; public Image moneyCoin;
        public UiTip toast;
        public Card[] cards;
        [Tooltip("Hình minh hoạ thuyền theo số loại thuyền (0 chèo, 1 máy, 2 tàu cá, 3 tàu phá băng, 4 buồm).")]
        public Sprite[] boatIcons;
        [Tooltip("Hình đồng xu (nút mua) và hình quảng cáo (nút 'Xem QC' của thuyền mở bằng quảng cáo) – cùng một ô Image trên nút.")]
        public Sprite coinSprite, adSprite;
        [Tooltip("Chữ trên nút của thuyền mở bằng quảng cáo.")]
        public string adLabel = "Xem QC";

        [Header("Kích thước ô hình / vị trí (px)")]
        public Vector2 boxSize = new Vector2(58, 38);
        public int buttonWidth = 50;
        public float closeRightX = 112f;     // mép phải chữ tiền = CloseRect.x - 6

        [Header("Danh sách cuộn (màn hình thấp không đủ chỗ cho cả 4 thẻ → lăn chuột / vuốt)")]
        [Tooltip("Khung cuộn Body/List (ScrollRect + RectMask2D) chứa List/Content/Card0..3. Dựng bằng menu BienDao/Giao diện/Bảng Mua thuyền: danh sách cuộn.")]
        public ScrollRect list;
        [Tooltip("Chiều cao thân bảng khi màn hình đủ chỗ (px) – đủ cả 4 thẻ, không cần cuộn.")]
        public int fullHeight = 356;
        [Tooltip("Màn thấp hơn: thân bảng = chiều cao màn hình trừ chừng này (px, tổng trên + dưới).")]
        public int screenMargin = 16;
        [Tooltip("Phần đầu bảng phía trên danh sách (tiêu đề + dòng gợi ý, px).")]
        public int headerHeight = 38;
        [Tooltip("Lề dưới danh sách (px).")]
        public int bottomPad = 6;

        [Header("Màu viền thẻ")]
        public Color32 borderEquipped = new Color32(120, 236, 140, 255), borderOwned = new Color32(110, 140, 200, 255), borderLocked = new Color32(52, 64, 108, 255);
        [Header("Màu chữ")]
        public Color32 bonusColor = new Color32(255, 214, 80, 255), startColor = new Color32(150, 164, 200, 255);
        [Header("Nút")]
        public Look lookUse, lookBuyOn, lookBuyOff;
        public Color32 priceOn = new Color32(255, 252, 244, 255), priceOff = new Color32(150, 154, 170, 255);

        /// BoatShopUI đặt: bấm đóng / bấm nút của thuyền có số loại `boat`.
        public System.Action CloseClicked;
        public System.Action<int> BoatClicked;

        UnityEngine.Events.UnityAction[] slotActions;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            if (closeButton != null) closeButton.onClick.AddListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.AddListener(OnClose);
            slotActions = new UnityEngine.Events.UnityAction[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                int s = i;
                slotActions[i] = () => { if (!panel.JustOpened()) BoatClicked?.Invoke(cards[s].boat); };
                if (cards[i].button != null) cards[i].button.onClick.AddListener(slotActions[i]);
            }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (closeButton != null) closeButton.onClick.RemoveListener(OnClose);
            if (outsideButton != null) outsideButton.onClick.RemoveListener(OnClose);
            if (slotActions != null)
                for (int i = 0; i < cards.Length && i < slotActions.Length; i++)
                    if (cards[i].button != null) cards[i].button.onClick.RemoveListener(slotActions[i]);
            slotActions = null;
        }

        void OnClose() { if (!panel.JustOpened()) CloseClicked?.Invoke(); }

        public void Show()
        {
            Fit();
            if (list != null) { list.StopMovement(); list.verticalNormalizedPosition = 1f; }   // mở lại luôn ở đầu danh sách
            panel.Show();
        }
        public void Hide() => panel.Hide();

        int fittedH = -1;
        void Update() { if (panel != null && panel.Shown && fittedH != BeachLayout.ViewH) Fit(); }   // xoay / đổi cỡ cửa sổ lúc đang mở

        /// Thu thấp thân bảng cho vừa màn hình; phần thẻ còn lại cuộn trong List. Màn đủ cao → đúng fullHeight, không cuộn.
        void Fit()
        {
            if (list == null || panel == null || panel.body == null) return;
            fittedH = BeachLayout.ViewH;
            int h = Mathf.Min(fullHeight, BeachLayout.ViewH - screenMargin) & ~1;    // số chẵn: thân bảng đặt giữa vẫn trúng pixel
            var body = panel.body;
            body.sizeDelta = new Vector2(body.sizeDelta.x, h);
            var vp = (RectTransform)list.transform;
            vp.sizeDelta = new Vector2(vp.sizeDelta.x, h - headerHeight - bottomPad);
            if (toast != null) { var tr = (RectTransform)toast.transform; tr.anchoredPosition = new Vector2(tr.anchoredPosition.x, h / 2 + 4); }
        }

        /// Tâm nút của thẻ `slot`, tính bằng px giao diện so với tâm màn hình, y hướng XUỐNG như mọi TutorialPoint
        /// (cho bàn tay hướng dẫn); null nếu nút đang bị cuộn khuất.
        public Vector2? ButtonCenter(int slot)
        {
            if (slot < 0 || slot >= cards.Length || cards[slot].button == null) return null;
            var b = (RectTransform)cards[slot].button.transform;
            Vector3 w = b.TransformPoint(b.rect.center);
            if (list != null)
            {
                var vp = (RectTransform)list.transform;
                Vector2 local = vp.InverseTransformPoint(w);
                if (!vp.rect.Contains(local)) return null;
            }
            var canvas = GetComponentInParent<Canvas>();
            float s = canvas != null ? canvas.scaleFactor : 1f;
            return new Vector2((w.x - Screen.width * 0.5f) / s, (Screen.height * 0.5f - w.y) / s);
        }
        public void Toast(string text, Color32 col) { if (toast != null) toast.Show(text, col); }

        public void SetMoney(string m)
        {
            moneyText.Set(m);
            if (moneyCoin != null)
            {
                int mx = Mathf.RoundToInt(closeRightX) - PixelFont.Measure(m);
                var r = moneyCoin.rectTransform;
                r.anchoredPosition = new Vector2(mx - 10, -4);
            }
        }

        static void On(PixelText t, bool on)
        {
            if (t == null) return;
            t.gameObject.SetActive(on);
            if (t.under != null) t.under.gameObject.SetActive(on);
        }
        static void Col(PixelText t, Color32 main) { t.GetComponent<TMP_Text>().color = main; }
        static void Apply(Image img, PixelText label, Look l)
        {
            img.sprite = l.sprite;
            var t = label.GetComponent<TMP_Text>(); t.color = l.label;
            if (label.under != null) label.under.color = l.shadow;
        }

        public void SetCard(int slot, CardData d)
        {
            var c = cards[slot];
            c.boat = d.boat;
            c.border.color = d.equipped ? borderEquipped : d.owned ? borderOwned : borderLocked;

            Sprite ic = boatIcons != null && d.boat >= 0 && d.boat < boatIcons.Length ? boatIcons[d.boat] : null;
            c.icon.sprite = ic; c.icon.enabled = ic != null;
            if (ic != null)
            {
                var r = c.icon.rectTransform;
                r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
                r.sizeDelta = ic.rect.size;
                r.anchoredPosition = new Vector2((int)(boxSize.x - ic.rect.width) / 2, -((int)(boxSize.y - ic.rect.height) / 2));
            }

            c.nameText.Set(d.name);
            On(c.brokenText, d.broken);
            c.hpText.Set(d.hp.ToString());
            c.speedText.Set(d.speed.ToString());
            if (d.bonusPct > 0) { c.bonusText.Set("Câu +" + d.bonusPct + "%"); Col(c.bonusText, bonusColor); }
            else { c.bonusText.Set("Khởi đầu"); Col(c.bonusText, startColor); }
            c.reachText.Set(d.reach);

            On(c.equippedText, d.equipped);
            c.button.gameObject.SetActive(!d.equipped);
            if (d.equipped) return;
            if (d.owned)
            {
                Apply(c.buttonImage, c.buttonLabel, lookUse);
                On(c.buttonLabel, true); On(c.priceText, false); c.coin.gameObject.SetActive(false);
                c.buttonLabel.Set("Dùng");
            }
            else
            {
                var l = d.canBuy ? lookBuyOn : lookBuyOff;
                Apply(c.buttonImage, c.buttonLabel, l);
                On(c.buttonLabel, false);
                On(c.priceText, true); c.coin.gameObject.SetActive(true);
                var coinSp = d.ad ? adSprite : coinSprite;
                if (coinSp != null) c.coin.sprite = coinSp;
                c.priceText.Set(d.ad ? adLabel : d.price);
                Col(c.priceText, d.canBuy ? priceOn : priceOff);
                if (c.priceText.under != null) c.priceText.under.color = l.shadow;
                int w = PixelFont.Measure(d.ad ? adLabel : d.price) + 10;
                int x = (buttonWidth - w) / 2;
                c.coin.rectTransform.anchoredPosition = new Vector2(x, -4);
                var pr = c.priceText.GetComponent<RectTransform>();
                pr.anchoredPosition = new Vector2(x + 10, pr.anchoredPosition.y);
                if (c.priceText.under != null) c.priceText.under.rectTransform.anchoredPosition = new Vector2(x + 10, pr.anchoredPosition.y - 1);
            }
        }

        // ---- xem thử: chuột phải vào component BoatShopView trong Inspector ----
        [ContextMenu("Xem thử: 3 thuyền (đang dùng / đã có / chưa đủ tiền)")]
        void PreviewMenu()
        {
            Preview();
            if (Application.isPlaying) panel.Show(); else panel.previewInEditor = true;
        }

        /// Điền dữ liệu mẫu (builder cũng gọi để bảng trong scene có sẵn nội dung).
        public void Preview()
        {
            SetMoney("1.250");
            if (cards == null || cards.Length < 3) return;
            SetCard(0, new CardData { boat = 0, name = "Thuyền chèo", hp = 100, speed = 40, bonusPct = 0, reach = "Tới 200 m", price = "0", owned = true, equipped = true });
            SetCard(1, new CardData { boat = 1, name = "Thuyền máy", hp = 220, speed = 70, bonusPct = 5, reach = "Tới 600 m", price = "1.200", owned = true });
            SetCard(2, new CardData { boat = 2, name = "Tàu cá", hp = 400, speed = 90, bonusPct = 10, reach = "Tới 1500 m", price = "8.000", canBuy = false });
            if (cards.Length > 3) SetCard(3, new CardData { boat = 4, name = "Thuyền buồm", hp = 260, speed = 68, bonusPct = 6, reach = "Tới 600 m", price = "0", canBuy = true, ad = true });
        }
    }
}
