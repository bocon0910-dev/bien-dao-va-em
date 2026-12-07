using UnityEngine;
using UnityEngine.UI;
using Beach.Fishing;

namespace Beach.UI
{
    /// Thẻ cá hiện sau khi kéo cá lên (trượt từ trên xuống giữa-trên màn hình) + dòng nhắc "Chạm hoặc giữ để kéo!" + chữ nổi
    /// (vd. "Loài mới! Đã ghi vào album") trên Canvas. FishingController (logic) gọi ShowCard / PlaceCard / HideCard, hint, float.
    /// Khung thẻ là 5 hình PNG theo độ hiếm (đã vẽ sẵn ô cá + sao); tên, độ hiếm, cm, kg là chữ TextMeshPro; hình cá là sprite
    /// từ FishSpriteAsset. Chỉnh tay mọi thứ trong scene.
    [ExecuteAlways]
    public class CatchCardView : MonoBehaviour
    {
        public static CatchCardView Instance { get; private set; }

        [Header("Thẻ cá")]
        public RectTransform card;
        public CanvasGroup cardGroup;
        public Image frame;
        [Tooltip("Khung thẻ theo độ hiếm: 0 Thường · 1 Khá hiếm · 2 Hiếm · 3 Cực hiếm · 4 Huyền thoại.")]
        public Sprite[] frames = new Sprite[5];
        [Tooltip("Màu chữ độ hiếm (theo cùng chỉ số).")]
        public Color[] rarityColors = new Color[5];
        public Image fishImage;
        public PixelText nameText, rarityText, sizeText, kgText, bigText;
        [Tooltip("Hình cá tối đa trong ô (px).")] public Vector2Int fishMax = new Vector2Int(38, 30);
        [Tooltip("Tâm ô cá trong thẻ (px từ góc trên-trái).")] public Vector2Int fishCenter = new Vector2Int(27, 27);
        [Tooltip("Khoảng cách giữa chữ cm và chữ kg (px).")] public int kgGap = 8;
        public int sizeTextX = 53;

        [Header("Trượt vào")]
        [Tooltip("Tâm thẻ cách mép trên màn hình khi đã vào chỗ (px).")] public float restTop = 38f;
        [Tooltip("Tâm thẻ cách mép trên lúc bắt đầu (âm = phía trên màn hình).")] public float startTop = -34f;
        public float slideTime = 0.25f;

        [Header("Nhắc + chữ nổi")]
        [Tooltip("Dòng 'Chạm hoặc giữ để kéo!' (giữa-đáy màn hình).")] public UiTip hintTip;
        [Tooltip("Chữ nổi trên đầu nhân vật (vd. loài mới).")] public UiTip floatTip;
        public Color hintColor = new Color32(255, 226, 120, 255);

        [Header("Xem thử trong Editor")]
        public bool previewInEditor = false;

        void OnEnable()
        {
            Instance = this;
            if (Application.isPlaying) HideCard();
        }

        void OnDisable() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (Application.isPlaying || cardGroup == null) return;
            float a = previewInEditor ? 1f : 0f;
            if (cardGroup.alpha != a) cardGroup.alpha = a;
        }

        // ---------------- thẻ ----------------
        public void ShowCard(Catch k)
        {
            Fill(k);
            if (cardGroup != null) cardGroup.alpha = 1f;
            PlaceCard(0f);
        }

        public void HideCard()
        {
            if (cardGroup != null) cardGroup.alpha = 0f;
        }

