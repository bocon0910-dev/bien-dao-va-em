using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Hình cho thủy cung + thành tựu. Toạ độ PixelCanvas: (0,0) góc trên trái, y hướng xuống. Ánh sáng từ trên-trái.
    ///  - Ngoài đảo (nhìn 3/4 từ trên như cả đảo): khu đất ngổn ngang vật liệu (chưa xây) · toà thủy cung (đã xây).
    ///  - Bên trong (nhìn chính diện, hơi nghiêng): bể kính lớn chiếm nửa trên, bệ gỗ, sàn gỗ phối cảnh, cửa ra.
    ///  - HUD: nút cúp, nút chỉnh sửa (cờ lê + tua vít), kim cương, icon 3 loại thành tựu.
    /// </summary>
    public static class AquariumArt
    {
        // ---------------- ngoài đảo ----------------
        /// Khu đất xây thủy cung: PlotW×PlotH, gốc (pivot) ở giữa mép dưới.
        public const int PlotW = 96, PlotH = 72;
        /// Toà thủy cung: BuildW×BuildH, gốc ở giữa mép dưới; cửa vào ở (DoorX, DoorY) tính từ góc trên trái.
        public const int BuildW = 96, BuildH = 96, DoorX = 48, DoorY = 92;

        static readonly Color32 WorldInk = C(22, 16, 22);
        static readonly Color32 Rope = C(206, 186, 140), RopeSh = C(160, 138, 98);

        // =====================================================================
        //  BỘ VẼ DÙNG CHUNG
        // =====================================================================
        /// Chép các pixel có màu của src lên dst (cùng kích thước), có pha alpha.
        static void Stamp(PixelCanvas dst, PixelCanvas src)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var p = src.Get(x, y);
                    if (p.a == 0) continue;
                    if (p.a == 255) dst.Set(x, y, p); else dst.Blend(x, y, p);
                }
        }

        /// Viền lớp vật thể rồi đóng dấu lên canvas chính, xoá lớp để vẽ vật kế tiếp (mỗi vật có viền riêng).
        static void Commit(PixelCanvas dst, PixelCanvas l, Color32 ink)
        {
            l.Outline(ink);
            Stamp(dst, l);
            l.Clear();
        }

        static void Map(PixelCanvas c, int ox, int oy, string[] rows, string keys, params Color32[] cols)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    int k = keys.IndexOf(rows[y][x]);
                    if (k >= 0) c.Set(ox + x, oy + y, cols[k]);
                }
        }

        /// Chọn màu trong dải theo v ∈ [0,1], dither Bayer giữa hai bậc liền nhau.
        static Color32 Band(Color32[] ramp, float v, int x, int y)
        {
            float f = Mathf.Clamp01(v) * (ramp.Length - 1);
            int i = Mathf.FloorToInt(f);
            if (i >= ramp.Length - 1) return ramp[ramp.Length - 1];
            return f - i > Noise.Bayer(x, y) ? ramp[i + 1] : ramp[i];
        }

        static void HLine(PixelCanvas c, int x0, int x1, int y, Color32 col) { for (int x = x0; x <= x1; x++) c.Set(x, y, col); }

        /// Dây thừng võng giữa hai điểm, có cờ đỏ/trắng treo đều (dây ranh giới công trường).
        static void RopeLine(PixelCanvas c, int xa, int ya, int xb, int yb, float sag, bool flags)
        {
            int n = Mathf.Max(Mathf.Abs(xb - xa), Mathf.Abs(yb - ya));
            int lastFlag = -99;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                int x = Mathf.RoundToInt(Mathf.Lerp(xa, xb, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(ya, yb, t) + Mathf.Sin(t * Mathf.PI) * sag);
                c.Set(x, y, i % 4 == 3 ? RopeSh : Rope);
                if (flags && i - lastFlag >= 7 && i > 3 && i < n - 3)
                {
                    lastFlag = i;
                    bool red = (i / 7) % 2 == 0;
                    Color32 f = red ? C(226, 70, 56) : C(244, 240, 228), fs = red ? C(170, 44, 40) : C(196, 192, 184);
                    if (Mathf.Abs(xb - xa) >= Mathf.Abs(yb - ya))
                    { c.Set(x, y + 1, f); c.Set(x + 1, y + 1, fs); c.Set(x, y + 2, fs); }
                    else
                    { c.Set(x + 1, y, f); c.Set(x + 1, y + 1, fs); c.Set(x + 2, y, fs); }
                }
            }
        }

        // =====================================================================
        //  KHU ĐẤT CHƯA XÂY
        // =====================================================================
        public static PixelCanvas Plot()
        {
            var c = new PixelCanvas(PlotW, PlotH);
            var l = new PixelCanvas(PlotW, PlotH);
            Color32[] sand = { C(158, 126, 92), C(168, 136, 100), C(178, 146, 108), C(188, 156, 116) };

            // ---- nền cát đã san phẳng (nén chặt, sẫm hơn cát bãi) ----
            int x0 = 5, x1 = 90, y0 = 18, y1 = 68;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float ex = Mathf.Min(x - x0, x1 - x), ey = Mathf.Min(y - y0, y1 - y) * 1.5f;
                    float e = Mathf.Min(ex, ey) + (Noise.Value(x / 3.5f, y / 3.5f, 31) - 0.5f) * 3f;
                    if (e < 0) continue;
                    float n = Noise.Value(x / 9f, y / 6f, 32) * 0.55f + 0.3f;
                    Color32 col = Band(sand, n, x, y);
                    if (y % 4 == 1 && Noise.Hash(x / 3, y, 33) > 0.4f) col = Mul(col, 0.95f);      // vệt cào phẳng
                    if (e < 1.4f) col = C(222, 194, 148);                                          // gờ cát bị đẩy ra mép
                    else if (e < 2.6f && Noise.Bayer(x, y) > 0.45f) col = Mul(sand[0], 0.94f);
                    float h = Noise.Hash(x, y, 34);
                    if (h > 0.986f) col = C(136, 106, 78);
                    else if (h < 0.008f) col = C(214, 190, 150);
                    c.Set(x, y, col);
                }
            // vết bánh xe rùa + dấu chân
            for (int i = 0; i <= 60; i++)
            {
                float t = i / 60f;
                int x = Mathf.RoundToInt(66 - 26 * t + Mathf.Sin(t * 4f) * 3f);
                int y = Mathf.RoundToInt(56 - 16 * t);
                if (c.Opaque(x, y)) { c.Set(x, y, C(140, 110, 80)); c.Set(x + 1, y, C(196, 168, 126)); }
            }
            int[,] steps = { { 46, 50 }, { 50, 46 }, { 44, 42 }, { 56, 38 }, { 52, 44 } };
            for (int i = 0; i < steps.GetLength(0); i++)
            {
                int fx = steps[i, 0], fy = steps[i, 1];
                c.Set(fx, fy, C(146, 116, 84)); c.Set(fx, fy + 1, C(146, 116, 84));
                c.Set(fx + 2, fy - 1, C(146, 116, 84)); c.Set(fx + 2, fy, C(146, 116, 84));
            }

            // ---- cọc + dây phía sau ----
            Stake(l, 7, 20); Stake(l, 87, 20);
            Commit(c, l, WorldInk);
            RopeLine(c, 9, 14, 87, 14, 1.5f, true);
            RopeLine(c, 7, 15, 5, 60, 0.8f, false);
            RopeLine(c, 88, 15, 90, 60, 0.8f, false);

            // ---- chồng gỗ xẻ (sau-trái) ----
            Lumber(l, 11, 10);
            Commit(c, l, WorldInk);
            // ---- pallet gạch (sau-phải) ----
            Bricks(l, 63, 12);
            Commit(c, l, WorldInk);
            // ---- ngựa gỗ + tấm ván (giữa) ----
            Sawhorse(l, 44, 26);
            Commit(c, l, WorldInk);
            // ---- gạch lẻ ----
            LooseBrick(l, 60, 35); Commit(c, l, WorldInk);
            LooseBrick(l, 66, 37); Commit(c, l, WorldInk);
            // ---- bao cát (phải) ----
            Bag(l, 75, 44); Commit(c, l, WorldInk);
            Bag(l, 84, 44); Commit(c, l, WorldInk);
            Bag(l, 79, 40); Commit(c, l, WorldInk);
            // ---- đống cát + xẻng (trái) ----
            SandPile(l, 23, 44);
            Commit(c, l, WorldInk);
            Shovel(l, 28, 28);
            Commit(c, l, WorldInk);
            // ---- xô vữa ----
            CementBucket(l, 36, 41);
            Commit(c, l, WorldInk);
            // ---- xe rùa (trước-phải) ----
            Wheelbarrow(l, 64, 50);
            Commit(c, l, WorldInk);

            // ---- cọc + dây phía trước ----
            Stake(l, 4, 68); Stake(l, 89, 68);
            Commit(c, l, WorldInk);
            RopeLine(c, 6, 62, 89, 62, 2f, true);

            // ---- biển "THỦY CUNG" ----
            const string title = "THỦY CUNG";
            int tw = PixelFont.Measure(title);
            int bw = tw + 8, bx = 3, by = 51, bh = 14;
            Color32 post = C(150, 104, 64), postSh = C(112, 76, 48);
            foreach (int px in new[] { bx + 5, bx + bw - 7 })
            {
                l.Rect(px, by + bh, 2, PlotH - 1 - (by + bh), post);
                l.Rect(px + 1, by + bh, 1, PlotH - 1 - (by + bh), postSh);
            }
            Color32 bd = C(186, 138, 88), bdHi = C(214, 168, 112), bdSh = C(146, 102, 64), bdEdge = C(118, 80, 50);
            l.Rect(bx, by, bw, bh, bd);
            for (int y = by; y < by + bh; y++)
                for (int x = bx; x < bx + bw; x++)
                {
                    int r = (y - by) % 5;
                    Color32 col = r == 0 ? bdHi : r == 4 ? bdSh : bd;
                    if (Noise.Hash(x / 4, (y - by) / 5, 35) > 0.8f && r == 2) col = Mul(bd, 0.92f);
                    if (x == bx || x == bx + bw - 1 || y == by + bh - 1) col = bdEdge;
                    c.Set(x, y, col); l.Set(x, y, col);
                }
            Commit(c, l, WorldInk);
            // đinh
            foreach (int px in new[] { bx + 2, bx + bw - 3 }) { c.Set(px, by + 2, C(90, 84, 90)); c.Set(px, by + bh - 3, C(90, 84, 90)); }
            PixelFont.DrawShadowed(c, title, bx + 4, by + 1, C(255, 248, 226), C(104, 64, 38));
            // nón bảo hộ treo ở góc biển
            Color32 hat = C(250, 200, 60), hatSh = C(206, 150, 40);
            l.Rect(bx + bw - 6, by - 3, 5, 2, hat); l.Rect(bx + bw - 5, by - 4, 3, 1, hat);
            l.Rect(bx + bw - 7, by - 1, 7, 1, hatSh); l.Set(bx + bw - 5, by - 4, C(255, 240, 160));
            Commit(c, l, WorldInk);
            return c;
        }

        static void Stake(PixelCanvas l, int x, int gy)
        {
            Color32 w = C(200, 156, 100), s = C(146, 104, 66);
            l.Rect(x, gy - 8, 1, 8, w); l.Rect(x + 1, gy - 8, 1, 8, s);
            l.Set(x, gy - 8, C(236, 84, 64)); l.Set(x + 1, gy - 8, C(190, 56, 46));
            l.Set(x, gy - 7, C(236, 84, 64)); l.Set(x + 1, gy - 7, C(190, 56, 46));
        }

        static void Lumber(PixelCanvas l, int x, int y)
        {
            Color32 top = C(226, 186, 126), topS = C(204, 160, 104), face = C(190, 140, 88), faceS = C(158, 112, 70), gap = C(100, 66, 44);
            Color32 end = C(238, 206, 150), ring = C(196, 150, 96);
            int W = 25, D = 8;
            // mặt trên: các tấm ván nằm dọc theo x, mỗi tấm sâu 2 px
            for (int j = 0; j < D; j++)
                for (int i = 0; i < W; i++)
                {
                    int ext = (j / 2) % 2 == 0 ? 0 : 2;
                    if (i >= W - 2 + ext && ext == 0) continue;
                    Color32 col = j % 2 == 1 ? topS : top;
                    if (Noise.Hash((x + i) / 5, j / 2, 36) > 0.78f) col = Mul(col, 0.94f);
                    if (Noise.Hash(x + i, y + j, 37) > 0.96f) col = Mul(col, 0.84f);
                    l.Set(x + i, y + j, col);
                }
            for (int j = 0; j < D; j += 4) { l.Set(x + W - 1, y + j + 2, end); l.Set(x + W - 1, y + j + 3, ring); }
            // mặt trước: 3 lớp ván, so le
            int[] ext2 = { 2, 0, 3 };
            for (int k = 0; k < 3; k++)
                for (int r = 0; r < 3; r++)
                {
                    int yy = y + D + k * 3 + r, len = W + ext2[k] - 1;
                    for (int i = -1 + (k == 1 ? 1 : 0); i < len; i++)
                    {
                        Color32 col = r == 2 ? gap : r == 0 ? face : faceS;
                        if (r < 2 && i >= len - 1) col = r == 0 ? end : ring;          // đầu thớ gỗ
                        if (r < 2 && Noise.Hash(x + i, k, 38) > 0.93f) col = Mul(col, 0.85f);
                        l.Set(x + i, yy, col);
                    }
                }
            // thanh kê giữa các lớp
            l.Rect(x + 4, y + D + 2, 2, 1, C(70, 46, 34)); l.Rect(x + 20, y + D + 5, 2, 1, C(70, 46, 34));
        }

        static void Bricks(PixelCanvas l, int x, int y)
        {
            Color32 bTop = C(222, 128, 92), bFace = C(190, 92, 64), bFaceS = C(164, 76, 54), joint = C(118, 56, 42), bHi = C(240, 158, 120);
            Color32 pal = C(196, 150, 98), palS = C(140, 98, 62), palGap = C(60, 40, 32);
            int W = 22, D = 6, Hf = 9;
            // mặt trên chồng gạch
            for (int j = 0; j < D; j++)
                for (int i = 0; i < W; i++)
                {
                    int row = j / 3, r = j % 3;
                    bool vj = ((i + row * 3) % 7) == 6;
                    Color32 col = r == 2 || vj ? Mul(bTop, 0.8f) : r == 0 ? bHi : bTop;
                    l.Set(x + i, y + j, col);
                }
            // mặt trước: hàng gạch so le
            for (int j = 0; j < Hf; j++)
                for (int i = 0; i < W; i++)
                {
                    int course = j / 3, r = j % 3;
                    bool vj = ((i + course * 3) % 7) == 6;
                    Color32 col = r == 2 || vj ? joint : r == 0 ? bFace : bFaceS;
                    if (!vj && r < 2 && Noise.Hash((i + course * 3) / 7, course, 39) > 0.7f) col = Mul(col, 0.9f);
                    l.Set(x + i, y + D + j, col);
                }
            // pallet gỗ
            int py = y + D + Hf;
            l.Rect(x - 1, py, W + 2, 1, pal);
            l.Rect(x - 1, py + 1, W + 2, 2, palGap);
            foreach (int bx in new[] { x - 1, x + W / 2 - 1, x + W - 2 }) l.Rect(bx, py + 1, 3, 2, palS);
            l.Rect(x - 1, py + 3, W + 2, 1, palS);
        }

        static void LooseBrick(PixelCanvas l, int x, int y)
        {
            l.Rect(x, y, 5, 2, C(222, 128, 92));
            l.Rect(x, y + 2, 5, 2, C(184, 88, 62));
            l.Set(x, y, C(240, 158, 120));
        }

        static void Sawhorse(PixelCanvas l, int x, int y)
        {
            Color32 leg = C(150, 106, 66), legS = C(116, 80, 52), top = C(222, 182, 122), face = C(176, 128, 82);
            foreach (int lx in new[] { x + 3, x + 16 })
            {
                l.Line(lx, y + 3, lx - 2, y + 11, leg);
                l.Line(lx + 1, y + 3, lx + 3, y + 11, legS);
            }
            l.Rect(x + 1, y + 7, 18, 1, legS);
            // tấm ván đặt trên
            l.Rect(x - 2, y, 24, 2, top);
            l.Rect(x - 2, y, 24, 1, Mul(top, 1.08f));
            l.Rect(x - 2, y + 2, 24, 1, face);
            l.Set(x + 21, y, C(240, 210, 156)); l.Set(x + 21, y + 1, C(196, 150, 96));
            // cưa tay đặt trên ván
            l.Rect(x + 8, y - 1, 8, 1, C(196, 204, 216));
            l.Rect(x + 15, y - 2, 3, 2, C(176, 62, 52));
        }

        static void Plank(PixelCanvas l, int x, int y, int len, int rise)
        {
            for (int i = 0; i < len; i++)
            {
                int yy = y + Mathf.RoundToInt(i * rise / (float)len);
                l.Set(x + i, yy, C(222, 182, 122));
                l.Set(x + i, yy + 1, C(176, 128, 82));
            }
            l.Set(x + len - 1, y + rise, C(238, 206, 150));
        }

        static void Bag(PixelCanvas l, int cx, int cy)
        {
            Color32 b = C(206, 186, 134), hi = C(228, 212, 166), sh = C(166, 144, 100), tie = C(130, 104, 70);
            for (int y = -3; y <= 3; y++)
                for (int x = -4; x <= 4; x++)
                {
                    float dx = x / 4.4f, dy = y / 3.1f;
                    if (dx * dx + dy * dy > 1f) continue;
                    float s = -dx * 0.3f - dy * 0.8f + (Noise.Bayer(cx + x, cy + y) - 0.5f) * 0.3f;
                    l.Set(cx + x, cy + y, s > 0.35f ? hi : s < -0.35f ? sh : b);
                }
            l.Set(cx + 4, cy - 1, tie); l.Set(cx + 5, cy - 1, tie);
            l.Set(cx - 1, cy, sh);
        }

        static void SandPile(PixelCanvas l, int cx, int cy)
        {
            Color32[] ramp = { C(196, 162, 112), C(222, 192, 140), C(240, 216, 168), C(252, 238, 200) };
            for (int y = -7; y <= 4; y++)
                for (int x = -11; x <= 11; x++)
                {
                    float dx = x / 11.5f, dy = y < 0 ? y / 7.5f : y / 4.5f;
                    float r = dx * dx + dy * dy;
                    if (r > 1f) continue;
                    float hgt = 1f - r;
                    float v = 0.35f + hgt * 0.35f - dx * 0.25f - (y > 0 ? 0.25f : 0) + (Noise.Hash(cx + x, cy + y, 40) - 0.5f) * 0.15f;
                    l.Set(cx + x, cy + y, Band(ramp, v, cx + x, cy + y));
                }
        }

        static void Shovel(PixelCanvas l, int x, int y)
        {
            Color32 wood = C(204, 156, 96), woodS = C(150, 106, 64), steel = C(170, 180, 196), steelS = C(116, 124, 142), steelHi = C(220, 228, 238);
            // tay cầm chữ D
            l.Rect(x, y, 4, 1, wood); l.Set(x, y + 1, wood); l.Set(x + 3, y + 1, woodS); l.Rect(x + 1, y + 2, 2, 1, woodS);
            // cán chéo xuống-trái
            l.Line(x + 1, y + 3, x - 3, y + 13, wood);
            l.Line(x + 2, y + 3, x - 2, y + 13, woodS);
            // lưỡi xẻng cắm vào cát
            l.Rect(x - 5, y + 13, 5, 3, steel);
            l.Rect(x - 5, y + 13, 5, 1, steelHi);
            l.Rect(x - 1, y + 14, 1, 2, steelS);
            l.Rect(x - 4, y + 16, 3, 1, steelS);
        }

        static void CementBucket(PixelCanvas l, int x, int y)
        {
            Color32 m = C(150, 160, 176), d = C(98, 106, 122), hi = C(206, 214, 226), cem = C(176, 176, 170), cemS = C(140, 140, 136);
            l.Rect(x + 1, y + 2, 7, 6, m);
            l.Rect(x + 6, y + 2, 2, 6, d);
            l.Rect(x + 2, y + 2, 1, 6, hi);
            l.Rect(x + 1, y + 5, 7, 1, d);
            l.Ellipse(x + 4.5f, y + 2f, 4f, 1.8f, hi);
            l.Ellipse(x + 4.5f, y + 2.2f, 3f, 1.1f, cem);
            l.Set(x + 5, y + 2, cemS);
            // quai xô
            l.Set(x, y, d); l.Set(x + 1, y - 1, d); l.Rect(x + 2, y - 2, 5, 1, d); l.Set(x + 7, y - 1, d); l.Set(x + 8, y, d);
        }

        static void Wheelbarrow(PixelCanvas l, int x, int y)
        {
            Color32 tub = C(64, 140, 110), tubS = C(44, 104, 84), tubHi = C(110, 186, 150), rim = C(150, 210, 180);
            Color32 load = C(214, 184, 138), loadS = C(190, 158, 114), frame = C(70, 70, 82), wood = C(186, 138, 88);
            // cán + chân phía sau
            l.Line(x - 6, y + 3, x + 2, y + 6, wood);
            l.Line(x - 6, y + 6, x + 2, y + 8, Mul(wood, 0.8f));
            l.Rect(x - 7, y + 3, 2, 1, C(60, 50, 50)); l.Rect(x - 7, y + 6, 2, 1, C(60, 50, 50));
            l.Rect(x + 3, y + 9, 1, 3, frame); l.Rect(x + 8, y + 9, 1, 3, frame);
            // bánh trước
            l.Ellipse(x + 15.5f, y + 9.5f, 2.6f, 2.8f, C(44, 40, 48));
            l.Set(x + 15, y + 9, C(150, 156, 170)); l.Set(x + 14, y + 8, C(90, 90, 100));
            // thùng
            l.Poly(tub, new Vector2(x, y + 3), new Vector2(x + 16, y + 3), new Vector2(x + 13, y + 10), new Vector2(x + 3, y + 10));
            for (int yy = y + 4; yy <= y + 9; yy++)
                for (int xx = x + 1; xx <= x + 15; xx++)
                    if (l.Opaque(xx, yy) && l.Get(xx, yy).Equals(tub))
                    {
                        if (xx > x + 10) l.Set(xx, yy, tubS);
                        else if (xx < x + 4) l.Set(xx, yy, tubHi);
                    }
            // vành + cát chở trong thùng
            l.Rect(x, y, 17, 3, rim);
            l.Rect(x + 1, y - 1, 15, 3, load);
            l.Rect(x + 3, y - 2, 9, 1, load);
            l.Rect(x + 9, y, 6, 2, loadS);
            l.Rect(x + 4, y - 2, 3, 1, C(234, 210, 166));
            l.Rect(x, y + 2, 17, 1, tubS);
        }

        // =====================================================================
        //  TOÀ THỦY CUNG
        // =====================================================================
        public static PixelCanvas Building()
        {
            var c = new PixelCanvas(BuildW, BuildH);
            var g = new PixelCanvas(BuildW, BuildH);
            DrawBuilding(c, g);
            return c;
        }

        /// Phần phát sáng của toà nhà (cửa sổ, đèn) – cùng kích thước Building(), chỉ có pixel sáng, vẽ bằng vật liệu unlit.
        public static PixelCanvas BuildingGlow()
        {
            var c = new PixelCanvas(BuildW, BuildH);
            var g = new PixelCanvas(BuildW, BuildH);
            DrawBuilding(c, g);
            return g;
        }

        static readonly Color32[] Shingle = { C(40, 92, 108), C(56, 124, 138), C(76, 156, 164), C(116, 194, 194) };
        static readonly Color32[] WaterB = { C(22, 62, 104), C(30, 92, 134), C(44, 126, 160), C(70, 166, 186), C(120, 206, 210) };

        static void DrawBuilding(PixelCanvas c, PixelCanvas g)
        {
            var l = new PixelCanvas(BuildW, BuildH);
            Color32 wood = C(176, 126, 82), woodHi = C(206, 158, 106), woodSh = C(136, 92, 60), trim = C(100, 66, 44), trimHi = C(132, 90, 60);
            Color32 stone = C(160, 156, 150), stoneHi = C(196, 192, 184), stoneSh = C(112, 108, 108);
            Color32 white = C(238, 232, 214), whiteSh = C(196, 188, 170);

            // ---------------- hai cánh nhà ----------------
            foreach (bool left in new[] { true, false })
            {
                int wx0 = left ? 4 : 69, wx1 = left ? 27 : 92;
                // tường ván ngang
                for (int y = 58; y <= 83; y++)
                    for (int x = wx0; x <= wx1; x++)
                    {
                        int r = (y - 58) % 4;
                        Color32 col = r == 0 ? woodHi : r == 3 ? woodSh : wood;
                        if (Noise.Hash(x / 6 + (y / 4) * 3, y / 4, 50) > 0.75f && r != 0 && r != 3) col = Mul(col, 0.94f);
                        if (y <= 60) col = Mul(col, y == 58 ? 0.6f : 0.75f);                       // bóng mái hiên
                        if (!left && x <= wx0 + 4 && Noise.Bayer(x, y) < 0.75f - (x - wx0) * 0.15f) col = Mul(col, 0.8f);  // bóng khối giữa
                        l.Set(x, y, col);
                    }
                // cột góc
                l.Rect(wx0, 58, 2, 26, trim); l.Rect(wx0, 58, 1, 26, trimHi);
                l.Rect(wx1 - 1, 58, 2, 26, trim);
                // cửa sổ tròn (ô kính tròn như mạn tàu)
                int pcx = left ? 15 : 81, pcy = 70;
                for (int y = -5; y <= 5; y++)
                    for (int x = -5; x <= 5; x++)
                    {
                        float d = Mathf.Sqrt(x * x + y * y);
                        if (d > 5.2f) continue;
                        if (d > 3.6f) l.Set(pcx + x, pcy + y, (x + y) < -1 ? C(236, 200, 110) : (x + y) > 2 ? C(160, 116, 50) : C(206, 160, 76));
                        else
                        {
                            float v = 0.75f - (y + 3) / 7f * 0.6f;
                            l.Set(pcx + x, pcy + y, Band(WaterB, v, pcx + x, pcy + y));
                            float gv = 1f - d / 3.6f;
                            g.Set(pcx + x, pcy + y, C(120, 230, 240, (int)(120 + gv * 80)));
                        }
                    }
                // cá nhỏ trong cửa tròn
                FishSil(l, pcx + (left ? 0.5f : -0.5f), pcy + 0.5f, 5, C(20, 50, 84), left);
                FishSil(g, pcx + (left ? 0.5f : -0.5f), pcy + 0.5f, 5, C(30, 110, 150, 200), left);
                l.Set(pcx - 2, pcy - 2, C(236, 250, 255)); g.Set(pcx - 2, pcy - 2, C(240, 255, 255));
                // hộp hoa dưới cửa sổ
                l.Rect(pcx - 6, pcy + 7, 13, 3, trim); l.Rect(pcx - 6, pcy + 7, 13, 1, trimHi);
                for (int i = 0; i < 13; i++)
                {
                    float h = Noise.Hash(pcx + i, 3, 51);
                    l.Set(pcx - 6 + i, pcy + 6, h > 0.5f ? C(84, 150, 74) : C(60, 120, 64));
                    if (h > 0.8f) l.Set(pcx - 6 + i, pcy + 5, C(236, 86, 110));
                    else if (h < 0.15f) l.Set(pcx - 6 + i, pcy + 5, C(250, 210, 80));
                }
                Commit(c, l, WorldInk);

                // mái ngói vảy cá xanh ngọc
                int rx0 = left ? 6 : 70, rx1 = left ? 26 : 90, ex0 = left ? 1 : 66, ex1 = left ? 30 : 95;
                for (int y = 42; y <= 59; y++)
                {
                    float t = (y - 42) / 17f;
                    int xa = Mathf.RoundToInt(Mathf.Lerp(rx0, ex0, t)), xb = Mathf.RoundToInt(Mathf.Lerp(rx1, ex1, t));
                    for (int x = xa; x <= xb; x++)
                    {
                        int row = (y - 42) / 3, r = (y - 42) % 3;
                        int sx = (x + (row % 2) * 2) % 4;
                        float v = 0.62f - t * 0.25f;
                        if (r == 2 || (r == 1 && sx == 0)) v -= 0.28f;      // mép vảy
                        if (r == 0 && sx == 2) v += 0.2f;
                        if (left ? x > xb - 3 : x < xa + 3) v -= 0.12f;
                        Color32 col = Band(Shingle, v, x, y);
                        if (y == 42) col = Shingle[3];
                        if (y >= 58) col = y == 58 ? trimHi : trim;          // máng xối
                        l.Set(x, y, col);
                    }
                }
                Commit(c, l, WorldInk);
                // đèn lồng treo dưới mái hiên (đầu ngoài)
                int lx = left ? 3 : 91;
                Lantern(c, g, lx, 61);
            }

            // ---------------- bậc nền đá dưới cả toà ----------------
            for (int y = 84; y <= 88; y++)
                for (int x = 3; x <= 92; x++)
                {
                    int r = y - 84;
                    bool joint = r == 2 || ((x + (r > 2 ? 4 : 0)) % 8 == 0);
                    Color32 col = r == 0 ? stoneHi : joint ? stoneSh : stone;
                    if (!joint && Noise.Hash(x / 8, r / 3, 52) > 0.6f) col = Mul(col, 0.94f);
                    l.Set(x, y, col);
                }
            Commit(c, l, WorldInk);

            // ---------------- khối giữa ----------------
            // tường + cột
            for (int y = 40; y <= 83; y++)
                for (int x = 26; x <= 70; x++)
                {
                    int bx = (x - 26) % 5;
                    Color32 col = bx == 0 ? woodSh : bx == 1 ? woodHi : wood;
                    if (x > 64) col = Mul(col, 0.9f);
                    l.Set(x, y, col);
                }
            l.Rect(26, 40, 4, 44, white); l.Rect(26, 40, 1, 44, C(255, 252, 240)); l.Rect(29, 40, 1, 44, whiteSh);
            l.Rect(67, 40, 4, 44, white); l.Rect(67, 40, 1, 44, C(255, 252, 240)); l.Rect(70, 40, 1, 44, whiteSh);
            l.Rect(25, 82, 6, 2, whiteSh); l.Rect(66, 82, 6, 2, whiteSh);

            // mặt kính lớn: nước + cá (bể trưng bày nhìn từ ngoài)
            int gx0 = 31, gx1 = 65, gy0 = 45, gy1 = 83;
            for (int y = gy0; y <= gy1; y++)
                for (int x = gx0; x <= gx1; x++)
                {
                    float t = (y - gy0) / (float)(gy1 - gy0);
                    float v = 0.92f - t * 0.85f + Mathf.Max(0, 1f - Mathf.Abs(x - 40 - (y - gy0) * 0.4f) / 4f) * 0.15f;
                    l.Set(x, y, Band(WaterB, v, x, y));
                    int a = (int)(200 - t * 90);
                    g.Set(x, y, Band(new[] { C(40, 140, 190, a), C(70, 190, 220, a), C(130, 236, 240, a) }, v, x, y));
                }
            // cát + rong trong kính
            for (int x = gx0; x <= gx1; x++)
            {
                int top = 80 + Mathf.RoundToInt(Mathf.Sin(x * 0.4f) * 1.2f);
                for (int y = top; y <= gy1; y++) { l.Set(x, y, y == top ? C(196, 190, 150) : C(160, 150, 116)); g.Set(x, y, C(120, 160, 150, 90)); }
            }
            Kelp(l, 33, 80, 12, 0.3f, new[] { C(40, 110, 80), C(70, 150, 90), C(110, 190, 110) }, 1);
            Kelp(l, 63, 80, 16, 1.7f, new[] { C(40, 110, 80), C(70, 150, 90), C(110, 190, 110) }, 1);
            // cá lớn bơi ngang + cá nhỏ
            FishSil(l, 53, 52, 13, C(22, 52, 88), true);
            FishSil(g, 53, 52, 13, C(26, 84, 130, 220), true);
            FishSil(l, 37, 60, 6, C(26, 62, 100), false);
            FishSil(g, 37, 60, 6, C(30, 96, 140, 220), false);
            foreach (var b in new[] { new Vector2Int(44, 50), new Vector2Int(45, 47), new Vector2Int(60, 66) })
            { l.Set(b.x, b.y, C(210, 246, 250)); g.Set(b.x, b.y, C(220, 255, 255)); }
            // khung kính (gỗ trắng) + đố dọc
            Color32 mul = white, mulSh = whiteSh;
            for (int y = gy0 - 1; y <= gy1; y++) { l.Set(gx0 - 1, y, mul); l.Set(gx1 + 1, y, mulSh); }
            HLine(l, gx0 - 1, gx1 + 1, gy0 - 1, mul);
            foreach (int mx in new[] { 39, 57 })
                for (int y = gy0; y < 62; y++) { l.Set(mx, y, mul); g.Set(mx, y, default); }
            HLine(l, gx0, gx1, 61, mul); HLine(l, gx0, gx1, 62, mulSh);
            for (int x = gx0; x <= gx1; x++) { g.Set(x, 61, default); g.Set(x, 62, default); }

            // cửa kép ở giữa
            int dx0 = 40, dx1 = 56, dy0 = 63, dy1 = 83;
            l.Rect(dx0 - 1, dy0, dx1 - dx0 + 3, dy1 - dy0 + 1, trim);
            l.Rect(dx0 - 1, dy0, 1, dy1 - dy0 + 1, trimHi);
            for (int y = dy0 + 1; y <= dy1; y++)
                for (int x = dx0; x <= dx1; x++)
                {
                    bool leftLeaf = x <= 48;
                    int lx0 = leftLeaf ? dx0 : 49, lx1 = leftLeaf ? 47 : dx1;
                    Color32 col = C(150, 100, 62);
                    if (x == lx0) col = C(186, 132, 84);
                    if (x == lx1) col = C(110, 72, 46);
                    if (x == 48) col = C(70, 44, 32);
                    // ô kính trên cánh cửa
                    if (x > lx0 + 1 && x < lx1 - 1 && y >= dy0 + 3 && y <= dy0 + 12)
                    {
                        float gv = 1f - (y - dy0 - 3) / 10f;
                        col = Band(new[] { C(196, 140, 70), C(236, 184, 100), C(255, 224, 150) }, gv * 0.8f + 0.2f, x, y);
                        g.Set(x, y, Band(new[] { C(255, 170, 80, 200), C(255, 206, 120, 230), C(255, 236, 180, 255) }, gv * 0.8f + 0.2f, x, y));
                    }
                    if (y == dy0 + 15 && x > lx0 && x < lx1) col = C(120, 80, 50);
                    l.Set(x, y, col);
                }
            l.Set(46, dy0 + 14, C(250, 214, 110)); l.Set(50, dy0 + 14, C(250, 214, 110));
            // mái hiên nhỏ trên cửa
            for (int x = dx0 - 3; x <= dx1 + 3; x++) { l.Set(x, dy0 - 2, Shingle[3]); l.Set(x, dy0 - 1, x % 2 == 0 ? Shingle[1] : Shingle[2]); }
            HLine(l, dx0 - 3, dx1 + 3, dy0, trim);
            Commit(c, l, WorldInk);

            // ---------------- gờ mái + vòm kính ----------------
            for (int y = 35; y <= 40; y++)
                for (int x = 23; x <= 73; x++)
                {
                    Color32 col = y == 35 ? C(255, 252, 240) : y == 36 ? white : y == 40 ? whiteSh : y == 39 ? trim : Mul(white, 0.92f);
                    if (y == 37 && x % 3 == 0) col = whiteSh;          // hàng răng cưa trang trí
                    l.Set(x, y, col);
                }
            // vòm
            float dcx = 48f, dcy = 35f, drx = 20f, dry = 27f;
            for (int y = 7; y <= 34; y++)
                for (int x = 27; x <= 69; x++)
                {
                    float nx = (x + 0.5f - dcx) / drx, ny = (y + 0.5f - dcy) / dry;
                    if (nx * nx + ny * ny > 1f) continue;
                    float nz = Mathf.Sqrt(Mathf.Max(0, 1 - nx * nx - ny * ny));
                    float lit = -nx * 0.5f - ny * 0.4f + nz * 0.3f;
                    float v = 0.35f + lit * 0.45f;
                    float t = (y - 7) / 27f;
                    v -= t * 0.1f;
                    Color32 col = Band(WaterB, v, x, y);
                    // phản chiếu bầu trời góc trên-trái
                    if (nx < -0.2f && nx > -0.6f && ny < -0.2f && ny > -0.85f && (nx - ny) > 0.1f && (nx - ny) < 0.35f) col = C(220, 248, 250);
                    l.Set(x, y, col);
                    int a = (int)(110 + (1 - t) * 40);
                    g.Set(x, y, Band(new[] { C(50, 150, 200, a), C(90, 200, 230, a), C(150, 240, 245, a) }, v, x, y));
                }
            // cá bơi trong vòm (bóng tối)
            FishSil(l, 41, 26, 9, C(24, 64, 104), false);
            FishSil(g, 41, 26, 9, C(30, 90, 140, 200), false);
            FishSil(l, 56, 18, 6, C(28, 72, 110), true);
            FishSil(g, 56, 18, 6, C(34, 100, 150, 200), true);
            // gân vòm (khung trắng)
            foreach (float f in new[] { -0.72f, -0.38f, 0f, 0.38f, 0.72f })
                for (int y = 8; y <= 34; y++)
                {
                    float ny = (y + 0.5f - dcy) / dry;
                    float w = Mathf.Sqrt(Mathf.Max(0, 1 - ny * ny));
                    int x = Mathf.RoundToInt(dcx - 0.5f + f * drx * w);
                    l.Set(x, y, f > 0.1f ? whiteSh : white);
                    g.Set(x, y, default);
                }
            foreach (int ry in new[] { 21, 29 })
                for (int x = 27; x <= 69; x++)
                    if (l.Opaque(x, ry)) { l.Set(x, ry, x > 52 ? whiteSh : white); g.Set(x, ry, default); }
            Commit(c, l, WorldInk);

            // chóp vòm: chong chóng hình cá vàng
            Color32 gold = C(250, 200, 70), goldHi = C(255, 240, 160), goldSh = C(196, 136, 40);
            l.Rect(47, 3, 2, 5, goldSh); l.Set(47, 3, gold);
            l.Rect(44, 1, 7, 2, gold); l.Rect(44, 1, 7, 1, goldHi);
            l.Set(51, 1, goldSh); l.Set(52, 0, goldSh); l.Set(52, 3, goldSh); l.Set(51, 2, goldSh);
            l.Set(45, 1, C(60, 40, 30));
            Commit(c, l, WorldInk);

            // ---------------- biểu tượng vỏ sò vàng trên gờ mái ----------------
            Shell(l, 48, 43, 8, 7);
            Commit(c, l, WorldInk);

            // ---------------- bậc thềm ----------------
            int[] sx0 = { 38, 36, 34 }, sx1 = { 58, 60, 62 };
            for (int s = 0; s < 3; s++)
            {
                int y = 86 + s * 3;
                l.Rect(sx0[s], y, sx1[s] - sx0[s] + 1, 1, stoneHi);
                l.Rect(sx0[s], y + 1, sx1[s] - sx0[s] + 1, 2, s == 2 ? stoneSh : stone);
                for (int x = sx0[s] + 5; x < sx1[s]; x += 7) l.Set(x, y + 1, stoneSh);
            }
            l.Rect(34, 95, 29, 1, Mul(stoneSh, 0.85f));
            Commit(c, l, WorldInk);

            // ---------------- đèn hai bên cửa + chậu cây ----------------
            Lantern(c, g, 34, 64);
            Lantern(c, g, 62, 64);
            PottedPalm(l, 27, 94, false); Commit(c, l, WorldInk);
            PottedPalm(l, 69, 94, true); Commit(c, l, WorldInk);
            PottedFlower(l, 19, 94); Commit(c, l, WorldInk);
            PottedFlower(l, 77, 94); Commit(c, l, WorldInk);
        }

        /// Đèn lồng nhỏ treo (móc ở (x, y)), có quầng sáng ở lớp glow.
        static void Lantern(PixelCanvas c, PixelCanvas g, int x, int y)
        {
            var l = new PixelCanvas(c.W, c.H);
            Color32 iron = C(52, 44, 50), glass = C(250, 210, 130);
            l.Set(x, y, iron); l.Set(x, y + 1, iron);
            l.Rect(x - 1, y + 2, 3, 1, iron);
            l.Rect(x - 1, y + 3, 3, 3, glass);
            l.Set(x, y + 4, C(255, 244, 200));
            l.Rect(x - 1, y + 6, 3, 1, iron);
            Commit(c, l, WorldInk);
            for (int j = -3; j <= 3; j++)
                for (int i = -3; i <= 3; i++)
                {
                    float d = Mathf.Sqrt(i * i + j * j * 1.3f);
                    if (d > 3.4f) continue;
                    if (Mathf.Abs(i) <= 1 && j >= -1 && j <= 1) continue;
                    if (Noise.Bayer(x + i, y + 4 + j) > 1.1f - d / 3.4f) continue;
                    g.Set(x + i, y + 4 + j, C(255, 190, 100, 70));
                }
            g.Rect(x - 1, y + 3, 3, 3, C(255, 218, 140));
            g.Set(x, y + 4, C(255, 250, 225));
        }

        static void PottedPalm(PixelCanvas l, int x, int by, bool flip)
        {
            Color32 pot = C(196, 104, 70), potHi = C(226, 140, 98), potSh = C(150, 74, 52);
            Color32 l0 = C(46, 104, 62), l1 = C(70, 140, 72), l2 = C(108, 176, 86);
            // tán lá: các tàu lá cong toả ra
            float[] ang = { -2.6f, -2.0f, -1.45f, -1.0f, -0.45f };
            for (int k = 0; k < ang.Length; k++)
            {
                float a = ang[k] + (flip ? 0.12f : -0.12f);
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                int len = 7 + (k % 2) * 2;
                for (int s = 0; s <= len; s++)
                {
                    float fx = x + ca * s * 0.9f, fy = by - 8 + sa * s * 0.75f + s * s * 0.06f;
                    int px = Mathf.RoundToInt(fx), py = Mathf.RoundToInt(fy);
                    l.Set(px, py, s < 3 ? l0 : (ca < 0) ? l2 : l1);
                    if (s > 1 && s < len) l.Set(px, py + 1, s % 2 == 0 ? l0 : l1);
                }
            }
            l.Rect(x, by - 9, 1, 3, C(130, 96, 60));
            // chậu
            l.Rect(x - 3, by - 6, 7, 1, potHi);
            l.Rect(x - 3, by - 5, 7, 2, pot);
            l.Rect(x - 2, by - 3, 5, 3, pot);
            l.Rect(x + 2, by - 5, 2, 2, potSh); l.Rect(x + 1, by - 3, 2, 3, potSh);
            l.Set(x - 2, by - 4, potHi);
        }

        static void PottedFlower(PixelCanvas l, int x, int by)
        {
            Color32 pot = C(200, 196, 186), potSh = C(150, 146, 140);
            l.Rect(x - 2, by - 4, 5, 4, pot); l.Rect(x + 1, by - 4, 2, 4, potSh); l.Rect(x - 3, by - 5, 7, 1, C(226, 222, 212));
            Color32 g0 = C(60, 120, 64), g1 = C(90, 156, 76);
            l.Rect(x - 2, by - 7, 5, 2, g0); l.Rect(x - 1, by - 8, 3, 1, g1); l.Set(x - 3, by - 6, g1); l.Set(x + 3, by - 6, g0);
            l.Set(x - 1, by - 8, C(246, 96, 120)); l.Set(x + 1, by - 7, C(255, 210, 90)); l.Set(x - 2, by - 6, C(246, 96, 120));
        }

        /// Vỏ sò quạt vàng (biểu tượng thủy cung), tâm bản lề ở (cx, cy + ry/2).
        static void Shell(PixelCanvas l, int cx, int cy, int rx, int ry)
        {
            Color32 gold = C(250, 200, 70), hi = C(255, 240, 160), sh = C(204, 140, 42), groove = C(170, 104, 32);
            int hy = cy + ry / 2;
            for (int y = cy - ry; y <= hy; y++)
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - hy) / (ry * 1.35f);
                    if (dx * dx + dy * dy > 1f) continue;
                    // vỏ hình quạt: thu hẹp về bản lề
                    float ang = Mathf.Atan2(x + 0.5f - cx, hy - y + 0.5f);
                    if (Mathf.Abs(ang) > 1.25f) continue;
                    // mép vỏ gợn sóng
                    float edge = Mathf.Sqrt(dx * dx + dy * dy);
                    int rib = Mathf.FloorToInt((ang + 1.25f) / 2.5f * 7f);
                    float ribPhase = (ang + 1.25f) / 2.5f * 7f - rib;
                    if (edge > 0.86f && (ribPhase < 0.18f || ribPhase > 0.82f)) continue;
                    Color32 col = ribPhase < 0.2f || ribPhase > 0.8f ? groove : ribPhase < 0.45f ? hi : ribPhase > 0.65f ? sh : gold;
                    if (x > cx + 3 && col.Equals(hi)) col = gold;
                    l.Set(x, y, col);
                }
            // bản lề
            l.Rect(cx - 3, hy, 7, 2, sh); l.Rect(cx - 3, hy, 3, 1, gold);
            l.Set(cx - 2, cy - ry + 2, C(255, 252, 220));
        }

        /// Bóng cá đơn giản (thân bầu dục + đuôi), dùng cho cá nhìn qua kính.
        static void FishSil(PixelCanvas c, float cx, float cy, int len, Color32 col, bool faceLeft)
        {
            float rx = len * 0.36f, ry = Mathf.Max(1.2f, len * 0.2f);
            c.Ellipse(cx, cy, rx, ry, col);
            float dir = faceLeft ? 1 : -1;
            float tx = cx + dir * rx * 0.85f;
            c.Poly(col, new Vector2(tx, cy), new Vector2(tx + dir * len * 0.26f, cy - ry * 1.15f), new Vector2(tx + dir * len * 0.26f, cy + ry * 1.15f));
            if (len >= 9) c.Poly(col, new Vector2(cx - dir * 1, cy - ry + 0.5f), new Vector2(cx + dir * 2, cy - ry - 1.6f), new Vector2(cx + dir * 3, cy - ry + 0.5f));
        }

        // =====================================================================
        //  BÊN TRONG
        // =====================================================================
        /// Toàn cảnh bên trong InW×InH (đặt giữa màn hình, phủ kín mọi tỉ lệ màn hình điện thoại dọc).
        public const int InW = 180, InH = 400;
        /// Vùng cá bơi trong bể (toạ độ trên canvas bên trong).
        public static readonly RectInt TankSwim = new RectInt(18, 70, 144, 150);
        /// Sàn đi lại: hình thang từ FloorTopY (hẹp, cách mép FloorTopInset) tới FloorBottomY (rộng, cách mép FloorBottomInset).
        public const int FloorTopY = 292, FloorBottomY = 392, FloorTopInset = 22, FloorBottomInset = 2;
        /// Cửa ra (chạm / đi tới đây là ra ngoài).
        public static readonly RectInt DoorRect = new RectInt(4, 246, 22, 48);
        /// Biển tên trên bệ bể (code viết chữ "Thủy cung Đảo …" vào đây).
        public static readonly RectInt PlaqueRect = new RectInt(62, 262, 56, 14);

        // kính bể (phần trong khung)
        const int GX0 = 14, GX1 = 165, GY0 = 62, GY1 = 233, Surface = 67;
        static readonly float[] LampX = { 36, 90, 144 };
        const float LampY = 40;

        static readonly Color32 DeepInk = C(6, 20, 36);
        static readonly Color32[] Water =
        {
            C(8, 26, 50), C(10, 38, 68), C(14, 54, 88), C(20, 72, 110), C(28, 96, 136), C(40, 124, 160), C(58, 156, 180), C(88, 192, 200), C(140, 226, 222)
        };
        static readonly Color32[] KelpBack = { C(16, 60, 64), C(24, 82, 74), C(40, 110, 84) };
        static readonly Color32[] KelpFront = { C(26, 84, 62), C(48, 128, 76), C(86, 172, 92) };

        static float LampLight(float x, float y)
        {
            float v = 0;
            foreach (float lx in LampX)
            {
                float dx = (x - lx) / 34f, dy = (y - LampY - 6) / 40f;
                v = Mathf.Max(v, Mathf.Exp(-(dx * dx + dy * dy)));
            }
            return v;
        }

        /// Ánh xanh hắt ra từ bể lên tường quanh khung.
        static float TankSpill(int x, int y)
        {
            float dx = x < 10 ? 10 - x : x > 170 ? x - 170 : 0;
            float dy = y < 46 ? 46 - y : y > 242 ? y - 242 : 0;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(1f - d / 22f);
        }

        // =====================================================================
        //  CÁC LỚP BÊN TRONG (AquariumRoom ghép + chạy hoạt ảnh)
        //   RoomBack → KelpBack(f) → TankDecor → Kelp(f) → [cá] → [bong bóng] → TankLight(f) → Glass → Glare(f)
        //   → FloorCaustics(f) → đồ đạc + nhân vật (theo chiều sâu) → TankGlow (ánh xanh của bể hắt lên mọi thứ)
        // =====================================================================
        /// Mặt kính bể (vùng nhìn thấy nước) – vệt sáng trượt + bong bóng nằm trong vùng này.
        public static readonly RectInt GlassRect = new RectInt(GX0, GY0, GX1 - GX0 + 1, GY1 - GY0 + 1);
        /// Mặt nước (bong bóng vỡ ở đây).
        public const int WaterTopY = Surface;
        /// Miệng máy sủi khí (chuỗi bong bóng bắt đầu ở đây).
        public static readonly Vector2Int BubblerPos = new Vector2Int(158, 224);

        /// Tường, trần, đèn treo, nắp bể, nước nền (đá xa, cát), bệ, sàn + thảm, cửa. Tĩnh, sau cùng.
        public static PixelCanvas RoomBack()
        {
            var c = new PixelCanvas(InW, InH);
            var l = new PixelCanvas(InW, InH);
            Wall(c);
            Lamps(c);
            TankLid(c);
            TankWater(c);
            Cabinet(c);
            Floor(c);
            Door(c, l);
            return c;
        }

        public const int KelpFrames = 6;
        static float KelpAnim(int frame) => (frame % KelpFrames) / (float)KelpFrames * Mathf.PI * 2f;

        /// Rong phía sau (xa, mờ) – nằm SAU đá / san hô.
        public static PixelCanvas KelpRear(int frame)
        {
            var c = new PixelCanvas(InW, InH);
            var l = new PixelCanvas(InW, InH);
            float a = KelpAnim(frame);
            Kelp(l, 34, 224, 120, 1.0f, KelpBack, 2, a);
            Kelp(l, 41, 226, 78, 2.6f, KelpBack, 2, a + 0.9f);
            Kelp(l, 140, 226, 96, 0.2f, KelpBack, 2, a + 1.7f);
            Kelp(l, 148, 222, 132, 1.9f, KelpBack, 2, a + 2.6f);
            Kelp(l, 72, 226, 40, 0.9f, KelpBack, 1, a + 3.4f);
            Commit(c, l, C(8, 30, 46));
            return c;
        }

        /// Rong phía trước (sát kính) – vẫn nằm SAU cá.
        public static PixelCanvas Kelp(int frame)
        {
            var c = new PixelCanvas(InW, InH);
            var l = new PixelCanvas(InW, InH);
            float a = KelpAnim(frame);
            Kelp(l, 19, GY1, 92, 0.4f, KelpFront, 2, a + 0.4f);
            Kelp(l, 25, GY1, 58, 2.1f, KelpFront, 2, a + 1.5f);
            Kelp(l, 160, GY1, 104, 1.2f, KelpFront, 2, a + 2.2f);
            Kelp(l, 154, GY1, 54, 3.0f, KelpFront, 2, a + 3.1f);
            Commit(c, l, DeepInk);
            return c;
        }

        /// Đá, san hô, rương, bình gốm, sao biển, máy sủi khí – tĩnh, sau cá.
        public static PixelCanvas TankDecor()
        {
            var c = new PixelCanvas(InW, InH);
            var l = new PixelCanvas(InW, InH);
            TankBackDecor(c, l);
            // đá + san hô sát mép dưới kính (trước đây đè lên cá – nay nằm sau cá)
            Rock(l, 40, 232, 12, 6, 61, true); Commit(c, l, DeepInk);
            BranchCoral(l, 44, 228, 14, C(246, 112, 138), C(255, 176, 186), C(180, 64, 100), 7); Commit(c, l, DeepInk);
            Tubes(l, 31, 230, C(246, 156, 72), C(255, 204, 130), C(176, 96, 44)); Commit(c, l, DeepInk);
            Rock(l, 136, 233, 14, 5, 62, true); Commit(c, l, DeepInk);
            FanCoral(l, 131, 228, 9, 13, C(176, 96, 214), C(220, 150, 246), C(120, 60, 160)); Commit(c, l, DeepInk);
            Anemone(l, 146, 229); Commit(c, l, DeepInk);
            BrainCoral(l, 96, 231, 6, 3.5f); Commit(c, l, DeepInk);
            return c;
        }

        public const int LightFrames = 6;

        /// Ánh sáng trong nước (bán trong suốt, vẽ đè lên cá + bong bóng): tia sáng chéo, gợn sáng mặt nước, vệt sáng trên cát.
        public static PixelCanvas TankLight(int frame)
        {
            var c = new PixelCanvas(InW, InH);
            float f = (frame % LightFrames) / (float)LightFrames * Mathf.PI * 2f;
            for (int y = Surface; y <= GY1; y++)
                for (int x = GX0; x <= GX1; x++)
                {
                    float t = (y - Surface) / (float)(GY1 - Surface);
                    int a = 0;
                    // tia sáng chéo, lắc nhẹ
                    float ray = 0;
                    for (int k = 0; k < 5; k++)
                    {
                        float x0 = 18 + k * 33 + (k % 2) * 6;
                        float center = x0 + (y - Surface) * 0.3f + Mathf.Sin(f + k * 1.3f) * 2.5f;
                        float w = 5 + (k % 3) * 3;
                        ray = Mathf.Max(ray, (1f - Mathf.Abs(x - center) / w) * (0.55f + 0.45f * Mathf.Sin(f * 1f + k * 2.1f + y / 30f) * 0.5f + 0.2f));
                    }
                    ray *= (1f - t * 0.95f);
                    if (ray > 0f && ray * 0.9f > Noise.Bayer(x, y)) a = 30;
                    // gợn sáng mặt nước
                    if (y <= Surface + 1)
                    {
                        float s = Mathf.Sin(x * 0.45f + f * 2f) + Mathf.Sin(x * 0.17f - f);
                        if (s > 1.1f) a = Mathf.Max(a, 170);
                    }
                    // vệt sáng lấp lánh trên cát
                    if (y >= SandTop(x))
                    {
                        float n = Noise.Value(x / 5f + Mathf.Cos(f) * 1.2f, y / 2.5f + Mathf.Sin(f) * 0.8f, 84)
                                + Noise.Value(x / 3f - Mathf.Sin(f) * 0.9f, y / 4f, 85) * 0.5f;
                        if (n > 1.08f) a = Mathf.Max(a, 70);
                    }
                    else if (t < 0.22f)
                    {
                        // gợn sáng dưới mặt nước
                        float n = Noise.Value(x / 5f + f * 0.4f, y / 2.5f, 86) + Noise.Value(x / 3f - f * 0.3f, y / 4f, 87) * 0.5f;
                        if (n > 1.12f) a = Mathf.Max(a, (int)(46 * (1f - t / 0.22f)));
                    }
                    if (a > 0) c.Set(x, y, C(214, 255, 246, a));
                }
            return c;
        }

        /// Khung bể (gỗ + đồng + đinh tán) và phản chiếu mờ tĩnh trên kính – vẽ đè lên cá và bong bóng.
        public static PixelCanvas Glass()
        {
            var c = new PixelCanvas(InW, InH);
            for (int y = GY0; y <= GY1; y++)
                for (int x = GX0; x <= GX1; x++)
                {
                    float s = x + (y - GY0) * 0.75f;
                    float fade = Mathf.Clamp01(1f - (y - GY0) / 150f);
                    int a = 0;
                    if (s >= 34 && s < 39) a = 34;
                    else if (s >= 42 && s < 44) a = 26;
                    else if (s >= 140 && s < 143 && y < 130) a = 20;
                    if (x == GX0 + 1 && y > GY0 + 6) a = Mathf.Max(a, 24);
                    a = (int)(a * fade);
                    if (a > 0 && Noise.Bayer(x, y) < 0.85f) c.Set(x, y, C(220, 250, 255, a));
                }
            c.Set(GX0 + 3, GY0 + 7, C(235, 255, 255)); c.Set(GX0 + 4, GY0 + 6, C(200, 240, 245, 200)); c.Set(GX0 + 2, GY0 + 8, C(200, 240, 245, 200));
            TankFrame(c);
            return c;
        }

        public const int GlareFrames = 12;

        /// Vệt sáng chéo trượt từ trái sang phải trên mặt kính (khung = GlassRect, góc trên trái là (0,0)).
        public static PixelCanvas Glare(int frame)
        {
            int w = GlassRect.width, h = GlassRect.height;
            var c = new PixelCanvas(w, h);
            float k = Mathf.Clamp01(frame / (float)(GlareFrames - 1));
            float sc = Mathf.Lerp(-30f, w + h * 0.75f + 30f, k);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float s = x + y * 0.75f;
                    float d1 = Mathf.Abs(s - sc), d2 = Mathf.Abs(s - (sc - 13f));
                    float v = Mathf.Max(1f - d1 / 7f, (1f - d2 / 2.5f) * 0.6f);
                    if (v <= 0f) continue;
                    int a = Mathf.RoundToInt(v * 4f) * 16;            // theo nấc cho hợp pixel art
                    if (a > 0) c.Set(x, y, C(236, 252, 255, a));
                }
            return c;
        }

        /// Bong bóng nhỏ (size 1..4): viền sáng + điểm loé, ruột gần trong suốt.
        public static PixelCanvas Bubble(int size)
        {
            size = Mathf.Clamp(size, 1, 4);
            int n = size * 2 + 3;
            var c = new PixelCanvas(n, n);
            float cx = n / 2f, cy = n / 2f, r = size + 0.4f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    if (Mathf.Abs(d - r) < 0.62f) c.Set(x, y, C(170, 236, 240, 210));
                    else if (d < r - 0.6f) c.Set(x, y, C(150, 226, 236, 46));
                }
            int hx = Mathf.FloorToInt(cx - r * 0.45f), hy = Mathf.FloorToInt(cy - r * 0.45f);
            c.Set(hx, hy, C(245, 255, 255));
            return c;
        }

        /// Ánh xanh ngọc của bể hắt ra: quanh khung bể, lên bệ, xuống sàn phía trước. Vẽ ĐÈ lên đồ đạc + nhân vật
        /// (vật đứng gần bể ánh lên xanh); code cho sáng tối chậm theo nhịp nước. Trong lòng kính để trống.
        public static PixelCanvas TankGlow()
        {
            var c = new PixelCanvas(InW, InH);
            for (int y = 0; y < InH; y++)
                for (int x = 0; x < InW; x++)
                {
                    if (x >= GX0 && x <= GX1 && y >= GY0 && y <= GY1) continue;          // trong kính: không phủ
                    float dx = x < 8 ? 8 - x : x > 171 ? x - 171 : 0;
                    float dy = y < 45 ? 45 - y : y > 243 ? y - 243 : 0;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float halo = d <= 0 ? 0.5f : Mathf.Pow(Mathf.Clamp01(1f - d / 34f), 2f) * 0.85f;
                    // sàn trước bệ: vệt sáng loang ra phòng
                    float floor = 0f;
                    if (y >= FloorTopY && y < FloorTopY + 64)
                        floor = Mathf.Pow(1f - (y - FloorTopY) / 64f, 1.6f) * Mathf.Clamp01(1f - Mathf.Abs(x - 90) / 96f) * 0.7f;
                    float v = Mathf.Max(halo, floor);
                    int a = Mathf.RoundToInt(v * 5f) * 11;                                // theo nấc (tối đa ~55)
                    if (a > 0 && v * 1.3f > Noise.Bayer(x, y) * 0.6f) c.Set(x, y, C(80, 214, 222, a));
                }
            return c;
        }

        public const int CausticFrames = 4;

        /// Vệt sáng gợn sóng trên sàn ngay trước bệ (ánh nước rọi ra), bán trong suốt.
        public static PixelCanvas FloorCaustics(int frame)
        {
            var c = new PixelCanvas(InW, InH);
            float f = (frame % CausticFrames) / (float)CausticFrames * Mathf.PI * 2f;
            for (int y = FloorTopY + 1; y < FloorTopY + 46; y++)
            {
                float t = (y - FloorTopY) / (float)(FloorBottomY - FloorTopY);
                float xl = Mathf.Lerp(FloorTopInset, FloorBottomInset, t) + 2, xr = InW - xl;
                float fade = 1f - (y - FloorTopY) / 46f;
                for (int x = Mathf.CeilToInt(xl); x < xr; x++)
                {
                    float n = Noise.Value(x / 7f + Mathf.Cos(f) * 1.1f, (y - FloorTopY) / 3f + Mathf.Sin(f) * 0.7f, 120)
                            + Noise.Value(x / 4f - Mathf.Sin(f) * 0.8f, y / 5f, 121) * 0.5f;
                    float side = Mathf.Clamp01(1f - Mathf.Abs(x - 90) / 86f);
                    if (n > 1.02f && fade * side > Noise.Bayer(x, y) * 0.7f)
                        c.Set(x, y, C(140, 236, 236, (int)(30 + 40 * fade)));
                }
            }
            return c;
        }

        // ---------------- đồ đạc trong phòng: mỗi món một sprite, gốc ở giữa mép dưới chân ----------------
        public const int PropCount = 6;
        public static readonly string[] PropNames = { "bench", "info", "plant", "fern", "lamp", "minitank" };
        public static readonly Vector2Int[] PropFoot =
        {
            new Vector2Int(48, 301), new Vector2Int(132, 301), new Vector2Int(163, 299),
            new Vector2Int(76, 304), new Vector2Int(15, 352), new Vector2Int(159, 350),
        };
        /// Vùng chặn trên sàn của từng món (toạ độ phòng) – chỉ phần chân / đế.
        public static readonly RectInt[] PropBlock =
        {
            new RectInt(35, 294, 27, 5), new RectInt(127, 295, 11, 4), new RectInt(153, 290, 20, 8),
            new RectInt(70, 298, 13, 5), new RectInt(10, 346, 11, 5), new RectInt(148, 342, 23, 7),
        };
        /// Số khung: cây có 3 khung (0 đứng yên, 1 ngả trái, 2 ngả phải – rung khi có người đi sát).
        public static readonly int[] PropFrames = { 1, 1, 3, 3, 1, 1 };

        public static PixelCanvas Prop(int id, int frame)
        {
            var c = new PixelCanvas(InW, InH);
            var l = new PixelCanvas(InW, InH);
            float lean = frame == 1 ? -1f : frame == 2 ? 1f : 0f;
            switch (id)
            {
                case 0: Bench(c, l); break;
                case 1: InfoStand(c, l); break;
                case 2: BigPlant(c, l, lean); break;
                case 3: Fern(c, l, lean); break;
                case 4: FloorLamp(c, l); break;
                default: MiniTank(c, l); break;
            }
            return CropProp(c, PropFoot[id]);
        }

        /// Cắt món đồ ra khỏi canvas cả phòng: canh giữa theo chân (x), đáy = chân (y) → pivot (W/2, H).
        static PixelCanvas CropProp(PixelCanvas c, Vector2Int foot)
        {
            int minX = InW, maxX = -1, minY = InH;
            for (int y = 0; y < InH; y++)
                for (int x = 0; x < InW; x++)
                    if (c.Get(x, y).a > 0) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; }
            if (maxX < 0) return new PixelCanvas(2, 2);
            int half = Mathf.Max(foot.x - minX, maxX - foot.x) + 1;
            int h = Mathf.Max(1, foot.y - minY);
            var o = new PixelCanvas(half * 2, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < o.W; x++)
                {
                    int sx = foot.x - half + x, sy = minY + y;
                    if (c.In(sx, sy)) o.Set(x, y, c.Get(sx, sy));
                }
            return o;
        }

        // ---- giữ tương thích: ghép lớp tĩnh ----
        /// Ảnh tĩnh: phòng + rong + đồ trong bể + đồ đạc (khung 0). Cá vẽ đè lên lớp này.
        public static PixelCanvas InteriorBack()
        {
            var c = RoomBack();
            Stamp(c, KelpRear(0));
            Stamp(c, TankDecor());
            Stamp(c, Kelp(0));
            for (int i = 0; i < PropCount; i++)
            {
                var p = Prop(i, 0);
                var foot = PropFoot[i];
                for (int y = 0; y < p.H; y++)
                    for (int x = 0; x < p.W; x++)
                    {
                        var col = p.Get(x, y);
                        int dx = foot.x - p.W / 2 + x, dy = foot.y - p.H + y;
                        if (col.a > 0 && c.In(dx, dy)) c.Blend(dx, dy, col);
                    }
            }
            return c;
        }

        /// Ảnh tĩnh lớp trước cá: khung + phản chiếu kính.
        public static PixelCanvas InteriorFront() => Glass();

        static void Wall(PixelCanvas c)
        {
            Color32[] ramp = { C(22, 14, 20), C(32, 20, 26), C(44, 28, 30), C(58, 38, 36), C(76, 50, 42), C(100, 68, 52), C(128, 90, 62) };
            for (int y = 0; y < FloorTopY; y++)
                for (int x = 0; x < InW; x++)
                {
                    float lamp = LampLight(x, y);
                    float v = 0.36f + lamp * 0.5f;
                    int bx = x % 11, board = x / 11;
                    v += (Noise.Hash(board, y / 37 + board, 80) - 0.5f) * 0.08f;
                    if (bx == 0) v -= 0.22f; else if (bx == 1) v += 0.06f;
                    if ((y + board * 13) % 37 == 0 && bx != 0) v -= 0.14f;           // nối ván
                    if (Noise.Hash(x, y, 81) > 0.993f) v -= 0.15f;
                    // trần + xà ngang
                    if (y < 12) { v = 0.12f + lamp * 0.2f; if (y % 4 == 3) v -= 0.08f; }
                    else if (y < 18) v = y == 12 ? 0.5f + lamp * 0.3f : y == 17 ? 0.08f : 0.3f + lamp * 0.3f;
                    else if (y < 22) v -= 0.18f * (22 - y) / 4f;                      // bóng dưới xà
                    // nẹp tường + chân tường
                    if (y >= 244 && y < 247) v = y == 244 ? 0.58f : y == 246 ? 0.18f : 0.42f;
                    if (y >= 286) v = y == 286 ? 0.5f : 0.3f;
                    Color32 col = Band(ramp, v, x, y);
                    float spill = TankSpill(x, y);
                    if (spill > 0 && spill * 0.6f > Noise.Bayer(x, y)) col = Lerp(col, C(40, 120, 130), 0.28f);
                    c.Set(x, y, col);
                }
            // vài xà dọc trên trần (phối cảnh)
            foreach (int bx in new[] { 20, 160 })
                for (int y = 0; y < 12; y++) { c.Set(bx, y, C(54, 36, 34)); c.Set(bx + 1, y, C(30, 20, 24)); }
        }

        static void Lamps(PixelCanvas c)
        {
            Color32 cord = C(18, 12, 16), brass = C(176, 124, 60), brassHi = C(226, 180, 100), brassSh = C(118, 78, 40);
            Color32 bulb = C(255, 240, 190), warm = C(255, 200, 110);
            foreach (float fx in LampX)
            {
                int x = (int)fx;
                for (int y = 0; y < 30; y++) c.Set(x, y, cord);
                // chao đèn hình chuông
                for (int y = 30; y <= 38; y++)
                {
                    int hw = y < 32 ? 2 : Mathf.RoundToInt(2 + (y - 32) * 0.9f);
                    for (int i = -hw; i <= hw; i++)
                    {
                        Color32 col = i < -hw + 2 ? brassHi : i > hw - 2 ? brassSh : brass;
                        if (y == 38) col = brassSh;
                        c.Set(x + i, y, col);
                    }
                }
                c.Set(x - 1, 29, brass); c.Set(x + 1, 29, brass);
                for (int i = -3; i <= 3; i++) c.Set(x + i, 39, i == 0 ? C(255, 255, 230) : bulb);
                c.Rect(x - 2, 40, 5, 1, warm);
                // quầng sáng toả xuống
                for (int y = 39; y < 62; y++)
                    for (int i = -16; i <= 16; i++)
                    {
                        float t = (y - 39) / 23f;
                        float w = 4 + t * 14;
                        float a = (1f - Mathf.Abs(i) / w) * (1f - t);
                        if (a <= 0) continue;
                        if (a * 0.8f > Noise.Bayer(x + i, y)) c.Blend(x + i, y, C(255, 196, 120, 46));
                    }
                c.Set(x - 5, 38, C(255, 200, 110, 160)); c.Set(x + 5, 38, C(255, 200, 110, 160));
            }
        }

        static void TankLid(PixelCanvas c)
        {
            Color32[] wood = { C(36, 22, 24), C(52, 34, 30), C(70, 46, 38), C(96, 64, 48), C(128, 88, 60), C(168, 120, 78) };
            for (int y = 46; y <= 57; y++)
                for (int x = 8; x <= 171; x++)
                {
                    float lamp = LampLight(x, y);
                    float v = 0.3f + lamp * 0.55f;
                    if (y == 46) v += 0.25f;
                    if (y == 47) v += 0.12f;
                    if (y >= 55) v -= 0.12f;
                    if ((x - 8) % 41 == 0) v -= 0.2f;                       // ghép tấm
                    c.Set(x, y, Band(wood, v, x, y));
                }
            // đường viền đồng + đinh tán
            for (int x = 8; x <= 171; x++) { c.Set(x, 52, C(196, 150, 80)); c.Set(x, 53, C(120, 82, 44)); }
            for (int x = 14; x < 170; x += 16) { c.Set(x, 49, C(206, 166, 96)); c.Set(x, 50, C(110, 76, 44)); }
            for (int x = 8; x <= 171; x++) { c.Set(x, 45, C(20, 12, 18)); c.Set(x, 58, C(20, 12, 18)); }
            c.Rect(7, 46, 1, 12, C(20, 12, 18)); c.Rect(172, 46, 1, 12, C(20, 12, 18));
        }

        static void TankWater(PixelCanvas c)
        {
            for (int y = GY0; y <= GY1; y++)
                for (int x = GX0; x <= GX1; x++)
                {
                    int surf = Surface + Mathf.RoundToInt(Mathf.Sin(x * 0.28f) * 0.8f);
                    Color32 col;
                    if (y < surf)
                    {
                        // khoảng không trên mặt nước (đèn bể chiếu xuống)
                        float a = (y - GY0) / (float)(surf - GY0);
                        col = Band(new[] { C(36, 70, 84), C(50, 100, 112), C(70, 132, 140) }, 0.3f + a * 0.6f, x, y);
                    }
                    else if (y == surf) col = (x / 3) % 3 == 0 ? C(220, 255, 246) : C(170, 240, 232);
                    else if (y == surf + 1) col = Noise.Hash(x, 0, 82) > 0.5f ? C(130, 220, 218) : C(100, 200, 206);
                    else
                    {
                        float t = (y - surf) / (float)(GY1 - surf);
                        float v = 0.95f - t * 0.9f;
                        float cx = (x - 90) / 80f;
                        v -= cx * cx * 0.1f;
                        // tia sáng chéo từ trên xuống
                        float ray = 0;
                        for (int k = 0; k < 5; k++)
                        {
                            float x0 = 18 + k * 33 + (k % 2) * 6;
                            float center = x0 + (y - surf) * 0.3f;
                            float w = 5 + (k % 3) * 3;
                            ray = Mathf.Max(ray, (1f - Mathf.Abs(x - center) / w) * (0.6f + Noise.Value1(k * 3.3f + y / 40f, 83) * 0.4f));
                        }
                        v += Mathf.Max(0, ray) * 0.16f * (1f - t * 0.9f);
                        // gợn sáng (caustics) gần mặt nước
                        if (t < 0.25f)
                        {
                            float n = Noise.Value(x / 5f, y / 2.5f, 84) + Noise.Value(x / 3f, y / 4f, 85) * 0.5f;
                            if (n > 1.05f) v += 0.1f * (1f - t * 4f);
                        }
                        col = Band(Water, v, x, y);
                    }
                    c.Set(x, y, col);
                }
            // dãy đá xa mờ trong nền
            for (int x = GX0; x <= GX1; x++)
            {
                float far = 196 + Noise.Value1(x / 16f, 86) * 18 - Mathf.Max(0, 40 - Mathf.Abs(x - 90)) * 0.25f;
                for (int y = Mathf.RoundToInt(far); y <= GY1; y++)
                {
                    float v = 0.3f + (1 - (y - far) / 30f) * 0.25f;
                    var cur = c.Get(x, y);
                    c.Set(x, y, Lerp(cur, Band(new[] { C(10, 34, 56), C(14, 46, 70), C(22, 62, 86) }, v, x, y), 0.7f));
                }
            }
            // nền cát
            Color32[] sand = { C(56, 76, 84), C(80, 100, 102), C(110, 126, 118), C(142, 152, 130), C(170, 174, 142), C(196, 196, 160) };
            for (int x = GX0; x <= GX1; x++)
            {
                int top = SandTop(x);
                for (int y = top; y <= GY1; y++)
                {
                    float d = y - top;
                    float v = 0.82f - d / 16f * 0.5f + (Noise.Value(x / 6f, y / 3f, 87) - 0.5f) * 0.25f;
                    float rp = Mathf.Sin(x * 0.45f + y * 1.4f + Noise.Value(x / 10f, y / 5f, 88) * 4f);
                    if (rp > 0.85f && d > 1) v -= 0.18f;
                    if (d == 0) v += 0.12f;
                    Color32 col = Band(sand, v, x, y);
                    float h = Noise.Hash(x, y, 89);
                    if (h > 0.985f) col = C(220, 220, 196);
                    else if (h < 0.01f) col = C(60, 70, 80);
                    c.Set(x, y, col);
                }
            }
        }

        static int SandTop(int x)
        {
            float side = Mathf.Max(0, Mathf.Abs(x - 90) - 44) / 32f;
            return Mathf.RoundToInt(224 + Mathf.Sin(x * 0.06f + 1f) * 2.5f + Mathf.Sin(x * 0.17f) * 1f - side * 8f);
        }

        static void TankBackDecor(PixelCanvas c, PixelCanvas l)
        {
            // (rong phía sau: lớp KelpRear riêng – đung đưa)
            // đá lớn hai bên
            Rock(l, 30, 214, 18, 14, 63, false); Commit(c, l, DeepInk);
            Rock(l, 52, 222, 10, 7, 64, false); Commit(c, l, DeepInk);
            Rock(l, 150, 210, 16, 16, 65, false); Commit(c, l, DeepInk);
            Rock(l, 128, 222, 9, 6, 66, false); Commit(c, l, DeepInk);
            // san hô trên đá
            BranchCoral(l, 26, 202, 18, C(232, 96, 126), C(255, 160, 176), C(170, 56, 92), 3); Commit(c, l, DeepInk);
            FanCoral(l, 152, 198, 13, 13, C(150, 80, 196), C(206, 140, 236), C(104, 50, 150)); Commit(c, l, DeepInk);
            Tubes(l, 140, 210, C(240, 150, 70), C(255, 200, 120), C(170, 90, 40)); Commit(c, l, DeepInk);
            BrainCoral(l, 58, 218, 6, 4); Commit(c, l, DeepInk);
            BranchCoral(l, 120, 222, 12, C(250, 170, 80), C(255, 214, 140), C(190, 110, 44), 11); Commit(c, l, DeepInk);
            // rương báu + bình gốm + sao biển
            Chest(l, 98, 214); Commit(c, l, DeepInk);
            Amphora(l, 70, 222); Commit(c, l, DeepInk);
            Starfish(l, 86, 229); Commit(c, l, DeepInk);
            Shellet(l, 112, 230); Commit(c, l, DeepInk);
            // vùi chân rương trong cát
            for (int x = 96; x <= 117; x++)
                for (int y = 226; y <= 229; y++)
                {
                    float dx = (x - 106.5f) / 11.5f, dy = (y - 229f) / 3.2f;
                    if (dx * dx + dy * dy <= 1f) c.Set(x, y, y == 226 || dx * dx + dy * dy > 0.7f ? C(170, 174, 142) : C(142, 152, 130));
                }
            // máy sủi khí bên phải (bong bóng do code thả – AquariumRoom)
            c.Rect(156, 226, 4, 3, C(70, 80, 96)); c.Rect(156, 226, 4, 1, C(120, 132, 150));
        }

        static void Bubble(PixelCanvas c, int x, int y, int r)
        {
            Color32 ring = C(170, 236, 240, 200), hi = C(240, 255, 255);
            if (r <= 1)
            {
                c.Blend(x, y - 1, ring); c.Blend(x - 1, y, ring); c.Blend(x + 1, y, ring); c.Blend(x, y + 1, ring);
                c.Set(x - 1, y - 1, hi);
            }
            else
            {
                for (int i = -1; i <= 1; i++) { c.Blend(x + i, y - 2, ring); c.Blend(x + i, y + 2, ring); c.Blend(x - 2, y + i, ring); c.Blend(x + 2, y + i, ring); }
                c.Set(x - 1, y - 1, hi);
                c.Blend(x, y, C(170, 236, 240, 60));
            }
        }

        /// Rong biển uốn lượn từ gốc (x, baseY) cao h, có lá so le.
        /// anim: pha đung đưa (khung hoạt ảnh) – sóng chạy dọc thân, gốc đứng yên, ngọn lắc nhiều nhất.
        static void Kelp(PixelCanvas l, int x, int baseY, int h, float phase, Color32[] ramp, int thick, float anim = 0f)
        {
            for (int s = 0; s < h; s++)
            {
                float t = s / (float)h;
                float sway = Mathf.Sin(s / 11f + phase - anim) * 3f * t + Mathf.Sin(s / 4.5f + phase * 2f - anim * 2f) * 0.6f * t
                             + Mathf.Sin(anim + phase) * 1.6f * t * t;
                int px = Mathf.RoundToInt(x + sway), py = baseY - s;
                int w = t > 0.9f ? 1 : thick;
                for (int i = 0; i < w; i++) l.Set(px + i, py, i == 0 ? ramp[2] : ramp[1]);
                if (w == 1 && thick > 1 && s % 2 == 0) l.Set(px, py, ramp[1]);
                // lá
                if (s > 6 && s % 8 == (int)(phase * 3) % 8 && t < 0.92f)
                {
                    bool right = (s / 8) % 2 == 0;
                    int dir = right ? 1 : -1;
                    int len = 3 + (int)(Noise.Hash(x, s, 91) * 3);
                    for (int k = 1; k <= len; k++)
                    {
                        int lx = px + (right ? w - 1 : 0) + dir * k, ly = py - k / 2;
                        l.Set(lx, ly, k == len ? ramp[1] : ramp[2]);
                        l.Set(lx, ly + 1, ramp[0]);
                    }
                }
            }
        }

        static void Rock(PixelCanvas l, int cx, int cy, int rx, int ry, int seed, bool front)
        {
            Color32[] ramp = front
                ? new[] { C(30, 42, 60), C(48, 64, 84), C(72, 90, 108), C(104, 122, 136), C(140, 156, 164) }
                : new[] { C(22, 36, 54), C(36, 54, 74), C(56, 76, 96), C(82, 102, 120), C(112, 132, 146) };
            for (int y = cy - ry - 2; y <= cy + ry; y++)
                for (int x = cx - rx - 2; x <= cx + rx + 2; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    float n = Noise.Value(x / 4f, y / 4f, seed) * 0.35f;
                    float r = dx * dx + dy * dy;
                    if (r > 1f - n + 0.15f || y > cy + ry * 0.55f + 2 && !front) continue;
                    if (front && y > GY1) continue;
                    float v = 0.5f - dx * 0.25f - dy * 0.35f + (Noise.Value(x / 2.5f, y / 2.5f, seed + 1) - 0.5f) * 0.35f;
                    Color32 col = Band(ramp, v, x, y);
                    if (Noise.Value(x / 3f, y / 3f, seed + 2) > 0.72f && dy < 0) col = Lerp(col, C(60, 120, 90), 0.5f);   // rêu
                    l.Set(x, y, col);
                }
        }

        static void BranchCoral(PixelCanvas l, int x, int y, int h, Color32 col, Color32 hi, Color32 sh, int seed)
        {
            Branch(l, x, y, -Mathf.PI / 2, h, 2, col, hi, sh, seed, 0);
            Branch(l, x - 1, y, -Mathf.PI / 2 - 0.7f, h * 0.6f, 1, col, hi, sh, seed + 5, 0);
            Branch(l, x + 1, y, -Mathf.PI / 2 + 0.7f, h * 0.65f, 1, col, hi, sh, seed + 9, 0);
        }

        static void Branch(PixelCanvas l, float x, float y, float a, float len, int w, Color32 col, Color32 hi, Color32 sh, int seed, int depth)
        {
            int n = Mathf.RoundToInt(len);
            for (int s = 0; s < n; s++)
            {
                x += Mathf.Cos(a); y += Mathf.Sin(a);
                a += (Noise.Hash(seed, s, 92) - 0.5f) * 0.3f;
                int px = Mathf.RoundToInt(x), py = Mathf.RoundToInt(y);
                l.Set(px, py, s >= n - 1 ? hi : col);
                if (w > 1) l.Set(px + 1, py, sh);
                if (depth < 2 && s == n / 2)
                {
                    Branch(l, x, y, a - 0.8f, len * 0.5f, 1, col, hi, sh, seed * 3 + 1, depth + 1);
                    Branch(l, x, y, a + 0.75f, len * 0.45f, 1, col, hi, sh, seed * 3 + 2, depth + 1);
                }
            }
        }

        static void FanCoral(PixelCanvas l, int x, int y, int rx, int ry, Color32 col, Color32 hi, Color32 sh)
        {
            for (int j = -ry; j <= 0; j++)
                for (int i = -rx; i <= rx; i++)
                {
                    float dx = i / (float)rx, dy = j / (float)ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    float ang = Mathf.Atan2(i, -j);
                    bool rib = Mathf.Abs(Mathf.Sin(ang * 6f)) < 0.22f;
                    bool lattice = (i + j) % 3 == 0 || (i - j) % 3 == 0;
                    if (!rib && !lattice) continue;
                    l.Set(x + i, y + j, rib ? (i < 0 ? hi : col) : (i > 2 ? sh : col));
                }
            l.Rect(x, y, 1, 3, sh);
        }

        static void Tubes(PixelCanvas l, int x, int y, Color32 col, Color32 hi, Color32 sh)
        {
            int[] hs = { 7, 11, 5, 9 };
            for (int k = 0; k < hs.Length; k++)
            {
                int tx = x + k * 3;
                l.Rect(tx, y - hs[k], 2, hs[k], col);
                l.Rect(tx + 1, y - hs[k], 1, hs[k], sh);
                l.Set(tx, y - hs[k], hi); l.Set(tx + 1, y - hs[k], C(60, 30, 30));
            }
        }

        static void BrainCoral(PixelCanvas l, int x, int y, float rx, float ry)
        {
            Color32 b = C(196, 196, 96), hi = C(232, 230, 140), sh = C(140, 140, 64);
            for (int j = -(int)ry - 1; j <= 1; j++)
                for (int i = -(int)rx - 1; i <= (int)rx + 1; i++)
                {
                    float dx = i / rx, dy = j / ry;
                    if (dx * dx + dy * dy > 1f) continue;
                    float groove = Mathf.Sin(i * 1.4f + Mathf.Sin(j * 1.9f) * 1.6f);
                    Color32 col = groove > 0.55f ? sh : (dx + dy < -0.6f ? hi : b);
                    l.Set(x + i, y + j, col);
                }
        }

        static void Anemone(PixelCanvas l, int x, int y)
        {
            Color32 a = C(255, 132, 160), hi = C(255, 196, 210), stem = C(200, 80, 110);
            l.Rect(x - 2, y - 2, 5, 3, stem);
            for (int k = -3; k <= 3; k++)
                for (int s = 0; s < 5; s++)
                {
                    int px = x + k + Mathf.RoundToInt(Mathf.Sin(s * 0.9f + k) * 0.8f);
                    l.Set(px, y - 3 - s + Mathf.Abs(k) / 2, s == 4 ? hi : a);
                }
        }

        static void Chest(PixelCanvas l, int x, int y)
        {
            Color32 w = C(120, 76, 48), wHi = C(152, 100, 62), wSh = C(84, 52, 36), band = C(150, 140, 110), bandSh = C(104, 96, 80);
            Color32 gold = C(255, 214, 80), goldHi = C(255, 246, 190), goldSh = C(200, 150, 40), inside = C(40, 24, 22);
            // nắp mở nghiêng ra sau
            l.Rect(x + 2, y - 5, 15, 4, wSh);
            l.Rect(x + 2, y - 5, 15, 1, w);
            l.Rect(x + 4, y - 5, 2, 4, bandSh); l.Rect(x + 13, y - 5, 2, 4, bandSh);
            // lòng rương + vàng
            l.Rect(x + 1, y - 1, 17, 2, inside);
            l.Rect(x + 2, y - 2, 15, 2, gold);
            l.Rect(x + 4, y - 3, 6, 1, gold); l.Rect(x + 11, y - 3, 3, 1, goldSh);
            l.Set(x + 5, y - 3, goldHi); l.Set(x + 12, y - 2, goldHi); l.Set(x + 8, y - 2, goldSh);
            // thân
            l.Rect(x, y, 19, 10, w);
            l.Rect(x, y, 19, 1, wHi);
            l.Rect(x, y + 4, 19, 1, wSh);
            l.Rect(x + 15, y + 1, 4, 9, wSh);
            l.Rect(x + 3, y, 2, 10, band); l.Rect(x + 14, y, 2, 10, band);
            l.Rect(x + 8, y + 2, 3, 3, gold); l.Set(x + 9, y + 4, inside);     // ổ khoá
            l.Set(x + 8, y + 2, goldHi);
        }

        static void Amphora(PixelCanvas l, int x, int y)
        {
            Color32 t = C(178, 98, 70), hi = C(214, 136, 96), sh = C(128, 64, 50), dark = C(50, 26, 24);
            // nằm nghiêng: miệng bên trái
            l.Ellipse(x + 8, y + 3, 6, 3.5f, t);
            for (int i = 2; i <= 12; i++) l.Set(x + i, y + 1, hi);
            for (int i = 3; i <= 13; i++) l.Set(x + i, y + 5, sh);
            l.Rect(x - 1, y + 2, 3, 3, t); l.Rect(x - 2, y + 1, 2, 5, hi); l.Set(x - 2, y + 3, dark); l.Set(x - 2, y + 2, dark);
            l.Set(x + 3, y - 1, sh); l.Set(x + 4, y - 1, sh); l.Set(x + 5, y, sh);        // quai
            l.Rect(x + 14, y + 2, 2, 2, sh);
        }

        static void Starfish(PixelCanvas l, int x, int y)
        {
            Color32 o = C(246, 140, 70), hi = C(255, 196, 120);
            l.Set(x, y - 2, o); l.Set(x, y - 1, hi); l.Rect(x - 2, y, 5, 1, o); l.Set(x, y, hi);
            l.Set(x - 1, y + 1, o); l.Set(x + 1, y + 1, o); l.Set(x - 2, y + 2, o); l.Set(x + 2, y + 2, o);
        }

        static void Shellet(PixelCanvas l, int x, int y)
        {
            l.Rect(x, y, 4, 2, C(236, 210, 190)); l.Set(x + 1, y - 1, C(250, 236, 220)); l.Set(x + 2, y - 1, C(236, 210, 190));
            l.Set(x + 1, y + 1, C(190, 150, 140)); l.Set(x + 3, y + 1, C(190, 150, 140));
        }

        static void TankFrame(PixelCanvas c)
        {
            Color32[] wood = { C(28, 18, 20), C(42, 28, 26), C(60, 40, 34), C(82, 56, 44), C(110, 76, 54) };
            Color32 brass = C(206, 160, 84), brassSh = C(140, 98, 50), brassHi = C(246, 210, 136), ink = C(14, 8, 14);
            void Bar(int x0, int y0, int x1, int y1, bool vertical)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float lamp = LampLight(x, y);
                        float t = vertical ? (x - x0) / (float)Mathf.Max(1, x1 - x0) : (y - y0) / (float)Mathf.Max(1, y1 - y0);
                        float v = 0.35f + lamp * 0.3f + (0.5f - t) * 0.35f;
                        c.Set(x, y, Band(wood, v, x, y));
                    }
            }
            Bar(9, 59, 13, 239, true);
            Bar(166, 59, 170, 239, true);
            Bar(9, 59, 170, 61, false);
            Bar(9, 234, 170, 239, false);
            // viền đồng sát kính
            for (int y = GY0; y <= GY1 + 1; y++) { c.Set(GX0 - 1, y, brass); c.Set(GX1 + 1, y, brassSh); }
            for (int x = GX0 - 1; x <= GX1 + 1; x++) { c.Set(x, GY0 - 1, brassHi); c.Set(x, GY1 + 1, brassSh); }
            // ke góc đồng + đinh tán
            foreach (var p in new[] { new Vector2Int(10, 60), new Vector2Int(167, 60), new Vector2Int(10, 236), new Vector2Int(167, 236) })
            {
                c.Rect(p.x, p.y, 3, 3, brass); c.Set(p.x, p.y, brassHi); c.Set(p.x + 2, p.y + 2, brassSh);
            }
            for (int y = 80; y < 230; y += 30) { c.Set(11, y, brassHi); c.Set(11, y + 1, brassSh); c.Set(168, y, brass); c.Set(168, y + 1, brassSh); }
            for (int x = 30; x < 160; x += 30) { c.Set(x, 237, brassHi); c.Set(x + 1, 237, brassSh); }
            // gờ đỡ dưới bể (nhô ra)
            for (int x = 6; x <= 173; x++)
            {
                float lamp = LampLight(x, 240);
                c.Set(x, 240, Band(wood, 0.75f + lamp * 0.2f, x, 240));
                c.Set(x, 241, Band(wood, 0.55f, x, 241));
                c.Set(x, 242, wood[1]);
                c.Set(x, 243, ink);
            }
            for (int y = 58; y <= 243; y++) { c.Set(8, y, ink); c.Set(171, y, ink); }
            c.Rect(5, 240, 1, 4, ink); c.Rect(174, 240, 1, 4, ink);
        }

        static void Cabinet(PixelCanvas c)
        {
            Color32[] wood = { C(26, 16, 18), C(38, 24, 24), C(54, 34, 30), C(72, 48, 38), C(96, 64, 48), C(124, 86, 60) };
            Color32 ink = C(14, 8, 14);
            int x0 = 30, x1 = 149, y0 = 244, y1 = 291;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float v = 0.5f - (y - y0) / 48f * 0.2f + (Noise.Hash(x / 6, y / 24, 93) - 0.5f) * 0.06f;
                    if (y == y0) v = 0.2f;                                // bóng dưới gờ
                    if (x == x0 || x == x1) v = 0.15f;
                    if (x == x0 + 1) v += 0.2f;
                    if (y >= 285) v = y == 285 ? 0.66f : 0.28f;          // chân đế
                    // tấm cửa trái / phải (lõm vào)
                    bool panel = (x >= 36 && x <= 56 || x >= 123 && x <= 143) && y >= 250 && y <= 280;
                    if (panel)
                    {
                        bool top = y == 250 || x == 36 || x == 123;
                        bool bot = y == 280 || x == 56 || x == 143;
                        v = top ? 0.18f : bot ? 0.66f : 0.42f;
                        if (!top && !bot && (x == 38 || x == 125 || y == 252)) v = 0.55f;
                        if (!top && !bot && x > 38 && x < 55 && x < 142 && y > 252 && y < 279 && (x + y) % 9 == 0) v = 0.46f;
                    }
                    // khung trang trí quanh biển tên
                    var p = PlaqueRect;
                    if (x >= p.x - 3 && x < p.xMax + 3 && y >= p.y - 3 && y < p.yMax + 3)
                    {
                        bool e = x == p.x - 3 || y == p.y - 3; bool e2 = x == p.xMax + 2 || y == p.yMax + 2;
                        v = e ? 0.68f : e2 ? 0.15f : 0.32f;
                    }
                    float spill = Mathf.Clamp01(1f - (y - y0) / 14f);
                    Color32 col = Band(wood, v, x, y);
                    if (spill * 0.5f > Noise.Bayer(x, y)) col = Lerp(col, C(50, 130, 140), 0.25f);
                    c.Set(x, y, col);
                }
            // núm tủ đồng
            foreach (int kx in new[] { 53, 126 }) { c.Set(kx, 264, C(236, 196, 110)); c.Set(kx, 265, C(150, 104, 50)); c.Set(kx + 1, 265, C(110, 74, 40)); }
            // biển tên đồng (để trống cho code viết chữ)
            var r = PlaqueRect;
            Color32 brass = C(204, 160, 78), hi = C(244, 206, 128), sh = C(146, 104, 48), dk = C(96, 64, 30);
            for (int y = r.y; y < r.yMax; y++)
                for (int x = r.x; x < r.xMax; x++)
                {
                    Color32 col = brass;
                    if (y == r.y || x == r.x) col = hi;
                    else if (y == r.yMax - 1 || x == r.xMax - 1) col = dk;
                    else if (y == r.y + 1 || x == r.x + 1) col = Lerp(brass, hi, 0.5f);
                    else if (y == r.yMax - 2 || x == r.xMax - 2) col = sh;
                    c.Set(x, y, col);
                }
            foreach (var p in new[] { new Vector2Int(r.x + 2, r.y + 2), new Vector2Int(r.xMax - 3, r.y + 2), new Vector2Int(r.x + 2, r.yMax - 3), new Vector2Int(r.xMax - 3, r.yMax - 3) })
                c.Set(p.x, p.y, dk);
            for (int y = y0; y <= y1 + 1; y++) { c.Set(x0 - 1, y, ink); c.Set(x1 + 1, y, ink); }
        }

        static void Floor(PixelCanvas c)
        {
            Color32[] ramp = { C(30, 20, 22), C(46, 30, 28), C(64, 42, 34), C(86, 58, 42), C(110, 76, 52), C(138, 98, 64), C(170, 124, 80), C(206, 156, 100) };
            const float a = 1.27f, K = 7.3f;
            const int boards = 16;
            for (int y = FloorTopY; y < InH; y++)
                for (int x = 0; x < InW; x++)
                {
                    if (y >= FloorBottomY)
                    {
                        // mép sàn phía trước
                        float fv = y == FloorBottomY ? 0.55f : 0.12f - (y - FloorBottomY) * 0.01f;
                        c.Set(x, y, Band(ramp, fv, x, y));
                        continue;
                    }
                    float t = (y - FloorTopY) / (float)(FloorBottomY - FloorTopY);
                    float xl = Mathf.Lerp(FloorTopInset, FloorBottomInset, t), xr = InW - xl;
                    float u = (x + 0.5f - xl) / (xr - xl);
                    float bu = u * boards;
                    int board = Mathf.FloorToInt(bu);
                    float bpx = (xr - xl) / boards;
                    float frac = (bu - board) * bpx;
                    float d = K / (t + a) + Noise.Hash(board, 7, 94) * 3f;
                    float dd = K / ((t + a) * (t + a) * (FloorBottomY - FloorTopY));
                    int plank = Mathf.FloorToInt(d);
                    float df = d - plank;
                    float v = 0.5f + (Noise.Hash(board, plank, 95) - 0.5f) * 0.08f + (Noise.Value(x / 7f, y / 3f, 98) - 0.5f) * 0.06f;
                    // ánh đèn phản chiếu + ánh xanh từ bể
                    foreach (float lx in LampX)
                    {
                        float rxp = 90 + (lx - 90) * (1 + t * 0.15f);
                        float ex = (x - rxp) / (10f + t * 6f), ey = (y - 318f) / 26f;
                        v += Mathf.Exp(-(ex * ex + ey * ey)) * 0.28f;
                    }
                    float tealGlow = Mathf.Clamp01(1f - (y - FloorTopY) / 22f) * Mathf.Clamp01(1f - Mathf.Abs(x - 90) / 80f);
                    v -= t * 0.16f;
                    float side = u < 0 ? -u : u > 1 ? u - 1 : 0;
                    if (side > 0) v -= 0.22f + side * 2f;             // ngoài vùng đi: tối dần
                    if (frac < 1f) v -= 0.25f;                         // khe ván dọc
                    else if (frac < 2f) v += 0.05f;
                    if (df < dd) v -= 0.22f;                          // mối nối đầu ván
                    if (Noise.Hash(x, y, 96) > 0.992f) v -= 0.12f;
                    if (y == FloorTopY) v = 0.15f;
                    Color32 col = Band(ramp, v, x, y);
                    if (tealGlow * 0.7f > Noise.Bayer(x, y)) col = Lerp(col, C(60, 150, 160), 0.3f);
                    c.Set(x, y, col);
                }
            // thảm bầu dục giữa phòng
            float rcx = 90, rcy = 350, rrx = 50, rry = 22;
            Color32[] rug = { C(20, 40, 70), C(28, 56, 92), C(36, 74, 116) };
            for (int y = 326; y <= 374; y++)
                for (int x = 36; x <= 144; x++)
                {
                    float dx = (x + 0.5f - rcx) / rrx, dy = (y + 0.5f - rcy) / rry;
                    float r = dx * dx + dy * dy;
                    if (r > 1f) continue;
                    Color32 col;
                    if (r > 0.86f) col = r > 0.95f ? C(150, 104, 44) : C(220, 176, 84);
                    else if (r > 0.74f && r < 0.79f) col = C(196, 150, 70);
                    else
                    {
                        float v = 0.6f - dy * 0.3f + Mathf.Exp(-((x - 90f) * (x - 90f) / 400f + (y - 340f) * (y - 340f) / 200f)) * 0.3f;
                        col = Band(rug, v, x, y);
                        // hoạ tiết sóng
                        float wv = Mathf.Sin(x * 0.35f + Mathf.Sin(y * 0.6f) * 1.2f);
                        if (Mathf.Abs(y - rcy) < 6 && Mathf.Abs(wv) < 0.18f && r < 0.6f) col = C(70, 140, 160);
                    }
                    c.Set(x, y, col);
                }
            // con cá vàng giữa thảm
            FishSil(c, 90, 350, 14, C(220, 176, 84), true);
            c.Set(86, 349, C(28, 56, 92));
        }

        static void Door(PixelCanvas c, PixelCanvas l)
        {
            Color32 ink = C(14, 8, 14);
            Color32[] wood = { C(30, 20, 20), C(48, 32, 28), C(70, 46, 36), C(96, 64, 46), C(124, 86, 58), C(156, 112, 74) };
            // khung cửa
            for (int y = 244; y <= 292; y++)
                for (int x = 3; x <= 27; x++)
                {
                    bool leaf = x >= 6 && x <= 24 && y >= 247;
                    float v;
                    if (!leaf) v = (x <= 4 || y <= 245) ? 0.72f : x >= 25 ? 0.3f : 0.5f;
                    else
                    {
                        int bx = (x - 6) % 5;
                        v = 0.5f + (bx == 0 ? -0.2f : bx == 1 ? 0.1f : 0) + (Noise.Hash((x - 6) / 5, y / 9, 97) - 0.5f) * 0.08f;
                        if (y == 247) v = 0.18f;
                        if (y == 268 || y == 269) v = y == 268 ? 0.25f : 0.62f;     // thanh ngang
                    }
                    l.Set(x, y, Band(wood, v, x, y));
                }
            // ô cửa tròn: trời đêm bên ngoài
            int pcx = 15, pcy = 277;
            for (int j = -4; j <= 4; j++)
                for (int i = -4; i <= 4; i++)
                {
                    float d = Mathf.Sqrt(i * i + j * j);
                    if (d > 4.3f) continue;
                    if (d > 3f) l.Set(pcx + i, pcy + j, i + j < 0 ? C(236, 196, 110) : C(150, 104, 50));
                    else l.Set(pcx + i, pcy + j, Band(new[] { C(14, 22, 50), C(24, 38, 80), C(40, 60, 110) }, 0.7f - (j + 3) / 7f, pcx + i, pcy + j));
                }
            l.Set(pcx + 1, pcy - 1, C(255, 250, 220)); l.Set(pcx - 1, pcy + 1, C(180, 200, 240));
            // tay nắm + tấm đá chân cửa
            l.Rect(21, 279, 2, 3, C(226, 184, 96)); l.Set(22, 281, C(130, 90, 44));
            l.Rect(6, 289, 19, 3, C(160, 118, 60)); l.Rect(6, 289, 19, 1, C(214, 170, 96));
            // biển "RA" xanh lá có mũi tên
            const string ra = "RA";
            int tw = PixelFont.Measure(ra);
            int sw = tw + 10, sx = 15 - sw / 2, sy = 250;
            l.Rect(sx, sy, sw, 11, C(26, 120, 70));
            l.Rect(sx, sy, sw, 1, C(80, 190, 120));
            l.Rect(sx, sy + 10, sw, 1, C(14, 70, 44));
            Commit(c, l, ink);
            Color32 txt = C(220, 255, 226);
            PixelFont.Draw(c, ra, sx + 7, sy + 2 - PixelFont.Above + 1, txt);
            int ay = sy + 5;
            c.Rect(sx + 2, ay, 4, 1, txt); c.Set(sx + 3, ay - 1, txt); c.Set(sx + 3, ay + 1, txt); c.Set(sx + 4, ay - 2, txt); c.Set(sx + 4, ay + 2, txt);
            // quầng sáng xanh quanh biển
            for (int y = sy - 3; y <= sy + 13; y++)
                for (int x = sx - 3; x < sx + sw + 3; x++)
                {
                    if (x >= sx - 1 && x <= sx + sw && y >= sy - 1 && y <= sy + 11) continue;
                    float dx = Mathf.Max(0, Mathf.Max(sx - x, x - (sx + sw - 1))), dy = Mathf.Max(0, Mathf.Max(sy - y, y - (sy + 10)));
                    float a = 1f - Mathf.Sqrt(dx * dx + dy * dy) / 4f;
                    if (a > Noise.Bayer(x, y)) c.Blend(x, y, C(80, 255, 150, 50));
                }
            // thảm chùi chân trước cửa
            for (int y = 294; y <= 300; y++)
                for (int x = 2; x <= 30; x++)
                {
                    float t = (y - 294) / 6f;
                    int xa = Mathf.RoundToInt(Mathf.Lerp(6, 2, t)), xb = Mathf.RoundToInt(Mathf.Lerp(26, 30, t));
                    if (x < xa || x > xb) continue;
                    Color32 col = (x == xa || x == xb || y == 294 || y == 300) ? C(120, 40, 36) : ((x + y) % 4 < 2 ? C(170, 64, 50) : C(150, 54, 44));
                    c.Set(x, y, col);
                }
        }

        // ---------------- từng món đồ trong phòng (vẽ ở toạ độ phòng; Prop() cắt ra) ----------------
        static readonly Color32[] PropWood = { C(40, 26, 24), C(62, 40, 32), C(90, 60, 44), C(124, 84, 56), C(164, 116, 74), C(200, 150, 96) };
        static readonly Color32[] Leaf = { C(18, 44, 34), C(28, 66, 44), C(44, 92, 56), C(70, 124, 70), C(104, 156, 86) };
        static readonly Color32 PropInk = C(14, 8, 14);

        /// Viền xanh ngọc mờ ở mặt hướng về bể (ánh bể hắt lên đồ vật).
        static void TealRim(PixelCanvas c, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                {
                    var p = c.Get(x, y);
                    if (p.a == 0) continue;
                    if (y == 0 || c.Get(x, y - 1).a == 0 || c.Get(x, y - 1).Equals(PropInk))
                        if (Noise.Bayer(x, y) < 0.7f) c.Set(x, y, Lerp(p, C(110, 220, 220), 0.35f));
                }
        }

        static void Bench(PixelCanvas c, PixelCanvas l)
        {
            var wood = PropWood;
            int bx0 = 34, bx1 = 62;
            for (int x = bx0; x <= bx1; x++)
            {
                for (int y = 284; y <= 287; y++) l.Set(x, y, Band(wood, y == 284 ? 0.95f : 0.78f - (y - 284) * 0.06f, x, y));
                l.Set(x, 288, Band(wood, 0.45f, x, 288)); l.Set(x, 289, Band(wood, 0.3f, x, 289));
            }
            foreach (int lx in new[] { bx0 + 2, bx1 - 3 })
            { l.Rect(lx, 290, 2, 9, wood[2]); l.Rect(lx + 1, 290, 1, 9, wood[1]); }
            l.Rect(bx0 + 4, 295, bx1 - bx0 - 7, 1, wood[1]);
            Commit(c, l, PropInk);
            TealRim(c, bx0, 283, bx1, 286);
            for (int x = bx0; x <= bx1 + 2; x++) for (int y = 299; y <= 300; y++) if (Noise.Bayer(x, y) < 0.6f) c.Set(x, y, C(0, 0, 0, 90));
        }

        static void InfoStand(PixelCanvas c, PixelCanvas l)
        {
            var wood = PropWood;
            int sx = 132;
            l.Rect(sx - 1, 282, 3, 17, wood[2]); l.Rect(sx + 1, 282, 1, 17, wood[1]);
            l.Rect(sx - 5, 298, 11, 2, wood[2]); l.Rect(sx - 5, 298, 11, 1, wood[3]);
            for (int y = 268; y <= 282; y++)
            {
                int inset = (282 - y) / 5;
                for (int x = sx - 10 + inset; x <= sx + 10 - inset; x++)
                {
                    bool edge = y == 268 || y == 282 || x == sx - 10 + inset || x == sx + 10 - inset;
                    l.Set(x, y, edge ? wood[3] : C(214, 200, 164));
                }
            }
            Commit(c, l, PropInk);
            FishSil(c, sx - 1, 273, 9, C(70, 110, 150), true);
            c.Rect(sx - 6, 278, 12, 1, C(150, 136, 110)); c.Rect(sx - 5, 280, 8, 1, C(150, 136, 110));
            c.Set(sx - 4, 272, C(30, 40, 60));
            TealRim(c, sx - 10, 267, sx + 10, 270);
            for (int x = sx - 6; x <= sx + 7; x++) if (Noise.Bayer(x, 300) < 0.6f) c.Set(x, 300, C(0, 0, 0, 90));
        }

        /// Chậu cây lá lớn góc phải. lean: -1 ngả trái · 0 · +1 ngả phải (lá rung).
        static void BigPlant(PixelCanvas c, PixelCanvas l, float lean)
        {
            int px = 163, py = 296;
            float[] angs = { -2.7f, -2.3f, -1.95f, -1.6f, -1.25f, -0.9f, -0.55f };
            for (int k = 0; k < angs.Length; k++)
            {
                float a = angs[k] + lean * 0.09f * (1 + k % 2), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                int len = 26 + (k % 3) * 6;
                for (int s = 0; s < len; s++)
                {
                    float bend = lean * s * s * 0.004f;
                    float fx = px + ca * s + bend, fy = py - 18 + sa * s + s * s * 0.012f * (1 + Mathf.Abs(ca) * 2f);
                    int ix = Mathf.RoundToInt(fx), iy = Mathf.RoundToInt(fy);
                    float lamp = LampLight(ix, iy) * 0.3f;
                    l.Set(ix, iy, Band(Leaf, 0.5f + lamp, ix, iy));
                    if (s > 3 && s % 2 == 0)
                    {
                        int ll = Mathf.Min(5, 1 + (len - s) / 4 + s / 8);
                        for (int q = 1; q <= ll; q++)
                        {
                            l.Set(ix - Mathf.RoundToInt(sa * q * 0.8f) - 1, iy + Mathf.RoundToInt(ca * q * 0.5f) + q / 2, Band(Leaf, 0.62f + lamp - q * 0.05f, ix, iy + q));
                            l.Set(ix + Mathf.RoundToInt(sa * q * 0.8f) + 1, iy - Mathf.RoundToInt(ca * q * 0.5f) + q / 2, Band(Leaf, 0.35f + lamp - q * 0.04f, ix, iy + q));
                        }
                    }
                }
            }
            Commit(c, l, PropInk);
            TealRim(c, 120, 250, 180, 290);
            Color32[] pot = { C(70, 34, 28), C(100, 52, 38), C(136, 74, 52), C(172, 104, 72) };
            for (int y = py - 18; y <= py; y++)
            {
                int hw = y < py - 15 ? 10 : 9 - (y - (py - 15)) / 4;
                for (int x = px - hw; x <= px + hw; x++)
                {
                    float v = y < py - 15 ? (y == py - 18 ? 0.95f : 0.7f) : 0.62f - (x - px) / (float)hw * 0.35f;
                    l.Set(x, y, Band(pot, v, x, y));
                }
            }
            Commit(c, l, PropInk);
            for (int x = px - 10; x <= px + 10; x++) for (int y = py + 1; y <= py + 2; y++) if (Noise.Bayer(x, y) < 0.6f) c.Set(x, y, C(0, 0, 0, 90));
        }

        /// Dương xỉ nhỏ trong chậu đá (cạnh ghế). lean: lá rung.
        static void Fern(PixelCanvas c, PixelCanvas l, float lean)
        {
            int fx0 = 76, fy0 = 303;
            float[] fa = { -2.6f, -2.1f, -1.57f, -1.05f, -0.55f };
            foreach (float a0 in fa)
            {
                float a = a0 + lean * 0.14f, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                for (int s = 0; s < 12; s++)
                {
                    int ix = Mathf.RoundToInt(fx0 + ca * s + lean * s * s * 0.012f), iy = Mathf.RoundToInt(fy0 - 8 + sa * s * 0.8f + s * s * 0.05f);
                    l.Set(ix, iy, Band(Leaf, 0.6f, ix, iy));
                    if (s % 2 == 1 && s < 10) { l.Set(ix, iy - 1, Leaf[4]); l.Set(ix + (ca > 0 ? -1 : 1), iy + 1, Leaf[2]); }
                }
            }
            Commit(c, l, PropInk);
            TealRim(c, 60, 280, 92, 300);
            for (int y = fy0 - 7; y <= fy0; y++)
            {
                int hw = y == fy0 - 7 ? 6 : 5 - (y - (fy0 - 6)) / 3;
                for (int x = fx0 - hw; x <= fx0 + hw; x++) l.Set(x, y, Band(new[] { C(120, 116, 110), C(168, 164, 154), C(206, 202, 190) }, y == fy0 - 7 ? 0.9f : 0.6f - (x - fx0) / 6f * 0.4f, x, y));
            }
            Commit(c, l, PropInk);
        }

        /// Đèn đứng góc trái phía trước: đế đồng, cột mảnh, chao vải ấm, quầng sáng toả xuống.
        static void FloorLamp(PixelCanvas c, PixelCanvas l)
        {
            int x = 15, by = 350, top = by - 46;          // chao: top..top+12 · cột: top+13..by-3
            Color32 brass = C(176, 124, 60), brassHi = C(226, 180, 100), brassSh = C(118, 78, 40);
            // đế
            for (int i = -5; i <= 5; i++) { l.Set(x + i, by, brassSh); l.Set(x + i, by - 1, Mathf.Abs(i) < 4 ? brass : brassSh); }
            for (int i = -3; i <= 3; i++) l.Set(x + i, by - 2, i < 0 ? brassHi : brass);
            // cột
            for (int y = top + 13; y < by - 2; y++) { l.Set(x, y, brassHi); l.Set(x + 1, y, brassSh); }
            // chao đèn (vải kem, hình thang)
            Color32[] shade = { C(150, 110, 70), C(200, 156, 96), C(236, 200, 136), C(255, 232, 180) };
            for (int y = top; y <= top + 12; y++)
            {
                int hw = 4 + (y - top) / 3;
                for (int i = -hw; i <= hw; i++)
                {
                    float v = 0.75f - (i + hw) / (float)(hw * 2) * 0.5f + (y == top + 12 ? -0.2f : 0f);
                    l.Set(x + i, y, Band(shade, v, x + i, y));
                }
            }
            Commit(c, l, PropInk);
            // bóng đèn + quầng sáng ấm toả xuống (bán trong suốt)
            c.Rect(x - 2, top + 13, 5, 1, C(255, 240, 190));
            for (int y = top + 14; y < by - 4; y++)
                for (int i = -14; i <= 14; i++)
                {
                    float t = (y - top - 14) / (float)(by - top - 18);
                    float w = 4 + t * 10;
                    float a = (1f - Mathf.Abs(i) / w) * (1f - t);
                    if (a <= 0f || c.Get(x + i, y).a > 0) continue;
                    if (a * 0.8f > Noise.Bayer(x + i, y)) c.Set(x + i, y, C(255, 200, 120, 40));
                }
            for (int i = -6; i <= 6; i++) if (Noise.Bayer(x + i, by + 1) < 0.6f) c.Set(x + i, by + 1, C(0, 0, 0, 90));
        }

        /// Bể cá nhỏ trên kệ gỗ góc phải phía trước: nước xanh, cát, rong, một con cá cam, ánh sáng nhẹ.
        static void MiniTank(PixelCanvas c, PixelCanvas l)
        {
            var wood = PropWood;
            int cx = 159, by = 348;
            // kệ: mặt kệ + 2 chân + thanh giằng
            for (int x = cx - 11; x <= cx + 11; x++) { l.Set(x, by - 15, Band(wood, 0.95f, x, by - 15)); l.Set(x, by - 14, Band(wood, 0.7f, x, by - 14)); l.Set(x, by - 13, wood[1]); }
            foreach (int lx in new[] { cx - 9, cx + 8 }) { l.Rect(lx, by - 12, 2, 13, wood[2]); l.Rect(lx + 1, by - 12, 1, 13, wood[1]); }
            l.Rect(cx - 7, by - 5, 15, 1, wood[1]);
            Commit(c, l, PropInk);
            // bể kính nhỏ
            int x0 = cx - 9, x1 = cx + 9, y0 = by - 30, y1 = by - 16;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    bool edge = x == x0 || x == x1 || y == y0 || y == y1;
                    Color32 col;
                    if (edge) col = y == y0 ? C(150, 110, 60) : C(60, 44, 34);
                    else if (y == y0 + 2) col = C(170, 240, 236);
                    else if (y < y0 + 2) col = C(60, 110, 120);
                    else if (y >= y1 - 2) col = (x + y) % 3 == 0 ? C(180, 170, 130) : C(200, 190, 146);
                    else col = Band(new[] { C(20, 80, 110), C(30, 110, 140), C(50, 150, 170), C(80, 190, 200) }, 0.85f - (y - y0) / 14f * 0.6f, x, y);
                    l.Set(x, y, col);
                }
            Commit(c, l, PropInk);
            // rong nhỏ + cá cam + bong bóng
            for (int s = 0; s < 7; s++) { c.Set(x0 + 3 + (s / 3) % 2, y1 - 2 - s, C(60, 150, 90)); c.Set(x1 - 4, y1 - 2 - s / 2, C(80, 170, 100)); }
            Color32 f = C(255, 150, 60), fd = C(210, 96, 40);
            c.Rect(cx - 1, y0 + 6, 4, 2, f); c.Set(cx - 2, y0 + 5, f); c.Set(cx - 2, y0 + 8, fd); c.Set(cx + 2, y0 + 6, C(20, 20, 30));
            c.Set(cx + 4, y0 + 4, C(220, 246, 255)); c.Set(cx + 5, y0 + 2, C(220, 246, 255));
            // vệt kính + ánh sáng nhẹ quanh bể
            c.Set(x0 + 2, y0 + 3, C(230, 255, 255, 200)); c.Set(x0 + 3, y0 + 4, C(230, 255, 255, 140));
            for (int y = y0 - 5; y <= y1 + 4; y++)
                for (int x = x0 - 5; x <= x1 + 5; x++)
                {
                    if (c.Get(x, y).a > 0) continue;
                    float dx = Mathf.Max(0, Mathf.Max(x0 - x, x - x1)), dy = Mathf.Max(0, Mathf.Max(y0 - y, y - y1));
                    float a = 1f - Mathf.Sqrt(dx * dx + dy * dy) / 5f;
                    if (a > 0 && a * 0.7f > Noise.Bayer(x, y)) c.Set(x, y, C(90, 220, 226, 46));
                }
            for (int x = cx - 11; x <= cx + 11; x++) if (Noise.Bayer(x, by + 1) < 0.6f) c.Set(x, by + 1, C(0, 0, 0, 90));
        }

        // ---------------- huy hiệu trên đầu nhân vật (giống NPC: chạm / E để dùng – cần cho người chơi joystick) ----------------
        public const int BadgeW = 21, BadgeH = 22;

        /// built = false: búa (xây thủy cung) · true: bể cá (vào thủy cung). glow = khung nhấp nháy viền vàng.
        public static PixelCanvas Badge(bool built, bool glow)
        {
            var c = new PixelCanvas(BadgeW, BadgeH);
            int ox = 2, oy = 1;
            Beach.UI.InventoryArt.ButtonFrame(c, ox, oy, 17, 17);
            c.Rect(ox + 7, oy + 17, 3, 1, C(36, 50, 90)); c.Set(ox + 8, oy + 18, C(36, 50, 90));      // đuôi chỉ xuống
            if (!built)
            {
                // búa: cán gỗ chéo + đầu búa thép
                Color32 wood = C(176, 116, 60), woodD = C(120, 76, 40), steel = C(206, 214, 230), steelD = C(120, 128, 150);
                for (int i = 0; i < 8; i++) { c.Set(ox + 4 + i, oy + 13 - i, wood); c.Set(ox + 5 + i, oy + 13 - i, woodD); }
                c.Rect(ox + 8, oy + 3, 7, 3, steel);
                c.Rect(ox + 8, oy + 5, 7, 1, steelD);
                c.Rect(ox + 14, oy + 2, 1, 5, steelD);
                c.Set(ox + 8, oy + 3, C(240, 244, 252));
            }
            else
            {
                // bể cá: khung gỗ, nước xanh, cá cam, bọt
                Color32 frame = C(150, 104, 60), water = C(64, 170, 196), waterD = C(40, 120, 160), sand = C(222, 196, 130);
                c.Rect(ox + 2, oy + 3, 13, 11, frame);
                c.Rect(ox + 3, oy + 4, 11, 8, water);
                c.Rect(ox + 3, oy + 9, 11, 3, waterD);
                c.Rect(ox + 3, oy + 11, 11, 1, sand);
                c.Rect(ox + 3, oy + 4, 11, 1, C(150, 226, 240));
                Color32 f = C(255, 150, 60), fd = C(210, 96, 40);
                c.Rect(ox + 6, oy + 7, 4, 2, f); c.Set(ox + 5, oy + 6, f); c.Set(ox + 5, oy + 9, fd);
                c.Set(ox + 9, oy + 7, C(20, 20, 30));
                c.Set(ox + 11, oy + 6, C(220, 246, 255)); c.Set(ox + 12, oy + 5, C(220, 246, 255));
                c.Rect(ox + 6, oy + 13, 5, 1, frame);
            }
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c;
        }

        /// Huy hiệu "ra ngoài" trên đầu nhân vật khi đứng gần cửa thủy cung: cánh cửa gỗ hé mở + mũi tên xanh chỉ sang trái (giống biển RA).
        public static PixelCanvas ExitBadge(bool glow)
        {
            var c = new PixelCanvas(BadgeW, BadgeH);
            int ox = 2, oy = 1;
            Beach.UI.InventoryArt.ButtonFrame(c, ox, oy, 17, 17);
            c.Rect(ox + 7, oy + 17, 3, 1, C(36, 50, 90)); c.Set(ox + 8, oy + 18, C(36, 50, 90));      // đuôi chỉ xuống
            // khung cửa + ô cửa sáng ấm phía sau + cánh cửa hé
            Color32 jamb = C(96, 60, 36), lightIn = C(255, 226, 150), lightDim = C(236, 184, 96), leaf = C(168, 108, 60), leafD = C(124, 78, 42);
            c.Rect(ox + 7, oy + 2, 8, 13, jamb);
            c.Rect(ox + 8, oy + 3, 6, 11, lightIn);
            c.Rect(ox + 8, oy + 11, 6, 3, lightDim);
            for (int y = 0; y < 11; y++)                                  // cánh cửa mở hé vào trong (hình thang)
            {
                int w = y < 1 || y > 9 ? 3 : 4;
                c.Rect(ox + 11, oy + 3 + y, w - 1, 1, leaf);
                c.Set(ox + 10 + w, oy + 3 + y, leafD);
            }
            c.Set(ox + 12, oy + 8, C(255, 214, 90));                      // tay nắm
            // mũi tên xanh chỉ sang trái, có bóng tối bên dưới cho rõ trên nền cửa
            Color32 g = C(110, 232, 140), gD = C(40, 140, 80), sh = C(16, 30, 26);
            for (int x = ox + 4; x <= ox + 11; x++) { c.Set(x, oy + 8, g); c.Set(x, oy + 9, gD); c.Set(x, oy + 10, sh); }
            for (int k = 0; k <= 3; k++)                                  // đầu mũi tên: cột rộng dần từ mũi
            {
                for (int y = oy + 8 - k; y <= oy + 9 + k; y++) c.Set(ox + 2 + k, y, y <= oy + 8 ? g : gD);
                c.Set(ox + 2 + k, oy + 10 + k, sh);
            }
            c.Outline(glow ? C(255, 224, 120) : C(14, 12, 26));
            if (glow) c.Outline(C(255, 190, 80, 140));
            return c;
        }

        // ---------------- HUD ----------------
        /// Nút cúp (thành tựu) 28×26 – cùng khung với nút album; alert = có thưởng chờ nhận (chấm đỏ do code vẽ thêm).
        public const int ButtonW = 28, ButtonH = 26;

        static readonly Color32 UiInk = C(16, 12, 26);

        /// Khung nút vuông navy như nút "Về bờ" (TapMove.HomeArt).
        static void HudFrame(PixelCanvas c)
        {
            int ox = 2, oy = 1, w = 24, h = 24;
            Color32 fill = C(36, 50, 90), rim = C(78, 108, 168);
            c.Rect(ox + 1, oy, w - 2, h, fill);
            c.Rect(ox, oy + 1, w, h - 2, fill);
            c.Rect(ox + 1, oy + 1, w - 2, 1, rim); c.Rect(ox + 1, oy + 1, 1, h - 3, rim);
            c.Rect(ox + 1, oy + h - 2, w - 2, 1, Mul(fill, 0.7f));
        }

        /// Vẽ icon lên nút với bóng đổ 1 px (xuống-phải) như nút neo.
        static void HudIcon(PixelCanvas c, PixelCanvas icon, int x0, int y0)
        {
            Color32 sh = C(20, 28, 54);
            for (int y = 0; y < icon.H; y++)
                for (int x = 0; x < icon.W; x++)
                    if (icon.Opaque(x, y)) c.Set(x0 + x + 1, y0 + y + 1, sh);
            for (int y = 0; y < icon.H; y++)
                for (int x = 0; x < icon.W; x++)
                { var p = icon.Get(x, y); if (p.a > 0) c.Set(x0 + x, y0 + y, p); }
        }

        public static PixelCanvas TrophyButton()
        {
            var c = new PixelCanvas(ButtonW, ButtonH);
            HudFrame(c);
            var t = new PixelCanvas(16, 16);
            Map(t, 0, 0, new[]
            {
                "..oooooooooooo..",
                ".oHHHHHgggggffo.",
                "oooHHgggggggfsooo",
                "o.oHgggggggffso.o",
                "o.oHgggggggffso.o",
                "oo.oHggggggfso.oo",
                ".oooHgggggffso.o.",
                "....oHggggfso...",
                ".....ooggfso....",
                "......ogfso.....",
                "......ogfo......",
                ".....oHgffo.....",
                "....owwwwwwo....",
                "....wppppppw....",
                "....wwwwwwww....",
                "................",
            }, "oHgfswp", C(140, 86, 22), C(255, 246, 180), C(252, 206, 70), C(226, 160, 42), C(178, 108, 28), C(120, 72, 44), C(255, 220, 120));
            HudIcon(c, t, 6, 5);
            // lấp lánh
            c.Set(20, 5, C(255, 255, 230)); c.Set(21, 6, C(255, 240, 170)); c.Set(19, 6, C(255, 240, 170)); c.Set(20, 7, C(255, 240, 170));
            c.Outline(UiInk);
            return c;
        }

        /// Nút chỉnh sửa bể (cờ lê + tua vít) 28×26 – đặt đúng chỗ nút "Về bờ".
        public static PixelCanvas EditButton()
        {
            var c = new PixelCanvas(ButtonW, ButtonH);
            HudFrame(c);
            var t = new PixelCanvas(17, 17);
            Color32 st = C(214, 226, 244), stHi = C(250, 252, 255), stSh = C(140, 154, 184);
            Color32 hd = C(236, 92, 70), hdHi = C(255, 150, 120), hdSh = C(170, 52, 50), tip = C(180, 190, 210);
            // tua vít: cán đỏ dưới-phải, lưỡi lên trên-trái
            for (int i = 2; i <= 8; i++) t.Set(i, i, i == 2 ? tip : st);
            for (int i = 3; i <= 8; i++) t.Set(i + 1, i, stSh);
            t.Set(1, 1, tip); t.Set(2, 1, stSh);
            for (int i = 9; i <= 14; i++)
            {
                t.Set(i, i, hd); t.Set(i - 1, i, hdHi); t.Set(i + 1, i, hdSh);
                t.Set(i, i - 1, hdHi); t.Set(i, i + 1, hdSh);
                if (i == 11 || i == 13) t.Set(i, i, hdSh);
            }
            t.Set(9, 9, C(200, 200, 210)); t.Set(10, 9, C(160, 166, 180));
            // cờ lê: thân chéo lên-phải, miệng mở ở trên-phải, vòng ở dưới-trái
            for (int i = 4; i <= 11; i++) { t.Set(i, 15 - i, st); t.Set(i + 1, 15 - i, stSh); t.Set(i, 14 - i, stHi); }
            // đầu miệng
            foreach (var p in new[] { new Vector2Int(11, 1), new Vector2Int(12, 1), new Vector2Int(10, 2), new Vector2Int(11, 2),
                                      new Vector2Int(10, 3), new Vector2Int(11, 4), new Vector2Int(12, 4), new Vector2Int(13, 4),
                                      new Vector2Int(14, 4), new Vector2Int(15, 3), new Vector2Int(15, 2), new Vector2Int(14, 5), new Vector2Int(13, 5), new Vector2Int(12, 5) })
                t.Set(p.x, p.y, st);
            t.Set(11, 1, stHi); t.Set(10, 2, stHi); t.Set(15, 2, stSh); t.Set(14, 5, stSh); t.Set(13, 5, stSh);
            // đầu vòng dưới-trái
            foreach (var p in new[] { new Vector2Int(1, 13), new Vector2Int(1, 14), new Vector2Int(2, 12), new Vector2Int(3, 12), new Vector2Int(4, 13),
                                      new Vector2Int(4, 14), new Vector2Int(2, 15), new Vector2Int(3, 15) })
                t.Set(p.x, p.y, st);
            t.Set(1, 13, stHi); t.Set(2, 12, stHi); t.Set(4, 14, stSh); t.Set(3, 15, stSh);
            HudIcon(c, t, 5, 4);
            c.Outline(UiInk);
            return c;
        }

        /// Viên kim cương nhỏ (size 9 cho ô HUD, 11 cho phần thưởng).
        public static PixelCanvas Diamond(int size)
        {
            var c = new PixelCanvas(size, size);
            Color32 W = C(255, 255, 255), h = C(196, 246, 255), l = C(120, 222, 252), m = C(64, 170, 236), d = C(36, 112, 204), D = C(26, 68, 150);
            string[] rows;
            if (size <= 9)
                rows = new[]
                {
                    ".........",
                    ".........",
                    "..hhWl...",
                    ".hhllmmd.",
                    ".lllmddD.",
                    "..lmmdD..",
                    "...mdD...",
                    "....D....",
                    ".........",
                };
            else
                rows = new[]
                {
                    "...........",
                    "...........",
                    "...hhhll...",
                    "..hWhllmm..",
                    ".hhhllmmmd.",
                    ".lllmmdddD.",
                    "..llmmddD..",
                    "...lmmdD...",
                    "....mdD....",
                    ".....D.....",
                    "...........",
                };
            if (size == 9 || size == 11) Map(c, 0, 0, rows, "Whlmd D".Replace(" ", ""), W, h, l, m, d, D);
            else
            {
                // cỡ khác: phóng theo bản 11
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        char ch = rows[Mathf.Min(10, y * 11 / size)][Mathf.Min(10, x * 11 / size)];
                        int k = "WhlmdD".IndexOf(ch);
                        if (k >= 0) c.Set(x, y, new[] { W, h, l, m, d, D }[k]);
                    }
            }
            c.Outline(C(14, 26, 70));
            // tia lấp lánh
            if (size >= 11) { c.Set(9, 1, W); c.Set(9, 0, C(200, 240, 255, 180)); c.Set(10, 1, C(200, 240, 255, 180)); }
            else c.Set(7, 1, W);
            return c;
        }

        /// Icon 11×11 của 3 loại thành tựu: 0 Nhà sưu tầm · 1 Bậc thầy câu cá · 2 Thợ săn thủy quái.
        public static PixelCanvas AchievementIcon(int track)
        {
            var c = new PixelCanvas(11, 11);
            switch (track)
            {
                case 0:
                    Map(c, 0, 0, new[]
                    {
                        "...........",
                        ".........y.",
                        ".ww.....yYy",
                        ".wwwwswwwy.",
                        ".wbbwswggw.",
                        ".bebbswwww.",
                        ".wbbwswggw.",
                        ".pwwwswwwp.",
                        ".pppppppppp",
                        "....pPp....",
                        "...........",
                    }.Fix(), "wsbegpPyY", C(246, 238, 216), C(186, 170, 150), C(90, 170, 236), C(20, 24, 40), C(150, 160, 184), C(150, 96, 206), C(104, 60, 160), C(255, 214, 80), C(255, 250, 200));
                    break;
                case 1:
                    Map(c, 0, 0, new[]
                    {
                        "...........",
                        ".....rrR...",
                        "...rr...l..",
                        "..r.....l..",
                        ".k......b..",
                        ".k....hbbd.",
                        "......ebbd.",
                        "......hbbd.",
                        ".......hd..",
                        "......f..f.",
                        "...........",
                    }, "rRkhbdelf", C(214, 160, 96), C(160, 104, 56), C(104, 60, 34), C(255, 244, 170), C(250, 198, 70), C(204, 132, 40), C(40, 24, 20), C(236, 240, 250), C(236, 150, 50));
                    break;
                default:
                    Map(c, 0, 0, new[]
                    {
                        "...........",
                        ".......sHH.",
                        ".....h..HH.",
                        "....hg.r.s.",
                        "...hggr....",
                        "...hgrd....",
                        "..hgrgd....",
                        "..hrgggd...",
                        ".brffffbBb.",
                        ".BbBbBbBbB.",
                        "...........",
                    }, "HsrhgdfbB", C(236, 242, 250), C(146, 158, 182), C(190, 122, 64), C(172, 182, 198), C(112, 122, 142), C(68, 74, 94), C(236, 248, 255), C(70, 140, 210), C(40, 90, 160));
                    break;
            }
            c.Outline(UiInk);
            return c;
        }

        static string[] Fix(this string[] rows)
        {
            for (int i = 0; i < rows.Length; i++) if (rows[i].Length > 11) rows[i] = rows[i].Substring(0, 11);
            return rows;
        }
    }
}
