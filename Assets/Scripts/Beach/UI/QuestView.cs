using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Pixel;

namespace Beach.UI
{
    /// Phần nhiệm vụ trên Canvas: thẻ nhiệm vụ (góc trên-trái), mũi tên chỉ đường, bàn tay hướng dẫn, ô mẹo.
    /// QuestUI (logic) quyết định HIỆN GÌ, ở ĐÂU; component này chỉ giữ các đối tượng trong scene và đặt nội dung / vị trí.
    /// Mũi tên / bàn tay / ô mẹo tự ẩn nếu khung hình đó không ai đặt lại (QuestUI gọi mỗi khung khi cần hiện).
    /// Toạ độ mũi tên / bàn tay / mẹo: px so với tâm màn hình, y hướng XUỐNG (như code cũ).
    public class QuestView : MonoBehaviour
    {
        public static QuestView Instance { get; private set; }

        public const int CardW = 100, RowH = 11;

        [System.Serializable]
        public class RowUi
        {
            public PixelText text;
            [Tooltip("Nền thanh tiến độ.")] public Image barBack;
            public Image fill;
            [Tooltip("Vạch sáng 1 px trên đầu thanh.")] public Image shine;
        }

        public struct Row { public string text; public float frac; public bool money; }

        [Header("Thẻ nhiệm vụ")]
        public RectTransform card;
        public CanvasGroup cardGroup;
        public Image cardFrame;
        public Sprite frameNormal, frameDone;
        public Image cardIcon;
        [Tooltip("Biểu tượng theo QuestIcon: Fish, Coin, Rod, Boat, Motorboat, Harpoon, Shark, Trawler, Island, Check.")]
        public Sprite[] icons;
        public PixelText title, place;
        public RowUi[] rows;
        [Tooltip("Góc trên-trái thẻ so với góc trên-trái vùng an toàn (px). Y âm = xuống.")]
        public Vector2 cardHome = new Vector2(4, -45);
        public Color titleColor = new Color32(255, 252, 244, 255), titleDoneColor = new Color32(255, 214, 80, 255);
        public Color placeColor = new Color32(140, 206, 236, 255), placeDoneColor = new Color32(150, 164, 200, 255);
        public Color rowTextColor = new Color32(255, 252, 244, 255), rowMintColor = new Color32(120, 236, 150, 255), rowGoldColor = new Color32(255, 214, 80, 255);
        public Color barBackColor = new Color32(10, 12, 24, 255);
        [Range(0f, 1f)] public float shineAmount = 0.4f;

        [Header("Mũi tên chỉ đường")]
        public Image arrow;
        [Tooltip("8 hướng: 0 = phải, 2 = xuống, 4 = trái, 6 = lên (bước 45°).")]
        public Sprite[] arrowSprites;

        [Header("Bàn tay hướng dẫn")]
        public Image hand;
        public Sprite handUp, handDown;

        [Header("Ô mẹo")]
        public UiTip tip;
        public Color tipColor = new Color32(255, 238, 150, 255);

        int arrowFrame = -1, handFrame = -1, tipFrame = -1;
        bool tipOn;
        string tipKey;

        void OnEnable() { Instance = this; }
        void OnDisable() { if (Instance == this) Instance = null; }

        void Awake()
        {
            if (!Application.isPlaying) return;
            HideCard();
            if (arrow != null) arrow.enabled = false;
            if (hand != null) hand.enabled = false;
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            int f = Time.frameCount;
            if (arrow != null && arrowFrame != f) arrow.enabled = false;
            if (hand != null && handFrame != f) hand.enabled = false;
            if (tip != null && tipOn && tipFrame != f) { tip.Hide(); tipOn = false; tipKey = null; }
        }

        // =====================================================================
        //  thẻ nhiệm vụ
        // =====================================================================
        public void HideCard()
        {
            if (cardGroup == null) return;
            cardGroup.alpha = 0f; cardGroup.blocksRaycasts = false;
        }

        /// x = độ lệch ngang (trượt vào), alpha = độ rõ (nháy khi vừa xong).
        public void PlaceCard(float slideX, float alpha)
        {
            card.anchoredPosition = cardHome + new Vector2(slideX, 0);
            cardGroup.alpha = alpha; cardGroup.blocksRaycasts = true;
        }

