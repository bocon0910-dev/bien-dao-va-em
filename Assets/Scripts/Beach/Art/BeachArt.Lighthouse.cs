using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Pixel art đảo hải đăng (cuối Vực thẳm, thẳng ra từ Đảo Dừa): đảo nhỏ + bến gỗ, ngọn hải đăng (đèn đã tắt, cửa xích khoá),
    /// Lão Khải (nhà thám hiểm già) + chân dung, đống lửa trại, biểu tượng chỉ hướng từ xa.
    public static partial class BeachArt
    {
        // ---------------- đảo + bến (nền, dưới mọi thứ) ----------------
        public const int IsleW = 340, IsleH = 224;
        /// Tâm đảo trong hình (ứng với Lighthouse.Center trên bản đồ).
        public const int IsleCX = 170, IsleCY = 94;

        /// Bán kính mép đảo theo góc (méo nhẹ cho tự nhiên) – dùng chung cho hình và vùng đi bộ.
        public static float IsleEdge(float ang)
        {
            return 1f + 0.08f * Mathf.Sin(ang * 3f + 0.7f) + 0.05f * Mathf.Sin(ang * 7f + 2.1f) + 0.03f * Mathf.Sin(ang * 13f);
        }
        public const float IsleRX = 122f, IsleRY = 60f;

        /// Mặt đỉnh đảo (đi bộ được) nằm trong bán kính chuẩn hoá này; từ đây tới mép là vách đá / sườn.
        public const float IslePlateau = 0.84f;

        public static PixelCanvas IsleGround()
        {
            var c = new PixelCanvas(IsleW, IsleH);
            var rnd = new System.Random(21);
            Color32 sand = C(230, 208, 160), sandL = C(246, 230, 190), sandD = C(206, 182, 134), sandDD = C(176, 152, 108),
                    grass = C(98, 148, 74), grassL = C(142, 186, 96), grassLL = C(184, 214, 120), grassD = C(66, 108, 58), grassDD = C(44, 78, 48),
                    rock = C(136, 128, 120), rockL = C(176, 168, 156), rockD = C(96, 90, 88), rockDD = C(62, 58, 62),
                    wet = C(150, 132, 100), shallow = C(70, 170, 170), shallowL = C(120, 206, 196);
            for (int y = 0; y < IsleH; y++)
                for (int x = 0; x < IsleW; x++)
                {
                    float dx = (x + 0.5f - IsleCX) / IsleRX, dy = (y + 0.5f - IsleCY) / IsleRY;
                    float r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx), e = IsleEdge(ang);
                    float q = r / e;                                         // 0 tâm … 1 mép nước
                    float bay = (Noise.Bayer(x, y) - 0.5f);
                    Color32 col;
                    if (q > 1.32f) continue;
                    if (q > 1.06f)
                    {
                        // thềm nước nông xanh ngọc quanh đảo, nhạt dần ra biển sâu; vân sáng lăn tăn (caustics)
                        float k = Mathf.Clamp01((q - 1.06f) / 0.26f);
                        float caus = Mathf.Sin(x * 0.45f + Mathf.Sin(y * 0.3f) * 2f) * Mathf.Sin(y * 0.6f + Mathf.Sin(x * 0.2f) * 2f);
                        col = caus > 0.55f ? shallowL : shallow;
                        col.a = (byte)Mathf.RoundToInt(Mathf.Lerp(200f, 0f, k + bay * 0.15f));
                        if (col.a < 16) continue;
                    }
                    else if (q > 1.0f)
                    {
                        // mép nước: cát ướt + bọt lốm đốm (không đều)
                        float fn = Mathf.Sin(x * 0.73f + y * 0.21f) + Mathf.Sin(x * 0.17f - y * 0.91f) + bay;
                        col = fn > 0.6f ? C(236, 248, 252) : fn > 0.1f ? C(196, 222, 222) : wet;
                    }
                    else if (q > IslePlateau)
                    {
                        // vách đá: phía nam (mặt quay về người xem) lộ vách đứng có vân đá; phía bắc là sườn cỏ đá sáng
                        float t = (q - IslePlateau) / (1f - IslePlateau);    // 0 mép trên … 1 chân vách
                        if (dy > -0.15f)
                        {
                            float strata = Mathf.Sin((y + Mathf.Sin(x * 0.21f) * 2.5f) * 1.25f);
                            float facing = Mathf.Clamp01(-dx * 0.7f + 0.55f);              // mặt hướng sang trái sáng hơn
                            float lit = facing * 0.75f - t * 0.35f + strata * 0.12f + bay * 0.2f;
                            col = lit > 0.5f ? rockL : lit > 0.25f ? rock : lit > 0.02f ? rockD : rockDD;
                            if (t < 0.12f) col = grassDD;                                   // mép cỏ trên vách (bóng)
                            else if (t > 0.88f) col = Lerp(rockDD, wet, 0.4f);             // chân vách ẩm
                            if (rnd.NextDouble() < 0.035) col = rnd.NextDouble() < 0.5 ? grassD : C(120, 150, 90);   // rêu bám
                        }
                        else
                        {
                            float lit = 0.55f - t * 0.4f + (-dx * 0.3f) + bay * 0.25f;
                            col = lit > 0.45f ? grass : lit > 0.25f ? grassD : rockD;
                        }
                    }
                    else
                    {
                        // mặt đỉnh: gò nhấp nhô nhẹ → đổ sáng theo độ dốc (ánh nắng từ trên-trái)
                        float hx = Mathf.Cos(x * 0.09f) * 1.2f + Mathf.Cos((x + y) * 0.05f) * 0.8f;
                        float hy = Mathf.Cos(y * 0.13f + 1f) * 1.2f + Mathf.Cos((x - y) * 0.06f) * 0.7f;
                        float lit = 0.55f + (-hx * 0.08f - hy * 0.1f) + bay * 0.22f - Mathf.Pow(q / IslePlateau, 6f) * 0.15f;
                        // thảm cỏ phía bắc quanh chân tháp
                        float gx = (x - (IsleCX + 22f)) / 82f, gy = (y - (IsleCY - 18f)) / 34f;
                        float gr = gx * gx + gy * gy + 0.3f * Mathf.Sin(x * 0.27f) * Mathf.Sin(y * 0.41f);
                        if (gr < 1f || q > IslePlateau - 0.06f)
                        {
                            // cỏ: ngọn sáng, gốc tối, từng cụm
                            bool tip = ((x * 3 + y * 7) % 5 == 0) && ((y & 1) == 0);
                            col = lit > 0.62f ? (tip ? grassLL : grassL) : lit > 0.46f ? (tip ? grassL : grass) : lit > 0.32f ? grassD : grassDD;
                            if (gr > 0.85f && gr < 1f && rnd.NextDouble() < 0.5) col = Lerp(col, sand, 0.5f);   // mép cỏ lẫn cát
                        }
                        else
                        {
                            col = lit > 0.66f ? sandL : lit > 0.48f ? sand : lit > 0.34f ? sandD : sandDD;
                            if (rnd.NextDouble() < 0.025) col = C(196, 172, 128);                      // sỏi
                            if (rnd.NextDouble() < 0.006) col = C(244, 236, 220);                      // vỏ ốc
                        }
                    }
                    c.Set(x, y, col);
                }
            // hoa dại lấm tấm trên cỏ
            for (int i = 0; i < 40; i++)
            {
                int x = IsleCX - 40 + rnd.Next(130), y = IsleCY - 46 + rnd.Next(44);
                var g = c.Get(x, y);
                if (g.g > g.r + 20 && g.a > 200) c.Set(x, y, rnd.NextDouble() < 0.5 ? C(250, 240, 140) : C(250, 250, 250));
            }

            // ---- bóng đổ (nắng từ trên-trái → bóng về dưới-phải) ----
            int tx = IsleCX + 30, ty = IsleCY - 22;                      // chân tháp
            ShadowPoly(c, tx - 20, ty - 4, tx + 18, ty - 4, tx + 70, ty + 34, tx + 40, ty + 38, 90);   // bóng tháp dài
            ShadowEllipse(c, IsleCX - 62 + 2, IsleCY + 5, 7, 2, 90);       // bóng Lão Khải
            // nền đá chân tháp: đá lát + bóng khuất ngay chân tường
            for (int y = -12; y <= 12; y++)
                for (int x = -26; x <= 26; x++)
                {
                    float d = (x * x) / 676f + (y * y) / 144f;
                    if (d > 1f) continue;
                    bool joint = ((x + (y / 4 % 2) * 3 + 40) % 7 == 0) || ((y + 40) % 4 == 0);
                    Color32 col = d > 0.84f ? rockDD : joint ? rockD : (x < 0 ? rockL : rock);
                    if (y < 0 && d < 0.5f) col = Lerp(col, rockDD, 0.35f);       // khuất sau tháp
                    c.Set(tx + x, ty - 6 + y, col);
                }
            // vòng đá đống lửa + ánh lửa hắt lên cát
            int fx = IsleCX - 40, fy = IsleCY + 6;
            for (int y = -14; y <= 14; y++)
                for (int x = -22; x <= 22; x++)
                {
                    float d = (x * x) / 484f + (y * y) / 196f;
                    if (d > 1f) continue;
                    var g = c.Get(fx + x, fy + y);
                    if (g.a < 200) continue;
                    float k = (1f - d) * 0.35f;
                    if (Noise.Bayer(fx + x, fy + y) < k * 1.6f) c.Set(fx + x, fy + y, Lerp(g, C(255, 200, 120), k));
                }
            for (int i = 0; i < 10; i++)
            {
                float a2 = i * Mathf.PI * 2f / 10f;
                int x = fx + Mathf.RoundToInt(Mathf.Cos(a2) * 7f), y = fy + Mathf.RoundToInt(Mathf.Sin(a2) * 3.5f);
                c.Rect(x - 1, y - 1, 3, 2, C(110, 104, 100)); c.Set(x - 1, y - 1, C(176, 170, 162)); c.Set(x + 1, y, C(70, 64, 62));
            }
            c.Rect(fx - 4, fy - 1, 9, 3, C(52, 40, 34)); c.Set(fx - 1, fy, C(200, 80, 40)); c.Set(fx + 2, fy - 1, C(240, 140, 60));   // than hồng
            // khúc gỗ trôi dạt + mái chèo cũ cạnh lửa
            for (int i = 0; i < 16; i++) { c.Set(fx - 30 + i, fy + 14 + i / 6, C(138, 104, 72)); c.Set(fx - 30 + i, fy + 15 + i / 6, C(92, 66, 46)); }
            // đá ven đảo (có bóng)
            // ---- bến gỗ: bậc thang qua vách + cầu tàu dài ra nước, bóng cầu tàu đổ xuống nước ----
            Color32 plank = C(164, 118, 74), plankL = C(196, 150, 98), plankD = C(112, 76, 48), plankDD = C(74, 50, 34), post = C(80, 56, 40);
            int py0 = IsleCY + 50, py1 = IsleH - 2;
            for (int y = py0; y < py1; y++)
            {
                // bóng cầu tàu trên mặt nước
                for (int x = IsleCX + 10; x <= IsleCX + 14; x++) if (y > IsleCY + 64) { var g = c.Get(x, y); if (g.a < 230) c.Set(x, y, C(6, 36, 50, 110)); }
                for (int x = IsleCX - 9; x <= IsleCX + 9; x++)
                {
                    bool stair = y < IsleCY + 64;                                   // bậc thang xuống vách
                    bool seam = stair ? (y - py0) % 3 == 0 : (y - IsleCY) % 5 == 0;
                    Color32 col = seam ? plankDD : (x == IsleCX - 9 ? plankL : x == IsleCX + 9 ? plankDD : ((y + x / 6) % 7 == 0 ? plankL : plank));
                    if (!seam && x > IsleCX + 5) col = Lerp(col, plankD, 0.4f);   // nửa phải ván khuất sáng
                    if (!stair && (x * 7 + y * 3) % 23 == 0) col = plankD;          // vân gỗ / đinh
                    c.Set(x, y, col);
                }
            }
            for (int k = 0; k < 4; k++)
            {
                int py = IsleCY + 68 + k * 30;
                if (py > IsleH - 8) break;
                foreach (int px in new[] { IsleCX - 11, IsleCX + 9 })
                {
                    c.Rect(px, py, 3, 7, post); c.Set(px, py, C(132, 98, 68)); c.Rect(px + 2, py, 1, 7, plankDD);
                    c.Set(px, py + 7, C(236, 248, 252, 200)); c.Set(px + 2, py + 7, C(236, 248, 252, 200));   // bọt quanh cọc
                }
            }
            return c;
        }

        static void ShadowPoly(PixelCanvas c, int x0, int y0, int x1, int y1, int x2, int y2, int x3, int y3, byte alpha)
        {
            int minX = Mathf.Min(Mathf.Min(x0, x1), Mathf.Min(x2, x3)), maxX = Mathf.Max(Mathf.Max(x0, x1), Mathf.Max(x2, x3));
            int minY = Mathf.Min(Mathf.Min(y0, y1), Mathf.Min(y2, y3)), maxY = Mathf.Max(Mathf.Max(y0, y1), Mathf.Max(y2, y3));
            var poly = new[] { new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x2, y2), new Vector2(x3, y3) };
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = 3; i < 4; j = i++)
                        if ((poly[i].y > y) != (poly[j].y > y) && x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                    if (!inside) continue;
                    Darken(c, x, y, alpha);
                }
        }

        static void ShadowEllipse(PixelCanvas c, int cx, int cy, int rx, int ry, byte alpha)
        {
            for (int y = -ry; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                    if ((x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry) <= 1f) Darken(c, cx + x, cy + y, alpha);
        }

        static void Darken(PixelCanvas c, int x, int y, byte alpha)
        {
            var g = c.Get(x, y);
            if (g.a < 200) return;
            float k = alpha / 255f;
            c.Set(x, y, new Color32((byte)(g.r * (1 - k) + 20 * k), (byte)(g.g * (1 - k) + 34 * k), (byte)(g.b * (1 - k) + 60 * k), g.a));   // bóng ngả lạnh
        }

        static void Boulder(PixelCanvas c, int cx, int cy, int rx, int ry, int seed)
        {
            var rnd = new System.Random(seed);
            ShadowEllipse(c, cx + rx / 2 + 2, cy + 1, rx, Mathf.Max(2, ry / 2), 100);
            for (int y = -ry - 2; y <= ry; y++)
                for (int x = -rx; x <= rx; x++)
                {
                    float d = (x * x) / (float)(rx * rx) + (y * y) / (float)(ry * ry);
                    if (d > 1f) continue;
                    float lit = (-x * 0.6f - y * 0.8f) / rx;
                    Color32 col = d > 0.82f ? C(62, 58, 64) : lit > 0.55f ? C(206, 202, 194) : lit > 0.2f ? C(170, 166, 160) : lit > -0.25f ? C(132, 128, 126) : C(96, 92, 96);
                    if (rnd.NextDouble() < 0.05) col = C(96, 124, 76);                // rêu
                    c.Set(cx + x, cy + y - 2, col);
                }
        }

        // ---------------- ngọn hải đăng (sprite riêng – xếp lớp với người đi quanh) ----------------
        public const int TowerW = 60, TowerH = 150;

        public static PixelCanvas Tower()
        {
            var c = new PixelCanvas(TowerW, TowerH);
            Color32 ink = C(22, 18, 26);
            float cx = TowerW / 2f;
            int baseY = TowerH - 6, bodyTop = 34;
            // bảng màu trụ: 6 tông cho trắng và đỏ (sáng ấm → tối lạnh)
            Color32[] W = { C(255, 252, 244), C(242, 238, 228), C(222, 218, 208), C(192, 188, 184), C(150, 150, 158), C(110, 112, 128) };
            Color32[] Rd = { C(242, 118, 96), C(222, 82, 70), C(196, 58, 52), C(160, 42, 42), C(118, 34, 40), C(84, 28, 40) };
            for (int y = bodyTop; y <= baseY; y++)
            {
                float t = (baseY - y) / (float)(baseY - bodyTop);
                float hw = Mathf.Lerp(22f, 14f, t);
                int band = (int)((baseY - y) / 18f);
                bool red = band % 2 == 1;
                for (int x = 0; x < TowerW; x++)
                {
                    float k = (x + 0.5f - cx) / hw;
                    if (Mathf.Abs(k) > 1f) continue;
                    // pháp tuyến trụ: nz = √(1−k²); nắng từ trái-trên + vệt sáng phản chiếu + ánh trời lạnh hắt mép phải
                    float nz = Mathf.Sqrt(1f - k * k);
                    float lit = Mathf.Clamp01(-k * 0.55f + nz * 0.55f + 0.05f);
                    float spec = Mathf.Exp(-Mathf.Pow((k + 0.45f) / 0.08f, 2f));
                    lit += spec * 0.35f + (Noise.Bayer(x, y) - 0.5f) * 0.12f;
                    if (y > baseY - 10) lit -= (y - (baseY - 10)) * 0.04f;                    // tối dần sát chân (bóng khuất)
                    if (y < bodyTop + 6) lit -= (bodyTop + 6 - y) * 0.06f;                    // bóng ban công đổ xuống
                    int idx = lit > 0.92f ? 0 : lit > 0.75f ? 1 : lit > 0.55f ? 2 : lit > 0.36f ? 3 : lit > 0.18f ? 4 : 5;
                    var pal = red ? Rd : W;
                    Color32 col = pal[idx];
                    // mạch gạch: hàng ngang mỗi 6 px, mạch đứng so le
                    int row = (baseY - y) / 6;
                    bool hj = (baseY - y) % 6 == 0;
                    bool vj = ((int)((k + 1f) * 9f) + row * 3) % 6 == 0 && !hj;
                    if (hj || vj) col = pal[Mathf.Min(5, idx + 1)];
                    if (Mathf.Abs(k) > 0.94f) col = ink;
                    c.Set(x, y, col);
                }
            }
            // vệt rỉ / bụi chảy dưới cửa sổ và dưới ban công
            int[] streakX = { (int)cx - 2, (int)cx + 1, (int)cx + 6, (int)cx - 8 };
            foreach (int sx in streakX)
                for (int y = 0; y < 18; y++)
                {
                    int yy = (sx == (int)cx - 8 || sx == (int)cx + 6) ? bodyTop + 4 + y : baseY - 70 + y;
                    var g = c.Get(sx, yy);
                    if (g.a < 200 || Noise.Bayer(sx, yy) > 0.85f - y * 0.04f) continue;
                    c.Set(sx, yy, Lerp(g, C(140, 96, 64), 0.35f - y * 0.015f));
                }
            // rêu xanh ở chân tháp
            var rnd = new System.Random(4);
            for (int y = baseY - 9; y <= baseY; y++)
                for (int x = 0; x < TowerW; x++)
                {
                    var g = c.Get(x, y);
                    if (g.a < 200 || g.r == ink.r) continue;
                    if (rnd.NextDouble() < (y - (baseY - 9)) * 0.06f) c.Set(x, y, rnd.NextDouble() < 0.5 ? C(80, 116, 62) : C(56, 88, 52));
                }
            // cửa gỗ bị xích + ổ khoá (lõm vào: viền tối trên-trái, sáng dưới-phải)
            int dx0 = (int)cx - 6, dy0 = baseY - 18;
            c.Rect(dx0 - 2, dy0 - 2, 16, 21, C(60, 50, 50)); c.Rect(dx0 - 1, dy0 - 1, 14, 20, ink);
            for (int y = 0; y < 18; y++)
                for (int x = 0; x < 12; x++)
                {
                    Color32 col = (x % 4 == 0) ? C(78, 50, 32) : (x < 6 ? C(128, 86, 52) : C(104, 68, 42));
                    if (y < 2) col = C(58, 38, 26);                                   // khuất dưới lanh tô
                    c.Set(dx0 + x, dy0 + y, col);
                }
            c.Rect(dx0, dy0 + 3, 12, 1, C(70, 72, 80)); c.Rect(dx0, dy0 + 14, 12, 1, C(70, 72, 80));          // nẹp sắt
            c.Set(dx0 + 1, dy0 + 3, C(150, 154, 162)); c.Set(dx0 + 10, dy0 + 14, C(150, 154, 162));
            for (int i = 0; i < 12; i++)
            {
                c.Set(dx0 + i, dy0 + 4 + i * 10 / 12, i % 2 == 0 ? C(196, 200, 208) : C(120, 124, 134));          // xích chéo (mắt xích)
                c.Set(dx0 + 11 - i, dy0 + 4 + i * 10 / 12, i % 2 == 1 ? C(196, 200, 208) : C(120, 124, 134));
            }
            c.Rect(dx0 + 4, dy0 + 8, 4, 5, C(196, 150, 50)); c.Set(dx0 + 4, dy0 + 8, C(255, 226, 120)); c.Set(dx0 + 5, dy0 + 10, C(70, 44, 16));   // ổ khoá
            c.Rect(dx0 + 5, dy0 + 6, 2, 2, C(150, 154, 162));
            // cửa sổ nhỏ: khung đá sáng, kính tối có phản sáng
            foreach (int wy in new[] { baseY - 46, baseY - 80 })
            {
                c.Rect((int)cx - 4, wy - 1, 8, 10, C(176, 170, 160)); c.Rect((int)cx - 3, wy, 6, 8, ink);
                c.Rect((int)cx - 2, wy + 1, 4, 6, C(34, 42, 60)); c.Set((int)cx - 2, wy + 1, C(120, 140, 170)); c.Set((int)cx - 1, wy + 2, C(80, 96, 124));
                c.Rect((int)cx - 4, wy + 9, 8, 1, C(120, 116, 110));                                              // bậu cửa
            }
            // ban công: sàn có độ dày, lan can từng chấn song, bóng dưới sàn
            int gy = bodyTop - 2;
            c.Rect((int)cx - 21, gy, 42, 2, C(84, 80, 88)); c.Rect((int)cx - 21, gy + 2, 42, 2, C(44, 40, 48)); c.Rect((int)cx - 21, gy, 42, 1, C(130, 126, 134));
            for (int x = (int)cx - 20; x <= (int)cx + 20; x += 3) { c.Rect(x, gy - 7, 1, 7, C(64, 60, 70)); c.Set(x, gy - 7, C(120, 116, 126)); }
            c.Rect((int)cx - 21, gy - 8, 42, 1, C(110, 106, 116)); c.Rect((int)cx - 21, gy - 7, 42, 1, C(56, 52, 62));
            // phòng đèn: kính tối, khung kim loại, vệt phản sáng chéo, bóng đèn tắt bên trong
            int ly = gy - 19;
            c.Rect((int)cx - 12, ly, 24, 17, ink);
            for (int y = 1; y < 16; y++)
                for (int x = -11; x <= 10; x++)
                {
                    Color32 col = C(30, 40, 58);
                    if (((x + y) % 9 == 0) || ((x + y + 1) % 9 == 0 && x < 0)) col = C(96, 118, 150);    // phản sáng chéo
                    c.Set((int)cx + x, ly + y, col);
                }
            for (int x = (int)cx - 11; x <= (int)cx + 10; x += 5) c.Rect(x, ly + 1, 1, 15, C(78, 78, 90));
            c.Rect((int)cx - 4, ly + 7, 8, 7, C(60, 56, 52)); c.Rect((int)cx - 3, ly + 8, 6, 4, C(96, 90, 80)); c.Set((int)cx - 2, ly + 8, C(170, 160, 130));
            // mái vòm đỏ: đổ bóng tròn + đỉnh sáng + chóp đồng
            for (int y = 0; y < 10; y++)
            {
                int hw = 14 - y * 14 / 10;
                for (int x = -hw; x <= hw; x++)
                {
                    float k = x / (float)Mathf.Max(1, hw);
                    float lit = -k * 0.6f + 0.35f - y * 0.02f + (Noise.Bayer(x + 40, y) - 0.5f) * 0.1f;
                    c.Set((int)cx + x, ly - 1 - y, lit > 0.6f ? Rd[0] : lit > 0.3f ? Rd[1] : lit > 0f ? Rd[2] : lit > -0.3f ? Rd[3] : Rd[4]);
                }
            }
            c.Rect((int)cx - 1, ly - 15, 2, 5, C(90, 84, 70)); c.Set((int)cx - 1, ly - 15, C(150, 140, 110));
            c.Rect((int)cx - 1, ly - 17, 2, 2, C(214, 170, 60)); c.Set((int)cx - 1, ly - 17, C(255, 230, 140));
            // chân tháp: 2 bậc đá có độ dày
            c.Rect((int)cx - 25, baseY + 1, 50, 2, C(176, 170, 160)); c.Rect((int)cx - 25, baseY + 3, 50, 2, C(120, 114, 108));
            c.Rect((int)cx - 25, baseY + 1, 50, 1, C(206, 200, 190));
            c.Outline(ink);
            return c;
        }

        // ---------------- Lão Khải ----------------
        public const int KhaiW = 20, KhaiH = 30;

        /// frame 0,1: thở; 2: nói (há miệng, tay vung nhẹ).
        public static PixelCanvas Khai(int frame)
        {
            var c = new PixelCanvas(KhaiW, KhaiH);
            int bob = frame == 1 ? 1 : 0;
            Color32 coat = C(78, 92, 70), coatL = C(104, 120, 90), coatD = C(54, 64, 50), skin = C(222, 178, 140), skinD = C(184, 138, 104),
                    beard = C(214, 214, 206), beardD = C(170, 170, 164), hat = C(128, 96, 62), hatD = C(92, 66, 42), boot = C(58, 42, 34);
            // ủng
            c.Rect(6, 26, 3, 3, boot); c.Rect(11, 26, 3, 3, boot);
            // áo choàng dài
            for (int y = 12 + bob; y < 27; y++)
            {
                int hw = 4 + (y - 12) / 4;
                for (int x = 10 - hw; x <= 10 + hw - 1; x++) c.Set(x, y, x < 9 ? coatL : x > 11 ? coatD : coat);
            }
            c.Rect(9, 13 + bob, 2, 13, coatD);                          // vạt áo
            c.Set(9, 16 + bob, C(200, 170, 90)); c.Set(9, 20 + bob, C(200, 170, 90));   // khuy
            // khăn quàng đỏ sẫm
            c.Rect(6, 11 + bob, 8, 2, C(150, 52, 46)); c.Set(13, 13 + bob, C(150, 52, 46)); c.Set(13, 14 + bob, C(120, 40, 36));
            // tay (frame nói: vung tay phải)
            if (frame == 2) { c.Rect(14, 12, 2, 2, coat); c.Rect(16, 10, 2, 2, coat); c.Set(17, 9, skin); }
            else { c.Rect(14, 14 + bob, 2, 6, coatD); c.Set(14, 20 + bob, skin); }
            c.Rect(4, 14 + bob, 2, 6, coatL); c.Set(5, 20 + bob, skin);
            // đầu
            c.Rect(7, 5 + bob, 6, 6, skin); c.Rect(12, 6 + bob, 1, 4, skinD);
            c.Set(8, 7 + bob, C(40, 30, 30)); c.Set(11, 7 + bob, C(40, 30, 30));          // mắt
            c.Rect(7, 6 + bob, 6, 1, C(190, 190, 186));                                  // lông mày bạc
            // râu bạc dài
            c.Rect(7, 9 + bob, 6, 4, beard); c.Rect(8, 13 + bob, 4, 2, beard); c.Set(12, 10 + bob, beardD); c.Set(11, 14 + bob, beardD);
            if (frame == 2) c.Rect(9, 10, 2, 1, C(110, 60, 56));                         // miệng đang nói
            // mũ rộng vành bạc màu
            c.Rect(4, 4 + bob, 12, 2, hat); c.Rect(4, 5 + bob, 12, 1, hatD); c.Rect(6, 1 + bob, 8, 3, hat); c.Rect(6, 3 + bob, 8, 1, C(70, 50, 34));
            c.Set(7, 1 + bob, C(156, 122, 84));
            c.Outline(C(20, 16, 18));
            return c;
        }

        /// Chân dung trong hộp thoại (30×30).
        public static PixelCanvas KhaiPortrait(bool talking)
        {
            var c = new PixelCanvas(30, 30);
            Color32 bg = C(40, 52, 70), skin = C(222, 178, 140), skinD = C(176, 130, 98), beard = C(222, 222, 214), beardD = C(170, 170, 164),
                    hat = C(128, 96, 62), hatD = C(88, 62, 40), coat = C(78, 92, 70), scarf = C(150, 52, 46);
            c.Rect(0, 0, 30, 30, bg);
            c.Rect(3, 24, 24, 6, coat); c.Rect(8, 22, 14, 3, scarf);
            c.Rect(9, 9, 12, 12, skin); c.Rect(18, 10, 3, 10, skinD);
            c.Rect(10, 13, 3, 1, C(40, 30, 30)); c.Rect(17, 13, 3, 1, C(40, 30, 30));       // mắt híp
            c.Rect(10, 11, 4, 1, C(200, 200, 196)); c.Rect(16, 11, 4, 1, C(200, 200, 196));   // lông mày bạc
            c.Rect(13, 15, 3, 2, skinD);                                                     // mũi
            c.Rect(8, 17, 14, 7, beard); c.Rect(10, 24, 10, 2, beard); c.Rect(19, 18, 3, 6, beardD);
            if (talking) c.Rect(13, 19, 4, 2, C(110, 56, 52)); else c.Rect(13, 19, 4, 1, C(150, 150, 146));
            c.Rect(3, 6, 24, 3, hat); c.Rect(3, 8, 24, 1, hatD); c.Rect(8, 1, 14, 6, hat); c.Rect(8, 5, 14, 1, C(70, 50, 34));
            c.Rect(9, 2, 3, 1, C(160, 126, 88));
            return c;
        }

        // ---------------- lửa trại ----------------
        public static PixelCanvas Campfire(int frame)
        {
            var c = new PixelCanvas(12, 14);
            int[] h = { 9, 11, 10 };
            int fh = h[frame % 3];
            for (int y = 0; y < fh; y++)
            {
                int hw = Mathf.Max(1, 4 - y / 3 - ((y + frame) % 3 == 0 ? 1 : 0));
                for (int x = -hw; x <= hw; x++)
                {
                    Color32 col = y > fh - 3 ? C(255, 236, 150) : Mathf.Abs(x) < hw - 1 ? C(255, 196, 70) : C(236, 110, 40);
                    c.Set(6 + x + ((y + frame) % 4 == 0 ? 1 : 0), 12 - y, col);
                }
            }
            c.Rect(2, 12, 8, 2, C(92, 60, 38)); c.Set(3, 12, C(130, 90, 56));
            return c;
        }

        // ---------------- biểu tượng chỉ hướng từ xa (mép màn hình) ----------------
        public const int LighthouseIconW = 27, LighthouseIconH = 33, LighthouseIconFrames = 4;

        /// Biểu tượng hải đăng ở mép màn hình (chỉ hướng tới đảo): tháp trụ tròn có khối (sáng trái, tối phải, vệt bóng),
        /// sọc đỏ trắng, ban công, lồng đèn vàng phát tia quét hai bên, chân đá + sóng; viền ngoài vàng/trắng nhấp nháy theo frame.
        public static PixelCanvas LighthouseIcon(int frame = 0)
        {
            var c = new PixelCanvas(LighthouseIconW, LighthouseIconH);
            int cx = 13;
            Color32 ink = C(18, 16, 26);
            Color32[] wht = { C(255, 254, 248), C(236, 232, 222), C(204, 198, 190), C(156, 150, 152) };
            Color32[] red = { C(250, 116, 96), C(222, 70, 60), C(178, 46, 46), C(120, 30, 40) };
            float glow = frame % 2 == 0 ? 1f : 0.6f;
            // chân đá + sóng
            for (int y = 26; y < 31; y++)
                for (int x = 4; x <= 22; x++)
                {
                    float ex = (x - cx) / 8.5f, ey = (y - 27.5f) / 3.2f;
                    if (ex * ex + ey * ey > 1f) continue;
                    float lit = -ex * 0.5f - ey * 0.6f;
                    Color32 col = lit > 0.3f ? C(170, 164, 156) : lit > -0.2f ? C(128, 122, 118) : C(84, 80, 84);
                    if (y >= 29) col = (x + frame) % 4 == 0 ? C(236, 248, 252) : C(70, 150, 176);
                    c.Set(x, y, col);
                }
            // thân tháp: trụ thon, tô theo góc mặt trụ
            for (int y = 10; y <= 26; y++)
            {
                float hw = 3.2f + (y - 10) * 0.16f;
                bool band = ((y - 10) / 4) % 2 == 0;
                for (int x = Mathf.FloorToInt(cx - hw); x <= Mathf.CeilToInt(cx + hw); x++)
                {
                    float t = (x - cx) / hw;
                    if (Mathf.Abs(t) > 1.02f) continue;
                    int tone = t < -0.55f ? 1 : t < 0.05f ? 0 : t < 0.6f ? 1 : t < 0.88f ? 2 : 3;
                    if (Mathf.Abs(t + 0.35f) < 0.16f) tone = 0;                         // vệt bóng sáng dọc thân
                    c.Set(x, y, band ? red[tone] : wht[tone]);
                }
            }
            c.Set(cx + 1, 17, C(60, 64, 90));                                           // cửa sổ nhỏ
            c.Rect(cx - 1, 23, 2, 3, C(70, 48, 40));                                    // cửa
            // ban công
            for (int x = cx - 6; x <= cx + 6; x++) { c.Set(x, 9, x < cx ? C(110, 106, 120) : C(60, 56, 70)); c.Set(x, 10, C(36, 34, 46)); }
            for (int x = cx - 5; x <= cx + 5; x += 2) c.Set(x, 8, C(110, 106, 120));
            // lồng đèn sáng
            for (int y = 4; y <= 8; y++)
                for (int x = cx - 3; x <= cx + 3; x++)
                {
                    float d = Mathf.Abs(x - cx) + Mathf.Abs(y - 6) * 0.8f;
                    c.Set(x, y, d < 1.2f ? C(255, 255, 236) : d < 2.4f ? Lerp(C(255, 214, 90), C(255, 248, 190), glow) : C(232, 168, 60));
                }
            c.Set(cx - 3, 6, C(60, 56, 70)); c.Set(cx + 3, 6, C(60, 56, 70));          // khung kính
            // mái vòm + chóp
            for (int y = 1; y <= 3; y++) { int hw = y + 1; for (int x = cx - hw; x <= cx + hw; x++) c.Set(x, y, x < cx ? red[0] : x == cx ? red[1] : red[2]); }
            c.Set(cx, 0, C(255, 220, 110));
            c.Outline(ink);
            // viền ngoài nhấp nháy: vàng ↔ trắng, sáng ↔ mờ
            Color32 rim = frame % 4 == 0 ? C(255, 236, 140) : frame % 4 == 1 ? C(255, 206, 70, 220) : frame % 4 == 2 ? C(255, 255, 230) : C(255, 206, 70, 150);
            c.Outline(rim);
            // tia đèn quét (vẽ sau cùng, không viền, chỉ vào chỗ trống): chùm loe dần, frame chẵn dài bên trái, lẻ dài bên phải
            for (int side = -1; side <= 1; side += 2)
            {
                int len = (frame % 2 == 0) == (side < 0) ? 9 : 5;
                for (int k = 1; k <= len; k++)
                {
                    float fall = 1f - k / (float)(len + 1);
                    int spread = (k + 1) / 3;
                    for (int dy = -spread; dy <= spread; dy++)
                    {
                        int x = cx + side * (5 + k), y = 6 + dy;
                        if (c.Get(x, y).a > 0) continue;
                        float edge = spread > 0 ? 1f - Mathf.Abs(dy) / (spread + 1f) : 1f;
                        c.Set(x, y, C(255, 246, 180, (byte)(230 * fall * edge * glow)));
                    }
                }
            }
            return c;
        }
    }
}
