using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// Bảng balo trên Canvas (UI/View/Inventory): khung, 2 tab, 10 ô cá / vật phẩm, nút lật trang, cửa sổ thông tin + nút Thả.
    /// InventoryUI (logic) giữ trạng thái (tab, trang, ô chọn) và gọi Render(...); bấm nút → các sự kiện bên dưới đưa về InventoryUI.
    /// Chỉnh tay mọi thứ trong scene (vị trí, màu, chữ). Hình = PNG trong Assets/Art/UI/Inventory (dựng bằng menu Giao diện → 6).
    public class InventoryView : MonoBehaviour
    {
        public static InventoryView Instance { get; private set; }

        [Serializable]
        public class SlotUi
        {
            public RectTransform rt;
            public Button button;
            public Image bg, icon, star, selected;
        }

        [Serializable]
        public class TabUi
        {
            public RectTransform rt;
            public Button button;
            public Image bg, icon;
            public PixelText label;
            public Sprite iconOn, iconOff;
        }

        [Serializable]
        public class Row { public PixelText label, value; }

        public UiPanel panel;

        [Header("Chạm")]
        public Button outsideButton;
        public Button bodyButton;
        public Button closeButton;
        public Button prevButton, nextButton;
        public Button infoButton, releaseButton;

        [Header("Đầu bảng")]
        public Image bagIcon;
        [Tooltip("Hình balo theo cấp (0 vải · 1 da · 2 leo núi · 3 thám hiểm).")]
        public Sprite[] bagIcons;
        public PixelText count;
        public Color countColor = new Color32(150, 164, 200, 255), countFullColor = new Color32(255, 132, 116, 255);

        [Header("Tab")]
        public TabUi[] tabs;
        public Sprite tabOn, tabOff;
        [Tooltip("x đầu, y, cao, tổng bề ngang vùng tab, bề ngang tab chỉ có icon, khe giữa tab.")]
        public float tabX = 6, tabY = 19, tabH = 15, tabTotalW = 124, tabIconW = 24, tabGap = 2;
        public float tabIconY = 2, tabLabelY = 1, tabIconGap = 3;

        [Header("Ô")]
        public SlotUi[] slots;
        [Tooltip("Nền ô cá theo độ hiếm (thường · lạ · hiếm · cực hiếm · huyền thoại).")]
        public Sprite[] fishSlotByRarity;
        public Sprite emptySlot, lockedSlot, itemSlot;
        [Tooltip("Cỡ tối đa (px) của hình cá trong ô. Hình cá = PNG trong file loài; lớn hơn thì thu nhỏ cho vừa.")]
        public Vector2 fishIconMax = new Vector2(56, 22);
        [Tooltip("Hình cần câu theo cấp.")]
        public Sprite[] rodIcons;
        public Vector2 fishIconCenter = new Vector2(30, 13);

        [Header("Lật trang")]
        public RectTransform pager;
        public Image prevImage, nextImage;
        public PixelText prevLabel, nextLabel, pageText;
        public Sprite pagerOn, pagerOff;
        public Color pagerLabelOn = new Color32(255, 252, 244, 255), pagerLabelOff = new Color32(150, 164, 200, 255);
        public Color32 pagerOnCol = new Color32(60, 80, 136, 255), pagerOffCol = new Color32(40, 46, 70, 255);

        [Header("Cửa sổ thông tin")]
        public RectTransform info;
        public Image infoBg;
        [Tooltip("Khung theo độ hiếm; cuối cùng là khung vật phẩm.")]
        public Sprite[] infoBgByRarity;
        public Sprite infoBgItem;
        public float fishInfoH = 80, itemInfoH = 60;
        public PixelText nameText, rarityText;
        public Image[] stars;
        [Tooltip("Hình sao theo độ hiếm (0..4).")] public Sprite[] starSprites;
        public Row[] rows;
        public float[] fishRowTop = { 27, 39, 51, 63 };
        public float[] itemRowTop = { 16, 29, 42 };
        [Tooltip("Khe giữa nhãn và giá trị (px, tính từ cuối chữ nhãn).")]
        public float fieldGap = 3;
        public Image releaseImage;
        public PixelText releaseLabel;
        public Sprite releaseOff, releaseOn;
        public Color32 releaseCol = new Color32(52, 116, 108, 255), releaseConfirmCol = new Color32(196, 56, 62, 255);
        public Vector4 releaseRect = new Vector4(96, 61, 26, 14), releaseConfirmRect = new Vector4(86, 61, 36, 14);
        public Color valueColor = new Color32(255, 252, 244, 255), dimColor = new Color32(150, 164, 200, 255);

        // ---- sự kiện → InventoryUI ----
        public Action Closed, Outside, BodyTapped, InfoTapped, ReleaseTapped, PrevTapped, NextTapped;
        public Action<int> TabTapped, SlotTapped;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Hook(outsideButton, () => { if (Live) Outside?.Invoke(); });
            Hook(bodyButton, () => { if (Live) BodyTapped?.Invoke(); });
            Hook(closeButton, () => { if (Live) Closed?.Invoke(); });
            Hook(prevButton, () => { if (Live) PrevTapped?.Invoke(); });
            Hook(nextButton, () => { if (Live) NextTapped?.Invoke(); });
            Hook(infoButton, () => { if (Live) InfoTapped?.Invoke(); });
            Hook(releaseButton, () => { if (Live) ReleaseTapped?.Invoke(); });
            for (int i = 0; tabs != null && i < tabs.Length; i++) { int k = i; Hook(tabs[i].button, () => { if (Live) TabTapped?.Invoke(k); }); }
            for (int i = 0; slots != null && i < slots.Length; i++) { int k = i; Hook(slots[i].button, () => { if (Live) SlotTapped?.Invoke(k); }); }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (!Application.isPlaying) return;
            Unhook(outsideButton); Unhook(bodyButton); Unhook(closeButton); Unhook(prevButton); Unhook(nextButton);
            Unhook(infoButton); Unhook(releaseButton);
            for (int i = 0; tabs != null && i < tabs.Length; i++) Unhook(tabs[i].button);
            for (int i = 0; slots != null && i < slots.Length; i++) Unhook(slots[i].button);
        }

        bool Live => panel != null && panel.Shown && !panel.JustOpened();

        static void Hook(Button b, UnityEngine.Events.UnityAction a) { if (b != null) b.onClick.AddListener(a); }
        static void Unhook(Button b) { if (b != null) b.onClick.RemoveAllListeners(); }

        public void Show() => panel.Show();
        public void Hide() => panel.Hide();

        // =====================================================================
        /// tab: 0 = cá, 1 = vật phẩm. selected: chỉ số tuyệt đối (-1 = không).
        public void Render(int tab, int page, int selected, bool confirmRelease, IReadOnlyList<Catch> fish, int capacity)
        {
            int perPage = slots.Length;
            int pages = Mathf.Max(1, (capacity + perPage - 1) / perPage);

            // đầu bảng
            if (bagIcon != null && bagIcons != null && bagIcons.Length > 0)
                bagIcon.sprite = bagIcons[Mathf.Clamp(Progress.BagTier, 0, bagIcons.Length - 1)];
            if (count != null)
            {
                count.gameObject.SetActive(tab == 0);
                if (tab == 0)
                {
                    count.Set(fish.Count + "/" + capacity);
                    count.GetComponent<TMPro.TMP_Text>().color = fish.Count >= capacity ? countFullColor : countColor;
                }
            }
            LayoutTabs(tab);

            // ô
            for (int s = 0; s < slots.Length; s++)
            {
                var u = slots[s];
                u.icon.enabled = false; u.star.enabled = false; u.selected.enabled = false;
                if (tab == 0)
                {
                    int i = page * perPage + s;
                    if (i < fish.Count)
                    {
                        var k = fish[i];
                        u.bg.sprite = fishSlotByRarity[Mathf.Clamp((int)k.Species.Rarity, 0, fishSlotByRarity.Length - 1)];
                        FitIcon(u.icon, k.Species.Sprite, fishIconCenter, fishIconMax);
                        u.star.enabled = k.Big;
                        u.selected.enabled = i == selected;
                        u.button.interactable = true;
                    }
                    else { u.bg.sprite = i >= capacity ? lockedSlot : emptySlot; u.button.interactable = true; }
                }
                else
                {
                    if (s > 1) { u.bg.sprite = emptySlot; continue; }
                    u.bg.sprite = itemSlot;
                    var sp = s == 0 ? (bagIcons != null && bagIcons.Length > 0 ? bagIcons[Mathf.Clamp(Progress.BagTier, 0, bagIcons.Length - 1)] : null)
                                    : (rodIcons != null && rodIcons.Length > 0 ? rodIcons[Mathf.Clamp(Progress.RodTier, 0, rodIcons.Length - 1)] : null);
                    if (sp != null)
                    {
                        var rt = u.icon.rectTransform;
                        float w = sp.rect.width, h = sp.rect.height;
                        rt.sizeDelta = new Vector2(w, h);
                        rt.anchoredPosition = new Vector2(Mathf.Floor((60 - w) / 2f), -(s == 0 ? 7 : 5));
                        u.icon.sprite = sp; u.icon.enabled = true;
                    }
                    u.selected.enabled = s == selected;
                }
            }

            // lật trang (chỉ ở tab cá, khi có > 1 trang)
            bool showPager = tab == 0 && pages > 1;
            if (pager != null) pager.gameObject.SetActive(showPager);
            if (showPager)
            {
                bool canPrev = page > 0, canNext = page < pages - 1;
                SetPagerButton(prevImage, prevLabel, canPrev, pagerOnCol, pagerOffCol);
                SetPagerButton(nextImage, nextLabel, canNext, pagerOnCol, pagerOffCol);
                pageText.Set("Trang " + (page + 1) + "/" + pages);
            }

            // cửa sổ thông tin
            bool has = selected >= 0 && (tab == 0 ? selected < fish.Count : selected < 2);
            info.gameObject.SetActive(has);
            if (has) { if (tab == 0) RenderFishInfo(fish[selected], confirmRelease); else RenderItemInfo(selected); }
        }

        void LayoutTabs(int tab)
        {
            int n = tabs.Length;
            float wide = tabTotalW - (n - 1) * (tabIconW + tabGap), x = tabX;
            for (int i = 0; i < n; i++)
            {
                var t = tabs[i];
                bool on = i == tab;
                float w = on ? wide : tabIconW;
                SceneRect(t.rt, x, tabY, w, tabH);
                x += w + tabGap;
                t.bg.sprite = on ? tabOn : tabOff;
                t.icon.sprite = on ? t.iconOn : t.iconOff;
                float iw = t.icon.rectTransform.sizeDelta.x;
                if (on)
                {
                    string s = t.label.GetComponent<TMPro.TMP_Text>().text;
                    float x0 = Mathf.Floor((w - (iw + tabIconGap + PixelFont.Measure(s))) / 2f);
                    SceneRect(t.icon.rectTransform, x0, tabIconY, iw, t.icon.rectTransform.sizeDelta.y);
                    SceneRect(t.label.GetComponent<RectTransform>(), x0 + iw + tabIconGap, tabLabelY, 80, 13);
                    t.label.gameObject.SetActive(true);
                    if (t.label.under != null) t.label.under.gameObject.SetActive(true);
                }
                else
                {
                    SceneRect(t.icon.rectTransform, Mathf.Floor((w - iw) / 2f), tabIconY, iw, t.icon.rectTransform.sizeDelta.y);
                    t.label.gameObject.SetActive(false);
                    if (t.label.under != null) t.label.under.gameObject.SetActive(false);
                }
            }
        }

        /// Đặt góc trên-trái (x, y xuống) trong cha, giữ neo trên-trái.
        static void SceneRect(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
        }

        void SetPagerButton(Image img, PixelText label, bool on, Color32 onCol, Color32 offCol)
        {
            img.sprite = on ? pagerOn : pagerOff;
            var t = label.GetComponent<TMPro.TMP_Text>();
            t.color = on ? pagerLabelOn : pagerLabelOff;
            if (label.under != null) label.under.color = Color32.Lerp(new Color32(0, 0, 0, 255), on ? onCol : offCol, 0.45f);
        }

        /// Hình cá (PNG của loài) đặt giữa center, thu nhỏ nếu lớn hơn max (giữ tỉ lệ).
        static void FitIcon(Image img, Sprite sp, Vector2 center, Vector2 max)
        {
            if (sp == null) { img.enabled = false; return; }
            float w = sp.rect.width, h = sp.rect.height;
            float k = Mathf.Min(1f, Mathf.Min(max.x / w, max.y / h));
            w *= k; h *= k;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(Mathf.Round(center.x - w / 2f), -Mathf.Round(center.y - h / 2f));
            img.sprite = sp; img.enabled = true;
        }

        void SetIcon(Image img, Sprite[] set, int id, Vector2 center)
        {
            if (set == null || id < 0 || id >= set.Length || set[id] == null) { img.enabled = false; return; }
            var sp = set[id];
            float w = sp.rect.width, h = sp.rect.height;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(center.x - (int)w / 2, -(center.y - (int)h / 2));
            img.sprite = sp; img.enabled = true;
        }

        void RenderFishInfo(Catch k, bool confirm)
        {
            info.sizeDelta = new Vector2(info.sizeDelta.x, fishInfoH);
            var rc = FishData.RarityColor(k.Species.Rarity);
            infoBg.sprite = infoBgByRarity[Mathf.Clamp((int)k.Species.Rarity, 0, infoBgByRarity.Length - 1)];
            nameText.Set(k.Species.Name);
            rarityText.Set(FishData.RarityName(k.Species.Rarity));
            rarityText.GetComponent<TMPro.TMP_Text>().color = rc;
            int n = (int)k.Species.Rarity + 1;
            for (int i = 0; i < stars.Length; i++) { stars[i].enabled = i < n; if (starSprites != null && starSprites.Length > 0) stars[i].sprite = starSprites[Mathf.Clamp((int)k.Species.Rarity, 0, starSprites.Length - 1)]; }
            for (int i = 0; i < rows.Length; i++) SetRow(i, fishRowTop, i < 4);
            Field(0, "Dài:", FishData.LengthText(k.Cm));
            Field(1, "Nặng:", FishData.WeightText(k.Kg));
            Field(2, "Nơi bắt:", string.IsNullOrEmpty(k.Place) ? "?" : k.Place);
            Field(3, "Giá:", InventoryArt.Money(FishData.Price(k)) + " xu");
            SetRelease(true, confirm);
        }

        void RenderItemInfo(int item)
        {
            info.sizeDelta = new Vector2(info.sizeDelta.x, itemInfoH);
            infoBg.sprite = infoBgItem;
            for (int i = 0; i < stars.Length; i++) stars[i].enabled = false;
            rarityText.Set("");
            for (int i = 0; i < rows.Length; i++) SetRow(i, itemRowTop, i < 3);
            if (item == 0)
            {
                var b = Progress.Bag;
                nameText.Set(b.Name);
                Field(0, "Sức chứa:", b.Capacity + " con cá");
                Dim(1, "Nâng cấp ở nhà bè");
                SetRow(2, itemRowTop, false);
            }
            else
            {
                nameText.Set(Progress.RodName);
                Field(0, "Sức kéo:", Mathf.RoundToInt(Progress.RodPower).ToString());
                Field(1, "May mắn:", "+" + Progress.Luck);
                Dim(2, "Hợp: " + Progress.Rod.Zone);
            }
            SetRelease(false, false);
        }

        void SetRow(int i, float[] tops, bool active)
        {
            var r = rows[i];
            r.label.gameObject.SetActive(active); r.value.gameObject.SetActive(active);
            if (r.label.under != null) r.label.under.gameObject.SetActive(active);
            if (r.value.under != null) r.value.under.gameObject.SetActive(active);
            if (!active || i >= tops.Length) return;
            foreach (var p in new[] { r.label, r.value })
            {
                var rt = p.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -tops[i]);
            }
        }

        void Field(int i, string label, string value)
        {
            var r = rows[i];
            r.label.Set(label);
            r.label.GetComponent<TMPro.TMP_Text>().color = dimColor;
            r.value.Set(value);
            var tl = r.label.GetComponent<TMPro.TMP_Text>();
            tl.ForceMeshUpdate();
            var rt = r.value.GetComponent<RectTransform>();
            float x = r.label.GetComponent<RectTransform>().anchoredPosition.x + tl.preferredWidth + fieldGap;
            rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
            r.value.GetComponent<TMPro.TMP_Text>().color = valueColor;
            r.value.GetComponent<TMPro.TMP_Text>().ForceMeshUpdate();
        }

        void Dim(int i, string text)
        {
            var r = rows[i];
            r.label.gameObject.SetActive(true);
            if (r.label.under != null) r.label.under.gameObject.SetActive(true);
            r.label.Set(text);
            r.label.GetComponent<TMPro.TMP_Text>().color = dimColor;
            r.value.Set("");
        }

        void SetRelease(bool show, bool confirm)
        {
            releaseButton.gameObject.SetActive(show);
            if (!show) return;
            var v = confirm ? releaseConfirmRect : releaseRect;
            SceneRect(releaseButton.GetComponent<RectTransform>(), v.x, v.y, v.z, v.w);
            releaseImage.sprite = confirm ? releaseOn : releaseOff;
            releaseLabel.Set(confirm ? "Chắc?" : "Thả");
            if (releaseLabel.under != null) releaseLabel.under.color = Color32.Lerp(new Color32(0, 0, 0, 255), confirm ? releaseConfirmCol : releaseCol, 0.45f);
        }

        // ---- xem thử: chuột phải vào component InventoryView trong Inspector ----
        [ContextMenu("Xem thử: tab Cá")]
        void PreviewFish() => Preview(0);
        [ContextMenu("Xem thử: tab Vật phẩm")]
        void PreviewItems() => Preview(1);

        void Preview(int tab)
        {
            if (Application.isPlaying) { InventoryUI.RequestOpen(); return; }
            var list = new List<Catch>();
            var all = FishData.All;
            for (int i = 0; i < 7 && i < all.Length; i++)
                list.Add(new Catch { Species = all[i * 3 % all.Length], Cm = 30 + i * 8, Kg = 1.5f + i, Place = "Bờ cát", Big = i == 2 });
            Render(tab, 0, tab == 0 ? 1 : 0, false, list, 10);
            panel.previewInEditor = true;
        }
    }
}
