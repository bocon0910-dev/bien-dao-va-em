using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;
using static Beach.UI.InventoryArt;

namespace Beach.UI
{
    /// <summary>
    /// Pixel art cho quầy của chú Ba ở nhà bè: bảng cửa hàng (Cần câu / Balo / Lao), icon chỉ số, icon trên đầu.
    /// </summary>
    public static class UpgradeArt
    {
        public const int PanelH = 226;

        // ---------------- vùng bấm (toạ độ trong bảng) ----------------
        public static RectInt RowRect(int i) => new RectInt(6, 40 + i * 54, PanelW - 12, 50);
        public static RectInt StatBuyRect(int i)
        {
            var r = RowRect(i);
            return new RectInt(r.x + r.width - 50, r.y + r.height - 20, 46, 16);
        }
        public static readonly RectInt BagCard = new RectInt(6, 40, PanelW - 12, 90);

        /// Hàng cần câu thứ i (4 hàng) + nút mua / dùng.
        public static RectInt RodRowRect(int i) => new RectInt(6, 38 + i * 46, PanelW - 12, 44);
        public static RectInt RodBuyRect(int i)
        {
            var r = RodRowRect(i);
            return new RectInt(r.x + r.width - 50, r.y + r.height - 19, 46, 16);
        }
        public static readonly RectInt BagBuyRect = new RectInt(6 + PanelW - 12 - 58, 40 + 90 - 20, 54, 16);

        static readonly Color32[] StatColor = { C(244, 110, 80), C(90, 190, 255), C(120, 226, 110) };

        static readonly string[][] StatIcons =
        {
            new[]   // sức kéo: quả tạ (bánh tạ to – nhỏ – thanh – nhỏ – to)
            {
                ".........",
                "#.......#",
                "##.....##",
                "##.....##",
                "#########",
                "##.....##",
                "##.....##",
                "#.......#",
                ".........",
            },
            new[]   // may mắn: cỏ bốn lá
            {
                ".##.##...",
                "###.###..",
                "###.###..",
                "...#.....",
                "###.###..",
                "###.###..",
                ".##.##.#.",
                ".......#.",
                "........#",
            },
        };

        /// Icon chỉ số 9×9: 0 sức kéo (đỏ), 1 may mắn (xanh lá).
        public static void StatIcon(PixelCanvas c, int x, int y, int stat)
        {
            var rows = StatIcons[stat];
            Color32 col = StatColor[stat == 0 ? 0 : 2], hi = Lerp(col, C(255, 255, 255), 0.45f), sh = Mul(col, 0.55f);
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                    if (rows[j][i] == '#')
                    {
                        c.Set(x + i, y + j, j <= 2 ? hi : col);
                        if (j + 1 >= rows.Length || rows[j + 1][i] != '#') c.Set(x + i, y + j + 1, sh);
                    }
        }

        // =====================================================================
        //  BẢNG NÂNG CẤP
        // =====================================================================
        static void MoneyHeader(PixelCanvas c, string title)
        {
            DrawRod(c, 2, 0, Progress.RodTier);
            Header(c, title, null, false);
            string m = Money(Progress.Money);
            int x = CloseRect.x - 6 - PixelFont.Measure(m);
            Coin(c, x - 10, 4);
            PixelFont.DrawShadowed(c, m, x, 3, Gold, Shadow);
        }

        public static PixelCanvas Panel(int tab)
        {
            var c = new PixelCanvas(PanelW, PanelH);
            Window(c, C(86, 170, 160));
            MoneyHeader(c, Islands.Smith);
            Tabs(c, new[] { TabIcon.Rod, TabIcon.Bag, TabIcon.Harpoon }, new[] { "Cần câu", "Balo", "Lao" }, tab);
            if (tab == 0)
                for (int i = 0; i < Progress.RodsPerIsland; i++) RodRow(c, i);
            else if (tab == 1)
                BagCardDraw(c);
            else if (!Progress.HasHarpoon)
                HarpoonBuyCard(c);
            else
                for (int i = 0; i < 3; i++) HarpoonRow(c, i);
            return c;
        }

        // ---------------- mục LAO (săn cá mập) ----------------
        static readonly Color32[] HarpoonColor = { C(244, 110, 80), C(255, 200, 80), C(150, 200, 255) };

