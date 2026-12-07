using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Toàn bộ pixel art của màn chơi được "vẽ" bằng code tại đây.
    /// Khi có hoạ sĩ, chỉ cần thay từng hàm bằng sprite import từ Aseprite.
    /// </summary>
    public static partial class BeachArt
    {
        static readonly Color32 Clear = C(0, 0, 0, 0);
        static readonly Color32 InkDark = C(26, 18, 34);

        // =====================================================================
        //  NỀN CÁT + CỎ
        // =====================================================================
        public static Sprite Ground()
        {
            int X0 = BeachLayout.GroundX0, Y0 = BeachLayout.GroundY0;
            int W = BeachLayout.GroundW, H = BeachLayout.GroundH;
            var c = new PixelCanvas(W, H);


            Color32 sandA = C(214, 184, 136), sandB = C(201, 168, 122), sandC = C(228, 200, 152);
            Color32 speck = C(176, 142, 100), speckL = C(244, 226, 192), ripple = C(194, 160, 116);
            Color32 g0 = C(44, 82, 56), g1 = C(60, 104, 62), g2 = C(84, 132, 72), g3 = C(112, 154, 82);
            Color32 ash = C(150, 124, 100), ashD = C(118, 98, 84);

            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int x = i + X0, y = j + Y0;
                    float b = Noise.Bayer(x, y);
                    float n = Noise.Value(x / 22f, y / 22f, 1) * 0.7f + Noise.Value(x / 7f, y / 7f, 2) * 0.3f;
                    float v = n + (b - 0.5f) * 0.22f;
                    Color32 col = v < 0.38f ? sandB : v < 0.66f ? sandA : sandC;

                    // gợn cát do gió
                    float rp = Mathf.Sin(x * 0.23f + y * 0.85f + Noise.Value(x / 16f, y / 16f, 3) * 5f);
                    if (rp > 0.93f && Noise.Hash(x, y, 4) > 0.25f) col = ripple;

                    float h = Noise.Hash(x, y, 5);
                    if (h > 0.986f) col = speck;
                    else if (h < 0.006f) col = speckL;

                    // vùng tro quanh lửa trại
                    float fdx = x - BeachLayout.FirePos.x, fdy = (y - BeachLayout.FirePos.y) * 1.7f;
                    float fd = Mathf.Sqrt(fdx * fdx + fdy * fdy) + (b - 0.5f) * 6f;
                    if (fd < 15f) col = fd < 11f ? ashD : ash;
                    else if (fd < 19f && Noise.Hash(x, y, 6) > 0.6f) col = ash;

                    // cỏ
                    float gt = BeachLayout.GrassTop(x) + (Noise.Value(x / 5f, y / 5f, 7) - 0.5f) * 10f;
                    if (y > gt)
                    {
                        float gn = Noise.Value(x / 9f, y / 9f, 8) + (b - 0.5f) * 0.35f;
                        col = gn < 0.3f ? g0 : gn < 0.55f ? g1 : gn < 0.8f ? g2 : g3;
                        // ngọn cỏ dọc
                        if (Noise.Hash(x, y / 2, 9) > 0.82f) col = g3;
                        if (Noise.Hash(x, y, 10) > 0.93f) col = g0;
                    }
                    else if (y > gt - 8 && Noise.Hash(x, y, 11) > 0.84f)
                    {
                        col = Noise.Hash(x, y, 12) > 0.5f ? g1 : g2;
                    }

                    c.Set(i, j, col);
                }

            // vỏ sò, sao biển, đá cuội
            var rng = new System.Random(7);
            for (int i = 0; i < 90; i++)
            {
                int x = rng.Next(X0 + 4, X0 + W - 4);
                int y = rng.Next(232, 410);
                if (y < BeachLayout.Shore(x) + 16) continue;
                if (Mathf.Abs(x - BeachLayout.FirePos.x) < 22 && Mathf.Abs(y - BeachLayout.FirePos.y) < 16) continue;
                int kind = rng.Next(0, 10);
                if (kind < 5) Shell(c, x - X0, y - Y0, rng.Next(0, 3));
                else if (kind < 9) Pebble(c, x - X0, y - Y0);
                else Starfish(c, x - X0, y - Y0);
            }
            Starfish(c, 30 - X0, 252 - Y0);
            Starfish(c, 214 - X0, 330 - Y0);

            return c.ToSprite(0, 0);
        }

        static void Shell(PixelCanvas c, int x, int y, int v)
        {
            Color32 a = v == 0 ? C(246, 222, 210) : v == 1 ? C(238, 176, 160) : C(250, 238, 220);
            Color32 s = Mul(a, 0.75f);
            c.Set(x, y, a); c.Set(x + 1, y, a); c.Set(x, y + 1, s); c.Set(x + 1, y + 1, s);
            c.Set(x + 2, y + 1, Mul(a, 0.9f));
        }

        static void Pebble(PixelCanvas c, int x, int y)
        {
            c.Set(x, y, C(160, 150, 150)); c.Set(x + 1, y, C(132, 122, 124));
            c.Set(x, y + 1, C(112, 100, 100)); c.Set(x + 1, y + 1, C(96, 86, 88));
        }

        static void Starfish(PixelCanvas c, int x, int y)
        {
            Color32 o = C(232, 112, 72), d = C(186, 74, 56), l = C(250, 170, 120);
            c.Set(x, y, l);
            c.Set(x, y - 1, o); c.Set(x, y - 2, o);
            c.Set(x - 1, y, o); c.Set(x - 2, y - 1, d);
            c.Set(x + 1, y, o); c.Set(x + 2, y - 1, d);
            c.Set(x - 1, y + 1, o); c.Set(x - 2, y + 2, d);
            c.Set(x + 1, y + 1, o); c.Set(x + 2, y + 2, d);
        }

        // =====================================================================
        //  BẾN GỖ
        // =====================================================================
        public const int DockSpriteX = BeachLayout.DockX0 - 3;   // góc trên-trái của sprite trên map
        public const int DockSpriteY = BeachLayout.DockY0 - 4;

        public static int[] DockPostRows()
        {
            return new[] { 0, 26, 52, 78, 104, 130, 156 };
        }

        public static Sprite Dock()
        {
            int deckW = BeachLayout.DockX1 - BeachLayout.DockX0;      // 24
            int W = deckW + 6, H = BeachLayout.DockY1 - BeachLayout.DockY0 + 4;
            var c = new PixelCanvas(W, H);
            int dx0 = 3, dx1 = 3 + deckW - 1, dy0 = 4;

            Color32[] tones = { C(150, 100, 64), C(138, 90, 58), C(162, 112, 72), C(144, 96, 60) };
            Color32 gap = C(40, 28, 26), beam = C(98, 64, 44), nail = C(72, 68, 74), nailHi = C(150, 150, 160);

            for (int y = dy0; y < H; y++)
            {
                int plank = (y - dy0) / 4, r = (y - dy0) % 4;
                Color32 tone = tones[(int)(Noise.Hash(plank, 3, 20) * tones.Length) % tones.Length];
                int shift = (int)(Noise.Hash(plank, 1, 21) * 3) - 1;
                for (int x = dx0; x <= dx1; x++)
                {
                    Color32 col;
                    if (r == 3) col = gap;
                    else
                    {
                        col = tone;
                        if (r == 0) col = Mul(tone, 1.1f);
                        if (r == 2) col = Mul(tone, 0.9f);
                        if (Noise.Hash(x + shift, plank, 22) > 0.82f && r == 1) col = Mul(tone, 0.8f);
                        if (Noise.Hash(x, plank, 23) > 0.95f) col = Mul(tone, 0.72f);
                    }
                    if (x == dx0 || x == dx1) col = beam;
                    c.Set(x, y, col);
                }
                if (r == 1)
                {
                    c.Set(dx0 + 2, y, nail); c.Set(dx1 - 2, y, nail);
                    c.Set(dx0 + 2, y - 1, nailHi);
                }
            }
            // ván gãy để tạo điểm nhấn
            for (int x = dx0 + 11; x <= dx0 + 16; x++) { c.Set(x, dy0 + 17 * 4, gap); c.Set(x, dy0 + 17 * 4 + 1, gap); }
            c.Set(dx0 + 11, dy0 + 17 * 4 + 2, gap);
            // dầm đầu bến
            c.Rect(dx0, dy0, deckW, 2, beam);
            c.Rect(dx0, dy0, deckW, 1, Mul(beam, 1.25f));

            // cọc
            foreach (int py in DockPostRows())
            {
                Post(c, 0, dy0 + py);
                Post(c, W - 4, dy0 + py);
            }
            c.Outline(C(22, 16, 20));
            return c.ToSprite(0, 0);
        }

        static void Post(PixelCanvas c, int x, int y)
        {
            Color32 top = C(156, 116, 84), face = C(96, 64, 44), ring = C(70, 46, 34), hi = C(186, 146, 108);
            c.Rect(x, y + 2, 4, 5, face);
            c.Rect(x, y + 4, 4, 1, ring);
            c.Set(x, y + 2, Mul(face, 1.2f));
            c.Rect(x, y, 4, 2, top);
            c.Set(x + 1, y, hi);
            c.Set(x + 1, y + 1, Mul(top, 0.85f)); c.Set(x + 2, y + 1, Mul(top, 0.85f));
        }

        public static Sprite Crate()
        {
            var c = new PixelCanvas(13, 13);
            Color32 top = C(176, 132, 84), front = C(132, 92, 58), line = C(92, 62, 42), hi = C(204, 162, 108);
            c.Rect(1, 1, 11, 4, top);
            c.Rect(1, 5, 11, 7, front);
            c.Rect(1, 1, 11, 1, hi);
            c.Rect(1, 3, 11, 1, Mul(top, 0.88f));
            c.Rect(1, 5, 11, 1, line);
            c.Rect(1, 8, 11, 1, line);
            c.Rect(1, 5, 1, 7, line); c.Rect(11, 5, 1, 7, line);
            c.Line(2, 6, 10, 10, Mul(front, 1.15f));
            c.Outline(InkDark);
            return c.ToSprite(6.5f, 12);
        }

        public static Sprite Bucket()
        {
            var c = new PixelCanvas(11, 11);
            Color32 metal = C(146, 156, 170), dark = C(92, 100, 116), hi = C(200, 210, 222), water = C(40, 70, 96);
            c.Rect(1, 3, 9, 6, metal);
            c.Rect(7, 3, 3, 6, dark);
            c.Rect(2, 3, 1, 6, hi);
            c.Rect(1, 6, 9, 1, dark);
            c.Ellipse(5.5f, 3f, 4.5f, 2f, hi);
            c.Ellipse(5.5f, 3f, 3.5f, 1.3f, water);
            // đuôi cá thò lên
            c.Set(4, 0, C(236, 150, 80)); c.Set(6, 0, C(236, 150, 80)); c.Set(5, 1, C(214, 120, 64)); c.Set(5, 2, C(200, 210, 220));
            c.Outline(InkDark);
            return c.ToSprite(5.5f, 10);
        }

        public static Sprite LanternPost(out Sprite glow)
        {
            var c = new PixelCanvas(11, 30);
            var g = new PixelCanvas(11, 30);
            Color32 pole = C(104, 70, 48), poleHi = C(150, 108, 74), iron = C(44, 38, 44), glass = C(236, 200, 130);
            c.Rect(4, 8, 2, 20, pole);
            c.Rect(4, 8, 1, 20, poleHi);
            c.Rect(3, 27, 4, 2, Mul(pole, 0.8f));
            // lồng đèn
            c.Rect(2, 0, 6, 1, iron);
            c.Rect(3, 1, 4, 1, iron);
            c.Rect(2, 2, 6, 5, iron);
            c.Rect(3, 3, 4, 3, glass);
            c.Rect(2, 7, 6, 1, iron);
            c.Outline(InkDark);
            // kính phát sáng (unlit)
            g.Rect(3, 3, 4, 3, C(255, 226, 150));
            g.Set(4, 4, C(255, 250, 220)); g.Set(5, 4, C(255, 250, 220));
            return Finish(c, g, 5, 29, out glow);
        }

        static Sprite Finish(PixelCanvas c, PixelCanvas g, float px, float py, out Sprite glow)
        {
            glow = Unfiltered(g, px, py);
            return c.ToSprite(px, py);
        }

        public static Sprite Bobber(out Sprite glow)
        {
            var c = new PixelCanvas(5, 7);
            var g = new PixelCanvas(5, 7);
            c.Rect(1, 2, 3, 2, C(220, 52, 52));
            c.Rect(1, 4, 3, 2, C(236, 236, 236));
            c.Set(2, 1, C(60, 60, 60));
            c.Outline(InkDark);
            g.Set(2, 0, C(255, 120, 110)); g.Set(2, 1, C(255, 200, 190));
            g.Set(1, 1, C(255, 90, 90, 140)); g.Set(3, 1, C(255, 90, 90, 140));
            return Finish(c, g, 2.5f, 4.5f, out glow);
        }

        // =====================================================================
        //  THUYỀN
        // =====================================================================
        public static Sprite Boat()
        {
            var c = new PixelCanvas(30, 36);
            float cx = 8.5f;
            Color32 outC = C(88, 56, 40), rim = C(168, 118, 74), inC = C(128, 86, 56), floor = C(108, 72, 48), bench = C(178, 130, 84);
            for (int r = 0; r < 32; r++)
            {
                float hw = r < 9 ? 6.6f * Mathf.Sqrt((r + 0.6f) / 9.6f) : r > 27 ? 6.6f - (r - 27) * 0.55f : 6.6f;
                int y = r + 2;
                int xa = Mathf.RoundToInt(cx - hw), xb = Mathf.RoundToInt(cx + hw);
                for (int x = xa; x <= xb; x++) c.Set(x, y, outC);
                float ih = hw - 1.6f;
                if (r > 1 && r < 31 && ih > 0)
                {
                    int ia = Mathf.RoundToInt(cx - ih), ib = Mathf.RoundToInt(cx + ih);
                    for (int x = ia; x <= ib; x++) c.Set(x, y, inC);
                    c.Set(ia - 1, y, rim);
                    if ((x8(ia) + r) % 2 == 0) c.Set(Mathf.RoundToInt(cx) - 2, y, floor);
                    c.Set(Mathf.RoundToInt(cx) + 2, y, floor);
                }
            }
            c.Rect(3, 13, 12, 2, bench); c.Rect(3, 13, 12, 1, Mul(bench, 1.15f));
            c.Rect(4, 24, 10, 2, bench); c.Rect(4, 24, 10, 1, Mul(bench, 1.15f));
            // mái chèo
            c.Line(5, 7, 11, 30, C(200, 166, 116));
            c.Rect(10, 28, 2, 4, C(186, 150, 104));
            c.Outline(C(20, 14, 18));
            // dây neo sang cọc bến
            Color32 rope = C(206, 186, 140);
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                int x = Mathf.RoundToInt(Mathf.Lerp(15, 29, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(8, 4, t) + Mathf.Sin(t * Mathf.PI) * 2f);
                c.Set(x, y, rope);
            }
            return c.ToSprite(8.5f, 18);
        }

        static int x8(int v) => v & 7;

        // =====================================================================
        //  LỀU
        // =====================================================================
        public static Sprite Tent(out Sprite glow)
        {
            var c = new PixelCanvas(52, 46);
            var g = new PixelCanvas(52, 46);
            Vector2 ridgeBack = new Vector2(26, 4), apex = new Vector2(26, 17);
            Vector2 fl = new Vector2(5, 42), fr = new Vector2(47, 42), bl = new Vector2(5, 29), br = new Vector2(47, 29);
            Color32 L = C(198, 112, 66), R = C(156, 80, 52), F = C(182, 96, 58), seam = C(124, 62, 42), inner = C(40, 24, 22), flap = C(214, 136, 84);

            // dây căng lều + cọc
            Color32 rope = C(190, 176, 150);
            c.Line(5, 29, 0, 35, rope); c.Line(47, 29, 51, 35, rope);
            c.Set(0, 36, C(90, 70, 50)); c.Set(51, 36, C(90, 70, 50));

            c.Poly(L, ridgeBack, apex, fl, bl);
            c.Poly(R, ridgeBack, br, fr, apex);
            c.Poly(F, apex, fr, fl);
            // nếp vải mái
            for (int i = 1; i < 4; i++)
            {
                float t = i / 4f;
                Vector2 a = Vector2.Lerp(ridgeBack, apex, t), b = Vector2.Lerp(bl, fl, t);
                DrawLineF(c, a, b, Mul(L, 0.9f));
                Vector2 d = Vector2.Lerp(br, fr, t);
                DrawLineF(c, a, d, Mul(R, 0.88f));
            }
            DrawLineF(c, ridgeBack, apex, C(232, 160, 104));
            DrawLineF(c, apex, fl, seam);
            DrawLineF(c, apex, fr, seam);
            // cửa lều mở
            Vector2 o0 = new Vector2(26, 23), o1 = new Vector2(34, 42), o2 = new Vector2(18, 42);
            c.Poly(inner, o0, o1, o2);
            c.Poly(flap, o0, o2, new Vector2(13, 42));
            DrawLineF(c, o0, new Vector2(13, 42), Mul(flap, 0.8f));
            // túi ngủ bên trong
            c.Rect(23, 37, 7, 4, C(70, 90, 140));
            c.Rect(23, 37, 7, 1, C(96, 120, 170));
            c.Outline(C(40, 22, 20));

            // ánh đèn trong lều (unlit, nhấp nháy)
            g.Poly(C(255, 168, 90, 120), o0, o1, o2);
            g.Poly(C(255, 196, 120, 170), new Vector2(26, 29), new Vector2(31, 42), new Vector2(21, 42));
            for (int y = 23; y < 42; y++)
                for (int x = 18; x < 35; x++)
                    if (g.Opaque(x, y) && Noise.Bayer(x, y) > 0.75f) g.Set(x, y, C(255, 140, 70, 90));
            g.Rect(23, 37, 7, 4, C(0, 0, 0, 0));
            return Finish(c, g, 26, 42, out glow);
        }

        static void DrawLineF(PixelCanvas c, Vector2 a, Vector2 b, Color32 col) =>
            c.Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), col);

        // =====================================================================
        //  LỬA TRẠI (phần đá + củi, ngọn lửa động nằm ở CampfireFx)
        // =====================================================================
        public static Sprite CampfireBase()
        {
            var c = new PixelCanvas(32, 20);
            float cx = 16, cy = 10;
            Color32 stone = C(118, 112, 120), stoneHi = C(166, 160, 172), stoneSh = C(76, 70, 82);
            Color32 log = C(98, 62, 40), logHi = C(132, 88, 58), cap = C(184, 142, 96), charC = C(36, 26, 26);

            c.Ellipse(cx, cy, 10.5f, 5.5f, C(54, 46, 46));
            c.Ellipse(cx, cy, 7f, 3.4f, C(76, 52, 44));

            System.Action<bool> stones = front =>
            {
                for (int i = 0; i < 11; i++)
                {
                    float a = i / 11f * Mathf.PI * 2f + 0.2f;
                    float sx = cx + Mathf.Cos(a) * 12.3f, sy = cy + Mathf.Sin(a) * 6.6f;
                    if ((Mathf.Sin(a) > 0) != front) continue;
                    c.Ellipse(sx, sy, 2.4f, 1.9f, stone);
                    c.Set(Mathf.FloorToInt(sx) - 1, Mathf.FloorToInt(sy) - 1, stoneHi);
                    c.Set(Mathf.FloorToInt(sx), Mathf.FloorToInt(sy) - 1, stoneHi);
                    c.Set(Mathf.FloorToInt(sx), Mathf.FloorToInt(sy) + 1, stoneSh);
                    c.Set(Mathf.FloorToInt(sx) + 1, Mathf.FloorToInt(sy) + 1, stoneSh);
                }
            };
            stones(false);
            // củi bắt chéo
            ThickLog(c, 8, 13, 24, 6, log, logHi, cap, charC);
            ThickLog(c, 8, 6, 24, 13, log, logHi, cap, charC);
            ThickLog(c, 16, 3, 16, 15, Mul(log, 0.9f), logHi, cap, charC);
            stones(true);
            c.Outline(C(24, 18, 22));
            return c.ToSprite(16, 13);
        }

        static void ThickLog(PixelCanvas c, int x0, int y0, int x1, int y1, Color32 log, Color32 hi, Color32 cap, Color32 charC)
        {
            c.Line(x0, y0, x1, y1, log);
            c.Line(x0, y0 + 1, x1, y1 + 1, Mul(log, 0.8f));
            c.Line(x0, y0 - 1, x1, y1 - 1, hi);
            int mx = (x0 + x1) / 2, my = (y0 + y1) / 2;
            c.Rect(mx - 2, my - 1, 4, 3, charC);
            c.Set(x0, y0, cap); c.Set(x1, y1, cap);
        }

        public static Sprite LogSeat(int len)
        {
            var c = new PixelCanvas(len + 2, 10);
            Color32 top = C(126, 84, 54), side = C(88, 56, 38), barkD = C(66, 42, 30), cap = C(196, 154, 104), ring = C(150, 108, 70);
            c.Rect(1, 2, len, 3, top);
            c.Rect(1, 5, len, 3, side);
            for (int x = 2; x < len; x += 3)
            {
                c.Set(x, 3 + (x % 2), barkD);
                c.Set(x + 1, 6, barkD);
            }
            c.Rect(1, 2, len, 1, Mul(top, 1.2f));
            c.Ellipse(len - 0.5f, 5f, 2.2f, 3f, cap);
            c.Set(len, 5, ring); c.Set(len - 1, 4, ring);
            c.Outline(InkDark);
            return c.ToSprite((len + 2) / 2f, 9);
        }

        // =====================================================================
        //  CÂY DỪA
        // =====================================================================
        public static Sprite PalmTrunk(int height, int lean, out Vector2Int crown)
        {
            int W = 24 + Mathf.Abs(lean), H = height + 6;
            int bx = 12 + (lean < 0 ? -lean : 0), by = H - 2;
            var c = new PixelCanvas(W, H);
            Color32 tr = C(124, 96, 68), trHi = C(164, 132, 96), trSh = C(84, 62, 46), ringC = C(70, 52, 40);
            for (int i = 0; i <= height; i++)
            {
                float t = i / (float)height;
                float cxf = bx + lean * t * t;
                float w = Mathf.Lerp(5.5f, 3.6f, t);
                int xa = Mathf.RoundToInt(cxf - w / 2f), xb = Mathf.RoundToInt(cxf + w / 2f) - 1;
                int y = by - i;
                for (int x = xa; x <= xb; x++)
                {
                    Color32 col = x == xa ? trHi : x == xb ? trSh : tr;
                    if (i % 4 == 0) col = ringC;
                    else if (i % 4 == 1 && x == xa + 1) col = trHi;
                    c.Set(x, y, col);
                }
            }
            // gốc loe
            c.Rect(bx - 4, by - 1, 8, 2, tr);
            c.Set(bx - 4, by - 1, trHi);
            c.Outline(C(30, 22, 20));
            crown = new Vector2Int(Mathf.RoundToInt(lean), -height);
            return c.ToSprite(bx, by + 0.5f);
        }

        public static Sprite[] PalmCanopy(int seed, int frames = 4)
        {
            var result = new Sprite[frames];
            var rng = new System.Random(seed);
            int n = 9;
            var ang = new float[n];
            var len = new float[n];
            for (int i = 0; i < n; i++)
            {
                ang[i] = i / (float)n * Mathf.PI * 2f + (float)rng.NextDouble() * 0.4f;
                len[i] = 19f + (float)rng.NextDouble() * 7f;
            }
            Color32 dk = C(30, 74, 50), md = C(52, 112, 62), lt = C(90, 152, 78), tipC = C(146, 170, 84);
            for (int f = 0; f < frames; f++)
            {
                float sway = Mathf.Sin(f / (float)frames * Mathf.PI * 2f);
                var c = new PixelCanvas(68, 50);
                float cx = 34, cy = 20;
                // lá phía sau (hướng lên) vẽ trước
                var order = new int[n];
                for (int i = 0; i < n; i++) order[i] = i;
                System.Array.Sort(order, (a, b) => Mathf.Sin(ang[a]).CompareTo(Mathf.Sin(ang[b])));
                bool coconutsDrawn = false;
                foreach (int i in order)
                {
                    float a = ang[i] + sway * 0.07f * (1f + 0.3f * Mathf.Cos(ang[i]));
                    if (!coconutsDrawn && Mathf.Sin(a) > 0.1f)
                    {
                        Coconuts(c, cx, cy);
                        coconutsDrawn = true;
                    }
                    Frond(c, cx, cy, a, len[i] + sway * 0.8f, dk, md, lt, tipC);
                }
                if (!coconutsDrawn) Coconuts(c, cx, cy);
                c.Outline(C(16, 38, 30));
                result[f] = c.ToSprite(cx, cy);
            }
            return result;
        }

        static void Coconuts(PixelCanvas c, float cx, float cy)
        {
            Color32 co = C(104, 70, 42), coHi = C(150, 108, 66);
            c.Ellipse(cx - 2, cy + 1, 2.2f, 2f, co);
            c.Ellipse(cx + 2, cy + 1.5f, 2.2f, 2f, co);
            c.Ellipse(cx, cy + 3, 2.2f, 2f, Mul(co, 0.85f));
            c.Set((int)cx - 3, (int)cy, coHi); c.Set((int)cx + 1, (int)cy + 1, coHi);
        }

        static void Frond(PixelCanvas c, float cx, float cy, float a, float L, Color32 dk, Color32 md, Color32 lt, Color32 tipC)
        {
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Vector2 prev = new Vector2(cx, cy);
            for (float s = 0; s <= L; s += 0.5f)
            {
                float t = s / L;
                float px = cx + ca * s;
                float py = cy + sa * s * 0.72f + t * t * 9f;    // rủ xuống theo trọng lực
                Vector2 p = new Vector2(px, py);
                Vector2 dir = (p - prev).normalized;
                if (s == 0) dir = new Vector2(ca, sa);
                prev = p;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                float w = 4.2f * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.05f + 0.06f)), 0.8f);
                bool leaflet = ((int)(s * 1.4f)) % 3 != 0;
                for (int side = -1; side <= 1; side += 2)
                {
                    if (!leaflet) continue;
                    Vector2 pp = perp * side;
                    bool upper = pp.y < 0;
                    for (float k = 0.5f; k <= w; k += 0.5f)
                    {
                        Vector2 q = p + pp * k + dir * (-k * 0.45f);
                        Color32 col = t > 0.85f ? tipC : upper ? (k > w * 0.6f ? md : lt) : (k > w * 0.6f ? dk : md);
                        c.Set(Mathf.RoundToInt(q.x), Mathf.RoundToInt(q.y), col);
                    }
                }
                c.Set(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), t > 0.8f ? md : dk);
            }
        }

        // =====================================================================
        //  CỎ, ĐÁ, GỖ TRÔI DẠT
        // =====================================================================
        public static Sprite[] GrassTuft(int seed)
        {
            var rng = new System.Random(seed);
            int blades = 5 + rng.Next(0, 3);
            var bx = new int[blades]; var bh = new int[blades]; var bl = new float[blades];
            for (int i = 0; i < blades; i++)
            {
                bx[i] = 2 + rng.Next(0, 7);
                bh[i] = 4 + rng.Next(0, 5);
                bl[i] = (float)rng.NextDouble() * 2f - 1f;
            }
            Color32[] cols = { C(52, 100, 60), C(78, 132, 70), C(110, 160, 84), C(140, 176, 96) };
            var frames = new Sprite[3];
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(13, 11);
                float sway = f - 1;
                for (int i = 0; i < blades; i++)
                {
                    int x0 = bx[i] + 1, y0 = 10;
                    int x1 = Mathf.RoundToInt(x0 + bl[i] * 2f + sway * bh[i] / 5f), y1 = y0 - bh[i];
                    Color32 col = cols[i % cols.Length];
                    c.Line(x0, y0, x1, y1, col);
                    c.Set(x1, y1, cols[3]);
                }
                c.Outline(C(22, 44, 30, 200));
                frames[f] = c.ToSprite(6.5f, 10.5f);
            }
            return frames;
        }

        public static Sprite RockCluster(int seed)
        {
            var c = new PixelCanvas(22, 14);
            var rng = new System.Random(seed);
            Color32 rock = C(108, 106, 120), sh = C(74, 72, 88), hi = C(150, 150, 164), moss = C(74, 104, 66);
            float[][] rs = { new[] { 8f, 8f, 5.5f, 4.2f }, new[] { 15f, 9.5f, 4f, 3.2f }, new[] { 12f, 11f, 3f, 2.2f } };
            foreach (var r in rs)
            {
                c.Ellipse(r[0], r[1], r[2], r[3], rock);
                c.Ellipse(r[0] + 1, r[1] + 1, r[2] - 1, r[3] - 1, sh);
                c.Ellipse(r[0] + 0.3f, r[1] + 0.3f, r[2] - 1.2f, r[3] - 1.2f, rock);
                c.Ellipse(r[0] - 1, r[1] - 1.2f, r[2] * 0.45f, r[3] * 0.35f, hi);
                if (rng.NextDouble() > 0.4) c.Set((int)r[0] + 1, (int)(r[1] - r[3] + 1), moss);
            }
            c.Outline(InkDark);
            return c.ToSprite(11, 13);
        }

        public static Sprite SeaRock(float r)
        {
            int s = Mathf.CeilToInt(r * 2 + 6);
            var c = new PixelCanvas(s, s);
            float cx = s / 2f, cy = s / 2f;
            c.Ellipse(cx, cy, r, r * 0.8f, C(62, 66, 84));
            c.Ellipse(cx + 0.6f, cy + 0.8f, r - 1, r * 0.8f - 1, C(46, 48, 66));
            c.Ellipse(cx - 0.4f, cy - 0.2f, r - 1.4f, r * 0.8f - 1.4f, C(70, 76, 96));
            c.Ellipse(cx - r * 0.35f, cy - r * 0.35f, r * 0.35f, r * 0.22f, C(128, 142, 168));
            c.Set((int)(cx - r * 0.3f), (int)(cy - r * 0.5f), C(190, 206, 230));
            c.Outline(C(16, 18, 28));
            return c.ToSprite(cx, cy);
        }

        public static Sprite Driftwood()
        {
            var c = new PixelCanvas(28, 10);
            Color32 w = C(168, 150, 126), d = C(122, 106, 90), hi = C(204, 190, 166);
            c.Line(1, 6, 25, 3, w);
            c.Line(1, 7, 25, 4, d);
            c.Line(2, 5, 24, 2, hi);
            c.Line(14, 4, 18, 0, w);
            c.Line(8, 6, 6, 8, d);
            c.Set(25, 3, C(140, 120, 100)); c.Set(26, 3, d);
            c.Outline(C(40, 30, 28, 220));
            return c.ToSprite(14, 5);
        }

        public static Sprite TackleBox()
        {
            var c = new PixelCanvas(12, 9);
            c.Rect(1, 1, 10, 3, C(60, 128, 112));
            c.Rect(1, 4, 10, 4, C(40, 92, 82));
            c.Rect(1, 1, 10, 1, C(96, 170, 150));
            c.Rect(5, 0, 2, 1, C(170, 176, 186));
            c.Rect(5, 4, 2, 1, C(220, 196, 90));
            c.Outline(InkDark);
            return c.ToSprite(6, 8);
        }

        // =====================================================================
        //  BÓNG, ÁNH SÁNG, VIGNETTE, ĐOM ĐÓM
        // =====================================================================
        public static Sprite BlobShadow(int w, int h, byte alpha)
        {
            var c = new PixelCanvas(w, h);
            c.Ellipse(w / 2f, h / 2f, w / 2f, h / 2f, C(10, 8, 20, alpha));
            return c.ToSprite(w / 2f, h / 2f);
        }

        /// Bóng dài do lửa hắt ra; dither để giữ chất pixel.
        public static Sprite LongShadow()
        {
            var c = new PixelCanvas(7, 22);
            for (int y = 0; y < 22; y++)
                for (int x = 0; x < 7; x++)
                {
                    float t = 1f - y / 21f;  // 1 ở chân (dưới), 0 ở đỉnh
                    float half = Mathf.Lerp(2.8f, 1.6f, 1 - t);
                    if (Mathf.Abs(x - 3) > half) continue;
                    float a = 1 - t;
                    if (a > Noise.Bayer(x, y) * 1.1f) c.Set(x, y, C(10, 6, 18, 150));
                }
            return c.ToSprite(3.5f, 21);
        }

        /// Cookie cho Light2D dạng Sprite: vùng sáng phân dải + dither Bayer → ánh sáng kiểu pixel art.
        public static Sprite LightCookie(int radius, int bands = 6, float power = 1.4f)
        {
            int s = radius * 2;
            var c = new PixelCanvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - radius, dy = y + 0.5f - radius;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    float v = Mathf.Pow(Mathf.Clamp01(1 - d), power);
                    float q = Mathf.Floor(v * bands + Noise.Bayer(x, y)) / bands;
                    byte b = (byte)(Mathf.Clamp01(q) * 255);
                    c.Set(x, y, new Color32(b, b, b, 255));
                }
            return c.ToSpriteOwn(radius, radius);
        }

        public static Sprite Vignette(int w, int h)
        {
            var c = new PixelCanvas(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w * 2 - 1, ny = (y + 0.5f) / h * 2 - 1;
                    float d = Mathf.Sqrt(nx * nx * 1.1f + ny * ny * 0.9f);
                    float a = Mathf.Clamp01((d - 0.72f) / 0.55f);
                    float q = Mathf.Floor(a * 4 + Noise.Bayer(x, y)) / 4f;
                    if (q > 0) c.Set(x, y, C(4, 4, 14, (int)(q * 150)));
                }
            return c.ToSprite(w / 2f, h / 2f);
        }

        public static Sprite Firefly()
        {
            var c = new PixelCanvas(3, 3);
            c.Set(1, 1, C(236, 255, 160));
            c.Set(0, 1, C(180, 255, 120, 90)); c.Set(2, 1, C(180, 255, 120, 90));
            c.Set(1, 0, C(180, 255, 120, 90)); c.Set(1, 2, C(180, 255, 120, 90));
            return c.ToSprite(1.5f, 1.5f);
        }

        public static Sprite Footprint()
        {
            var c = new PixelCanvas(2, 2);
            Color32 a = Islands.IsIce ? C(118, 138, 182, 210) : C(120, 92, 66, 200), b = Islands.IsIce ? C(146, 166, 206, 130) : C(150, 120, 88, 120);
            c.Set(0, 0, a); c.Set(1, 0, a);
            c.Set(0, 1, b);
            return c.ToSprite(1, 1);
        }

        // =====================================================================
        //  NHÂN VẬT – ngư dân áo mưa vàng, mũ len đỏ
        // =====================================================================
        public enum Facing { Down = 0, Up = 1, Right = 2, Left = 3 }

        static readonly Color32 SKIN = C(242, 196, 156), SKIN_SH = C(206, 146, 112), BLUSH = C(236, 148, 128);
        static readonly Color32 HAT = C(204, 72, 60), HAT_SH = C(150, 46, 48), HAT_HI = C(240, 120, 96);
        static readonly Color32 HAIR = C(76, 46, 42), HAIR_HI = C(112, 70, 58);
        static readonly Color32 COAT = C(244, 194, 76), COAT_SH = C(204, 142, 44), COAT_HI = C(255, 228, 136);
        static readonly Color32 PANTS = C(48, 60, 92), PANTS_SH = C(32, 40, 66), BOOT = C(62, 44, 44), EYE = C(36, 26, 30);

        /// frames[dir, i]: i = 0..3 đi bộ, 4..5 đứng thở.
        public static Sprite[,] Character()
        {
            var frames = new Sprite[4, 6];
            int[] legs = { 0, 1, 0, 2, 0, 0 };
            int[] bobs = { 0, 1, 0, 1, 0, 1 };
            for (int d = 0; d < 4; d++)
                for (int i = 0; i < 6; i++)
                {
                    var c = new PixelCanvas(16, 25);
                    var f = (Facing)d;
                    bool idleBreath = i == 5;
                    if (f == Facing.Down || f == Facing.Up) DrawFrontBack(c, legs[i], bobs[i], f == Facing.Up, idleBreath);
                    else DrawSide(c, legs[i], bobs[i], idleBreath);
                    if (f == Facing.Left) c.MirrorX();
                    c.Outline(InkDark);
                    frames[d, i] = c.ToSprite(8, 23);
                }
            return frames;
        }

        static void DrawFrontBack(PixelCanvas c, int legPhase, int bob, bool back, bool breath)
        {
            int y0 = 4 + bob;
            int legTop = y0 + 15;
            if (breath) legTop = 4 + 15;
            int bootL = 21, bootR = 21;
            if (legPhase == 1) { bootL = 22; bootR = 20; }
            else if (legPhase == 2) { bootL = 20; bootR = 22; }
            Leg(c, 5, legTop, bootL);
            Leg(c, 9, legTop, bootR);

            // áo mưa
            c.Rect(4, y0 + 9, 8, 6, COAT);
            c.Rect(10, y0 + 9, 2, 6, COAT_SH);
            c.Rect(4, y0 + 14, 8, 1, COAT_SH);
            if (!back)
            {
                c.Rect(5, y0 + 10, 1, 3, COAT_HI);
                c.Rect(6, y0 + 9, 4, 1, COAT_HI);
                c.Rect(7, y0 + 10, 1, 4, COAT_SH);
                c.Set(8, y0 + 11, COAT_HI);
            }
            else
            {
                c.Rect(5, y0 + 9, 6, 2, COAT_SH);   // mũ trùm gấp sau lưng
                c.Rect(5, y0 + 9, 6, 1, COAT_HI);
                c.Rect(7, y0 + 11, 2, 3, COAT_SH);
            }
            // tay
            int aL = legPhase == 1 ? -1 : legPhase == 2 ? 1 : 0;
            Arm(c, 2, y0 + 9 + aL, true);
            Arm(c, 12, y0 + 9 - aL, false);

            // đầu
            Hat(c, y0, 4, 8);
            if (!back)
            {
                c.Rect(4, y0 + 5, 8, 3, SKIN);
                c.Rect(5, y0 + 8, 6, 1, SKIN);
                c.Rect(5, y0 + 8, 6, 1, SKIN_SH);
                c.Set(4, y0 + 5, HAIR); c.Set(11, y0 + 5, HAIR);
                c.Rect(5, y0 + 5, 2, 1, HAIR); c.Set(9, y0 + 5, HAIR);
                c.Set(6, y0 + 6, EYE); c.Set(6, y0 + 7, EYE);
                c.Set(9, y0 + 6, EYE); c.Set(9, y0 + 7, EYE);
                c.Set(5, y0 + 7, BLUSH); c.Set(10, y0 + 7, BLUSH);
            }
            else
            {
                c.Rect(4, y0 + 5, 8, 3, HAIR);
                c.Rect(5, y0 + 8, 6, 1, HAIR);
                c.Set(6, y0 + 6, HAIR_HI); c.Set(9, y0 + 5, HAIR_HI);
                c.Rect(6, y0 + 8, 4, 1, SKIN_SH);
            }
        }

        static void Leg(PixelCanvas c, int x, int top, int boot)
        {
            for (int y = top; y < boot; y++) { c.Set(x, y, PANTS); c.Set(x + 1, y, PANTS_SH); }
            c.Set(x, boot, BOOT); c.Set(x + 1, boot, BOOT);
        }

        static void Arm(PixelCanvas c, int x, int y, bool left)
        {
            c.Rect(x, y, 2, 4, COAT);
            c.Set(left ? x : x + 1, y + 1, COAT_SH);
            c.Set(left ? x : x + 1, y + 2, COAT_SH);
            c.Set(left ? x + 1 : x, y, COAT_HI);
            c.Rect(x, y + 4, 2, 1, SKIN);
            c.Set(left ? x : x + 1, y + 4, SKIN_SH);
        }

        static void Hat(PixelCanvas c, int y0, int x, int w)
        {
            c.Rect(x + 3, y0 - 1, 2, 1, HAT_HI);              // quả bông
            c.Rect(x + 2, y0, w - 4, 1, HAT);
            c.Rect(x + 1, y0 + 1, w - 2, 1, HAT);
            c.Rect(x, y0 + 2, w, 2, HAT);
            for (int i = 0; i < w; i++) c.Set(x + i, y0 + 4, i % 2 == 0 ? HAT_SH : Mul(HAT, 0.85f));
            c.Set(x + 1, y0 + 2, HAT_HI); c.Set(x + 2, y0 + 1, HAT_HI);
            c.Rect(x + w - 2, y0 + 2, 2, 2, HAT_SH);
        }

        static void DrawSide(PixelCanvas c, int legPhase, int bob, bool breath)
        {
            int y0 = 4 + bob;
            int legTop = breath ? 19 : y0 + 15;
            // chân: chân xa vẽ trước
            if (legPhase == 0)
            {
                for (int y = legTop; y < 21; y++) { c.Set(7, y, PANTS); c.Set(8, y, PANTS_SH); }
                c.Rect(7, 21, 3, 1, BOOT);
            }
            else
            {
                bool nearFront = legPhase == 1;
                SideLeg(c, legTop, -1, nearFront ? PANTS_SH : PANTS);
                SideLeg(c, legTop, +1, nearFront ? PANTS : PANTS_SH);
                if (!nearFront) SideLeg(c, legTop, -1, PANTS);
            }
            // thân
            c.Rect(5, y0 + 9, 6, 6, COAT);
            c.Rect(5, y0 + 9, 1, 6, COAT_SH);
            c.Rect(5, y0 + 14, 6, 1, COAT_SH);
            c.Rect(10, y0 + 10, 1, 3, COAT_HI);
            c.Rect(5, y0 + 9, 3, 1, COAT_SH);    // mũ trùm sau gáy
            // tay gần
            int s = legPhase == 1 ? -1 : legPhase == 2 ? 1 : 0;
            c.Rect(7 + s, y0 + 9, 2, 4, COAT);
            c.Set(7 + s, y0 + 10, COAT_SH); c.Set(7 + s, y0 + 11, COAT_SH);
            c.Set(8 + s, y0 + 9, COAT_HI);
            c.Rect(7 + s, y0 + 13, 2, 1, SKIN);
            // đầu
            Hat(c, y0, 5, 7);
            c.Rect(5, y0 + 5, 3, 3, HAIR);
            c.Rect(8, y0 + 5, 3, 3, SKIN);
            c.Rect(6, y0 + 8, 4, 1, SKIN_SH);
            c.Set(11, y0 + 6, SKIN);
            c.Set(9, y0 + 6, EYE); c.Set(9, y0 + 7, EYE);
            c.Set(10, y0 + 7, BLUSH);
            c.Set(7, y0 + 6, SKIN_SH);
            c.Set(5, y0 + 6, HAIR_HI);
        }

        static void SideLeg(PixelCanvas c, int top, int dir, Color32 col)
        {
            int rows = 21 - top;
            for (int i = 0; i < rows; i++)
            {
                int x = 7 + Mathf.RoundToInt(dir * 2f * (i + 1) / rows) + (dir > 0 ? 1 : 0);
                c.Set(x, top + i, col);
                c.Set(x + (dir > 0 ? -1 : 1), top + i, col);
            }
            int bx = 7 + dir * 2 + (dir > 0 ? 1 : 0);
            c.Rect(Mathf.Min(bx, bx + dir) - (dir > 0 ? 1 : 0), 21, 3, 1, BOOT);
        }
    }
}
