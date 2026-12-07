using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// <summary>
    /// Cá Đảo Băng: loài thật vùng cực / Bắc Âu (nhiều loài trong Sách Đỏ IUCN) + quái vật thần thoại Bắc Âu.
    /// Hồ băng · Vịnh Băng · Biển Tuyết · Vực Giá.
    /// </summary>
    public static partial class FishArt
    {
        // =====================================================================
        //  HỒ BĂNG (nước ngọt)
        // =====================================================================
        /// Cá hồi Bắc Cực (Salvelinus alpinus): lưng ô liu, bụng đỏ cam, đốm hồng, mép vây trắng.
        public static PixelCanvas ArcticChar(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.25f, 0.26f, 0.24f, 0.1f, C(52, 82, 76), C(120, 136, 120), C(230, 96, 70), C(206, 84, 64), Tail.Forked, 0.4f, 0.58f, 0.12f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            for (int i = 4; i < s.L - 5; i += Mathf.Max(3, s.L / 9))
                c.Set(x0 + i, Mathf.RoundToInt(cy - up[i] * 0.35f) + ((i / 3) % 2) * 2, C(250, 172, 150));
            int va = Mathf.RoundToInt(s.L * 0.4f);
            c.Set(x0 + va, Mathf.RoundToInt(cy + dn[va]) + 1, C(250, 250, 250));
            EyeAt(c, s, x0, cy, 0.13f);
            Finish(c);
            return c;
        }

        /// Cá trắng hồ (Coregonus): bạc trong, miệng nhỏ, vây mỡ.
        public static PixelCanvas Whitefish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.24f, 0.26f, 0.26f, 0.1f, C(88, 114, 138), C(188, 202, 214), C(238, 242, 246), C(150, 170, 188), Tail.Forked, 0.42f, 0.56f, 0.16f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            int ad = Mathf.RoundToInt(s.L * 0.16f);
            c.Rect(x0 + ad, Mathf.RoundToInt(cy - up[ad]) - 2, 2, 2, s.fin);                 // vây mỡ
            for (int i = s.L / 5; i < s.L - 4; i += 2) c.Set(x0 + i, cy - 1, C(226, 234, 242));
            EyeAt(c, s, x0, cy, 0.11f);
            Finish(c);
            return c;
        }

        /// Cá rô châu Âu (Perca fluviatilis): sọc đứng đậm, vây lưng gai, vây bụng cam.
        public static PixelCanvas Perch(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.32f, 0.24f, 0.24f, 0.16f, C(62, 92, 44), C(172, 168, 78), C(234, 228, 198), C(214, 92, 48), Tail.Forked, 0.25f, 0.72f, 0.14f, 0.6f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            Color32 bar = C(38, 58, 30);
            for (int k = 1; k <= 5; k++)
            {
                int i = Mathf.RoundToInt(s.L * (0.14f + k * 0.12f));
                if (i >= s.L - 3) break;
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + dn[i] * 0.25f; y++) { c.Set(x0 + i, y, bar); if (s.L > 30) c.Set(x0 + i + 1, y, bar); }
            }
            // gai vây lưng
            for (int i = Mathf.RoundToInt(s.L * 0.45f); i < s.L * 0.72f; i += 2)
                c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]) - s.finH - 1, C(60, 50, 40));
            EyeAt(c, s, x0, cy, 0.12f, 0.15f);
            Finish(c);
            return c;
        }

        /// Cá chó phương Bắc (Esox lucius): thân dài, mõm mỏ vịt, đốm hạt đậu, vây lưng lùi sát đuôi.
        public static PixelCanvas Pike(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.16f, 0.18f, 0.18f, 0.1f, C(46, 76, 44), C(108, 138, 70), C(226, 224, 186), C(140, 118, 60), Tail.Forked, 0.08f, 0.22f, 0.05f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            for (int i = 3; i < s.L - 6; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + dn[i] * 0.4f; y++)
                    if (Noise.Hash((x0 + i) / 2, y, 91) > 0.82f) c.Set(x0 + i, y, C(200, 210, 140));
            c.Line(x0 + s.L - Mathf.Max(3, s.L / 7), cy + 1, x0 + s.L - 1, cy + 1, C(40, 50, 30));        // miệng dài
            EyeAt(c, s, x0, cy, 0.14f, 0.28f);
            Finish(c);
            return c;
        }

        /// Cá hồi Taimen (Hucho taimen – có trong Sách Đỏ): cá hồi khổng lồ Siberia, đốm chữ X, đuôi đỏ.
        public static PixelCanvas Taimen(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.22f, 0.24f, 0.24f, 0.1f, C(70, 64, 74), C(150, 112, 100), C(222, 204, 192), C(180, 70, 58), Tail.Forked, 0.42f, 0.56f, 0.12f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            Color32 dot = C(40, 34, 40);
            for (int i = 4; i < s.L - 5; i += Mathf.Max(3, s.L / 12))
                for (int k = 0; k < 2; k++)
                {
                    int y = Mathf.RoundToInt(cy - up[i] * (0.7f - k * 0.4f)) + 1, x = x0 + i + k;
                    c.Set(x, y, dot); if (s.L > 40) { c.Set(x - 1, y - 1, dot); c.Set(x + 1, y + 1, dot); }
                }
            EyeAt(c, s, x0, cy, 0.12f);
            Finish(c);
            return c;
        }

        /// Nøkken – thủy linh hồ phương Bắc (truyền thuyết Na Uy): cá trắng bạc, bờm như bờm ngựa, mắt xanh phát sáng.
        public static PixelCanvas Nokken(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.2f, 0.22f, 0.3f, 0.12f, C(150, 198, 214), C(196, 230, 236), C(232, 246, 248), C(120, 214, 220), Tail.Round, 0.1f, 0.9f, 0.2f, 0.55f);
            s.padRight = 2;
            var c = Body(s, out int x0, out int cy, out var up, out _);
            glow = new PixelCanvas(c.W, c.H);
            // bờm gợn sóng dọc cổ
            Color32 mane = C(180, 255, 240), maneSh = C(110, 200, 210);
            for (int i = Mathf.RoundToInt(s.L * 0.45f); i < s.L - 3; i += 2)
            {
                int y = Mathf.RoundToInt(cy - up[i]);
                int len = 2 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(i * 0.7f)) * s.finH * 1.2f);
                for (int k = 1; k <= len; k++)
                {
                    int x = x0 + i - k / 2;
                    if (y - k < 0) break;
                    c.Set(x, y - k, k % 2 == 0 ? mane : maneSh);
                    if (k % 2 == 0) glow.Set(x, y - k, C(160, 255, 236, 150));
                }
            }
            // vệt sáng mờ dọc thân
            for (int i = 4; i < s.L - 4; i += 4) { c.Set(x0 + i, cy, C(210, 255, 248)); glow.Set(x0 + i, cy, C(150, 255, 230, 140)); }
            int ex = x0 + s.L - Mathf.Max(3, s.L / 9), ey = cy - Mathf.Max(1, s.H / 6);
            c.Rect(ex - 1, ey, 2, 2, C(150, 255, 200)); glow.Rect(ex - 1, ey, 2, 2, C(150, 255, 200));
            Finish(c);
            return c;
        }

        // =====================================================================
        //  VỊNH BĂNG (ven bờ Bắc Cực)
        // =====================================================================
        /// Cá tuyết Bắc Cực (Boreogadus saida): ba vây lưng, râu cằm, lốm đốm nâu.
        public static PixelCanvas ArcticCod(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.24f, 0.22f, 0.22f, 0.12f, C(112, 100, 78), C(186, 176, 152), C(236, 232, 222), C(140, 124, 98), Tail.Forked, 0.3f, 0.42f, 0.16f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            // thêm 2 vây lưng nhỏ (cá tuyết có 3 vây lưng)
            foreach (float f in new[] { 0.52f, 0.68f })
            {
                int a = Mathf.RoundToInt(s.L * f), b = Mathf.Min(s.L - 1, a + Mathf.Max(3, s.L / 9));
                c.Poly(s.fin, new Vector2(x0 + a, cy - up[a] + 1), new Vector2(x0 + b, cy - up[b] + 1), new Vector2(x0 + a + 1, cy - up[a] - s.finH));
            }
            for (int i = 3; i < s.L - 4; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy; y++)
                    if (Noise.Hash(x0 + i, y, 92) > 0.86f) c.Set(x0 + i, y, C(92, 80, 62));
            int cx = x0 + s.L - Mathf.Max(3, s.L / 8);
            c.Line(cx, Mathf.RoundToInt(cy + dn[cx - x0]), cx - 1, Mathf.RoundToInt(cy + dn[cx - x0]) + 2, C(200, 186, 150));   // râu cằm
            EyeAt(c, s, x0, cy, 0.12f, 0.15f);
            Finish(c);
            return c;
        }

        /// Cá trứng (Mallotus villosus): nhỏ, thon, lưng xanh ô liu, sọc bạc.
        public static PixelCanvas Capelin(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.17f, 0.24f, 0.22f, 0.08f, C(56, 108, 92), C(196, 208, 206), C(240, 244, 244), C(120, 160, 150), Tail.Forked, 0.45f, 0.55f, 0.08f);
            s.stripe = C(222, 232, 234);
            var c = Body(s, out int x0, out int cy, out _, out _);
            EyeAt(c, s, x0, cy, 0.1f);
            Finish(c);
            return c;
        }

        /// Cá rô đỏ Na Uy (Sebastes norvegicus – có trong Sách Đỏ): đỏ cam rực, mắt to, vây lưng gai.
        public static PixelCanvas Redfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.36f, 0.22f, 0.24f, 0.2f, C(196, 56, 40), C(232, 106, 66), C(248, 170, 120), C(214, 72, 48), Tail.Crescent, 0.25f, 0.75f, 0.2f, 0.6f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            for (int i = Mathf.RoundToInt(s.L * 0.42f); i < s.L * 0.75f; i += 2)
            {
                int y = Mathf.RoundToInt(cy - up[i]) - s.finH;
                c.Set(x0 + i, y - 1, C(250, 210, 170));
            }
            int gx = x0 + Mathf.RoundToInt(s.L * 0.72f);
            c.Rect(gx - 1, cy - 2, 2, 2, C(140, 30, 30));
            EyeAt(c, s, x0, cy, 0.14f, 0.18f, EyeSize(s.L) + 1);
            Finish(c);
            return c;
        }

        /// Cá sói Đại Tây Dương (Anarhichas lupus): thân dài xám xanh, sọc đậm, nanh chĩa ra ngoài.
        public static PixelCanvas Wolffish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.2f, 0.16f, 0.16f, 0.08f, C(84, 96, 110), C(126, 138, 150), C(176, 182, 190), C(96, 108, 122), Tail.Round, 0.05f, 0.92f, 0.24f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            Color32 band = C(54, 62, 76);
            for (int k = 1; k < 8; k++)
            {
                int i = Mathf.RoundToInt(s.L * k / 8.5f);
                if (i >= s.L - 4) break;
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + 1; y++) if (Noise.Hash(i, y, 93) > 0.2f) c.Set(x0 + i, y, band);
            }
            Fangs(c, x0 + s.L - 4, x0 + s.L, cy, Mathf.Max(2, s.L / 22));
            EyeAt(c, s, x0, cy, 0.12f, 0.24f);
            Finish(c);
            return c;
        }

        /// Cá bơn lưỡi ngựa Đại Tây Dương (Hippoglossus hippoglossus – Sách Đỏ): cá dẹt khổng lồ, hai mắt cùng một bên.
        public static PixelCanvas Halibut(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.42f, 0.2f, 0.3f, 0.06f, C(70, 66, 52), C(96, 90, 70), C(214, 210, 198), C(86, 82, 64), Tail.Crescent, 0.08f, 0.92f, 0.25f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            for (int i = 2; i < s.L - 3; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy; y++)
                    if (Noise.Hash((x0 + i) / 2, y / 2, 94) > 0.8f) c.Set(x0 + i, y, C(54, 50, 40));
            EyeAt(c, s, x0, cy, 0.12f, 0.36f);
            EyeAt(c, s, x0, cy, 0.2f, 0.22f);
            Finish(c);
            return c;
        }

        /// Hafgufa – thủy quái Bắc Âu to như hòn đảo: lưng phủ đá, tuyết và cả một cây thông nhỏ.
        public static PixelCanvas Hafgufa(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.3f, 0.16f, 0.26f, 0.06f, C(62, 72, 86), C(96, 108, 124), C(170, 176, 190), C(70, 80, 96), Tail.Crescent, 0.3f, 0.6f, 0.25f, 0.55f);
            s.finH += Mathf.Max(3, L / 14);           // chừa chỗ cho "hòn đảo" trên lưng
            var c = Body(s, out int x0, out int cy, out var up, out _);
            glow = new PixelCanvas(c.W, c.H);
            Color32 rock = C(112, 108, 122), rockSh = C(80, 78, 92), snow = C(236, 244, 252);
            for (int i = Mathf.RoundToInt(s.L * 0.22f); i < s.L * 0.8f; i++)
            {
                int top = Mathf.RoundToInt(cy - up[i]);
                int hgt = 1 + Mathf.RoundToInt(Mathf.Abs(Mathf.Sin(i * 0.23f)) * Mathf.Max(2, s.L / 22f));
                for (int k = 1; k <= hgt; k++) if (top - k >= 0) c.Set(x0 + i, top - k, k == hgt ? snow : (k == 1 ? rockSh : rock));
            }
            // cây thông tí hon trên lưng
            int px = x0 + Mathf.RoundToInt(s.L * 0.52f), py = Mathf.RoundToInt(cy - up[Mathf.RoundToInt(s.L * 0.52f)]) - 2;
            int ph = Mathf.Max(3, s.L / 16);
            for (int k = 0; k < ph; k++) for (int dx = -k / 2; dx <= k / 2; dx++) if (py - ph + k >= 0) c.Set(px + dx, py - ph + k, k % 3 == 0 ? snow : C(30, 70, 56));
            // hà bám + miệng lớn
            for (int i = 3; i < s.L - 3; i += 3) if (Noise.Hash(i, 1, 95) > 0.5f) c.Set(x0 + i, cy + 1 + (i % 4), C(200, 204, 214));
            c.Line(x0 + s.L - Mathf.Max(4, s.L / 6), cy + 2, x0 + s.L - 1, cy + 1, C(30, 34, 44));
            int ex = x0 + s.L - Mathf.Max(4, s.L / 9), ey = cy - 1;
            c.Set(ex, ey, C(255, 196, 90)); glow.Set(ex, ey, C(255, 196, 90));
            Finish(c);
            return c;
        }

        // =====================================================================
        //  BIỂN TUYẾT (biển mở vùng cực)
        // =====================================================================
        /// Cá băng Nam Cực (Chaenocephalus aceratus): máu trắng không hồng cầu, thân trong mờ, mõm dẹt như cá sấu.
        public static PixelCanvas Icefish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.2f, 0.2f, 0.2f, 0.12f, C(170, 196, 210), C(212, 228, 236), C(240, 246, 250), C(190, 210, 224), Tail.Round, 0.35f, 0.62f, 0.04f, 0.55f);
            s.padRight = Mathf.Max(2, L / 8);
            var c = Body(s, out int x0, out int cy, out _, out _);
            int nx = x0 + s.L - 2;
            c.Rect(nx, cy - 1, s.padRight, 3, s.side);
            c.Rect(nx, cy - 1, s.padRight, 1, s.back);
            c.Line(nx - 2, cy + 1, nx + s.padRight - 1, cy + 1, C(150, 170, 190));
            for (int i = 3; i < s.L - 4; i += 2) c.Set(x0 + i, cy, C(190, 210, 228));          // xương sống thấp thoáng
            EyeAt(c, s, x0, cy, 0.14f, 0.18f, EyeSize(s.L) + 1);
            Finish(c);
            return c;
        }

        /// Cá bạc Nam Cực (Pleuragramma antarctica): bạc xanh, đàn đông, thức ăn của cả vùng cực.
        public static PixelCanvas Silverfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.18f, 0.24f, 0.22f, 0.08f, C(110, 140, 170), C(206, 216, 228), C(240, 244, 248), C(160, 180, 200), Tail.Forked, 0.4f, 0.6f, 0.1f);
            s.stripe = C(236, 240, 248);
            var c = Body(s, out int x0, out int cy, out _, out _);
            EyeAt(c, s, x0, cy, 0.11f, 0.12f, EyeSize(s.L) + 1);
            Finish(c);
            return c;
        }

        /// Cá chình băng (Lycodes – cá mút đá): thân dài như lươn, khoang nhạt trên lưng nâu.
        public static PixelCanvas Eelpout(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.15f, 0.1f, 0.12f, 0.08f, C(104, 80, 62), C(146, 118, 92), C(206, 190, 166), C(124, 98, 76), Tail.Round, 0.04f, 0.96f, 0.2f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            for (int k = 1; k < 8; k++)
            {
                int i = Mathf.RoundToInt(s.L * k / 8.5f);
                if (i >= s.L - 4) break;
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy; y++) c.Set(x0 + i, y, C(184, 160, 128));
            }
            EyeAt(c, s, x0, cy, 0.08f, 0.2f);
            Finish(c);
            return c;
        }

        /// Cá chuột Bắc Cực (Chimaera monstrosa): đầu to, mắt xanh lấp lánh, gai vây lưng cao, đuôi roi dài.
        public static PixelCanvas Chimaera(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.26f, 0.45f, 0.05f, 0.2f, C(118, 118, 136), C(176, 170, 182), C(222, 216, 216), C(140, 136, 152), Tail.Round, 0.55f, 0.78f, 0.32f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            int sp = Mathf.RoundToInt(s.L * 0.8f);
            c.Line(x0 + sp, Mathf.RoundToInt(cy - up[sp]), x0 + sp - 2, Mathf.RoundToInt(cy - up[sp]) - s.finH - 2, C(230, 226, 220));
            for (int i = 3; i < s.L - 3; i += 3) c.Set(x0 + i, cy - 1 + (i % 2), C(176, 226, 214));     // ánh óng
            int ex = x0 + s.L - Mathf.Max(3, Mathf.RoundToInt(s.L * 0.16f)), ey = cy - Mathf.Max(1, s.H / 6);
            int r = EyeSize(s.L) + 1;
            c.Rect(ex - r + 1, ey - r + 1, r, r, C(90, 210, 170));
            c.Set(ex, ey, C(16, 30, 30));
            Finish(c);
            return c;
        }

        /// Cá răng Nam Cực (Dissostichus mawsoni): "cá tuyết khổng lồ" Nam Cực, sống hơn 40 năm, có chất chống đông trong máu.
        public static PixelCanvas Toothfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.24f, 0.2f, 0.22f, 0.1f, C(64, 62, 72), C(104, 100, 110), C(172, 168, 174), C(80, 78, 90), Tail.Round, 0.3f, 0.7f, 0.2f, 0.6f);
            var c = Body(s, out int x0, out int cy, out var up, out _);
            for (int i = 2; i < s.L - 3; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy; y++)
                    if (Noise.Hash((x0 + i) / 2, y / 2, 96) > 0.84f) c.Set(x0 + i, y, C(46, 44, 54));
            Fangs(c, x0 + s.L - 4, x0 + s.L - 1, cy + 1, 1);
            EyeAt(c, s, x0, cy, 0.13f, 0.16f);
            Finish(c);
            return c;
        }

        /// Kraken – quái vật biển Na Uy: mực khổng lồ xanh thẫm, mắt vàng rực.
        public static PixelCanvas Kraken(int L, out PixelCanvas glow) =>
            SquidLike(L, C(44, 82, 92), C(70, 120, 128), C(28, 54, 64), C(16, 34, 44), C(56, 100, 108), false, 1.8f, C(255, 206, 90), out glow);

        // =====================================================================
        //  VỰC GIÁ (đáy biển cực)
        // =====================================================================
        /// Sứa bờm sư tử (Cyanea capillata): sứa lớn nhất thế giới, chuông đỏ cam, xúc tu dài hàng chục mét.
        public static PixelCanvas LionsMane(int L, out PixelCanvas glow) =>
            JellyLike(L, C(206, 92, 40, 230), C(250, 168, 90, 236), C(170, 56, 30), C(240, 170, 100, 190), 6, 1.6f, false, out glow);

        /// Cá đèn Nam Cực (Electrona antarctica): nhỏ, xanh đen, hai hàng đốm phát sáng xanh lơ.
        public static PixelCanvas IceLanternfish(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.24f, 0.24f, 0.24f, 0.1f, C(24, 34, 60), C(46, 64, 100), C(80, 100, 140), C(36, 50, 80), Tail.Forked, 0.42f, 0.56f, 0.14f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            Photophores(c, glow, x0, cy, dn, s.L, C(120, 230, 255), 2);
            Photophores(c, glow, x0, cy, dn, s.L, C(160, 255, 255), 3, 0.3f);
            EyeAt(c, s, x0, cy, 0.12f, 0.14f, EyeSize(s.L) + 1);
            Finish(c);
            return c;
        }

        /// Cá rồng băng (Bathydraco): thân thon đen, mõm dài nhọn, mắt to nhìn trong bóng tối.
        public static PixelCanvas IceDragonfish(int L, out PixelCanvas glow)
        {
            glow = null;
            var s = Look(L, 0.13f, 0.14f, 0.14f, 0.06f, C(40, 44, 58), C(70, 74, 92), C(110, 114, 130), C(60, 64, 80), Tail.Round, 0.4f, 0.75f, 0.04f, 0.5f);
            s.padRight = Mathf.Max(2, L / 9);
            var c = Body(s, out int x0, out int cy, out _, out _);
            int nx = x0 + s.L - 2;
            c.Rect(nx, cy - 1, s.padRight, 2, s.side);
            c.Rect(nx, cy - 1, s.padRight, 1, s.back);
            EyeAt(c, s, x0, cy, 0.12f, 0.22f, EyeSize(s.L) + 1);
            Finish(c);
            return c;
        }

        /// Bạch tuộc Turquet (Pareledone turqueti): bạch tuộc Nam Cực, da tím nâu sần sùi.
        public static PixelCanvas IceOctopus(int L, out PixelCanvas glow) =>
            SquidLike(L, C(150, 96, 112), C(192, 138, 148), C(110, 64, 80), C(86, 48, 62), C(160, 104, 120), false, 1.0f, null, out glow);

        /// Mực khổng lồ Nam Cực (Mesonychoteuthis): nặng nhất trong các loài mực, mắt to nhất giới động vật.
        public static PixelCanvas ColossalSquid(int L, out PixelCanvas glow) =>
            SquidLike(L, C(170, 60, 56), C(214, 110, 96), C(120, 38, 40), C(90, 26, 30), C(180, 70, 64), false, 1.2f, C(120, 210, 255), out glow);

        /// Jörmungandr – Rắn Thế Giới quấn quanh Midgard: vảy xanh rêu viền vàng, chữ rune phát sáng.
        public static PixelCanvas Jormungandr(int L, out PixelCanvas glow)
        {
            var s = Look(L, 0.11f, 0.1f, 0.12f, 0.06f, C(30, 72, 52), C(54, 110, 70), C(170, 170, 96), C(200, 170, 70), Tail.Round, 0.04f, 0.96f, 0.08f, 0.5f);
            var c = Body(s, out int x0, out int cy, out var up, out var dn);
            glow = new PixelCanvas(c.W, c.H);
            // vảy hình thoi
            for (int i = 3; i < s.L - 3; i++)
                for (int y = Mathf.RoundToInt(cy - up[i]) + 1; y < cy + dn[i]; y++)
                    if (((x0 + i) + y * 2) % 5 == 0) c.Set(x0 + i, y, C(86, 150, 90));
            // sống lưng vàng
            for (int i = 2; i < s.L - 2; i++) c.Set(x0 + i, Mathf.RoundToInt(cy - up[i]), C(220, 184, 80));
            // chữ rune phát sáng
            for (int i = 8; i < s.L - 8; i += 9)
            {
                int x = x0 + i, y = cy - 1;
                Color32 r = C(120, 255, 220);
                c.Set(x, y - 1, r); c.Set(x, y, r); c.Set(x, y + 1, r); c.Set(x + 1, y - 1, r);
                glow.Set(x, y - 1, r); glow.Set(x, y, r); glow.Set(x, y + 1, r); glow.Set(x + 1, y - 1, r);
            }
            // sừng + nanh + mắt vàng
            int hx = x0 + s.L - Mathf.Max(4, s.L / 14);
            c.Line(hx, Mathf.RoundToInt(cy - up[hx - x0]), hx - 4, Mathf.RoundToInt(cy - up[hx - x0]) - 4, C(236, 226, 190));
            Fangs(c, x0 + s.L - 4, x0 + s.L - 1, cy + 1, 2);
            int ex = x0 + s.L - Mathf.Max(3, s.L / 20), ey = cy - 1;
            c.Rect(ex - 1, ey, 2, 1, C(255, 210, 60)); glow.Rect(ex - 1, ey, 2, 1, C(255, 210, 60));
            Finish(c);
            return c;
        }

        // =====================================================================
        //  THÚ SĂN BẰNG LAO Ở BIỂN BĂNG (nhìn ngang – album / balo)
        // =====================================================================
        /// Cá voi sát thủ: dùng chung hình nhìn ngang với cảnh nhảy vọt (BeachArt.OrcaSideColor).
        public static PixelCanvas Orca(int L, out PixelCanvas glow)
        {
            glow = null;
            float k = L / 85f;
            int W = L + 6, H = Mathf.RoundToInt(45 * k) + 6;
            float ox = 3 + 45 * k, oy = 3 + 30 * k;
            var c = new PixelCanvas(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var col = BeachArt.OrcaSideColor((x + 0.5f - ox) / k, (y + 0.5f - oy) / k);
                    if (col.a > 0) c.Set(x, y, col);
                }
            Finish(c);
            return c;
        }

        /// Hải cẩu báo: đầu to dẹt như bò sát, miệng dài, thân thuôn lốm đốm, bụng nhạt.
        public static PixelCanvas LeopardSeal(int L, out PixelCanvas glow)
        {
            glow = null;
            float k = L / 50f;
            int W = L + 6, H = Mathf.RoundToInt(20 * k) + 6;
            float ox = 3 + 27 * k, oy = 3 + 9 * k;
            var c = new PixelCanvas(W, H);
            Color32 g = C(110, 118, 132), gl = C(146, 154, 168), gd = C(80, 86, 100), sp = C(46, 50, 62), bel = C(204, 208, 216);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f - ox) / k, v = (y + 0.5f - oy) / k;
                    float bx = (u + 4f) / 16f, by = v / 6.6f;
                    float hx = (u - 15f) / 8f, hy = (v + 0.8f) / 4.6f;
                    bool body = bx * bx + by * by < 1f, head = hx * hx + hy * hy < 1f;
                    bool hind = u < -18f && u > -27f && Mathf.Abs(v) < 0.8f + (-18f - u) * 0.45f;
                    float fx = u - 3f + (v - 5f) * 0.6f, fy = v - 7f;
                    bool fore = fx * fx / 16f + fy * fy / 4f < 1f;
                    if (!(body || head || hind || fore)) continue;
                    Color32 col;
                    if (fore || hind) col = gd;
                    else
                    {
                        float vv = head ? hy : by;
                        col = vv < -0.45f ? gl : vv > 0.35f ? bel : g;
                        if (vv < 0.3f && Noise.Hash(x / Mathf.Max(1, Mathf.RoundToInt(2 * k)), y / Mathf.Max(1, Mathf.RoundToInt(2 * k)), 140) > 0.76f) col = sp;
                    }
                    c.Set(x, y, col);
                }
            // miệng dài + mắt
            int mx0 = Mathf.RoundToInt(ox + 12 * k), mx1 = Mathf.RoundToInt(ox + 22.5f * k), my = Mathf.RoundToInt(oy + 1.2f * k);
            c.Line(mx0, my, mx1, my - 1, C(60, 44, 50));
            c.Set(Mathf.RoundToInt(ox + 16 * k), Mathf.RoundToInt(oy - 2.2f * k), C(12, 12, 18));
            Finish(c);
            return c;
        }

        /// Sứa: chuông + n xúc tu gợn sóng, tentLen dài ngắn.
        static PixelCanvas JellyLike(int L, Color32 bell, Color32 bellHi, Color32 rim, Color32 tent, int tents, float tentLen, bool glowRim, out PixelCanvas glow)
        {
            int W = Mathf.Max(12, Mathf.RoundToInt(L * 0.8f)), H = Mathf.Max(14, Mathf.RoundToInt(L * (0.5f + 0.5f * tentLen)));
            var c = new PixelCanvas(W, H);
            glow = glowRim ? new PixelCanvas(W, H) : null;
            float cx = W / 2f, r = W * 0.42f, by = r * 0.9f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f - cx) / r, dy = (y + 0.5f - by) / (r * 0.85f);
                    if (dy > 0.1f || dx * dx + dy * dy > 1f) continue;
                    c.Set(x, y, dy < -0.6f ? bellHi : bell);
                }
            int rimY = Mathf.RoundToInt(by + r * 0.08f);
            for (int x = Mathf.RoundToInt(cx - r); x <= Mathf.RoundToInt(cx + r); x++)
            {
                c.Set(x, rimY, rim);
                if (glow != null && x % 2 == 0) glow.Set(x, rimY, rim);
            }
            for (int k = 0; k < tents; k++)
            {
                float tx = cx - r * 0.85f + k * (r * 1.7f / Mathf.Max(1, tents - 1));
                for (int y = rimY + 1; y < H - 1; y++)
                {
                    int x = Mathf.RoundToInt(tx + Mathf.Sin(y * 0.5f + k * 1.3f) * 1.4f);
                    c.Set(x, y, tent);
                }
            }
            c.Outline(C(110, 30, 26, 200));
            return c;
        }
    }
}
