using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Pixel art Đảo Băng: phủ tuyết đồ vật, nền tuyết + hồ băng, thông tuyết, bụi cây đóng băng, lỗ câu,
    /// nhà gỗ, bông tuyết, màn cực quang, bà Sương (mua cá) và bác Thiết (thợ rèn).
    /// </summary>
    public static partial class BeachArt
    {
        public static readonly Color32 SnowHi = C(240, 246, 255), Snow = C(216, 228, 246), SnowMid = C(192, 208, 234),
                                       SnowSh = C(160, 180, 216), SnowDeep = C(128, 148, 196);

        // =====================================================================
        //  PHỦ TUYẾT: áp lên canvas của đồ vật có sẵn (bến, nhà bè, thùng, đá…)
        //  - ngả lạnh toàn bộ, đỉnh mỗi khối có lớp tuyết dày 1–3 px (dưới viền mực),
        //  - gờ bên trong (khe ván, mép thùng) đọng một vệt mỏng,
        //  - mảng tuyết loang theo noise trên các mặt phẳng lớn.
        // =====================================================================
        public static float FrostCover = 0.3f;
        public static int FrostSeed;
        /// Tuyết nhẹ: giữ gần nguyên màu gốc, chỉ đọng một viền 1 px lác đác trên đỉnh (đá…).
        public static bool FrostLight;
        public static void FrostFilter(PixelCanvas c)
        {
            if (FrostLight) FrostLightly(c, FrostSeed);
            else Frost(c, FrostCover, FrostSeed);
        }

        public static void FrostLightly(PixelCanvas c, int seed)
        {
            int W = c.W, H = c.H;
            var o = new PixelCanvas(W, H);
            System.Array.Copy(c.Px, o.Px, c.Px.Length);
            for (int x = 0; x < W; x++)
            {
                bool prevOpaque = false, prevInk = false;
                int cap = 0;
                for (int y = 0; y < H; y++)
                {
                    var p = o.Get(x, y);
                    if (p.a == 0) { prevOpaque = false; prevInk = false; cap = 0; continue; }
                    Color32 outc = Lerp(p, Cool(p), 0.4f);
                    float lum = (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f;
                    bool ink = lum < 0.14f;
                    if (!prevOpaque) cap = Noise.Value(x / 3f, 0.5f, seed) > 0.32f ? (Noise.Hash(x, 1, seed) > 0.7f ? 2 : 1) : 0;
                    if (!ink && cap > 0 && p.a >= 200)
                    {
                        outc = cap == 2 || Noise.Hash(x, y, seed + 2) > 0.5f ? SnowHi : Snow;
                        cap--;
                    }
                    c.Set(x, y, outc);
                    prevOpaque = true; prevInk = ink;
                }
            }
        }

        // =====================================================================
        //  ĐÁ – cùng phong cách khối đá đảo Dừa, thêm nhiều dáng: tảng lớn, đá dựng, phiến dẹt, sỏi, đá nứt đôi
        // =====================================================================
        public const int RockKinds = 6;

        static void Stone(PixelCanvas c, float cx, float cy, float rx, float ry, bool crack, System.Random rng)
        {
            Color32 rock = C(108, 106, 120), sh = C(74, 72, 88), hi = C(150, 150, 164), dark = C(58, 56, 72);
            c.Ellipse(cx, cy, rx, ry, rock);
            c.Ellipse(cx + 1, cy + 1, rx - 1, ry - 1, sh);
            c.Ellipse(cx + 0.3f, cy + 0.3f, rx - 1.2f, ry - 1.2f, rock);
            c.Ellipse(cx - 1, cy - ry * 0.3f, rx * 0.45f, ry * 0.32f, hi);
            // vân mặt đá
            for (int k = 0; k < (int)(rx * ry / 6f); k++)
            {
                int x = (int)(cx + (rng.NextDouble() * 2 - 1) * rx * 0.7f), y = (int)(cy + (rng.NextDouble() * 2 - 1) * ry * 0.6f);
                if (c.Opaque(x, y)) c.Set(x, y, rng.NextDouble() > 0.5 ? sh : Lerp(rock, hi, 0.5f));
            }
            if (crack)
            {
                int x = (int)cx + rng.Next(-1, 2), y = (int)(cy - ry + 2);
                for (int k = 0; k < (int)(ry * 1.4f); k++) { if (c.Opaque(x, y)) c.Set(x, y, dark); y++; if (rng.NextDouble() > 0.55) x += rng.Next(-1, 2); }
            }
        }

        public static Sprite Rock(int kind, int seed)
        {
            var rng = new System.Random(seed * 13 + kind);
            PixelCanvas c;
            switch (kind)
            {
                case 1:     // tảng lớn có vết nứt
                    c = new PixelCanvas(26, 18);
                    Stone(c, 13, 10, 10.5f, 7f, true, rng);
                    Stone(c, 21, 13, 3.5f, 2.6f, false, rng);
                    break;
                case 2:     // đá dựng cao
                    c = new PixelCanvas(18, 24);
                    Stone(c, 8, 13, 5f, 10f, false, rng);
                    Stone(c, 13, 19, 3.5f, 3f, false, rng);
                    Stone(c, 4, 21, 2.5f, 2f, false, rng);
                    break;
                case 3:     // phiến dẹt chồng nhau
                    c = new PixelCanvas(28, 14);
                    Stone(c, 12, 9, 10f, 3.6f, false, rng);
                    Stone(c, 17, 6, 7f, 2.8f, false, rng);
                    break;
                case 4:     // sỏi rải
                    c = new PixelCanvas(24, 12);
                    for (int k = 0; k < 6; k++) Stone(c, 4 + k * 3.4f + rng.Next(-1, 2), 6 + rng.Next(-2, 3), 2f + (float)rng.NextDouble() * 1.4f, 1.6f + (float)rng.NextDouble(), false, rng);
                    break;
                case 5:     // tảng nứt đôi
                    c = new PixelCanvas(26, 18);
                    Stone(c, 8, 10, 6.5f, 6.5f, false, rng);
                    Stone(c, 18, 11, 6f, 5.5f, true, rng);
                    break;
                default:    // cụm ba hòn (giống đảo Dừa)
                    c = new PixelCanvas(22, 14);
                    Stone(c, 8, 8, 5.5f, 4.2f, false, rng);
                    Stone(c, 15, 9.5f, 4f, 3.2f, false, rng);
                    Stone(c, 12, 11, 3f, 2.2f, false, rng);
                    break;
            }
            c.Outline(InkDark);
            return c.ToSprite(c.W / 2f, c.H - 1);
        }

        static Color32 Cool(Color32 p) => new Color32((byte)Mathf.Min(255f, p.r * 0.8f + 4f), (byte)Mathf.Min(255f, p.g * 0.88f + 8f),
                                                      (byte)Mathf.Min(255f, p.b * 0.98f + 22f), p.a);

        public static void Frost(PixelCanvas c, float cover, int seed)
        {
            int W = c.W, H = c.H;
            var o = new PixelCanvas(W, H);
            System.Array.Copy(c.Px, o.Px, c.Px.Length);
            for (int x = 0; x < W; x++)
            {
                int cap = 0;
                bool prevOpaque = false, prevInk = false, shadeNext = false;
                for (int y = 0; y < H; y++)
                {
                    var p = o.Get(x, y);
                    if (p.a == 0) { prevOpaque = false; prevInk = false; cap = 0; shadeNext = false; continue; }
                    var t = Cool(p);
                    if (p.a < 200) { c.Set(x, y, t); prevOpaque = true; continue; }     // bóng bán trong suốt: chỉ ngả lạnh
                    float lum = (p.r * 0.3f + p.g * 0.59f + p.b * 0.11f) / 255f;
                    bool ink = lum < 0.14f;
                    if (!prevOpaque) cap = 1 + (int)(Noise.Value(x / 3f, 0.5f, seed) * 2.6f);
                    else if (prevInk && !ink && cap == 0 && Noise.Hash(x, y, seed + 7) < 0.5f) cap = 1;

                    Color32 outc = t;
                    if (!ink && cap > 0)
                    {
                        outc = cap >= 2 ? SnowHi : Snow;
                        if (--cap == 0) shadeNext = true;
                    }
                    else if (!ink && shadeNext)
                    {
                        outc = Lerp(t, SnowSh, 0.5f);
                        shadeNext = false;
                    }
                    else if (!ink)
                    {
                        float n = Noise.Value(x / 6f, y / 4f, seed + 3) * 0.92f + Noise.Hash(x, y, seed + 4) * 0.06f + (Noise.Bayer(x, y) - 0.5f) * 0.14f;
                        if (n > 1f - cover) outc = n > 1.07f - cover ? (lum > 0.4f ? SnowHi : Snow) : SnowMid;
                    }
                    c.Set(x, y, outc);
                    prevOpaque = true; prevInk = ink;
                }
            }
        }

        /// Sprite phát sáng: không bao giờ qua bộ lọc (tuyết trên đèn là chuyện của lớp lit).
        static Sprite Unfiltered(PixelCanvas g, float px, float py)
        {
            var f = PixelCanvas.Filter;
            PixelCanvas.Filter = null;
            try { return g.ToSprite(px, py); }
            finally { PixelCanvas.Filter = f; }
        }

        // =====================================================================
        //  NỀN TUYẾT + BỜ BĂNG + HỒ BĂNG + LỐI MÒN
        // =====================================================================
        public static Sprite SnowGround()
        {
            int X0 = BeachLayout.GroundX0, Y0 = BeachLayout.GroundY0;
            int W = BeachLayout.GroundW, H = BeachLayout.GroundH;
            var c = new PixelCanvas(W, H);

            Color32 rim0 = C(84, 112, 152), rim1 = C(112, 148, 188), rim2 = C(146, 182, 214), crack = C(62, 88, 128);
            Color32 path0 = C(150, 162, 194), path1 = C(170, 182, 210), pathHi = C(196, 206, 228);
            Color32 ash = C(104, 100, 112), ashD = C(74, 70, 82), melt = C(128, 138, 166);
            Color32 lakeDeep = C(46, 84, 134), lake0 = C(62, 106, 156), lake1 = C(84, 134, 182), lake2 = C(114, 166, 206), lake3 = C(158, 202, 230), lakeCrack = C(198, 230, 248);
            Vector2 L = BeachLayout.IceLakeC;

            for (int j = 0; j < H; j++)
                for (int i = 0; i < W; i++)
                {
                    int x = i + X0, y = j + Y0;
                    float b = Noise.Bayer(x, y);
                    float n = Noise.Value(x / 26f, y / 18f, 21) * 0.65f + Noise.Value(x / 8f, y / 6f, 22) * 0.35f;
                    float v = n + (b - 0.5f) * 0.2f;
                    Color32 col = v < 0.34f ? SnowMid : v < 0.68f ? Snow : SnowHi;

                    // gờ tuyết do gió (sastrugi): vệt sáng, ngay sau là vệt bóng
                    float rp = Mathf.Sin(x * 0.19f + y * 0.62f + Noise.Value(x / 14f, y / 14f, 24) * 5f);
                    if (rp > 0.94f && Noise.Hash(x, y, 25) > 0.3f) col = SnowHi;
                    else if (rp > 0.62f && rp < 0.76f && Noise.Hash(x, y, 26) > 0.55f) col = SnowMid;

                    // đụn tuyết ở rìa rừng (phía dưới): rãnh ngả xanh
                    float gt = BeachLayout.GrassTop(x);
                    if (y > gt - 12)
                    {
                        float dz = Mathf.Sin(x * 0.035f + Noise.Value(x / 40f, y / 40f, 23) * 4f + y * 0.09f) + (b - 0.5f) * 0.5f;
                        if (dz < -0.6f) col = SnowSh;
                        else if (dz < -0.25f) col = SnowMid;
                    }

                    float h = Noise.Hash(x, y, 27);
                    if (h > 0.994f) col = C(255, 255, 255);
                    else if (h < 0.004f) col = SnowSh;

                    // bờ băng sát mép nước: băng xanh có vết nứt, xa dần thì lấm tấm tuyết
                    float sd = y - BeachLayout.Shore(x);
                    float rimW = 15f + Noise.Value(x / 6f, 0.5f, 28) * 6f;
                    if (sd < rimW)
                    {
                        float r = sd + (b - 0.5f) * 3f;
                        col = r < 5f ? rim0 : r < 10f ? rim1 : rim2;
                        if (Mathf.Abs(Noise.Value(x / 7f, y / 3f, 29) - 0.5f) < 0.035f) col = crack;
                        if (r > rimW - 5f && Noise.Hash(x, y, 30) > 0.45f) col = SnowMid;
                        else if (Noise.Hash(x, y, 31) > 0.985f) col = SnowHi;
                    }

                    // lối mòn: tuyết bị nén xám xanh, lấm tấm vết chân
                    float pd = BeachLayout.IcePathDist(x, y) - 5f + (Noise.Value(x / 5f, y / 5f, 32) - 0.5f) * 3f;
                    if (pd < 0f && sd > 8f)
                    {
                        col = Noise.Value(x / 4f, y / 4f, 33) + (b - 0.5f) * 0.4f > 0.55f ? path1 : path0;
                        if (Noise.Hash(x, y, 34) > 0.96f) col = pathHi;
                        else if (((x + y * 3) & 7) == 0 && Noise.Hash(x / 3, y / 2, 35) > 0.7f) col = SnowSh;
                    }
                    else if (pd < 2f && sd > 8f && Noise.Hash(x, y, 36) > 0.5f) col = SnowMid;

                    // lửa trại: tro + vòng tuyết tan
                    float fdx = x - BeachLayout.FirePos.x, fdy = (y - BeachLayout.FirePos.y) * 1.7f;
                    float fd = Mathf.Sqrt(fdx * fdx + fdy * fdy) + (b - 0.5f) * 6f;
                    if (fd < 15f) col = fd < 11f ? ashD : ash;
                    else if (fd < 24f && Noise.Hash(x, y, 37) > (fd - 15f) / 10f) col = melt;

                    // hồ băng
                    float e = BeachLayout.IceLakeE(x, y) + (Noise.Value(x / 9f, y / 9f, 38) - 0.5f) * 0.12f;
                    if (e < 1f)
                    {
                        float ln = Noise.Value(x / 18f, y / 10f, 39) * 0.6f + Noise.Value(x / 5f, y / 4f, 40) * 0.4f + (b - 0.5f) * 0.18f;
                        col = ln < 0.3f ? lakeDeep : ln < 0.5f ? lake0 : ln < 0.7f ? lake1 : lake2;
                        if (Mathf.Sin((x + y * 1.6f) * 0.09f + Noise.Value(x / 20f, y / 20f, 41) * 3f) > 0.965f) col = lake3;   // vệt bóng loáng
                        if (Mathf.Abs(Noise.Value(x / 11f, y / 6f, 42) - 0.5f) < 0.018f) col = lakeCrack;                    // vết nứt
                        if (e > 0.8f && Noise.Hash(x, y, 43) > 0.4f - (e - 0.8f) * 2f) col = e > 0.92f ? Snow : SnowMid;   // tuyết dạt mép hồ
                        else if (Noise.Value(x / 7f, y / 5f, 44) > 0.8f) col = SnowMid;                                     // mảng tuyết mỏng
                        // bờ phía trên đổ bóng xuống mặt băng
                        if (y < L.y && e > 0.72f && e < 0.9f && Noise.Hash(x, y, 45) > 0.3f) col = Mul(col, 0.8f);
                    }
                    else if (e < 1.2f)
                    {
                        // gờ tuyết bao quanh hồ: mép trên sáng, mép dưới khuất
                        col = y < L.y ? (Noise.Hash(x, y, 46) > 0.4f ? SnowHi : Snow) : (Noise.Hash(x, y, 47) > 0.5f ? SnowMid : Snow);
                        if (y > L.y && e < 1.05f) col = SnowSh;
                    }

                    c.Set(i, j, col);
                }

            // đá cuội xanh lấm tấm (ít, không đè lối / hồ)
            var rng = new System.Random(17);
            for (int k = 0; k < 60; k++)
            {
                int x = rng.Next(X0 + 4, X0 + W - 4), y = rng.Next(236, 420);
                if (y < BeachLayout.Shore(x) + 20 || BeachLayout.IceLakeE(x, y) < 1.4f || BeachLayout.IcePathDist(x, y) < 8f) continue;
                c.Set(x - X0, y - Y0, C(110, 124, 150)); c.Set(x - X0 + 1, y - Y0, C(140, 154, 182)); c.Set(x - X0, y - Y0 - 1, SnowHi);
            }

            // bụi cây đóng băng in thẳng xuống nền (không tốn vật thể / lệnh vẽ riêng)
            var shrubs = new PixelCanvas[6];
            for (int k = 0; k < shrubs.Length; k++) shrubs[k] = SnowShrubCanvas(k);
            var srng = new System.Random(29);
            for (int i = 0, made = 0; i < 600 && made < 70; i++)
            {
                int x = srng.Next(BeachLayout.LandX0 + 6, BeachLayout.LandX1 - 6), y = srng.Next(240, BeachLayout.MapH + 120);
                if (y < BeachLayout.Shore(x) + 22 || BeachLayout.IceLakeE(x, y) < 1.3f || BeachLayout.IcePathDist(x, y) < 9f) continue;
                if (Mathf.Abs(x - BeachLayout.FirePos.x) < 32 && Mathf.Abs(y - BeachLayout.FirePos.y) < 26) continue;
                if (x > 8 && x < 76 && y > 258 && y < 302) continue;          // nhà gỗ + hòm đồ
                if (x > 194 && x < 254 && y > 248 && y < 288) continue;       // quầy cá
                var s = shrubs[made % shrubs.Length];
                int ox = x - 7 - X0, oy = y - 11 - Y0;
                for (int sy = 0; sy < s.H; sy++)
                    for (int sx = 0; sx < s.W; sx++)
                    {
                        var p = s.Get(sx, sy);
                        if (p.a > 0) c.Set(ox + sx, oy + sy, p);
                    }
                made++;
            }
            return c.ToSprite(0, 0);
        }

        // =====================================================================
        //  THÔNG PHỦ TUYẾT – các tầng lá rủ, tuyết đọng ở nửa trên-trái mỗi tầng
        // =====================================================================
        public static Sprite PineTree(int h, int seed)
        {
            int W = (int)(h * 0.62f) | 1, H = h + 5;
            W += 4;
            var c = new PixelCanvas(W, H);
            Color32 dk = C(16, 42, 44), md = C(26, 62, 56), lt = C(40, 86, 68), hi = C(62, 114, 82);
            Color32 bark = C(84, 58, 46), barkSh = C(60, 40, 34);
            int cx = W / 2, trunkH = 4, baseY = H - 3, canopyBot = baseY - trunkH + 1, top = 2;
            int n = h < 44 ? 4 : 5;
            float canopyH = canopyBot - top;

            // thân
            for (int y = canopyBot - 2; y <= baseY; y++)
            {
                c.Set(cx - 1, y, bark); c.Set(cx, y, bark); c.Set(cx + 1, y, barkSh);
            }
            // tầng lá: vẽ từ dưới lên để tầng trên phủ lên chân tầng dưới
            for (int k = n - 1; k >= 0; k--)
            {
                float yt = top + canopyH * k / n * 0.86f, yb = top + canopyH * (k + 1) / n;
                float halfB = 2f + (W / 2f - 3f) * (k + 1f) / n, halfT = k == 0 ? 0.5f : halfB * 0.32f;
                for (int y = Mathf.FloorToInt(yt); y <= Mathf.CeilToInt(yb) + 2; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float t = Mathf.Clamp01((y - yt) / (yb - yt));
                        float half = Mathf.Lerp(halfT, halfB, t);
                        float dx = x + 0.5f - (cx + 0.5f);
                        if (Mathf.Abs(dx) > half) continue;
                        float u = dx / Mathf.Max(1f, half);
                        // mép dưới răng cưa, đầu cành rủ xuống
                        float end = yb - Mathf.Abs(Mathf.Sin(x * 1.3f + k * 2.1f + seed)) * 2.4f + u * u * 2.2f;
                        if (y > end) continue;
                        Color32 col = u < -0.4f ? lt : u < 0.3f ? md : dk;
                        if (Noise.Hash(x, y, seed + 50) > 0.8f) col = u < 0f ? hi : md;
                        if (((int)(y - yt) % 3) == 2 && Noise.Hash(x, y, seed + 51) > 0.5f) col = Mul(col, 0.85f);
                        // tuyết: nhiều ở nửa trên-trái của tầng
                        float sn = t - (0.42f - 0.28f * u) + (Noise.Value(x / 2.5f, y / 2.5f, seed + 52) - 0.5f) * 0.3f;
                        if (sn < 0f) col = sn < -0.12f && u < 0.1f ? SnowHi : u > 0.45f ? SnowMid : Snow;
                        else if (sn < 0.07f) col = Lerp(col, SnowSh, 0.6f);
                        // cục tuyết đọng trên đầu cành
                        if (y >= end - 1f && Mathf.Abs(u) > 0.5f && Noise.Hash(x, k, seed + 53) > 0.55f) col = u < 0f ? Snow : SnowMid;
                        c.Set(x, y, col);
                    }
            }
            // ụ tuyết quanh gốc
            for (int x = cx - 5; x <= cx + 5; x++)
            {
                int hgt = Mathf.Abs(x - cx) < 3 ? 2 : 1;
                for (int y = baseY - hgt + 1; y <= baseY; y++) c.Set(x, y, y == baseY ? SnowMid : Snow);
            }
            c.Outline(C(12, 20, 30));
            // bóng đổ dưới gốc vẽ chung sprite (bớt một vật thể mỗi cây), chỉ tô vào chỗ trống
            for (int y = baseY - 3; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float ex = (x + 0.5f - (cx + 0.5f)) / 8.5f, ey = (y + 0.5f - baseY) / 2.6f;
                    if (ex * ex + ey * ey < 1f && !c.Opaque(x, y)) c.Set(x, y, C(36, 46, 92, 96));
                }
            return c.ToSprite(cx + 0.5f, baseY + 0.5f);
        }

        // =====================================================================
        //  BỤI CÂY ĐÓNG BĂNG – cành khô, tuyết đọng, đôi khi có quả mọng đỏ
        // =====================================================================
        public static Sprite SnowShrub(int seed) => SnowShrubCanvas(seed).ToSprite(7.5f, 11);

        public static PixelCanvas SnowShrubCanvas(int seed)
        {
            var c = new PixelCanvas(15, 12);
            var rng = new System.Random(seed * 31 + 7);
            Color32 twig = C(62, 46, 54), twigHi = C(96, 74, 80);
            int bx = 7, by = 10;
            int branches = 5 + rng.Next(0, 3);
            for (int k = 0; k < branches; k++)
            {
                int tx = 1 + rng.Next(0, 13), ty = 1 + rng.Next(0, 5);
                c.Line(bx, by, tx, ty, k % 2 == 0 ? twig : twigHi);
                int mx = (bx + tx) / 2, my = (by + ty) / 2;
                c.Line(mx, my, mx + (tx < bx ? -2 : 2), my - 2, twig);
            }
            // tuyết đọng trên cành
            var o = new PixelCanvas(15, 12);
            System.Array.Copy(c.Px, o.Px, c.Px.Length);
            for (int y = 1; y < 12; y++)
                for (int x = 0; x < 15; x++)
                    if (o.Opaque(x, y) && !o.Opaque(x, y - 1) && rng.NextDouble() < 0.6) c.Set(x, y - 1, rng.NextDouble() < 0.5 ? SnowHi : Snow);
            if (seed % 3 == 0)
                for (int k = 0; k < 4; k++)
                {
                    int x = 3 + rng.Next(0, 9), y = 2 + rng.Next(0, 6);
                    c.Set(x, y, C(206, 42, 54)); c.Set(x, y - 1, C(255, 120, 120));
                }
            // ụ tuyết ở gốc
            for (int x = 3; x <= 11; x++) { c.Set(x, 10, Snow); c.Set(x, 11, SnowMid); }
            for (int x = 5; x <= 9; x++) c.Set(x, 9, SnowHi);
            return c;
        }

        // =====================================================================
        //  LỖ CÂU TRÊN HỒ BĂNG (3 khung: gợn nước sáng trôi qua)
        // =====================================================================
        public static Sprite[] IceHole()
        {
            var frames = new Sprite[3];
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(20, 11);
                float cx = 9.5f, cy = 5f;
                for (int y = 0; y < 11; y++)
                    for (int x = 0; x < 20; x++)
                    {
                        float dx = (x + 0.5f - cx) / 8.6f, dy = (y + 0.5f - cy) / 4.6f;
                        float e = dx * dx + dy * dy + (Noise.Hash(x, y, 60) - 0.5f) * 0.16f;
                        if (e > 1f) continue;
                        Color32 col;
                        if (e > 0.56f) col = dy < 0f ? C(150, 196, 226) : (e > 0.8f ? SnowHi : Snow);      // thành băng phía xa / bờ tuyết phía gần
                        else col = dy > 0.25f ? C(26, 54, 90) : C(14, 30, 58);                             // nước sâu thẫm
                        c.Set(x, y, col);
                    }
                // vệt sáng gợn nước trôi ngang
                int sx = 6 + f * 2;
                c.Set(sx, 5, C(78, 132, 180)); c.Set(sx + 1, 5, C(78, 132, 180)); c.Set(sx + 4, 6, C(52, 98, 146));
                // mảnh băng nhỏ nổi
                int ix = 11 - f;
                c.Set(ix, 4, C(200, 230, 248)); c.Set(ix + 1, 4, C(170, 210, 236));
                // vụn băng quanh miệng lỗ
                c.Set(1, 6, Snow); c.Set(18, 4, SnowHi); c.Set(3, 9, SnowMid); c.Set(16, 9, Snow);
                frames[f] = c.ToSprite(cx, cy);
            }
            return frames;
        }

        // =====================================================================
        //  NHÀ GỖ PHỦ TUYẾT – vách gỗ ghép, mái tuyết dày, cột băng, ống khói đá, cửa sổ ấm
        // =====================================================================
        public static Sprite Cabin(out Sprite glow)
        {
            const int W = 58, H = 56;
            var c = new PixelCanvas(W, H);
            var g = new PixelCanvas(W, H);
            Color32 logA = C(126, 84, 56), logB = C(106, 70, 48), seam = C(54, 34, 28), endA = C(172, 126, 84), endB = C(124, 88, 58);
            Color32 doorC = C(88, 56, 38), doorSh = C(64, 40, 28), frame = C(70, 44, 30), brass = C(236, 194, 92);
            Color32 stone = C(112, 110, 124), stoneSh = C(82, 80, 96), mortar = C(64, 62, 76);
            int wx0 = 8, wx1 = 49, wallTop = 33, wallBot = 52;

            // vách gỗ ghép ngang, đầu gỗ chìa ra ở hai góc
            for (int y = wallTop; y <= wallBot; y++)
            {
                int row = (y - wallTop) / 3, r = (y - wallTop) % 3;
                for (int x = wx0; x <= wx1; x++)
                {
                    Color32 col = r == 2 ? seam : r == 0 ? logA : logB;
                    if (r != 2 && Noise.Hash(x / 3, y, 41 + row) > 0.85f) col = Mul(col, 0.9f);
                    if (x > wx1 - 7) col = Mul(col, 0.84f);
                    c.Set(x, y, col);
                }
                Color32 e0 = r == 2 ? seam : r == 0 ? endA : endB;
                c.Set(wx0 - 2, y, e0); c.Set(wx0 - 1, y, r == 2 ? seam : endB);
                c.Set(wx1 + 1, y, r == 2 ? seam : Mul(endB, 0.85f)); c.Set(wx1 + 2, y, r == 2 ? seam : Mul(e0, 0.85f));
            }
            // bóng mái hắt xuống vách
            for (int x = wx0 - 2; x <= wx1 + 2; x++) { c.Set(x, wallTop, Mul(c.Get(x, wallTop), 0.62f)); c.Set(x, wallTop + 1, Mul(c.Get(x, wallTop + 1), 0.78f)); }

            // cửa sổ ấm
            c.Rect(12, 37, 13, 9, frame);
            c.Rect(13, 38, 11, 7, C(200, 150, 80));
            c.Rect(18, 38, 1, 7, frame); c.Rect(13, 41, 11, 1, frame);
            c.Rect(11, 46, 15, 1, C(156, 110, 72));
            c.Rect(11, 45, 15, 1, Snow);                                   // tuyết trên bậu cửa
            g.Rect(13, 38, 11, 7, C(255, 206, 120, 235));
            g.Rect(18, 38, 1, 7, Clear); g.Rect(13, 41, 11, 1, Clear);
            g.Rect(14, 39, 2, 1, C(255, 244, 200, 255));
            // cửa ra vào
            c.Rect(31, 37, 12, 16, frame);
            c.Rect(32, 38, 10, 15, doorC);
            for (int x = 34; x <= 40; x += 3) c.Rect(x, 38, 1, 15, doorSh);
            c.Set(40, 46, brass);
            g.Rect(32, 52, 10, 1, C(255, 186, 104, 150));                 // ánh lửa lọt khe cửa
            // đèn treo cạnh cửa
            c.Rect(44, 38, 3, 4, C(52, 44, 40)); c.Set(45, 39, C(230, 180, 90)); c.Set(45, 40, C(210, 150, 70));
            g.Set(45, 39, C(255, 232, 160, 255)); g.Set(45, 40, C(255, 200, 110, 230));

            // mái: dốc trước phủ tuyết dày (hình thang), một dải dốc sau phía trên
            Vector2 rl = new Vector2(10, 10), rr = new Vector2(47, 10), el = new Vector2(1, 32), er = new Vector2(56, 32);
            c.Poly(SnowMid, new Vector2(13, 6), new Vector2(44, 6), rr, rl);
            c.Poly(Snow, rl, rr, er, el);
            for (int y = 10; y <= 32; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!c.Opaque(x, y) || y < 10) continue;
                    var p = c.Get(x, y);
                    if (p.r != Snow.r || p.g != Snow.g || p.b != Snow.b) continue;
                    float nn = Noise.Value(x / 6f, y / 4f, 42) + (Noise.Bayer(x, y) - 0.5f) * 0.3f;
                    Color32 col = nn > 0.64f ? SnowHi : nn < 0.3f ? SnowMid : Snow;
                    if (x > 42 && nn < 0.55f) col = SnowMid;
                    c.Set(x, y, col);
                }
            DrawLineF(c, rl, rr, SnowHi);
            // mép mái: gờ tuyết dày tròn, cột băng rủ xuống
            for (int x = 1; x <= 56; x++)
            {
                int lip = 33 + (Noise.Hash(x / 2, 3, 43) > 0.5f ? 1 : 0);
                for (int y = 31; y <= lip; y++) c.Set(x, y, y == lip ? SnowSh : Snow);
                if (x > 3 && x < 54 && Noise.Hash(x, 9, 44) > 0.62f)
                {
                    int len = 1 + (int)(Noise.Hash(x, 10, 45) * 4f);
                    for (int k = 1; k <= len; k++) c.Set(x, lip + k, k == len ? C(150, 210, 240) : C(204, 236, 250));
                }
            }
            // ống khói đá + nắp tuyết
            c.Rect(37, 1, 7, 12, stone);
            c.Rect(42, 1, 2, 12, stoneSh);
            for (int y = 3; y < 13; y += 3) c.Rect(37, y, 7, 1, mortar);
            for (int y = 4; y < 13; y += 6) c.Set(40, y + 1, mortar);
            c.Rect(36, 0, 9, 2, Snow); c.Rect(37, 0, 6, 1, SnowHi);
            c.Rect(38, 1, 4, 1, C(34, 30, 40));                             // miệng khói
            // tuyết dạt vào chân vách
            c.Ellipse(9, 53, 6, 2, Snow); c.Ellipse(49, 53, 7, 2, Snow);
            c.Rect(31, 53, 12, 1, SnowSh);                                  // bậc cửa đã quét
            for (int x = 3; x <= 55; x++) if (c.Opaque(x, 54)) c.Set(x, 54, SnowMid);
            c.Outline(C(22, 18, 30));
            return Finish(c, g, W / 2f, 53, out glow);
        }

        /// Chân nhà (pivot) so với đáy sprite – dùng cho va chạm.
        public const int CabinHalfW = 26, CabinDepth = 22;

        // =====================================================================
        //  TẢNG BĂNG (thay đá ngầm ở biển băng – cùng bán kính va chạm r) + VÁCH SÔNG BĂNG dọc mép biển
        // =====================================================================
        /// Tảng băng nổi: chân rộng đúng ±(r+2) như vùng va chạm, nhô cao, mặt trái sáng, mặt phải xanh lạnh, đỉnh tuyết.
        public static Sprite IceBerg(float r, int seed) => IceMass(Mathf.RoundToInt(r + 2f), Mathf.RoundToInt(r * 2.2f + 5f), seed, false);

        /// Vách băng lớn dọc mép biển (trang trí ngoài vùng lái được).
        public static Sprite GlacierWall(int seed) => IceMass(30, 26, seed, true);

        static Sprite IceMass(int half, int height, int seed, bool wall)
        {
            int W = half * 2 + 7, H = height + 8;
            var c = new PixelCanvas(W, H);
            var rng = new System.Random(seed * 7 + half);
            float cx = W / 2f;
            int baseY = H - 4;
            // phần chìm mờ dưới nước
            c.Ellipse(cx, baseY + 1, half + 2.5f, 2.6f, C(110, 180, 204, 110));
            // biên dạng đỉnh theo từng cột: có 1–2 mỏm, vách thì đỉnh bằng phẳng
            float p1 = (float)rng.NextDouble() * 0.6f - 0.3f, p2 = p1 + ((float)rng.NextDouble() > 0.5 ? 0.45f : -0.45f);
            int[] top = new int[W];
            for (int x = 0; x < W; x++)
            {
                float u = (x + 0.5f - cx) / half;
                if (Mathf.Abs(u) > 1f) { top[x] = -1; continue; }
                float prof = wall ? 0.82f + 0.18f * Mathf.Sin(x * 0.6f + seed) * 0.4f
                                  : Mathf.Max(Mathf.Pow(1f - Mathf.Min(1f, Mathf.Abs(u - p1) * 1.4f), 0.7f), 0.7f * Mathf.Pow(1f - Mathf.Min(1f, Mathf.Abs(u - p2) * 1.6f), 0.8f));
                prof *= 1f - Mathf.Pow(Mathf.Abs(u), 6f) * 0.6f;
                top[x] = baseY - Mathf.Max(2, Mathf.RoundToInt(height * prof + (Noise.Hash(x, 0, seed) - 0.5f) * 2f));
            }
            Color32 lit = C(232, 244, 252), mid = C(196, 224, 242), shade = C(150, 196, 226), deep = C(112, 164, 206), water = C(96, 150, 190);
            for (int x = 0; x < W; x++)
            {
                if (top[x] < 0) continue;
                float u = (x + 0.5f - cx) / half;
                for (int y = top[x]; y <= baseY; y++)
                {
                    int d = y - top[x];
                    Color32 col = u < -0.2f ? lit : u < 0.35f ? mid : shade;
                    if (d < 2) col = C(250, 252, 255);                                    // tuyết đỉnh
                    else if (d == 2) col = Lerp(col, C(250, 252, 255), 0.5f);
                    if (y >= baseY - 1) col = water;                                      // mép nước
                    else if (y >= baseY - 3) col = Lerp(col, deep, 0.5f);
                    // khe nứt dọc
                    if (d > 3 && y < baseY - 2 && Mathf.Abs(Mathf.Sin(x * 0.9f + seed)) > 0.97f) col = deep;
                    c.Set(x, y, col);
                }
                // cột băng rủ ở mép mỏm
                if (x > 0 && x < W - 1 && top[x - 1] >= 0 && top[x + 1] >= 0 && top[x] < top[x - 1] - 2 && Noise.Hash(x, 1, seed) > 0.4f)
                    c.Set(x - 1, top[x - 1] + 1, C(200, 236, 250));
            }
            if (wall)
                for (int k = 0; k < 6; k++)                                                // tảng băng vụn dưới chân vách
                {
                    int x = rng.Next(2, W - 4);
                    c.Rect(x, baseY - 1, 3, 2, rng.Next(0, 2) == 0 ? lit : mid);
                }
            c.Outline(C(28, 48, 80));
            return c.ToSprite(cx, baseY);
        }

        // =====================================================================
        //  TUYẾT RƠI: một tấm ảnh lặp theo ô SnowTile (ghép liền mép) cho mỗi lớp – cả màn tuyết chỉ là 1 sprite.
        //  layer 0: hạt nhỏ mờ ở xa · layer 1: hạt sáng gần + vài bông chữ thập
        // =====================================================================
        public const int SnowTile = 96, SnowLayerW = SnowTile * 3, SnowLayerH = SnowTile * 5;

        public static Sprite SnowLayer(int layer)
        {
            var c = new PixelCanvas(SnowLayerW, SnowLayerH);
            var rng = new System.Random(layer == 0 ? 501 : 733);
            int n = layer == 0 ? 7 : 4;
            var flakes = new Vector3[n];
            for (int i = 0; i < n; i++) flakes[i] = new Vector3(rng.Next(1, SnowTile - 1), rng.Next(1, SnowTile - 1), rng.Next(0, 5));
            Color32 far = C(206, 222, 255, 120), nearC = C(246, 250, 255, 220), arm = C(220, 236, 255, 110);
            for (int ty = 0; ty < SnowLayerH; ty += SnowTile)
                for (int tx = 0; tx < SnowLayerW; tx += SnowTile)
                    foreach (var f in flakes)
                    {
                        int x = tx + (int)f.x, y = ty + (int)f.y;
                        if (layer == 0) { c.Set(x, y, far); continue; }
                        c.Set(x, y, nearC);
                        if (f.z == 0) { c.Set(x - 1, y, arm); c.Set(x + 1, y, arm); c.Set(x, y - 1, arm); c.Set(x, y + 1, arm); }
                    }
            return c.ToSprite(0, 0);
        }

        // =====================================================================
        //  BÀ SƯƠNG – mua cá ở Đảo Băng (16x25 như ông Tư): mũ trùm viền lông, áo parka đỏ mận
        // =====================================================================
        public static Sprite[] IceMerchant() => new[] { IceMerchantFrame(0, false), IceMerchantFrame(1, false), IceMerchantFrame(0, true) };

        static Sprite IceMerchantFrame(int breath, bool blink)
        {
            var c = new PixelCanvas(16, 25);
            int y0 = 4 + breath;
            Color32 park = C(152, 50, 62), parkSh = C(112, 34, 48), parkHi = C(190, 78, 82), trim = C(232, 230, 236), trimSh = C(190, 190, 204);
            Color32 skin = C(232, 186, 152), skinSh = C(196, 146, 118), cheek = C(236, 128, 120), eye = C(30, 22, 26);
            Color32 pants = C(52, 46, 62), boot = C(196, 170, 138), bootSh = C(150, 124, 98), toggle = C(236, 194, 92), mitt = C(80, 120, 170);
            // chân + ủng lông
            c.Rect(5, y0 + 15, 2, 21 - (y0 + 15), pants); c.Rect(9, y0 + 15, 2, 21 - (y0 + 15), pants);
            c.Rect(4, 20, 3, 2, boot); c.Rect(9, 20, 3, 2, boot); c.Set(6, 21, bootSh); c.Set(11, 21, bootSh);
            // áo parka dài, viền lông ở gấu, khuy gỗ
            c.Rect(3, y0 + 8, 10, 8, park);
            c.Rect(11, y0 + 8, 2, 8, parkSh);
            c.Rect(3, y0 + 9, 1, 6, parkHi);
            c.Rect(3, y0 + 15, 10, 1, trim); c.Rect(9, y0 + 15, 4, 1, trimSh);
            c.Rect(8, y0 + 8, 1, 7, parkSh);
            c.Set(7, y0 + 10, toggle); c.Set(7, y0 + 13, toggle);
            // tay + găng xanh
            c.Rect(1, y0 + 9, 2, 5, park); c.Rect(13, y0 + 9, 2, 5, parkSh);
            c.Rect(1, y0 + 14, 2, 1, mitt); c.Rect(13, y0 + 14, 2, 1, Mul(mitt, 0.8f));
            // mặt trong mũ trùm
            c.Rect(5, y0 + 3, 6, 4, skin);
            c.Rect(5, y0 + 3, 6, 1, skinSh);
            if (blink) { c.Set(6, y0 + 4, skinSh); c.Set(9, y0 + 4, skinSh); }
            else { c.Set(6, y0 + 4, eye); c.Set(9, y0 + 4, eye); }
            c.Set(5, y0 + 5, cheek); c.Set(10, y0 + 5, cheek);
            c.Set(7, y0 + 6, skinSh); c.Set(8, y0 + 6, skinSh);
            // mũ trùm + viền lông quanh mặt
            c.Rect(4, y0 - 1, 8, 2, park); c.Rect(3, y0, 10, 1, park); c.Rect(10, y0 - 1, 2, 2, parkSh);
            c.Rect(3, y0 + 1, 1, 7, trim); c.Rect(12, y0 + 1, 1, 7, trimSh);
            c.Rect(4, y0 + 1, 8, 1, trim); c.Rect(4, y0 + 2, 1, 6, trimSh); c.Rect(11, y0 + 2, 1, 6, trimSh);
            c.Rect(4, y0 + 7, 8, 1, trim);
            c.Set(5, y0 - 1, parkHi);
            c.Outline(C(24, 18, 28));
            return c.ToSprite(8, 23);
        }

        // =====================================================================
        //  BÁC THIẾT – thợ rèn Đảo Băng (nửa người 16x13 như chú Ba): mũ len, râu đỏ rậm, tạp dề da
        // =====================================================================
        public static Sprite[] IceSmith() => new[] { IceSmithFrame(0, false), IceSmithFrame(1, false), IceSmithFrame(0, true) };

        static Sprite IceSmithFrame(int bob, bool blink)
        {
            var c = new PixelCanvas(16, 13);
            int y0 = 1 + bob;
            Color32 skin = C(222, 162, 122), skinSh = C(182, 124, 92), beard = C(196, 104, 54), beardSh = C(150, 72, 40), beardHi = C(226, 140, 80);
            Color32 hat = C(84, 104, 148), hatSh = C(62, 78, 116), hatHi = C(118, 140, 186), eye = C(26, 20, 24);
            Color32 sweater = C(70, 90, 122), sweaterSh = C(52, 66, 94), apron = C(124, 82, 52), apronSh = C(92, 60, 40), strap = C(64, 42, 30);
            // vai: áo len + tạp dề da (cố định)
            c.Rect(1, 10, 14, 3, sweater); c.Rect(12, 10, 3, 3, sweaterSh);
            c.Rect(4, 10, 8, 3, apron); c.Rect(9, 10, 3, 3, apronSh);
            c.Set(4, 10, strap); c.Set(11, 10, strap);
            // cổ
            c.Rect(6, y0 + 8, 4, 10 - (y0 + 8), skinSh);
            // đầu
            c.Rect(4, y0 + 3, 8, 5, skin);
            c.Rect(11, y0 + 4, 1, 3, skinSh);
            // râu đỏ rậm phủ cằm
            c.Rect(3, y0 + 6, 10, 3, beard); c.Rect(4, y0 + 9, 8, 1, beard); c.Rect(5, y0 + 10, 6, 1, beardSh);
            c.Rect(10, y0 + 6, 3, 3, beardSh); c.Set(4, y0 + 6, beardHi); c.Set(5, y0 + 7, beardHi);
            c.Rect(6, y0 + 6, 4, 1, skinSh);                                  // miệng
            // mắt + lông mày
            c.Rect(5, y0 + 3, 2, 1, beardSh); c.Rect(9, y0 + 3, 2, 1, beardSh);
            if (blink) { c.Set(6, y0 + 4, skinSh); c.Set(9, y0 + 4, skinSh); }
            else { c.Set(6, y0 + 4, eye); c.Set(9, y0 + 4, eye); }
            c.Set(7, y0 + 5, skinSh); c.Set(8, y0 + 5, C(206, 120, 100));    // mũi đỏ vì lạnh
            // mũ len có gấp vành
            c.Rect(4, y0, 8, 3, hat); c.Rect(5, y0 - 1, 6, 1, hat);
            c.Rect(3, y0 + 2, 10, 1, hatHi); c.Rect(10, y0, 2, 2, hatSh);
            for (int x = 5; x < 11; x += 2) c.Set(x, y0, hatSh);
            c.Outline(C(22, 16, 22));
            return c.ToSprite(8, 13);
        }
    }
}
