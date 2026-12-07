using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Pixel art cho sự kiện ngoài khơi Đảo Dừa: xác tàu đắm (có rương) và xoáy nước.
    public static partial class BeachArt
    {
        // =====================================================================
        //  XÁC TÀU ĐẮM: thân gỗ nghiêng, chìm nửa đuôi, boong vỡ, cột buồm gãy đổ + buồm rách, rêu & hà bám
        // =====================================================================
        public const int WreckW = 156, WreckH = 100;
        /// Vị trí rương trên boong mũi (px trong hình xác tàu, đáy rương).
        public const int WreckChestX = 112, WreckChestY = 46;

        public static PixelCanvas Wreck()
        {
            var c = new PixelCanvas(WreckW, WreckH);
            var rnd = new System.Random(11);
            Color32 deck = C(150, 104, 64), deckL = C(182, 134, 84), deckD = C(104, 68, 40), side = C(92, 58, 36), sideL = C(122, 80, 48),
                    sideD = C(58, 36, 24), ink = C(30, 20, 16), hole = C(18, 16, 20), rib = C(170, 128, 82),
                    water = C(22, 90, 110), moss = C(88, 120, 66), mossD = C(56, 84, 48), barn = C(182, 186, 178);
            // trục tàu: mũi bên phải, nghiêng nhẹ; nửa đuôi chìm dần
            float ang = -0.2f, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            float cx = 76f, cy = 50f, L = 66f, B = 20f, sideH = 9f;
            System.Func<float, float> half = u => u > 0.35f ? B * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((u - 0.35f) / 0.65f, 1.6f)))
                                                : u < -0.9f ? B * (1f - (-0.9f - u) * 4f) : B;
            for (int y = 0; y < WreckH; y++)
                for (int x = 0; x < WreckW; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float u = (dx * ca + dy * sa) / L, v = -dx * sa + dy * ca;     // v > 0: mạn gần (phía dưới màn hình)
                    if (Mathf.Abs(u) > 1f) continue;
                    float hw = half(u);
                    float sink = Mathf.Clamp01((-u - 0.15f) / 0.75f);
                    Color32 col = default; bool hit = false;
                    if (v > hw && v <= hw + sideH * (1f - Mathf.Max(0f, u - 0.6f) * 1.5f))
                    {
                        // mạn tàu phía gần (góc nhìn 3/4): dải ván mạn dưới boong
                        float t = (v - hw) / sideH;
                        col = ((int)(t * 4f) % 2 == 0) ? side : sideL;
                        if (t > 0.8f) col = sideD;
                        if (t < 0.12f) col = Lerp(sideL, C(220, 200, 160), 0.4f);                  // mép trên mạn bắt nắng
                        if (((int)(u * 14f + 40)) % 5 == 0) col = sideD;
                        if (rnd.NextDouble() < 0.05) col = rnd.NextDouble() < 0.5 ? moss : mossD;
                        hit = true;
                    }
                    else if (Mathf.Abs(v) <= hw)
                    {
                        float k = Mathf.Abs(v) / hw;
                        bool rail = k > 0.86f;
                        bool holeA = WreckEll(u + 0.05f, v / B + 0.05f, 0.26f, 0.62f);       // boong thủng giữa tàu
                        if (rail) col = k > 0.94f ? ink : (v < 0 ? deckL : deckD);
                        else if (holeA)
                        {
                            col = hole;
                            if (((int)((u + 1f) * 40f)) % 4 == 0) col = ((int)(v * 2f)) % 3 == 0 ? rib : C(120, 88, 56);   // khung sườn lộ ra
                        }
                        else
                        {
                            float plank = (v / 4.2f + 30f) % 1f;
                            col = plank < 0.18f ? deckD : (((int)(u * 11f + 40)) % 4 == 0 ? deckL : deck);
                            if (rnd.NextDouble() < 0.04) col = deckD;
                            if (rnd.NextDouble() < 0.008) col = barn;
                            if (k > 0.66f) col = Lerp(col, ink, (k - 0.66f) / 0.2f * 0.55f);             // khuất sát mạn
                            if (plank > 0.5f && plank < 0.58f && ((int)(u * 30f + 90)) % 9 < 3) col = Lerp(col, C(236, 220, 186), 0.5f);   // vệt ướt
                            if (WreckEll(u + 0.05f, v / B + 0.05f, 0.3f, 0.7f)) col = Lerp(col, hole, 0.35f);   // mép lỗ thủng tối
                        }
                        hit = true;
                    }
                    if (!hit) continue;
                    if (sink > 0f) { col = Lerp(col, water, 0.35f + 0.5f * sink); col.a = (byte)(240 - 140 * sink); }
                    c.Set(x, y, col);
                }
            Outline1(c, ink);
            var shade = new bool[WreckW * WreckH];
            for (int y = 0; y < WreckH; y++)
                for (int x = 0; x < WreckW; x++)
                {
                    var g = c.Get(x - 6, y - 5);
                    if (g.a > 200 && c.Get(x, y).a == 0) shade[y * WreckW + x] = true;
                }
            for (int i = 0; i < shade.Length; i++) if (shade[i]) c.Set(i % WreckW, i / WreckW, C(6, 36, 50, 120));
            // gốc cột buồm gãy + cột đổ xuống nước (đầu chìm nhạt)
            int mx = 70, my = 44;
            c.Rect(mx - 2, my - 8, 4, 9, side); c.Rect(mx - 2, my - 8, 1, 9, sideL); c.Rect(mx - 2, my - 9, 4, 1, C(220, 190, 140));
            for (int i = 0; i <= 70; i++)
            {
                int x = mx - i, y = my - 10 - i / 3;
                var col = i > 46 ? Lerp(side, water, 0.6f) : (i % 6 == 0 ? sideD : sideL);
                if (i > 46) col.a = 150;
                c.Set(x, y, col); c.Set(x, y + 1, i > 46 ? col : side);
            }
            // buồm rách vắt từ cột xuống nước
            Color32 sail = C(232, 220, 190), sailD = C(186, 170, 140);
            for (int i = 0; i < 34; i++)
                for (int j = 0; j < 16 - i / 4; j++)
                {
                    int x = mx - 14 - i, y = my - 8 - i / 3 + j;
                    if ((i * 5 + j * 7) % 13 == 0 || (j > 10 && (i + j) % 3 == 0)) continue;
                    var col = j == 0 ? sail : ((i / 3 + j) % 5 == 0 ? sailD : sail);
                    float sk = Mathf.Clamp01((i - 14) / 14f);
                    if (sk > 0f) { col = Lerp(col, water, 0.3f + 0.4f * sk); col.a = (byte)(230 - 90 * sk); }
                    c.Set(x, y, col);
                }
            WreckLine(c, mx, my - 8, 100, 38, C(96, 82, 62));       // dây buồm thõng
            WreckLine(c, 100, 38, 128, 44, C(96, 82, 62));
            WreckLine(c, 138, 40, 153, 34, sideD); WreckLine(c, 138, 41, 153, 35, sideL);   // thanh mũi
            // bọt nước thành đám dọc chỗ thân chạm nước
            var fr = new System.Random(3);
            for (int k = 0; k < 26; k++)
            {
                float u = -0.95f + k * 0.075f; float v = (k % 2 == 0 ? 1 : -1) * (half(u) + (k % 2 == 0 ? sideH + 1f : 1f));
                float fx = cx + u * L * ca - v * sa, fy = cy + u * L * sa + v * ca;
                int n = 3 + fr.Next(5);
                for (int i = 0; i < n; i++)
                {
                    int x = Mathf.RoundToInt(fx + fr.Next(-3, 4)), y = Mathf.RoundToInt(fy + fr.Next(-1, 2));
                    if (c.Get(x, y).a > 200) continue;
                    c.Set(x, y, C(232, 246, 250, (byte)(170 + fr.Next(70))));
                }
            }
            return c;
        }

        /// Viền 1 px màu tối quanh phần đặc (phần chìm mờ không bị viền).
        static void Outline1(PixelCanvas c, Color32 ink)
        {
            var mark = new bool[c.W * c.H];
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    if (c.Get(x, y).a < 230) continue;
                    if (c.Get(x - 1, y).a < 200 || c.Get(x + 1, y).a < 200 || c.Get(x, y - 1).a < 200 || c.Get(x, y + 1).a < 200) mark[y * c.W + x] = true;
                }
            for (int i = 0; i < mark.Length; i++) if (mark[i]) c.Set(i % c.W, i / c.W, ink);
        }

        static void WreckLine(PixelCanvas c, int x0, int y0, int x1, int y1, Color32 col)
        {
            int n = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= n; i++) c.Set(x0 + (x1 - x0) * i / Mathf.Max(1, n), y0 + (y1 - y0) * i / Mathf.Max(1, n), col);
        }

        static bool WreckEll(float a, float b, float ra, float rb) => (a * a) / (ra * ra) + (b * b) / (rb * rb) <= 1f;