        static readonly string[][] HarpoonIcons =
        {
            new[]   // sức mạnh: mũi lao
            {
                "....#....",
                "...###...",
                "..#####..",
                ".#.###.#.",
                "....#....",
                "....#....",
                "....#....",
                "....#....",
                "...###...",
            },
            new[]   // tầm ném: mũi tên hai đầu
            {
                ".........",
                ".........",
                ".#.....#.",
                "##.....##",
                "#########",
                "##.....##",
                ".#.....#.",
                ".........",
                ".........",
            },
            new[]   // tốc độ ném: tia chớp
            {
                ".....##..",
                "....##...",
                "...##....",
                "..######.",
                ".....##..",
                "....##...",
                "...##....",
                "..##.....",
                ".#.......",
            },
        };

        public static void HarpoonIcon(PixelCanvas c, int x, int y, int stat)
        {
            var rows = HarpoonIcons[stat];
            Color32 col = HarpoonColor[stat], hi = Lerp(col, C(255, 255, 255), 0.45f);
            for (int j = 0; j < rows.Length; j++)
                for (int i = 0; i < rows[j].Length; i++)
                    if (rows[j][i] == '#') c.Set(x + i, y + j, j <= 2 ? hi : col);
        }

        /// Cây lao móc to vẽ trên thẻ mua (nằm chéo).
        public static void DrawHarpoonBig(PixelCanvas c, int x0, int y0, int len)
        {
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), steel = C(226, 232, 242), steelSh = C(140, 150, 168), rope = C(236, 220, 180);
            for (int i = 0; i < len; i++)
            {
                int x = x0 + i, y = y0 + len / 3 - i / 3;
                c.Set(x, y, i > len - 6 ? (i % 2 == 0 ? steel : steelSh) : (i % 4 == 0 ? woodSh : wood));
                c.Set(x, y + 1, i > len - 6 ? steelSh : woodSh);
            }
            int tx = x0 + len - 5, ty = y0 + len / 3 - (len - 5) / 3;
            c.Set(tx, ty - 2, steelSh); c.Set(tx - 1, ty - 3, steelSh);       // ngạnh
            c.Set(tx, ty + 3, steelSh); c.Set(tx - 1, ty + 4, steelSh);
            for (int k = 0; k < 6; k++) c.Set(x0 + 2 + k % 3, y0 + len / 3 + 2 + k / 3, rope);   // cuộn dây ở đuôi
        }

