using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;
using static Beach.UI.InventoryArt;

namespace Beach.UI
{
    /// <summary>
    /// Pixel art cho ông Tư bán cá: nhân vật, quầy, bảng hiệu, dấu $, icon, và bảng Bán / Mua.
    /// </summary>
    public static class ShopArt
    {
        public const int ShopH = 238;

        // ---------------- vùng bấm (toạ độ trong bảng) ----------------
        public static readonly RectInt AllRect = new RectInt(6, 215, 36, 16);
        public static readonly RectInt SellRect = new RectInt(PanelW - 44, 214, 38, 18);

        // =====================================================================
        //  NHÂN VẬT – ông Tư đội nón lá
        // =====================================================================
        public static Sprite[] Merchant()
        {
            return new[] { MerchantFrame(0, false), MerchantFrame(1, false), MerchantFrame(0, true) };
        }

        /// Cùng khung 16x25 và tỉ lệ với nhân vật chính (đầu 8px, thân 8px, chân ngắn).
        static Sprite MerchantFrame(int breath, bool blink)
        {
            var c = new PixelCanvas(16, 25);
            int y0 = 4 + breath;
            Color32 hat = C(232, 210, 150), hatSh = C(198, 172, 114), hatRing = C(212, 188, 128), brim = C(172, 146, 96);
            Color32 skin = C(214, 164, 124), skinSh = C(176, 128, 96), beard = C(234, 232, 226), beardSh = C(196, 194, 194);
            Color32 shirt = C(70, 84, 128), shirtSh = C(52, 62, 98), shirtHi = C(100, 116, 164);
            Color32 pants = C(46, 42, 54), sandal = C(124, 84, 52), eye = C(30, 22, 26);

            // chân + dép (cố định, không nhấp nhô khi thở)
            c.Rect(5, y0 + 15, 2, 21 - (y0 + 15), pants); c.Rect(9, y0 + 15, 2, 21 - (y0 + 15), pants);
            c.Rect(5, 21, 2, 1, sandal); c.Rect(9, 21, 2, 1, sandal);
            // áo bà ba
            c.Rect(4, y0 + 9, 8, 6, shirt);
            c.Rect(10, y0 + 9, 2, 6, shirtSh);
            c.Rect(4, y0 + 10, 1, 4, shirtHi);
            c.Rect(4, y0 + 14, 8, 1, shirtSh);
            c.Set(8, y0 + 11, C(214, 214, 222)); c.Set(8, y0 + 13, C(214, 214, 222));
            // tay chắp sau lưng một nửa, tay kia buông
            c.Rect(2, y0 + 9, 2, 4, shirt); c.Set(2, y0 + 10, shirtSh);
            c.Rect(12, y0 + 9, 2, 4, shirtSh);
            c.Rect(2, y0 + 13, 2, 1, skin); c.Rect(12, y0 + 13, 2, 1, skinSh);
            // mặt
            c.Rect(4, y0 + 5, 8, 3, skin);
            c.Rect(4, y0 + 5, 8, 1, skinSh);                       // bóng vành nón
            c.Rect(5, y0 + 5, 2, 1, beard); c.Rect(9, y0 + 5, 2, 1, beard);   // lông mày bạc
            if (blink) { c.Set(6, y0 + 6, skinSh); c.Set(9, y0 + 6, skinSh); }
            else { c.Set(6, y0 + 6, eye); c.Set(9, y0 + 6, eye); }
            // râu bạc
            c.Rect(5, y0 + 7, 6, 1, beard);
            c.Rect(4, y0 + 8, 8, 1, beard);
            c.Rect(5, y0 + 9, 6, 1, beard);
            c.Rect(6, y0 + 10, 4, 1, beardSh);
            c.Set(10, y0 + 8, beardSh); c.Set(10, y0 + 9, beardSh);
            // nón lá
            for (int r = 0; r <= 6; r++)
            {
                float half = 0.6f + r * 1.1f;
                int xa = Mathf.RoundToInt(7.5f - half + 0.5f), xb = Mathf.RoundToInt(7.5f + half - 0.5f);
                for (int x = xa; x <= xb; x++)
                {
                    Color32 col = x > 8 ? hatSh : hat;
                    if (r == 3) col = x > 8 ? Mul(hatRing, 0.92f) : hatRing;
                    c.Set(x, y0 - 2 + r, col);
                }
            }
            c.Set(7, y0 - 2, C(250, 238, 200));
            c.Rect(1, y0 + 4, 14, 1, brim);
            c.Rect(2, y0 + 4, 5, 1, Lerp(brim, hat, 0.5f));
            c.Outline(C(24, 18, 28));
            return c.ToSprite(8, 23);
        }

        // =====================================================================
        public static Sprite Counter()
        {
            var c = new PixelCanvas(40, 21);
            Color32 top = C(170, 122, 78), topHi = C(204, 156, 104), front = C(118, 80, 50), frontSh = C(88, 58, 38);
            c.Rect(1, 1, 38, 6, top);
            c.Rect(1, 1, 38, 1, topHi);
            for (int x = 3; x < 38; x += 7) c.Rect(x, 2, 1, 5, Mul(top, 0.88f));
            c.Rect(1, 7, 38, 11, front);
            for (int x = 1; x < 39; x += 6) c.Rect(x, 8, 1, 10, frontSh);
            c.Rect(1, 7, 38, 1, frontSh);
            c.Rect(1, 17, 38, 1, frontSh);
            c.Rect(2, 18, 3, 2, frontSh); c.Rect(35, 18, 3, 2, frontSh);
            // khay đá với vài con cá
            c.Rect(4, 2, 18, 4, C(176, 214, 226));
            c.Rect(4, 2, 18, 1, C(220, 240, 246));
            Color32 fish1 = C(150, 170, 196), fish2 = C(226, 110, 100);
            for (int i = 0; i < 3; i++)
            {
                int fx = 6 + i * 5, fy = 3 + (i % 2);
                Color32 f = i == 1 ? fish2 : fish1;
                c.Rect(fx, fy, 3, 1, f); c.Set(fx - 1, fy, Mul(f, 0.8f)); c.Set(fx + 3, fy, C(30, 30, 40));
            }
            // cân
            c.Ellipse(30, 3.5f, 5, 2, C(186, 192, 204));
            c.Ellipse(30, 3.5f, 3.5f, 1.2f, C(150, 156, 170));
            c.Rect(29, 5, 3, 2, C(96, 100, 116));
            c.Set(28, 3, C(240, 244, 250));
            c.Outline(C(24, 16, 20));
            return c.ToSprite(20, 20);
        }