#if UNITY_EDITOR
        /// Rương kho báu 14×12: đóng (ánh vàng lấp lánh qua khe) hoặc mở (đồng xu + kim cương).
        public static PixelCanvas WreckChest(bool open, int sparkle)
        {
            var c = new PixelCanvas(14, 14);
            Color32 wood = C(132, 84, 46), woodD = C(86, 52, 30), band = C(232, 188, 80), bandD = C(168, 120, 44), gold = C(255, 214, 90);
            c.Rect(1, 6, 12, 7, wood); c.Rect(1, 12, 12, 1, woodD);
            c.Rect(1, 8, 12, 1, woodD);
            c.Rect(3, 6, 1, 7, band); c.Rect(10, 6, 1, 7, band);
            if (!open)
            {
                c.Rect(1, 3, 12, 3, wood); c.Rect(2, 2, 10, 1, wood); c.Rect(1, 5, 12, 1, woodD);
                c.Rect(3, 2, 1, 4, band); c.Rect(10, 2, 1, 4, band);
                c.Rect(6, 5, 2, 3, bandD); c.Set(6, 6, gold);                 // khoá
                if (sparkle % 2 == 0) { c.Set(9, 5, C(255, 250, 200)); c.Set(4, 5, gold); }
            }
            else
            {
                c.Rect(2, 0, 10, 3, woodD); c.Rect(3, 0, 1, 3, bandD); c.Rect(10, 0, 1, 3, bandD);   // nắp bật ra sau
                c.Rect(2, 4, 10, 3, gold); c.Set(3, 4, C(255, 250, 200)); c.Set(8, 5, C(255, 250, 200));
                c.Set(6, 3, C(120, 220, 255)); c.Set(7, 3, C(200, 250, 255));                         // kim cương
            }
            c.Outline(C(24, 14, 10));
            return c;
        }
