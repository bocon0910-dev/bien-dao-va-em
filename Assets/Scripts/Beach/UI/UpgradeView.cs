using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Pixel;

namespace Beach.UI
{
    /// Bảng NÂNG CẤP của chú Ba trên Canvas (UI/View/UpgradePanel): 3 thẻ Cần câu / Balo / Lao.
    /// UpgradeUI (logic) gọi Refresh(tab) và nhận cú bấm qua các Action. Mọi khung, nút, chữ là GameObject trong scene.
    public class UpgradeView : MonoBehaviour
    {
        public static UpgradeView Instance { get; private set; }

        /// Nút mua / dùng + dòng trạng thái thay nút ("Đang dùng", "Tối đa").
        [Serializable]
        public class BuyBtn
        {
            public Button button;
            public Image image;
            public RectTransform coin;
            public PixelText price, label, status;
            public Image adIcon;      // biểu tượng ▶ quảng cáo (chỉ hàng cần quảng cáo dùng)
        }

        [Serializable]
        public class TabView
        {
            public RectTransform root;
            public Button button;
            public Image bg, hi, icon;
            public PixelText label;
            public Sprite iconOn, iconOff;
        }

        [Serializable]
        public class RodRow
        {
            public GameObject root;
            public Image frame, fill, icon, powerIcon, luckIcon;
            public PixelText name, power, luck;
            public BuyBtn buy;
        }

        [Serializable]
        public class StatRow
        {
            public GameObject root;
            public Image icon;
            public PixelText name, level, effect;
            public Image[] barOuter, barInner, barHi;
            public BuyBtn buy;
        }

        public UiPanel panel;
        public UiTip toast;
        public PixelText title, moneyText;
        public RectTransform moneyCoin;
        public Image headerRod;
        public Button closeButton, outsideButton;
        public TabView[] tabs = new TabView[0];

        [Header("Thẻ Cần câu")]
        public GameObject rodsGroup;
        public RodRow[] rods = new RodRow[0];
        public Sprite[] rodIcons = new Sprite[0];

        [Header("Thẻ Balo")]
        public GameObject bagGroup;
        public Image bagIconCur, bagIconNext;
        public TMP_Text bagArrow;
        public PixelText bagName, bagCapLabel, bagCapValue;
        public Image[] bagBarOuter, bagBarInner;
        public BuyBtn bagBuy;
        public Sprite[] bagIcons = new Sprite[0];

        [Header("Thẻ Lao")]
        public GameObject harpoonBuyGroup;
        public BuyBtn harpoonBuy;
        public GameObject harpoonStatsGroup;
        public StatRow[] stats = new StatRow[0];

        [Header("Màu")]
        public Sprite btnGreen, btnGrey, btnUse;
        public Color32 greenBody = new Color32(62, 150, 84, 255), greyBody = new Color32(70, 74, 92, 255), useBody = new Color32(52, 116, 108, 255);
        public Color32 textMain = new Color32(255, 252, 244, 255), textDim = new Color32(150, 164, 200, 255), gold = new Color32(255, 214, 80, 255);
        public Color32 cantAffordText = new Color32(150, 154, 170, 255), okText = new Color32(120, 236, 140, 255);
        public Color32 rowFrame = new Color32(52, 64, 108, 255), rowFill = new Color32(28, 34, 62, 255);
        public Color32 usedFrame = new Color32(120, 200, 140, 255), usedFill = new Color32(30, 52, 56, 255);
        public Color32 statWeight = new Color32(244, 110, 80, 255), statLuck = new Color32(120, 226, 110, 255);
        public Color32 barOffOuter = new Color32(18, 22, 40, 255), barOffInner = new Color32(38, 46, 78, 255);
        public Color32 bagBarOnOuter = new Color32(150, 96, 40, 255), bagBarOnInner = new Color32(238, 164, 74, 255);
        public Color32[] harpoonColors = { new Color32(244, 110, 80, 255), new Color32(255, 200, 80, 255), new Color32(150, 200, 255, 255) };
        public Color32 tabOnColor = new Color32(48, 62, 110, 255), tabOffColor = new Color32(26, 32, 58, 255);

