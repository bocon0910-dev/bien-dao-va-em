using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Pixel art + bố cục dùng chung cho balo và cửa hàng.
    /// Các hàm *Rect trả về vùng bấm (toạ độ trong bảng, y hướng xuống) để phần UI dùng chung với phần vẽ.
    /// </summary>
    public static class InventoryArt
    {
        public const int PanelW = 136, PanelH = 212;
        public const int InfoW = 128, InfoH = 80, ItemInfoH = 60;
        public const int HudW = 28, HudH = 36, MoneyW = 70, MoneyH = 14;
        public const int Cols = 2, PerPage = 10;

        public static readonly Color32 Ink = C(16, 12, 26), Shadow = C(6, 8, 18);
        public static readonly Color32 Frame = C(78, 108, 168), Bg = C(20, 24, 46, 248);
        public static readonly Color32 SlotBg = C(34, 42, 76), SlotIn = C(26, 32, 60), SlotEdge = C(52, 64, 108);
        public static readonly Color32 TabOn = C(48, 62, 110), TabOff = C(26, 32, 58);
        public static readonly Color32 TextMain = C(255, 252, 244), TextDim = C(150, 164, 200), Gold = C(255, 214, 80);

        // ---------------- vùng bấm ----------------
        public static RectInt SlotRect(int i) => new RectInt(6 + (i % Cols) * 64, 38 + (i / Cols) * 31, 60, 28);
        public static RectInt TabRect(int i) => TabRect(i, 2);
        /// Tab thứ i khi bảng có n tab (2 tab: rộng 61 px như cũ).
        public static RectInt TabRect(int i, int n) { int w = (PanelW - 12 - (n - 1) * 2) / n; return new RectInt(6 + i * (w + 2), 19, w, 15); }
        public static readonly RectInt CloseRect = new RectInt(PanelW - 18, 4, 12, 12);
        public static readonly RectInt PrevRect = new RectInt(6, 194, 22, 14);
        public static readonly RectInt NextRect = new RectInt(PanelW - 28, 194, 22, 14);
        public static RectInt ReleaseRect(bool confirm) =>
            confirm ? new RectInt(InfoW - 42, 61, 36, 14) : new RectInt(InfoW - 32, 61, 26, 14);

        public static int Pages(int capacity) => Mathf.Max(1, (capacity + PerPage - 1) / PerPage);

        // =====================================================================
        //  BỘ VẼ DÙNG CHUNG
        // =====================================================================
        public static void Window(PixelCanvas c, Color32 border)
        {
            int W = c.W, H = c.H;
            c.Rect(1, 0, W - 2, H, border);
            c.Rect(0, 1, W, H - 2, border);
            c.Rect(2, 2, W - 4, H - 4, Mul(border, 0.45f));
            c.Rect(3, 3, W - 6, H - 6, Bg);
        }

        public static void ButtonFrame(PixelCanvas c, int ox, int oy, int w, int h)
        {
            Color32 fill = C(36, 50, 90), rim = C(78, 108, 168);
            c.Rect(ox + 1, oy, w - 2, h, fill);
            c.Rect(ox, oy + 1, w, h - 2, fill);
            c.Rect(ox + 1, oy + 1, w - 2, 1, rim); c.Rect(ox + 1, oy + 1, 1, h - 3, rim);
            c.Rect(ox + 1, oy + h - 2, w - 2, 1, Mul(fill, 0.7f));
        }

        /// Nút chữ nhật bo góc có nhãn ở giữa.
        public static void Button(PixelCanvas c, RectInt r, Color32 col, string label, Color32 textCol)
        {
            c.Rect(r.x + 1, r.y, r.width - 2, r.height, col);
            c.Rect(r.x, r.y + 1, r.width, r.height - 2, col);
            c.Rect(r.x + 1, r.y, r.width - 2, 1, Lerp(col, C(255, 255, 255), 0.35f));
            c.Rect(r.x + 1, r.y + r.height - 2, r.width - 2, 1, Mul(col, 0.7f));
            int tw = PixelFont.Measure(label);
            PixelFont.DrawShadowed(c, label, r.x + (r.width - tw + 1) / 2, r.y + (r.height - 7) / 2 - PixelFont.Above, textCol, Mul(col, 0.45f));
        }

        public static void Header(PixelCanvas c, string title, string count, bool countWarn)
        {
            PixelFont.DrawShadowed(c, title, 23, 3, TextMain, Shadow);
            if (count != null)
                PixelFont.DrawShadowed(c, count, CloseRect.x - 5 - PixelFont.Measure(count), 3, countWarn ? C(255, 132, 116) : TextDim, Shadow);
            var x = CloseRect;
            c.Rect(x.x + 1, x.y, x.width - 2, x.height, C(176, 52, 60));
            c.Rect(x.x, x.y + 1, x.width, x.height - 2, C(176, 52, 60));
            c.Rect(x.x + 1, x.y + x.height - 2, x.width - 2, 1, C(126, 30, 44));
            for (int i = 0; i < 6; i++)
            {
                c.Set(x.x + 3 + i, x.y + 3 + i, TextMain);
                c.Set(x.x + 8 - i, x.y + 3 + i, TextMain);
            }
        }

        // ---------------- tab dạng icon ----------------
        public enum TabIcon { Fish, Items, Rod, Bag, Harpoon }
        const int IconTabW = 24;

        /// Tab thứ i trong hàng n tab khi tab "active" đang chọn: tab chọn rộng ra (icon + tên), tab khác chỉ có icon.
        public static RectInt TabRect(int i, int n, int active)
        {
            int total = PanelW - 12, wide = total - (n - 1) * (IconTabW + 2);
            int x = 6;
            for (int k = 0; k < i; k++) x += (k == active ? wide : IconTabW) + 2;
            return new RectInt(x, 19, i == active ? wide : IconTabW, 15);
        }

        public static void Tabs(PixelCanvas c, TabIcon[] icons, string[] names, int tab)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                var r = TabRect(i, icons.Length, tab);
                bool on = i == tab;
                Color32 col = on ? TabOn : TabOff;
                c.Rect(r.x + 1, r.y, r.width - 2, r.height, col);
                c.Rect(r.x, r.y + 1, r.width, r.height - 1, col);
                if (on) c.Rect(r.x + 1, r.y, r.width - 2, 1, C(120, 150, 214));
                var ic = TabIconArt(icons[i]);
                if (!on)
                    for (int k = 0; k < ic.Px.Length; k++) { var p = ic.Px[k]; if (p.a > 0) ic.Px[k] = Lerp(p, TabOff, 0.45f); }
                if (on)
                {
                    int tw = PixelFont.Measure(names[i]), total = ic.W + 3 + tw;
                    int x0 = r.x + (r.width - total) / 2;
                    Blit(c, ic, x0, r.y + 2);
                    PixelFont.DrawShadowed(c, names[i], x0 + ic.W + 3, r.y + 1, TextMain, Shadow);
                }
                else Blit(c, ic, r.x + (r.width - ic.W) / 2, r.y + 2);
            }
            c.Rect(6, 34, PanelW - 12, 2, TabOn);
        }

        static void Blit(PixelCanvas dst, PixelCanvas src, int x0, int y0)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++) { var p = src.Get(x, y); if (p.a > 0) dst.Set(x0 + x, y0 + y, p); }
        }

        /// Icon 12x11 cho tab.
        public static PixelCanvas TabIconArt(TabIcon icon)
        {
            var c = new PixelCanvas(12, 11);
            switch (icon)
            {
                case TabIcon.Fish:
                {
                    Color32 b = C(250, 196, 80), bs = C(214, 140, 50), bh = C(255, 236, 160);
                    c.Rect(3, 3, 6, 5, b); c.Rect(4, 2, 4, 1, b); c.Rect(4, 8, 4, 1, bs); c.Rect(3, 6, 6, 2, bs);
                    c.Rect(4, 3, 3, 1, bh);
                    c.Set(9, 4, b); c.Set(9, 5, b); c.Set(10, 5, b);                    // đầu
                    c.Set(2, 5, bs); c.Set(1, 4, b); c.Set(1, 6, bs); c.Set(0, 3, b); c.Set(0, 7, bs);   // đuôi
                    c.Set(8, 4, C(30, 24, 30));
                    break;
                }
                case TabIcon.Items:
                {
                    Color32 w = C(176, 116, 64), ws = C(132, 82, 46), wh = C(214, 160, 96), gold = C(255, 214, 90);
                    c.Rect(1, 4, 10, 6, w); c.Rect(1, 8, 10, 2, ws);
                    c.Rect(1, 2, 10, 3, wh); c.Rect(1, 4, 10, 1, ws);
                    c.Rect(5, 3, 2, 3, gold); c.Set(5, 5, C(150, 110, 40));
                    break;
                }
                case TabIcon.Rod:
                {
                    Color32 rod = C(206, 170, 110), grip = C(120, 70, 48), reel = C(170, 180, 200), line = C(220, 232, 246);
                    c.Line(1, 10, 10, 1, rod);
                    c.Line(0, 10, 2, 8, grip); c.Line(1, 10, 3, 8, grip);
                    c.Rect(3, 6, 2, 2, reel);
                    c.Line(10, 1, 11, 7, line); c.Set(11, 8, C(236, 70, 60));
                    break;
                }
                case TabIcon.Bag:
                {
                    Color32 body = C(160, 104, 60), flap = C(200, 140, 76), sh = C(120, 76, 44), gold = C(255, 222, 110), dark = C(74, 40, 36);
                    c.Rect(4, 0, 4, 1, dark); c.Set(3, 1, dark); c.Set(8, 1, dark);
                    c.Rect(1, 2, 10, 8, body); c.Rect(9, 5, 2, 5, sh); c.Rect(2, 10, 8, 1, sh);
                    c.Rect(1, 2, 10, 3, flap); c.Rect(1, 5, 10, 1, dark);
                    c.Rect(5, 4, 2, 2, gold);
                    c.Rect(3, 7, 6, 2, Lerp(body, flap, 0.5f));
                    break;
                }
                case TabIcon.Harpoon:
                {
                    Color32 shaft = C(176, 120, 70), metal = C(196, 206, 222), metalSh = C(120, 130, 150), rope = C(230, 214, 170);
                    c.Line(1, 10, 8, 3, shaft);
                    c.Line(8, 3, 11, 0, metal); c.Set(10, 0, metal); c.Set(11, 1, metal);
                    c.Set(8, 1, metalSh); c.Set(7, 2, metalSh); c.Set(10, 4, metalSh); c.Set(9, 5, metalSh);   // ngạnh
                    c.Set(0, 10, rope); c.Set(0, 9, rope); c.Set(1, 8, rope);
                    break;
                }
            }
            c.Outline(Ink);
            return c;
        }

        public static void Tabs(PixelCanvas c, string[] names, int tab)
        {
            for (int i = 0; i < names.Length; i++)
            {
                var r = TabRect(i, names.Length);
                bool on = i == tab;
                Color32 col = on ? TabOn : TabOff;
                c.Rect(r.x + 1, r.y, r.width - 2, r.height, col);
                c.Rect(r.x, r.y + 1, r.width, r.height - 1, col);
                if (on) c.Rect(r.x + 1, r.y, r.width - 2, 1, C(120, 150, 214));
                int tw = PixelFont.Measure(names[i]);
                PixelFont.DrawShadowed(c, names[i], r.x + (r.width - tw) / 2, r.y + 1, on ? TextMain : TextDim, Shadow);
            }
            c.Rect(6, 34, PanelW - 12, 2, TabOn);
        }

        public static void Pager(PixelCanvas c, int page, int pages)
        {
            if (pages <= 1) return;
            Button(c, PrevRect, page > 0 ? C(60, 80, 136) : C(40, 46, 70), "<", page > 0 ? TextMain : TextDim);
            Button(c, NextRect, page < pages - 1 ? C(60, 80, 136) : C(40, 46, 70), ">", page < pages - 1 ? TextMain : TextDim);
            string s = "Trang " + (page + 1) + "/" + pages;
            PixelFont.DrawShadowed(c, s, (PanelW - PixelFont.Measure(s)) / 2, PrevRect.y + 1 - PixelFont.Above + 3, TextDim, Shadow);
        }

        public enum SlotMark { None, Selected, Checked }

        /// Ô chứa một con cá. priceTag: hiện giá bán ở đáy ô (cửa hàng).
        public static void FishSlot(PixelCanvas c, RectInt r, Catch k, SlotMark mark, bool priceTag)
        {
            Color32 rc = FishData.RarityColor(k.Species.Rarity);
            bool on = mark == SlotMark.Checked;
            c.Rect(r.x, r.y, r.width, r.height, Mul(rc, 0.55f));
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, on ? Lerp(SlotBg, C(80, 200, 110), 0.25f) : SlotBg);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, 1, SlotIn);
            c.Rect(r.x + 1, r.y + 1, 1, r.height - 2, SlotIn);
            int cx = r.x + r.width / 2, cy = r.y + (priceTag ? 10 : r.height / 2 - 1);
            for (int y = r.y + 2; y < r.y + r.height - 3; y++)
                for (int x = r.x + 2; x < r.x + r.width - 2; x++)
                {
                    float dx = (x - cx) / 26f, dy = (y - cy) / 12f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 1f && Noise.Bayer(x, y) < (1 - d) * 0.6f) c.Set(x, y, Lerp(SlotBg, rc, 0.22f));
                }
            var art = FishData.Icon(k.Species, r.width - 6, priceTag ? 17 : r.height - 6);
            FishArt.Blit(c, art, cx - art.W / 2, cy - art.H / 2);
            c.Rect(r.x + 2, r.y + r.height - 3, r.width - 4, 1, rc);
            if (k.Big) FishArt.Star(c, r.x + r.width - 8, r.y + 3, C(255, 196, 92));
            if (priceTag)
            {
                string p = Money(FishData.Price(k));
                int w = PixelFont.Measure(p) + 9;
                int px = r.x + r.width - 3 - w, py = r.y + r.height - 12;
                c.Rect(px - 1, py - 1, w + 2, 10, C(14, 16, 30, 230));
                Coin(c, px, py);
                PixelFont.Draw(c, p, px + 9, py + 1 - PixelFont.Above, Gold);
            }
            if (mark == SlotMark.Selected) Border(c, r, C(255, 244, 190));
            if (on)
            {
                Border(c, r, C(120, 236, 140));
                // dấu tích
                int x = r.x + 3, y = r.y + 3;
                c.Rect(x - 1, y - 1, 9, 8, C(40, 140, 70));
                Color32 w = TextMain;
                c.Set(x + 1, y + 3, w); c.Set(x + 2, y + 4, w); c.Set(x + 3, y + 5, w);
                c.Set(x + 4, y + 4, w); c.Set(x + 5, y + 3, w); c.Set(x + 6, y + 2, w); c.Set(x + 6, y + 1, w);
            }
        }

        public static void EmptySlot(PixelCanvas c, RectInt r, bool locked)
        {
            c.Rect(r.x, r.y, r.width, r.height, locked ? C(30, 34, 54) : SlotEdge);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, locked ? C(16, 18, 32) : SlotIn);
            if (!locked) return;
            // ổ khoá
            int x = r.x + r.width / 2 - 3, y = r.y + r.height / 2 - 4;
            Color32 l = C(70, 78, 106);
            c.Rect(x + 1, y, 5, 1, l); c.Set(x + 1, y + 1, l); c.Set(x + 5, y + 1, l); c.Set(x + 1, y + 2, l); c.Set(x + 5, y + 2, l);
            c.Rect(x, y + 3, 7, 5, l);
            c.Set(x + 3, y + 5, C(16, 18, 32));
        }

        static void Border(PixelCanvas c, RectInt r, Color32 col)
        {
            c.Rect(r.x - 1, r.y - 1, r.width + 2, 1, col);
            c.Rect(r.x - 1, r.y + r.height, r.width + 2, 1, col);
            c.Rect(r.x - 1, r.y, 1, r.height, col);
            c.Rect(r.x + r.width, r.y, 1, r.height, col);
        }

        /// Đồng xu vàng 8x8, góc trên-trái tại (x, y).
        public static void Coin(PixelCanvas c, int x, int y)
        {
            Color32 g = C(250, 200, 60), hi = C(255, 244, 170), sh = C(196, 132, 36), ink = C(110, 62, 18);
            c.Rect(x + 2, y, 4, 1, ink); c.Rect(x + 2, y + 7, 4, 1, ink);
            c.Rect(x, y + 2, 1, 4, ink); c.Rect(x + 7, y + 2, 1, 4, ink);
            c.Set(x + 1, y + 1, ink); c.Set(x + 6, y + 1, ink); c.Set(x + 1, y + 6, ink); c.Set(x + 6, y + 6, ink);
            c.Rect(x + 2, y + 1, 4, 6, g); c.Rect(x + 1, y + 2, 6, 4, g);
            c.Rect(x + 2, y + 1, 3, 1, hi); c.Set(x + 1, y + 2, hi);
            c.Rect(x + 5, y + 6, 2, 1, sh); c.Set(x + 6, y + 5, sh);
            c.Rect(x + 3, y + 2, 2, 4, sh); c.Set(x + 3, y + 2, hi);
        }

        public static string Money(int v)
        {
            string s = v.ToString();
            for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, ".");
            return s;
        }

        // =====================================================================
        //  ICON BALO / CẦN CÂU THEO CẤP
        // =====================================================================
        static readonly Color32[][] BagColors =
        {
            new[] { C(170, 92, 50), C(238, 164, 74), C(206, 126, 60) },     // vải
            new[] { C(110, 64, 40), C(168, 102, 58), C(140, 82, 48) },      // da
            new[] { C(44, 104, 86), C(80, 168, 128), C(60, 136, 104) },     // leo núi
            new[] { C(92, 52, 140), C(176, 120, 230), C(130, 84, 190) },    // thám hiểm
        };

        /// Balo 13x14 px, góc trên-trái tại (x, y).
        public static void DrawBackpack(PixelCanvas c, int x, int y, int tier = 0)
        {
            var bc = BagColors[Mathf.Clamp(tier, 0, BagColors.Length - 1)];
            Color32 body = bc[0], bodySh = Mul(bc[0], 0.75f), flap = bc[1], flapSh = Mul(bc[1], 0.82f), pocket = bc[2];
            Color32 hi = Lerp(bc[1], C(255, 240, 200), 0.5f), dark = C(74, 40, 36), gold = C(255, 226, 110), goldSh = C(200, 150, 56);
            Color32 strap = C(100, 110, 140);
            c.Rect(x + 5, y, 3, 1, dark);
            c.Set(x + 4, y + 1, dark); c.Set(x + 8, y + 1, dark);
            c.Rect(x + 1, y + 3, 11, 10, body);
            c.Rect(x + 10, y + 7, 2, 6, bodySh);
            c.Rect(x + 2, y + 13, 9, 1, bodySh);
            c.Rect(x + 2, y + 2, 9, 1, flap);
            c.Rect(x + 1, y + 3, 11, 3, flap);
            c.Rect(x + 10, y + 3, 2, 3, flapSh);
            c.Rect(x + 2, y + 2, 5, 1, hi); c.Set(x + 1, y + 3, hi);
            c.Rect(x + 1, y + 6, 11, 1, dark);
            c.Rect(x + 5, y + 5, 3, 3, gold);
            c.Set(x + 6, y + 6, dark); c.Rect(x + 5, y + 7, 3, 1, goldSh);
            c.Rect(x + 3, y + 9, 7, 4, pocket);
            c.Rect(x + 3, y + 9, 7, 1, hi);
            c.Rect(x + 3, y + 12, 7, 1, bodySh);
            c.Rect(x, y + 4, 1, 7, strap); c.Rect(x + 12, y + 4, 1, 7, strap);
            if (tier >= 3) { c.Set(x + 2, y + 10, C(255, 250, 220)); c.Set(x + 10, y + 4, C(255, 250, 220)); }
        }

        /// Cần câu 18x18 theo cấp, góc trên-trái tại (x, y).
        public static void DrawRod(PixelCanvas c, int x, int y, int tier)
        {
            FishingController.RodColors(tier, out var grip, out var rod, out var tip, out var reel);
            Color32 lineC = C(220, 232, 246), hook = C(200, 210, 220);
            if (tier == 0)
            {
                // cành cây: thân khúc khuỷu, có mấu + nhánh con, dây gai buộc ở ngọn, không có máy
                Color32 bark = rod, barkSh = Mul(rod, 0.62f), twine = reel;
                c.Line(x + 2, y + 17, x + 6, y + 12, bark); c.Line(x + 3, y + 17, x + 7, y + 12, barkSh);
                c.Line(x + 6, y + 12, x + 9, y + 7, bark); c.Line(x + 7, y + 12, x + 10, y + 7, barkSh);
                c.Line(x + 9, y + 7, x + 14, y + 3, bark); c.Set(x + 10, y + 7, barkSh); c.Set(x + 11, y + 6, barkSh);
                c.Set(x + 15, y + 2, tip);
                c.Set(x + 7, y + 11, Mul(rod, 0.45f));                           // mấu cây
                c.Line(x + 8, y + 9, x + 6, y + 7, bark); c.Set(x + 5, y + 6, C(108, 150, 70));    // nhánh con + lá
                c.Set(x + 14, y + 4, twine); c.Set(x + 13, y + 3, twine);        // dây gai quấn ngọn
                lineC = twine;
                c.Line(x + 15, y + 2, x + 16, y + 10, lineC);
                c.Set(x + 16, y + 11, hook); c.Set(x + 15, y + 12, hook);
                return;
            }
            c.Line(x + 2, y + 16, x + 15, y + 2, rod);
            c.Line(x + 3, y + 16, x + 15, y + 3, Mul(rod, 0.7f));
            c.Line(x + 1, y + 17, x + 4, y + 14, grip);
            c.Line(x + 2, y + 17, x + 5, y + 14, grip);
            c.Set(x + 15, y + 2, tip); c.Set(x + 14, y + 3, tip);
            if (tier >= 2)
            {
                // khoen dẫn dây dọc thân + máy to có tay quay
                c.Set(x + 8, y + 8, C(230, 236, 246)); c.Set(x + 11, y + 5, C(230, 236, 246));
                c.Rect(x + 3, y + 10, 4, 4, reel); c.Set(x + 3, y + 10, C(255, 255, 255));
                c.Set(x + 7, y + 11, Mul(reel, 0.6f)); c.Set(x + 8, y + 11, Mul(reel, 0.6f));
                if (tier == 2) { c.Set(x + 5, y + 14, C(236, 70, 64)); c.Set(x + 12, y + 5, C(236, 70, 64)); }   // vạch đỏ carbon
            }
            else
            {
                c.Rect(x + 4, y + 11, 3, 3, reel); c.Set(x + 4, y + 11, C(255, 255, 255));
            }
            c.Line(x + 15, y + 2, x + 16, y + 10, lineC);
            c.Set(x + 16, y + 11, hook); c.Set(x + 15, y + 12, hook);
            if (tier == 3)
            {
                // cần vàng: ánh lấp lánh
                c.Set(x + 9, y + 7, C(255, 255, 230)); c.Set(x + 12, y + 4, C(255, 255, 230));
                c.Set(x + 13, y + 0, C(255, 244, 170)); c.Set(x + 12, y + 1, C(255, 244, 170)); c.Set(x + 14, y + 1, C(255, 244, 170));
            }
            else if (tier == 4)
            {
                // Cần Gỗ Thông: vân gỗ + chùm lá kim xanh và quả thông nhỏ gần ngọn
                c.Set(x + 6, y + 12, Mul(rod, 0.7f)); c.Set(x + 10, y + 8, Mul(rod, 0.7f));
                Color32 nd = C(52, 120, 70), nl = C(96, 170, 96);
                c.Set(x + 12, y + 3, nd); c.Set(x + 13, y + 2, nl); c.Set(x + 11, y + 2, nd); c.Set(x + 12, y + 1, nl);
                c.Set(x + 14, y + 4, nd); c.Set(x + 13, y + 5, nl); c.Set(x + 11, y + 4, nl);
                c.Set(x + 9, y + 9, C(150, 96, 48)); c.Set(x + 9, y + 10, C(110, 66, 34));          // quả thông
            }
            else if (tier == 5)
            {
                // Cần Tuyết: tuyết phủ trên thân + bông tuyết ở máy
                Color32 sn = C(255, 255, 255);
                c.Set(x + 8, y + 9, sn); c.Set(x + 9, y + 8, sn); c.Set(x + 11, y + 6, sn); c.Set(x + 13, y + 4, sn); c.Set(x + 12, y + 4, sn);
                Color32 fl = C(150, 210, 255);
                c.Set(x + 4, y + 8, fl); c.Set(x + 4, y + 9, fl); c.Set(x + 3, y + 9, fl); c.Set(x + 5, y + 9, fl); c.Set(x + 4, y + 10, C(255, 255, 255));
            }
            else if (tier == 6)
            {
                // Cần Băng Giá: tinh thể băng nhô ra dọc thân + ánh lấp lánh lạnh
                Color32 cr = C(200, 244, 255), cd = C(90, 170, 230);
                c.Set(x + 7, y + 9, cr); c.Set(x + 7, y + 8, cd);
                c.Set(x + 10, y + 6, cr); c.Set(x + 10, y + 5, cd); c.Set(x + 11, y + 5, cr);
                c.Set(x + 14, y + 1, cr); c.Set(x + 15, y + 0, C(255, 255, 255)); c.Set(x + 13, y + 0, cd);
                c.Set(x + 12, y + 8, C(255, 255, 255));
            }
            else if (tier == 7)
            {
                // Cần Truyền Thuyết: thân đá đen khắc rune phát sáng + ngọn có quầng sáng cực quang
                Color32 rune = C(110, 255, 210), gold = C(250, 210, 100);
                c.Set(x + 6, y + 12, rune); c.Set(x + 8, y + 10, rune); c.Set(x + 10, y + 8, rune); c.Set(x + 12, y + 6, rune);
                c.Set(x + 14, y + 2, gold); c.Set(x + 15, y + 1, C(255, 255, 230));
                c.Set(x + 16, y + 0, C(170, 255, 230)); c.Set(x + 14, y + 0, C(170, 255, 230)); c.Set(x + 16, y + 2, C(170, 255, 230));
            }
        }

        // =====================================================================
        //  NÚT / ICON
        // =====================================================================
        public static Sprite BagBadge(bool glow) => BagBadge(glow, Progress.BagTier);

        /// Icon balo trên đầu theo cấp balo (công cụ xuất hình dùng để vẽ sẵn mọi cấp).
        public static Sprite BagBadge(bool glow, int tier)
        {
            var c = new PixelCanvas(21, 22);
            int ox = 2, oy = 1;
            ButtonFrame(c, ox, oy, 17, 17);
            c.Rect(ox + 7, oy + 17, 3, 1, C(36, 50, 90)); c.Set(ox + 8, oy + 18, C(36, 50, 90));
            DrawBackpack(c, ox + 2, oy + 1, tier);
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c.ToSprite(10.5f, 21);
        }

        /// Nút balo ở góc màn hình, kèm số cá đang có.
        public static PixelCanvas Hud(int count, int max, int tier)
        {
            var c = new PixelCanvas(HudW, HudH);
            ButtonFrame(c, 2, 1, 24, 24);
            DrawBackpack(c, 7, 6, tier);
            c.Outline(Ink);
            string s = count + "/" + max;
            var t = new PixelCanvas(HudW + 8, 9);
            int w = PixelFont.Measure(s);
            PixelFont.Draw(t, s, (t.W - w) / 2, 1 - PixelFont.Above, count >= max ? C(255, 132, 116) : TextMain);
            t.Outline(Ink, true);
            FishArt.Blit(c, t, -4, 26);
            return c;
        }

        /// Ô hiển thị tiền ở góc trên-trái màn hình.
        public static PixelCanvas MoneyHud(int money)
        {
            var c = new PixelCanvas(MoneyW, MoneyH);
            string s = Money(money);
            int w = Mathf.Min(MoneyW - 2, PixelFont.Measure(s) + 15);
            c.Rect(1, 1, w, 12, C(20, 24, 46, 220));
            c.Rect(2, 0, w - 2, 14, C(20, 24, 46, 220));
            Coin(c, 3, 3);
            PixelFont.Draw(c, s, 13, 4 - PixelFont.Above, Gold);
            c.Outline(Ink);
            return c;
        }

        // =====================================================================
        //  HÒM ĐỒ
        // =====================================================================
        public static Sprite Chest()
        {
            var c = new PixelCanvas(18, 16);
            Color32 lid = C(172, 114, 66), lidHi = C(212, 156, 96), front = C(130, 82, 50), frontSh = C(96, 58, 38);
            Color32 band = C(88, 92, 108), bandHi = C(160, 166, 182), gold = C(244, 204, 92);
            c.Rect(2, 1, 14, 1, lidHi);
            c.Rect(1, 2, 16, 5, lid);
            c.Rect(1, 2, 16, 1, lidHi);
            c.Rect(1, 4, 16, 1, Mul(lid, 0.9f));
            c.Rect(1, 7, 16, 1, frontSh);
            c.Rect(1, 8, 16, 6, front);
            c.Rect(1, 10, 16, 1, Mul(front, 0.88f));
            c.Rect(1, 13, 16, 1, frontSh);
            foreach (int bx in new[] { 3, 13 })
            {
                c.Rect(bx, 1, 2, 13, band);
                c.Set(bx, 1, bandHi); c.Set(bx, 2, bandHi); c.Set(bx, 8, bandHi);
            }
            c.Rect(8, 6, 2, 4, gold);
            c.Set(8, 6, C(255, 240, 170)); c.Set(9, 9, C(176, 136, 50));
            c.Outline(C(26, 18, 34));
            return c.ToSprite(9, 15);
        }

        // =====================================================================
        //  BẢNG BALO
        // =====================================================================
        /// tab: 0 = cá, 1 = vật phẩm. selected: chỉ số tuyệt đối đang chọn (-1 nếu không).
        public static PixelCanvas Panel(int tab, int page, int selected, IReadOnlyList<Catch> fish, int capacity)
        {
            var c = new PixelCanvas(PanelW, PanelH);
            Window(c, Frame);
            DrawBackpack(c, 6, 4, Progress.BagTier);
            if (tab == 0) Header(c, "Balo", fish.Count + "/" + capacity, fish.Count >= capacity);
            else Header(c, "Balo", null, false);
            Tabs(c, new[] { TabIcon.Fish, TabIcon.Items }, new[] { "Cá", "Vật phẩm" }, tab);

            if (tab == 0)
            {
                for (int s = 0; s < PerPage; s++)
                {
                    int i = page * PerPage + s;
                    var r = SlotRect(s);
                    if (i < fish.Count) FishSlot(c, r, fish[i], i == selected ? SlotMark.Selected : SlotMark.None, false);
                    else EmptySlot(c, r, i >= capacity);
                }
                Pager(c, page, Pages(capacity));
            }
            else
            {
                for (int s = 0; s < PerPage; s++)
                {
                    var r = SlotRect(s);
                    if (s > 1) { EmptySlot(c, r, false); continue; }
                    c.Rect(r.x, r.y, r.width, r.height, C(120, 100, 60));
                    c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, SlotBg);
                    if (s == 0) DrawBackpack(c, r.x + (r.width - 13) / 2, r.y + 7, Progress.BagTier);
                    else DrawRod(c, r.x + (r.width - 18) / 2, r.y + 5, Progress.RodTier);
                    if (s == selected) Border(c, r, C(255, 244, 190));
                }
            }
            return c;
        }

        // =====================================================================
        //  CỬA SỔ THÔNG TIN
        // =====================================================================
        public static PixelCanvas Info(Catch k, bool confirmRelease)
        {
            var c = new PixelCanvas(InfoW, InfoH);
            Color32 rc = FishData.RarityColor(k.Species.Rarity);
            Window(c, rc);
            PixelFont.DrawShadowed(c, k.Species.Name, 7, 3, TextMain, Shadow);
            PixelFont.DrawShadowed(c, FishData.RarityName(k.Species.Rarity), 7, 15, rc, Shadow);
            int stars = (int)k.Species.Rarity + 1;
            for (int i = 0; i < stars; i++) FishArt.Star(c, InfoW - 13 - i * 7, 20, rc);
            Field(c, "Dài:", FishData.LengthText(k.Cm), 7, 27);
            Field(c, "Nặng:", FishData.WeightText(k.Kg), 7, 39);
            Field(c, "Nơi bắt:", string.IsNullOrEmpty(k.Place) ? "?" : k.Place, 7, 51);
            Field(c, "Giá:", Money(FishData.Price(k)) + " xu", 7, 63);

            var b = ReleaseRect(confirmRelease);
            Button(c, b, confirmRelease ? C(196, 56, 62) : C(52, 116, 108), confirmRelease ? "Chắc?" : "Thả", TextMain);
            return c;
        }

        public static PixelCanvas ItemInfo(int item)
        {
            var c = new PixelCanvas(InfoW, ItemInfoH);
            Window(c, C(200, 170, 100));
            if (item == 0)
            {
                var b = Progress.Bag;
                PixelFont.DrawShadowed(c, b.Name, 7, 3, TextMain, Shadow);
                Field(c, "Sức chứa:", b.Capacity + " con cá", 7, 16);
                PixelFont.DrawShadowed(c, "Nâng cấp ở nhà bè", 7, 29, TextDim, Shadow);
            }
            else
            {
                PixelFont.DrawShadowed(c, Progress.RodName, 7, 3, TextMain, Shadow);
                Field(c, "Sức kéo:", Mathf.RoundToInt(Progress.RodPower).ToString(), 7, 16);
                Field(c, "May mắn:", "+" + Progress.Luck, 7, 29);
                PixelFont.DrawShadowed(c, "Hợp: " + Progress.Rod.Zone, 7, 42, TextDim, Shadow);
            }
            return c;
        }

        public static void Field(PixelCanvas c, string label, string value, int x, int top)
        {
            PixelFont.DrawShadowed(c, label, x, top, TextDim, Shadow);
            PixelFont.DrawShadowed(c, value, x + PixelFont.Measure(label) + 4, top, TextMain, Shadow);
        }
    }
}