        public void SetCard(int iconIndex, string titleText, string placeText, bool done, Row[] data)
        {
            int n = data == null ? 0 : Mathf.Min(data.Length, rows.Length);
            int h = 25 + n * RowH;
            card.sizeDelta = new Vector2(CardW, h);
            if (cardFrame != null) cardFrame.sprite = done ? frameDone : frameNormal;
            if (cardIcon != null && icons != null && iconIndex >= 0 && iconIndex < icons.Length) cardIcon.sprite = icons[iconIndex];
            title.Set(titleText); Tint(title, done ? titleDoneColor : titleColor);
            place.Set(placeText); Tint(place, done ? placeDoneColor : placeColor);

            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                bool on = i < n;
                r.text.gameObject.SetActive(on);
                if (r.text.under != null) r.text.under.gameObject.SetActive(on);
                r.barBack.gameObject.SetActive(false);
                if (!on) continue;
                var d = data[i];
                int top = 24 + i * RowH - 1;
                var rt = r.text.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(4, -top);
                rt.sizeDelta = new Vector2(CardW - 9, 13);
                bool bar = d.frac >= 0f;
                var al = bar ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
                r.text.GetComponent<TMP_Text>().alignment = al;
                if (r.text.under != null) r.text.under.alignment = al;
                r.text.Set(d.text);
                Tint(r.text, d.money ? rowGoldColor : d.frac >= 1f ? rowMintColor : rowTextColor);
                if (!bar) continue;

                int tw = PixelFont.Measure(d.text);
                int bx = 4, bw = CardW - 5 - tw - 4 - bx, by = top + 6;
                if (bw < 6) continue;
                r.barBack.gameObject.SetActive(true);
                var br = r.barBack.rectTransform;
                br.anchoredPosition = new Vector2(bx, -by); br.sizeDelta = new Vector2(bw, 4);
                r.barBack.color = barBackColor;
                int fw = Mathf.RoundToInt((bw - 2) * Mathf.Clamp01(d.frac));
                Color fc = d.money ? rowGoldColor : rowMintColor;
                r.fill.gameObject.SetActive(fw > 0);
                r.shine.gameObject.SetActive(fw > 0);      // vạch sáng là con của nền thanh (không theo fill) → phải tắt riêng, không thì 0/5 vẫn còn vạch cũ
                if (fw > 0)
                {
                    var fr = r.fill.rectTransform;
                    fr.anchoredPosition = new Vector2(1, -1); fr.sizeDelta = new Vector2(fw, 2);
                    r.fill.color = fc;
                    var sr = r.shine.rectTransform;
                    sr.anchoredPosition = new Vector2(1, -1); sr.sizeDelta = new Vector2(fw, 1);
                    r.shine.color = Color.Lerp(fc, Color.white, shineAmount);
                }
            }
        }

        static void Tint(PixelText t, Color c) => t.GetComponent<TMP_Text>().color = c;

        // =====================================================================
        //  mũi tên / bàn tay / mẹo
        // =====================================================================
        public void SetArrow(int dir, float x, float y)
        {
            if (arrow == null) return;
            if (arrowSprites != null && dir >= 0 && dir < arrowSprites.Length) arrow.sprite = arrowSprites[dir];
            arrow.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            arrow.enabled = true;
            arrowFrame = Time.frameCount;
        }

        /// (x, y) = tâm bàn tay.
        public void SetHand(bool pressed, float x, float y)
        {
            if (hand == null) return;
            hand.sprite = pressed ? handDown : handUp;
            hand.rectTransform.anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            hand.enabled = true;
            handFrame = Time.frameCount;
        }

        /// Ô mẹo 1–2 dòng: x = giữa, y = ĐÁY ô (y hướng xuống từ tâm màn hình).
        public void SetTip(string line1, string line2, float x, float y)
        {
            if (tip == null) return;
            string key = line2 == null ? line1 : line1 + "\n" + line2;
            if (!tipOn || key != tipKey)
            {
                tip.Show(line2 == null ? new[] { line1 } : new[] { line1, line2 }, tipColor, 0f);
                tipKey = key;
                var r = (RectTransform)tip.transform;
                float w = Mathf.Max(1f, r.sizeDelta.x);
                r.pivot = new Vector2(Mathf.Floor(w / 2f) / w, 0f);        // neo nguyên pixel (bề ngang lẻ không lệch nửa pixel)
            }
            ((RectTransform)tip.transform).anchoredPosition = new Vector2(Mathf.Round(x), -Mathf.Round(y));
            tipOn = true;
            tipFrame = Time.frameCount;
        }

        /// Kích thước ô mẹo (px) như UiTip tính: ngang = chữ dài nhất + lề, cao = 12 / dòng + 5.
        public float TipPad => tip != null ? tip.padX : 12f;

        // ---- xem thử: chuột phải vào component QuestView trong Inspector ----
        [ContextMenu("Xem thử thẻ nhiệm vụ")]
        void PreviewCard()
        {
            if (Application.isPlaying) return;
            SetCard(0, "Câu 5 con cá", "Mép nước", false, new[] { new Row { text = "2/5", frac = 0.4f } });
            card.anchoredPosition = cardHome;
        }

        [ContextMenu("Xem thử thẻ: hoàn thành")]
        void PreviewDone()
        {
            if (Application.isPlaying) return;
            SetCard(9, "Hoàn thành!", "Câu 5 con cá", true, new[] { new Row { text = "+300 xu", frac = -1f, money = true } });
            card.anchoredPosition = cardHome;
        }
    }
}