        static readonly string[] Dollar =
        {
            "   #   ",
            " ######",
            "##  #  ",
            "##  #  ",
            " ##### ",
            "   # ##",
            "   # ##",
            "###### ",
            "   #   ",
        };

        /// Dấu $ vàng phát sáng (unlit) trên đầu ông Tư.
        public static Sprite DollarMark()
        {
            var c = new PixelCanvas(13, 15);
            Color32 g = C(255, 210, 56), hi = C(255, 250, 196), sh = C(214, 146, 26);
            for (int y = 0; y < Dollar.Length; y++)
                for (int x = 0; x < Dollar[y].Length; x++)
                    if (Dollar[y][x] == '#')
                    {
                        Color32 col = g;
                        if (y <= 1 || x <= 1) col = hi;
                        else if (y >= 6 && x >= 4) col = sh;
                        c.Set(3 + x, 3 + y, col);
                    }
            c.Outline(C(120, 66, 10));
            c.Outline(C(255, 196, 60, 110));
            return c.ToSprite(6.5f, 14);
        }

        /// Icon "bán cá" nổi trên đầu người chơi khi đứng trước quầy.
        public static Sprite ShopBadge(bool glow)
        {
            var c = new PixelCanvas(21, 22);
            int ox = 2, oy = 1;
            ButtonFrame(c, ox, oy, 17, 17);
            c.Rect(ox + 7, oy + 17, 3, 1, C(36, 50, 90)); c.Set(ox + 8, oy + 18, C(36, 50, 90));
            Coin(c, ox + 6, oy + 2);
            Coin(c, ox + 2, oy + 7);
            // con cá nhỏ
            Color32 f = C(150, 190, 230);
            c.Rect(ox + 10, oy + 11, 4, 2, f); c.Set(ox + 9, oy + 10, f); c.Set(ox + 9, oy + 13, f);
            c.Set(ox + 13, oy + 11, C(20, 20, 30));
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c.ToSprite(10.5f, 21);
        }

        // =====================================================================
        //  BẢNG CỬA HÀNG
        // =====================================================================
        static void ShopHeader(PixelCanvas c)
        {
            Coin(c, 7, 5);
            Header(c, Islands.Buyer, null, false);
            string m = Money(Progress.Money);
            int w = PixelFont.Measure(m);
            int x = CloseRect.x - 6 - w;
            Coin(c, x - 10, 4);
            PixelFont.DrawShadowed(c, m, x, 3, Gold, Shadow);
        }

        /// tab 0: bán. checkedSet: chỉ số tuyệt đối các con cá đang chọn.
        public static PixelCanvas SellPanel(int page, HashSet<int> checkedSet, IReadOnlyList<Catch> fish, int capacity)
        {
            var c = new PixelCanvas(PanelW, ShopH);
            Window(c, C(200, 160, 70));
            ShopHeader(c);
            // ông Tư chỉ thu mua cá: dải hướng dẫn thay cho hàng tab
            c.Rect(6, 19, PanelW - 12, 15, TabOn);
            c.Rect(6, 34, PanelW - 12, 2, TabOn);
            string hint = "Chọn cá để bán";
            PixelFont.DrawShadowed(c, hint, (PanelW - PixelFont.Measure(hint)) / 2, 20, TextMain, Shadow);
            if (fish.Count == 0)
                PixelFont.DrawShadowed(c, "Balo chưa có cá", (PanelW - PixelFont.Measure("Balo chưa có cá")) / 2, 60, TextDim, Shadow);
            for (int s = 0; s < PerPage; s++)
            {
                int i = page * PerPage + s;
                var r = SlotRect(s);
                if (i < fish.Count) FishSlot(c, r, fish[i], checkedSet.Contains(i) ? SlotMark.Checked : SlotMark.None, true);
                else if (fish.Count > 0) EmptySlot(c, r, i >= capacity);
            }
            Pager(c, page, Pages(Mathf.Max(fish.Count, 1)));

            // chân bảng: chọn hết, tổng tiền, nút bán
            c.Rect(6, 210, PanelW - 12, 1, TabOn);
            bool all = fish.Count > 0 && checkedSet.Count == fish.Count;
            Button(c, AllRect, fish.Count == 0 ? C(40, 46, 70) : all ? C(60, 140, 90) : C(60, 80, 136), "Tất cả", fish.Count == 0 ? TextDim : TextMain);
            int total = 0;
            foreach (int i in checkedSet) if (i < fish.Count) total += FishData.Price(fish[i]);
            string t = Money(total);
            Coin(c, 47, 219);
            PixelFont.DrawShadowed(c, t, 57, 219 - PixelFont.Above + 1, total > 0 ? Gold : TextDim, Shadow);
            bool can = checkedSet.Count > 0;
            Button(c, SellRect, can ? C(226, 150, 40) : C(70, 74, 92), "Bán", can ? TextMain : C(140, 144, 160));
            return c;
        }

    }
}
