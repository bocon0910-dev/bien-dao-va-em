using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Hình ảnh săn cá mập: 3 loài cá mập (bóng / vây / ngóc lên cắn / xác nổi bụng), lao móc bay & găm,
    /// thanh máu, tư thế ngồi trên thuyền chèo một tay ném lao.
    public static partial class BeachArt
    {
        // =====================================================================
        //  BA LOÀI CÁ MẬP: 0 thường · 1 đầu búa · 2 trắng lớn
        // =====================================================================
        public static float SharkScale(int kind) => kind == 5 ? 1.9f : kind == 4 ? 1.55f : kind == 3 ? 1.0f : kind == 2 ? 1.35f : kind == 1 ? 1.12f : 1f;
        /// Nửa chiều dài thân (px) – dây kéo xác, va chạm xác với mạn thuyền.
        public static float HuntHalfLen(int kind) => PredLength(kind) / 2f;   // nửa chiều dài thân theo hình nhìn nghiêng mới

        struct SharkPal { public Color32 back, side, belly, fin, finTip; }

        static SharkPal SharkColors(int kind)
        {
            switch (kind)
            {
                case 1: return new SharkPal { back = C(116, 108, 92), side = C(150, 142, 124), belly = C(226, 222, 210), fin = C(100, 94, 80), finTip = C(100, 94, 80) };
                case 2: return new SharkPal { back = C(70, 80, 96), side = C(104, 116, 132), belly = C(240, 240, 236), fin = C(60, 70, 86), finTip = C(60, 70, 86) };
                default: return new SharkPal { back = C(96, 108, 124), side = C(140, 150, 162), belly = C(228, 230, 228), fin = C(84, 96, 110), finTip = C(26, 28, 36) };
            }
        }

        /// Hình cá mập nhìn từ trên (toạ độ thân: lx dọc về mũi, ly ngang). 0 = ngoài, 1 thân, 2 đuôi, 3 vây ngực, 4 đầu búa.
        static int SharkPart(float lx, float ly, float sway, bool hammer)
        {
            if (lx < -6f) ly -= (lx + 6f) * sway * 0.35f;
            float half = lx > 8f ? 5.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - (lx - 8f) * (lx - 8f) / 100f))
                       : lx < -10f ? Mathf.Max(0f, 5.5f - (-10f - lx) * 0.55f) : 5.5f;
            float ay = Mathf.Abs(ly);
            if (hammer && lx > 12.5f && lx < 16.5f && ay < 8.5f - Mathf.Max(0f, ay - 7f) * 0.8f) return 4;
            if (lx > -19f && lx < 18f && ay <= half) return 1;
            if (lx <= -17f && lx > -25f && ay < (-17f - lx) * 0.9f + 0.5f && ay > (-17f - lx) * 0.25f - 1f) return 2;
            if (lx > 0f && lx < 7f && ay > half - 0.5f && ay < half + (7f - lx) * 0.9f) return 3;
            return 0;
        }

        /// Bóng cá mập dưới nước theo loài: [hướng 8, khung quẫy đuôi 2].
        public static Sprite[,] SharkShadowKind(int kind)
        {
            float s = SharkScale(kind);
            int S = Mathf.RoundToInt(56 * s);
            var r = new Sprite[8, 2];
            for (int d = 0; d < 8; d++)
                for (int f = 0; f < 2; f++)
                {
                    float ang = BoatAngle(d) * Mathf.Deg2Rad, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    var c = new PixelCanvas(S, S);
                    float sway = f == 0 ? 0.35f : -0.35f;
                    for (int y = 0; y < S; y++)
                        for (int x = 0; x < S; x++)
                        {
                            float dx = (x + 0.5f - S / 2f) / s, dy = (y + 0.5f - S / 2f) / s;
                            if (SharkPart(dx * ca + dy * sa, -dx * sa + dy * ca, sway, kind == 1) > 0) c.Set(x, y, C(8, 20, 38, 190));
                        }
                    r[d, f] = c.ToSprite(S / 2f, S / 2f);
                }
            return r;
        }

        /// Xác cá mập nổi bụng trắng lên mặt nước (lit), theo 8 hướng (đầu hướng về phía thuyền đang kéo).
        public static Sprite[] SharkCarcass(int kind)
        {
            float s = SharkScale(kind);
            int S = Mathf.RoundToInt(56 * s);
            var pal = SharkColors(kind);
            var r = new Sprite[8];
            for (int d = 0; d < 8; d++)
            {
                float ang = BoatAngle(d) * Mathf.Deg2Rad, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                var c = new PixelCanvas(S, S);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f - S / 2f) / s, dy = (y + 0.5f - S / 2f) / s;
                        float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;
                        int part = SharkPart(lx, ly, 0.1f, kind == 1);
                        if (part == 0) continue;
                        Color32 col;
                        if (part == 1)
                        {
                            float half = lx > 8f ? 5.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - (lx - 8f) * (lx - 8f) / 100f)) : lx < -10f ? Mathf.Max(0.5f, 5.5f - (-10f - lx) * 0.55f) : 5.5f;
                            float u = Mathf.Abs(ly) / Mathf.Max(0.5f, half);
                            col = u < 0.55f ? pal.belly : u < 0.82f ? Lerp(pal.belly, pal.side, 0.6f) : pal.side;
                            if (ly * ca - 0f > 0.6f * half && u > 0.5f) col = Mul(col, 0.86f);                  // mạn khuất bóng
                            if (lx > 9f && lx < 11f && u < 0.45f) col = C(150, 70, 80);                         // miệng há (ngửa bụng)
                            if (lx > 4f && lx < 7f && (Mathf.Abs(ly) > 2f && Mathf.Abs(ly) < 3.2f)) col = Mul(pal.side, 0.8f);   // khe mang
                        }
                        else if (part == 4) col = Lerp(pal.belly, pal.side, 0.4f);
                        else col = part == 3 ? Lerp(pal.fin, pal.belly, 0.25f) : pal.fin;
                        c.Set(x, y, col);
                    }
                c.Outline(C(18, 22, 34));
                r[d] = c.ToSprite(S / 2f, S / 2f);
            }
            return r;
        }

        /// Vây lưng nhô khỏi mặt nước theo loài (lit).
        public static Sprite SharkFinKind(int kind, bool facingRight)
        {
            var pal = SharkColors(kind);
            int h = kind == 2 ? 12 : kind == 1 ? 11 : 9;
            int W = kind == 2 ? 17 : 13, H = h + 3;
            var c = new PixelCanvas(W, H);
            float k = W / 13f;
            Color32 hi = Lerp(pal.fin, C(255, 255, 255), 0.3f), sh = Mul(pal.fin, 0.7f), foam = C(220, 236, 240);
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                int left = Mathf.RoundToInt(Mathf.Lerp(7f, 2f, t) * k), right = Mathf.RoundToInt(Mathf.Lerp(8f, 9f, t * t) * k);
                for (int x = left; x <= right; x++)
                {
                    Color32 col = x <= left + 1 ? hi : x >= right - 1 ? sh : pal.fin;
                    if (kind == 0 && y < 2) col = pal.finTip;                                            // chóp đen
                    c.Set(x, y + 1, col);
                }
            }
            c.Rect(0, H - 2, W, 1, foam);
            c.Set(1, H - 3, foam); c.Set(W - 2, H - 3, foam);
            if (!facingRight) c.MirrorX();
            c.Outline(C(16, 18, 28));
            return c.ToSprite(W / 2f, H - 1.5f);
        }

        /// Cá mập ngóc lên cắn theo loài: [0] vừa trồi lên, [1] há miệng to.
        /// tall: 1 = ngóc cao hẳn (thuyền chèo thấp), 0.6 = chỉ nhô nửa đầu (mạn thuyền máy cao, không chồm lên boong).
        public static Sprite[] SharkLungeKind(int kind, float tall = 1f)
        {
            var pal = SharkColors(kind);
            float s = kind == 2 ? 1.3f : 1f;
            int W = Mathf.RoundToInt(34 * s), H = Mathf.RoundToInt(36 * s);
            float cx = W / 2f;
            var r = new Sprite[2];
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(W, H);
                Color32 mouth = C(120, 24, 36), tooth = C(246, 246, 236);
                int bottom = H - 4;
                int top = bottom - Mathf.RoundToInt((bottom - (f == 0 ? 10 : 2) * s) * tall);
                float open = (f == 0 ? 2f : 6f) * s * Mathf.Lerp(1f, tall, 0.6f);
                for (int y = top; y < bottom; y++)
                {
                    float t = (y - top) / (float)(bottom - top);
                    float half = Mathf.Lerp(3f, 11f, Mathf.Sqrt(t)) * s;
                    for (int x = Mathf.RoundToInt(cx - half); x <= Mathf.RoundToInt(cx + half); x++)
                    {
                        float u = (x - (cx - half)) / (2 * half);
                        c.Set(x, y, u < 0.3f ? pal.side : u > 0.75f ? Mul(pal.side, 0.72f) : Lerp(pal.side, pal.belly, 0.55f));
                    }
                }
                if (kind == 1)
                {
                    // đầu búa: thanh ngang trên đỉnh, mắt ở hai đầu
                    int hy = top + 2;
                    c.Rect(Mathf.RoundToInt(cx - 11), hy, 23, 4, pal.side);
                    c.Rect(Mathf.RoundToInt(cx - 11), hy, 23, 1, Lerp(pal.side, C(255, 255, 255), 0.3f));
                    c.Set(Mathf.RoundToInt(cx - 10), hy + 2, C(16, 16, 22)); c.Set(Mathf.RoundToInt(cx + 10), hy + 2, C(16, 16, 22));
                }
                int my = top + Mathf.RoundToInt(9 * s * tall);
                for (int y = 0; y < (int)(open * 2); y++)
                {
                    float half = Mathf.Lerp(6.5f, 3f, Mathf.Abs(y - open) / open) * s;
                    for (int x = Mathf.RoundToInt(cx - half); x <= Mathf.RoundToInt(cx + half); x++) c.Set(x, my + y, mouth);
                }
                int tw = kind == 2 ? 1 : 2;
                for (int x = Mathf.RoundToInt(cx - 5 * s); x <= Mathf.RoundToInt(cx + 5 * s); x += 2)
                {
                    c.Set(x, my, tooth); c.Set(x + 1, my + (int)(open * 2) - 1, tooth);
                    if (kind == 2) { c.Set(x, my + tw, tooth); }                                       // răng trắng lớn: hai hàng nhọn
                }
                if (kind != 1) { int ey = top + Mathf.RoundToInt(6 * s * tall); c.Set(Mathf.RoundToInt(cx - 7 * s), ey, C(16, 16, 22)); c.Set(Mathf.RoundToInt(cx + 7 * s), ey, C(16, 16, 22)); }
                Color32 foam = C(220, 238, 244), foam2 = C(150, 200, 220);
                for (int x = 2; x < W - 2; x++)
                {
                    int y = bottom + (int)(Mathf.Abs(Mathf.Sin(x * 0.9f)) * 2f);
                    c.Set(x, y, (x % 3 == 0) ? foam2 : foam);
                }
                c.Outline(C(14, 16, 26));
                r[f] = c.ToSprite(cx, bottom + 1);
            }
            return r;
        }

        // =====================================================================
        //  LAO MÓC
        // =====================================================================
        public const int HarpoonDirs = 16;

        /// Lao đang bay: [16 hướng], cán gỗ + mũi thép có ngạnh (lit).
        public static Sprite[] HarpoonFlying()
        {
            var r = new Sprite[HarpoonDirs];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), steel = C(226, 232, 242), steelSh = C(140, 150, 168), rope = C(236, 220, 180);
            for (int d = 0; d < HarpoonDirs; d++)
            {
                float a = d * Mathf.PI * 2f / HarpoonDirs;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), perp = new Vector2(-dir.y, dir.x);
                var c = new PixelCanvas(21, 21);
                Vector2 o = new Vector2(10.5f, 10.5f);
                for (int i = -9; i <= 5; i++)
                {
                    Vector2 p = o + dir * i;
                    c.Set(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), i % 3 == 0 ? woodSh : wood);
                }
                for (int i = 5; i <= 9; i++)
                {
                    Vector2 p = o + dir * i;
                    c.Set(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), i == 9 ? steel : (i % 2 == 0 ? steel : steelSh));
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 b = o + dir * 6.2f + perp * side * 1.6f;
                    c.Set(Mathf.FloorToInt(b.x), Mathf.FloorToInt(b.y), steelSh);
                }
                Vector2 t = o - dir * 9.6f;
                c.Set(Mathf.FloorToInt(t.x), Mathf.FloorToInt(t.y), rope);
                r[d] = c.ToSprite(10.5f, 10.5f);
            }
            return r;
        }

        /// Lao găm trên lưng cá mập / xác: cán nghiêng chĩa lên, chân cán chỗ găm vào. [0] nghiêng trái, [1] nghiêng phải.
        public static Sprite[] HarpoonStuck()
        {
            var r = new Sprite[2];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), rope = C(236, 220, 180), blood = C(150, 30, 40);
            for (int v = 0; v < 2; v++)
            {
                var c = new PixelCanvas(9, 10);
                for (int i = 0; i < 8; i++)
                {
                    int x = 2 + i * 5 / 8, y = 1 + i;
                    c.Set(x, y, i % 3 == 0 ? woodSh : wood);
                }
                c.Set(2, 0, rope); c.Set(1, 1, rope);
                c.Set(6, 9, blood); c.Set(7, 9, blood);
                if (v == 1) c.MirrorX();
                c.Outline(C(30, 20, 18));
                r[v] = c.ToSprite(v == 0 ? 6.5f : 2.5f, 9.5f);
            }
            return r;
        }

        /// Thanh máu nhỏ trên đầu cá mập: [0..10] nấc (unlit).
        public static Sprite[] SharkHpBar()
        {
            var r = new Sprite[11];
            for (int n = 0; n <= 10; n++)
            {
                var c = new PixelCanvas(22, 5);
                c.Rect(0, 0, 22, 5, C(14, 10, 20));
                c.Rect(1, 1, 20, 3, C(60, 26, 34));
                int fill = n * 2;
                Color32 col = n > 5 ? C(236, 82, 60) : n > 2 ? C(250, 150, 60) : C(255, 220, 90);
                c.Rect(1, 1, fill, 3, col);
                c.Rect(1, 1, fill, 1, Lerp(col, C(255, 255, 255), 0.4f));
                r[n] = c.ToSprite(11, 5);
            }
            return r;
        }

        /// Nhân vật ngồi thuyền chèo, một tay giơ lao ném: [hướng nhìn 4, khung] (0 = gồng lao trên vai, 1 = vừa phóng).
        public static Sprite[,] SeatedThrow()
        {
            var r = new Sprite[4, 2];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), steel = C(226, 232, 242);
            for (int d = 0; d < 4; d++)
                for (int f = 0; f < 2; f++)
                {
                    var c = new PixelCanvas(16, 25);
                    var face = (Facing)d;
                    bool side = face == Facing.Right || face == Facing.Left;
                    if (!side) DrawFrontBack(c, 0, 1, face == Facing.Up, false);
                    else DrawSide(c, 0, 1, false);
                    for (int y = 19; y < 25; y++)
                        for (int x = 0; x < 16; x++) c.Set(x, y, Clear);

                    if (!side)
                    {
                        // xoá tay phải, vẽ lại tay giơ lao
                        for (int y = 13; y < 20; y++) for (int x = 12; x < 14; x++) c.Set(x, y, Clear);
                        if (f == 0)
                        {
                            c.Rect(12, 9, 2, 5, COAT); c.Rect(13, 9, 1, 5, COAT_SH);
                            c.Rect(12, 8, 2, 1, SKIN);
                            // cán lao dựng đứng cạnh đầu; mũi chĩa về hướng ném
                            bool tipUp = face == Facing.Up;
                            for (int y = 0; y <= 12; y++) c.Set(14, y, (y % 3 == 0) ? woodSh : wood);
                            int ty = tipUp ? 0 : 12;
                            c.Set(14, ty, steel); c.Set(14, tipUp ? 1 : 11, steel);
                        }
                        else
                        {
                            // tay duỗi về phía trước (vừa phóng)
                            int hy = face == Facing.Up ? 10 : 15;
                            c.Rect(12, hy - 1, 2, 4, COAT); c.Rect(12, hy + 3, 2, 1, SKIN);
                        }
                    }
                    else
                    {
                        // nhìn ngang: xoá tay gần, giơ tay ra sau đầu cầm lao nằm ngang
                        for (int y = 13; y < 20; y++) for (int x = 6; x < 10; x++) if (c.Get(x, y).Equals(COAT) || c.Get(x, y).Equals(SKIN)) c.Set(x, y, COAT_SH);
                        if (f == 0)
                        {
                            c.Rect(4, 9, 2, 5, COAT); c.Rect(4, 8, 2, 1, SKIN);
                            for (int x = 0; x <= 13; x++) c.Set(x, 7 - x / 7, (x % 3 == 0) ? woodSh : wood);
                            c.Set(14, 5, steel); c.Set(15, 5, steel);
                        }
                        else
                        {
                            c.Rect(9, 13, 4, 2, COAT); c.Rect(13, 13, 2, 2, SKIN);
                        }
                    }
                    if (face == Facing.Left) c.MirrorX();
                    c.Outline(InkDark);
                    r[d, f] = c.ToSprite(8, 19);
                }
            return r;
        }
    }
}