        // ---- UpgradeUI đặt ----
        public Action<int> TabClicked, RodClicked, StatClicked;
        public Action BagClicked, HarpoonClicked, CloseClicked;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Bind(closeButton, () => CloseClicked?.Invoke());
            Bind(outsideButton, () => CloseClicked?.Invoke());
            for (int i = 0; i < tabs.Length; i++) { int k = i; Bind(tabs[i].button, () => TabClicked?.Invoke(k)); }
            for (int i = 0; i < rods.Length; i++) { int k = i; Bind(rods[i].buy.button, () => { int idx = RodIndex(k); if (idx >= 0) RodClicked?.Invoke(idx); }); }
            for (int i = 0; i < stats.Length; i++) { int k = i; Bind(stats[i].buy.button, () => StatClicked?.Invoke(k)); }
            Bind(bagBuy.button, () => BagClicked?.Invoke());
            Bind(harpoonBuy.button, () => HarpoonClicked?.Invoke());
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (!Application.isPlaying) return;
            if (closeButton != null) closeButton.onClick.RemoveAllListeners();
            if (outsideButton != null) outsideButton.onClick.RemoveAllListeners();
            foreach (var t in tabs) if (t.button != null) t.button.onClick.RemoveAllListeners();
            foreach (var r in rods) if (r.buy.button != null) r.buy.button.onClick.RemoveAllListeners();
            foreach (var r in stats) if (r.buy.button != null) r.buy.button.onClick.RemoveAllListeners();
            if (bagBuy.button != null) bagBuy.button.onClick.RemoveAllListeners();
            if (harpoonBuy.button != null) harpoonBuy.button.onClick.RemoveAllListeners();
        }

        void Bind(Button b, Action a)
        {
            if (b != null) b.onClick.AddListener(() => { if (!panel.JustOpened()) a(); });
        }

        // =====================================================================
        public void Refresh(int tab)
        {
            title.Set(Islands.Smith);
            string m = InventoryArt.Money(Progress.Money);
            moneyText.Set(m);
            moneyCoin.anchoredPosition = new Vector2(InventoryArt.CloseRect.x - 6 - PixelFont.Measure(m) - 10, -4);
            if (rodIcons.Length > 0) headerRod.sprite = rodIcons[Mathf.Clamp(Progress.RodTier, 0, rodIcons.Length - 1)];

            RefreshTabs(tab);
            rodsGroup.SetActive(tab == 0);
            bagGroup.SetActive(tab == 1);
            bool has = Progress.HasHarpoon;
            harpoonBuyGroup.SetActive(tab == 2 && !has);
            harpoonStatsGroup.SetActive(tab == 2 && has);
            if (tab == 0) RefreshRods();
            else if (tab == 1) RefreshBag();
            else if (!has) SetPrice(harpoonBuy, Progress.HarpoonPrice);
            else RefreshStats();
        }

