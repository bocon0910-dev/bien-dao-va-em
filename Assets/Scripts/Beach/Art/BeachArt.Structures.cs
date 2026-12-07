using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Công trình trên mặt nước: bến nhỏ bên trái, sàn + nhà bè bên phải bến chính.
    public static partial class BeachArt
    {
        static readonly Color32[] PlankTones = { C(150, 100, 64), C(138, 90, 58), C(162, 112, 72), C(144, 96, 60) };
        static readonly Color32 DeckBeam = C(98, 64, 44), DeckGap = C(40, 28, 26), DeckInk = C(22, 16, 20);

        /// Mặt sàn ván ngang (cùng kiểu với bến chính) tại (x, y), rộng w cao h.
        static void Planks(PixelCanvas c, int x, int y, int w, int h, int seed)
        {
            Color32 nail = C(72, 68, 74);
            for (int j = 0; j < h; j++)
            {
                int plank = j / 4, r = j % 4;
                Color32 tone = PlankTones[(int)(Noise.Hash(plank, seed, 20) * PlankTones.Length) % PlankTones.Length];
                for (int i = 0; i < w; i++)
                {
                    Color32 col;
                    if (r == 3) col = DeckGap;
                    else
                    {
                        col = tone;
                        if (r == 0) col = Mul(tone, 1.1f);
                        if (r == 2) col = Mul(tone, 0.9f);
                        if (Noise.Hash(x + i, plank + seed * 7, 22) > 0.82f && r == 1) col = Mul(tone, 0.8f);
                        if (Noise.Hash(x + i, plank + seed * 7, 23) > 0.95f) col = Mul(tone, 0.72f);
                        // mối nối ván trên sàn rộng
                        if (w > 30 && (i + plank * 11 + seed * 5) % 23 == 0) col = Mul(tone, 0.68f);
                    }
                    if (i == 0 || i == w - 1) col = DeckBeam;
                    c.Set(x + i, y + j, col);
                }
                if (r == 1 && w > 8) { c.Set(x + 2, y + j, nail); c.Set(x + w - 3, y + j, nail); }
            }
        }

#if UNITY_EDITOR
        /// Mặt đứng phía trước của sàn (độ dày ván) – tạo cảm giác sàn nổi trên mặt nước.
        static void DeckFace(PixelCanvas c, int x, int y, int w)
        {
            c.Rect(x, y, w, 1, C(112, 74, 50));
            c.Rect(x, y + 1, w, 2, C(74, 48, 36));
            for (int i = 3; i < w; i += 7) c.Set(x + i, y + 1, C(58, 38, 30));
        }

        /// Chân cọc cắm xuống nước, phía dưới mặt sàn.
        static void Stilt(PixelCanvas c, int x, int y, int len)
        {
            Color32 wood = C(84, 56, 40), sh = C(58, 38, 30), wet = C(46, 34, 34), hi = C(112, 78, 54);
            for (int j = 0; j < len; j++)
            {
                bool w = j >= len - 3;
                c.Set(x, y + j, w ? wet : hi);
                c.Set(x + 1, y + j, w ? wet : wood);
                c.Set(x + 2, y + j, w ? wet : wood);
                c.Set(x + 3, y + j, w ? Mul(wet, 0.8f) : sh);
            }
        }

        // =====================================================================
        //  BẾN NHỎ BÊN TRÁI (sàn trống)
        // =====================================================================
        public static readonly Vector2Int LeftPierOrigin = new Vector2Int(BeachLayout.PierPlatX0 - 4, BeachLayout.PierPlatY0 - 4);

        public static Sprite LeftPier()
        {
            Vector2Int o = LeftPierOrigin;
            int W = BeachLayout.PierPlatX1 - BeachLayout.PierPlatX0 + 8, H = BeachLayout.PierY1 - o.y + 4;
            var c = new PixelCanvas(W, H);
            int sx = BeachLayout.PierX0 - o.x, sy = BeachLayout.PierY0 - o.y;
            int sw = BeachLayout.PierX1 - BeachLayout.PierX0, sh = BeachLayout.PierY1 - BeachLayout.PierY0;
            int px = 4, py = 4, pw = BeachLayout.PierPlatX1 - BeachLayout.PierPlatX0, ph = BeachLayout.PierPlatY1 - BeachLayout.PierPlatY0;

            // cọc dưới mép trước của sàn (vẽ trước để mặt sàn đè lên)
            Stilt(c, px, py + ph + 3, 8);
            Stilt(c, px + pw - 4, py + ph + 3, 8);

            Planks(c, sx, sy, sw, sh, 3);
            Planks(c, px, py, pw, ph, 5);
            c.Rect(px, py, pw, 2, DeckBeam);
            c.Rect(px, py, pw, 1, Mul(DeckBeam, 1.25f));
            // mép trước của sàn, trừ chỗ nối với thân bến
            DeckFace(c, px, py + ph, sx - px);
            DeckFace(c, sx + sw, py + ph, px + pw - sx - sw);
            c.Rect(sx + 1, py + ph - 1, sw - 2, 1, Mul(PlankTones[0], 0.8f));

            // cọc quanh sàn
            foreach (int yy in new[] { py, py + 15, py + ph - 5 })
            {
                Post(c, px - 3, yy);
                Post(c, px + pw - 1, yy);
            }
            // cọc dọc thân bến
            for (int yy = sy + 22; yy < sy + sh - 8; yy += 26)
            {
                Post(c, sx - 3, yy);
                Post(c, sx + sw - 1, yy);
            }
            // cuộn dây thừng + cọc buộc thuyền cho đỡ trống
            Color32 rope = C(206, 186, 140), ropeSh = C(160, 138, 98);
            c.Ellipse(px + 9.5f, py + 9.5f, 4f, 2.6f, rope);
            c.Ellipse(px + 9.5f, py + 9.5f, 2.2f, 1.2f, ropeSh);
            c.Set(px + 13, py + 11, rope); c.Set(px + 14, py + 12, ropeSh);
            c.Rect(px + pw - 9, py + 6, 3, 4, C(70, 72, 84));
            c.Rect(px + pw - 10, py + 5, 5, 1, C(120, 124, 140));

            c.Outline(DeckInk);
            return c.ToSprite(0, 0);
        }

        // =====================================================================
        //  NHÀ BÈ
        // =====================================================================
        public static readonly Vector2Int RaftDeckOrigin = new Vector2Int(BeachLayout.WalkX0 - 2, BeachLayout.RaftY0 - 4);

        /// Lối ván từ bến chính + sàn nhà bè + hàng cọc cắm xuống nước.
        public static Sprite RaftDeck()
        {
            Vector2Int o = RaftDeckOrigin;
            int W = BeachLayout.RaftX1 - o.x + 4, H = BeachLayout.RaftY1 - o.y + 14;
            var c = new PixelCanvas(W, H);
            int px = BeachLayout.RaftX0 - o.x, py = BeachLayout.RaftY0 - o.y;
            int pw = BeachLayout.RaftX1 - BeachLayout.RaftX0, ph = BeachLayout.RaftY1 - BeachLayout.RaftY0;
            int wx = 1, wy = BeachLayout.WalkY0 - o.y, ww = px - wx + 1, wh = BeachLayout.WalkY1 - BeachLayout.WalkY0;

            // cọc cắm xuống nước
            foreach (int xx in new[] { px, px + 17, px + 34, px + pw - 4 }) Stilt(c, xx, py + ph + 3, 9);
            Stilt(c, wx + 4, wy + wh + 2, 6);

            Planks(c, wx, wy, ww, wh, 9);
            c.Rect(wx, wy, ww, 1, DeckBeam); c.Rect(wx, wy + wh - 1, ww, 1, DeckBeam);
            DeckFace(c, wx, wy + wh, ww - 1);

            Planks(c, px, py, pw, ph, 11);
            c.Rect(px, py, pw, 2, DeckBeam);
            DeckFace(c, px, py + ph, pw);

            // cọc góc hiên + dây thừng lan can phía phải
            Post(c, px - 3, py + ph - 6);
            Post(c, px + pw - 1, py + ph - 6);
            Post(c, px + pw - 1, py + ph - 26);
            Color32 rope = C(206, 186, 140);
            for (int j = 0; j < 14; j++)
                c.Set(px + pw + 1, py + ph - 24 + j, j % 3 == 2 ? Mul(rope, 0.75f) : rope);
            // thùng + phao lưới ở góc hiên
            c.Rect(px + pw - 12, py + ph - 9, 7, 6, C(70, 110, 150));
            c.Rect(px + pw - 12, py + ph - 9, 7, 2, C(110, 150, 190));
            c.Rect(px + pw - 12, py + ph - 4, 7, 1, C(48, 78, 110));

            c.Outline(DeckInk);
            return c.ToSprite(0, 0);
        }

        /// Căn nhà gỗ mái tôn trên sàn bè. Pivot ở giữa chân tường trước (map: x = 225, y = HutWallY).
        public static readonly Vector2 HutPos = new Vector2(225, BeachLayout.HutWallY);
        public const int HutW = 62, HutH = 70, HutPivotX = 31, HutPivotY = 68;
        /// Ô cửa quầy trong sprite nhà (toạ độ canvas).
        public static readonly RectInt HutWindow = new RectInt(17, 47, 28, 12);

        public static Sprite RaftHut(out Sprite glow)
        {
            var c = new PixelCanvas(HutW, HutH);
            var g = new PixelCanvas(HutW, HutH);
            Color32 tin = C(96, 120, 128), tinHi = C(134, 158, 162), tinGroove = C(62, 82, 94), rust = C(150, 92, 58), rustD = C(112, 66, 46);
            Color32 wall = C(134, 92, 60), wallHi = C(160, 114, 76), wallSh = C(100, 66, 46), post = C(84, 54, 38);

            // ---- tường ----
            for (int y = 42; y <= 67; y++)
                for (int x = 6; x <= 55; x++)
                {
                    int board = x / 5;
                    Color32 col = Noise.Hash(board, 3, 70) > 0.5f ? wall : Mul(wall, 0.93f);
                    if (x % 5 == 0) col = wallSh;
                    else if (x % 5 == 1) col = wallHi;
                    if (Noise.Hash(x, y, 71) > 0.94f) col = Mul(col, 0.85f);
                    if (y <= 45) col = Mul(col, y <= 43 ? 0.6f : 0.78f);     // bóng mái hiên
                    c.Set(x, y, col);
                }
            c.Rect(6, 42, 2, 26, post); c.Rect(54, 42, 2, 26, post);
            c.Rect(6, 67, 50, 1, wallSh);

            // ---- ô cửa quầy ----
            var w = HutWindow;
            c.Rect(w.x - 1, w.y - 1, w.width + 2, w.height + 2, wallHi);
            c.Rect(w.x - 1, w.y - 1, w.width + 2, 1, post);
            c.Rect(w.x, w.y, w.width, w.height, C(34, 24, 26));
            // mặt quầy nhô ra
            c.Rect(w.x - 3, w.y + w.height, w.width + 6, 1, C(204, 158, 106));
            c.Rect(w.x - 3, w.y + w.height + 1, w.width + 6, 2, C(122, 82, 52));
            c.Rect(w.x - 3, w.y + w.height + 3, w.width + 6, 1, Mul(wallSh, 0.8f));

            // ---- phao cứu sinh bên trái ----
            Color32 red = C(214, 62, 54), white = C(236, 236, 228);
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                {
                    float d = Mathf.Sqrt((x - 3) * (x - 3) + (y - 3) * (y - 3));
                    if (d < 1.2f || d > 3.4f) continue;
                    bool q = (x < 3) == (y < 3);
                    c.Set(8 + x, 51 + y, Mathf.Abs(x - 3) <= 1 && Mathf.Abs(y - 3) <= 1 ? white : q ? red : white);
                }
            // ---- mấy cây cần dựng bên phải ----
            c.Line(48, 66, 50, 46, C(196, 214, 230));
            c.Line(51, 66, 52, 48, C(236, 188, 70));
            c.Line(53, 66, 53, 50, C(120, 84, 56));
            c.Set(50, 46, C(236, 80, 70)); c.Set(52, 48, C(255, 244, 170));

            // ---- mái tôn: mái sau (hẹp, tối) + mái trước ----
            for (int y = 10; y <= 14; y++)
            {
                float t = (y - 10) / 5f;
                int xa = Mathf.RoundToInt(Mathf.Lerp(9, 6, t)), xb = Mathf.RoundToInt(Mathf.Lerp(52, 55, t));
                for (int x = xa; x <= xb; x++) c.Set(x, y, x % 4 == 3 ? Mul(tinGroove, 0.8f) : Mul(tin, 0.72f));
            }
            for (int y = 15; y <= 44; y++)
            {
                float t = (y - 15) / 29f;
                int xa = Mathf.RoundToInt(Mathf.Lerp(6, 2, t)), xb = Mathf.RoundToInt(Mathf.Lerp(55, 59, t));
                for (int x = xa; x <= xb; x++)
                {
                    int s = x % 4;
                    Color32 col = s == 0 ? tinHi : s == 3 ? tinGroove : tin;
                    float r = Noise.Value(x / 7f, y / 9f, 72) + (Noise.Bayer(x, y) - 0.5f) * 0.25f;
                    if (r > 0.7f) col = s == 3 ? rustD : rust;
                    else if (r > 0.62f && s != 0) col = Lerp(col, rust, 0.5f);
                    if (y == 15) col = tinHi;                      // nóc
                    if (y == 44) col = Mul(col, 0.7f);             // mép mái
                    if (y == 29 || y == 30) col = Mul(col, y == 29 ? 0.82f : 1.08f);   // chỗ nối 2 tấm tôn
                    c.Set(x, y, col);
                }
            }
            // đèn bão treo dưới mái, góc phải
            c.Rect(57, 45, 1, 2, C(44, 38, 44));
            c.Rect(56, 47, 3, 4, C(44, 38, 44));
            c.Set(57, 48, C(236, 200, 130)); c.Set(57, 49, C(236, 200, 130));
            c.Outline(C(22, 16, 22));

            // ---- phần phát sáng: bên trong quầy + đèn ----
            for (int y = w.y; y < w.y + w.height; y++)
                for (int x = w.x; x < w.x + w.width; x++)
                {
                    float dx = (x - (w.x + w.width / 2f)) / (w.width / 2f), dy = (y - (w.y + 2)) / (float)w.height;
                    float v = 1f - Mathf.Sqrt(dx * dx * 0.6f + dy * dy) + (Noise.Bayer(x, y) - 0.5f) * 0.3f;
                    g.Set(x, y, v > 0.62f ? C(214, 138, 64) : v > 0.3f ? C(160, 94, 48) : C(104, 60, 38));
                }
            // kệ đồ phía sau: máy câu, hộp mồi
            g.Rect(w.x, w.y + 4, w.width, 1, C(74, 44, 30));
            Color32[] items = { C(180, 188, 204), C(226, 84, 70), C(96, 170, 150), C(240, 200, 90), C(150, 120, 200) };
            for (int i = 0; i < 9; i++)
            {
                int ix = w.x + 1 + i * 3;
                if (ix > w.x + 8 && ix < w.x + w.width - 9) continue;      // chừa chỗ cho chú thợ
                g.Rect(ix, w.y + 2, 2, 2, items[i % items.Length]);
            }
            g.Set(57, 48, C(255, 232, 160)); g.Set(57, 49, C(255, 250, 220));
            g.Set(56, 48, C(255, 200, 120, 140)); g.Set(58, 48, C(255, 200, 120, 140));

            glow = Unfiltered(g, HutPivotX, HutPivotY);
            return c.ToSprite(HutPivotX, HutPivotY);
        }

        /// Chú thợ cần câu (nửa người, đứng trong ô cửa quầy): [0] thường, [1] thở, [2] chớp mắt.
        public static Sprite[] Smith()
        {
            return new[] { SmithFrame(0, false), SmithFrame(1, false), SmithFrame(0, true) };
        }

        static Sprite SmithFrame(int bob, bool blink)
        {
            var c = new PixelCanvas(16, 13);
            int y0 = 1 + bob;
            Color32 skin = C(200, 142, 100), skinSh = C(160, 106, 78), hair = C(36, 28, 32), band = C(214, 60, 54), bandSh = C(160, 38, 44);
            Color32 top = C(236, 236, 228), topSh = C(196, 198, 200), eye = C(26, 20, 24);
            // vai + áo ba lỗ (cố định)
            c.Rect(2, 10, 12, 3, skin);
            c.Rect(12, 10, 2, 3, skinSh);
            c.Rect(5, 10, 6, 3, top); c.Rect(9, 10, 2, 3, topSh);
            c.Rect(7, 10, 2, 1, skin);
            // cổ
            c.Rect(6, y0 + 8, 4, 10 - (y0 + 8), skinSh);
            // đầu
            c.Rect(4, y0 + 3, 8, 5, skin);
            c.Rect(5, y0 + 8, 6, 1, skin);
            c.Rect(11, y0 + 4, 1, 4, skinSh);
            c.Rect(5, y0, 6, 2, hair); c.Rect(4, y0 + 1, 8, 1, hair);
            c.Rect(4, y0 + 2, 8, 1, band); c.Rect(10, y0 + 2, 2, 1, bandSh);
            c.Set(12, y0 + 2, band); c.Set(13, y0 + 3, bandSh); c.Set(12, y0 + 4, bandSh);   // nút khăn
            c.Rect(5, y0 + 3, 2, 1, hair); c.Rect(9, y0 + 3, 2, 1, hair);                    // lông mày rậm
            if (blink) { c.Set(6, y0 + 5, skinSh); c.Set(9, y0 + 5, skinSh); }
            else { c.Set(6, y0 + 4, eye); c.Set(6, y0 + 5, eye); c.Set(9, y0 + 4, eye); c.Set(9, y0 + 5, eye); }
            c.Rect(5, y0 + 7, 6, 1, hair);                                                    // ria mép
            c.Set(5, y0 + 8, hair); c.Set(10, y0 + 8, hair);
            c.Outline(C(22, 16, 22));
            return c.ToSprite(8, 13);   // đáy sprite nằm sát mặt quầy
        }
#endif
    }
}
