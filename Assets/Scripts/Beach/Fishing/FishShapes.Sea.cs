using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// <summary>
    /// Cá ngoài khơi theo vùng: Biển khơi · Biển sâu · Vực thẳm. Vẽ bằng khung thân chung (Body) + chi tiết riêng.
    /// Cá biển sâu có đốm phát sáng (lớp glow).
    /// </summary>
    public static partial class FishArt
    {
        // ---------------- tiện ích ----------------
        static Style Look(int L, float h, float tail, float tailH, float fin, Color32 back, Color32 side, Color32 belly, Color32 fin2,
                          Tail t = Tail.Forked, float finA = 0.35f, float finB = 0.65f, float blunt = 0.12f, float pow = 0.7f)
        {
            var s = Proportions(L, h, tail, tailH, fin);
            s.back = back; s.side = side; s.belly = belly; s.fin = fin2;
            s.tail = t; s.finA = finA; s.finB = finB; s.blunt = blunt; s.pow = pow;
            return s;
        }

        /// Đốm phát sáng dọc bụng (cả trên thân lẫn lớp glow).
        static void Photophores(PixelCanvas c, PixelCanvas glow, int x0, int cy, float[] dn, int L, Color32 col, int step, float depth = 1f)
        {
            for (int i = 2; i < L - 3; i += step)
            {
                int y = Mathf.RoundToInt(cy + dn[i] * depth) - 1;
                c.Set(x0 + i, y, col);
                glow.Set(x0 + i, y, col);
            }
        }

        /// Răng nanh: n chiếc từ hàm trên chĩa xuống + hàm dưới chĩa lên.
        static void Fangs(PixelCanvas c, int mx0, int mx1, int my, int len)
        {
            Color32 t = C(244, 244, 232);
            int n = Mathf.Max(2, (mx1 - mx0) / 3);
            for (int k = 0; k < n; k++)
            {
                int x = mx0 + (k * (mx1 - mx0)) / Mathf.Max(1, n - 1);
                for (int j = 0; j < len; j++) c.Set(x, my - (k % 2 == 0 ? j : -j), t);
            }
        }

        static void EyeAt(PixelCanvas c, Style s, int x0, int cy, float fromNose, float up = 0.12f, int size = -1)
        {
            Eye(c, x0 + s.L - Mathf.Max(3, Mathf.RoundToInt(s.L * fromNose)), cy - Mathf.Max(1, Mathf.RoundToInt(s.H * up)), size < 0 ? EyeSize(s.L) : size);
        }

        // =====================================================================
        //  BIỂN KHƠI
        // =====================================================================
        public static PixelCanvas Mackerel(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.24f, 0.28f, 0.24f, 0.1f, C(40, 96, 128), C(176, 200, 214), C(238, 242, 244), C(80, 116, 136), Tail.Crescent, 0.3f, 0.45f, 0.1f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            Color32 bar = C(18, 48, 70);
            for (int i = 3; i < s.L - 4; i++)
            {
                int top = Mathf.RoundToInt(cy - up[i]) + 1;
                for (int y = top; y < top + Mathf.Max(1, Mathf.RoundToInt(up[i] * 0.75f)); y++)
                    if (Mathf.Abs(Mathf.Sin((i + Mathf.Sin(y * 1.3f) * 1.5f) * 0.9f)) > 0.82f) c.Set(x0 + i, y, bar);
            }
            for (int i = 1; i < s.L / 4; i += 2) c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]) - 1, C(232, 214, 120));
            EyeAt(c, s, x0, cy, 0.14f);
            Finish(c);
            return c;
        }

        public static PixelCanvas FlyingFish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.22f, 0.25f, 0.24f, 0.2f, C(30, 70, 140), C(146, 176, 214), C(236, 240, 246), C(60, 100, 170), Tail.Forked, 0.62f, 0.66f, 0.12f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            // cánh vây ngực lớn trong suốt
            Color32 wing = C(150, 196, 246), wingSh = C(96, 142, 210);
            var a = new Vector2(x0 + s.L * 0.68f, cy - 1);
            c.Poly(wing, a, new Vector2(x0 + s.L * 0.12f, cy - up[s.L / 3] - s.finH), new Vector2(x0 + s.L * 0.3f, cy + 1));
            for (int k = 1; k < 4; k++)
                c.Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(x0 + s.L * (0.14f + k * 0.05f)), Mathf.RoundToInt(cy - up[s.L / 3] - s.finH + k * 2), wingSh);
            EyeAt(c, s, x0, cy, 0.13f);
            Finish(c);
            return c;
        }

        public static PixelCanvas Mahi(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.34f, 0.28f, 0.3f, 0.1f, C(30, 136, 116), C(118, 196, 86), C(246, 216, 84), C(36, 116, 176), Tail.Forked, 0.08f, 0.86f, 0.28f, 0.55f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            for (int i = 3; i < s.L - 4; i += Mathf.Max(2, s.L / 12))
                for (int y = Mathf.RoundToInt(cy - up[i] * 0.4f); y < cy + dn[i] * 0.4f; y += Mathf.Max(2, s.L / 14))
                    c.Set(x0 + i, y, C(60, 130, 220));
            EyeAt(c, s, x0, cy, 0.12f, 0.2f);
            Finish(c);
            return c;
        }

        public static PixelCanvas Cuttlefish(int L, out PixelCanvas glow) =>
            SquidLike(L, C(206, 160, 116), C(236, 204, 160), C(160, 116, 84), C(110, 70, 50), C(196, 150, 112), true, 0.7f, null, out glow);

        public static PixelCanvas Cutlass(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.11f, 0.06f, 0.05f, 0.05f, C(168, 186, 202), C(216, 226, 234), C(242, 246, 248), C(196, 212, 226), Tail.Round, 0.05f, 0.9f, 0.02f, 0.45f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            for (int i = s.L / 6; i < s.L - 3; i += 2) c.Set(x0 + i, cy - 1, C(250, 252, 255));
            Fangs(c, x0 + s.L - 4, x0 + s.L - 1, cy + 1, 2);
            EyeAt(c, s, x0, cy, 0.06f, 0.2f, Mathf.Max(2, EyeSize(s.L)));
            Finish(c);
            return c;
        }

        public static PixelCanvas Sailfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.24f, 0.26f, 0.3f, 0.34f, C(30, 50, 112), C(108, 140, 194), C(228, 232, 240), C(56, 80, 172), Tail.Crescent, 0.1f, 0.62f, 0.08f, 0.8f);
            s.padRight = Mathf.RoundToInt(L * 0.3f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            // cánh buồm lốm đốm
            for (int x = x0 + s.L / 8; x < x0 + s.L * 0.6f; x++)
                for (int y = 0; y < cy - up[Mathf.Clamp(x - x0, 0, s.L - 1)]; y++)
                    if (c.Opaque(x, y) && Noise.Hash(x / 2, y / 2, 71) > 0.8f) c.Set(x, y, C(30, 40, 90));
            for (int i = s.L / 5; i < s.L * 4 / 5; i += Mathf.Max(3, s.L / 10))
                c.Line(x0 + i, cy - s.H / 3, x0 + i, cy + s.H / 4, C(140, 190, 240));
            int sx = x0 + s.L - 2;
            for (int i = 0; i <= s.padRight; i++) c.Set(sx + i, cy - 1, i % 3 == 0 ? C(150, 160, 190) : C(96, 106, 136));
            EyeAt(c, s, x0, cy, 0.13f, 0.05f);
            Finish(c);
            return c;
        }

        public static PixelCanvas Sunfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.72f, 0.06f, 0.36f, 0.34f, C(122, 134, 146), C(178, 188, 196), C(218, 224, 228), C(110, 120, 134), Tail.Round, 0.12f, 0.28f, 0.3f, 0.45f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            // vây hậu môn cao dưới bụng (đối xứng vây lưng)
            int a = x0 + Mathf.RoundToInt(s.L * 0.12f), b = x0 + Mathf.RoundToInt(s.L * 0.28f);
            c.Poly(s.fin, new Vector2(a, cy + dn[a - x0] - 1), new Vector2(b, cy + dn[b - x0] - 1), new Vector2(a + (b - a) * 0.3f, cy + dn[a - x0] + s.finH + 1));
            for (int i = 2; i < s.L - 2; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 2; y < cy + dn[i] - 1; y++)
                    if (Noise.Hash((x0 + i) / 2, y / 2, 72) > 0.88f) c.Set(x0 + i, y, C(150, 160, 168));
            EyeAt(c, s, x0, cy, 0.16f, 0.12f);
            c.Rect(x0 + s.L - 2, cy + 1, 2, 2, C(70, 70, 80));
            Finish(c);
            return c;
        }

        public static PixelCanvas BluefinTuna(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.36f, 0.3f, 0.28f, 0.11f, C(16, 22, 56), C(126, 146, 170), C(232, 236, 240), C(30, 40, 90), Tail.Crescent, 0.32f, 0.5f, 0.1f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            Color32 yel = C(250, 214, 60);
            for (int i = 2; i < s.L / 3; i += 2)
            {
                c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]) - 1, yel);
                c.Set(x0 + i, Mathf.RoundToInt(cy + dn[i]) + 1, yel);
            }
            for (int i = s.L / 4; i < s.L - s.L / 5; i++) c.Set(x0 + i, cy, C(190, 210, 236));
            for (int i = s.L / 3; i < s.L * 3 / 4; i += 3) c.Set(x0 + i, cy + Mathf.RoundToInt(dn[i] * 0.5f), C(200, 214, 230));
            EyeAt(c, s, x0, cy, 0.14f, 0.08f);
            Finish(c);
            return c;
        }

        // =====================================================================
        //  BIỂN SÂU (có đốm phát sáng)
        // =====================================================================
        public static PixelCanvas Hatchetfish(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.7f, 0.18f, 0.2f, 0.06f, C(96, 106, 130), C(200, 210, 224), C(232, 238, 244), C(150, 166, 190), Tail.Forked, 0.4f, 0.55f, 0.3f, 0.4f);
            var c = Body(s, out int x0, out int cy, out _, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            Photophores(c, glow, x0, cy, dn, s.L, C(120, 220, 255), 2);
            EyeAt(c, s, x0, cy, 0.22f, 0.28f, Mathf.Max(2, EyeSize(s.L) + 1));
            Finish(c);
            return c;
        }

        public static PixelCanvas Fangtooth(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.5f, 0.22f, 0.24f, 0.06f, C(40, 30, 36), C(62, 48, 52), C(86, 68, 68), C(50, 40, 46), Tail.Forked, 0.3f, 0.5f, 0.3f, 0.6f);
            var c = Body(s, out int x0, out int cy, out _, out _);
            Fangs(c, x0 + s.L - Mathf.Max(5, s.L / 4), x0 + s.L - 1, cy + 1, Mathf.Max(3, s.H / 3));
            EyeAt(c, s, x0, cy, 0.22f, 0.3f, Mathf.Max(1, EyeSize(s.L) - 1));
            Finish(c);
            return c;
        }

        public static PixelCanvas Viperfish(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.16f, 0.12f, 0.14f, 0.05f, C(26, 34, 52), C(44, 60, 80), C(64, 80, 100), C(36, 48, 70), Tail.Forked, 0.7f, 0.74f, 0.08f, 0.6f);
            s.padRight = Mathf.Max(3, L / 10);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            Photophores(c, glow, x0, cy, dn, s.L, C(110, 200, 255), 3);
            // răng dài chìa ra khỏi miệng
            Color32 t = C(244, 244, 232);
            int mx = x0 + s.L - 1;
            for (int k = 0; k < 3; k++)
            {
                c.Line(mx - k * 2, cy - 1, mx - k * 2 + 2 + k, cy - 2 - s.H / 2, t);
                c.Line(mx - k * 2 - 1, cy + 1, mx - k * 2 + 1 + k, cy + 2 + s.H / 2, t);
            }
            // tia vây lưng dài cầm đèn
            int fx = x0 + s.L * 2 / 3;
            c.Line(fx, Mathf.RoundToInt(cy - up[fx - x0]), fx + s.L / 5, Mathf.RoundToInt(cy - up[fx - x0]) - s.finH - 2, C(80, 100, 130));
            glow.Set(fx + s.L / 5, Mathf.RoundToInt(cy - up[fx - x0]) - s.finH - 2, C(160, 240, 255));
            EyeAt(c, s, x0, cy, 0.1f, 0.2f);
            Finish(c);
            return c;
        }

        public static PixelCanvas GulperEel(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.07f, 0.16f, 0.06f, 0.2f, C(28, 22, 36), C(44, 36, 54), C(60, 50, 70), C(36, 30, 46), Tail.Round, 0.5f, 0.52f, 0.02f, 0.4f);
            var c = Body(s, out int x0, out int cy, out _, out _);
            glow = new PixelCanvas(c.W, c.H);
            // hàm túi khổng lồ
            int hx = x0 + s.L - 1;
            float jaw = s.L * 0.17f;
            c.Poly(C(20, 14, 28), new Vector2(hx - s.L * 0.22f, cy), new Vector2(hx + 1, cy - jaw), new Vector2(hx + 1, cy + jaw * 0.9f));
            c.Line(hx - Mathf.RoundToInt(s.L * 0.22f), cy, hx, Mathf.RoundToInt(cy - jaw), C(70, 56, 86));
            c.Line(hx - Mathf.RoundToInt(s.L * 0.22f), cy, hx, Mathf.RoundToInt(cy + jaw * 0.9f), C(70, 56, 86));
            // đuôi roi có đèn hồng
            int tx = x0 - s.tailLen;
            c.Set(tx, cy, C(255, 120, 170)); glow.Set(tx, cy, C(255, 120, 170)); glow.Set(tx + 1, cy, C(255, 140, 190, 150));
            EyeAt(c, s, x0, cy, 0.04f, 0.5f, 1);
            Finish(c);
            return c;
        }

        public static PixelCanvas Barreleye(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.3f, 0.22f, 0.22f, 0.24f, C(72, 60, 70), C(112, 96, 100), C(150, 134, 128), C(150, 160, 180), Tail.Forked, 0.62f, 0.66f, 0.15f, 0.6f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            glow = new PixelCanvas(c.W, c.H);
            // vòm đầu trong suốt + đôi mắt ống xanh lá
            int hx = x0 + s.L * 3 / 4, hw = Mathf.Max(3, s.L / 5), top = Mathf.RoundToInt(cy - up[hx - x0]);
            Color32 dome = C(170, 236, 236, 150);
            for (int x = hx - hw; x <= hx + hw; x++)
            {
                float t = (x - hx) / (float)hw;
                int h = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) * hw * 0.9f);
                c.Set(x, top - h, dome);
                for (int y = top - h + 1; y < top; y++) if (!c.Opaque(x, y)) c.Set(x, y, C(150, 220, 226, 70));
            }
            Color32 eye = C(120, 255, 130);
            for (int k = 0; k < 2; k++)
            {
                int ex = hx - 1 + k * 2;
                c.Rect(ex, top - hw / 2, 1, 2, eye);
                glow.Rect(ex, top - hw / 2, 1, 2, eye);
            }
            Finish(c);
            return c;
        }

        public static PixelCanvas DumboOctopus(int L, out PixelCanvas glow)
        {
            glow = null;
            int W = Mathf.Max(12, Mathf.RoundToInt(L * 1.05f)), H = Mathf.Max(10, Mathf.RoundToInt(L * 0.85f));
            var c = new PixelCanvas(W, H);
            Color32 m = C(244, 166, 170), mHi = C(255, 214, 214), mSh = C(206, 120, 132), web = C(226, 140, 152);
            float cx = W / 2f, cy = H * 0.42f, r = W * 0.3f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - cy) / (r * 0.95f);
                    if (dx * dx + dy * dy <= 1f) c.Set(x, y, dy < -0.4f ? mHi : dy < 0.4f ? m : mSh);
                    // tai (vây hai bên đầu)
                    float ex = Mathf.Abs(x + 0.5f - cx) - r * 1.05f, ey = y + 0.5f - (cy - r * 0.55f);
                    if ((ex * ex) / (r * r * 0.18f) + (ey * ey) / (r * r * 0.12f) <= 1f) c.Set(x, y, m);
                }
            // váy xúc tu
            for (int x = Mathf.RoundToInt(cx - r * 1.2f); x <= Mathf.RoundToInt(cx + r * 1.2f); x++)
            {
                int bottom = Mathf.RoundToInt(cy + r * 0.8f + Mathf.Abs(Mathf.Sin(x * 0.9f)) * r * 0.5f);
                for (int y = Mathf.RoundToInt(cy + r * 0.5f); y < Mathf.Min(H - 1, bottom); y++) if (!c.Opaque(x, y)) c.Set(x, y, web);
            }
            Eye(c, Mathf.RoundToInt(cx - r * 0.45f), Mathf.RoundToInt(cy), Mathf.Max(1, EyeSize(L) - 1));
            Eye(c, Mathf.RoundToInt(cx + r * 0.55f), Mathf.RoundToInt(cy), Mathf.Max(1, EyeSize(L) - 1));
            c.Outline(C(90, 40, 56));
            return c;
        }

        public static PixelCanvas Oarfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.09f, 0.04f, 0.05f, 0.05f, C(156, 166, 182), C(210, 216, 226), C(236, 238, 242), C(220, 60, 70), Tail.Round, 0.02f, 0.98f, 0.04f, 0.4f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            Color32 red = C(226, 56, 66);
            for (int i = 2; i < s.L - 2; i++) c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]) - 1, red);
            for (int i = 4; i < s.L - 6; i += 3)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy; y++) if (Noise.Hash(i, y, 73) > 0.7f) c.Set(x0 + i, y, C(120, 130, 150));
            // mào đỏ trên đầu
            int hx = x0 + s.L - Mathf.Max(3, s.L / 30);
            for (int k = 0; k < 4; k++) c.Line(hx - k, Mathf.RoundToInt(cy - up[hx - x0]) - 1, hx - k * 3 - 2, Mathf.RoundToInt(cy - up[hx - x0]) - 3 - s.H - k, red);
            EyeAt(c, s, x0, cy, 0.03f, 0.1f, Mathf.Max(1, EyeSize(s.L) - 2));
            Finish(c);
            return c;
        }

        public static PixelCanvas GoblinShark(int L, out PixelCanvas glow) => SharkKind(L, 4, out glow);

        public static PixelCanvas GiantSquid(int L, out PixelCanvas glow) =>
            SquidLike(L, C(196, 82, 70), C(232, 130, 112), C(150, 54, 50), C(120, 40, 40), C(206, 96, 84), false, 1.5f, null, out glow);

        // =====================================================================
        //  VỰC THẲM (phát sáng nhiều)
        // =====================================================================
        public static PixelCanvas Jellyfish(int L, out PixelCanvas glow)
        {
            int W = Mathf.Max(12, Mathf.RoundToInt(L * 0.8f)), H = Mathf.Max(14, Mathf.RoundToInt(L * 1.1f));
            var c = new PixelCanvas(W, H);
            glow = new PixelCanvas(W, H);
            Color32 bell = C(255, 140, 90, 220), bellHi = C(255, 206, 150, 230), rim = C(255, 90, 60), tent = C(255, 150, 110, 200);
            float cx = W / 2f, r = W * 0.42f, by = r * 0.9f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - by) / (r * 0.85f);
                    if (dy > 0.1f || dx * dx + dy * dy > 1f) continue;
                    c.Set(x, y, dy < -0.6f ? bellHi : bell);
                }
            int rimY = Mathf.RoundToInt(by + r * 0.08f);
            for (int x = Mathf.RoundToInt(cx - r); x <= Mathf.RoundToInt(cx + r); x++) { c.Set(x, rimY, rim); if (x % 2 == 0) glow.Set(x, rimY, C(255, 170, 90)); }
            for (int k = 0; k < 5; k++)
            {
                float tx = cx - r * 0.8f + k * r * 0.4f;
                for (int y = rimY + 1; y < H - 1; y++)
                {
                    int x = Mathf.RoundToInt(tx + Mathf.Sin(y * 0.6f + k) * 1.2f);
                    c.Set(x, y, tent);
                    if (y % 4 == 0) glow.Set(x, y, C(255, 190, 120, 200));
                }
            }
            c.Outline(C(120, 30, 30, 200));
            return c;
        }

        public static PixelCanvas Snailfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.3f, 0.26f, 0.2f, 0.05f, C(226, 184, 196), C(240, 208, 216), C(248, 228, 232), C(220, 168, 184), Tail.Round, 0.2f, 0.9f, 0.36f, 0.5f);
            var c = Body(s, out int x0, out int cy, out _, out _);
            EyeAt(c, s, x0, cy, 0.14f, 0.15f, 1);
            Finish(c);
            return c;
        }

        public static PixelCanvas TripodFish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.17f, 0.2f, 0.16f, 0.24f, C(96, 92, 108), C(138, 134, 150), C(176, 172, 186), C(110, 106, 124), Tail.Forked, 0.5f, 0.54f, 0.1f, 0.6f);
            var c = Body(s, out int x0, out int cy, out _, out var dn);
            Color32 leg = C(150, 146, 164);
            int legLen = Mathf.Max(4, s.finH + 2);
            int p = x0 + s.L * 2 / 3;
            c.Line(p, Mathf.RoundToInt(cy + dn[p - x0]), p + 2, Mathf.RoundToInt(cy + dn[p - x0]) + legLen, leg);
            c.Line(p - 2, Mathf.RoundToInt(cy + dn[p - x0 - 2]), p - 3, Mathf.RoundToInt(cy + dn[p - x0]) + legLen, leg);
            c.Line(x0 - 1, cy + 1, x0 - s.tailLen / 2, cy + legLen, leg);
            EyeAt(c, s, x0, cy, 0.1f, 0.2f, 1);
            Finish(c);
            return c;
        }

        public static PixelCanvas VampireSquid(int L, out PixelCanvas glow) =>
            SquidLike(L, C(120, 30, 46), C(170, 60, 72), C(80, 18, 32), C(60, 10, 24), C(100, 24, 40), false, 0.9f, C(110, 200, 255), out glow);

        public static PixelCanvas Dragonfish(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.11f, 0.1f, 0.1f, 0.05f, C(16, 14, 22), C(30, 26, 40), C(40, 36, 54), C(26, 22, 36), Tail.Forked, 0.82f, 0.86f, 0.06f, 0.5f);
            var c = Body(s, out int x0, out int cy, out _, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            Photophores(c, glow, x0, cy, dn, s.L, C(170, 110, 255), 3);
            Fangs(c, x0 + s.L - 4, x0 + s.L - 1, cy + 1, 2);
            // râu cằm có bóng đèn
            int bx = x0 + s.L - 3;
            int len = Mathf.Max(3, s.L / 6);
            c.Line(bx, Mathf.RoundToInt(cy + dn[s.L - 3]), bx - 2, Mathf.RoundToInt(cy + dn[s.L - 3]) + len, C(70, 60, 90));
            glow.Rect(bx - 3, Mathf.RoundToInt(cy + dn[s.L - 3]) + len, 2, 2, C(255, 120, 200));
            c.Rect(bx - 3, Mathf.RoundToInt(cy + dn[s.L - 3]) + len, 2, 2, C(255, 120, 200));
            EyeAt(c, s, x0, cy, 0.05f, 0.25f, 1);
            Finish(c);
            return c;
        }

        public static PixelCanvas Coelacanth(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.32f, 0.24f, 0.24f, 0.14f, C(36, 58, 108), C(58, 84, 140), C(88, 110, 160), C(50, 72, 132), Tail.Round, 0.32f, 0.44f, 0.12f, 0.7f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            for (int i = 2; i < s.L - 3; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + dn[i]; y++)
                    if (Noise.Hash((x0 + i) / 2, y / 2, 74) > 0.86f) c.Set(x0 + i, y, C(226, 232, 240));
            // vây thùy (như tay)
            Color32 lobe = C(70, 96, 160);
            int[] at = { s.L * 2 / 3, s.L / 3 };
            foreach (int i in at)
            {
                int x = x0 + i, y = Mathf.RoundToInt(cy + dn[i]);
                c.Rect(x - 1, y, 3, 2, lobe);
                c.Poly(s.fin, new Vector2(x - 1, y + 2), new Vector2(x - 3, y + 2 + s.finH), new Vector2(x + 2, y + 2));
            }
            // thùy giữa đuôi
            c.Rect(x0 - s.tailLen - 2, cy - 1, 3, 2, s.fin);
            EyeAt(c, s, x0, cy, 0.14f, 0.12f);
            Finish(c);
            return c;
        }

        public static PixelCanvas GiantAngler(int L, out PixelCanvas glow) =>
            AnglerLike(L, C(40, 32, 40), C(26, 20, 28), C(56, 46, 54), C(48, 38, 50), C(255, 190, 90), out glow);

        public static PixelCanvas SleeperShark(int L, out PixelCanvas glow) => SharkKind(L, 3, out glow);

        public static PixelCanvas AbyssSerpent(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.12f, 0.12f, 0.14f, 0.1f, C(18, 50, 62), C(28, 80, 92), C(64, 124, 122), C(170, 40, 62), Tail.Round, 0.04f, 0.96f, 0.08f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            // mào gai đỏ dọc lưng
            Color32 red = C(220, 50, 70);
            for (int i = 3; i < s.L - 4; i += 3)
            {
                int y = Mathf.RoundToInt(cy - up[i]);
                c.Line(x0 + i, y - 1, x0 + i - 1, y - 2 - s.finH / 2, red);
            }
            // vảy phát sáng hai hàng
            for (int i = 4; i < s.L - 4; i += 4)
            {
                int y1 = Mathf.RoundToInt(cy - up[i] * 0.3f), y2 = Mathf.RoundToInt(cy + dn[i] * 0.5f);
                c.Set(x0 + i, y1, C(90, 255, 230)); glow.Set(x0 + i, y1, C(90, 255, 230));
                c.Set(x0 + i + 2, y2, C(90, 200, 255)); glow.Set(x0 + i + 2, y2, C(90, 200, 255));
            }
            // sừng + nanh
            int hx = x0 + s.L - Mathf.Max(4, s.L / 14);
            c.Line(hx, Mathf.RoundToInt(cy - up[hx - x0]), hx - 3, Mathf.RoundToInt(cy - up[hx - x0]) - 4, C(230, 220, 190));
            Fangs(c, x0 + s.L - 4, x0 + s.L - 1, cy + 1, 2);
            int ex = x0 + s.L - Mathf.Max(3, s.L / 20), ey = cy - 1;
            c.Rect(ex - 1, ey, 2, 1, C(255, 220, 80)); glow.Rect(ex - 1, ey, 2, 1, C(255, 220, 80));
            Finish(c);
            return c;
        }

        // =====================================================================
        //  khung dùng chung: mực, cá câu
        // =====================================================================
        static PixelCanvas SquidLike(int L, Color32 m, Color32 mHi, Color32 mSh, Color32 dot, Color32 tent, bool stripes, float tentLen, Color32? glowCol, out PixelCanvas glow)
        {
            float k = L / 26f;
            int W = Mathf.CeilToInt((24 + 8 * tentLen) * k), H = Mathf.CeilToInt(16 * k);
            var c = new PixelCanvas(W, H);
            glow = glowCol.HasValue ? new PixelCanvas(W, H) : null;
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
                    if (stripes ? ((x + Mathf.RoundToInt(Mathf.Sin(y * 0.8f))) % Mathf.Max(2, Mathf.RoundToInt(2 * k)) == 0 && v < 0.6f) : Noise.Hash(x / spot, y / spot, 92) > 0.82f) col = dot;
                    c.Set(x, y, col);
                }
            }
            if (glow != null)
                for (int x = Mathf.RoundToInt(5 * k); x <= Mathf.RoundToInt(17 * k); x += Mathf.Max(2, Mathf.RoundToInt(3 * k)))
                {
                    c.Set(x, Mathf.RoundToInt(cy), glowCol.Value);
                    glow.Set(x, Mathf.RoundToInt(cy), glowCol.Value);
                }
            int hx = Mathf.RoundToInt(18.5f * k);
            c.Rect(hx, Mathf.RoundToInt(cy - 2.5f * k), Mathf.CeilToInt(3 * k), Mathf.CeilToInt(5 * k), m);
            c.Rect(hx, Mathf.RoundToInt(cy - 2.5f * k), Mathf.CeilToInt(3 * k), Mathf.Max(1, Mathf.RoundToInt(k)), mHi);
            Eye(c, hx + Mathf.RoundToInt(2 * k), Mathf.RoundToInt(cy - 1 * k), EyeSize(L));
            int thick = Mathf.Max(1, Mathf.RoundToInt(k * 0.8f));
            for (int n = 0; n < 5; n++)
            {
                int len = Mathf.RoundToInt((n == 1 || n == 3 ? 8 : 6) * k * tentLen);
                float yy = cy - 2 * k + n * k;
                for (int i = 0; i < len; i++)
                {
                    int x = Mathf.RoundToInt(21.5f * k) + i;
                    int y = Mathf.RoundToInt(yy + Mathf.Sin(i / k * 0.9f + n) * 0.7f * k + (n - 2) * i * 0.18f / tentLen);
                    c.Rect(x, y, 1, thick, i >= len - k ? mSh : tent);
                }
            }
            c.Outline(Mul(mSh, 0.4f));
            return c;
        }

        static PixelCanvas AnglerLike(int L, Color32 top, Color32 mid, Color32 bel, Color32 fin, Color32 bulbCol, out PixelCanvas glow)
        {
            float k = L / 26f;
            int W = Mathf.CeilToInt(30 * k), H = Mathf.CeilToInt(24 * k);
            var c = new PixelCanvas(W, H);
            glow = new PixelCanvas(W, H);
            float cx = 13 * k, cy = 14 * k;
            c.Poly(fin, new Vector2(6 * k, cy - k), new Vector2(1 * k, cy - 6 * k), new Vector2(0, cy + k), new Vector2(1 * k, cy + 7 * k), new Vector2(6 * k, cy + 2 * k));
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
                c.Set(x, Mathf.RoundToInt(Mathf.Lerp(cy + 0.5f * k, cy - 3f * k, t)) + 1, tooth);
            }
            Vector2 eye = new Vector2(16.5f * k, cy - 4 * k);
            c.Set(Mathf.RoundToInt(eye.x), Mathf.RoundToInt(eye.y), C(255, 230, 160));
            Color32 stalk = Lerp(fin, C(255, 255, 255), 0.25f);
            Vector2 s0 = new Vector2(14 * k, cy - 7 * k), s1 = new Vector2(20 * k, 1.5f * k), ctrl = new Vector2(12 * k, 0);
            int steps = Mathf.CeilToInt(16 * k);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 p = (1 - t) * (1 - t) * s0 + 2 * (1 - t) * t * ctrl + t * t * s1;
                c.Set(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), stalk);
            }
            int bulb = Mathf.Max(3, Mathf.RoundToInt(3.6f * k));
            int bx = Mathf.RoundToInt(20.5f * k), by = 0;
            c.Rect(bx, by, bulb, bulb, bulbCol);
            c.Outline(C(10, 8, 14));
            glow.Rect(bx, by, bulb, bulb, bulbCol);
            glow.Rect(bx + bulb / 3, by + bulb / 3, Mathf.Max(1, bulb / 3), Mathf.Max(1, bulb / 3), C(255, 255, 240));
            glow.Set(Mathf.RoundToInt(eye.x), Mathf.RoundToInt(eye.y), C(255, 230, 160));
            return c;
        }
    }
}