        /// t = số giây từ lúc thẻ hiện: trượt từ trên xuống, chậm dần (như cũ).
        public void PlaceCard(float t)
        {
            if (card == null) return;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, slideTime));
            float ease = 1 - (1 - k) * (1 - k) * (1 - k);
            float top = Mathf.Round(Mathf.Lerp(startTop, restTop, ease));
            card.anchoredPosition = new Vector2(0f, -top);
        }

        void Fill(Catch k)
        {
            int r = Mathf.Clamp((int)k.Species.Rarity, 0, 4);
            if (frame != null && frames != null && r < frames.Length && frames[r] != null) frame.sprite = frames[r];
            Color rc = rarityColors != null && r < rarityColors.Length ? rarityColors[r] : (Color)FishData.RarityColor(k.Species.Rarity);
            nameText.Set(k.Species.Name);
            rarityText.Set(FishData.RarityName(k.Species.Rarity));
            rarityText.GetComponent<TMPro.TMP_Text>().color = rc;
            string size = FishData.LengthText(k.Cm), kg = FishData.WeightText(k.Kg);
            sizeText.Set(size);
            Move(kgText, sizeTextX + Beach.Pixel.PixelFont.Measure(size) + kgGap);
            kgText.Set(kg);
            bool big = k.Big;
            bigText.gameObject.SetActive(big);
            if (bigText.under != null) bigText.under.gameObject.SetActive(big);
            if (big) bigText.Set("Cỡ bự!");

            // hình cá: sprite từ FishSpriteAsset (cỡ vừa ô); chưa xuất thì vẽ như cũ
            Sprite s = SpriteFor(k.Species, fishMax.x, fishMax.y, out int w, out int h);
            if (fishImage != null)
            {
                fishImage.sprite = s;
                fishImage.enabled = s != null;
                var rt = fishImage.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.sizeDelta = new Vector2(w, h);
                rt.anchoredPosition = new Vector2(fishCenter.x - w / 2, -(fishCenter.y - h / 2));
            }
        }

        static void Move(PixelText t, float x)
        {
            var a = (RectTransform)t.transform;
            a.anchoredPosition = new Vector2(x, a.anchoredPosition.y);
            if (t.under != null)
            {
                var b = t.under.rectTransform;
                b.anchoredPosition = new Vector2(x, b.anchoredPosition.y);
            }
        }

        /// Hình cá nhỏ vừa ô maxW × maxH: cỡ trong FishSpriteAsset (không có thì vẽ như cũ).
        public static Sprite SpriteFor(FishSpecies sp, int maxW, int maxH, out int w, out int h)
        {
            int L = FishData.DisplayLength((sp.MinCm + sp.MaxCm) * 0.5f);
            Sprite last = null; w = h = 0;
            for (; L >= 8; L--)
            {
                if (!FishSpriteAsset.TryGet(sp.Id, L, out var fs)) break;
                last = fs.Sprite; w = fs.W; h = fs.H;
                if (fs.W <= maxW && fs.H <= maxH) return last;
            }
            if (last != null) return last;
            var c = FishData.Icon(sp, maxW, maxH);       // dự phòng khi chưa xuất hình cá
            w = c.W; h = c.H;
            return c.ToSprite(c.W / 2f, c.H / 2f);
        }

        // ---------------- nhắc + chữ nổi ----------------
        public void ShowHint(bool on, string text)
        {
            if (hintTip == null) return;
            if (on) { if (!hintTip.Visible) hintTip.Show(text, hintColor, 0f); }
            else if (hintTip.Visible) hintTip.Hide();
        }

        /// Đặt vị trí ô nhắc (px so với tâm màn hình, y hướng xuống; neo giữa-đáy).
        public void PlaceTip(UiTip tip, Vector2 screenPx)
        {
            if (tip == null) return;
            ((RectTransform)tip.transform).anchoredPosition = new Vector2(Mathf.Round(screenPx.x), Mathf.Round(-screenPx.y));
        }

        public void PlaceHint(float bottomFromScreenBottom)
        {
            if (hintTip == null) return;
            var r = (RectTransform)hintTip.transform;
            r.anchoredPosition = new Vector2(0f, Mathf.Round(bottomFromScreenBottom));
        }

        // ---------------- xem thử ----------------
        [ContextMenu("Xem thử: cá Thường")] void PreviewCommon() => Preview(Rarity.Common, false);
        [ContextMenu("Xem thử: cá Cực hiếm (cỡ bự)")] void PreviewEpic() => Preview(Rarity.Epic, true);
        [ContextMenu("Xem thử: cá Huyền thoại")] void PreviewLegend() => Preview(Rarity.Legendary, false);

        void Preview(Rarity r, bool big)
        {
            FishSpecies sp = null;
            foreach (var s in FishData.All) if (s.Rarity == r && !s.Hunted) { sp = s; break; }
            if (sp == null) return;
            var k = FishData.Make(sp, Mathf.RoundToInt((sp.MinCm + sp.MaxCm) * 0.5f), "Xem thử", big);
            previewInEditor = true;
            ShowCard(k);
            PlaceCard(99f);
            if (hintTip != null) hintTip.Show("Chạm hoặc giữ để kéo!", hintColor, 0f);
            if (floatTip != null) floatTip.Show("Loài mới! Đã ghi vào album", new Color32(255, 220, 110, 255), 0f);
        }
    }
}
