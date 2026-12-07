using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// Bảng BÁN CÁ của ông Tư trên Canvas (UI/View/ShopPanel). ShopUI (logic) gọi Refresh(...) và nhận cú bấm qua các Action.
    /// Mọi thứ (khung, nút, 10 ô cá, chữ, màu) là GameObject trong scene để chỉnh tay; ShopUI chỉ đổi nội dung các ô.
    public class ShopView : MonoBehaviour
    {
        public static ShopView Instance { get; private set; }

        [Serializable]
        public class BtnStyle
        {
            public Sprite sprite;
            [Tooltip("Màu thân nút (bóng chữ = màu này × 0,45).")] public Color32 body = new Color32(60, 80, 136, 255);
            public Color32 label = new Color32(255, 252, 244, 255);
        }

        /// Một ô cá (dùng lại cho cả 10 ô: có cá / ô trống / ô khoá).
        [Serializable]
        public class SlotView
        {
            public RectTransform root;
            public Button button;
            public Image frame, fill, edgeTop, edgeLeft, glow, fish, rarityLine, star, tagBg, coin, border, check, lockIcon;
            public TMP_Text priceText;
        }

        public UiPanel panel;
        public UiTip toast;
        public PixelText title, moneyText, emptyText, pageText, totalText;
        public RectTransform moneyCoin;
        public Button closeButton, outsideButton, prevButton, nextButton, allButton, sellButton;
        public Image prevImage, nextImage, allImage, sellImage;
        public PixelText prevLabel, nextLabel, allLabel, sellLabel;
        public SlotView[] slots = new SlotView[0];

        [Header("Kiểu nút")]
        public BtnStyle pagerOn = new BtnStyle(), pagerOff = new BtnStyle();
        public BtnStyle allEmpty = new BtnStyle(), allPicked = new BtnStyle(), allNormal = new BtnStyle();
        public BtnStyle sellOn = new BtnStyle(), sellOff = new BtnStyle();
        public Color32 pagerOffLabel = new Color32(150, 164, 200, 255), allEmptyLabel = new Color32(150, 164, 200, 255), sellOffLabel = new Color32(140, 144, 160, 255);

        [Header("Màu ô cá")]
        public Color32 slotBg = new Color32(34, 42, 76, 255);
        public Color32 slotIn = new Color32(26, 32, 60, 255), slotEdge = new Color32(52, 64, 108, 255);
        public Color32 lockedFrame = new Color32(30, 34, 54, 255), lockedFill = new Color32(16, 18, 32, 255);
        public Color32 checkedTint = new Color32(80, 200, 110, 255);
        public Color32 checkedBorder = new Color32(120, 236, 140, 255);
        [Range(0f, 1f)] public float checkedMix = 0.25f, glowMix = 0.22f, frameDim = 0.55f;
        public Color32 gold = new Color32(255, 214, 80, 255), textDim = new Color32(150, 164, 200, 255);

        // ---- ShopUI đặt ----
        public Action<int> SlotClicked;
        public Action PrevClicked, NextClicked, AllClicked, SellClicked, CloseClicked;

        static readonly Dictionary<int, Sprite> fallbackIcons = new Dictionary<int, Sprite>();

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Bind(closeButton, () => CloseClicked?.Invoke());
            Bind(outsideButton, () => CloseClicked?.Invoke());
            Bind(prevButton, () => PrevClicked?.Invoke());
            Bind(nextButton, () => NextClicked?.Invoke());
            Bind(allButton, () => AllClicked?.Invoke());
            Bind(sellButton, () => SellClicked?.Invoke());
            for (int i = 0; i < slots.Length; i++)
            {
                int k = i;
                if (slots[i] != null) Bind(slots[i].button, () => SlotClicked?.Invoke(k));
            }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (!Application.isPlaying) return;
            foreach (var b in new[] { closeButton, outsideButton, prevButton, nextButton, allButton, sellButton }) if (b != null) b.onClick.RemoveAllListeners();
            foreach (var s in slots) if (s != null && s.button != null) s.button.onClick.RemoveAllListeners();
        }

        void Bind(Button b, Action a)
        {
            if (b != null) b.onClick.AddListener(() => { if (!panel.JustOpened()) a(); });
        }

        // =====================================================================
        //  Cập nhật nội dung
        // =====================================================================
        public void Refresh(int page, HashSet<int> picked, IReadOnlyList<Catch> fish, int capacity)
        {
            title.Set(Islands.Buyer);
            SetMoney();

            bool none = fish.Count == 0;
            Vis(emptyText, none);
            int perPage = slots.Length;
            for (int s = 0; s < slots.Length; s++)
            {
                var sv = slots[s];
                int i = page * perPage + s;
                if (i < fish.Count) SetFish(sv, fish[i], picked.Contains(i));
                else if (!none) SetEmpty(sv, i >= capacity);
                else sv.root.gameObject.SetActive(false);
            }

            int pages = InventoryArt.Pages(Mathf.Max(fish.Count, 1));
            bool pager = pages > 1;
            prevButton.gameObject.SetActive(pager); nextButton.gameObject.SetActive(pager); Vis(pageText, pager);
            if (pager)
            {
                Style(prevImage, prevLabel, page > 0 ? pagerOn : pagerOff, page > 0 ? pagerOn.label : pagerOffLabel);
                Style(nextImage, nextLabel, page < pages - 1 ? pagerOn : pagerOff, page < pages - 1 ? pagerOn.label : pagerOffLabel);
                pageText.Set("Trang " + (page + 1) + "/" + pages);
            }

            bool all = !none && picked.Count == fish.Count;
            var st = none ? allEmpty : all ? allPicked : allNormal;
            Style(allImage, allLabel, st, none ? allEmptyLabel : st.label);

            int total = 0;
            foreach (int i in picked) if (i < fish.Count) total += FishData.Price(fish[i]);
            totalText.Set(InventoryArt.Money(total));
            Tint(totalText, total > 0 ? gold : textDim, null);
            bool can = picked.Count > 0;
            Style(sellImage, sellLabel, can ? sellOn : sellOff, can ? sellOn.label : sellOffLabel);
        }

        void SetMoney()
        {
            string m = InventoryArt.Money(Progress.Money);
            moneyText.Set(m);
            int w = PixelFont.Measure(m);
            // chữ canh phải tới mép trái nút đóng − 6; đồng xu nằm trước chữ
            moneyCoin.anchoredPosition = new Vector2(InventoryArt.CloseRect.x - 6 - w - 10, -4);
        }

        void SetFish(SlotView sv, Catch k, bool on)
        {
            sv.root.gameObject.SetActive(true);
            Color32 rc = FishData.RarityColor(k.Species.Rarity);
            sv.frame.color = Mul(rc, frameDim);
            sv.fill.color = on ? Color32.Lerp(slotBg, checkedTint, checkedMix) : slotBg;
            sv.edgeTop.gameObject.SetActive(true); sv.edgeLeft.gameObject.SetActive(true);
            sv.edgeTop.color = sv.edgeLeft.color = slotIn;
            sv.glow.gameObject.SetActive(true); sv.glow.color = Color32.Lerp(slotBg, rc, glowMix);
            sv.rarityLine.gameObject.SetActive(true); sv.rarityLine.color = rc;
            sv.lockIcon.gameObject.SetActive(false);

            // hình cá: PNG đã xuất (cỡ lớn nhất còn vừa ô), thiếu thì vẽ như cũ
            var sp = IconSprite(k.Species, sv.root.sizeDelta.x - 6, 17);
            sv.fish.gameObject.SetActive(sp != null);
            if (sp != null)
            {
                sv.fish.sprite = sp;
                int w = Mathf.RoundToInt(sp.rect.width), h = Mathf.RoundToInt(sp.rect.height);
                var r = sv.fish.rectTransform;
                r.sizeDelta = new Vector2(w, h);
                r.anchoredPosition = new Vector2(Mathf.Floor(sv.root.sizeDelta.x / 2f) - w / 2, -(10 - h / 2));
            }
            sv.star.gameObject.SetActive(k.Big);

            string p = InventoryArt.Money(FishData.Price(k));
            int tw = PixelFont.Measure(p) + 9;
            float px = sv.root.sizeDelta.x - 3 - tw, py = sv.root.sizeDelta.y - 12;
            sv.tagBg.gameObject.SetActive(true); sv.coin.gameObject.SetActive(true); sv.priceText.gameObject.SetActive(true);
            sv.tagBg.rectTransform.anchoredPosition = new Vector2(px - 1, -(py - 1));
            sv.tagBg.rectTransform.sizeDelta = new Vector2(tw + 2, 10);
            sv.coin.rectTransform.anchoredPosition = new Vector2(px, -py);
            sv.priceText.rectTransform.anchoredPosition = new Vector2(px + 9, -(py + 1 - PixelFont.Above));
            sv.priceText.text = p;
            sv.border.gameObject.SetActive(on); sv.border.color = checkedBorder;
            sv.check.gameObject.SetActive(on);
            sv.button.interactable = true;
        }

        void SetEmpty(SlotView sv, bool locked)
        {
            sv.root.gameObject.SetActive(true);
            sv.frame.color = locked ? lockedFrame : slotEdge;
            sv.fill.color = locked ? lockedFill : slotIn;
            foreach (var g in new Graphic[] { sv.edgeTop, sv.edgeLeft, sv.glow, sv.fish, sv.rarityLine, sv.star, sv.tagBg, sv.coin, sv.priceText, sv.border, sv.check })
                if (g != null) g.gameObject.SetActive(false);
            sv.lockIcon.gameObject.SetActive(locked);
            sv.button.interactable = false;
        }

        Sprite IconSprite(FishSpecies sp, float maxW, float maxH)
        {
            var a = FishSpriteAsset.Instance;
            if (a != null && sp.Id >= 0 && sp.Id < a.species.Length && a.species[sp.Id] != null && a.species[sp.Id].body != null)
            {
                Sprite best = null, smallest = null;
                foreach (var s in a.species[sp.Id].body)
                {
                    if (s == null) continue;
                    if (smallest == null || s.rect.width * s.rect.height < smallest.rect.width * smallest.rect.height) smallest = s;
                    if (s.rect.width <= maxW && s.rect.height <= maxH && (best == null || s.rect.width > best.rect.width)) best = s;
                }
                if (best != null || smallest != null) return best != null ? best : smallest;
            }
            if (!fallbackIcons.TryGetValue(sp.Id, out var fb) || fb == null)
            {
                var c = FishData.Icon(sp, (int)maxW, (int)maxH);
                fb = c.ToSprite(c.W / 2f, c.H / 2f);
                fallbackIcons[sp.Id] = fb;
            }
            return fb;
        }

        // =====================================================================
        public static Color32 Mul(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        public static void Vis(PixelText t, bool on)
        {
            t.gameObject.SetActive(on);
            if (t.under != null) t.under.gameObject.SetActive(on);
        }

        /// Đổi màu chữ chính (và chữ lót nếu có shadow ≠ null).
        public static void Tint(PixelText t, Color32 main, Color32? shadow)
        {
            t.GetComponent<TMP_Text>().color = main;
            if (shadow.HasValue && t.under != null) t.under.color = shadow.Value;
        }

        static void Style(Image img, PixelText label, BtnStyle s, Color32 labelCol)
        {
            if (s.sprite != null) img.sprite = s.sprite;
            Tint(label, labelCol, Mul(s.body, 0.45f));
        }

        // ---- xem thử: chuột phải vào component ShopView ----
        [ContextMenu("Xem thử: bảng bán cá (có cá mẫu)")]
        void PreviewFull()
        {
            if (Application.isPlaying && ShopUI.PreviewOpen()) return;
            var list = new List<Catch>();
            var all = FishData.All;
            for (int i = 0; i < 13 && all.Length > 0; i++)
            {
                var sp = all[(i * 5) % all.Length];
                float cm = Mathf.Lerp(sp.MinCm, sp.MaxCm, 0.4f);
                float ratio = cm / sp.MaxCm;
                list.Add(new Catch { Species = sp, Cm = Mathf.RoundToInt(cm), Kg = sp.KgAtMax * ratio * ratio * ratio, Big = i % 4 == 1, Place = "" });
            }
            var picked = new HashSet<int> { 0, 2 };
            Refresh(0, picked, list, 15);
            panel.previewInEditor = true;
        }

        [ContextMenu("Xem thử: balo trống")]
        void PreviewEmpty()
        {
            Refresh(0, new HashSet<int>(), new List<Catch>(), 10);
            panel.previewInEditor = true;
        }
    }
}
