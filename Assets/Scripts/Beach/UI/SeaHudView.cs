using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Beach.Pixel;

namespace Beach.UI
{
    /// Giao diện khi ra khơi, trên Canvas: thanh máu thuyền + vùng biển + số mét (góc trên-phải), bảng tên vùng biển (trượt xuống
    /// mỗi khi sang vùng mới), thông báo lớn giữa màn hình, lớp tối toàn màn hình (khi vỡ thuyền), nhắc "Sóng lớn quá…" và số máu
    /// bị trừ trên thuyền. SeaHud / Boat (logic) chỉ gọi các hàm bên dưới. Khung là PNG, chữ là TextMeshPro – chỉnh tay trong scene.
    [ExecuteAlways]
    public class SeaHudView : MonoBehaviour
    {
        public static SeaHudView Instance { get; private set; }

        [Header("Thanh máu + vùng biển (trong SafeArea, góc trên-phải)")]
        public RectTransform bar;
        public CanvasGroup barGroup;
        public int barW = 104, hpW = 80;
        [Tooltip("Thanh máu: cách mép trái khung máu (px) · cách mép trên · cao.")]
        public Vector3Int track = new Vector3Int(12, 2, 7);
        public Image trackBack, fill, fillHighlight, fillShade;
        public TMP_Text hpText;
        public RectTransform zoneBack;
        public TMP_Text zoneText;
        public Color colHigh = new Color32(96, 220, 110, 255), colMid = new Color32(250, 200, 70, 255), colLow = new Color32(236, 70, 60, 255);
        public Color hpTextColor = Color.white, hpTextLowColor = new Color32(255, 140, 130, 255);
        public Color zoneColor = new Color32(200, 226, 240, 255), zoneSharkColor = new Color32(255, 150, 130, 255);
        [Range(0f, 1f)] public float highlightMix = 0.45f, shadeMul = 0.7f;

        [Header("Bảng tên vùng biển")]
        public RectTransform banner;
        public CanvasGroup bannerGroup;
        public Image bannerFrame;
        public Sprite frameCalm, frameShark;
        public PixelText bannerName, bannerSub;
        public Color subColor = new Color32(150, 164, 200, 255), subSharkColor = new Color32(255, 140, 120, 255);
        [Tooltip("Mép trên bảng cách mép trên vùng an toàn (px) khi đã vào chỗ.")] public float bannerTop = 98f;
        public float bannerSlide = 10f, bannerSlideTime = 0.2f;

        [Header("Thông báo lớn + màn tối")]
        public CanvasGroup message;
        public PixelText line1, line2;
        public Color line2Color = new Color32(220, 226, 240, 255);
        public Image fade;

        [Header("Trên thuyền")]
        [Tooltip("Nhắc 'Sóng lớn quá, quay lại thôi!' (neo giữa-đáy tại thuyền).")] public UiTip boatWarnTip;
        public Color boatWarnColor = new Color32(255, 200, 120, 255);
        [Tooltip("Số máu bị trừ (bay lên trên thuyền).")] public RectTransform damageRoot;
        public CanvasGroup damageGroup;
        public PixelText damageText;
        public Color damageColor = new Color32(255, 90, 80, 255);

        [Header("Xem thử trong Editor")]
        public bool previewInEditor = false;

        void OnEnable()
        {
            Instance = this;
            if (Application.isPlaying) HideAll();
        }

        void OnDisable() { if (Instance == this) Instance = null; }

        void Update()
        {
            if (Application.isPlaying) return;
            float a = previewInEditor ? 1f : 0f;
            Alpha(barGroup, a); Alpha(bannerGroup, a); Alpha(message, a); Alpha(damageGroup, a);
            if (fade != null) { var c = fade.color; c.a = 0f; fade.color = c; }
        }

        static void Alpha(CanvasGroup g, float a) { if (g != null && g.alpha != a) g.alpha = a; }

        public void HideAll()
        {
            Alpha(barGroup, 0f); Alpha(bannerGroup, 0f); Alpha(message, 0f); Alpha(damageGroup, 0f);
            SetFade(0f);
            if (boatWarnTip != null) boatWarnTip.Hide();
        }

        static void TL(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
        }

        // ---------------- thanh máu ----------------
        public void SetBarVisible(bool on) => Alpha(barGroup, on ? 1f : 0f);