#endif

        // =====================================================================
        //  XOÁY NƯỚC: elip dẹt (góc nhìn 3/4), dải bọt xoắn ốc hút vào tâm tối, 8 khung xoay
        // =====================================================================
        public const int WhirlR = 96;

#if UNITY_EDITOR
        public static PixelCanvas Whirlpool(int frame, int frames, float strength)
        {
            int w = WhirlR * 2 + 4, h = WhirlR + 4;
            var c = new PixelCanvas(w, h);
            float cx = w / 2f, cy = h / 2f;
            float ph = frame / (float)frames * Mathf.PI * 2f / 3f;               // 3 nhánh xoắn: xoay 1/3 vòng là lặp lại
            Color32 deep = C(8, 34, 52), mid = C(18, 74, 96), rim = C(38, 118, 142), foam = C(226, 244, 250), foamD = C(150, 206, 222);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / WhirlR, dy = (y + 0.5f - cy) / (WhirlR * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > 1f) continue;
                    float a = Mathf.Atan2(dy, dx);
                    // xoắn ốc logarit: càng vào trong càng xoắn chặt
                    float band = Mathf.Sin(3f * (a + Mathf.Log(Mathf.Max(0.04f, r)) * 2.6f + ph));
                    float b = (Noise.Bayer(x, y) - 0.5f) * 0.25f;
                    Color32 col = r < 0.12f ? deep : Lerp(mid, deep, Mathf.Clamp01((0.6f - r) / 0.5f));
                    if (band + b > 0.55f && r > 0.14f) col = r > 0.5f ? foam : foamD;
                    else if (band + b > 0.15f && r > 0.14f) col = Lerp(col, rim, 0.6f);
                    float edge = Mathf.Clamp01((1f - r) / 0.25f) * strength;           // mép mờ hoà vào biển
                    if (r < 0.1f) edge = strength;
                    if (edge * 0.95f < Noise.Bayer(x, y) * 0.9f + 0.05f) continue;    // mép lốm đốm (pixel art, không alpha mịn)
                    col.a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(0.55f + 0.45f * edge));
                    c.Set(x, y, col);
                }
            return c;
        }

        /// Vòng sóng báo trước xoáy (k: 0..1 lớn dần).
        public static PixelCanvas WhirlWarn(float k)
        {
            int w = WhirlR * 2 + 4, h = WhirlR + 4;
            var c = new PixelCanvas(w, h);
            float cx = w / 2f, cy = h / 2f;
            for (int ring = 0; ring < 3; ring++)
            {
                float rr = (0.25f + 0.25f * ring + 0.25f * k) % 1f;
                int steps = 160;
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    if ((i + ring * 7) % 4 == 0) continue;
                    int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * WhirlR * rr), y = Mathf.RoundToInt(cy + Mathf.Sin(a) * WhirlR * 0.5f * rr);
                    c.Set(x, y, C(220, 242, 250, (byte)(220 * (1f - rr))));
                }
            }
            return c;
        }
