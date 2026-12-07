using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Thú săn mồi biển băng (độ nguy hiểm tăng dần): 0 hải cẩu báo (Vịnh Băng / Biển Tuyết) · 1 cá mập Greenland · 2 cá voi sát thủ (orca).
    /// Thân nhìn từ trên vẽ theo hàm "sơn" (toạ độ thân lx dọc về mũi, ly ngang, đơn vị = px ở kích thước thật),
    /// xoay ra 8 hướng: bơi chìm (nhuộm màu nước), xác nổi bụng (màu thật). Thêm phần nhô mặt nước, cú tấn công, orca nhảy vọt,
    /// hải cẩu nằm phơi trên tảng băng. Orca dài ~81 px ≈ 3/4 tàu cá lớn (108 px).
    /// </summary>
    public static partial class BeachArt
    {
        public const int IceBeastSeal = 0, IceBeastGreenland = 1, IceBeastOrca = 2;
        public delegate Color32 TopPaint(float lx, float ly, float sway, bool bellyUp);

        static readonly Color32 None = C(0, 0, 0, 0);
        static readonly Color32 WaterTint = C(20, 62, 96);

        public static int IceBeastCanvas(int kind) => kind == IceBeastOrca ? 94 : kind == IceBeastGreenland ? 78 : 58;
        static TopPaint IceBeastPaint(int kind) => kind == IceBeastOrca ? (TopPaint)OrcaTop : kind == IceBeastGreenland ? (TopPaint)GreenlandTop : SealTop;

        /// Bơi dưới nước: [8 hướng, 2 khung quẫy] – màu thật nhuộm nước, hơi trong.
        public static Sprite[,] IceBeastSwim(int kind) => TopViewSet(IceBeastCanvas(kind), IceBeastPaint(kind), true, false, 2);

        /// Xác nổi bụng (lit): [8 hướng].
        public static Sprite[] IceBeastCarcass(int kind)
        {
            var set = TopViewSet(IceBeastCanvas(kind), IceBeastPaint(kind), false, true, 1);
            var r = new Sprite[8];
            for (int d = 0; d < 8; d++) r[d] = set[d, 0];
            return r;
        }

        public static PixelCanvas IceBeastTopCanvas(int kind, int dir, bool submerged, bool bellyUp, float sway = 0f) =>
            TopViewCanvas(IceBeastCanvas(kind), IceBeastPaint(kind), dir, sway, submerged, bellyUp);

        static Sprite[,] TopViewSet(int S, TopPaint paint, bool submerged, bool bellyUp, int frames)
        {
            var r = new Sprite[8, frames];
            for (int d = 0; d < 8; d++)
                for (int f = 0; f < frames; f++)
                    r[d, f] = TopViewCanvas(S, paint, d, frames == 1 ? 0f : (f == 0 ? 1f : -1f), submerged, bellyUp).ToSprite(S / 2f, S / 2f);
            return r;
        }

        static PixelCanvas TopViewCanvas(int S, TopPaint paint, int d, float sway, bool submerged, bool bellyUp)
        {
            float ang = BoatAngle(d) * Mathf.Deg2Rad, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            var c = new PixelCanvas(S, S);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                    var col = paint(dx * ca + dy * sa, -dx * sa + dy * ca, sway, bellyUp);
                    if (col.a == 0) continue;
                    if (submerged)
                    {
                        col = Lerp(col, WaterTint, 0.42f);
                        col.a = 214;
                    }
                    c.Set(x, y, col);
                }
            c.Outline(submerged ? C(8, 28, 48, 170) : C(12, 14, 22));
            return c;
        }

        static Color32 Shade(Color32 baseC, float ly, float half, Color32 lit, Color32 dark)
        {
            float u = ly / Mathf.Max(0.5f, half);
            return u < -0.45f ? lit : u > 0.55f ? dark : baseC;
        }

        // =====================================================================
        //  ORCA (nhìn từ trên): mũi +38 · gốc đuôi −31 · vây đuôi ngang tới −43
        // =====================================================================
        static float OrcaHalf(float lx)
        {
            if (lx > 38f || lx < -31.5f) return -1f;
            if (lx > 10f) return 11f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((lx - 10f) / 28.5f, 2f)));
            if (lx > -6f) return 11f;
            return Mathf.Lerp(11f, 2.6f, Mathf.Pow((-6f - lx) / 25.5f, 1.1f));
        }

        static Color32 OrcaTop(float lx, float ly, float sway, bool belly)
        {
            if (lx < -12f) ly -= (lx + 12f) * (lx + 12f) * 0.0045f * sway;      // quẫy đuôi
            float ay = Mathf.Abs(ly), w = OrcaHalf(lx);
            Color32 black = C(22, 24, 32), blackLit = C(48, 52, 68), blackSh = C(12, 13, 20), white = C(236, 240, 246), whiteSh = C(196, 204, 216);
            // vây đuôi nằm ngang (thấy rõ từ trên), khía giữa
            if (lx <= -30f && lx > -43.5f)
            {
                float span = 3f + (-30f - lx) * 0.82f;
                bool notch = ay < 2.4f && lx < -39f;
                bool trail = lx < -43.5f + (ay > 6f ? (ay - 6f) * 0.35f : 0f);
                if (ay <= span && !notch && !trail)
                {
                    if (belly) return ay < span - 2f && lx > -41f ? whiteSh : black;
                    return ly < 0 ? blackLit : black;
                }
            }
            // vây ngực mái chèo
            if (ay > w - 1f && lx > 6f && lx < 26f)
            {
                float px = lx - 16f + (ay - 14f) * 0.55f, py = ay - 15.5f;
                if ((px / 5.5f) * (px / 5.5f) + (py / 4f) * (py / 4f) < 1f) return belly ? black : (ly < 0 ? blackLit : black);
            }
            if (w < 0f || ay > w) return None;
            float u = ay / w;
            if (belly)
            {
                // bụng: cằm trắng, mảng bụng trắng thon dần, hai lưỡi trắng ở hông sau
                bool chin = lx > 18f && u < 0.78f;
                bool mid = lx > -10f && lx <= 18f && u < 0.58f - Mathf.Max(0f, -lx) * 0.02f;
                bool flank = lx < -8f && lx > -26f && u > 0.3f && u < 0.92f && Mathf.Abs(u - 0.62f) < 0.3f - (-8f - lx) * 0.01f;
                if (chin || mid || flank) return u > 0.5f ? whiteSh : white;
                return Shade(black, ly, w, blackLit, blackSh);
            }
            // lưng: vây lưng (sọc đen giữa + bóng đổ), mảng yên ngựa xám, mảng trắng mắt hai bên đầu, lỗ thở
            if (lx > -1f && lx < 9f && ay < 1.3f) return C(8, 8, 14);
            if (lx > -1f && lx < 9f && ly > 1.3f && ly < 3f) return blackSh;
            float sx = (lx + 8f) / 8.5f, sy = ay / 6f;
            if (sx * sx + sy * sy < 1f) return ly < 0 ? C(150, 156, 172) : C(122, 128, 146);
            float ex = (lx - 23f) / 7f, ey = (ay - (w - 2.4f)) / 2.4f;
            if (ex * ex + ey * ey < 1f && u > 0.55f) return ly < 0 ? white : whiteSh;
            if (lx > 26f && lx < 28.5f && ay < 1.2f) return C(70, 74, 90);
            return Shade(black, ly, w, blackLit, blackSh);
        }

        // =====================================================================
        //  CÁ MẬP GREENLAND (nhìn từ trên): mập, mõm tù, da nâu xám lốm đốm, ký sinh trắng ở mắt
        // =====================================================================
        static float GreenlandHalf(float lx)
        {
            if (lx > 28f || lx < -30.5f) return -1f;
            if (lx > 14f) return 9f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((lx - 14f) / 14f, 2f)));
            if (lx > -12f) return 9f;
            return Mathf.Lerp(9f, 2.4f, (-12f - lx) / 18.5f);
        }

        static Color32 GreenlandTop(float lx, float ly, float sway, bool belly)
        {
            if (lx < -10f) ly -= (lx + 10f) * (lx + 10f) * 0.005f * sway;
            float ay = Mathf.Abs(ly), w = GreenlandHalf(lx);
            Color32 baseC = C(80, 78, 76), lit = C(102, 100, 96), dark = C(58, 56, 56), spot = C(52, 50, 52);
            // đuôi lệch thuỳ (nhìn trên: mái chèo hẹp)
            if (lx <= -30f && lx > -40f && ay < 1.6f + (-30f - lx) * 0.28f && !(lx < -37f && ly > 0.5f)) return belly ? C(110, 108, 104) : (ly < 0 ? lit : baseC);
            // vây ngực nhỏ
            if (lx > 5f && lx < 13f && ay > w - 0.5f && ay < w + (13f - lx) * 0.6f) return belly ? C(110, 108, 104) : dark;
            if (w < 0f || ay > w) return None;
            if (belly)
            {
                if (lx > 19f && lx < 22f && ay < w * 0.6f) return C(70, 50, 54);           // miệng
                return Shade(C(124, 122, 118), ly, w, C(140, 138, 132), C(104, 102, 98));
            }
            // hai vây lưng nhỏ
            if (((lx > -3f && lx < 3f) || (lx > -16f && lx < -11f)) && ay < 1.2f) return C(46, 44, 46);
            // mắt nhỏ + ký sinh trắng lủng lẳng
            if (lx > 19.5f && lx < 21.5f && Mathf.Abs(ay - (w - 1.4f)) < 0.8f) return C(20, 20, 26);
            if (lx > 17.5f && lx < 19f && Mathf.Abs(ay - (w - 0.4f)) < 0.7f) return C(230, 226, 200);
            if (Noise.Hash(Mathf.FloorToInt(lx / 2f) + 50, Mathf.FloorToInt(ly / 2f) + 50, 131) > 0.8f) return spot;
            if (Noise.Hash(Mathf.FloorToInt(lx) + 50, Mathf.FloorToInt(ly) + 50, 132) > 0.97f) return C(126, 122, 114);   // sẹo
            return Shade(baseC, ly, w, lit, dark);
        }

        // =====================================================================
        //  HẢI CẨU BÁO (nhìn từ trên): đầu to như bò sát, thân thuôn, đốm đen, vây trước dài
        // =====================================================================
        static float SealHalf(float lx)
        {
            float body = 7.6f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((lx + 3f) / 15f, 2f)));
            float head = 5.4f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((lx - 15f) / 7.2f, 2f)));
            float neck = lx > 7f && lx < 12f ? 4.6f : 0f;
            float h = Mathf.Max(body, Mathf.Max(head, neck));
            return h <= 0.01f ? -1f : h;
        }

        static Color32 SealTop(float lx, float ly, float sway, bool belly)
        {
            if (lx < -8f) ly -= (lx + 8f) * (lx + 8f) * 0.008f * sway;
            float ay = Mathf.Abs(ly), w = SealHalf(lx);
            Color32 baseC = C(98, 106, 120), lit = C(132, 140, 154), dark = C(70, 76, 90), spot = C(46, 50, 62), pale = C(200, 204, 212);
            // vây sau xoè như đuôi cá
            if (lx < -16f && lx > -26f && ay < 1f + (-16f - lx) * 0.62f && ay > (-16f - lx) * 0.18f - 0.5f) return belly ? pale : (ly < 0 ? lit : dark);
            // vây trước dài chĩa ra sau
            {
                float t = Mathf.InverseLerp(7f, -5f, lx);
                if (lx < 7f && lx > -4f && Mathf.Abs(ay - Mathf.Lerp(6.5f, 11.5f, t)) < 2.4f - t * 0.8f) return belly ? pale : (ly < 0 ? lit : dark);
            }
            if (w < 0f || ay > w) return None;
            if (belly)
            {
                if (Noise.Hash(Mathf.FloorToInt(lx / 2f) + 40, Mathf.FloorToInt(ly / 2f) + 40, 133) > 0.82f) return C(120, 126, 138);
                return Shade(pale, ly, w, C(222, 226, 232), C(172, 178, 190));
            }
            if (lx > 16.5f && lx < 18.5f && Mathf.Abs(ay - 2.6f) < 0.9f) return C(14, 14, 20);          // mắt
            if (lx > 20.5f && ay < 1.2f) return C(64, 68, 80);                                           // mõm
            if (Noise.Hash(Mathf.FloorToInt(lx / 2f) + 40, Mathf.FloorToInt(ly / 2f) + 40, 134) > 0.76f && lx < 12f) return spot;
            return Shade(baseC, ly, w, lit, dark);
        }

        // =====================================================================
        //  PHẦN NHÔ KHỎI MẶT NƯỚC (lit) – vây orca cao vút, lưng cá mập Greenland, đầu hải cẩu
        // =====================================================================
        public static Sprite IceBeastSurface(int kind, bool facingRight)
        {
            PixelCanvas c;
            Color32 foam = C(220, 236, 244), foam2 = C(160, 206, 224);
            if (kind == IceBeastOrca)
            {
                c = new PixelCanvas(40, 32);
                int wl = 27;                                                    // mép nước
                // lưng đen nhô thành vòm
                for (int x = 3; x < 37; x++)
                {
                    float t = (x - 20f) / 17f;
                    int h = Mathf.RoundToInt(4.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
                    for (int y = wl - h; y < wl; y++) c.Set(x, y, y < wl - h + 1 ? C(56, 60, 76) : C(22, 24, 32));
                }
                // mảng yên ngựa xám sau vây (phía đuôi = bên trái khi nhìn sang phải)
                for (int x = 7; x < 16; x++) for (int y = wl - 4; y < wl - 1; y++) if (c.Opaque(x, y)) c.Set(x, y, y == wl - 4 ? C(170, 176, 190) : C(136, 142, 158));
                // vây lưng cao, mép trước cong lồi, đỉnh hơi ngả về sau
                int baseY = wl - 4, tipY = 1;
                for (int y = tipY; y <= baseY; y++)
                {
                    float t = (y - tipY) / (float)(baseY - tipY);                 // 0 đỉnh → 1 chân
                    float front = Mathf.Lerp(21f, 27f, Mathf.Pow(t, 0.75f));
                    float back = Mathf.Lerp(20f, 15f, t * t);
                    for (int x = Mathf.RoundToInt(back); x <= Mathf.RoundToInt(front); x++)
                        c.Set(x, y, x >= Mathf.RoundToInt(front) - 1 ? C(70, 76, 96) : x <= Mathf.RoundToInt(back) ? C(10, 10, 16) : C(24, 26, 36));
                }
                for (int x = 1; x < 39; x++)
                {
                    int y = wl + (int)(Mathf.Abs(Mathf.Sin(x * 0.7f)) * 2f);
                    c.Set(x, y, x % 3 == 0 ? foam2 : foam);
                }
                c.Set(37, wl - 1, foam); c.Set(2, wl - 1, foam); c.Set(36, wl - 2, foam2);
            }
            else if (kind == IceBeastGreenland)
            {
                c = new PixelCanvas(28, 12);
                int wl = 8;
                for (int x = 3; x < 25; x++)
                {
                    float t = (x - 14f) / 11f;
                    int h = Mathf.RoundToInt(2.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
                    for (int y = wl - h; y < wl; y++) c.Set(x, y, y == wl - h ? C(110, 106, 100) : (Noise.Hash(x, y, 135) > 0.7f ? C(54, 52, 52) : C(80, 78, 76)));
                }
                for (int y = 2; y < wl - 1; y++)                                   // vây lưng thấp, tù
                {
                    float t = (y - 2f) / (wl - 3f);
                    for (int x = Mathf.RoundToInt(Mathf.Lerp(13f, 10f, t)); x <= Mathf.RoundToInt(Mathf.Lerp(15f, 17f, t)); x++) c.Set(x, y, C(70, 68, 66));
                }
                for (int x = 1; x < 27; x++) c.Set(x, wl + (x % 4 == 0 ? 1 : 0), x % 3 == 0 ? foam2 : foam);
            }
            else
            {
                c = new PixelCanvas(20, 18);
                int wl = 14;
                Color32 g = C(110, 118, 132), gl = C(144, 152, 166), gd = C(78, 84, 98), sp = C(46, 50, 62);
                // đầu nhô lên nhìn chéo: sọ dẹt dài như rắn, mõm chĩa về hướng bơi
                for (int y = 2; y < wl; y++)
                    for (int x = 2; x < 18; x++)
                    {
                        float ex = (x + 0.5f - 10f) / 7.5f, ey = (y + 0.5f - 9f) / 6f;
                        float snout = (x > 12 && y > 6 && y < 11) ? 0.3f : 0f;
                        if (ex * ex + ey * ey > 1f + snout) continue;
                        Color32 col = ey < -0.4f ? gl : ex > 0.5f && ey > 0.2f ? gd : g;
                        if (Noise.Hash(x / 2, y / 2, 136) > 0.78f) col = sp;
                        c.Set(x, y, col);
                    }
                c.Set(13, 7, C(14, 14, 20)); c.Set(14, 7, C(14, 14, 20));                // mắt
                c.Set(17, 9, C(40, 40, 50)); c.Line(12, 10, 17, 10, C(60, 50, 56));      // lỗ mũi + khoé miệng dài
                c.Set(18, 8, C(220, 220, 220)); c.Set(18, 11, C(220, 220, 220));        // ria
                for (int x = 0; x < 20; x++)
                {
                    float ex = (x + 0.5f - 10f) / 10f;
                    if (Mathf.Abs(ex) < 1f) c.Set(x, wl + (Mathf.Abs(ex) > 0.7f ? -1 : 0) + 1, x % 3 == 0 ? foam2 : foam);
                }
            }
            if (!facingRight) c.MirrorX();
            c.Outline(C(12, 14, 22));
            return c.ToSprite(c.W / 2f, c.H - 3);
        }

        // =====================================================================
        //  CÚ TẤN CÔNG: ngóc lên cắn / húc mạn thuyền – [0] trồi lên, [1] há miệng
        // =====================================================================
        public static Sprite[] IceBeastLunge(int kind, float tall = 1f)
        {
            var r = new Sprite[2];
            for (int f = 0; f < 2; f++)
            {
                var c = IceBeastLungeCanvas(kind, f, tall);
                r[f] = c.ToSprite(c.W / 2f, c.H - 3);
            }
            return r;
        }

        public static PixelCanvas IceBeastLungeCanvas(int kind, int f, float tall)
        {
            float s = kind == IceBeastOrca ? 1.55f : kind == IceBeastGreenland ? 1.2f : 0.9f;
            int W = Mathf.RoundToInt(36 * s), H = Mathf.RoundToInt(38 * s);
            var c = new PixelCanvas(W, H);
            float cx = W / 2f;
            int bottom = H - 4;
            int top = bottom - Mathf.RoundToInt((bottom - (f == 0 ? 10 : 2) * s) * tall);
            float open = (f == 0 ? 2f : 6.5f) * s * Mathf.Lerp(1f, tall, 0.6f);
            Color32 side, sideL, sideD, belly;
            if (kind == IceBeastOrca) { side = C(24, 26, 36); sideL = C(56, 60, 78); sideD = C(12, 13, 20); belly = C(236, 240, 246); }
            else if (kind == IceBeastGreenland) { side = C(84, 82, 78); sideL = C(108, 104, 98); sideD = C(58, 56, 56); belly = C(130, 126, 120); }
            else { side = C(108, 116, 130); sideL = C(142, 150, 164); sideD = C(76, 82, 96); belly = C(206, 210, 218); }
            for (int y = top; y < bottom; y++)
            {
                float t = (y - top) / (float)(bottom - top);
                float half = Mathf.Lerp(kind == IceBeastSeal ? 4f : 5f, kind == IceBeastSeal ? 9f : 12f, Mathf.Sqrt(t)) * s;
                for (int x = Mathf.RoundToInt(cx - half); x <= Mathf.RoundToInt(cx + half); x++)
                {
                    float u = (x - (cx - half)) / (2 * half);
                    Color32 col = u < 0.28f ? sideL : u > 0.76f ? sideD : side;
                    // orca: cằm + họng trắng, mảng trắng mắt; hải cẩu: đốm; Greenland: lốm đốm
                    if (kind == IceBeastOrca && u > 0.3f && u < 0.7f && t > 0.42f) col = belly;
                    if (kind == IceBeastSeal && Noise.Hash(x / 2, y / 2, 137) > 0.8f) col = C(50, 54, 66);
                    if (kind == IceBeastGreenland && Noise.Hash(x / 2, y / 2, 138) > 0.78f) col = C(56, 54, 54);
                    c.Set(x, y, col);
                }
            }
            if (kind == IceBeastOrca)
            {
                int ey = top + Mathf.RoundToInt(5 * s * tall);
                for (int k = -1; k <= 1; k += 2)
                {
                    int ex = Mathf.RoundToInt(cx + k * 7.5f * s);
                    c.Rect(ex - 2, ey, 4, 2, C(236, 240, 246));
                    c.Set(ex - k * 3, ey + 2, C(10, 10, 16));
                }
            }
            else
            {
                int ey = top + Mathf.RoundToInt(6 * s * tall);
                c.Set(Mathf.RoundToInt(cx - 6 * s), ey, C(14, 14, 20)); c.Set(Mathf.RoundToInt(cx + 6 * s), ey, C(14, 14, 20));
                if (kind == IceBeastGreenland) { c.Set(Mathf.RoundToInt(cx - 6 * s), ey + 1, C(230, 226, 200)); c.Set(Mathf.RoundToInt(cx + 6 * s), ey + 1, C(230, 226, 200)); }
            }
            // miệng + răng
            Color32 mouth = kind == IceBeastSeal ? C(150, 40, 60) : C(120, 24, 36), tooth = C(246, 246, 236);
            int my = top + Mathf.RoundToInt(10 * s * tall);
            for (int y = 0; y < (int)(open * 2); y++)
            {
                float half = Mathf.Lerp(kind == IceBeastSeal ? 6.5f : 7.5f, 3f, Mathf.Abs(y - open) / open) * s;
                for (int x = Mathf.RoundToInt(cx - half); x <= Mathf.RoundToInt(cx + half); x++) c.Set(x, my + y, mouth);
            }
            int step = kind == IceBeastOrca ? 3 : 2;
            for (int x = Mathf.RoundToInt(cx - 5 * s); x <= Mathf.RoundToInt(cx + 5 * s); x += step)
            {
                c.Set(x, my, tooth); c.Set(x + 1, my + (int)(open * 2) - 1, tooth);
                if (kind == IceBeastOrca) { c.Set(x, my + 1, tooth); c.Set(x + 1, my + (int)(open * 2) - 2, tooth); }
            }
            Color32 foam = C(220, 238, 244), foam2 = C(150, 200, 220);
            for (int x = 1; x < W - 1; x++) c.Set(x, bottom + (int)(Mathf.Abs(Mathf.Sin(x * 0.9f)) * 2f), x % 3 == 0 ? foam2 : foam);
            c.Outline(C(12, 14, 22));
            return c;
        }

        // =====================================================================
        //  ORCA NHẢY VỌT (nhìn ngang): [0] lao lên · [1] bay cao · [2] chúi xuống · [3] cột nước đổ ập
        // =====================================================================
        public const int BreachW = 112, BreachH = 86, BreachFrames = 4;

        public static Sprite[] OrcaBreach(bool facingRight)
        {
            var r = new Sprite[BreachFrames];
            for (int f = 0; f < BreachFrames; f++)
            {
                var c = OrcaBreachCanvas(f);
                if (!facingRight) c.MirrorX();
                r[f] = c.ToSprite(BreachW / 2f, BreachH - 6);
            }
            return r;
        }

        public static PixelCanvas OrcaBreachCanvas(int f)
        {
            var c = new PixelCanvas(BreachW, BreachH);
            int wl = BreachH - 6;
            float[] angle = { 52f, 12f, -38f };
            float[] lift = { 6f, 30f, 14f };                // tâm thân cao hơn mặt nước bao nhiêu
            float[] shift = { 10f, 0f, -12f };
            if (f < 3)
            {
                float a = angle[f] * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float bx = BreachW / 2f + shift[f], by = wl - lift[f] - (f == 1 ? 6f : 0f);
                for (int y = 0; y < wl + (f == 0 ? 0 : 0); y++)
                    for (int x = 0; x < BreachW; x++)
                    {
                        float dx = x + 0.5f - bx, dy = y + 0.5f - by;
                        float u = dx * ca - dy * sa, v = dx * sa + dy * ca;     // u dọc về mũi (ngẩng lên), v xuống
                        var col = OrcaSideColor(u, v, f == 1);
                        if (col.a == 0) continue;
                        if (y >= wl - 1) continue;                          // phần dưới mặt nước bị che
                        c.Set(x, y, col);
                    }
                c.Outline(C(12, 14, 22));
            }
            // bọt + tia nước
            Color32 foam = C(232, 244, 250), foam2 = C(170, 214, 232), spray = C(206, 232, 246, 220);
            var rng = new System.Random(77 + f);
            int splashW = f == 3 ? 44 : f == 0 ? 30 : 18, splashH = f == 3 ? 46 : f == 0 ? 14 : 4;
            float scx = BreachW / 2f + (f == 0 ? 6f : f == 2 ? -26f : f == 3 ? -18f : 0f);
            for (int k = 0; k < (f == 3 ? 700 : 120); k++)
            {
                float t = (float)rng.NextDouble();
                float x = scx + ((float)rng.NextDouble() * 2f - 1f) * splashW * (0.4f + 0.6f * (1f - t));
                float y = wl - t * splashH * (1f - Mathf.Abs(x - scx) / (splashW + 1f));
                Color32 sc = t > 0.7f ? spray : (k % 3 == 0 ? foam2 : foam);
                c.Set(Mathf.RoundToInt(x), Mathf.RoundToInt(y), sc);
                if (t < 0.55f) { c.Set(Mathf.RoundToInt(x) + 1, Mathf.RoundToInt(y), sc); c.Set(Mathf.RoundToInt(x), Mathf.RoundToInt(y) + 1, sc); }
            }
            for (int x = 2; x < BreachW - 2; x++)
            {
                float d = Mathf.Abs(x - scx);
                if (d < splashW + 10) c.Set(x, wl + (int)(Mathf.Abs(Mathf.Sin(x * 0.6f)) * 2f), x % 3 == 0 ? foam2 : foam);
            }
            return c;
        }

        /// Orca nhìn ngang (u dọc thân về mũi, v hướng xuống). Mũi +40, gốc đuôi −32, vây đuôi tới −44. Vây lưng cao 20.
        public static Color32 OrcaSideColor(float u, float v, bool mouthOpen = false)
        {
            Color32 black = C(20, 22, 30), blackLit = C(48, 52, 68), white = C(238, 242, 248), whiteSh = C(198, 206, 218), gray = C(142, 148, 164);
            float up = u > 14f ? 10f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 14f) / 26f, 2f))) : u > -8f ? 10f : Mathf.Lerp(10f, 2.2f, Mathf.Pow(Mathf.Clamp01((-8f - u) / 24f), 1.1f));
            float dn = u > 12f ? 9f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 12f) / 27f, 2f))) : u > -10f ? 9f : Mathf.Lerp(9f, 2f, Mathf.Clamp01((-10f - u) / 22f));
            // vây đuôi (nhìn ngang: mỏng, xoè nhẹ)
            if (u <= -32f && u > -45f)
            {
                float hw = 1.6f + (-32f - u) * 0.16f;
                if (Mathf.Abs(v) < hw) return v < 0 ? blackLit : black;
            }
            // vây lưng cao, thẳng, mép trước lồi
            float top = -up;
            if (v < top + 0.5f && v > top - 20f && u > -6f && u < 12f)
            {
                float t = (top - v) / 20f;
                float front = Mathf.Lerp(11f, 2f, Mathf.Pow(t, 0.85f)), back = Mathf.Lerp(-5f, 0.5f, t);
                if (u >= back && u <= front) return u > front - 1.5f ? blackLit : black;
            }
            // vây ngực mái chèo
            {
                float px = u - 19f + (v - dn) * 0.5f, py = v - dn - 2.5f;
                if ((px / 6f) * (px / 6f) + (py / 3f) * (py / 3f) < 1f) return black;
            }
            if (u > 40f || u < -32f || v < -up || v > dn) return None;
            // miệng há (lúc bay)
            if (mouthOpen && u > 30f && Mathf.Abs(v - 2.2f) < 1f + (u - 30f) * 0.08f) return u % 3f < 1f ? white : C(130, 30, 44);
            if (u > 28f && Mathf.Abs(v - 2.2f) < 0.6f) return C(60, 64, 80);                            // khoé miệng
            // mảng trắng mắt
            float ex = (u - 25f) / 5.5f, ey = (v + 3.6f) / 2f;
            if (ex * ex + ey * ey < 1f) return white;
            // yên ngựa xám sau vây lưng
            if (u > -15f && u < -2f && v < -up + 3f) return gray;
            // cằm + bụng trắng
            if (u > -8f && v > dn * (0.25f - 0.45f * Mathf.Max(0f, (u - 18f) / 22f))) return v > dn * 0.75f ? whiteSh : white;
            // mảng trắng hông vểnh lên phía đuôi
            if (u < -6f && u > -27f && v > -3f + Mathf.Abs(u + 15f) * 0.55f && v < dn * 0.92f) return whiteSh;
            return v < -up * 0.55f ? blackLit : black;
        }

        // =====================================================================
        //  HẢI CẨU NẰM PHƠI TRÊN TẢNG BĂNG: [0] nằm · [1] thở · [2] ngóc đầu cảnh giác (lit)
        // =====================================================================
        public static Sprite[] SealBask()
        {
            var r = new Sprite[3];
            for (int f = 0; f < 3; f++)
            {
                var c = SealBaskCanvas(f);
                r[f] = c.ToSprite(c.W / 2f, c.H - 1);
            }
            return r;
        }

        public static PixelCanvas SealBaskCanvas(int f)
        {
            // cỡ ~30 px: vừa nằm gọn trên tảng băng lớn
            var c = new PixelCanvas(32, 13);
            Color32 g = C(110, 118, 132), gl = C(146, 154, 168), gd = C(76, 82, 96), sp = C(46, 50, 62), bel = C(196, 200, 210);
            int baseY = 11;
            float breath = f == 1 ? 0.5f : 0f;
            // thân nằm sấp, nhìn ngang hơi chếch: đầu bên phải
            for (int x = 2; x < 25; x++)
            {
                float t = (x - 13f) / 11.5f;
                float h = 3.9f * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) + breath;
                for (int y = Mathf.RoundToInt(baseY - h * 1.3f); y < baseY; y++)
                {
                    float vy = (baseY - y) / (h * 1.3f);
                    Color32 col = vy > 0.72f ? gl : vy < 0.25f ? bel : g;
                    if (vy > 0.3f && Noise.Hash(x / 2, y / 2, 139) > 0.72f) col = sp;
                    c.Set(x, y, col);
                }
            }
            // đầu (ngóc lên khi cảnh giác)
            int hy = f == 2 ? 1 : 4;
            for (int y = hy; y < hy + 6; y++)
                for (int x = 21; x < 32; x++)
                {
                    float ex = (x + 0.5f - 26.5f) / 4.6f, ey = (y + 0.5f - (hy + 2.8f)) / 2.7f;
                    if (ex * ex + ey * ey > 1f) continue;
                    c.Set(x, y, ey < -0.3f ? gl : g);
                }
            if (f == 2) for (int y = hy + 5; y < baseY - 2; y++) { c.Set(22, y, g); c.Set(23, y, g); c.Set(24, y, gl); }   // cổ vươn
            c.Set(27, hy + 2, C(14, 14, 20));
            c.Line(27, hy + 4, 31, hy + 3, C(60, 50, 56));
            // vây sau + vây trước
            c.Line(2, baseY - 2, 0, baseY - 4, gd); c.Line(2, baseY - 1, 0, baseY + 1, gd);
            c.Line(16, baseY - 1, 18, baseY + 1, gd);
            c.Outline(C(12, 14, 22));
            return c;
        }
    }
}
