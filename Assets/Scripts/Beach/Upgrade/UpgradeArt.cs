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
        public const int PanelH = 272;     // đủ 5 hàng cần (4 cần bán xu + 1 cần xem quảng cáo)

#if UNITY_EDITOR
        // ---------------- vùng bấm (toạ độ trong bảng) ----------------
        public static RectInt RowRect(int i) => new RectInt(6, 40 + i * 54, PanelW - 12, 50);
        public static RectInt StatBuyRect(int i)
        {
            var r = RowRect(i);
            return new RectInt(r.x + r.width - 50, r.y + r.height - 20, 46, 16);
        }
        public static readonly RectInt BagCard = new RectInt(6, 40, PanelW - 12, 90);
#endif

        /// Hàng cần câu thứ i (5 hàng: 4 cần bán xu + hàng cuối là cần mở bằng quảng cáo) + nút mua / dùng.
        public static RectInt RodRowRect(int i) => new RectInt(6, 38 + i * 46, PanelW - 12, 44);
        public static RectInt RodBuyRect(int i)
        {
            var r = RodRowRect(i);
            return new RectInt(r.x + r.width - 50, r.y + r.height - 19, 46, 16);
        }
        public static readonly RectInt BagBuyRect = new RectInt(6 + PanelW - 12 - 58, 40 + 90 - 20, 54, 16);

#if UNITY_EDITOR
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
#endif
    }
}
