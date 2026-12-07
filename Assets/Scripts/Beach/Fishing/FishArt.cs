using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// <summary>
    /// Pixel art cho phần câu cá: 6 loài cá, bong bóng chat, icon cần câu, nút KÉO, thẻ cá, lấp lánh.
    /// </summary>
    public static partial class FishArt
    {
        /// Dán hình src lên dst (bỏ điểm trong suốt).
        public static void Blit(PixelCanvas dst, PixelCanvas src, int dx, int dy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var p = src.Get(x, y);
                    if (p.a > 0) dst.Set(dx + x, dy + y, p);
                }
        }

        static readonly Color32 FishInk = C(20, 18, 32);

        // =====================================================================
        //  BONG BÓNG CHAT
        // =====================================================================
        static readonly Color32 BubbleFill = C(250, 248, 240), BubbleShade = C(218, 218, 230), BubbleInk = C(34, 28, 48);

        static PixelCanvas BubbleBase(Color32 fill, Color32 ink)
        {
            var c = new PixelCanvas(18, 16);
            int ox = 1, oy = 1;
            c.Rect(ox + 1, oy, 14, 11, fill);
            c.Rect(ox, oy + 1, 16, 9, fill);
            c.Rect(ox + 1, oy + 10, 14, 1, Mul(fill, 0.88f));
            c.Rect(ox + 6, oy + 11, 4, 1, fill);
            c.Rect(ox + 7, oy + 12, 2, 1, fill);
            c.Outline(ink);
            return c;
        }

        /// Bong bóng "..." – dots = 1..3
        public static Sprite BubbleDots(int dots)
        {
            var c = BubbleBase(BubbleFill, BubbleInk);
            Color32 d = C(72, 64, 100);
            for (int i = 0; i < dots; i++) c.Rect(5 + i * 3, 5, 2, 2, d);
            return c.ToSprite(9, 15);
        }

        /// Bong bóng "!" – flash = viền đỏ để nhấp nháy
        public static Sprite BubbleAlert(bool flash)
        {
            var c = BubbleBase(C(255, 242, 196), flash ? C(214, 30, 44) : BubbleInk);
            Color32 r = C(226, 36, 46), rd = C(150, 18, 32);
            c.Rect(8, 2, 2, 6, r); c.Rect(9, 2, 1, 6, rd);
            c.Rect(8, 9, 2, 2, r); c.Set(9, 10, rd);
            return c.ToSprite(9, 15);
        }

        /// Icon cần câu nổi trên đầu – bấm để quăng câu. glow = khung sáng nhấp nháy.
        public static Sprite RodBadge(bool glow)
        {
            var c = new PixelCanvas(21, 22);
            int ox = 2, oy = 1;
            Color32 fill = C(36, 50, 90), rim = C(78, 108, 168);
            c.Rect(ox + 1, oy, 15, 17, fill);
            c.Rect(ox, oy + 1, 17, 15, fill);
            c.Rect(ox + 1, oy + 1, 15, 1, rim); c.Rect(ox + 1, oy + 1, 1, 14, rim);
            c.Rect(ox + 1, oy + 15, 15, 1, Mul(fill, 0.7f));
            // đuôi chỉ xuống đầu nhân vật
            c.Rect(ox + 7, oy + 17, 3, 1, fill); c.Set(ox + 8, oy + 18, fill);
            // cần câu
            c.Line(ox + 3, oy + 14, ox + 14, oy + 3, C(222, 176, 112));
            c.Line(ox + 4, oy + 14, ox + 14, oy + 4, C(140, 92, 56));
            c.Line(ox + 3, oy + 14, ox + 5, oy + 12, C(56, 40, 40));
            c.Rect(ox + 5, oy + 10, 2, 2, C(200, 208, 220)); c.Set(ox + 5, oy + 10, C(250, 250, 255));
            // dây + phao
            c.Line(ox + 14, oy + 3, ox + 14, oy + 9, C(220, 232, 246));
            c.Set(ox + 14, oy + 10, C(232, 52, 52)); c.Set(ox + 14, oy + 11, C(232, 52, 52)); c.Set(ox + 14, oy + 12, C(240, 240, 240));
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c.ToSprite(10.5f, 21);
        }

        // =====================================================================
        //  THẺ CÁ VỪA BẮT ĐƯỢC
        // =====================================================================
        public static Sprite CatchCard(Catch k)
        {
            int W = 156, H = 58;
            var c = new PixelCanvas(W, H);
            Color32 rc = FishData.RarityColor(k.Species.Rarity);
            Color32 bg = C(20, 24, 46, 244), slot = C(34, 42, 76);
            c.Rect(1, 0, W - 2, H, rc);
            c.Rect(0, 1, W, H - 2, rc);
            c.Rect(2, 2, W - 4, H - 4, Mul(rc, 0.45f));
            c.Rect(3, 3, W - 6, H - 6, bg);
            // ô hiển thị cá
            c.Rect(7, 7, 40, 40, slot);
            for (int y = 7; y < 47; y++)
                for (int x = 7; x < 47; x++)
                {
                    float dx = x - 27, dy = y - 27;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 19 && Noise.Bayer(x, y) < (1 - d / 19f) * 0.7f) c.Set(x, y, Lerp(slot, rc, 0.25f));
                }
            if (k.Species.Rarity >= Rarity.Epic)
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2;
                    for (int r = 9; r < 19; r += 2)
                        c.Set(27 + Mathf.RoundToInt(Mathf.Cos(a) * r), 27 + Mathf.RoundToInt(Mathf.Sin(a) * r), Lerp(slot, rc, 0.5f));
                }
            var art = FishData.Icon(k.Species, 38, 30);
            Blit(c, art, 27 - art.W / 2, 27 - art.H / 2);
            // chữ
            Color32 shadow = C(6, 8, 18);
            PixelFont.DrawShadowed(c, k.Species.Name, 53, 3, C(255, 252, 244), shadow);
            PixelFont.DrawShadowed(c, FishData.RarityName(k.Species.Rarity), 53, 16, rc, shadow);
            string size = FishData.LengthText(k.Cm), kg = FishData.WeightText(k.Kg);
            PixelFont.DrawShadowed(c, size, 53, 29, C(196, 210, 236), shadow);
            PixelFont.DrawShadowed(c, kg, 53 + PixelFont.Measure(size) + 8, 29, C(196, 210, 236), shadow);
            if (k.Big) PixelFont.DrawShadowed(c, "Cỡ bự!", 53, 42, C(255, 170, 90), shadow);
            // sao độ hiếm (dưới ô cá)
            int stars = (int)k.Species.Rarity + 1;
            int s0 = 27 - (stars * 7 - 2) / 2;
            for (int i = 0; i < stars; i++) Star(c, s0 + i * 7, 40, rc);
            return c.ToSprite(W / 2f, H / 2f);
        }

        internal static void Star(PixelCanvas c, int x, int y, Color32 col)
        {
            Color32 d = Mul(col, 0.6f);
            c.Set(x + 2, y, col);
            c.Rect(x + 1, y + 1, 3, 1, col);
            c.Rect(x, y + 2, 5, 1, col);
            c.Rect(x + 1, y + 3, 3, 1, col);
            c.Set(x, y + 4, d); c.Set(x + 4, y + 4, d);
            c.Set(x + 2, y + 2, C(255, 255, 240));
        }

        // =====================================================================
        //  LẤP LÁNH
        // =====================================================================
        public static Sprite[] Sparkle()
        {
            var r = new Sprite[3];
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(9, 9);
                int arm = f + 1;
                Color32 w = C(255, 255, 255), soft = C(255, 255, 255, 150);
                c.Set(4, 4, w);
                for (int i = 1; i <= arm; i++)
                {
                    Color32 col = i == arm ? soft : w;
                    c.Set(4 + i, 4, col); c.Set(4 - i, 4, col); c.Set(4, 4 + i, col); c.Set(4, 4 - i, col);
                }
                if (f == 2) { c.Set(3, 3, soft); c.Set(5, 5, soft); c.Set(3, 5, soft); c.Set(5, 3, soft); }
                r[f] = c.ToSprite(4.5f, 4.5f);
            }
            return r;
        }
    }
}
