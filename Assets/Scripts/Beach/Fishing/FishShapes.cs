using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// <summary>
    /// Vẽ cá theo KÍCH THƯỚC THẬT: mỗi hàm nhận L = chiều dài thân (pixel) và vẽ lại toàn bộ con cá ở cỡ đó,
    /// nên cá to vẫn giữ nét pixel chuẩn (không phóng to ảnh nhỏ lên).
    /// </summary>
    public static partial class FishArt
    {
        public delegate PixelCanvas Shape(int L, out PixelCanvas glow);

        enum Tail { Forked, Round, Crescent, Shark }

        class Style
        {
            public int L, H;
            public Color32 back, side, belly, fin;
            public Color32? stripe;
            public Tail tail = Tail.Forked;
            public int tailLen = 5, tailH = 4, finH = 2, padRight;
            public float finA = 0.35f, finB = 0.65f;
            public float blunt = 0.12f;
            public float pow = 0.7f;
        }

        static Style Proportions(int L, float h, float tail, float tailH, float fin)
        {
            return new Style
            {
                L = Mathf.Max(8, L),
                H = Mathf.Max(4, Mathf.RoundToInt(L * h)),
                tailLen = Mathf.Max(3, Mathf.RoundToInt(L * tail)),
                tailH = Mathf.Max(2, Mathf.RoundToInt(L * tailH)),
                finH = Mathf.Max(1, Mathf.RoundToInt(L * fin)),
            };
        }

        /// Vẽ thân cá hướng sang phải.
        static PixelCanvas Body(Style s, out int x0, out int cy, out float[] up, out float[] dn)
        {
            int W = s.L + s.tailLen + 5 + s.padRight;
            int Hc = Mathf.Max(s.H + s.finH * 2, s.tailH * 2 + 2) + 6;
            var c = new PixelCanvas(W, Hc);
            x0 = s.tailLen + 2;
            cy = Hc / 2;
            up = new float[s.L];
            dn = new float[s.L];
            for (int i = 0; i < s.L; i++)
            {
                float t = i / (float)(s.L - 1);
                float sh = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Min(0.985f, s.blunt + (1 - s.blunt) * t)), s.pow);
                up[i] = s.H * 0.5f * sh;
                dn[i] = s.H * 0.46f * sh;
            }
            float stalk = Mathf.Max(1f, up[0]);
            float T = s.tailLen, TH = s.tailH;
            var p0 = new Vector2(x0 + 1, cy - stalk);
            var p1 = new Vector2(x0 + 1, cy + stalk + 1);
            int notch = Mathf.Max(2, Mathf.RoundToInt(T * 0.25f));
            switch (s.tail)
            {
                case Tail.Forked:
                    c.Poly(s.fin, p0, new Vector2(x0 - T, cy - TH), new Vector2(x0 - T * 0.45f, cy + 0.5f));
                    c.Poly(s.fin, p1, new Vector2(x0 - T, cy + TH + 1), new Vector2(x0 - T * 0.45f, cy + 0.5f));
                    c.Rect(x0 - 1, cy - 1, 3, 3, s.fin);
                    break;
                case Tail.Crescent:
                    c.Poly(s.fin, p0, new Vector2(x0 - T, cy - TH), new Vector2(x0 - T + notch, cy - TH + 1), new Vector2(x0 - 1, cy + 0.5f));
                    c.Poly(s.fin, p1, new Vector2(x0 - T, cy + TH + 1), new Vector2(x0 - T + notch, cy + TH), new Vector2(x0 - 1, cy + 0.5f));
                    c.Rect(x0 - 1, cy - 1, 3, 3, s.fin);
                    break;
                case Tail.Shark:
                    c.Poly(s.fin, p0, new Vector2(x0 - T, cy - TH), new Vector2(x0 - T + notch, cy - TH + 1), new Vector2(x0 - 1, cy + 1));
                    c.Poly(s.fin, p1, new Vector2(x0 - T * 0.45f, cy + TH * 0.55f + 1), new Vector2(x0 - 1, cy + 0.5f));
                    c.Rect(x0 - 1, cy - 1, 3, 3, s.fin);
                    break;
                default:
                    c.Poly(s.fin, p0, new Vector2(x0 - T, cy - TH), new Vector2(x0 - T - 1, cy + 0.5f), new Vector2(x0 - T, cy + TH + 1), p1);
                    break;
            }
            // tia vây đuôi
            int rays = Mathf.Max(1, s.tailH / 4);
            for (int r = 1; r <= rays; r++)
                for (int k = -1; k <= 1; k += 2)
                    c.Line(x0, cy, Mathf.RoundToInt(x0 - T * 0.7f), Mathf.RoundToInt(cy + k * TH * 0.6f * r / rays), Mul(s.fin, 0.78f));

            // vây lưng + vây bụng
            int a = x0 + Mathf.RoundToInt(s.L * s.finA), b = x0 + Mathf.RoundToInt(s.L * s.finB);
            float topA = cy - up[a - x0], topB = cy - up[Mathf.Min(s.L - 1, b - x0)];
            c.Poly(s.fin, new Vector2(a, topA + 1), new Vector2(b, topB + 1), new Vector2(a + (b - a) * 0.3f, topA - s.finH - 1));
            int va = x0 + Mathf.RoundToInt(s.L * 0.4f);
            int vw = Mathf.Max(4, s.L / 6);
            c.Poly(Mul(s.fin, 0.85f), new Vector2(va, cy + dn[va - x0]), new Vector2(va + vw, cy + dn[Mathf.Min(s.L - 1, va + vw - x0)]), new Vector2(va, cy + dn[va - x0] + s.finH + 1));

            // thân
            int scale = Mathf.Max(4, s.L / 7);
            for (int i = 0; i < s.L; i++)
            {
                int x = x0 + i;
                int yt = Mathf.RoundToInt(cy - up[i]), yb = Mathf.RoundToInt(cy + dn[i]);
                for (int y = yt; y <= yb; y++)
                {
                    float v = (y - yt) / (float)Mathf.Max(1, yb - yt) + (Noise.Bayer(x, y) - 0.5f) * 0.14f;
                    Color32 col = v < 0.36f ? s.back : v < 0.7f ? s.side : s.belly;
                    if (s.stripe.HasValue && Mathf.Abs(v - 0.47f) < 0.075f && i > 1 && i < s.L - 4) col = s.stripe.Value;
                    if (v > 0.18f && v < 0.62f && (x + y * 2) % scale == 0 && i > 2 && i < s.L - 5)
                        col = Lerp(col, C(255, 255, 255), 0.22f);
                    c.Set(x, y, col);
                }
            }
            // mang
            int gx = x0 + Mathf.RoundToInt(s.L * 0.72f);
            for (int y = Mathf.RoundToInt(cy - up[gx - x0] * 0.55f); y <= cy + dn[gx - x0] * 0.6f; y++)
                c.Set(gx + Mathf.RoundToInt(Mathf.Abs(y - cy) * 0.3f), y, Mul(s.side, 0.72f));
            return c;
        }

        static void Eye(PixelCanvas c, int ex, int ey, int size)
        {
            Color32 w = C(246, 246, 240), k = C(16, 14, 24);
            if (size <= 1) { c.Set(ex - 1, ey - 1, w); c.Set(ex, ey, k); return; }
            int r = size;
            c.Rect(ex - r + 1, ey - r + 1, r, r, w);
            c.Rect(ex - r / 2 + 1, ey - r / 2 + 1 - (r > 2 ? 1 : 0), Mathf.Max(1, r / 2 + (r > 2 ? 1 : 0)), Mathf.Max(1, r / 2 + (r > 2 ? 1 : 0)), k);
            if (r > 2) c.Set(ex - r + 2, ey - r + 2, C(255, 255, 255));
        }

        static int EyeSize(int L) => L < 18 ? 1 : L < 34 ? 2 : L < 54 ? 3 : 4;

        static void Finish(PixelCanvas c) => c.Outline(FishInk);

        // =====================================================================
        public static PixelCanvas Scad(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.41f, 0.3f, 0.24f, 0.12f);
            s.back = C(54, 92, 150); s.side = C(158, 178, 202); s.belly = C(232, 238, 242);
            s.fin = C(204, 186, 118); s.stripe = C(238, 206, 86);
            var c = Body(s, out int x0, out int cy, out _, out _);
            Eye(c, x0 + s.L - Mathf.Max(3, s.L / 6), cy - 1, EyeSize(s.L));
            c.Set(x0 + s.L - 1, cy + 1, Mul(s.side, 0.5f));
            Finish(c);
            return c;
        }

        public static PixelCanvas Snapper(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.58f, 0.32f, 0.26f, 0.16f);
            s.back = C(190, 46, 56); s.side = C(236, 102, 96); s.belly = C(252, 198, 186); s.fin = C(222, 78, 76);
            s.finA = 0.25f; s.finB = 0.7f; s.blunt = 0.16f;
            var c = Body(s, out int x0, out int cy, out _, out _);
            Eye(c, x0 + s.L - Mathf.Max(4, s.L / 5), cy - Mathf.Max(2, s.H / 5), EyeSize(s.L));
            c.Line(x0 + s.L - Mathf.Max(2, s.L / 10), cy + 1, x0 + s.L - 1, cy + 1, C(130, 30, 40));
            Finish(c);
            return c;
        }

        public static PixelCanvas Grouper(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.57f, 0.24f, 0.24f, 0.1f);
            s.back = C(98, 70, 50); s.side = C(146, 106, 70); s.belly = C(206, 172, 128); s.fin = C(120, 84, 58);
            s.tail = Tail.Round; s.finA = 0.2f; s.finB = 0.75f; s.blunt = 0.07f; s.pow = 0.85f;
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            int spot = Mathf.Max(1, s.L / 22);
            for (int i = 2; i < s.L - 2; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + dn[i]; y++)
                {
                    float h = Noise.Hash(i / spot, y / spot, 91);
                    if (h > 0.86f) c.Set(x0 + i, y, C(64, 42, 32));
                    else if (h < 0.035f) c.Set(x0 + i, y, C(120, 186, 214));
                }
            Eye(c, x0 + s.L - Mathf.Max(4, s.L / 5), cy - Mathf.Max(2, s.H / 5), EyeSize(s.L));
            c.Line(x0 + s.L - Mathf.Max(5, s.L / 4), cy + 2, x0 + s.L - 1, cy + 1, C(60, 36, 28));
            Finish(c);
            return c;
        }

        public static PixelCanvas Tuna(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.41f, 0.3f, 0.26f, 0.11f);
            s.back = C(28, 44, 94); s.side = C(122, 142, 176); s.belly = C(224, 230, 238); s.fin = C(64, 82, 134);
            s.tail = Tail.Crescent; s.finA = 0.32f; s.finB = 0.5f; s.blunt = 0.1f;
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            Color32 yel = C(246, 206, 60);
            for (int i = 2; i < s.L / 3; i += 2)
            {
                c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]) - 1, yel);
                c.Set(x0 + i, Mathf.RoundToInt(cy + dn[i]) + 1, yel);
            }
            int f = Mathf.RoundToInt(s.L * 0.48f), f2 = Mathf.RoundToInt(s.L * 0.56f);
            int fl = Mathf.Max(3, s.L / 7);
            c.Line(x0 + f, Mathf.RoundToInt(cy - up[f]) - 1, x0 + f2, Mathf.RoundToInt(cy - up[f2]) - fl, yel);
            c.Line(x0 + f, Mathf.RoundToInt(cy + dn[f]) + 1, x0 + f2, Mathf.RoundToInt(cy + dn[f2]) + fl, yel);
            for (int i = s.L / 4; i < s.L - s.L / 4; i++) c.Set(x0 + i, cy - 1, Lerp(s.side, C(190, 220, 255), 0.5f));
            Eye(c, x0 + s.L - Mathf.Max(4, s.L / 7), cy - 1, EyeSize(s.L));
            Finish(c);
            return c;
        }

        public static PixelCanvas Squid(int L, out PixelCanvas glow)
        {
            glow = null;
            float k = L / 26f;
            int W = Mathf.CeilToInt(30 * k), H = Mathf.CeilToInt(16 * k);
            var c = new PixelCanvas(W, H);
            Color32 m = C(240, 182, 192), mHi = C(255, 228, 234), mSh = C(206, 136, 156), dot = C(196, 92, 128), tent = C(232, 160, 178);
            float cy = H / 2f;
            c.Poly(mSh, new Vector2(2 * k, cy), new Vector2(7 * k, cy - 4.5f * k), new Vector2(10 * k, cy), new Vector2(7 * k, cy + 4.5f * k));
            int spot = Mathf.Max(1, Mathf.RoundToInt(k));
            for (int x = Mathf.RoundToInt(4 * k); x <= Mathf.RoundToInt(18 * k); x++)
            {
                float t = (x - 4 * k) / (14 * k);
                float h = Mathf.Lerp(1.2f, 3.6f, Mathf.Sqrt(Mathf.Clamp01(t))) * k;
                for (int y = Mathf.RoundToInt(cy - h); y <= Mathf.RoundToInt(cy + h); y++)
                {
                    float v = (y - (cy - h)) / (2 * h);
                    Color32 col = v < 0.3f ? mHi : v < 0.75f ? m : mSh;
                    if (Noise.Hash(x / spot, y / spot, 92) > 0.82f) col = dot;
                    c.Set(x, y, col);
                }
            }
            int hx = Mathf.RoundToInt(18.5f * k);
            c.Rect(hx, Mathf.RoundToInt(cy - 2.5f * k), Mathf.CeilToInt(3 * k), Mathf.CeilToInt(5 * k), m);
            c.Rect(hx, Mathf.RoundToInt(cy - 2.5f * k), Mathf.CeilToInt(3 * k), Mathf.Max(1, Mathf.RoundToInt(k)), mHi);
            Eye(c, hx + Mathf.RoundToInt(2 * k), Mathf.RoundToInt(cy - 1 * k), EyeSize(L));
            int thick = Mathf.Max(1, Mathf.RoundToInt(k * 0.8f));
            for (int n = 0; n < 5; n++)
            {
                int len = Mathf.RoundToInt((n == 1 || n == 3 ? 8 : 6) * k);
                float yy = cy - 2 * k + n * k;
                for (int i = 0; i < len; i++)
                {
                    int x = Mathf.RoundToInt(21.5f * k) + i;
                    int y = Mathf.RoundToInt(yy + Mathf.Sin(i / k * 0.9f + n) * 0.7f * k + (n - 2) * i * 0.18f);
                    c.Rect(x, y, 1, thick, i >= len - k ? mSh : tent);
                }
            }
            c.Outline(C(64, 26, 44));
            return c;
        }

        public static PixelCanvas Angler(int L, out PixelCanvas glow)
        {
            float k = L / 26f;
            int W = Mathf.CeilToInt(30 * k), H = Mathf.CeilToInt(24 * k);
            var c = new PixelCanvas(W, H);
            glow = new PixelCanvas(W, H);
            Color32 top = C(66, 54, 104), mid = C(46, 40, 76), bel = C(84, 74, 118), fin = C(78, 64, 120);
            float cx = 13 * k, cy = 14 * k;
            c.Poly(fin, new Vector2(6 * k, cy - k), new Vector2(1 * k, cy - 6 * k), new Vector2(0, cy + k), new Vector2(1 * k, cy + 7 * k), new Vector2(6 * k, cy + 2 * k));
            c.Line(Mathf.RoundToInt(5 * k), (int)cy, Mathf.RoundToInt(k), Mathf.RoundToInt(cy - 4 * k), Mul(fin, 0.7f));
            c.Line(Mathf.RoundToInt(5 * k), (int)cy + 1, Mathf.RoundToInt(k), Mathf.RoundToInt(cy + 5 * k), Mul(fin, 0.7f));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / (9 * k), dy = (y + 0.5f - cy) / (7.5f * k);
                    if (dx * dx + dy * dy > 1f) continue;
                    float v = dy + (Noise.Bayer(x, y) - 0.5f) * 0.3f;
                    c.Set(x, y, v < -0.35f ? top : v < 0.4f ? mid : bel);
                }
            Color32 mouth = C(18, 8, 18), tooth = C(236, 236, 226);
            c.Poly(mouth, new Vector2(15 * k, cy + k), new Vector2(23 * k, cy - 3 * k), new Vector2(23 * k, cy + 6 * k));
            int step = Mathf.Max(2, Mathf.RoundToInt(2 * k));
            for (int x = Mathf.RoundToInt(17 * k); x <= Mathf.RoundToInt(22 * k); x += step)
            {
                float t = (x - 15 * k) / (8 * k);
                c.Set(x, Mathf.RoundToInt(Mathf.Lerp(cy + 0.5f * k, cy - 3f * k, t)), tooth);
                c.Set(x, Mathf.RoundToInt(Mathf.Lerp(cy + 1.5f * k, cy + 5.5f * k, t)), tooth);
            }
            c.Poly(fin, new Vector2(11 * k, cy + 2 * k), new Vector2(7 * k, cy + 6 * k), new Vector2(12 * k, cy + 5 * k));
            Vector2 eye = new Vector2(16.5f * k, cy - 4 * k);
            c.Set(Mathf.RoundToInt(eye.x), Mathf.RoundToInt(eye.y), C(200, 255, 245));
            c.Set(Mathf.RoundToInt(eye.x) + 1, Mathf.RoundToInt(eye.y), C(20, 16, 30));
            Color32 stalk = C(104, 92, 140);
            Vector2 s0 = new Vector2(14 * k, cy - 7 * k), s1 = new Vector2(20 * k, 1.5f * k), ctrl = new Vector2(12 * k, 0);
            int steps = Mathf.CeilToInt(16 * k);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 p = (1 - t) * (1 - t) * s0 + 2 * (1 - t) * t * ctrl + t * t * s1;
                c.Set(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), stalk);
            }
            int bulb = Mathf.Max(3, Mathf.RoundToInt(3 * k));
            int bx = Mathf.RoundToInt(21 * k), by = 0;
            c.Rect(bx, by, bulb, bulb, C(170, 240, 226));
            c.Outline(C(10, 8, 18));
            glow.Rect(bx, by, bulb, bulb, C(170, 255, 236));
            glow.Rect(bx + bulb / 3, by + bulb / 3, Mathf.Max(1, bulb / 3), Mathf.Max(1, bulb / 3), C(250, 255, 250));
            glow.Set(bx - 1, by + bulb / 2, C(120, 255, 220, 120)); glow.Set(bx + bulb, by + bulb / 2, C(120, 255, 220, 120));
            for (int i = 0; i < 7; i++)
                glow.Set(Mathf.RoundToInt((7 + i * 2) * k), Mathf.RoundToInt(cy + 3 * k + Mathf.Sin(i) * 1.2f * k), C(90, 230, 255, 220));
            glow.Set(Mathf.RoundToInt(eye.x), Mathf.RoundToInt(eye.y), C(200, 255, 245));
            return c;
        }

        // =====================================================================
        //  CÁ KHỔNG LỒ
        // =====================================================================
        public static PixelCanvas Swordfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.3f, 0.26f, 0.3f, 0.2f);
            s.back = C(34, 48, 96); s.side = C(104, 126, 170); s.belly = C(224, 228, 238); s.fin = C(44, 58, 112);
            s.tail = Tail.Crescent; s.finA = 0.22f; s.finB = 0.42f; s.blunt = 0.08f; s.pow = 0.8f;
            s.padRight = Mathf.RoundToInt(L * 0.42f);
            var c = Body(s, out int x0, out int cy, out _, out _);
            // mỏ kiếm
            int sx = x0 + s.L - 2, len = s.padRight + 1;
            int thick = Mathf.Max(1, s.H / 7);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                int th = Mathf.Max(1, Mathf.RoundToInt(thick * (1 - t)));
                c.Rect(sx + i, cy - 1, 1, th, C(92, 102, 132));
                c.Set(sx + i, cy - 1, C(156, 166, 196));
            }
            // sọc ánh tím trên lưng
            for (int i = s.L / 5; i < s.L * 4 / 5; i += Mathf.Max(3, s.L / 9))
                c.Line(x0 + i, cy - s.H / 3, x0 + i - 1, cy - s.H / 6, C(90, 80, 170));
            Eye(c, x0 + s.L - Mathf.Max(4, s.L / 7), cy - 1, EyeSize(s.L));
            Finish(c);
            return c;
        }

        public static PixelCanvas Shark(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, 0.3f, 0.3f, 0.34f, 0.2f);
            s.back = C(84, 98, 112); s.side = C(122, 136, 148); s.belly = C(228, 230, 228); s.fin = C(72, 84, 98);
            s.tail = Tail.Shark; s.finA = 0.4f; s.finB = 0.56f; s.blunt = 0.06f; s.pow = 0.8f;
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            // sọc hổ
            Color32 stripe = C(58, 68, 82);
            int gap = Mathf.Max(3, s.L / 9);
            for (int i = s.L / 8; i < s.L * 3 / 4; i += gap)
            {
                int top = Mathf.RoundToInt(cy - up[i]) + 1;
                int bh = Mathf.Max(2, Mathf.RoundToInt(up[i] * 0.8f));
                for (int y = top; y < top + bh; y++)
                    if (Noise.Hash(i, y, 93) > 0.15f) c.Set(x0 + i + (y - top) / 3, y, stripe);
            }
            // vây ngực lớn
            int pf = x0 + Mathf.RoundToInt(s.L * 0.62f);
            c.Poly(s.fin, new Vector2(pf, cy + dn[pf - x0] * 0.3f), new Vector2(pf - s.L * 0.14f, cy + dn[pf - x0] + s.L * 0.16f), new Vector2(pf + s.L * 0.06f, cy + dn[pf - x0] * 0.7f));
            // khe mang
            int gx = x0 + Mathf.RoundToInt(s.L * 0.7f);
            for (int g = 0; g < 4; g++)
                c.Line(gx + g * Mathf.Max(1, s.L / 40) * 2, cy - Mathf.RoundToInt(up[gx - x0] * 0.3f), gx + g * Mathf.Max(1, s.L / 40) * 2 - 1, cy + Mathf.RoundToInt(dn[gx - x0] * 0.3f), C(66, 76, 88));
            // miệng + răng
            int m0 = x0 + Mathf.RoundToInt(s.L * 0.8f), m1 = x0 + s.L - Mathf.Max(2, s.L / 20);
            int my = cy + Mathf.RoundToInt(dn[m0 - x0] * 0.45f);
            c.Line(m0, my, m1, my - 1, C(40, 30, 40));
            for (int x = m0 + 1; x < m1; x += 2) c.Set(x, my + 1, C(240, 240, 232));
            Eye(c, x0 + s.L - Mathf.Max(5, s.L / 7), cy - Mathf.Max(1, s.H / 8), Mathf.Max(1, EyeSize(s.L) - 1));
            Finish(c);
            return c;
        }

        // ---------------- cá mập săn bằng lao ----------------
        /// Cá mập thường: xám bạc, chóp vây đen.
        public static PixelCanvas ReefShark(int L, out PixelCanvas glow) => SharkKind(L, 0, out glow);
        /// Cá mập đầu búa: nâu xám, đầu bè ngang như cái búa, vây lưng cao.
        public static PixelCanvas Hammerhead(int L, out PixelCanvas glow) => SharkKind(L, 1, out glow);
        /// Cá mập trắng lớn: lưng xám đá, bụng trắng tinh ranh giới răng cưa, thân mập, răng nhọn.
        public static PixelCanvas GreatWhite(int L, out PixelCanvas glow) => SharkKind(L, 2, out glow);

        static PixelCanvas SharkKind(int L, int kind, out PixelCanvas glow)
        {
            glow = null;
            var s = Proportions(L, kind == 2 ? 0.34f : 0.27f, 0.3f, 0.34f, kind == 1 ? 0.26f : kind == 3 ? 0.12f : 0.2f);
            if (kind == 0) { s.back = C(92, 104, 118); s.side = C(140, 150, 162); s.belly = C(234, 234, 230); s.fin = C(80, 92, 106); }
            else if (kind == 1) { s.back = C(116, 108, 92); s.side = C(156, 148, 130); s.belly = C(234, 230, 220); s.fin = C(100, 94, 80); }
            else if (kind == 3) { s.back = C(72, 66, 60); s.side = C(98, 90, 82); s.belly = C(132, 124, 114); s.fin = C(62, 56, 50); }   // cá mập ngủ Greenland
            else if (kind == 4) { s.back = C(200, 132, 144); s.side = C(230, 172, 178); s.belly = C(246, 218, 220); s.fin = C(184, 116, 128); s.padRight = Mathf.Max(3, Mathf.RoundToInt(L * 0.12f)); }   // cá mập yêu tinh
            else { s.back = C(66, 76, 92); s.side = C(98, 110, 126); s.belly = C(246, 246, 242); s.fin = C(58, 68, 82); }
            s.tail = Tail.Shark; s.finA = 0.4f; s.finB = 0.56f; s.blunt = kind == 2 ? 0.1f : 0.06f; s.pow = kind == 2 ? 0.7f : 0.8f;
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            Color32 ink = C(26, 26, 34);

            // vây ngực lớn
            int pf = x0 + Mathf.RoundToInt(s.L * 0.62f);
            c.Poly(s.fin, new Vector2(pf, cy + dn[pf - x0] * 0.3f), new Vector2(pf - s.L * 0.14f, cy + dn[pf - x0] + s.L * 0.16f), new Vector2(pf + s.L * 0.06f, cy + dn[pf - x0] * 0.7f));

            if (kind == 0)
            {
                // chóp đen: đỉnh vây lưng, mũi vây ngực, chóp đuôi trên
                for (int x = 0; x < c.W; x++)
                {
                    int top = -1;
                    for (int y = 0; y < cy - 1; y++) if (c.Opaque(x, y)) { top = y; break; }
                    if (top >= 0 && top < cy - up[Mathf.Clamp(x - x0, 0, s.L - 1)] - 1 && (x > x0 || x < x0 - s.tailLen * 0.55f))
                        for (int y = top; y < top + Mathf.Max(1, s.finH / 3); y++) if (c.Opaque(x, y)) c.Set(x, y, ink);
                }
            }
            if (kind == 2)
            {
                // ranh giới lưng xám / bụng trắng răng cưa
                for (int i = 2; i < s.L - 3; i++)
                {
                    int x = x0 + i;
                    int yb = Mathf.RoundToInt(cy + dn[i] * (0.15f + 0.18f * Mathf.Abs(Mathf.Sin(i * 0.9f))));
                    for (int y = yb; y <= Mathf.RoundToInt(cy + dn[i]); y++) c.Set(x, y, s.belly);
                }
            }

            // khe mang
            int gx = x0 + Mathf.RoundToInt(s.L * 0.7f);
            for (int g = 0; g < 4; g++)
                c.Line(gx + g * Mathf.Max(1, s.L / 40) * 2, cy - Mathf.RoundToInt(up[gx - x0] * 0.3f), gx + g * Mathf.Max(1, s.L / 40) * 2 - 1, cy + Mathf.RoundToInt(dn[gx - x0] * 0.3f), Mul(s.back, 0.8f));

            // miệng + răng (cá mập trắng: hàm há, răng to)
            int m0 = x0 + Mathf.RoundToInt(s.L * 0.8f), m1 = x0 + s.L - Mathf.Max(2, s.L / 20);
            int my = cy + Mathf.RoundToInt(dn[m0 - x0] * 0.45f);
            if (kind == 2)
            {
                int open = Mathf.Max(2, s.H / 9);
                c.Poly(C(120, 30, 40), new Vector2(m0, my), new Vector2(m1, my - open), new Vector2(m1, my + open));
                for (int x = m0 + 2; x < m1; x += 2) { c.Set(x, my - 1, C(246, 246, 236)); c.Set(x + 1, my + 1, C(246, 246, 236)); }
            }
            else
            {
                c.Line(m0, my, m1, my - 1, C(40, 30, 40));
                for (int x = m0 + 1; x < m1; x += 2) c.Set(x, my + 1, C(240, 240, 232));
            }

            int ex = x0 + s.L - Mathf.Max(5, s.L / 7), ey = cy - Mathf.Max(1, s.H / 8);
            if (kind == 1)
            {
                // đầu búa: tấm đầu bè dọc ở mũi (nhìn ngang), mắt ở hai đầu tấm
                int hw = Mathf.Max(2, s.L / 18), hx = x0 + s.L - hw - Mathf.Max(1, s.L / 40);
                int hy0 = Mathf.RoundToInt(cy - up[Mathf.Min(s.L - 1, hx - x0)] - s.H * 0.28f), hy1 = Mathf.RoundToInt(cy + dn[Mathf.Min(s.L - 1, hx - x0)] * 0.6f);
                c.Rect(hx, hy0, hw, hy1 - hy0, s.back);
                c.Rect(hx, hy0, hw, 1, Lerp(s.back, C(255, 255, 255), 0.25f));
                c.Rect(hx + hw - 1, hy0 + 1, 1, hy1 - hy0 - 1, Mul(s.back, 0.82f));
                ex = hx + hw / 2; ey = hy0 + 1;
            }
            Eye(c, ex, ey, Mathf.Max(1, EyeSize(s.L) - 1));
            if (kind == 4)
            {
                // mõm dẹt dài như lưỡi dao + hàm thò ra lởm chởm răng
                int nx = x0 + s.L - 2;
                for (int i = 0; i <= s.padRight; i++) { c.Set(nx + i, cy - 2, s.back); c.Set(nx + i, cy - 1, s.side); }
                c.Rect(x0 + s.L - Mathf.Max(4, s.L / 8), cy + 1, Mathf.Max(3, s.L / 10), 2, C(150, 60, 70));
                for (int x = x0 + s.L - Mathf.Max(4, s.L / 8); x < x0 + s.L - 1; x += 2) c.Set(x, cy + 3, C(244, 244, 232));
            }
            if (kind == 3) c.Set(ex - 1, ey + 1, C(236, 240, 230));   // con ký sinh trắng bám ở mắt
            Finish(c);
            return c;
        }

        /// Cá đuối manta nhìn từ trên xuống; L = sải cánh.
        public static PixelCanvas Manta(int L, out PixelCanvas glow)
        {
            glow = null;
            float S = Mathf.Max(16, L);
            int W = Mathf.CeilToInt(S * 0.95f) + 6, H = Mathf.CeilToInt(S) + 6;
            var c = new PixelCanvas(W, H);
            float cx = W * 0.62f, cy = H / 2f;
            Color32 back = C(30, 34, 54), ridge = C(48, 54, 82), tip = C(20, 22, 38), patch = C(198, 208, 224);
            Vector2 P(float x, float y) => new Vector2(cx + x * S, cy + y * S);
            // đuôi roi
            c.Line(Mathf.RoundToInt(cx - 0.26f * S), Mathf.RoundToInt(cy), Mathf.RoundToInt(cx - 0.6f * S), Mathf.RoundToInt(cy + 0.03f * S), C(36, 40, 60));
            c.Poly(back,
                P(0.18f, -0.07f), P(0.07f, -0.3f), P(-0.11f, -0.49f), P(-0.13f, -0.24f), P(-0.25f, -0.08f), P(-0.28f, 0f),
                P(-0.25f, 0.08f), P(-0.13f, 0.24f), P(-0.11f, 0.49f), P(0.07f, 0.3f), P(0.18f, 0.07f));
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (c.Get(x, y).a == 0) continue;
                    float ny = Mathf.Abs(y + 0.5f - cy) / S, nx = (x + 0.5f - cx) / S;
                    float b = (Noise.Bayer(x, y) - 0.5f) * 0.05f;
                    if (ny + b < 0.09f) c.Set(x, y, ridge);
                    else if (ny + b > 0.36f) c.Set(x, y, tip);
                    float px = (nx - 0.02f) / 0.085f, py = (ny - 0.17f) / 0.06f;
                    if (px * px + py * py + b * 6 < 1f) c.Set(x, y, patch);
                }
            // vây đầu cuộn
            int fw = Mathf.Max(1, Mathf.RoundToInt(S * 0.03f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 a = P(0.17f, 0.06f * side), b = P(0.27f, 0.05f * side), d = P(0.26f, 0.015f * side);
                c.Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), ridge);
                c.Line(Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y), ridge);
                for (int t = 1; t < fw; t++)
                    c.Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y) + t * -side, Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y) + t * -side, ridge);
                Vector2 e = P(0.15f, 0.08f * side);
                c.Set(Mathf.RoundToInt(e.x), Mathf.RoundToInt(e.y), C(220, 230, 240));
            }
            c.Outline(C(8, 8, 18));
            return c;
        }

        /// Chép pixel có màu của src lên dst.
        public static void Blit(PixelCanvas dst, PixelCanvas src, int dx, int dy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var p = src.Get(x, y);
                    if (p.a > 0) dst.Set(dx + x, dy + y, p);
                }
        }
    }
}
