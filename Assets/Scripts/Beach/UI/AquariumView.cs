using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;

namespace Beach.UI
{
    /// Giao diện Canvas của thủy cung: nút chỉnh sửa (chỗ nút "Về bờ"), bảng "Chỉnh sửa bể" (12 ô bể + 12 ô balo + lật trang)
    /// và ô nhắc chữ (toast). Dựng bằng menu BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung; chỉnh tay mọi thứ trong scene.
    /// AquariumUI (logic) thấy AquariumView trong scene thì dùng nó, không vẽ bảng cũ nữa.
    public class AquariumView : MonoBehaviour
    {
        public static AquariumView Instance { get; private set; }

        [System.Serializable]
        public class Slot
        {
            public Button button;
            [Tooltip("Viền (đổi màu theo độ hiếm).")] public Image edge;
            [Tooltip("Nền ô.")] public Image bg;
            [Tooltip("Hình cá.")] public Image icon;
        }

        [Header("Nút chỉnh sửa (hiện khi ở trong thủy cung)")]
        public RectTransform editRect;
        public Button editButton;
        public CanvasGroup editGroup;
        [Tooltip("Đặt nút đúng chỗ nút \"Về bờ\" (cột phải, dưới nút album) – tắt thì dùng vị trí đặt tay trong scene.")]
        public bool followHomePoint = true;
        [Range(0f, 1f)] public float editOpenAlpha = 0.45f;

        [Header("Bảng chỉnh sửa")]
        public UiPanel panel;
        public Button closeButton, outsideButton, prevButton, nextButton;
        public PixelText tankLabel, bagLabel, pageLabel, hintLabel;
        public Slot[] tankSlots, bagSlots;
        public Color tankSlotBg = new Color32(40, 70, 96, 255);
        public Color bagSlotBg = new Color32(34, 42, 76, 255);
        public Color emptyEdge = new Color32(52, 64, 108, 255);
        public Color labelGold = new Color32(255, 214, 80, 255);
        [Tooltip("Viền ô có cá = màu độ hiếm × số này.")] public float filledEdgeShade = 0.8f;
        [Tooltip("Cá thú săn (xám đi) = màu hình × số này.")] public float huntedShade = 0.45f;
        public string hint = "Chạm cá để chuyển";

        [Header("Chữ nhắc")]
        public UiTip toast;

        public System.Action OnEdit, OnClose;
        public System.Action<int> OnTank, OnBag, OnPage;

        readonly Dictionary<long, Sprite> oldIcons = new Dictionary<long, Sprite>();

        void OnEnable()
        {
            Instance = this;
            if (!Application.isPlaying) return;
            Hook(editButton, () => OnEdit?.Invoke());
            Hook(closeButton, () => OnClose?.Invoke());
            Hook(outsideButton, () => OnClose?.Invoke());
            Hook(prevButton, () => OnPage?.Invoke(-1));
            Hook(nextButton, () => OnPage?.Invoke(1));
            HookSlots(tankSlots, i => OnTank?.Invoke(i));
            HookSlots(bagSlots, i => OnBag?.Invoke(i));
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            Unhook(editButton); Unhook(closeButton); Unhook(outsideButton); Unhook(prevButton); Unhook(nextButton);
            UnhookSlots(tankSlots); UnhookSlots(bagSlots);
        }

        static void Hook(Button b, UnityEngine.Events.UnityAction a) { if (b != null) b.onClick.AddListener(a); }
        static void Unhook(Button b) { if (b != null) b.onClick.RemoveAllListeners(); }
        static void HookSlots(Slot[] a, System.Action<int> f)
        {
            if (a == null) return;
            for (int i = 0; i < a.Length; i++) { int k = i; if (a[i] != null) Hook(a[i].button, () => f(k)); }
        }
        static void UnhookSlots(Slot[] a) { if (a != null) foreach (var s in a) if (s != null) Unhook(s.button); }

        // =====================================================================
        public void ShowPanel() { if (panel != null) panel.Show(); }
        public void HidePanel() { if (panel != null && panel.Shown) panel.Hide(); }

        /// Ẩn mọi thứ (ra khỏi thủy cung).
        public void HideAll()
        {
            HidePanel();
            SetEditButton(false, false, Vector2.zero);
        }

        /// Hiện / ẩn nút chỉnh sửa. homePx = tâm nút "Về bờ" (px so với tâm màn hình, y xuống) – dùng khi followHomePoint.
        public void SetEditButton(bool show, bool dimmed, Vector2 homePx)
        {
            if (editGroup != null)
            {
                float a = show ? (dimmed ? editOpenAlpha : 1f) : 0f;
                if (!Mathf.Approximately(editGroup.alpha, a)) editGroup.alpha = a;
                bool on = show && !dimmed;
                // đang mở bảng thì nút mờ đi nhưng vẫn chặn chạm (như bản cũ: bảng che lên trên)
                if (editGroup.blocksRaycasts != show) editGroup.blocksRaycasts = show;
                if (editGroup.interactable != on) editGroup.interactable = on;
            }
            if (show && followHomePoint && editRect != null)
                editRect.anchoredPosition = new Vector2(Mathf.Round(homePx.x), -Mathf.Round(homePx.y));
        }