        static void HarpoonBuyCard(PixelCanvas c)
        {
            var r = BagCard;
            c.Rect(r.x, r.y, r.width, r.height, C(52, 64, 108));
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, C(28, 34, 62));
            DrawHarpoonBig(c, r.x + 6, r.y + 4, 40);
            PixelFont.DrawShadowed(c, "Lao móc", r.x + 52, r.y + 4, TextMain, Shadow);
            PixelFont.DrawShadowed(c, "Săn cá mập", r.x + 52, r.y + 16, Gold, Shadow);
            PixelFont.DrawShadowed(c, "Cá mập nổi vây", r.x + 5, r.y + 34, TextDim, Shadow);
            PixelFont.DrawShadowed(c, "trong tầm là tự ném", r.x + 5, r.y + 46, TextDim, Shadow);
            PixelFont.DrawShadowed(c, "Dùng mãi", r.x + 5, r.y + 72, TextMain, Shadow);
            PriceButton(c, BagBuyRect, Progress.HarpoonPrice);
        }

        static string HarpoonEffect(int i, int lv)
        {
            switch (i)
            {
                case 0: return Num(Progress.HarpoonDamageAt(lv));
                case 1: return Mathf.RoundToInt(Progress.HarpoonRangeAt(lv)).ToString();
                default: return Progress.HarpoonCooldownAt(lv).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
            }
        }

        static void HarpoonRow(PixelCanvas c, int i)
        {
            var r = RowRect(i);
            int lv = Progress.HarpoonStat(i);
            bool max = lv >= Progress.MaxStat;
            Color32 col = HarpoonColor[i];

            c.Rect(r.x, r.y, r.width, r.height, C(52, 64, 108));
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, C(28, 34, 62));
            HarpoonIcon(c, r.x + 4, r.y + 4, i);
            PixelFont.DrawShadowed(c, Progress.HarpoonStatNames[i], r.x + 16, r.y + 1, TextMain, Shadow);
            string lvText = lv + "/" + Progress.MaxStat;
            PixelFont.DrawShadowed(c, lvText, r.x + r.width - 5 - PixelFont.Measure(lvText), r.y + 1, max ? Gold : TextDim, Shadow);

            for (int k = 0; k < Progress.MaxStat; k++)
            {
                int px = r.x + 5 + k * 11, py = r.y + 17;
                bool on = k < lv;
                c.Rect(px, py, 10, 5, on ? Mul(col, 0.6f) : C(18, 22, 40));
                c.Rect(px + 1, py + 1, 8, 3, on ? col : C(38, 46, 78));
                if (on) c.Rect(px + 1, py + 1, 8, 1, Lerp(col, C(255, 255, 255), 0.45f));
            }

            string unit = i == 1 ? " px" : i == 2 ? " s" : "";
            string eff = max ? HarpoonEffect(i, lv) + unit : HarpoonEffect(i, lv) + " → " + HarpoonEffect(i, lv + 1) + unit;
            PixelFont.DrawShadowed(c, eff, r.x + 5, r.y + 27, max ? Gold : TextMain, Shadow);

            var b = StatBuyRect(i);
            if (max)
            {
                PixelFont.DrawShadowed(c, "Tối đa", b.x + b.width - PixelFont.Measure("Tối đa"), b.y + 1, C(120, 236, 140), Shadow);
                return;
            }
            PriceButton(c, b, Progress.HarpoonStatPrice(i));
        }

        static string Num(float v) => v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        /// Một hàng cần câu: hình cần + tên + vùng phù hợp + sức / may mắn + nút (giá · Dùng · Đang dùng).
        static void RodRow(PixelCanvas c, int row)
        {
            int i = Progress.IslandRod0 + row;               // hàng → cần của đảo đang đứng
            var rod = Progress.Rods[i];
            var r = RodRowRect(row);
            bool owned = Progress.OwnsRod(i), used = Progress.EquippedRod == i;
            Color32 frame = used ? C(120, 200, 140) : C(52, 64, 108);
            c.Rect(r.x, r.y, r.width, r.height, frame);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, used ? C(30, 52, 56) : C(28, 34, 62));

            DrawRod(c, r.x + 3, r.y + 13, i);
            PixelFont.DrawShadowed(c, rod.Name, r.x + 24, r.y + 2, i == 3 || i == 7 ? Gold : TextMain, Shadow);
            // chỉ số bằng icon: quả tạ = sức kéo, cỏ bốn lá = may mắn
            int ix = r.x + 24, iy = r.y + 14, ty = iy + 1 - PixelFont.Above;     // chữ số cao bằng icon
            StatIcon(c, ix, iy, 0);
            string pw = Mathf.RoundToInt(rod.Power).ToString();
            PixelFont.DrawShadowed(c, pw, ix + 11, ty, StatColor[0], Shadow);
            if (rod.Luck > 0)
            {
                ix += 11 + PixelFont.Measure(pw) + 7;
                StatIcon(c, ix, iy, 1);
                PixelFont.DrawShadowed(c, "+" + rod.Luck, ix + 11, ty, StatColor[2], Shadow);
            }

            var bt = RodBuyRect(row);
            if (used) PixelFont.DrawShadowed(c, "Đang dùng", bt.x + bt.width - PixelFont.Measure("Đang dùng"), bt.y + 4, C(120, 236, 140), Shadow);
            else if (owned) Button(c, bt, C(52, 116, 108), "Dùng", TextMain);
            else PriceButton(c, bt, rod.Price);
        }

        static void PriceButton(PixelCanvas c, RectInt b, int price)
        {
            bool can = Progress.Money >= price;
            Color32 bc = can ? C(62, 150, 84) : C(70, 74, 92);
            Button(c, b, bc, "", TextMain);
            string p = Money(price);
            int w = PixelFont.Measure(p) + 10;
            int x = b.x + (b.width - w) / 2;
            Coin(c, x, b.y + 4);
            PixelFont.DrawShadowed(c, p, x + 10, b.y + 5 - PixelFont.Above, can ? TextMain : C(150, 154, 170), Mul(bc, 0.45f));
        }

        static void BagCardDraw(PixelCanvas c)
        {
            var r = BagCard;
            var tiers = Progress.Bags;
            int cur = Progress.BagTier;
            bool max = cur >= tiers.Length - 1;
            int nxt = max ? cur : cur + 1;

            c.Rect(r.x, r.y, r.width, r.height, C(52, 64, 108));
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, C(28, 34, 62));

            DrawBackpack(c, r.x + 6, r.y + 6, cur);
            if (!max)
            {
                PixelFont.Draw(c, "→", r.x + 24, r.y + 10 - PixelFont.Above, TextDim);
                DrawBackpack(c, r.x + 35, r.y + 6, nxt);
            }
            var t = tiers[nxt];
            PixelFont.DrawShadowed(c, t.Name, r.x + 5, r.y + 23, max ? TextDim : TextMain, Shadow);
            Field(c, "Sức chứa:", max ? t.Capacity + " con" : tiers[cur].Capacity + " → " + t.Capacity + " con", r.x + 5, r.y + 36);

            // các mốc sức chứa
            for (int k = 0; k < tiers.Length; k++)
            {
                int px = r.x + 5 + k * 29, py = r.y + 54;
                bool on = k <= cur;
                c.Rect(px, py, 27, 5, on ? C(150, 96, 40) : C(18, 22, 40));
                c.Rect(px + 1, py + 1, 25, 3, on ? C(238, 164, 74) : C(38, 46, 78));
            }

            if (max)
            {
                PixelFont.DrawShadowed(c, "Tối đa", BagBuyRect.x + BagBuyRect.width - PixelFont.Measure("Tối đa"), BagBuyRect.y + 1, C(120, 236, 140), Shadow);
                return;
            }
            PriceButton(c, BagBuyRect, t.Price);
        }

        // =====================================================================
        //  ICON
        // =====================================================================
        /// Icon nâng cấp nổi trên đầu người chơi khi đứng trước quầy chú Ba.
        public static Sprite SmithBadge(bool glow)
        {
            var c = new PixelCanvas(21, 22);
            int ox = 2, oy = 1;
            ButtonFrame(c, ox, oy, 17, 17);
            c.Rect(ox + 7, oy + 17, 3, 1, C(36, 50, 90)); c.Set(ox + 8, oy + 18, C(36, 50, 90));
            // cần câu nhỏ
            c.Line(ox + 3, oy + 14, ox + 10, oy + 4, C(222, 176, 112));
            c.Line(ox + 4, oy + 14, ox + 10, oy + 5, C(140, 92, 56));
            c.Rect(ox + 4, oy + 10, 2, 2, C(200, 208, 220));
            // mũi tên lên
            Color32 g = C(120, 240, 140), gd = C(60, 170, 90);
            c.Set(ox + 12, oy + 4, g);
            c.Rect(ox + 11, oy + 5, 3, 1, g);
            c.Rect(ox + 10, oy + 6, 5, 1, g);
            c.Rect(ox + 11, oy + 7, 3, 6, g);
            c.Rect(ox + 13, oy + 7, 1, 6, gd);
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c.ToSprite(10.5f, 21);
        }

        static readonly string[] UpMark =
        {
            "....#....",
            "...###...",
            "..#####..",
            ".#######.",
            "#########",
            "...###...",
            "...###...",
            "...###...",
            "...###...",
        };

        /// Mũi tên nâng cấp phát sáng nhảy trên mái nhà bè (unlit).
        public static Sprite UpgradeMark()
        {
            var c = new PixelCanvas(15, 15);
            Color32 g = C(120, 248, 150), hi = C(226, 255, 220), sh = C(60, 190, 110);
            for (int y = 0; y < UpMark.Length; y++)
                for (int x = 0; x < UpMark[y].Length; x++)
                    if (UpMark[y][x] == '#')
                        c.Set(3 + x, 3 + y, x <= 3 ? hi : x >= 6 ? sh : g);
            c.Outline(C(16, 80, 50));
            c.Outline(C(120, 255, 170, 110));
            return c.ToSprite(7.5f, 14);
        }
    }
}
