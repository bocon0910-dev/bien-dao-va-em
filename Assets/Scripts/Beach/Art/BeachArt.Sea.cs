using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Pixel art cho phần ra khơi: thuyền 8 hướng + mái chèo, nhân vật ngồi, phao đèn, cá heo, đàn cá.
    public static partial class BeachArt
    {
        public const int BoatCanvasSize = 46;
        public const int BoatFrames = 5;          // 0: gác chèo, 1..4: các nhịp khua chèo

        /// Góc (độ, theo màn hình: 0 = phải, 90 = xuống) của hướng thứ i trong 8 hướng.
        public static float BoatAngle(int dir) => dir * 45f;

        /// boats[dir, frame] – thân thuyền vẽ lại theo từng góc nên giữ nét pixel.
        public static Sprite[,] Boats()
        {
            var r = new Sprite[8, BoatFrames];
            for (int d = 0; d < 8; d++)
                for (int f = 0; f < BoatFrames; f++)
                    r[d, f] = BoatCanvas(BoatAngle(d) * Mathf.Deg2Rad, f).ToSprite(BoatCanvasSize / 2f, BoatCanvasSize / 2f);
            return r;
        }

        // nửa bề ngang thân thuyền tại toạ độ dọc lx (âm: đuôi, dương: mũi)
        static float HullHalf(float lx)
        {
            if (lx > 15.5f || lx < -14.5f) return -1f;
            if (lx > 5f) return 7f * Mathf.Sqrt(Mathf.Max(0f, 1f - ((lx - 5f) / 10.6f) * ((lx - 5f) / 10.6f)));
            if (lx < -11f) return 7f - (-11f - lx) * 0.55f;
            return 7f;
        }

        public static PixelCanvas BoatCanvas(float ang, int frame)
        {
            int S = BoatCanvasSize;
            var c = new PixelCanvas(S, S);
            float cx = S / 2f, cy = S / 2f;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            Color32 outC = C(88, 56, 40), sideC = C(62, 40, 30), rim = C(168, 118, 74), rimHi = C(204, 156, 104);
            Color32 inC = C(128, 86, 56), floor = C(108, 72, 48), bench = C(178, 130, 84), stripe = C(186, 70, 56);

            System.Func<float, float, Vector2> toLocal = (x, y) =>
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                return new Vector2(dx * ca + dy * sa, -dx * sa + dy * ca);
            };

            // mạn thuyền nhìn nghiêng (3/4): dải tối phía dưới thân
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var l = toLocal(x, y - 2);
                    float h = HullHalf(l.x);
                    if (h >= 0 && Mathf.Abs(l.y) <= h) c.Set(x, y, sideC);
                }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    var l = toLocal(x, y);
                    float h = HullHalf(l.x);
                    if (h < 0 || Mathf.Abs(l.y) > h) continue;
                    Color32 col;
                    float inner = h - 1.6f;
                    if (Mathf.Abs(l.y) > inner || l.x > 13.6f || l.x < -13.3f)
                    {
                        // mép mạn: sáng ở phía trên màn hình (ánh trăng từ trên)
                        // pháp tuyến mạn (0, ±1) quay ra màn hình có thành phần y = ±cos(góc); hướng lên (âm) thì sáng
                        col = Mathf.Sign(l.y) * ca < -0.2f ? rimHi : rim;
                        if (Mathf.Abs(l.y) > h - 0.6f) col = outC;
                    }
                    else
                    {
                        col = inC;
                        if (Mathf.Abs(Mathf.Abs(l.y) - 2.6f) < 0.5f) col = floor;               // ván sàn dọc
                        if (Mathf.Abs(l.x - 4f) < 1.1f || Mathf.Abs(l.x + 7f) < 1.1f) col = bench;   // hai băng ghế
                    }
                    // sọc sơn đỏ dọc mạn gần mũi
                    if (l.x > 6f && l.x < 9f && Mathf.Abs(l.y) > inner - 0.2f && Mathf.Abs(l.y) <= h - 0.6f) col = stripe;
                    c.Set(x, y, col);
                }

            // mái chèo
            Color32 oar = C(206, 172, 120), oarSh = C(150, 116, 76), blade = C(190, 152, 104);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 a, b;
                if (frame == 0)
                {
                    a = new Vector2(-9f, side * 3.6f); b = new Vector2(9f, side * 3.6f);   // gác dọc trong lòng thuyền
                }
                else
                {
                    float[] sweep = { 0f, -38f, -12f, 22f, 4f };       // góc quét về phía đuôi(-)/mũi(+)
                    float s = sweep[frame] * Mathf.Deg2Rad;
                    Vector2 pivot = new Vector2(1f, side * 6.6f);
                    Vector2 outDir = new Vector2(Mathf.Sin(s), side * Mathf.Cos(s));
                    a = pivot - outDir * 2.5f;                          // tay cầm trong lòng thuyền
                    b = pivot + outDir * 11f;                           // đầu mái chèo ngoài nước
                }
                Vector2 wa = new Vector2(a.x * ca - a.y * sa, a.x * sa + a.y * ca) + new Vector2(cx, cy);
                Vector2 wb = new Vector2(b.x * ca - b.y * sa, b.x * sa + b.y * ca) + new Vector2(cx, cy);
                c.Line(Mathf.FloorToInt(wa.x), Mathf.FloorToInt(wa.y), Mathf.FloorToInt(wb.x), Mathf.FloorToInt(wb.y), frame == 0 ? oarSh : oar);
                if (frame != 0)
                {
                    Vector2 bd = (wb - wa).normalized;
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 q = wb - bd * k;
                        c.Set(Mathf.FloorToInt(q.x), Mathf.FloorToInt(q.y), blade);
                        c.Set(Mathf.FloorToInt(q.x + 0.6f), Mathf.FloorToInt(q.y + 0.6f), blade);
                    }
                }
            }
            c.Outline(C(20, 14, 18));
            return c;
        }

        /// Đầu mái chèo (toạ độ tương đối tâm thuyền, map px) ở nhịp quạt nước – để tạo bọt.
        public static Vector2 OarTip(float ang, int side)
        {
            float s = -38f * Mathf.Deg2Rad;
            Vector2 pivot = new Vector2(1f, side * 6.6f);
            Vector2 b = pivot + new Vector2(Mathf.Sin(s), side * Mathf.Cos(s)) * 11f;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            return new Vector2(b.x * ca - b.y * sa, b.x * sa + b.y * ca);
        }

        /// Nhân vật ngồi trên thuyền (chỉ phần từ thắt lưng trở lên), theo 4 hướng nhìn.
        public static Sprite[] SeatedCharacter()
        {
            var r = new Sprite[4];
            for (int d = 0; d < 4; d++)
            {
                var c = new PixelCanvas(16, 25);
                var f = (Facing)d;
                if (f == Facing.Down || f == Facing.Up) DrawFrontBack(c, 0, 1, f == Facing.Up, false);
                else DrawSide(c, 0, 1, false);
                if (f == Facing.Left) c.MirrorX();
                // bỏ phần chân (bị mạn thuyền che), giữ tới vạt áo
                for (int y = 19; y < 25; y++)
                    for (int x = 0; x < 16; x++) c.Set(x, y, new Color32(0, 0, 0, 0));
                c.Outline(InkDark);
                r[d] = c.ToSprite(8, 19);
            }
            return r;
        }

        // =====================================================================
        //  ICON NỔI TRÊN ĐẦU
        // =====================================================================
        static Sprite BadgeWith(System.Action<PixelCanvas, int, int> draw, bool glow)
        {
            var c = new PixelCanvas(21, 22);
            int ox = 2, oy = 1;
            Color32 fill = C(36, 50, 90), rimC = C(78, 108, 168);
            c.Rect(ox + 1, oy, 15, 17, fill);
            c.Rect(ox, oy + 1, 17, 15, fill);
            c.Rect(ox + 1, oy + 1, 15, 1, rimC); c.Rect(ox + 1, oy + 1, 1, 14, rimC);
            c.Rect(ox + 1, oy + 15, 15, 1, Mul(fill, 0.7f));
            c.Rect(ox + 7, oy + 17, 3, 1, fill); c.Set(ox + 8, oy + 18, fill);
            draw(c, ox, oy);
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c.ToSprite(10.5f, 21);
        }

        /// Icon "Ra khơi": con thuyền nhỏ trên sóng.
        public static Sprite SailBadge(bool glow) => BadgeWith((c, ox, oy) =>
        {
            Color32 hull = C(150, 100, 62), hullD = C(96, 62, 42), wave = C(110, 190, 230), sail = C(240, 236, 220), mast = C(120, 84, 56);
            c.Line(ox + 8, oy + 3, ox + 8, oy + 10, mast);
            c.Poly(sail, new Vector2(ox + 9, oy + 3), new Vector2(ox + 14, oy + 10), new Vector2(ox + 9, oy + 10));
            c.Rect(ox + 3, oy + 11, 12, 2, hull);
            c.Rect(ox + 4, oy + 13, 10, 1, hullD);
            for (int x = 2; x < 16; x++) c.Set(ox + x, oy + 14 + ((x / 2) % 2), wave);
        }, glow);

        /// Icon "Cập bến": mỏ neo.
        public static Sprite DockBadge(bool glow) => BadgeWith((c, ox, oy) =>
        {
            Color32 a = C(220, 226, 236), ad = C(150, 158, 176);
            c.Ellipse(ox + 8.5f, oy + 3.5f, 1.8f, 1.8f, a);
            c.Set(ox + 8, oy + 3, C(36, 50, 90));
            c.Rect(ox + 8, oy + 5, 1, 9, a);
            c.Rect(ox + 5, oy + 7, 7, 1, a);
            for (int k = 0; k < 4; k++) { c.Set(ox + 4 + k, oy + 13 - k / 2, ad); c.Set(ox + 12 - k, oy + 13 - k / 2, ad); }
            c.Rect(ox + 5, oy + 13, 7, 1, a);
            c.Set(ox + 3, oy + 11, a); c.Set(ox + 13, oy + 11, a);
        }, glow);

        // =====================================================================
        //  CẢNH BIỂN
        // =====================================================================
        /// Phao đèn: thân phao (lit) + đèn (unlit, đổi màu theo loại).
        public static Sprite Buoy(bool red, out Sprite lamp)
        {
            var c = new PixelCanvas(13, 22);
            var g = new PixelCanvas(13, 22);
            Color32 body = red ? C(206, 60, 52) : C(52, 160, 96), bodySh = Mul(body, 0.7f), bodyHi = Lerp(body, C(255, 255, 255), 0.35f);
            Color32 metal = C(70, 74, 88), white = C(232, 232, 224);
            // thân hình nón
            for (int y = 9; y < 20; y++)
            {
                float t = (y - 9) / 11f;
                int half = Mathf.RoundToInt(Mathf.Lerp(2f, 5f, t));
                for (int x = 6 - half; x <= 6 + half; x++)
                    c.Set(x, y, x < 6 - half / 2 ? bodyHi : x > 6 + half / 2 ? bodySh : body);
            }
            c.Rect(2, 14, 9, 2, white);
            c.Rect(1, 19, 11, 2, metal);
            // giá đèn
            c.Rect(5, 4, 3, 5, metal);
            c.Rect(4, 2, 5, 3, C(60, 50, 50));
            c.Rect(5, 2, 3, 2, red ? C(255, 120, 100) : C(140, 255, 160));
            c.Outline(C(16, 14, 22));
            g.Rect(5, 2, 3, 2, red ? C(255, 150, 120) : C(170, 255, 180));
            g.Set(6, 2, C(255, 255, 240));
            g.Set(4, 3, red ? C(255, 90, 80, 120) : C(90, 255, 120, 120));
            g.Set(8, 3, red ? C(255, 90, 80, 120) : C(90, 255, 120, 120));
            lamp = g.ToSprite(6.5f, 20);
            return c.ToSprite(6.5f, 20);
        }

        /// Cá heo nhảy: 3 khung (vọt lên, giữa không trung, cắm xuống), hướng sang phải.
        public static Sprite[] Dolphin()
        {
            var r = new Sprite[3];
            Color32 back = C(96, 116, 146), belly = C(196, 208, 222), fin = C(76, 94, 122);
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(30, 22);
                float tilt = (1 - f) * 0.45f;    // >0: chúi lên
                float ca = Mathf.Cos(tilt), sa = Mathf.Sin(tilt);
                for (int y = 0; y < 22; y++)
                    for (int x = 0; x < 30; x++)
                    {
                        float dx = x + 0.5f - 15f, dy = y + 0.5f - 11f;
                        float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;    // toạ độ dọc thân (lx: phải là mũi)
                        float half = lx > 9 ? Mathf.Max(0, 3.2f - (lx - 9) * 0.9f) : lx < -8 ? Mathf.Max(0, 3.4f - (-8 - lx) * 0.6f) : 3.6f;
                        bool bodyPx = Mathf.Abs(lx) < 13f && ly > -half && ly < half * 0.9f;
                        bool tail = lx < -11f && lx > -15f && Mathf.Abs(ly) < (-11f - lx) * 1.2f;
                        bool dorsal = lx > -3f && lx < 2f && ly < -half && ly > -half - (2f - Mathf.Abs(lx + 0.5f) * 0.6f) * 1.6f;
                        if (bodyPx) c.Set(x, y, ly > 0.8f ? belly : back);
                        else if (tail || dorsal) c.Set(x, y, fin);
                    }
                // mắt
                float ex = 9.5f, ey = -0.8f;
                c.Set(Mathf.FloorToInt(15f + ex * ca - ey * sa), Mathf.FloorToInt(11f + ex * sa + ey * ca), C(20, 20, 30));
                c.Outline(C(18, 22, 34));
                r[f] = c.ToSprite(15, 11);
            }
            return r;
        }

        /// Đốm sáng nhỏ cho đàn cá phát quang (unlit).
        public static Sprite GlowFish()
        {
            var c = new PixelCanvas(4, 3);
            c.Rect(1, 1, 2, 1, C(150, 255, 230));
            c.Set(0, 1, C(90, 230, 220, 160));
            c.Set(3, 1, C(220, 255, 250));
            c.Set(1, 0, C(90, 230, 220, 90)); c.Set(1, 2, C(90, 230, 220, 90));
            return c.ToSprite(2, 1.5f);
        }
    }
}