        /// Ô nhắc: tâm ô ở y px (so với tâm màn hình, y xuống).
        public void PlaceToast(float y)
        {
            if (toast != null) ((RectTransform)toast.transform).anchoredPosition = new Vector2(0, -Mathf.Round(y));
        }

        public void ShowToast(string text, Color32 col) { if (toast != null) toast.Show(text, col); }

        // =====================================================================
        //  NỘI DUNG BẢNG
        // =====================================================================
        public void Fill(IReadOnlyList<Catch> tank, IReadOnlyList<Catch> bag, int tankCap, int bagCap, int page, int perPage, int pages)
        {
            SetText(tankLabel, "Trong bể " + tank.Count + "/" + tankCap);
            SetText(bagLabel, "Balo " + bag.Count + "/" + bagCap);
            for (int i = 0; tankSlots != null && i < tankSlots.Length; i++)
                FillSlot(tankSlots[i], i < tank.Count ? tank[i] : (Catch?)null, tankSlotBg);
            for (int s = 0; bagSlots != null && s < bagSlots.Length; s++)
            {
                int i = page * perPage + s;
                FillSlot(bagSlots[s], i < bag.Count ? bag[i] : (Catch?)null, bagSlotBg);
            }
            bool paged = pages > 1;
            if (prevButton != null) prevButton.gameObject.SetActive(paged);
            if (nextButton != null) nextButton.gameObject.SetActive(paged);
            SetText(pageLabel, paged ? (page + 1) + "/" + pages : "");
            SetText(hintLabel, paged ? "" : hint);
        }

        static void SetText(PixelText t, string s)
        {
            if (t != null) t.Set(s);
        }

        void FillSlot(Slot s, Catch? f, Color bg)
        {
            if (s == null) return;
            if (s.bg != null) s.bg.color = bg;
            if (s.edge != null)
            {
                Color e = f.HasValue ? (Color)FishData.RarityColor(f.Value.Species.Rarity) : emptyEdge;
                float k = f.HasValue ? filledEdgeShade : 1f;
                s.edge.color = new Color(e.r * k, e.g * k, e.b * k, 1f);
            }
            if (s.icon == null) return;
            if (!f.HasValue) { s.icon.enabled = false; return; }
            var sp = f.Value.Species;
            var rt = (RectTransform)((s.bg != null ? s.bg : s.edge).transform.parent);
            int maxW = Mathf.RoundToInt(rt.rect.width) - 4, maxH = Mathf.RoundToInt(rt.rect.height) - 4;
            var spr = IconFor(sp, maxW, maxH);
            s.icon.enabled = spr != null;
            if (spr == null) return;
            s.icon.sprite = spr;
            int w = Mathf.RoundToInt(spr.rect.width), h = Mathf.RoundToInt(spr.rect.height);
            var r = s.icon.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(Mathf.Floor((rt.rect.width - w) / 2f), -Mathf.Floor((rt.rect.height - h) / 2f));
            float hs = sp.Hunted ? huntedShade : 1f;
            s.icon.color = new Color(hs, hs, hs, 1f);
        }

        /// Hình cá nhỏ trong ô: cỡ PNG đã xuất lớn nhất còn vừa ô; không có PNG thì vẽ bằng code cũ (FishData.Icon).
        Sprite IconFor(FishSpecies sp, int maxW, int maxH)
        {
            var a = FishSpriteAsset.Instance;
            if (a != null && sp.Id >= 0 && sp.Id < a.species.Length && a.species[sp.Id] != null && a.species[sp.Id].body != null)
            {
                Sprite best = null; float bestArea = 0;
                foreach (var b in a.species[sp.Id].body)
                {
                    if (b == null || b.rect.width > maxW || b.rect.height > maxH) continue;
                    float area = b.rect.width * b.rect.height;
                    if (area > bestArea) { bestArea = area; best = b; }
                }
                if (best != null) return best;
            }
            long key = sp.Id * 1000000L + maxW * 1000L + maxH;
            if (oldIcons.TryGetValue(key, out var cached) && cached != null) return cached;
            var c = FishData.Icon(sp, maxW, maxH);
            var s = c.ToSpriteOwn(c.W / 2f, c.H / 2f);
            oldIcons[key] = s;
            return s;
        }

        // =====================================================================
        //  XEM THỬ
        // =====================================================================
        [ContextMenu("Xem thử bảng chỉnh sửa")]
        void Preview()
        {
            if (Application.isPlaying) { AquariumUI.PreviewEdit(); return; }
            if (panel != null) panel.previewInEditor = !panel.previewInEditor;
            SetText(tankLabel, "Trong bể 0/12");
            SetText(bagLabel, "Balo 0/20");
            SetText(hintLabel, hint);
            if (toast != null) toast.hideInEditor = !toast.hideInEditor;
        }
    }
}