#endif

        // ---------------- vòng vàng báo vùng nhặt kho báu ----------------
        public const int TreasureRX = 120, TreasureRY = 68;     // bao quanh cả xác tàu (thân ±66 × ±35)

#if UNITY_EDITOR
        /// Elip vàng nét đứt nằm trên mặt nước quanh rương; frame xoay nét đứt, pulse 0..1 làm sáng/viền sáng phập phồng.
        /// Thuyền đi vào trong elip này là nhặt được kho báu.
        public static PixelCanvas TreasureRing(int frame, int frames, float pulse)
        {
            int w = TreasureRX * 2 + 8, h = TreasureRY * 2 + 8;
            var c = new PixelCanvas(w, h);
            float cx = w / 2f, cy = h / 2f;
            Color32 gold = C(255, 214, 72), goldL = C(255, 246, 170), goldD = C(196, 132, 30);
            float rot = frame / (float)frames;
            // quầng sáng mờ phía trong vòng (lấp lánh nhẹ trên nước)
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / TreasureRX, dy = (y + 0.5f - cy) / TreasureRY, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 1f && d > 0.86f && Noise.Bayer(x, y) < (d - 0.86f) * 1.6f * (0.5f + 0.5f * pulse))
                        c.Set(x, y, C(255, 224, 110, 70));
                }
            // vòng chính: 2 px, 12 nét đứt xoay vòng, mép dưới (gần người xem) dày & sáng hơn
            int steps = 1400;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps, a = t * Mathf.PI * 2f;
                float seg = (t + rot / 26f) * 26f % 1f;
                if (seg > 0.72f) continue;                                    // khe hở giữa các nét
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                int x = Mathf.RoundToInt(cx + ca * TreasureRX - 0.5f), y = Mathf.RoundToInt(cy + sa * TreasureRY - 0.5f);
                Color32 col = seg < 0.16f ? goldL : (sa < -0.2f ? goldD : gold);   // đầu nét sáng, cung xa tối hơn
                c.Set(x, y - 1, seg < 0.16f ? C(255, 255, 220) : goldL);          // mép trên sáng
                c.Set(x, y, col);
                c.Set(x, y + 1, col);
                c.Set(x, y + 2, sa > 0f ? goldD : C(150, 96, 24, 200));           // bề dày + bóng
                if (c.Get(x, y + 3).a == 0) c.Set(x, y + 3, C(40, 24, 0, 90));     // viền tối mờ cho nổi trên nền gỗ
                if (pulse > 0.6f && seg < 0.08f) c.Set(x, y - 2, C(255, 255, 230, (byte)(255 * (pulse - 0.6f) / 0.4f)));
            }
            // 4 tia lấp lánh hình chữ thập xoay theo vòng
            for (int k = 0; k < 6; k++)
            {
                float a = (k / 6f + rot / 3f) * Mathf.PI * 2f;
                int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * TreasureRX), y = Mathf.RoundToInt(cy + Mathf.Sin(a) * TreasureRY) - 1;
                byte al = (byte)(140 + 115 * pulse);
                c.Set(x, y - 2, C(255, 255, 230, al)); c.Set(x, y + 2, C(255, 255, 230, al));
                c.Set(x - 2, y, C(255, 255, 230, al)); c.Set(x + 2, y, C(255, 255, 230, al));
                c.Set(x, y - 1, C(255, 250, 200)); c.Set(x, y + 1, C(255, 250, 200)); c.Set(x - 1, y, C(255, 250, 200)); c.Set(x + 1, y, C(255, 250, 200));
                c.Set(x, y, C(255, 255, 255));
            }
            return c;
        }
#endif

        // ---------------- biểu tượng có khối + viền vàng nhấp nháy (rương kho báu) ----------------
        public const int IconFrames = 4;

