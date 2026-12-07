using UnityEngine;
using Beach.Pixel;
using Beach.UI;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Giao diện khi ra khơi:
    ///  - Thanh máu thuyền + vùng biển + số mét cách bờ: nằm trên cùng, giữa ô tiền và nút cài đặt (chừa chỗ cho thẻ nhiệm vụ và tầm nhìn).
    ///  - Bảng tên vùng biển hiện ra mỗi khi đi sang vùng mới.
    ///  - Lớp tối dần toàn màn hình (khi vỡ thuyền) + dòng thông báo lớn.
    /// </summary>
    public class SeaHud : MonoBehaviour
    {
        public static SeaHud Instance { get; private set; }
        /// Bảng tên vùng biển đang hiện (thẻ nhiệm vụ né ra).
        public static bool BannerShown { get; private set; }

        public const int BarW = 104, BarH = 24, HpW = 80, BannerW = 156, BannerH = 34;
        Camera cam;
        UiKit.Surface bar, banner, message;
        SpriteRenderer fade;
        PixelCanvas barC, bannerC;
        SeaHudView view;                    // giao diện Canvas (scene); null = vẽ bằng code như cũ
        int lastHp = -1, lastMeters = -1, lastZone = -1, lastMax = -1;
        float bannerT = 99f, messageT = 99f, messageDur, barT;
        float fadeTarget, fadeValue, fadeSpeed = 1f;

        public float FadeValue => fadeValue;

        public void Build(Camera camera, Material unlit)
        {
            Instance = this;
            cam = camera;
            view = SeaHudView.Instance;
            if (view != null)
            {
                view.HideAll();
                if (Islands.Arriving) { fadeValue = fadeTarget = 1f; FadeTo(0f, 1.1f); }   // vừa đi phà tới: sáng dần
                return;
            }
            bar = new UiKit.Surface("BoatHpBar", BarW, BarH, cam.transform, unlit, 3155);
            banner = new UiKit.Surface("ZoneBanner", BannerW, BannerH, cam.transform, unlit, 3156);
            message = new UiKit.Surface("BigMessage", 172, 30, cam.transform, unlit, 3510);
            barC = new PixelCanvas(BarW, BarH);
            bannerC = new PixelCanvas(BannerW, BannerH);

            var dc = new PixelCanvas(4, 4);
            dc.Rect(0, 0, 4, 4, new Color32(0, 0, 0, 255));
            fade = UiKit.NewSr("ScreenFade", cam.transform, unlit, 3500);
            fade.sprite = dc.ToSprite(2, 2);
            fade.transform.localPosition = new Vector3(0, 0, 10);
            fade.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 4, 160, 1);
            if (Islands.Arriving) { fadeValue = fadeTarget = 1f; FadeTo(0f, 1.1f); }   // vừa đi phà tới: sáng dần
        }

        /// Làm tối dần (target 1) hoặc sáng lại (target 0) trong khoảng seconds.
        public void FadeTo(float target, float seconds)
        {
            fadeTarget = target;
            fadeSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        public void ShowMessage(string line1, string line2, Color32 col, float seconds)
        {
            if (view != null) view.SetMessage(line1, line2, col);
            else message.Draw(MessageArt(line1, line2, col));
            messageT = 0f;
            messageDur = seconds;
        }

        public static PixelCanvas MessageArt(string line1, string line2, Color32 col)
        {
            var c = new PixelCanvas(172, 30);
            PixelFont.Draw(c, line1, (172 - PixelFont.Measure(line1)) / 2, 0, col);
            if (!string.IsNullOrEmpty(line2)) PixelFont.Draw(c, line2, (172 - PixelFont.Measure(line2)) / 2, 14, C(220, 226, 240));
            c.Outline(C(8, 6, 14), true);
            return c;
        }

        void ShowZoneBanner(int zone, int meters)
        {
            if (view != null)
            {
                bool sh = SeaZones.HasSharks(zone);
                view.SetBanner(SeaZones.Names[zone], sh ? "Cách bờ " + meters + " m · " + (Islands.IsIce ? "Có thú dữ!" : "Có cá mập!") : "Cách bờ " + meters + " m", sh);
            }
            else
            {
                PaintBanner(bannerC, zone, meters);
                banner.Draw(bannerC);
            }
            bannerT = 0f;
        }

        public static void PaintBanner(PixelCanvas c, int zone, int meters)
        {
            c.Clear();
            Color32 border = SeaZones.HasSharks(zone) ? C(210, 70, 64) : C(86, 170, 160);
            InventoryArt.Window(c, border);
            string name = SeaZones.Names[zone];
            PixelFont.DrawShadowed(c, name, (BannerW - PixelFont.Measure(name)) / 2, 2, InventoryArt.TextMain, InventoryArt.Shadow);
            string sub = SeaZones.HasSharks(zone) ? "Cách bờ " + meters + " m · " + (Islands.IsIce ? "Có thú dữ!" : "Có cá mập!") : "Cách bờ " + meters + " m";
            PixelFont.DrawShadowed(c, sub, (BannerW - PixelFont.Measure(sub)) / 2, 16, SeaZones.HasSharks(zone) ? C(255, 140, 120) : InventoryArt.TextDim, InventoryArt.Shadow);
        }

        void Update()
        {
            float halfH = UiKit.HalfH(cam);
            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing && !InventoryUI.IsOpen;

            // ---- thanh máu + khoảng cách ----
            if (view != null) view.SetBarVisible(sailing); else bar.Sr.enabled = sailing;
            if (boat != null && boat.InBoat)
            {
                int hp = Mathf.CeilToInt(boat.HP), max = Mathf.RoundToInt(boat.MaxHP);
                int meters = Mathf.RoundToInt(SeaZones.Distance(boat.Pos.y));
                int zone = SeaZones.ZoneAt(boat.Pos.y);
                barT += Time.deltaTime;
                bool important = hp != lastHp || zone != lastZone || max != lastMax;
                if (important || (meters != lastMeters && barT >= 0.125f))
                {
                    DrawBar(hp, max, zone, meters);
                    barT = 0f;
                    if (zone != lastZone && lastZone >= 0 && boat.Sailing) ShowZoneBanner(zone, meters);
                    lastHp = hp; lastMeters = meters; lastZone = zone; lastMax = max;
                }
            }
            else lastZone = -1;
            // hàng trên cùng: mép phải sát nút cài đặt, thanh máu (HpW) nằm gọn giữa ô tiền và nút cài đặt; dòng vùng + mét căn phải ngay dưới
            if (view == null)
            {
                float right = BeachLayout.RefW / 2f - 4 - SettingsUI.BtnW - 3;
                bar.Place(right - BarW / 2f, UiKit.HudTop(cam) + BarH / 2f);
            }

            // ---- bảng tên vùng ----
            bannerT += Time.deltaTime;
            bool bannerOn = bannerT < 2.8f && sailing;
            BannerShown = bannerOn;
            if (view != null)
            {
                float va = bannerT > 2.3f ? 1f - (bannerT - 2.3f) / 0.5f : 1f;
                view.PlaceBanner(bannerOn, bannerT, va);
            }
            else banner.Sr.enabled = bannerOn;
            if (view == null && bannerOn)
            {
                float k = Mathf.Clamp01(bannerT / 0.2f);
                banner.Place(0, UiKit.HudTop(cam) + 70 + UiKit.DiamondRowH + BannerH / 2f - Mathf.Round((1 - k) * 10f));
                float a = bannerT > 2.3f ? 1f - (bannerT - 2.3f) / 0.5f : 1f;
                banner.Sr.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }

            // ---- màn hình tối dần ----
            fadeValue = Mathf.MoveTowards(fadeValue, fadeTarget, fadeSpeed * Time.deltaTime);
            if (view != null) view.SetFade(fadeValue);
            else
            {
                fade.enabled = fadeValue > 0.001f;
                // tối theo nấc cho hợp chất pixel
                fade.color = new Color(1, 1, 1, Mathf.Round(fadeValue * 8f) / 8f);
            }

            // ---- thông báo lớn ----
            messageT += Time.deltaTime;
            bool msgOn = messageT < messageDur;
            if (view != null)
            {
                float va = messageT > messageDur - 0.5f ? (messageDur - messageT) / 0.5f : Mathf.Clamp01(messageT / 0.3f);
                view.SetMessageAlpha(msgOn, va);
            }
            else message.Sr.enabled = msgOn;
            if (view == null && msgOn)
            {
                message.Place(0, -20);
                float a = messageT > messageDur - 0.5f ? (messageDur - messageT) / 0.5f : Mathf.Clamp01(messageT / 0.3f);
                message.Sr.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }
        }

        void DrawBar(int hp, int max, int zone, int meters)
        {
            if (view != null) { view.SetBar(hp, max, SeaZones.Names[zone], SeaZones.HasSharks(zone), meters); return; }
            PaintBar(barC, hp, max, zone, meters);
            bar.Draw(barC);
        }

        public static void PaintBar(PixelCanvas c, int hp, int max, int zone, int meters)
        {
            c.Clear();
            // khung thanh máu (chỉ HpW px bên phải; phần trái canvas để trống cho ô tiền)
            int x0 = BarW - HpW;
            var back = C(14, 16, 30, 220);
            c.Rect(x0 + 1, 0, HpW - 2, 11, back);
            c.Rect(x0, 1, HpW, 9, back);
            // trái tim
            string[] heart = { " ## ## ", "#######", "#######", " ##### ", "  ###  ", "   #   " };
            for (int y = 0; y < heart.Length; y++)
                for (int x = 0; x < 7; x++)
                    if (heart[y][x] == '#') c.Set(x0 + 3 + x, 2 + y, y == 0 || (y == 1 && x < 2) ? C(255, 150, 140) : C(232, 58, 64));
            // thanh
            int bx = x0 + 12, by = 2;
            string hpText = hp + "/" + max;
            int bw = BarW - bx - 6 - PixelFont.Measure(hpText) - 2;
            c.Rect(bx, by, bw, 7, C(40, 30, 50));
            float k = max > 0 ? Mathf.Clamp01(hp / (float)max) : 0f;
            int fill = Mathf.RoundToInt((bw - 2) * k);
            if (k > 0 && fill < 1) fill = 1;
            Color32 col = k > 0.5f ? C(96, 220, 110) : k > 0.25f ? C(250, 200, 70) : C(236, 70, 60);
            c.Rect(bx + 1, by + 1, fill, 5, col);
            c.Rect(bx + 1, by + 1, fill, 1, Lerp(col, C(255, 255, 255), 0.45f));
            c.Rect(bx + 1, by + 5, fill, 1, Mul(col, 0.7f));
            PixelFont.Draw(c, hpText, BarW - 3 - PixelFont.Measure(hpText), 2 - PixelFont.Above, k > 0.25f ? C(255, 255, 255) : C(255, 140, 130));
            // vùng + mét
            string z = SeaZones.Names[zone] + " · " + meters + " m";
            int zw = PixelFont.Measure(z) + 6;
            int zx = Mathf.Max(0, BarW - zw);                                   // căn phải, dài thì lấn sang trái (hàng kim cương còn trống)
            c.Rect(zx, 11, Mathf.Min(zw, BarW), 12, C(14, 16, 30, 210));
            PixelFont.Draw(c, z, zx + 3, 13 - PixelFont.Above, SeaZones.HasSharks(zone) ? C(255, 150, 130) : C(200, 226, 240));
        }
    }
}
