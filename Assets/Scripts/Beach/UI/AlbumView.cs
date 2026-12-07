using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// Album cá dạng sách trên Canvas + nút album ở cột phải (dưới nút balo). AlbumUI (logic) giữ trạng thái và gọi Render(...);
    /// bấm nút → các sự kiện bên dưới đưa về AlbumUI. Mọi thứ nằm trong scene (UI/View/Album, UI/View/AlbumButton) để chỉnh tay.
    /// Hình = PNG trong Assets/Art/UI/Album (dựng bằng menu Giao diện → 6). Lật trang: nhân đôi nội dung trang cũ rồi gập về gáy.
    public class AlbumView : MonoBehaviour
    {
        public static AlbumView Instance { get; private set; }

        [Serializable] public class CardUi { public RectTransform rt; public Button button; public Image bg, icon, line, harpoon, sel; public TMP_Text qmark; }
        [Serializable] public class TabUi { public Button button; public Image art; }
        [Serializable] public class RibbonUi { public Button button; public Image img; }

        public UiPanel panel;

        [Header("Nút album (cột phải)")]
        public Button openButton;
        public Image buttonImage;
        public Sprite buttonSprite, buttonNewSprite;
        public CanvasGroup buttonGroup;
        [Range(0f, 1f)] public float busyAlpha = 0.45f;

        [Header("Chạm")]
        public Button outsideButton, closeButton, prevButton, nextButton;

        [Header("Tab đảo / kẹp sách")]
        public TabUi[] islandTabs;
        public Sprite beachOn, beachOff, iceOnOpen, iceOffOpen, iceOnLocked, iceOffLocked;
        [Tooltip("Tab không chọn thấp hơn tab chọn chừng này px.")]
        public float tabDrop = 3;
        public RibbonUi[] ribbons;
        [Tooltip("Kẹp sách theo màu (0-4 Đảo Dừa, 5-8 Đảo Băng).")]
        public Sprite[] ribbonOn, ribbonOff;
        public PixelText total;

        [Header("Trang")]
        public RectTransform content;
        public GameObject pageGroup, lockedGroup;
        public TMP_Text title, countText, range, where, num, prevText, nextText;
        public TMP_Text[] lockedLines;
        public CardUi[] cards;
        public Sprite cardKnown, cardUnknown;
        [Tooltip("Hình cá = PNG trong file loài. Cá chưa bắt: cùng hình đó tô màu này (bóng đen).")]
        public Color silhouetteColor = new Color32(20, 14, 10, 255);
        [Tooltip("Lề (px) giữa hình cá và mép thẻ; hình lớn hơn thẻ thì thu nhỏ cho vừa.")]
        public Vector2 iconPadding = new Vector2(6, 8);
        public Color completeColor = new Color32(176, 120, 20, 255);
        public Color huntColor = new Color32(170, 70, 40, 255);
        public Color pagerOn = new Color32(58, 38, 26, 255), pagerOff = new Color32(176, 148, 108, 255);

        [Header("Thông tin loài đang chọn")]
        public TMP_Text hint1, hint2;
        public TMP_Text[] unknownLines;
        public TMP_Text nameText, rarityText, bestText;
        public Image[] stars;
        [Tooltip("Hình sao theo độ hiếm (0..4).")] public Sprite[] starSprites;
        public TMP_Text[] descLines;
        public float starX = 18, starY = 200, starStep = 7;
        public float descWrap = 122;

        [Header("Lật trang")]
        public float flipTime = 0.2f;

        // ---- sự kiện → AlbumUI ----
        public Action Closed, OpenTapped, PrevTapped, NextTapped;
        public Action<int> IslandTapped, RibbonTapped, CardTapped;

        GameObject clone;
        readonly List<Graphic> cloneG = new List<Graphic>();
        readonly List<Color> cloneC = new List<Color>();
        float flipT;
        int flipDir;

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Hook(openButton, () => OpenTapped?.Invoke());
            Hook(outsideButton, () => { if (Live) Closed?.Invoke(); });
            Hook(closeButton, () => { if (Live) Closed?.Invoke(); });
            Hook(prevButton, () => { if (Live) PrevTapped?.Invoke(); });
            Hook(nextButton, () => { if (Live) NextTapped?.Invoke(); });
            for (int i = 0; islandTabs != null && i < islandTabs.Length; i++) { int k = i; Hook(islandTabs[i].button, () => { if (Live) IslandTapped?.Invoke(k); }); }
            // kẹp sách: KHÔNG dùng onClick – ảnh bìa (Book) nằm trên kẹp nên nuốt mất cú bấm. Xem Update bên dưới.
            for (int i = 0; cards != null && i < cards.Length; i++) { int k = i; Hook(cards[i].button, () => { if (Live) CardTapped?.Invoke(k); }); }
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (!Application.isPlaying) return;
            Unhook(openButton); Unhook(outsideButton); Unhook(closeButton); Unhook(prevButton); Unhook(nextButton);
            for (int i = 0; islandTabs != null && i < islandTabs.Length; i++) Unhook(islandTabs[i].button);
            for (int i = 0; ribbons != null && i < ribbons.Length; i++) Unhook(ribbons[i].button);
            for (int i = 0; cards != null && i < cards.Length; i++) Unhook(cards[i].button);
        }

        bool Live => panel != null && panel.Shown && !panel.JustOpened();

        /// Kẹp sách nằm SAU bìa (đúng hình: kẹp thò ra từ sau bìa), nên ảnh bìa chặn cú bấm của nút kẹp.
        /// Vì vậy tự kiểm tra: chạm rơi vào khung nút kẹp nào thì mở trang đó (khung = RectTransform của nút, chỉnh trong prefab).
        void CheckRibbonTap()
        {
            if (!Live || ribbons == null || RibbonTapped == null) return;
            var pt = UnityEngine.InputSystem.Pointer.current;
            if (pt == null || !pt.press.wasPressedThisFrame) return;
            Vector2 sp = pt.position.ReadValue();
            var cv = GetComponentInParent<Canvas>();
            Camera evCam = cv != null && cv.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? cv.rootCanvas.worldCamera : null;
            for (int i = ribbons.Length - 1; i >= 0; i--)
            {
                var b = ribbons[i].button;
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform, sp, evCam)) { RibbonTapped(i); return; }
            }
        }
        static void Hook(Button b, UnityEngine.Events.UnityAction a) { if (b != null) b.onClick.AddListener(a); }
        static void Unhook(Button b) { if (b != null) b.onClick.RemoveAllListeners(); }

        public void Show() => panel.Show();
        public void Hide() { panel.Hide(); KillFlip(); }

        public void SetButton(bool hasNew, bool busy)
        {
            if (buttonImage != null) buttonImage.sprite = hasNew ? buttonNewSprite : buttonSprite;
            if (buttonGroup != null) buttonGroup.alpha = busy ? busyAlpha : 1f;
        }

        static void SetText(TMP_Text t, string s, Color? col = null)
        {
            if (t == null) return;
            var px = t.GetComponent<PixelText>();
            if (px != null) px.Set(s); else t.text = s;
            if (col.HasValue) t.color = col.Value;
        }

        static void Pos(RectTransform r, float x, float y) { r.anchoredPosition = new Vector2(x, -y); }

        // =====================================================================
        /// pages = null khi trang khoá (Đảo Băng chưa mở).
        public void Render(int isl, int pg, int selected, List<AlbumUI.Page> pages, bool iceOpen)
        {
            // tổng số loài đã có
            int totalN = FishData.All.Length, found = 0;
            foreach (var s in FishData.All) if (Progress.Discovered(s.Id)) found++;
            SetText(total.GetComponent<TMP_Text>(), found + "/" + totalN);

            // tab đảo
            for (int i = 0; i < islandTabs.Length; i++)
            {
                bool on = isl == i;
                var t = islandTabs[i];
                t.art.sprite = i == 0 ? (on ? beachOn : beachOff)
                             : iceOpen ? (on ? iceOnOpen : iceOffOpen) : (on ? iceOnLocked : iceOffLocked);
                t.art.SetNativeSize();
                var r = i == 0 ? AlbumUI.BeachTab : AlbumUI.IceTab;
                Pos(t.art.rectTransform, 0, on ? 0 : tabDrop);
                t.art.rectTransform.anchoredPosition = new Vector2(0, -(on ? 0 : tabDrop));
            }

            // kẹp sách
            for (int i = 0; i < ribbons.Length; i++)
            {
                bool has = pages != null && i < pages.Count;
                ribbons[i].button.gameObject.SetActive(has);
                if (!has) continue;
                bool on = i == pg;
                var rr = AlbumUI.RibbonRect(i, on);
                var sp = (on ? ribbonOn : ribbonOff)[Mathf.Clamp(pages[i].rib, 0, ribbonOn.Length - 1)];
                ribbons[i].img.sprite = sp;
                var rt = ribbons[i].img.rectTransform;
                rt.sizeDelta = new Vector2(sp.rect.width, sp.rect.height);
                rt.anchoredPosition = new Vector2(rr.x - 6, -rr.y);
                ((RectTransform)ribbons[i].button.transform).sizeDelta = rt.sizeDelta;
                ((RectTransform)ribbons[i].button.transform).anchoredPosition = rt.anchoredPosition;
            }

            bool locked = pages == null;
            pageGroup.SetActive(!locked);
            lockedGroup.SetActive(locked);
            prevButton.gameObject.SetActive(!locked);
            nextButton.gameObject.SetActive(!locked);
            if (locked)
            {
                var lines = AlbumUI.LockedLines();
                for (int i = 0; i < lockedLines.Length; i++)
                {
                    bool show = i < lines.Length && lines[i].Length > 0;
                    lockedLines[i].gameObject.SetActive(show);
                    if (show) lockedLines[i].text = lines[i];
                }
                return;
            }

            var p = pages[Mathf.Clamp(pg, 0, pages.Count - 1)];
            int known = 0;
            foreach (var s in p.fish) if (Progress.Discovered(s.Id)) known++;
            SetText(title, p.title);
            SetText(countText, known + "/" + p.fish.Count, known == p.fish.Count && p.fish.Count > 0 ? completeColor : AlbumUI.InkDim);
            SetText(range, p.range);
            SetText(where, p.where);

            for (int i = 0; i < cards.Length; i++)
            {
                var u = cards[i];
                bool has = i < p.fish.Count && i < AlbumUI.Cols * AlbumUI.Rows;
                u.rt.gameObject.SetActive(has);
                if (!has) continue;
                var sp = p.fish[i];
                bool kn = Progress.Discovered(sp.Id);
                u.bg.sprite = kn ? cardKnown : cardUnknown;
                if (sp.Sprite != null)
                {
                    var s = sp.Sprite;
                    float w = s.rect.width, h = s.rect.height;
                    float k = Mathf.Min(1f, Mathf.Min((AlbumUI.SlotW - iconPadding.x) / w, (AlbumUI.SlotH - iconPadding.y) / h));
                    w *= k; h *= k;
                    var rt = u.icon.rectTransform;
                    rt.sizeDelta = new Vector2(w, h);
                    rt.anchoredPosition = new Vector2(Mathf.Round(AlbumUI.SlotW / 2f - w / 2f), -Mathf.Round((AlbumUI.SlotH - 3) / 2f - h / 2f));
                    u.icon.sprite = s; u.icon.color = kn ? Color.white : silhouetteColor; u.icon.enabled = true;
                }
                else u.icon.enabled = false;
                u.line.enabled = kn;
                if (kn) u.line.color = AlbumUI.PaperRarity(sp.Rarity);
                u.qmark.gameObject.SetActive(!kn);
                u.harpoon.enabled = sp.Hunted;
                u.sel.enabled = i == selected;
            }

            // thông tin loài đang chọn
            bool none = selected < 0 || selected >= p.fish.Count;
            hint1.gameObject.SetActive(none); hint2.gameObject.SetActive(none);
            var s2 = none ? null : p.fish[selected];
            bool unk = s2 != null && !Progress.Discovered(s2.Id), kn2 = s2 != null && !unk;
            foreach (var l in unknownLines) l.gameObject.SetActive(unk);
            nameText.gameObject.SetActive(kn2); rarityText.gameObject.SetActive(kn2); bestText.gameObject.SetActive(kn2);
            foreach (var d in descLines) d.gameObject.SetActive(false);
            foreach (var st in stars) st.enabled = false;
            if (unk)
            {
                SetText(unknownLines[0], "???");
                SetText(unknownLines[1], "Chưa bắt được");
                SetText(unknownLines[2], AlbumUI.UnknownHabitat(s2, p));
                SetText(unknownLines[3], s2.Hunted ? "Săn bằng lao móc" : "Thử câu ở vùng này", s2.Hunted ? huntColor : AlbumUI.InkDim);
            }
            else if (kn2)
            {
                Color32 col = AlbumUI.PaperRarity(s2.Rarity);
                SetText(nameText, s2.Name, col);
                string rar = FishData.RarityName(s2.Rarity);
                SetText(rarityText, rar, col);
                int n = (int)s2.Rarity + 1;
                for (int i = 0; i < stars.Length && i < n; i++)
                {
                    stars[i].enabled = true; if (starSprites != null && starSprites.Length > 0) stars[i].sprite = starSprites[Mathf.Clamp((int)s2.Rarity, 0, starSprites.Length - 1)];
                    Pos(stars[i].rectTransform, starX + PixelFont.Measure(rar) + i * starStep, starY);
                }
                SetText(bestText, AlbumUI.BestLine(s2));
                var lines = AlbumUI.Wrap(s2.Info ?? "", Mathf.RoundToInt(descWrap));
                for (int i = 0; i < descLines.Length && i < lines.Count; i++) { descLines[i].gameObject.SetActive(true); descLines[i].text = lines[i]; }
            }

            // chân trang
            prevText.color = pg > 0 ? pagerOn : pagerOff;
            nextText.color = pg < pages.Count - 1 ? pagerOn : pagerOff;
            num.text = (pg + 1) + "/" + pages.Count;
        }

        // =====================================================================
        //  Lật trang: nhân đôi nội dung trang cũ, gập về phía gáy (tiến) hoặc mở ra từ gáy (lùi) trong 0,2 s
        // =====================================================================
        public void StartFlip(int dir)
        {
            if (content == null) return;
            KillFlip();
            clone = Instantiate(content.gameObject, content.parent);
            clone.name = "FlipPage";
            clone.transform.SetSiblingIndex(content.GetSiblingIndex() + 1);
            var cg = clone.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                Debug.LogError("[BienDao] AlbumView → Content thiếu CanvasGroup (chạy menu BienDao/Đưa vào scene/Album → CanvasGroup trang lật) – bỏ hiệu ứng lật trang.", this);
                Destroy(clone); clone = null;
                return;
            }
            cg.blocksRaycasts = false; cg.interactable = false;
            cloneG.Clear(); cloneC.Clear();
            foreach (var g in clone.GetComponentsInChildren<Graphic>(true)) { cloneG.Add(g); cloneC.Add(g.color); }
            flipT = 0f; flipDir = dir;
            ApplyFlip();
        }

        void KillFlip()
        {
            if (clone != null) { if (Application.isPlaying) Destroy(clone); else DestroyImmediate(clone); }
            clone = null;
        }

        void Update()
        {
            CheckRibbonTap();
            if (clone == null) return;
            flipT += Time.deltaTime;
            if (flipT >= flipTime) { KillFlip(); return; }
            ApplyFlip();
        }

        void ApplyFlip()
        {
            float f = Mathf.Clamp01(flipT / flipTime);
            float w = Mathf.Max(1f, Mathf.Round(AlbumUI.PageW * (1f - f * f)));
            float px = AlbumUI.PageX + (flipDir >= 0 ? 0f : AlbumUI.PageW);
            var rt = (RectTransform)clone.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(AlbumUI.W, AlbumUI.H);
            rt.pivot = new Vector2(px / AlbumUI.W, 1);
            rt.anchoredPosition = new Vector2(px, 0);
            rt.localScale = new Vector3(w / AlbumUI.PageW, 1f, 1f);
            float shade = 1f - 0.35f * f;
            var k = new Color(shade, shade, shade * 0.95f, 1f);
            for (int i = 0; i < cloneG.Count; i++) if (cloneG[i] != null) cloneG[i].color = cloneC[i] * k;
        }

        // ---- xem thử: chuột phải vào component AlbumView trong Inspector ----
        [ContextMenu("Xem thử: trang Đảo Dừa")]
        void PreviewBeach() => Preview(0, true);
        [ContextMenu("Xem thử: Đảo Băng chưa mở (trang khoá)")]
        void PreviewLocked() => Preview(1, false);

        void Preview(int isl, bool open)
        {
            if (Application.isPlaying) { openButton.onClick.Invoke(); return; }
            Render(isl, 0, open ? 1 : -1, open ? AlbumUI.PagesFor(isl) : null, open);
            panel.previewInEditor = true;
        }
    }
}
