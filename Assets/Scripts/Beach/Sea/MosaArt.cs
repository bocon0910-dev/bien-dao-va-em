#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Bộ xương Mosasaurus khổng lồ nằm ở rìa phải biển Đảo Dừa (chỉ để ngắm – thuyền đi xuyên qua).
    ///
    /// Vẽ bằng "3D giả": mỗi khúc xương có toạ độ thế giới (x, y) + độ cao z so với mặt nước, chiếu về góc nhìn 3/4 của game
    /// (màn hình = (x, y − z·K)), có z-buffer. Phần nhô lên (z &gt; 0): màu xương ngà có đổ bóng, viền bọt ở chỗ xương chạm nước;
    /// phần chìm (z &lt; 0): nhuốm màu nước, mờ dần theo độ sâu. Đầu hướng ra khơi (lên trên bản đồ), đuôi về phía đảo.
    ///
    /// Render(c, ox, oy) vẽ phần bộ xương rơi vào ô canvas c có góc trên-trái ở toạ độ thế giới (ox, oy) – game cắt thành
    /// các ô 256×256 (bỏ ô trống) làm sprite; preview vẽ cả khối.
    /// </summary>
    public static class MosaArt
    {
        const float K = 0.8f;                         // nâng 1 đơn vị độ cao → lên 0,8 px trên màn hình

        // ---- đường sống lưng (toạ độ thế giới, từ mõm → chóp đuôi) ----
        // nằm NGANG giữa Biển sâu (≈ 3.500 px ra khơi, biển rộng ~4.600 px ở đó): đầu bên phải, đuôi bên trái, uốn chữ S nhẹ
        static readonly Vector2[] SpineCtrl =
        {
            new Vector2(1880, -3560), new Vector2(1600, -3500), new Vector2(1300, -3420), new Vector2(1000, -3385),
            new Vector2(700, -3420), new Vector2(400, -3500), new Vector2(100, -3580), new Vector2(-200, -3620),
            new Vector2(-500, -3600), new Vector2(-800, -3540), new Vector2(-1100, -3480), new Vector2(-1400, -3460),
            new Vector2(-1720, -3500),
        };

        public const float SkullLen = 440f, NeckEnd = 560f, TorsoEnd = 1560f;
        static List<Vector2> pts; static List<float> arc;

        static Vector2 Ctrl(int i) => SpineCtrl[i];

        static void BuildPath()
        {
            if (pts != null) return;
            pts = new List<Vector2>(); arc = new List<float>();
            for (int i = 0; i < SpineCtrl.Length - 1; i++)
            {
                Vector2 p0 = Ctrl(Mathf.Max(0, i - 1)), p1 = Ctrl(i), p2 = Ctrl(i + 1), p3 = Ctrl(Mathf.Min(SpineCtrl.Length - 1, i + 2));
                for (int k = 0; k < 40; k++)
                {
                    float t = k / 40f, t2 = t * t, t3 = t2 * t;
                    pts.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            pts.Add(Ctrl(SpineCtrl.Length - 1));
            arc.Add(0f);
            for (int i = 1; i < pts.Count; i++) arc.Add(arc[i - 1] + Vector2.Distance(pts[i - 1], pts[i]));
        }

        public static float Length { get { BuildPath(); return arc[arc.Count - 1]; } }

        /// Điểm trên sống lưng ở quãng s (px từ mõm) + hướng tiếp tuyến (về phía đuôi).
        static Vector2 At(float s, out Vector2 dir)
        {
            BuildPath();
            s = Mathf.Clamp(s, 0f, arc[arc.Count - 1]);
            int lo = 0, hi = arc.Count - 1;
            while (hi - lo > 1) { int m = (lo + hi) / 2; if (arc[m] <= s) lo = m; else hi = m; }
            float k = (s - arc[lo]) / Mathf.Max(0.001f, arc[hi] - arc[lo]);
            dir = (pts[hi] - pts[lo]).normalized;
            return Vector2.Lerp(pts[lo], pts[hi], k);
        }

        /// Khung bao toàn bộ bộ xương (toạ độ thế giới).
        public static RectInt Bounds
        {
            get
            {
                BuildPath();
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var p in pts) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
                int pad = 240;
                return new RectInt((int)x0 - pad, (int)y0 - pad, (int)(x1 - x0) + pad * 2, (int)(y1 - y0) + pad * 2);
            }
        }

        // ---- bảng màu ----
        // xương hoá thạch phơi nắng gió: ngà bạc màu ngả xám, ố vàng nâu, rỉ sắt, muối trắng
        static readonly Color32 B0 = C(238, 230, 206), B1 = C(214, 202, 172), B2 = C(180, 164, 132), B3 = C(138, 122, 98),
                                B4 = C(92, 82, 72), B5 = C(50, 46, 50), Cav = C(30, 28, 34),
                                Ochre = C(168, 128, 78), Rust = C(126, 76, 48), Salt = C(250, 250, 244), Lichen = C(150, 150, 112), ShadowC = C(6, 36, 50, 120), Foam = C(236, 248, 252), WaterTint = C(22, 88, 108),
                                Algae = C(96, 128, 74), AlgaeD = C(62, 92, 58), Barn = C(176, 182, 176);

        // ---- bộ đệm vẽ ----
        static PixelCanvas tgt; static int tox, toy; static float[] zb;

        static void Plot(float wx, float wy, float z, Color32 col, float depth)
        {
            int sx = Mathf.RoundToInt(wx) - tox, sy = Mathf.RoundToInt(wy - z * K) - toy;
            if (sx < 0 || sy < 0 || sx >= tgt.W || sy >= tgt.H) return;
            int i = sy * tgt.W + sx;
            if (depth < zb[i]) return;
            zb[i] = depth;
            tgt.Set(sx, sy, col);
            if (z > 0.8f && col.a > 200)
            {
                int hx = Mathf.RoundToInt(wx + z * 0.55f) - tox, hy = Mathf.RoundToInt(wy + z * 0.22f) - toy;
                if (hx >= 0 && hy >= 0 && hx < tgt.W && hy < tgt.H)
                {
                    int j = hy * tgt.W + hx;
                    if (zb[j] < -1e5f) { zb[j] = -1e5f; tgt.Set(hx, hy, ShadowC); }
                }
            }
        }

        /// Màu xương theo độ sáng (0 tối … 1 sáng) và độ cao: dưới nước nhuốm màu biển, mờ dần.
        static Color32 Shade(float lit, float z, int x, int y)
        {
            float b = (Noise.Bayer(x, y) - 0.5f) * 0.12f;
            if (z >= 0f && z < 5f) lit -= (5f - z) * 0.05f;                     // tối dần sát mặt nước (bóng khuất)
            float mott = Noise.Value(x / 11f, y / 11f, 3);
            float pitT = 0.012f + 0.07f * Mathf.Clamp01((mott - 0.35f) * 2f);   // chỗ mục nhiều thì rỗ dày
            if (Noise.Hash(x, y, 9) < pitT) lit -= 0.3f;                         // lỗ rỗ xương xốp
            lit = Mathf.Clamp01((lit - 0.5f) * 1.4f + 0.5f + b * 0.6f);
            Color32 c = lit > 0.86f ? B0 : lit > 0.68f ? B1 : lit > 0.48f ? B2 : lit > 0.3f ? B3 : lit > 0.14f ? B4 : B5;
            c = Lerp(c, Ochre, Mathf.Clamp01((mott - 0.48f) * 1.8f) * 0.5f);   // mảng ố vàng
            float streak = Noise.Value(x / 2.4f, y / 24f, 4);                    // vệt rỉ chảy dọc
            if (streak > 0.7f) c = Lerp(c, Rust, Mathf.Min(0.6f, (streak - 0.7f) * 2.6f));
            float lich = Noise.Value(x / 5f, y / 5f, 13);                        // địa y xám xanh
            if (z > 3f && lich > 0.8f) c = Lerp(c, Lichen, 0.55f);
            float cr = Noise.Value(x / 15f, y / 15f, 5) * 0.7f + Noise.Value(x / 5f, y / 5f, 6) * 0.3f;   // vết nứt ngoằn ngoèo
            if (Mathf.Abs(cr - 0.5f) < 0.014f) c = B5;
            else if (Mathf.Abs(cr - 0.5f) < 0.026f) c = Lerp(c, B4, 0.5f);
            if (z > 12f && lit > 0.62f && mott < 0.45f && Noise.Value(x / 2f, y / 2f, 12) > 0.8f) c = Salt;   // muối đóng thành vảy trên đỉnh
            if (z >= 0f && z < 3.4f)                                              // rêu bám thành mảng quanh mép nước
            {
                float al = Noise.Value(x / 3.5f, y / 3.5f, 8);
                if (al > 0.38f + z * 0.07f) c = al > 0.62f ? AlgaeD : Algae;
                else if (z < 1.6f && ((x + y) & 1) == 0) c = Lerp(c, C(150, 200, 210), 0.35f);   // ánh ướt
                if (z < 2.2f && Noise.Hash(x, y, 14) < 0.05f) c = Barn;          // hà
            }
            if (z >= 0f) return c;
            c = Lerp(c, AlgaeD, 0.3f);                                            // dưới nước phủ rêu
            float d = Mathf.Clamp01(-z / 34f);
            var w = Lerp(c, WaterTint, 0.5f + 0.35f * d);
            w.a = (byte)Mathf.RoundToInt(215 - 135 * d);
            return w;
        }

        // =====================================================================
        //  NÉT XƯƠNG (khối trụ tròn): vẽ chuỗi đĩa có đổ bóng theo đường cong 3D
        // =====================================================================
        static readonly List<Vector3> foamAt = new List<Vector3>();

        static void Bone(Vector3 a, Vector3 b, float ra, float rb, float lumpy = 0f, int seed = 0)
        {
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(2, Mathf.CeilToInt(len * 1.6f));
            float ang = Mathf.Atan2(b.y - a.y, b.x - a.x);
            float prevZ = a.z;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 p = Vector3.Lerp(a, b, t);
                float r = Mathf.Lerp(ra, rb, t) * (1f + lumpy * Mathf.Sin(t * 17f + seed))
                        * (0.88f + 0.24f * Noise.Value1(t * len / 7f + seed * 3.1f, 50 + seed));   // dày mỏng thất thường (mòn)
                Disc(p, r, ang);
                if ((prevZ > 0f) != (p.z > 0f) && i > 0) foamAt.Add(new Vector3(p.x, p.y, r));
                prevZ = p.z;
            }
        }

        static bool Visible(float wx, float wy, float z, float depth)
        {
            int sx = Mathf.RoundToInt(wx) - tox, sy = Mathf.RoundToInt(wy - z * K) - toy;
            if (sx < 0 || sy < 0 || sx >= tgt.W || sy >= tgt.H) return false;
            return depth >= zb[sy * tgt.W + sx];
        }

        /// Lát cắt xương hình lục giác (mặt đỉnh phẳng + 6 mặt vát) – khối góc cạnh như đá, không phải ống tròn.
        /// Mép bị gặm sứt theo nhiễu → viền lởm chởm.
        static void Disc(Vector3 p, float r, float ang)
        {
            const float seg = Mathf.PI / 3f;
            float off = ang + Mathf.PI / 2f;
            float rp = r * 0.95f;
            int ri = Mathf.CeilToInt(r);
            for (int dy = -ri; dy <= ri; dy++)
                for (int dx = -ri; dx <= ri; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    float a = Mathf.Atan2(dy, dx);
                    float fa = Mathf.Round((a - off) / seg) * seg + off;
                    float fx = Mathf.Cos(fa), fy = Mathf.Sin(fa);
                    float proj = dx * fx + dy * fy;
                    if (proj > rp) continue;
                    float h = 1f - proj / Mathf.Max(0.5f, rp);                  // 0 ở mép → 1 ở giữa
                    float wx = p.x + dx, wy = p.y + dy;
                    if (h < 0.45f && Noise.Value(wx / 3.2f, wy / 3.2f, 17) > 0.66f + h * 0.6f) continue;   // sứt mẻ
                    bool top = h > 0.55f;
                    float lit = top ? 0.74f : 0.48f + (-fx * 0.45f - fy * 0.6f) * 0.62f;
                    if (!top && h > 0.47f) lit += 0.16f;                         // gờ cạnh bắt sáng
                    float z = p.z + Mathf.Min(h, 0.55f) / 0.55f * r * 0.6f;
                    float depth = wy + z * 1.2f;
                    if (!Visible(wx, wy, z, depth)) continue;
                    Plot(wx, wy, z, Shade(lit, z, (int)wx, (int)wy), depth);
                }
        }

        static void Bezier3(Vector3 a, Vector3 c, Vector3 b, float ra, float rb, int seed)
        {
            int n = 18;
            Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 q = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * c + t * t * b;
                Bone(prev, q, Mathf.Lerp(ra, rb, (i - 1) / (float)n), Mathf.Lerp(ra, rb, t), 0.06f, seed + i);
                prev = q;
            }
        }

        static void FoamRings()
        {
            foreach (var f in foamAt)
            {
                float rx = f.z + 3f, ry = (f.z + 3f) * 0.45f;
                int steps = Mathf.CeilToInt(rx * 6f);
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    int sx = Mathf.RoundToInt(f.x + Mathf.Cos(a) * rx) - tox, sy = Mathf.RoundToInt(f.y + Mathf.Sin(a) * ry) - toy;
                    if (sx < 0 || sy < 0 || sx >= tgt.W || sy >= tgt.H) continue;
                    if (((sx * 7 + sy * 3) & 3) == 0) continue;            // bọt lốm đốm
                    if (zb[sy * tgt.W + sx] > float.MinValue && tgt.Get(sx, sy).a > 230 && Mathf.Sin(a) < 0f) continue;   // không vẽ đè lên xương phía trên
                    tgt.Set(sx, sy, C(236, 248, 252, (byte)(Mathf.Sin(a) > 0f ? 235 : 170)));
                }
            }
            foamAt.Clear();
        }

        // =====================================================================
        //  SỌ: hình nêm dài, vòm sọ nhô khỏi nước, hốc mắt, lỗ mũi, hàm dưới hé mở, răng nón
        // =====================================================================
        static void Skull()
        {
            // v: 0 = chóp mõm → 1 = sau sọ. Nhìn từ trên: mõm dài nhọn, hốc mắt lớn ở 2/3 phía sau, lỗ mũi dài giữa mõm,
            // cửa sổ thái dương sau cùng, hai nhánh hàm dưới lộ hai bên với hàng răng nón trắng.
            for (float s = 10f; s <= SkullLen + 30f; s += 0.5f)                   // hàm dưới: 2 thanh xương dọc hai mép
            {
                Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x);
                float v = s / SkullLen, hw = HalfW(Mathf.Min(1f, v)) + 9f;
                for (int side = -1; side <= 1; side += 2)
                    for (float w = -5f; w <= 5f; w += 0.5f)
                    {
                        float k = w / 5f;
                        float z = -7f + 9f * Mathf.Clamp01((v - 0.55f) / 0.45f) + 5f * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
                        Vector2 q = c + nrm * ((hw + w) * side);
                        float lit = 0.5f - k * side * 0.25f;
                        Plot(q.x, q.y, z, Shade(lit, z, (int)q.x, (int)q.y), q.y + z * 1.2f - 3f);
                    }
            }
            for (float s = 34f; s <= SkullLen * 0.78f; s += 11f)                 // răng nón cong ra ngoài
            {
                Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x);
                float v = s / SkullLen, hw = HalfW(v);
                for (int side = -1; side <= 1; side += 2)
                {
                    float hr = Noise.Hash((int)s, side, 31);
                    if (hr < 0.38f) continue;                                         // răng rụng mất
                    float tl = Mathf.Lerp(7f, 11f, v) * (hr < 0.6f ? 0.45f : 0.8f + 0.2f * hr);   // răng gãy cụt
                    for (int k = 0; k <= (int)(tl * 2); k++)
                    {
                        float t = k / (tl * 2f);
                        float wdt = Mathf.Lerp(2.4f, 0.4f, t);
                        for (float w = -wdt; w <= wdt; w += 0.5f)
                        {
                            Vector2 q = c + nrm * ((hw + 2f + t * tl * 0.75f) * side) + dir * (w + t * tl * 0.35f);
                            float z = 1f - t * 3f;
                            Color32 col = w < -wdt * 0.3f ? B3 : t > 0.7f ? C(196, 170, 120) : B1;   // men răng ố vàng
                            Plot(q.x, q.y, z, col, q.y + z * 1.2f + 4f);
                        }
                    }
                }
            }
            var rnd = new System.Random(7);
            for (float s = 0f; s <= SkullLen * 1.1f; s += 0.5f)                  // sọ trên (kéo quá 10% để bo chỏm sau)
            {
                Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x);
                float v = s / SkullLen, hw = HalfW(v);
                float top = Mathf.Lerp(8f, 30f, Mathf.Pow(v, 0.8f));
                float baseZ = Mathf.Lerp(-10f, -6f, v);
                for (float w = -hw; w <= hw; w += 0.5f)
                {
                    float k = w / hw, ak = Mathf.Abs(k), sg = Mathf.Sign(k);
                    // mặt cắt vòm sọ vát nhiều mặt phẳng (đỉnh phẳng → vai vát → sườn dốc) thay vì vòm tròn
                    float dome, fslope;
                    if (ak < 0.26f) { dome = 1f; fslope = 0f; }
                    else if (ak < 0.52f) { dome = 1f - (ak - 0.26f) / 0.26f * 0.18f; fslope = 0.7f; }
                    else if (ak < 0.8f) { dome = 0.82f - (ak - 0.52f) / 0.28f * 0.4f; fslope = 1.45f; }
                    else { dome = 0.42f * (1f - ak) / 0.2f; fslope = 2.1f; }
                    float ridge = Mathf.Max(0f, 1f - Mathf.Abs(ak - 0.42f) / 0.07f) * 2.5f * Mathf.Clamp01((v - 0.25f) / 0.3f);   // gờ trán sắc (dốc dần, không hở khe)
                    float z = baseZ + top * dome + ridge;
                    Vector2 q = c + nrm * w;
                    int ix = (int)q.x, iy = (int)q.y;
                    // mõm mòn cụt, chỏm sau sọ sứt mẻ
                    if (v < 0.08f && Noise.Value(ix / 3f, iy / 3f, 23) > v / 0.08f * 0.9f) continue;
                    if (ak > 0.86f && Noise.Value(ix / 3.4f, iy / 3.4f, 24) > 0.62f) continue;
                    // một mảng sọ vỡ mất (bên trái, giữa mõm): lộ hàm dưới/nước bên dưới, mép vỡ lộ xương xốp tối
                    float brk = Mathf.Pow((v - 0.46f) / 0.085f, 2f) + Mathf.Pow((w + hw * 0.62f) / (hw * 0.32f), 2f)
                              + (Noise.Value(ix / 4f, iy / 4f, 21) - 0.5f) * 1.1f;
                    if (brk < 1f) continue;
                    float face = (nrm.x * sg * -0.6f + nrm.y * sg * -0.8f);          // mặt vát hướng về nắng (trên-trái)?
                    float lit = 0.66f + face * fslope * 0.2f - (fslope > 2f ? 0.12f : 0f) + ridge * 0.08f;
                    if (brk < 1.3f) lit -= 0.35f;
                    Color32 col = Shade(lit, z, ix, iy);
                    float aw = Mathf.Abs(w);
                    float jag = 0.82f + 0.36f * Noise.Value(ix / 3f, iy / 3f, 25);          // mép hốc mòn lởm chởm
                    bool orbit = Ell(v - 0.68f, aw - hw * 0.55f, 0.075f * jag, hw * 0.2f * jag);
                    bool orbitRim = Ell(v - 0.68f, aw - hw * 0.55f, 0.095f, hw * 0.27f);
                    bool fen = Ell(v - 0.9f, aw - hw * 0.4f, 0.05f * jag, hw * 0.2f * jag);
                    // thành trong của hốc: nửa phía xa nắng thấy vách được chiếu (nâu tối), nửa gần là bóng đen
                    bool wallO = orbit && !Ell(v - 0.68f + 0.02f, aw - hw * 0.55f + hw * 0.05f * sg, 0.075f * jag, hw * 0.2f * jag);
                    bool wallF = fen && !Ell(v - 0.9f + 0.015f, aw - hw * 0.4f + hw * 0.05f * sg, 0.05f * jag, hw * 0.2f * jag);
                    bool nare = aw > hw * 0.08f && aw < hw * 0.2f && v > 0.3f && v < 0.5f;
                    bool pineal = aw < 2.2f && Mathf.Abs(v - 0.8f) < 0.01f;
                    bool suture = (aw < 0.7f && v > 0.5f) || (Mathf.Abs(v - 0.58f) < 0.004f && aw < hw * 0.5f) || Mathf.Abs(v - 0.82f) < 0.004f;
                    if ((wallO || wallF) && z > 0f) col = Noise.Hash(ix, iy, 26) < 0.2f ? B5 : B4;
                    else if (orbit || fen || nare || pineal) col = z > 0f ? Cav : Lerp(Cav, WaterTint, 0.6f);
                    else if (orbitRim && z > 0f) col = Shade(lit - 0.25f, z, ix, iy);
                    else if (suture && z > 0f) col = B3;
                    else if (z > 6f && rnd.NextDouble() < 0.004) { col = Barn; Plot(q.x + 1, q.y, z, B4, q.y + z * 1.2f + 0.1f); }   // hà bám
                    Plot(q.x, q.y, z, col, q.y + z * 1.2f);
                }
            }
        }

        /// Nửa bề ngang sọ theo v (0 mõm → 1 sau sọ)... đổi chiều: s tính từ mõm nên v nhỏ = mõm.
        static float HalfW(float v)
        {
            // mõm nhọn (v≈0) → rộng nhất ở sau sọ (v≈0.85) → bo tròn
            float w = 10f + 78f * Mathf.Pow(Mathf.Clamp01(v / 0.85f), 0.75f);
            if (v > 0.85f) w *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - 0.85f) / 0.25f, 2f)));      // chỏm sau sọ bo tròn
            return Mathf.Max(3f, w);
        }

        static bool Ell(float dv, float dw, float rv, float rw) => (dv * dv) / (rv * rv) + (dw * dw) / (rw * rw) <= 1f;

        // =====================================================================
        //  CỘT SỐNG + SƯỜN + VÂY + ĐUÔI
        // =====================================================================
        static void Vertebra(float s, float size, bool spine)
        {
            Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x);
            // thân đốt sống (chìm) + mỏm ngang
            Bone(new Vector3(c.x - dir.x * size * 0.45f, c.y - dir.y * size * 0.45f, -7f), new Vector3(c.x + dir.x * size * 0.45f, c.y + dir.y * size * 0.45f, -7f), size * 0.5f, size * 0.5f);
            Bone(new Vector3(c.x, c.y, -6f), new Vector3(c.x + nrm.x * size, c.y + nrm.y * size, -9f), size * 0.18f, size * 0.12f);
            Bone(new Vector3(c.x, c.y, -6f), new Vector3(c.x - nrm.x * size, c.y - nrm.y * size, -9f), size * 0.18f, size * 0.12f);
            // gai sống (mỏm gai) nhô lên khỏi mặt nước
            if (spine)
            {
                float hs = Noise.Hash((int)s, 3, 41);
                if (hs < 0.12f) return;                                                 // gai mất
                float tall = hs < 0.4f ? 0.4f : 0.7f + 0.3f * hs;                        // gai gãy ngắn
                Bone(new Vector3(c.x, c.y, -3f), new Vector3(c.x - dir.x * size * 0.3f, c.y - dir.y * size * 0.3f, size * 0.85f * tall), size * 0.22f, size * (hs < 0.4f ? 0.14f : 0.07f));
            }
        }

        static void Rib(float s, int side, float span, float height, int seed)
        {
            Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x) * side;
            Vector3 a = new Vector3(c.x + nrm.x * 6f, c.y + nrm.y * 6f, -8f);
            Vector3 tip = new Vector3(c.x + nrm.x * span + dir.x * span * 0.18f, c.y + nrm.y * span + dir.y * span * 0.18f, -14f);
            Vector3 ctl = new Vector3(c.x + nrm.x * span * 0.45f - dir.x * 6f, c.y + nrm.y * span * 0.45f - dir.y * 6f, height);
            float h = Noise.Hash(seed, side, 61);
            if (h < 0.1f) return;                                                       // sườn mất hẳn
            if (h < 0.42f)                                                              // gãy cụt giữa chừng, đầu gãy chĩa lên
            {
                float cut = 0.4f + h * 0.7f;
                tip = Vector3.Lerp(a, tip, cut) + new Vector3(0, 0, height * (0.75f - cut * 0.4f));
                ctl = Vector3.Lerp(a, ctl, 0.85f);
            }
            else if (h > 0.9f) tip.z -= 10f;                                            // sườn sụp, chìm sâu hơn
            Bezier3(a, ctl, tip, 6f, 2.6f, seed);
        }

        static void Flipper(float s, int side, float len, int seed)
        {
            Vector2 c = At(s, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x) * side;
            Vector3 sh = new Vector3(c.x + nrm.x * 20f, c.y + nrm.y * 20f, -6f);
            Vector3 el = new Vector3(sh.x + nrm.x * len * 0.35f + dir.x * len * 0.1f, sh.y + nrm.y * len * 0.35f + dir.y * len * 0.1f, -4f);
            Bone(sh, el, 8f, 7f);                                     // cánh tay
            for (int d = 0; d < 5; d++)                               // 5 ngón chèo xoè (đa đốt)
            {
                float ang = (-0.55f + d * 0.27f);
                Vector2 dd = (Vector2)(nrm * Mathf.Cos(ang)) + dir * Mathf.Sin(ang + 0.5f);
                Vector3 prev = el;
                float L = len * (0.42f + 0.16f * (2 - Mathf.Abs(d - 2)) / 2f);
                for (int j = 1; j <= 6; j++)
                {
                    Vector3 q = new Vector3(el.x + dd.x * L * j / 6f, el.y + dd.y * L * j / 6f, -4f + (j == 6 ? 2.5f : 0f) - j * 0.4f);
                    Bone(prev, q, 3.6f - j * 0.35f, 3.4f - j * 0.35f, 0.15f, seed + d * 7 + j);
                    prev = q;
                }
            }
        }

        static void TailFin(float s0, float len)
        {
            // vây đuôi Mosasaurus: thuỳ dưới lớn cong xuống, thuỳ trên nhỏ – nhìn trên: các tia vây xoè
            Vector2 c = At(s0, out var dir); Vector2 nrm = new Vector2(-dir.y, dir.x);
            for (int r = -7; r <= 7; r++)
            {
                float k = r / 7f;
                Vector2 d = (dir * (1f - Mathf.Abs(k) * 0.35f) + nrm * (k * (k > 0 ? 1.15f : 0.75f))).normalized;
                float L = len * (k > 0 ? 1f - k * 0.25f : 0.8f - k * 0.3f);
                Bone(new Vector3(c.x, c.y, -9f), new Vector3(c.x + d.x * L, c.y + d.y * L, -15f), 2.6f, 1.2f, 0.1f, r);
            }
        }

        // =====================================================================
        public static void Render(PixelCanvas c, int ox, int oy)
        {
            BuildPath();
            tgt = c; tox = ox; toy = oy;
            zb = new float[c.W * c.H];
            for (int i = 0; i < zb.Length; i++) zb[i] = float.MinValue;
            float L = Length;
            // khung bao của ô đang vẽ (bỏ qua phần ở xa để nhanh)
            float vx0 = ox - 260, vy0 = oy - 260, vx1 = ox + c.W + 260, vy1 = oy + c.H + 260;
            bool Near(float s) { var p = At(s, out _); return p.x > vx0 && p.x < vx1 && p.y > vy0 && p.y < vy1; }

            // đuôi (xa đảo → gần đảo): đốt sống nhỏ dần, gai thưa
            for (float s = L - 30f; s > TorsoEnd; s -= Mathf.Lerp(14f, 30f, Mathf.InverseLerp(L, TorsoEnd, s)))
                if (Near(s)) Vertebra(s, Mathf.Lerp(13f, 34f, Mathf.InverseLerp(L, TorsoEnd, s)), ((int)s / 40) % 2 == 0 && s < L - 300f);
            if (Near(L - 30f)) TailFin(L - 40f, 280f);
            // vây sau, thân + sườn, vây trước, cổ
            if (Near(TorsoEnd - 40f)) { Flipper(TorsoEnd - 40f, 1, 240f, 31); Flipper(TorsoEnd - 40f, -1, 240f, 41); }
            int rib = 0;
            for (float s = TorsoEnd; s >= NeckEnd; s -= 34f)
            {
                if (!Near(s)) { rib++; continue; }
                Vertebra(s, 36f, true);
                if (s < TorsoEnd - 60f && s > NeckEnd + 20f)
                {
                    float k = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(NeckEnd, TorsoEnd - 60f, s));
                    float span = 90f + 120f * k, h = 40f + 72f * k;
                    Rib(s, 1, span, h, rib * 3); Rib(s, -1, span * 0.96f, h, rib * 5);
                }
                rib++;
            }
            if (Near(NeckEnd + 80f)) { Flipper(NeckEnd + 80f, 1, 290f, 11); Flipper(NeckEnd + 80f, -1, 290f, 21); }
            for (float s = NeckEnd; s > SkullLen; s -= 30f) if (Near(s)) Vertebra(s, 32f, true);
            if (Near(SkullLen * 0.5f)) Skull();
            FoamRings();
            tgt = null; zb = null;
        }
    }
}
#endif
