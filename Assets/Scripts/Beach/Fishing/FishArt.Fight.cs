using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// Thanh vòng cung khi kéo cá: hai đầu đỏ, giữa xanh, vạch trắng, vòng tiến độ bên trong.
    public static partial class FishArt
    {
        public const int ArcW = 116, ArcH = 48;
        const float ArcCx = 58f, ArcTop = 12f, ArcR = 70f, ArcHalf = 42f * Mathf.Deg2Rad;
        const float BarHalf = 5.6f, MarkerHalf = 8.6f, MeterR = 10f;       // thanh dày hơn (vòm cao hơn) cho chỗ "cục phình"
        const float ArcLenPx = 2f * 42f * Mathf.Deg2Rad * 70f;             // chiều dài thanh theo px (đổi u → px)

        /// <param name="marker">vị trí vạch trắng 0..1 (trái → phải)</param>
        /// <param name="green">bề rộng vùng xanh (tỉ lệ thanh), nằm giữa</param>
        /// <param name="progress">thanh thời gian 0..1 (vòng trong)</param>
        /// <param name="inGreen">vạch đang nằm trong vùng xanh</param>
        /// <param name="danger">-1: sắp sổng (thanh thời gian gần hết)</param>
        /// <param name="blink">pha nhấp nháy</param>
        /// <param name="streak">đang giữ liền trong vùng xanh đủ lâu (chuỗi)</param>
        /// <param name="bulges">cá giằng: vị trí (0..1) các "cục phình đỏ" đang chạy dọc thanh tới húc vạch trắng – mỗi cục = một cú giật</param>
        /// <param name="hitGlow">0..1: vừa bị húc – viền thanh tỏa đỏ</param>
        /// Vòng trong = thanh thời gian: bắt đầu ở giữa, màu theo vị trí (trái đỏ → giữa vàng → phải xanh);
        /// đầy sang phải = được cá, lùi hết về trái = cá sổng. Vạch mờ ở giữa đánh dấu điểm xuất phát.
        public static void DrawFightArc(PixelCanvas c, float marker, float green, float progress, bool inGreen, int danger, bool blink,
                                        bool streak = false, float[] bulges = null, int bulgeCount = 0, float hitGlow = 0f,
                                        float calm = 0f, int guide = -1, float greenCenter = 0.5f)
        {
            c.Clear();
            Color32 ink = C(16, 12, 26), track = C(30, 36, 60, 235);
            Color32 gr = C(92, 226, 84), yel = C(250, 214, 70), org = C(244, 140, 50), red = C(232, 70, 60), hot = C(255, 168, 150);
            Color32 bulgeC = C(176, 18, 52), bulgeHi = C(255, 96, 120), bulgeInk = C(56, 0, 18);   // đỏ thẫm sẫm, khác hẳn đầu thanh đỏ cam
            Color32 rim = Lerp(ink, C(255, 60, 46), Mathf.Clamp01(hitGlow));
            if (calm > 0f) rim = Lerp(rim, C(110, 176, 236), Mathf.Clamp01(calm) * 0.85f);    // cá mệt: viền dịu xanh
            float g0 = greenCenter - green / 2f, g1 = greenCenter + green / 2f;
            float am = (marker * 2f - 1f) * ArcHalf;
            float cyc = ArcTop + ArcR;

            for (int y = 0; y < ArcH; y++)
                for (int x = 0; x < ArcW; x++)
                {
                    float dx = x + 0.5f - ArcCx, dy = y + 0.5f - cyc;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dx, -dy);
                    float dr = r - ArcR;
                    float over = (Mathf.Abs(a) - ArcHalf) * ArcR;       // px vượt quá đầu thanh
                    if (over > 1.2f) continue;
                    float u = (a / ArcHalf + 1f) * 0.5f;

                    // cục phình: thanh nở dày ra (trong + ngoài) quanh vị trí mỗi cục, đầu cục tròn
                    float swell = 0f;
                    for (int i = 0; i < bulgeCount; i++)
                    {
                        float dpx = Mathf.Abs(u - bulges[i]) * ArcLenPx;
                        float k = 1f - (dpx / 5.5f) * (dpx / 5.5f);
                        if (k > swell) swell = k;
                    }
                    float half = BarHalf + 3f * swell;

                    // vạch trắng
                    float mdist = Mathf.Abs(a - am) * ArcR;
                    if (mdist <= 2.4f && Mathf.Abs(dr) <= MarkerHalf)
                    {
                        c.Set(x, y, mdist <= 1.3f && Mathf.Abs(dr) <= MarkerHalf - 1.1f ? C(255, 255, 255) : ink);
                        continue;
                    }

                    // thanh chính (+ cục phình)
                    if (Mathf.Abs(dr) <= half)
                    {
                        if (Mathf.Abs(dr) > half - 1.1f || over > 0f) { c.Set(x, y, swell > 0.05f ? bulgeInk : rim); continue; }
                        float b = (Noise.Bayer(x, y) - 0.5f) * 0.03f;
                        float d = u < g0 ? g0 - u : u > g1 ? u - g1 : 0f;     // khoảng cách tới vùng xanh
                        Color32 col = d <= 0f ? gr : d + b < 0.035f ? yel : d + b < 0.085f ? org : red;
                        if (d > 0f && danger < 0 && blink && u < 0.5f) col = hot;
                        if (d <= 0f && inGreen && blink) col = C(150, 250, 130);
                        if (swell > 0.05f)
                        {
                            col = Lerp(col, bulgeC, Mathf.Clamp01(swell * 2.2f));
                            if (dr > half - 2.8f && swell > 0.3f) col = bulgeHi;          // ánh sáng mép trên cục
                            if (swell > 0.85f && dr > 0.5f && dr < 2.5f) col = C(255, 220, 228);   // đốm bóng: cục căng phồng
                            c.Set(x, y, col);
                            continue;
                        }
                        if (dr > 1.5f) col = Lerp(col, C(255, 255, 255), 0.25f);
                        else if (dr < -1.5f) col = Mul(col, 0.74f);
                        c.Set(x, y, col);
                        continue;
                    }

                    // vừa bị húc: quầng đỏ tỏa ra ngoài viền thanh
                    if (hitGlow > 0f && over <= 0f && Mathf.Abs(dr) <= half + 2.2f)
                    {
                        float k = hitGlow * (1f - (Mathf.Abs(dr) - half) / 2.2f);
                        if (k * 0.9f > Noise.Bayer(x, y)) c.Set(x, y, C(255, 70, 50, (byte)Mathf.RoundToInt(80 + 140 * k)));
                        if (dr > 0f) continue;
                    }

                    // vòng trong: thanh thời gian (đỏ → vàng → xanh theo vị trí)
                    float pd = dr + MeterR;
                    if (Mathf.Abs(pd) <= 2.6f)
                    {
                        if (Mathf.Abs(pd) > 1.6f || over > 0f) { c.Set(x, y, ink); continue; }
                        Color32 fillC = u < 0.5f ? Lerp(C(232, 60, 52), C(250, 214, 70), u / 0.5f) : Lerp(C(250, 214, 70), C(92, 226, 84), (u - 0.5f) / 0.5f);
                        if (pd < -0.6f) fillC = Mul(fillC, 0.78f);                                         // nửa dưới tối hơn: có khối
                        if (inGreen && blink) fillC = Lerp(fillC, C(255, 255, 255), 0.25f);
                        if (u <= progress && u > progress - 0.025f) fillC = streak && blink ? C(255, 255, 255) : Lerp(fillC, C(255, 255, 255), 0.6f);  // đầu thanh
                        if (u <= progress && progress < 0.2f && blink) fillC = Lerp(fillC, C(255, 200, 190), 0.5f);    // sắp sổng: nháy
                        Color32 tr = Mathf.Abs(u - 0.5f) < 0.008f ? C(110, 116, 150, 235) : track;           // vạch xuất phát ở giữa
                        c.Set(x, y, u <= progress ? fillC : tr);
                    }
                }

            // hướng dẫn (con cá đầu): ba mũi tên "›››" chạy từ vạch trắng sang phải – chạm là vạch đi về phía này
            if (guide >= 0) GuideArrows(c, marker, guide % 4, cyc, guide >= 4);

            // hai con cá nhỏ ở hai đầu thanh
            TinyFish(c, 6, ArcH - 7, false);
            TinyFish(c, ArcW - 7, ArcH - 7, true);
        }

        /// Vòng sáng nở ra ở chỗ ngón tay chạm (3 khung, unlit).
        public static Sprite[] TapRipple()
        {
            var frames = new Sprite[3];
            float[] radius = { 3.5f, 6f, 8.5f };
            byte[] alpha = { 255, 200, 120 };
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(21, 21);
                float r = radius[f];
                for (int y = 0; y < 21; y++)
                    for (int x = 0; x < 21; x++)
                    {
                        float d = Mathf.Sqrt((x - 10) * (x - 10) + (y - 10) * (y - 10));
                        if (Mathf.Abs(d - r) < 0.75f) c.Set(x, y, C(255, 244, 190, alpha[f]));
                        else if (f == 0 && d < 1.5f) c.Set(x, y, C(255, 255, 255, 255));
                    }
                frames[f] = c.ToSprite(10.5f, 10.5f);
            }
            return frames;
        }

        static void TinyFish(PixelCanvas c, int cx, int cy, bool flip)
        {
            Color32 w = C(240, 246, 255), ink = C(16, 12, 26);
            int s = flip ? -1 : 1;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 3; dx++)
                    if (dx * dx / 9f + dy * dy / 4f <= 1f) c.Set(cx + dx * s, cy + dy, w);
            c.Set(cx - 3 * s, cy, w); c.Set(cx - 4 * s, cy - 1, w); c.Set(cx - 4 * s, cy + 1, w);
            c.Set(cx - 5 * s, cy - 2, w); c.Set(cx - 5 * s, cy + 2, w);
            c.Set(cx + 2 * s, cy - 1, ink);
            // bọt nước
            c.Set(cx + 1 * s, cy - 4, C(200, 230, 255, 200)); c.Set(cx - 2 * s, cy - 5, C(200, 230, 255, 160));
            c.Set(cx + 4 * s, cy - 5, C(200, 230, 255, 160));
        }

        /// Mặt tròn 15×15 tô khối: thân + bóng dưới phải + đốm sáng trên trái, viền tối.
        static void FaceDisc(PixelCanvas c, int ox, int oy, Color32 fill, Color32 shade, Color32 hi, Color32 ink)
        {
            for (int y = 0; y < 15; y++)
                for (int x = 0; x < 15; x++)
                {
                    float dx = x - 7f, dy = y - 7f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 7.3f) continue;
                    Color32 col = d > 6.3f ? ink : fill;
                    if (d <= 6.3f && dx + dy > 5.5f) col = shade;                       // bóng dưới phải
                    if (d <= 6.3f && (x - 4.5f) * (x - 4.5f) + (y - 4f) * (y - 4f) < 2.3f) col = hi;   // đốm sáng
                    c.Set(ox + x, oy + y, col);
                }
        }

        static void Dots(PixelCanvas c, int ox, int oy, Color32 col, params int[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2) c.Set(ox + xy[i], oy + xy[i + 1], col);
        }

        /// Icon MẶT GIẬN DỮ phía trên thanh kéo khi cá đang điên – 2 khung: rung lắc + đỏ bừng (nhịp đập).
        public static Sprite[] MoodAngry()
        {
            var a = MoodAngryArt(); var s = new Sprite[a.Length];
            for (int i = 0; i < a.Length; i++) s[i] = a[i].ToSprite(9.5f, 8.5f);
            return s;
        }

        /// Các khung mặt giận dạng canvas (dùng lại cho cửa sổ hướng dẫn).
        public static PixelCanvas[] MoodAngryArt()
        {
            var fr = new PixelCanvas[2];
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(19, 17);
                int ox = 2 + (f == 0 ? -1 : 1), oy = 1;                    // lắc qua lại 2 px
                Color32 fill = f == 0 ? C(232, 64, 52) : C(250, 44, 40), shade = C(170, 30, 36), hi = C(255, 150, 120);
                Color32 ink = C(56, 6, 14), brow = C(60, 8, 10);
                FaceDisc(c, ox, oy, fill, shade, hi, ink);
                // lông mày chau xuống giữa
                Dots(c, ox, oy, brow, 3, 4, 4, 4, 5, 5, 6, 6,  11, 4, 10, 4, 9, 5, 8, 6);
                // mắt trợn: trắng + con ngươi
                Dots(c, ox, oy, C(255, 255, 255), 4, 7, 5, 7, 9, 7, 10, 7);
                Dots(c, ox, oy, brow, 5, 8, 4, 8, 9, 8, 10, 8);
                // miệng mếu (cung úp) + răng nghiến
                Dots(c, ox, oy, brow, 4, 12, 5, 11, 6, 10, 7, 10, 8, 10, 9, 11, 10, 12);
                Dots(c, ox, oy, C(255, 240, 230), 6, 11, 7, 11, 8, 11);
                fr[f] = c;
            }
            return fr;
        }

        /// Icon MẶT BUỒN NGỦ phía trên thanh kéo khi cá mệt – 3 khung, chữ z nhỏ bay lên bên phải.
        public static Sprite[] MoodSleep()
        {
            var a = MoodSleepArt(); var s = new Sprite[a.Length];
            for (int i = 0; i < a.Length; i++) s[i] = a[i].ToSprite(8.5f, 11.5f);          // tâm mặt (chữ z lệch phải)
            return s;
        }

        /// Các khung mặt buồn ngủ dạng canvas (dùng lại cho cửa sổ hướng dẫn).
        public static PixelCanvas[] MoodSleepArt()
        {
            string[] zBig = { "#####", "...#.", "..#..", ".#...", "#####" };
            string[] zSm = { "####", "..#.", ".#..", "####" };
            var fr = new PixelCanvas[3];
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(24, 19);
                int ox = 1, oy = 4 + (f == 1 ? 1 : 0);                     // gà gật: đầu chúi xuống 1 px
                Color32 fill = C(250, 212, 96), shade = C(206, 156, 58), hi = C(255, 244, 180);
                Color32 ink = C(70, 44, 16), line = C(96, 60, 22);
                FaceDisc(c, ox, oy, fill, shade, hi, ink);
                // mắt nhắm (︶), mí sụp
                Dots(c, ox, oy, line, 3, 7, 4, 8, 5, 8, 6, 7,  8, 7, 9, 8, 10, 8, 11, 7);
                // miệng hé tròn nhỏ
                Dots(c, ox, oy, line, 6, 11, 8, 11, 7, 10, 7, 12);
                Dots(c, ox, oy, C(150, 70, 60), 7, 11);
                // má hồng
                Dots(c, ox, oy, C(246, 150, 110), 3, 10, 11, 10);
                // chữ z bay lên
                Color32 zc = C(176, 214, 255), zd = C(16, 24, 52);
                void Glyph(string[] g, int x, int y)
                {
                    for (int j = 0; j < g.Length; j++)
                        for (int k = 0; k < g[j].Length; k++)
                            if (g[j][k] == '#')
                            {
                                c.Set(x + k, y + j, zc);
                                if (c.Get(x + k + 1, y + j + 1).a == 0) c.Set(x + k + 1, y + j + 1, zd);
                            }
                }
                Glyph(zBig, 16, 8 - f * 2);
                if (f >= 1) Glyph(zSm, 19, 2 - (f - 1) * 2);
                fr[f] = c;
            }
            return fr;
        }

        /// Ba mũi tên "›" nằm trên thanh, ngay bên phải vạch trắng; mũi tên sáng chạy lần lượt sang phải (phase 0..3).
        /// left = true: mũi tên "‹‹‹" bên TRÁI vạch (thả tay → vạch trôi về trái).
        static void GuideArrows(PixelCanvas c, float marker, int phase, float cyc, bool left = false)
        {
            string[] g = left ? new[] { "..#", ".##", "##.", ".##", "..#" } : new[] { "#..", "##.", ".##", "##.", "#.." };
            for (int k = 0; k < 3; k++)
            {
                float u = left ? marker - 0.075f - 0.06f * k : marker + 0.075f + 0.06f * k;
                if (u > 0.97f || u < 0.03f) break;
                float a = (u * 2f - 1f) * ArcHalf;
                int x0 = Mathf.RoundToInt(ArcCx + Mathf.Sin(a) * ArcR) - 1, y0 = Mathf.RoundToInt(cyc - Mathf.Cos(a) * ArcR) - 2;
                bool hot = phase == k;
                Color32 col = hot ? C(255, 255, 255) : C(255, 255, 255, 150), ink = C(16, 12, 26, hot ? (byte)255 : (byte)170);
                for (int y = 0; y < g.Length; y++)
                    for (int x = 0; x < 3; x++)
                        if (g[y][x] == '#')
                        {
                            c.Set(x0 + x + 1, y0 + y, ink);          // bóng tối lệch phải: nổi trên mọi màu thanh
                            c.Set(x0 + x, y0 + y, col);
                        }
            }
        }
    }
}