        public void SetBar(int hp, int max, string zone, bool sharks, int meters)
        {
            int x0 = barW - hpW;
            string hpS = hp + "/" + max;
            int bx = x0 + track.x, by = track.y;
            int bw = barW - bx - 6 - PixelFont.Measure(hpS) - 2;
            float k = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
            int f = Mathf.RoundToInt((bw - 2) * k);
            if (k > 0 && f < 1) f = 1;
            Color col = k > 0.5f ? colHigh : k > 0.25f ? colMid : colLow;
            if (trackBack != null) TL(trackBack.rectTransform, bx, by, bw, track.z);
            if (fill != null) { TL(fill.rectTransform, bx + 1, by + 1, f, track.z - 2); fill.color = col; }
            if (fillHighlight != null) { TL(fillHighlight.rectTransform, bx + 1, by + 1, f, 1); fillHighlight.color = Color.Lerp(col, Color.white, highlightMix); }
            if (fillShade != null) { TL(fillShade.rectTransform, bx + 1, by + track.z - 2, f, 1); fillShade.color = new Color(col.r * shadeMul, col.g * shadeMul, col.b * shadeMul, col.a); }
            if (hpText != null)
            {
                hpText.text = hpS;
                hpText.color = k > 0.25f ? hpTextColor : hpTextLowColor;
            }
            string z = zone + " · " + meters + " m";
            int zw = PixelFont.Measure(z) + 6;
            int zx = Mathf.Max(0, barW - zw);
            if (zoneBack != null) TL(zoneBack, zx, 11, Mathf.Min(zw, barW), 12);
            if (zoneText != null)
            {
                zoneText.text = z;
                zoneText.color = sharks ? zoneSharkColor : zoneColor;
                TL(zoneText.rectTransform, zx + 3, 13 - PixelFont.Above, zw, 13);
            }
        }

        // ---------------- bảng tên vùng ----------------
        public void SetBanner(string name, string sub, bool sharks)
        {
            if (bannerFrame != null) bannerFrame.sprite = sharks ? frameShark : frameCalm;
            bannerName.Set(name);
            bannerSub.Set(sub);
            bannerSub.GetComponent<TMP_Text>().color = sharks ? subSharkColor : subColor;
        }

        /// t = giây từ lúc hiện (trượt xuống 0,2 s). alpha theo nấc 1/4. visible=false: ẩn.
        public void PlaceBanner(bool visible, float t, float alpha)
        {
            if (bannerGroup == null) return;
            bannerGroup.alpha = visible ? Mathf.Ceil(alpha * 4f) / 4f : 0f;
            if (!visible) return;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, bannerSlideTime));
            banner.anchoredPosition = new Vector2(0f, -bannerTop + Mathf.Round((1 - k) * bannerSlide));
        }

        // ---------------- thông báo lớn + màn tối ----------------
        public void SetMessage(string a, string b, Color32 col)
        {
            line1.Set(a ?? "");
            line1.GetComponent<TMP_Text>().color = col;
            bool two = !string.IsNullOrEmpty(b);
            line2.gameObject.SetActive(two);
            if (line2.under != null) line2.under.gameObject.SetActive(two);
            if (two) { line2.Set(b); line2.GetComponent<TMP_Text>().color = line2Color; }
        }

        public void SetMessageAlpha(bool visible, float a)
        {
            if (message != null) message.alpha = visible ? Mathf.Ceil(Mathf.Clamp01(a) * 4f) / 4f : 0f;
        }

        public void SetFade(float v)
        {
            if (fade == null) return;
            float a = Mathf.Round(Mathf.Clamp01(v) * 8f) / 8f;     // tối theo nấc cho hợp chất pixel
            var c = fade.color; c.a = a; fade.color = c;
            fade.enabled = a > 0.001f;
        }

        // ---------------- trên thuyền ----------------
        public void SetDamage(int dmg)
        {
            if (damageText != null) damageText.Set("-" + dmg);
        }

        /// pos: giữa-đáy chữ (px so với tâm màn hình, y hướng xuống).
        public void PlaceDamage(bool visible, Vector2 screenPx, float alpha)
        {
            if (damageGroup == null) return;
            damageGroup.alpha = visible ? alpha : 0f;
            if (visible) damageRoot.anchoredPosition = new Vector2(Mathf.Round(screenPx.x), Mathf.Round(-screenPx.y));
        }

        // ---------------- xem thử ----------------
        [ContextMenu("Xem thử: thanh máu + bảng vùng + thông báo")]
        void Preview()
        {
            previewInEditor = true;
            string zn = SeaZones.Names[Mathf.Min(1, SeaZones.Names.Length - 1)];
            SetBar(63, 100, zn, true, 240);
            SetBanner(zn, "Cách bờ 240 m · Có cá mập!", true);
            PlaceBanner(true, 99f, 1f);
            SetMessage("Thuyền vỡ rồi!", "Mất hết 3 con cá trong balo", new Color32(255, 110, 96, 255));
            SetMessageAlpha(true, 1f);
            if (boatWarnTip != null) boatWarnTip.Show("Sóng lớn quá, quay lại thôi!", boatWarnColor, 0f);
            SetDamage(18);
            PlaceDamage(true, new Vector2(0, -20), 1f);
        }
    }
}