#if UNITY_EDITOR
        /// Tô khối kiểu vát cạnh: pixel nào phía trên-trái để trống → mặt sáng; phía dưới-phải trống → mặt tối; còn lại tông giữa.
        /// pal: 0 sáng nhất, 1 sáng, 2 giữa, 3 tối. Chỉ đổi những pixel có màu đánh dấu key.
        static void IconBevel(PixelCanvas c, Color32 key, Color32[] pal)
        {
            var src = new Color32[c.W * c.H];
            for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) src[y * c.W + x] = c.Get(x, y);
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < c.W && y < c.H && src[y * c.W + x].a > 0;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    var p = src[y * c.W + x];
                    if (p.a == 0 || p.r != key.r || p.g != key.g || p.b != key.b) continue;
                    bool ul = !Solid(x - 1, y) || !Solid(x, y - 1), ul2 = !Solid(x - 1, y - 1);
                    bool dr = !Solid(x + 1, y) || !Solid(x, y + 1), dr2 = !Solid(x + 1, y + 1);
                    c.Set(x, y, ul ? pal[0] : dr ? pal[3] : ul2 ? pal[1] : dr2 ? pal[3] : pal[2]);
                }
        }

        static Color32 IconRim(int frame) =>
            frame % 4 == 0 ? C(255, 236, 140) : frame % 4 == 1 ? C(255, 206, 70, 220) : frame % 4 == 2 ? C(255, 255, 230) : C(255, 206, 70, 150);

        public const int ChestIconW = 27, ChestIconH = 25;

        /// Rương kho báu (biểu tượng ở mép màn hình chỉ hướng tới xác tàu): nắp vòm, thân gỗ, đai vàng, ổ khoá,
        /// ánh vàng hắt ra khe nắp, sao lấp lánh đổi chỗ theo frame, viền ngoài vàng/trắng nhấp nháy.
        public static PixelCanvas ChestIcon(int frame)
        {
            var c = new PixelCanvas(ChestIconW, ChestIconH);
            Color32 wood = C(1, 2, 3), lid = C(4, 5, 6), gold = C(7, 8, 9);
            Color32[] woodP = { C(196, 126, 72), C(168, 102, 56), C(132, 78, 42), C(86, 50, 30) };
            Color32[] lidP = { C(240, 178, 110), C(214, 146, 82), C(178, 112, 60), C(112, 66, 36) };
            Color32[] goldP = { C(255, 246, 170), C(255, 216, 90), C(226, 168, 48), C(150, 98, 28) };
            int x0 = 4, x1 = 22;
            // nắp vòm (nửa elip) y 3..10
            for (int y = 3; y <= 10; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float ex = (x - 13f) / 9.5f, ey = (y - 10.5f) / 7.5f;
                    if (ex * ex + ey * ey <= 1f) c.Set(x, y, lid);
                }
            // thân y 11..21
            for (int y = 11; y <= 21; y++) for (int x = x0; x <= x1; x++) c.Set(x, y, wood);
            IconBevel(c, lid, lidP);
            IconBevel(c, wood, woodP);
            // ván gỗ ngang trên thân
            for (int x = x0 + 1; x < x1; x++) { c.Set(x, 15, woodP[3]); c.Set(x, 18, woodP[3]); }
            // khe nắp: ánh vàng hắt ra
            for (int x = x0; x <= x1; x++) c.Set(x, 11, (x + frame) % 3 == 0 ? C(255, 250, 200) : C(255, 214, 90));
            // đai vàng dọc + viền dưới
            for (int y = 3; y <= 21; y++)
                foreach (int bx in new[] { 7, 8, 18, 19 })
                    if (c.Get(bx, y).a > 0) c.Set(bx, y, gold);
            for (int x = x0; x <= x1; x++) c.Set(x, 21, gold);
            IconBevel(c, gold, goldP);
            // ổ khoá
            c.Rect(11, 12, 5, 5, goldP[1]); c.Rect(11, 12, 5, 1, goldP[0]); c.Rect(11, 16, 5, 1, goldP[3]); c.Set(15, 13, goldP[2]);
            c.Set(13, 14, C(40, 26, 18)); c.Set(13, 15, C(40, 26, 18));
            c.Outline(C(18, 14, 20));
            c.Outline(IconRim(frame));
            // sao lấp lánh (không viền), đổi chỗ theo frame
            int sx = frame % 2 == 0 ? 21 : 6, sy = frame % 2 == 0 ? 3 : 6;
            Color32 st = C(255, 255, 236);
            c.Set(sx, sy, st); c.Set(sx - 1, sy, C(255, 240, 160, 200)); c.Set(sx + 1, sy, C(255, 240, 160, 200));
            c.Set(sx, sy - 1, C(255, 240, 160, 200)); c.Set(sx, sy + 1, C(255, 240, 160, 200));
            return c;
        }
#endif

    }
}