        void RefreshTabs(int tab)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = tabs[i];
                var r = InventoryArt.TabRect(i, tabs.Length, tab);
                bool on = i == tab;
                t.root.anchoredPosition = new Vector2(r.x, -r.y);
                t.root.sizeDelta = new Vector2(r.width, r.height);
                // nền + vạch sáng theo bề rộng tab (tab đang chọn rộng ra đủ chứa biểu tượng + chữ)
                t.bg.rectTransform.sizeDelta = new Vector2(r.width, t.bg.rectTransform.sizeDelta.y);
                t.hi.rectTransform.sizeDelta = new Vector2(r.width - 2, t.hi.rectTransform.sizeDelta.y);
                t.bg.color = on ? tabOnColor : tabOffColor;
                t.hi.gameObject.SetActive(on);
                t.icon.sprite = on ? t.iconOn : t.iconOff;
                var ir = t.icon.rectTransform;
                string name = t.label.GetComponent<TMP_Text>().text;
                if (on)
                {
                    int tw = PixelFont.Measure(name), total = 12 + 3 + tw;
                    int x0 = (r.width - total) / 2;
                    ir.anchoredPosition = new Vector2(x0, -2);
                    ShopView.Vis(t.label, true);
                    Move(t.label, x0 + 12 + 3, 1);
                }
                else
                {
                    ir.anchoredPosition = new Vector2((r.width - 12) / 2, -2);
                    ShopView.Vis(t.label, false);
                }
            }
        }

        /// Chỉ số cần của hàng row: 4 hàng đầu = cần bán xu của đảo, hàng cuối = cần mở bằng quảng cáo (-1 nếu đảo không có).
        static int RodIndex(int row) => row < Progress.RodsPerIsland ? Progress.IslandRod0 + row : Progress.IslandAdRod;

        void RefreshRods()
        {
            for (int row = 0; row < rods.Length; row++)
            {
                var rr = rods[row];
                int i = RodIndex(row);
                bool ok = i >= 0 && i < Progress.Rods.Length;
                rr.root.SetActive(ok);
                if (!ok) continue;
                var rod = Progress.Rods[i];
                bool owned = Progress.OwnsRod(i), used = Progress.EquippedRod == i;
                rr.frame.color = used ? usedFrame : rowFrame;
                rr.fill.color = used ? usedFill : rowFill;
                if (rodIcons.Length > 0) rr.icon.sprite = rodIcons[Mathf.Clamp(i, 0, rodIcons.Length - 1)];
                rr.name.Set(rod.Name);
                ShopView.Tint(rr.name, i == 3 || i == 7 ? gold : textMain, null);

                int ix = 24, iy = 14, ty = iy + 1 - PixelFont.Above;
                string pw = Mathf.RoundToInt(rod.Power).ToString();
                rr.power.Set(pw);
                Move(rr.power, ix + 11, ty);
                ShopView.Tint(rr.power, statWeight, null);
                bool luck = rod.Luck > 0;
                rr.luckIcon.gameObject.SetActive(luck);
                ShopView.Vis(rr.luck, luck);
                if (luck)
                {
                    ix += 11 + PixelFont.Measure(pw) + 7;
                    rr.luckIcon.rectTransform.anchoredPosition = new Vector2(ix, -iy);
                    rr.luck.Set("+" + rod.Luck);
                    Move(rr.luck, ix + 11, ty);
                    ShopView.Tint(rr.luck, statLuck, null);
                }

                if (used) SetStatus(rr.buy, "Đang dùng");
                else if (owned) SetUse(rr.buy);
                else if (rod.AdUnlock) SetAd(rr.buy);
                else SetPrice(rr.buy, rod.Price);
            }
        }

        void RefreshBag()
        {
            var tiers = Progress.Bags;
            int cur = Progress.BagTier;
            bool max = cur >= tiers.Length - 1;
            int nxt = max ? cur : cur + 1;
            if (bagIcons.Length > 0)
            {
                bagIconCur.sprite = bagIcons[Mathf.Clamp(cur, 0, bagIcons.Length - 1)];
                bagIconNext.sprite = bagIcons[Mathf.Clamp(nxt, 0, bagIcons.Length - 1)];
            }
            bagIconNext.gameObject.SetActive(!max);
            bagArrow.gameObject.SetActive(!max);
            var t = tiers[nxt];
            bagName.Set(t.Name);
            ShopView.Tint(bagName, max ? textDim : textMain, null);
            bagCapValue.Set(max ? t.Capacity + " con" : tiers[cur].Capacity + " → " + t.Capacity + " con");
            Move(bagCapValue, 5 + PixelFont.Measure(bagCapLabel.GetComponent<TMP_Text>().text) + 4, 36);
            for (int k = 0; k < bagBarOuter.Length; k++)
            {
                bool vis = k < tiers.Length, on = k <= cur;
                bagBarOuter[k].gameObject.SetActive(vis);
                if (!vis) continue;
                bagBarOuter[k].color = on ? bagBarOnOuter : barOffOuter;
                bagBarInner[k].color = on ? bagBarOnInner : barOffInner;
            }
            if (max) SetStatus(bagBuy, "Tối đa");
            else SetPrice(bagBuy, t.Price);
        }

        void RefreshStats()
        {
            for (int i = 0; i < stats.Length; i++)
            {
                var s = stats[i];
                int lv = Progress.HarpoonStat(i);
                bool max = lv >= Progress.MaxStat;
                Color32 col = harpoonColors[i];
                s.name.Set(Progress.HarpoonStatNames[i]);
                string lvText = lv + "/" + Progress.MaxStat;
                s.level.Set(lvText);
                ShopView.Tint(s.level, max ? gold : textDim, null);
                for (int k = 0; k < s.barOuter.Length; k++)
                {
                    bool on = k < lv;
                    s.barOuter[k].color = on ? ShopView.Mul(col, 0.6f) : barOffOuter;
                    s.barInner[k].color = on ? col : barOffInner;
                    s.barHi[k].gameObject.SetActive(on);
                    s.barHi[k].color = Color32.Lerp(col, new Color32(255, 255, 255, 255), 0.45f);
                }
                string unit = i == 1 ? " px" : i == 2 ? " s" : "";
                s.effect.Set(max ? Effect(i, lv) + unit : Effect(i, lv) + " → " + Effect(i, lv + 1) + unit);
                ShopView.Tint(s.effect, max ? gold : textMain, null);
                if (max) SetStatus(s.buy, "Tối đa");
                else SetPrice(s.buy, Progress.HarpoonStatPrice(i));
            }
        }

        static string Num(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        static string Effect(int i, int lv)
        {
            switch (i)
            {
                case 0: return Num(Progress.HarpoonDamageAt(lv));
                case 1: return Mathf.RoundToInt(Progress.HarpoonRangeAt(lv)).ToString();
                default: return Progress.HarpoonCooldownAt(lv).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            }
        }

        // ---- nút ----
        /// Nút "Xem QC": ▶ + chữ, cùng chỗ với giá / "Dùng". Màu nút = màu "mua được" (xem quảng cáo luôn được).
        void SetAd(BuyBtn b)
        {
            b.button.gameObject.SetActive(true);
            ShopView.Vis(b.status, false);
            b.coin.gameObject.SetActive(false); ShopView.Vis(b.price, false);
            ShopView.Vis(b.label, true);
            b.label.Set("Xem QC");
            Move(b.label, 5, 4 - PixelFont.Above);
            b.image.sprite = btnGreen;
            ShopView.Tint(b.label, textMain, ShopView.Mul(greenBody, 0.45f));
            if (b.adIcon != null) b.adIcon.gameObject.SetActive(true);
        }

        void SetPrice(BuyBtn b, int price)
        {
            bool can = Progress.Money >= price;
            Color32 bc = can ? greenBody : greyBody;
            if (b.adIcon != null) b.adIcon.gameObject.SetActive(false);
            b.button.gameObject.SetActive(true);
            ShopView.Vis(b.status, false);
            ShopView.Vis(b.label, false);
            b.coin.gameObject.SetActive(true); ShopView.Vis(b.price, true);
            b.image.sprite = can ? btnGreen : btnGrey;
            string p = InventoryArt.Money(price);
            int w = PixelFont.Measure(p) + 10;
            int x = ((int)b.button.GetComponent<RectTransform>().sizeDelta.x - w) / 2;
            b.coin.anchoredPosition = new Vector2(x, -4);
            b.price.Set(p);
            Move(b.price, x + 10, 5 - PixelFont.Above);
            ShopView.Tint(b.price, can ? textMain : cantAffordText, ShopView.Mul(bc, 0.45f));
        }

        void SetUse(BuyBtn b)
        {
            if (b.adIcon != null) b.adIcon.gameObject.SetActive(false);
            b.label.Set("Dùng");
            Move(b.label, 0, 4 - PixelFont.Above);
            b.button.gameObject.SetActive(true);
            ShopView.Vis(b.status, false);
            b.coin.gameObject.SetActive(false); ShopView.Vis(b.price, false);
            ShopView.Vis(b.label, true);
            b.image.sprite = btnUse;
            ShopView.Tint(b.label, textMain, ShopView.Mul(useBody, 0.45f));
        }

        void SetStatus(BuyBtn b, string text)
        {
            if (b.adIcon != null) b.adIcon.gameObject.SetActive(false);
            b.button.gameObject.SetActive(false);
            ShopView.Vis(b.status, true);
            b.status.Set(text);
            ShopView.Tint(b.status, okText, null);
        }

        /// Dời chữ (cả chữ lót) tới (x, top) so với góc trên-trái của cha.
        static void Move(PixelText t, float x, float top)
        {
            var a = t.GetComponent<RectTransform>();
            a.anchoredPosition = new Vector2(x, -top);
            if (t.under != null) t.under.rectTransform.anchoredPosition = new Vector2(x, -top - (t.shadow ? 1 : 0));
        }

        // ---- xem thử: chuột phải vào component UpgradeView ----
        [ContextMenu("Xem thử: thẻ Cần câu")] void PreviewRods() => Preview(0);
        [ContextMenu("Xem thử: thẻ Balo")] void PreviewBag() => Preview(1);
        [ContextMenu("Xem thử: thẻ Lao")] void PreviewHarpoon() => Preview(2);

        void Preview(int tab)
        {
            if (Application.isPlaying && UpgradeUI.PreviewOpen(tab)) return;
            Refresh(tab);
            panel.previewInEditor = true;
        }
    }
}
