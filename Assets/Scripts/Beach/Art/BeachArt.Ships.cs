using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Thuyền máy, tàu cá, cá mập, ông bán thuyền (pixel art vẽ bằng code, 8 hướng không xoay ảnh).
    public static partial class BeachArt
    {
        // =====================================================================
        //  THUYỀN MÁY / TÀU CÁ
        //  Mỗi thuyền là một mô hình khối nhỏ (thân, ca-bin, ống khói, lốp chắn, thùng hàng…),
        //  mỗi hướng được dò tia lại từ mô hình theo phép chiếu xiên 3/4 (màn hình = X, Y - độ cao)
        //  nên có mặt bên, bóng đổ, che khuất đúng ở cả 8 hướng mà vẫn giữ nét pixel (không xoay ảnh).
        // =====================================================================
        /// Số khung hoạt hình của thân thuyền (cờ bay, ra-đa quay).
        public const int ShipFrames = 3;

        /// Bộ sprite của một thuyền máy – dựng một lần khi thuyền được trang bị lần đầu.
        /// Bề dày một lát cắt theo chiều sâu (map px). Nhỏ → che khuất chính xác hơn, nhiều sprite hơn.
        public const float SliceDepth = 4f;
        /// Số lát tối đa của một hướng (tàu lớn nằm dọc màn hình ≈ 30).
        public const int MaxSlices = 40;

        /// Thuyền cắt thành các LÁT theo chiều sâu (gần / xa người xem): mỗi lát có vị trí mặt đất riêng nên
        /// nhân vật đứng trên boong, cá mập, xác cá mập… tự chen vào giữa các lát → ca-bin phía trước che người,
        /// boong phía sau nằm dưới chân, cá mập ở mạn xa bị thân che.
        public class ShipSlices
        {
            public int n;
            /// Độ lệch (map px, xuống dưới) của mặt đất mỗi lát so với chỗ đặt thuyền – vừa để đặt sprite, vừa để xếp lớp.
            public float[] y;
            public Sprite[,] hull;     // [khung, lát] (lit)
            public Sprite[,] glow;     // [mức, lát] (unlit): 0 đèn hành trình · 1 + cửa sổ sáng · 2 + người lái sau kính
        }

        public class ShipSet
        {
            /// [hướng] thân thuyền + lớp phát sáng đã cắt lát.
            public ShipSlices[] slices;
            /// [hướng, mức * 2 + khung] bọt rẽ nước ôm mũi + bọt chân vịt sau đuôi (lit, vẽ dưới thân). mức 0: chậm, 1: nhanh.
            public Sprite[,] wave;
        }

        /// onlyDir ≥ 0: chỉ dựng một hướng (tàu neo đứng yên) – đỡ tốn thời gian tải + chỗ trong atlas.
        public static ShipSet MotorBoatSet(int type, int onlyDir = -1)
        {
            var set = new ShipSet { slices = new ShipSlices[8], wave = new Sprite[8, 4] };
            var sheet = new SheetBuilder();
            var m = Model(type);
            float sc = ShipScale(type);
            float pv = ShipPx(m.S, sc) / 2f;
            int pad = WavePadFor(sc);
            for (int d = 0; d < 8; d++)
            {
                if (onlyDir >= 0 && d != onlyDir) continue;
                var r = RenderShip(m, d, sc);
                var g1 = Copy(r.windows); Over(g1, r.lamps);
                var g2 = Copy(g1); Over(g2, r.driver);
                var canv = new[] { r.frames[0], r.frames[1], r.frames[2], r.lamps, g1, g2 };
                int[] si = SliceIndex(r, canv, out int n, out float gmin);
                var sl = set.slices[d] = new ShipSlices { n = n, y = new float[n], hull = new Sprite[ShipFrames, n], glow = new Sprite[3, n] };
                // vị trí lát làm tròn về pixel nguyên: mọi lát cùng khớp lưới pixel, không hở / chồng mép
                for (int s = 0; s < n; s++) sl.y[s] = Mathf.Round(gmin + (s + 0.5f) * SliceDepth);
                for (int k = 0; k < canv.Length; k++)
                {
                    int kk = k;
                    AddSliced(sheet, canv[k], si, n, pv, sl.y, (s, sp) => { if (kk < ShipFrames) sl.hull[kk, s] = sp; else sl.glow[kk - ShipFrames, s] = sp; });
                }
                for (int w = 0; w < 4; w++)
                {
                    int ww = w, dd = d;
                    sheet.AddCropped(ShipWave(m, d, w / 2, w % 2, sc), pv + pad, pv + pad, s => set.wave[dd, ww] = s);
                }
            }
            sheet.Build();
            return set;
        }

        /// Lát (0..n-1) của từng pixel theo độ sâu mặt đất. Pixel không có độ sâu (viền tối, quầng sáng) lấy theo pixel kề bên.
        static int[] SliceIndex(ShipRender r, PixelCanvas[] canv, out int n, out float gmin)
        {
            int S = r.frames[0].W, N = S * S;
            var gd = r.gd;
            gmin = float.MaxValue; float gmax = float.MinValue;
            for (int i = 0; i < N; i++)
                if (HasGd(gd, i)) { gmin = Mathf.Min(gmin, gd[i]); gmax = Mathf.Max(gmax, gd[i]); }
            if (gmin > gmax) { gmin = 0f; gmax = 0f; }
            n = Mathf.Clamp(Mathf.FloorToInt((gmax - gmin) / SliceDepth) + 1, 1, MaxSlices);
            var si = new int[N];
            for (int i = 0; i < N; i++) si[i] = -1;
            for (int i = 0; i < N; i++) if (HasGd(gd, i)) si[i] = Mathf.Clamp(Mathf.FloorToInt((gd[i] - gmin) / SliceDepth), 0, n - 1);
            // pixel có màu nhưng chưa có lát (viền, quầng): mượn lát lớn nhất của pixel lân cận, loang tối đa 3 vòng
            for (int pass = 0; pass < 3; pass++)
            {
                var next = (int[])si.Clone();
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        int i = y * S + x;
                        if (si[i] >= 0 || !AnyOpaque(canv, x, y)) continue;
                        int best = -1;
                        for (int dy = -1; dy <= 1; dy++)
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int qx = x + dx, qy = y + dy;
                                if (qx < 0 || qy < 0 || qx >= S || qy >= S) continue;
                                best = Mathf.Max(best, si[qy * S + qx]);
                            }
                        next[i] = best;
                    }
                si = next;
            }
            for (int i = 0; i < N; i++) if (si[i] < 0) si[i] = n - 1;
            return si;
        }

        static bool HasGd(float[] gd, int i) => !float.IsNaN(gd[i]);

        static bool AnyOpaque(PixelCanvas[] canv, int x, int y)
        {
            foreach (var c in canv) if (c.Opaque(x, y)) return true;
            return false;
        }

        /// Cắt một canvas thành n sprite theo lát (mỗi cái cắt sát phần có màu, pivot dời sao cho đặt sprite tại
        /// chỗ thuyền + (0, y[lát]) thì pixel vẫn nằm đúng chỗ).
        static void AddSliced(SheetBuilder sheet, PixelCanvas c, int[] si, int n, float pv, float[] y, System.Action<int, Sprite> set)
        {
            int S = c.W;
            var x0 = new int[n]; var y0 = new int[n]; var x1 = new int[n]; var y1 = new int[n];
            for (int s = 0; s < n; s++) { x0[s] = y0[s] = int.MaxValue; x1[s] = y1[s] = -1; }
            for (int py = 0; py < S; py++)
                for (int px = 0; px < S; px++)
                {
                    if (!c.Opaque(px, py)) continue;
                    int s = si[py * S + px];
                    if (px < x0[s]) x0[s] = px; if (px > x1[s]) x1[s] = px;
                    if (py < y0[s]) y0[s] = py; if (py > y1[s]) y1[s] = py;
                }
            for (int s = 0; s < n; s++)
            {
                int ss = s;
                if (x1[s] < 0) { sheet.Add(new PixelCanvas(1, 1), 0.5f, 0.5f, sp => set(ss, sp)); continue; }
                var o = new PixelCanvas(x1[s] - x0[s] + 1, y1[s] - y0[s] + 1);
                for (int py = y0[s]; py <= y1[s]; py++)
                    for (int px = x0[s]; px <= x1[s]; px++)
                        if (si[py * S + px] == s && c.Opaque(px, py)) o.Set(px - x0[s], py - y0[s], c.Get(px, py));
                sheet.Add(o, pv - x0[s], pv + y[s] - y0[s], sp => set(ss, sp));
            }
        }

        /// Hệ số phóng to khi vẽ trong game: thuyền máy 1.5×, tàu cá 2× (sở hữu thuyền to mới "đã").
        /// Mô hình được dò tia lại ở cỡ lớn (không phóng ảnh) nên các hướng chéo vẫn sạch nét.
        /// Icon cửa hàng vẫn vẽ cỡ gốc cho vừa ô.
        public static float ShipScale(int type) => type >= 2 ? 2f : type == 1 ? 1.5f : 1f;

        static int BaseCanvas(int type) => type == 3 ? 100 : type == 2 ? 80 : 62;

        /// Cỡ canvas (px) sprite thân thuyền trong game.
        public static int ShipCanvas(int type) => ShipPx(BaseCanvas(type), ShipScale(type));

        /// Cỡ canvas sau khi phóng – luôn CHẴN để tâm sprite trùng mép pixel (lẻ thì các lát lệch nửa pixel → hở).
        static int ShipPx(int baseSize, float sc) => Mathf.RoundToInt(baseSize * sc / 2f) * 2;

        static int WavePadFor(float sc) => Mathf.RoundToInt(WavePad * sc);

        /// Hình thuyền đầy đủ (thân + đèn + cửa sổ sáng) tại góc ang, cỡ gốc – dùng cho icon cửa hàng.
        public static PixelCanvas MotorBoat(int type, float ang, int frame)
        {
            var r = RenderShip(Model(type), ShipDir(ang), 1f);
            var c = r.frames[Mathf.Clamp(frame, 0, ShipFrames - 1)];
            Over(c, r.windows);
            Over(c, r.lamps);
            return c;
        }

        static int ShipDir(float ang) => ((Mathf.RoundToInt(ang * Mathf.Rad2Deg / 45f) % 8) + 8) % 8;

        /// Các lớp rời của một hướng (xem trước / kiểm tra): 0 thân, 1 đèn, 2 cửa sổ sáng, 3 người lái.
        public static PixelCanvas[] MotorBoatLayers(int type, int dir, int frame)
        {
            var r = RenderShip(Model(type), dir, ShipScale(type));
            return new[] { r.frames[frame], r.lamps, r.windows, r.driver };
        }

        /// Vị trí boong đuôi (người đứng câu) so với tâm thuyền, theo loại thuyền (đã nhân hệ số phóng).
        public static float AftDeck(int type) => (type == 3 ? -15f : type == 2 ? -12f : type == 1 ? -15f : 0f) * ShipScale(type);
        /// Chỗ đứng câu lệch sang mạn bao nhiêu (đã phóng to) – tàu phá băng: boong sau rộng, đứng sát mạn (giữa cẩu và thùng hàng).
        public static float SideDeck(int type) => (type == 3 ? 7f : 0f) * ShipScale(type);

        /// Điểm mốc trên thuyền (đã phóng to) dạng (x dọc về mũi, y sang mạn phải, z) sao cho
        /// ShipPoint(p, ang) = độ lệch (map px) so với chỗ đặt sprite thân thuyền.
        /// (Gốc mô hình nằm thấp hơn tâm sprite 3 px gốc → trừ vào z.)
        static Vector3 Scaled(int type, Vector3 p) { float s = ShipScale(type); return new Vector3(p.x * s, p.y * s, (p.z - 3f) * s); }
        public static Vector3 ShipFunnel(int type) => Scaled(type, Model(type).funnel);
        /// which: 0 = đèn đỏ mạn trái, 1 = đèn xanh mạn phải, 2 = đèn trắng đỉnh cột.
        public static Vector3 ShipLamp(int type, int which) { var m = Model(type); return Scaled(type, which == 0 ? m.lampPort : which == 1 ? m.lampStar : m.lampMast); }
        /// Khoảng cách (map px) từ chỗ đặt sprite xuống mặt nước dưới tâm thuyền.
        public static int ShipDraft(int type) => Mathf.RoundToInt((Model(type).hull.depth + 3f) * ShipScale(type));
        /// Khoảng cách (map px) từ chỗ đặt sprite (mũi quay ngang) xuống mép dưới cùng của mạn gần người xem.
        public static float ShipBottom(int type) { var h = Model(type).hull; return (3f + h.halfW + h.depth) * ShipScale(type); }
        /// Khoảng cách (map px) từ chỗ đặt sprite (mũi quay ngang) xuống mép mạn gần người xem – chỗ gác cầu ván.
        public static float ShipGunwale(int type) { var h = Model(type).hull; return (3f + h.halfW - h.bulwark) * ShipScale(type); }

        // ---------------------------------------------------------------------
        //  Đường viền thân ở MẶT NƯỚC (dùng cho va chạm / điểm chạm): góc nhìn 3/4 vẽ thuyền lệch lên,
        //  chỗ thân chạm nước thấp hơn chỗ đặt sprite một đoạn = HullWaterOffset.
        // ---------------------------------------------------------------------
        /// Nửa bề ngang thân ở mặt nước tại lx (map px dọc về mũi), -1 nếu ngoài thân. type 0 = thuyền chèo.
        public static float HullHalfAt(int type, float lx)
        {
            if (type <= 0) return HullHalf(lx);
            var h = Model(type).hull;
            float s = ShipScale(type);
            float v = h.HalfAt(lx / s, -h.depth);
            return v < 0f ? -1f : v * s;
        }

        /// Nửa chiều dài thân ở mặt nước (map px).
        public static float HullHalfLen(int type) => type <= 0 ? 15f : Model(type).hull.halfL * ShipScale(type);

        /// Độ lệch (map px, xuống dưới) từ chỗ đặt sprite tới tâm thân ở mặt nước.
        public static float HullWaterOffset(int type) => type <= 0 ? 2f : ShipDraft(type);

        /// Điểm trên thuyền → độ lệch (map px) so với tâm thuyền khi mũi quay góc ang.
        public static Vector2 ShipPoint(Vector3 p, float ang)
        {
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            return new Vector2(p.x * ca - p.y * sa, p.x * sa + p.y * ca - p.z);
        }

        // ---------------------------------------------------------------------
        //  Mô hình khối
        // ---------------------------------------------------------------------
        /// Bề mặt mà tia nhìn chạm vào – truyền cho hàm tô màu của khối.
        struct Surf
        {
            public Ctx r;
            public float x, y;          // toạ độ thân thuyền
            public int k;               // tầng cao
            public int px, py;          // pixel màn hình
            public bool top;            // mặt trên (nếu không: mặt bên)
            public float nx, ny;        // pháp tuyến ngoài của mặt bên (hệ thân thuyền)
            public int face, col, cols; // vách hộp: 0 mũi, 1 đuôi, 2 mạn phải, 3 mạn trái; cột pixel dọc vách (tính từ đuôi / mạn trái)
            public Color32 glow;        // màu ở lớp phát sáng (a > 0 thì có)
            public byte mark;           // 1: kính buồng lái, 2: cửa sổ / đèn làm việc, 3: đèn hành trình
            public bool flat;           // không tô sáng tối
        }

        delegate bool Shape(float x, float y, int k);
        delegate Color32 Paint(ref Surf s);

        class Part
        {
            public int k0, k1;                    // tầng thấp nhất / cao nhất
            public float bx0, bx1, by0, by1;      // hộp bao trên mặt bằng
            public Shape inside;
            public Paint paint;
            public bool noShadow;                 // chi tiết nhỏ: không đổ bóng
        }

        struct Wire { public Vector3 a, b; public Color32 col; }
        struct Lamp { public Vector3 p; public Color32 body, glow; public byte layer; public bool halo; }

        class ShipModel
        {
            public int type, S, kMin, kMax;
            public Hull hull;
            public readonly List<Part> parts = new List<Part>();
            public readonly List<Wire> wires = new List<Wire>();
            public readonly List<Lamp> lamps = new List<Lamp>();
            public List<Part>[] layers;
            public float bx0, bx1, by0, by1;
            public Vector3 funnel, lampPort, lampStar, lampMast;
            public float wx0, wx1, wy0, wy1;      // buồng lái
            public Vector2 driver;                // chỗ người lái đứng
            public int glass0, glass1;            // tầng kính buồng lái
            public System.Action<Ctx, PixelCanvas, int> animate;

            public Part Add(Part p) { parts.Add(p); return p; }
            public void Line(Vector3 a, Vector3 b, Color32 col) => wires.Add(new Wire { a = a, b = b, col = col });

            public void Finish()
            {
                kMin = int.MaxValue; kMax = int.MinValue;
                bx0 = by0 = float.MaxValue; bx1 = by1 = float.MinValue;
                foreach (var p in parts)
                {
                    kMin = Mathf.Min(kMin, p.k0); kMax = Mathf.Max(kMax, p.k1);
                    bx0 = Mathf.Min(bx0, p.bx0); bx1 = Mathf.Max(bx1, p.bx1);
                    by0 = Mathf.Min(by0, p.by0); by1 = Mathf.Max(by1, p.by1);
                }
                layers = new List<Part>[kMax - kMin + 1];
                for (int k = kMin; k <= kMax; k++)
                {
                    var l = layers[k - kMin] = new List<Part>();
                    foreach (var p in parts) if (k >= p.k0 && k <= p.k1) l.Add(p);
                }
            }
        }

        /// Thân thuyền: đường bao theo chiều dọc, mạn dưới boong, mạn giả cao dần về mũi, mũi nghiêng ra trước.
        class Hull
        {
            public float halfL, halfW, bowStart, sternStart;
            public float bowPow = 2f;           // > 2: mũi tù (tàu kéo), < 2: mũi nhọn
            public bool roundStern;
            public int depth;                   // số tầng mạn dưới boong
            public float rake;                  // mũi chồm ra trước theo độ cao
            public int bulwark, sheer;          // mạn giả: cao ở đuôi + cao thêm ở mũi
            public float wall = 1.6f;           // bề dày mạn giả

            public float Half(float x)
            {
                if (x > halfL || x < -halfL) return -1f;
                if (x > bowStart)
                {
                    float k = (x - bowStart) / (halfL - bowStart + 0.5f);
                    return halfW * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(k, bowPow)));
                }
                if (x < sternStart)
                {
                    if (!roundStern) return halfW - (sternStart - x) * 0.8f;
                    float k = (sternStart - x) / (halfL + sternStart + 0.5f);
                    return halfW * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(k, 2.6f)), 1f / 2.6f);
                }
                return halfW;
            }

            public float HalfAt(float x, int k)
            {
                if (x > bowStart) x -= k * rake;
                else if (roundStern && x < sternStart) x += k * rake * 0.5f;
                return Half(x);
            }

            public bool In(float x, float y, int k) { float h = HalfAt(x, k); return h >= 0f && Mathf.Abs(y) <= h; }

            public int Top(float x)
            {
                float t = Mathf.Clamp01((x - 1f) / (halfL - 1f));
                return bulwark + Mathf.RoundToInt(sheer * t * t);
            }

            /// Điểm nằm sâu trong lòng thuyền hơn w px (không thuộc mạn giả).
            public bool Inner(float x, float y, int k, float w)
            {
                float d = w * 0.7071f;
                return In(x + w, y, k) && In(x - w, y, k) && In(x, y + w, k) && In(x, y - w, k)
                    && In(x + d, y + d, k) && In(x - d, y + d, k) && In(x + d, y - d, k) && In(x - d, y - d, k);
            }

            public bool Solid(float x, float y, int k)
            {
                if (k < -depth || !In(x, y, k)) return false;
                if (k <= 0) return true;
                return k <= Top(x) && !Inner(x, y, k, wall);
            }
        }

        static Part HullPart(Hull h, Paint paint) => new Part
        {
            k0 = -h.depth, k1 = h.bulwark + h.sheer,
            bx0 = -h.halfL - 3f, bx1 = h.halfL + 4f, by0 = -h.halfW - 0.5f, by1 = h.halfW + 0.5f,
            inside = h.Solid, paint = paint
        };

        static Part Box(float x0, float x1, float y0, float y1, int k0, int k1, Paint paint) => new Part
        {
            k0 = k0, k1 = k1, bx0 = x0, bx1 = x1, by0 = y0, by1 = y1,
            inside = (x, y, k) => x >= x0 && x <= x1 && y >= y0 && y <= y1, paint = paint
        };

        static Part Cyl(float cx, float cy, float rad, int k0, int k1, Paint paint) => new Part
        {
            k0 = k0, k1 = k1, bx0 = cx - rad, bx1 = cx + rad, by0 = cy - rad, by1 = cy + rad,
            inside = (x, y, k) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= rad * rad, paint = paint
        };

        /// Lốp xe cũ treo ngoài mạn làm đệm chắn: vòng tròn dựng đứng áp sát mạn.
        static Part Tyre(Hull h, float x, int side, int kc)
        {
            float y = side * (h.Half(x) + 0.85f);
            Color32 rubber = C(44, 44, 54), hi = C(92, 94, 110);
            return new Part
            {
                k0 = kc - 1, k1 = kc + 1, bx0 = x - 2f, bx1 = x + 2f, by0 = y - 1f, by1 = y + 1f, noShadow = true,
                inside = (px, py, k) =>
                {
                    if (Mathf.Abs(py - y) > 0.95f) return false;
                    float d2 = (px - x) * (px - x) + (k - kc) * (k - kc);
                    return d2 >= 0.6f && d2 <= 2.9f;
                },
                paint = (ref Surf s) => { s.flat = true; return s.k == kc + 1 ? hi : rubber; }
            };
        }

        // ---------------------------------------------------------------------
        //  Dò tia
        // ---------------------------------------------------------------------
        const int NoHit = -999;

        class Ctx
        {
            public int S, dir;
            public float cx, cy, ca, sa;
            public float sc = 1f;      // hệ số phóng: 1 px mô hình = sc px màn hình
            public bool diag;
            public PixelCanvas c, lamp, win;
            public int[] z;            // độ cao (tính theo hàng pixel màn hình) của điểm đang thấy ở mỗi pixel
            public byte[] mark;
            /// Vị trí MẶT ĐẤT (map px, xuống dưới, so với chỗ đặt sprite) của điểm mô hình đang thấy ở mỗi pixel – để cắt lát theo chiều sâu.
            public float[] gd;
            public float G(float x, float y) => (3f + x * sa + y * ca) * sc;

            public float SX(float x, float y) => cx + (x * ca - y * sa) * sc;
            public float SY(float x, float y, float k) => cy + (x * sa + y * ca - k) * sc;
            /// Chỉ số ô lưới (theo pixel màn hình) của một toạ độ thân thuyền – ở hướng chéo tâm pixel nằm trên lưới bước 0.7071.
            /// Hoa văn nhỏ (ván, xích, lưới) bám lưới này nên vẫn sắc nét 1 px dù thuyền phóng to.
            public int Grid(float v) => diag ? Mathf.RoundToInt(v * sc / 0.70711f) : Mathf.FloorToInt(v * sc);

            /// k: độ cao theo đơn vị mô hình.
            public bool Visible(int px, int py, float k) => c.In(px, py) && k * sc + 0.5f >= z[py * S + px];

            /// Cỡ "điểm" khi vẽ chấm (cờ, đèn) – phóng theo thuyền.
            public int Dotsize => sc >= 1.25f ? 2 : 1;

            public void Dot(PixelCanvas dst, Vector3 p, Color32 col)
            {
                int b = Dotsize;
                int px = Mathf.FloorToInt(SX(p.x, p.y) - (b - 1) * 0.5f), py = Mathf.FloorToInt(SY(p.x, p.y, p.z) - (b - 1) * 0.5f);
                for (int j = 0; j < b; j++)
                    for (int i = 0; i < b; i++)
                        if (Visible(px + i, py + j, p.z)) { dst.Set(px + i, py + j, col); gd[(py + j) * S + px + i] = G(p.x, p.y); }
            }

            public void Line(PixelCanvas dst, Vector3 a, Vector3 b, Color32 col, bool writeZ = true)
            {
                int ax = Mathf.FloorToInt(SX(a.x, a.y)), ay = Mathf.FloorToInt(SY(a.x, a.y, a.z));
                int bx = Mathf.FloorToInt(SX(b.x, b.y)), by = Mathf.FloorToInt(SY(b.x, b.y, b.z));
                int n = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay));
                // thuyền phóng ≥ 1.75×: cột, dây, lan can dày 2 px (dày theo chiều vuông góc với nét)
                bool thick = sc >= 1.75f;
                bool steep = Mathf.Abs(by - ay) > Mathf.Abs(bx - ax);
                for (int i = 0; i <= n; i++)
                {
                    float t = n == 0 ? 0f : i / (float)n;
                    int px = Mathf.RoundToInt(Mathf.Lerp(ax, bx, t)), py = Mathf.RoundToInt(Mathf.Lerp(ay, by, t));
                    float k = Mathf.Lerp(a.z, b.z, t);
                    for (int w = 0; w < (thick ? 2 : 1); w++)
                    {
                        int qx = px + (steep ? w : 0), qy = py + (steep ? 0 : w);
                        if (!Visible(qx, qy, k)) continue;
                        dst.Set(qx, qy, w == 0 ? col : Mul(col, 0.82f));
                        gd[qy * S + qx] = Mathf.Lerp(G(a.x, a.y), G(b.x, b.y), t);
                        if (writeZ) z[qy * S + qx] = Mathf.Max(z[qy * S + qx], Mathf.FloorToInt(k * sc));
                    }
                }
            }
        }

        class ShipRender
        {
            public PixelCanvas[] frames;          // thân thuyền theo khung hoạt hình
            public PixelCanvas lamps, windows, driver;
            public float[] gd;                    // độ sâu mặt đất từng pixel (NaN = chưa có)
        }

        static readonly float[] NDX = { 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f, 0f, 0.7071f };
        static readonly float[] NDY = { 0f, 0.7071f, 1f, 0.7071f, 0f, -0.7071f, -1f, -0.7071f };

        static ShipRender RenderShip(ShipModel m, int dir, float sc)
        {
            int S = ShipPx(m.S, sc);
            float ang = BoatAngle(dir) * Mathf.Deg2Rad;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            if (Mathf.Abs(ca) < 0.001f) ca = 0f;
            if (Mathf.Abs(sa) < 0.001f) sa = 0f;
            var r = new Ctx
            {
                S = S, dir = dir, cx = S / 2f, cy = S / 2f + 3f * sc, ca = ca, sa = sa, sc = sc, diag = Mathf.Abs(ca * sa) > 0.25f,
                c = new PixelCanvas(S, S), lamp = new PixelCanvas(S, S), win = new PixelCanvas(S, S),
                z = new int[S * S], mark = new byte[S * S], gd = new float[S * S]
            };
            for (int i = 0; i < r.z.Length; i++) { r.z[i] = NoHit; r.gd[i] = float.NaN; }

            // hướng về phía ánh trăng (trên-trái màn hình, chếch lên 45°) trong hệ thân thuyền
            const float LX = -0.55f, LY = -0.83f;
            float tlx = LX * ca + LY * sa, tly = -LX * sa + LY * ca;

            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - r.cx, dy = y + 0.5f - r.cy;
                    // dò từ tầng cao nhất xuống: điểm cao hơn luôn che điểm thấp hơn trên cùng một pixel.
                    // kS: độ cao theo hàng pixel màn hình; mỗi tầng mô hình k chiếm sc hàng.
                    int kSTop = Mathf.CeilToInt((m.kMax + 1) * sc) - 1, kSBot = Mathf.FloorToInt(m.kMin * sc);
                    for (int kS = kSTop; kS >= kSBot; kS--)
                    {
                        int k = Mathf.Clamp(Mathf.FloorToInt(kS / sc + 0.001f), m.kMin, m.kMax);
                        float gy = dy + kS;
                        float lx = (dx * ca + gy * sa) / sc, ly = (-dx * sa + gy * ca) / sc;
                        if (lx < m.bx0 || lx > m.bx1 || ly < m.by0 || ly > m.by1) continue;
                        var list = m.layers[k - m.kMin];
                        Part hit = null;
                        for (int i = 0; i < list.Count; i++)
                        {
                            var p = list[i];
                            if (lx < p.bx0 || lx > p.bx1 || ly < p.by0 || ly > p.by1) continue;
                            if (p.inside(lx, ly, k)) { hit = p; break; }
                        }
                        if (hit == null) continue;

                        var s = new Surf { r = r, x = lx, y = ly, k = k, px = x, py = y };
                        s.top = k >= hit.k1 || !hit.inside(lx, ly, k + 1);
                        if (!s.top)
                        {
                            // pháp tuyến ước lượng: hướng về phía khoảng trống quanh điểm chạm
                            float nx = 0f, ny = 0f;
                            for (int i = 0; i < 8; i++)
                                if (!hit.inside(lx + NDX[i] * 1.1f, ly + NDY[i] * 1.1f, k)) { nx += NDX[i]; ny += NDY[i]; }
                            float nl = Mathf.Sqrt(nx * nx + ny * ny);
                            if (nl < 0.01f) { nx = sa; ny = ca; } else { nx /= nl; ny /= nl; }
                            s.nx = nx; s.ny = ny;
                        }
                        Color32 col = hit.paint(ref s);
                        if (!s.flat)
                        {
                            if (!s.top) col = Tone(col, s.nx * ca - s.ny * sa, s.nx * sa + s.ny * ca);
                            else if (Shadowed(m, lx, ly, k, tlx, tly)) col = Shade(col);
                        }
                        int idx = y * S + x;
                        r.c.Set(x, y, col);
                        r.z[idx] = kS;
                        r.gd[idx] = r.G(lx, ly);
                        r.mark[idx] = s.mark;
                        if (s.glow.a > 0) (s.mark == 3 ? r.lamp : r.win).Set(x, y, s.glow);
                        break;
                    }
                }

            // viền tối mảnh sau lưng những khối nhô cao (tách khối khỏi nền phía sau)
            Contour(r);

            // dây, cột, lan can
            foreach (var w in m.wires) r.Line(r.c, w.a, w.b, w.col);

            // đèn: thân đèn trên sprite lit, phần sáng + quầng ở lớp unlit
            int lb = r.Dotsize;      // thuyền phóng to: bóng đèn to theo (2×2 px)
            foreach (var l in m.lamps)
            {
                int px = Mathf.FloorToInt(r.SX(l.p.x, l.p.y) - (lb - 1) * 0.5f), py = Mathf.FloorToInt(r.SY(l.p.x, l.p.y, l.p.z) - (lb - 1) * 0.5f);
                if (!r.Visible(px, py, l.p.z)) continue;
                var dst = l.layer == 3 ? r.lamp : r.win;
                for (int j = 0; j < lb; j++)
                    for (int i = 0; i < lb; i++)
                    {
                        int qx = px + i, qy = py + j;
                        if (!r.c.In(qx, qy)) continue;
                        r.c.Set(qx, qy, l.body);
                        r.z[qy * S + qx] = Mathf.Max(r.z[qy * S + qx], Mathf.FloorToInt(l.p.z * sc));
                        r.gd[qy * S + qx] = r.G(l.p.x, l.p.y);
                        dst.Set(qx, qy, l.glow);
                    }
                if (!l.halo) continue;
                var h = new Color32(l.glow.r, l.glow.g, l.glow.b, 105);
                for (int j = -1; j <= lb; j++)
                    for (int i = -1; i <= lb; i++)
                    {
                        bool edgeX = i == -1 || i == lb, edgeY = j == -1 || j == lb;
                        if (edgeX == edgeY) continue;      // chỉ 4 cạnh, bỏ góc → quầng tròn
                        int hx = px + i, hy = py + j;
                        if (dst.In(hx, hy) && dst.Get(hx, hy).a == 0) { dst.Set(hx, hy, h); r.gd[hy * S + hx] = r.G(l.p.x, l.p.y); }
                    }
            }

            var res = new ShipRender { frames = new PixelCanvas[ShipFrames], lamps = r.lamp, windows = r.win, driver = new PixelCanvas(S, S), gd = r.gd };
            DrawDriver(m, r, res.driver);
            Color32 ink = C(16, 14, 22);
            for (int f = 0; f < ShipFrames; f++)
            {
                var c = Copy(r.c);
                m.animate?.Invoke(r, c, f);
                c.Outline(ink);
                res.frames[f] = c;
            }
            return res;
        }

        static bool Shadowed(ShipModel m, float x, float y, int k, float tlx, float tly)
        {
            for (int j = 1; j <= 4; j++)
            {
                int kk = k + j;
                if (kk > m.kMax) break;
                float qx = x + tlx * j, qy = y + tly * j;
                var list = m.layers[kk - m.kMin];
                for (int i = 0; i < list.Count; i++)
                {
                    var p = list[i];
                    if (p.noShadow || qx < p.bx0 || qx > p.bx1 || qy < p.by0 || qy > p.by1) continue;
                    if (p.inside(qx, qy, kk)) return true;
                }
            }
            return false;
        }

        /// Sáng tối mặt bên theo pháp tuyến trên màn hình (ánh trăng từ trên-trái).
        static Color32 Tone(Color32 c, float nsx, float nsy)
        {
            float d = -0.6f * nsx - 0.8f * nsy;
            if (d > -0.42f) return Lerp(c, C(255, 250, 236), 0.13f);
            if (d > -0.9f) return Mul(c, 0.85f);
            return Lerp(Mul(c, 0.68f), C(22, 22, 62), 0.14f);
        }

        static Color32 Shade(Color32 c) => Lerp(Mul(c, 0.72f), C(22, 22, 62), 0.12f);

        static void Contour(Ctx r)
        {
            int S = r.S;
            var dark = new bool[S * S];
            for (int y = 1; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = y * S + x, up = i - S;
                    // pixel ngay trên thấp hơn hẳn → nó là nền nằm sau lưng khối này
                    if (r.z[i] != NoHit && r.z[up] != NoHit && r.z[i] - r.z[up] >= Mathf.CeilToInt(3f * r.sc) && r.mark[up] == 0) dark[up] = true;
                }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                    if (dark[y * S + x]) r.c.Set(x, y, Mul(r.c.Get(x, y), 0.8f));
        }

        static PixelCanvas Copy(PixelCanvas src)
        {
            var c = new PixelCanvas(src.W, src.H);
            System.Array.Copy(src.Px, c.Px, src.Px.Length);
            return c;
        }

        /// Chồng lớp top lên dst (cùng kích thước).
        static void Over(PixelCanvas dst, PixelCanvas top)
        {
            for (int y = 0; y < top.H; y++)
                for (int x = 0; x < top.W; x++)
                {
                    var p = top.Get(x, y);
                    if (p.a == 255) dst.Set(x, y, p);
                    else if (p.a > 0) dst.Blend(x, y, p);
                }
        }

        // ---------------------------------------------------------------------
        //  Tiện ích tô chi tiết
        // ---------------------------------------------------------------------
        /// Xác định vách hộp đang nhìn thấy + cột pixel dọc theo vách (đếm theo pixel màn hình nên
        /// cửa sổ, cửa ra vào luôn đều nét ở cả hướng chéo).
        static void Wall(ref Surf s, float x0, float x1, float y0, float y1)
        {
            var r = s.r;
            float best = float.MaxValue;
            int face = 2;
            if (r.sa > 0.01f && x1 - s.x < best) { best = x1 - s.x; face = 0; }
            if (r.sa < -0.01f && s.x - x0 < best) { best = s.x - x0; face = 1; }
            if (r.ca > 0.01f && y1 - s.y < best) { best = y1 - s.y; face = 2; }
            if (r.ca < -0.01f && s.y - y0 < best) { best = s.y - y0; face = 3; }
            s.face = face;
            float ax, ay, bx, by;
            switch (face)
            {
                case 0: s.nx = 1; s.ny = 0; ax = x1; ay = y0; bx = x1; by = y1; break;
                case 1: s.nx = -1; s.ny = 0; ax = x0; ay = y0; bx = x0; by = y1; break;
                case 2: s.nx = 0; s.ny = 1; ax = x0; ay = y1; bx = x1; by = y1; break;
                default: s.nx = 0; s.ny = -1; ax = x0; ay = y0; bx = x1; by = y0; break;
            }
            float xa = r.SX(ax, ay), xb = r.SX(bx, by);
            float left = Mathf.Min(xa, xb);
            // cột tính theo "pixel mô hình" (chia hệ số phóng) → cửa sổ, cửa ra vào to ra cùng thuyền
            s.cols = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(xb - xa) / r.sc));
            int c = Mathf.Clamp(Mathf.FloorToInt((s.px + 0.5f - left) / r.sc), 0, s.cols - 1);
            s.col = xb > xa ? c : s.cols - 1 - c;
        }

        /// Chia vách thành n ô cửa đều nhau (cách nhau 1 px). Trả về số thứ tự ô, -1 nếu là khung.
        static int Pane(int col, int cols, int n, int margin, int minW, out int inPane)
        {
            int usable = cols - 2 * margin;
            inPane = 0;
            while (n > 1 && (usable - (n - 1)) / n < minW) n--;
            int w = (usable - (n - 1)) / n;
            if (w < 1) return -1;
            int extra = usable - (n * w + n - 1);
            int c = col - margin - extra / 2;
            if (c < 0 || c >= n * (w + 1) - 1) return -1;
            inPane = c % (w + 1);
            return inPane == w ? -1 : c / (w + 1);
        }

        static readonly Color32 GlassDark = C(34, 46, 70), GlassHi = C(72, 98, 132);
        static readonly Color32 WarmHi = C(255, 240, 184), Warm = C(255, 214, 128), WarmLow = C(240, 172, 92);

        /// Tô một ô kính: tối + vệt phản chiếu trên sprite lit, vàng ấm ở lớp phát sáng.
        static Color32 Glass(ref Surf s, int kLow, int kHigh, int inPane, byte mark)
        {
            s.flat = true;
            s.mark = mark;
            s.glow = s.k == kHigh ? WarmHi : s.k == kLow && kHigh - kLow >= 2 ? WarmLow : Warm;
            return s.k == kHigh || (inPane == 0 && s.k == kHigh - 1) ? GlassHi : GlassDark;
        }

        /// Hình dán nhỏ trên vách / mạn (phao cứu sinh, mắt thuyền, mỏ neo…): tính theo cột pixel màn hình
        /// quanh điểm neo (ax, ay) của thân thuyền. Trả về ký tự của hình, '.' nếu nằm ngoài.
        static char Decal(ref Surf s, string[] rows, float ax, float ay, int kTop)
        {
            int w = rows[0].Length;
            float x0 = s.r.SX(ax, ay) - w * s.r.sc / 2f;
            int col = Mathf.FloorToInt((s.px + 0.5f - x0) / s.r.sc), row = kTop - s.k;
            if (col < 0 || col >= w || row < 0 || row >= rows.Length) return '.';
            return rows[row][col];
        }

        // phông 3x5 cho số đăng ký sơn trên mạn
        static readonly Dictionary<char, string> Mini = new Dictionary<char, string>
        {
            { '0', "111101101101111" }, { '1', "010110010010111" }, { '2', "111001111100111" }, { '3', "111001111001111" },
            { '4', "101101111001001" }, { '5', "111100111001111" }, { '6', "111100111101111" }, { '7', "111001001010010" },
            { '8', "111101111101111" }, { '9', "111101111001111" }, { 'B', "110101110101110" }, { 'D', "110101101101110" },
            { 'T', "111010010010010" }, { 'H', "101101111101101" }, { 'S', "011100010001110" }, { '-', "000000111000000" },
        };

        static int MiniWidth(string t)
        {
            int w = 0;
            foreach (char ch in t) w += ch == ' ' ? 2 : 4;
            return w - 1;
        }

        /// Số đăng ký trên mạn: mỗi cột chữ ứng đúng một cột pixel màn hình → rõ nét kể cả khi mạn nằm chéo.
        static bool HullText(ref Surf s, string text, float ax, float ay, int kTop)
        {
            var r = s.r;
            if (Mathf.Abs(r.ca) < 0.5f) return false;
            int w = MiniWidth(text);
            int col = Mathf.FloorToInt((s.px + 0.5f - (r.SX(ax, ay) - w * r.sc / 2f)) / r.sc), row = kTop - s.k;
            if (col < 0 || col >= w || row < 0 || row > 4) return false;
            foreach (char ch in text)
            {
                int cw = ch == ' ' ? 2 : 4;
                if (col < cw) return ch != ' ' && col < 3 && Mini[ch][row * 3 + col] == '1';
                col -= cw;
            }
            return false;
        }

        /// Ván boong chạy dọc thân: khe ván, mối nối, vết mòn.
        static Color32 Planks(ref Surf s, Color32 plank, Color32 seam, int seed)
        {
            var r = s.r;
            int gx = r.Grid(s.x), gy = r.Grid(s.y);
            int per = r.diag ? 4 : 3, off = r.diag ? 2 : 1;
            int q = gy - off, m = ((q % per) + per) % per, row = (q - m) / per;
            if (m == 0) return seam;
            int jp = r.diag ? 23 : 17;
            if ((((gx + row * 5) % jp) + jp) % jp == 0) return seam;
            float n = Noise.Hash(gx, gy, seed);
            if (n > 0.96f) return Lerp(plank, C(255, 240, 210), 0.16f);
            if (n < 0.05f) return Mul(plank, 0.9f);
            return plank;
        }

        static bool Edge(ref Surf s, float x0, float x1, float y0, float y1, float w) =>
            s.x < x0 + w || s.x > x1 - w || s.y < y0 + w || s.y > y1 - w;

        // ---------------------------------------------------------------------
        //  Hai mô hình thuyền
        // ---------------------------------------------------------------------
        static readonly ShipModel[] shipModels = new ShipModel[4];

        static ShipModel Model(int type)
        {
            type = type >= 3 ? 3 : type == 2 ? 2 : 1;
            if (shipModels[type] == null) shipModels[type] = type == 3 ? BuildIcebreaker() : type == 2 ? BuildTrawler() : BuildTug();
            return shipModels[type];
        }

        static readonly string[] RingDecal = { "OWO", "W.W", "OWO" };
        static readonly Color32 RingO = C(236, 92, 48), RingW = C(244, 240, 228);
        static readonly Color32 LampRed = C(255, 84, 72), LampGreen = C(88, 255, 140), LampWhite = C(255, 250, 226);
        static readonly Color32 Steel = C(84, 88, 104), SteelHi = C(132, 138, 156), RopeC = C(214, 190, 140), RopeSh = C(168, 140, 96);
        static readonly Color32 FlagRed = C(226, 48, 44), FlagStar = C(255, 226, 70);

        static void NavLamps(ShipModel m)
        {
            m.lamps.Add(new Lamp { p = m.lampPort, body = C(200, 60, 56), glow = LampRed, layer = 3, halo = true });
            m.lamps.Add(new Lamp { p = m.lampStar, body = C(60, 190, 104), glow = LampGreen, layer = 3, halo = true });
            m.lamps.Add(new Lamp { p = m.lampMast, body = C(236, 232, 210), glow = LampWhite, layer = 3, halo = true });
        }

        /// Cờ đỏ sao vàng bay về phía đuôi, 3 nhịp phất.
        static void Flag(Ctx r, PixelCanvas c, Vector3 top, int frame)
        {
            for (int i = 0; i < 5; i++)
            {
                float sway = Mathf.Sin(i * 1.25f + frame * 2.094f) * 0.9f * (i / 4f + 0.25f);
                for (int j = 0; j < 3; j++)
                {
                    Color32 col = i == 2 && j == 1 ? FlagStar : (i + frame) % 3 == 0 ? Mul(FlagRed, 0.82f) : FlagRed;
                    r.Dot(c, new Vector3(top.x - 0.6f - i, top.y + sway, top.z - j), col);
                }
            }
        }

        /// Thanh ra-đa quay (3 nhịp cách nhau 60°).
        static void Radar(Ctx r, PixelCanvas c, Vector3 p, int frame)
        {
            float a = frame * Mathf.PI / 3f + 0.4f;
            var d = new Vector3(Mathf.Cos(a) * 2.4f, Mathf.Sin(a) * 2.4f, 0f);
            r.Line(c, p - d, p + d, C(240, 242, 246), false);
            r.Dot(c, p, C(150, 156, 172));
        }

        /// Lan can: thanh ngang trên cùng + trụ đứng cách đều.
        static void Rail(ShipModel m, Vector2 a, Vector2 b, int kBase, int height, Color32 col)
        {
            m.Line(new Vector3(a.x, a.y, kBase + height), new Vector3(b.x, b.y, kBase + height), col);
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / 4.5f));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                m.Line(new Vector3(p.x, p.y, kBase + 1), new Vector3(p.x, p.y, kBase + height), Mul(col, 0.8f));
            }
        }

        // ------------------------- THUYỀN MÁY (tàu kéo xanh) -------------------------
        static ShipModel BuildTug()
        {
            var m = new ShipModel { type = 1, S = BaseCanvas(1) };
            var h = m.hull = new Hull { halfL = 20, halfW = 9, bowStart = 5, sternStart = -14, bowPow = 2.4f, roundStern = true, depth = 5, rake = 0.45f, bulwark = 2, sheer = 2 };

            Color32 blue = C(40, 82, 176), strake = C(86, 150, 236), bulwark = C(56, 118, 222), cap = C(126, 180, 248);
            Color32 band = C(204, 210, 222), inner = C(36, 70, 150), innerHi = C(50, 92, 178), white = C(240, 242, 246);
            Color32 deck = C(204, 126, 64), seam = C(168, 96, 48), deckEdge = C(150, 84, 44);
            Color32 fender = C(58, 42, 36), fenderHi = C(98, 74, 56);
            Color32 wall1 = C(150, 160, 178), wall2 = C(202, 208, 220), roof = C(188, 196, 210), trim = C(64, 120, 220), trimHi = C(110, 164, 244);
            Color32 door = C(70, 96, 150);

            // ---- chi tiết nhỏ đặt trước để được ưu tiên khi trùng chỗ ----
            for (int side = -1; side <= 1; side += 2)
            {
                m.Add(Tyre(h, -12.5f, side, -2));
                m.Add(Tyre(h, 7.5f, side, -2));
                foreach (float tx in new[] { -12.5f, 7.5f })
                    m.Line(new Vector3(tx, side * (h.Half(tx) + 0.6f), 0), new Vector3(tx, side * (h.Half(tx) + 0.6f), h.Top(tx)), RopeC);
                // cọc bích buộc dây ở mũi
                m.Add(Box(12.2f, 13.8f, side * 2.6f - 0.8f, side * 2.6f + 0.8f, 1, 2, (ref Surf s) => s.top ? SteelHi : Steel));
            }
            // tời neo
            m.Add(Box(8f, 10.4f, -2f, 2f, 1, 2, (ref Surf s) => s.top ? (Mathf.Abs(s.y) < 0.8f ? C(60, 62, 76) : SteelHi) : Steel));
            // thùng gỗ ở boong đuôi
            m.Add(Box(-13.6f, -11f, -7f, -4.4f, 1, 2, (ref Surf s) =>
            {
                if (s.top) return Edge(ref s, -13.6f, -11f, -7f, -4.4f, 0.7f) ? C(150, 104, 60) : C(196, 150, 92);
                return s.k == 2 ? C(170, 122, 72) : C(140, 96, 56);
            }));

            // ---- buồng lái (tầng trên) ----
            const float wx0 = -4f, wx1 = 5f, wy0 = -4.5f, wy1 = 4.5f;
            m.wx0 = wx0; m.wx1 = wx1; m.wy0 = wy0; m.wy1 = wy1; m.driver = new Vector2(1.5f, 0f); m.glass0 = 8; m.glass1 = 11;
            // mái buồng lái: diềm xanh + mặt mái
            m.Add(Box(wx0 - 0.8f, wx1 + 1.6f, wy0 - 0.9f, wy1 + 0.9f, 13, 14, (ref Surf s) =>
            {
                if (!s.top) return trim;
                return Edge(ref s, wx0 - 0.8f, wx1 + 1.6f, wy0 - 0.9f, wy1 + 0.9f, 1.1f) ? trimHi : roof;
            }));
            m.Add(Box(wx0, wx1, wy0, wy1, 7, 12, (ref Surf s) =>
            {
                if (s.top) return roof;
                Wall(ref s, wx0, wx1, wy0, wy1);
                if (s.k >= 8 && s.k <= 11)
                {
                    int p = Pane(s.col, s.cols, 1, 1, 3, out int ip);
                    if (p >= 0) return Glass(ref s, 8, 11, ip, 1);
                }
                return s.k == 7 ? Mul(wall2, 0.9f) : wall2;
            }));

            // ---- ống khói đen, đai cam ----
            const float fx = -6.5f;
            m.funnel = new Vector3(fx, 0f, 17f);
            m.Add(Cyl(fx, 0f, 2.3f, 7, 16, (ref Surf s) =>
            {
                if (s.top)
                {
                    float d2 = (s.x - fx) * (s.x - fx) + s.y * s.y;
                    s.flat = true;
                    return d2 < 1.9f ? C(14, 14, 20) : C(96, 98, 112);
                }
                if (s.k >= 14) return C(40, 42, 52);
                if (s.k >= 11 && s.k <= 12) return C(232, 104, 54);
                return C(62, 64, 78);
            }));

            // ---- ca-bin dưới: xám, chân sơn xanh, cửa tròn, phao cứu sinh, cửa sau ----
            const float hx0 = -10f, hx1 = 6f, hy0 = -5.5f, hy1 = 5.5f;
            m.Add(Box(hx0, hx1, hy0, hy1, 1, 6, (ref Surf s) =>
            {
                if (s.top) return Edge(ref s, hx0, hx1, hy0, hy1, 1.1f) ? trim : roof;
                Wall(ref s, hx0, hx1, hy0, hy1);
                if (s.face >= 2)
                {
                    // phao treo ở cuối vách, hai cửa tròn phía trước
                    float ry = s.face == 2 ? hy1 : hy0;
                    char d = Decal(ref s, RingDecal, hx0 + 2.6f, ry, 5);
                    if (d == 'O') { s.flat = true; return RingO; }
                    if (d == 'W') { s.flat = true; return RingW; }
                    if (s.k >= 3 && s.k <= 4)
                    {
                        int c2 = s.cols - 1 - s.col;      // đếm từ phía mũi
                        int per = s.r.diag ? 3 : 4;
                        if (c2 >= 2 && c2 < 2 + per * 2 && (c2 - 2) % per < 2) return Glass(ref s, 3, 4, 1, 2);
                    }
                }
                else if (s.face == 1)
                {
                    int mid = s.cols / 2;
                    if (Mathf.Abs(s.col - mid) <= 1 && s.k <= 4) return s.k == 4 && s.col == mid ? Glass(ref s, 4, 4, 1, 2) : door;
                }
                else if (s.k >= 3 && s.k <= 4)
                {
                    int p = Pane(s.col, s.cols, 2, 2, 2, out int ip);
                    if (p >= 0) return Glass(ref s, 3, 4, 1, 2);
                }
                return s.k == 1 ? trim : wall1;
            }));

            // ---- thân ----
            m.Add(HullPart(h, (ref Surf s) =>
            {
                var r = s.r;
                if (s.top)
                {
                    if (s.k > 0) return cap;
                    if (!h.Inner(s.x, s.y, 0, h.wall + 1f)) return deckEdge;
                    // xích neo từ tời ra mũi
                    if (Mathf.Abs(s.y) < 0.6f && s.x > 10.4f && s.x < 17.5f) return (r.Grid(s.x) & 1) == 0 ? C(70, 72, 86) : C(120, 124, 140);
                    // cuộn dây thừng ở boong đuôi
                    float cd = Mathf.Sqrt((s.x + 16.5f) * (s.x + 16.5f) + (s.y - 4.6f) * (s.y - 4.6f));
                    if (cd < 2.4f && cd > 0.6f) return ((int)(cd * 1.7f) & 1) == 0 ? RopeC : RopeSh;
                    return Planks(ref s, deck, seam, 71);
                }
                if (h.In(s.x + s.nx * 1.7f, s.y + s.ny * 1.7f, s.k))        // mặt trong mạn giả
                    return ((r.Grid(s.x) % 4) + 4) % 4 == 0 ? innerHi : inner;
                int side = s.y >= 0 ? 1 : -1;
                // đệm dây thừng bọc mũi tàu kéo
                if (s.x > 16.5f && s.k >= -1 && s.k <= 1) return ((r.Grid(s.x) + r.Grid(s.y) + s.k) & 1) == 0 ? fender : fenderHi;
                if (side * r.ca > 0 && HullText(ref s, "BD 07", -2.5f, side * h.halfW, 1)) return white;
                if (s.k == -h.depth) return band;
                if (s.k > 0) return bulwark;
                int gx = r.Grid(s.x);
                bool scupper = ((gx % 7) + 7) % 7 == 3 && s.x > -15f && s.x < 13f;
                if (s.k == 0) return scupper ? C(22, 36, 84) : strake;
                if (scupper && s.k >= -2) return Lerp(blue, C(110, 80, 70), 0.45f);       // vệt gỉ chảy dưới lỗ thoát nước
                float n = Noise.Hash(gx, s.k, 73 + side);
                if (n > 0.92f) return Lerp(blue, white, 0.22f);                           // sơn tróc
                if (n < 0.07f) return Lerp(blue, C(118, 74, 56), 0.5f);                   // đốm gỉ
                return blue;
            }));

            // ---- cột đèn, dây, cờ ----
            Color32 mast = C(214, 218, 228), rig = C(70, 76, 96);
            m.Line(new Vector3(1.5f, 0, 15), new Vector3(1.5f, 0, 19), mast);
            m.Line(new Vector3(1.5f, -2.4f, 18), new Vector3(1.5f, 2.4f, 18), mast);
            m.Line(new Vector3(-19f, 0, 1), new Vector3(-19f, 0, 7), C(170, 120, 70));
            m.lampMast = new Vector3(1.5f, 0f, 20f);
            m.lampPort = new Vector3(3f, wy0 - 0.5f, 15f);
            m.lampStar = new Vector3(3f, wy1 + 0.5f, 15f);
            NavLamps(m);
            // đèn pha trên mái
            m.lamps.Add(new Lamp { p = new Vector3(5.6f, 0f, 15f), body = C(220, 220, 200), glow = WarmHi, layer = 2 });
            m.animate = (r, c, f) =>
            {
                Flag(r, c, new Vector3(-19f, 0f, 7f), f);
                Radar(r, c, new Vector3(-1.5f, 0f, 15f), f);
            };
            m.Finish();
            return m;
        }

        // ------------------------- TÀU CÁ LỚN (thân đỏ) -------------------------
        static readonly string[] EyeDecal = { ".WW.", "WKKW", ".WW." };
        static readonly string[] AnchorDecal = { ".A.", "AAA", ".A.", "A.A" };

        static ShipModel BuildTrawler()
        {
            var m = new ShipModel { type = 2, S = BaseCanvas(2) };
            var h = m.hull = new Hull { halfL = 27, halfW = 11, bowStart = 9, sternStart = -24, bowPow = 1.9f, depth = 5, rake = 0.3f, bulwark = 3, sheer = 3 };

            Color32 red = C(164, 42, 44), bulwark = C(196, 58, 52), cap = C(238, 112, 92), boot = C(40, 38, 50), white = C(240, 240, 234);
            Color32 inner = C(52, 128, 124), innerHi = C(74, 156, 148);
            Color32 deck = C(160, 116, 78), seam = C(124, 88, 60), deckEdge = C(110, 78, 56);
            Color32 wall = C(228, 230, 234), roof = C(204, 210, 220), trim = C(170, 44, 44), trimHi = C(226, 92, 80), door = C(60, 110, 120);
            Color32 netA = C(64, 124, 86), netB = C(96, 160, 110), netD = C(44, 88, 62), buoy = C(246, 150, 50);
            Color32 gal = C(232, 178, 58), galSh = C(176, 124, 40);

            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float tx in new[] { -21.5f, 11.5f })
                {
                    m.Add(Tyre(h, tx, side, -2));
                    m.Line(new Vector3(tx, side * (h.Half(tx) + 0.6f), 0), new Vector3(tx, side * (h.Half(tx) + 0.6f), h.Top(tx)), RopeC);
                }
                // cột bích mũi
                m.Add(Box(22.3f, 23.7f, side * 2.4f - 0.8f, side * 2.4f + 0.8f, 1, 2, (ref Surf s) => s.top ? SteelHi : Steel));
                // chân cẩu chữ A ở đuôi
                float ly0 = side * 7.8f - 0.8f, ly1 = side * 7.8f + 0.8f;
                m.Add(Box(-25.6f, -24f, ly0, ly1, 1, 8, (ref Surf s) => s.top ? gal : (s.k % 3 == 0 ? C(40, 40, 48) : galSh)));
                m.Line(new Vector3(-24.8f, side * 7.8f, 8), new Vector3(-20f, side * 7.8f, 1), galSh);
            }
            // xà ngang cẩu + ròng rọc
            m.Add(Box(-25.6f, -24f, -8.6f, 8.6f, 9, 10, (ref Surf s) => s.top ? gal : galSh));
            m.Line(new Vector3(-24.8f, 0, 8), new Vector3(-24.8f, 0, 6), C(60, 62, 76));

            // tời neo mũi
            m.Add(Box(18.2f, 20.8f, -2.2f, 2.2f, 1, 2, (ref Surf s) => s.top ? (Mathf.Abs(s.y) < 0.9f ? C(60, 62, 76) : SteelHi) : Steel));

            // tang cuốn lưới (trục ngang) + má tang vàng
            const float dx0 = -19.5f;
            m.Add(new Part
            {
                k0 = 1, k1 = 6, bx0 = dx0 - 3.3f, bx1 = dx0 + 3.3f, by0 = -5.6f, by1 = 5.6f,
                inside = (x, y, k) =>
                {
                    float rr = Mathf.Abs(y) > 4.7f ? 3.2f : 2.6f;
                    return (x - dx0) * (x - dx0) + (k - 3f) * (k - 3f) <= rr * rr;
                },
                paint = (ref Surf s) =>
                {
                    if (Mathf.Abs(s.y) > 4.7f) return s.top ? gal : galSh;
                    int g = s.r.Grid(s.y) + s.r.Grid(s.x) + s.k;
                    if (s.top && ((s.r.Grid(s.y) % 3) + 3) % 3 == 0) return buoy;        // phao lưới
                    return (g & 1) == 0 ? (s.top ? netB : netA) : (s.top ? netA : netD);
                }
            });

            // thùng phuy bên mạn trái
            void Drum(float cx, float cy, Color32 col)
            {
                m.Add(Cyl(cx, cy, 1.7f, 1, 4, (ref Surf s) =>
                {
                    if (s.top)
                    {
                        float d2 = (s.x - cx) * (s.x - cx) + (s.y - cy) * (s.y - cy);
                        return d2 > 1.5f ? Lerp(col, white, 0.45f) : Lerp(col, white, 0.15f);
                    }
                    return s.k == 2 ? Mul(col, 0.7f) : col;
                }));
            }
            Drum(-14.2f, -7.3f, C(48, 120, 190));
            Drum(-10.4f, -7.4f, C(214, 120, 48));

            // sọt cá bên mạn phải: sọt xanh đầy cá + sọt cam
            void Crate(float x0, float x1, float y0, float y1, int kTop, Color32 col, bool fish)
            {
                m.Add(Box(x0, x1, y0, y1, 1, kTop, (ref Surf s) =>
                {
                    if (!s.top) return s.k == kTop - 1 || kTop == 2 ? col : Mul(col, 0.8f);
                    if (Edge(ref s, x0, x1, y0, y1, 0.75f)) return Lerp(col, white, 0.3f);
                    if (!fish) return Mul(col, 0.6f);
                    float n = Noise.Hash(s.r.Grid(s.x), s.r.Grid(s.y), 91);
                    return n > 0.6f ? C(200, 220, 232) : n > 0.3f ? C(140, 170, 196) : C(236, 150, 140);
                }));
            }
            Crate(-8.6f, -5.2f, 5.2f, 9f, 3, C(52, 124, 204), true);
            Crate(-13f, -9.6f, 5.6f, 9f, 2, C(226, 132, 52), true);

            // nắp hầm cá phủ bạt
            m.Add(Box(-8.8f, -4.6f, -3.4f, 3.4f, 1, 1, (ref Surf s) =>
            {
                if (Edge(ref s, -8.8f, -4.6f, -3.4f, 3.4f, 0.8f)) return C(92, 96, 112);
                return Mathf.Abs(s.y) < 0.5f ? C(60, 96, 92) : C(84, 128, 118);
            }));

            // ---- buồng lái tầng trên ----
            const float wx0 = 3f, wx1 = 14f, wy0 = -6.5f, wy1 = 6.5f;
            m.wx0 = wx0; m.wx1 = wx1; m.wy0 = wy0; m.wy1 = wy1; m.driver = new Vector2(11f, 2.5f); m.glass0 = 7; m.glass1 = 10;
            m.Add(Box(10.6f, 12f, -0.7f, 0.7f, 13, 13, (ref Surf s) => C(150, 156, 172)) );       // bệ ra-đa
            m.Add(Box(wx0 - 0.6f, wx1 + 1.5f, wy0 - 0.5f, wy1 + 0.5f, 11, 12, (ref Surf s) =>
            {
                if (!s.top) return trim;
                return Edge(ref s, wx0 - 0.6f, wx1 + 1.5f, wy0 - 0.5f, wy1 + 0.5f, 1.1f) ? trimHi : roof;
            }));
            m.Add(Box(wx0, wx1, wy0, wy1, 6, 10, (ref Surf s) =>
            {
                if (s.top) return roof;
                Wall(ref s, wx0, wx1, wy0, wy1);
                if (s.k >= 7)
                {
                    int p = Pane(s.col, s.cols, 2, 1, 4, out int ip);
                    if (p >= 0) return Glass(ref s, 7, 10, ip, 1);
                }
                return s.k == 6 ? Mul(wall, 0.9f) : wall;
            }));

            // ---- ống khói đỏ, chóp đen, đai trắng, sao vàng ----
            const float fx = -0.8f;
            m.funnel = new Vector3(fx, 0f, 15f);
            m.Add(Cyl(fx, 0f, 2.3f, 6, 14, (ref Surf s) =>
            {
                if (s.top)
                {
                    float d2 = (s.x - fx) * (s.x - fx) + s.y * s.y;
                    s.flat = true;
                    return d2 < 1.9f ? C(14, 14, 20) : C(96, 98, 112);
                }
                if (s.k >= 13) return C(40, 42, 52);
                if (s.k == 11) return white;
                if (s.k == 9 && Mathf.Abs(s.px + 0.5f - s.r.SX(fx, 0f)) < 1f) { s.flat = true; return FlagStar; }
                return C(196, 48, 46);
            }));

            // ---- ca-bin dưới trắng ----
            const float hx0 = -4f, hx1 = 15f, hy0 = -8f, hy1 = 8f;
            m.Add(Box(hx0, hx1, hy0, hy1, 1, 5, (ref Surf s) =>
            {
                if (s.top) return Edge(ref s, hx0, hx1, hy0, hy1, 1.1f) ? white : C(176, 186, 198);
                Wall(ref s, hx0, hx1, hy0, hy1);
                if (s.face >= 2)
                {
                    float ry = s.face == 2 ? hy1 : hy0;
                    char d = Decal(ref s, RingDecal, hx0 + 2.6f, ry, 4);
                    if (d == 'O') { s.flat = true; return RingO; }
                    if (d == 'W') { s.flat = true; return RingW; }
                    if (s.k >= 2 && s.k <= 3)
                    {
                        int c2 = s.cols - 1 - s.col;
                        int per = s.r.diag ? 3 : 4;
                        if (c2 >= 2 && c2 < 2 + per * 3 && (c2 - 2) % per < 2) return Glass(ref s, 2, 3, 1, 2);
                    }
                }
                else if (s.face == 1)
                {
                    int mid = s.cols / 2;
                    if (Mathf.Abs(s.col - mid) <= 1 && s.k <= 3) return s.k == 3 && s.col == mid ? Glass(ref s, 3, 3, 1, 2) : door;
                    if (s.k >= 2 && s.k <= 3 && (s.col == 2 || s.col == 3 || s.col == s.cols - 3 || s.col == s.cols - 4)) return Glass(ref s, 2, 3, 1, 2);
                }
                else if (s.k >= 2 && s.k <= 3)
                {
                    int p = Pane(s.col, s.cols, 3, 2, 2, out int ip);
                    if (p >= 0) return Glass(ref s, 2, 3, 1, 2);
                }
                return s.k == 1 ? trim : wall;
            }));

            // ---- thân ----
            m.Add(HullPart(h, (ref Surf s) =>
            {
                var r = s.r;
                if (s.top)
                {
                    if (s.k > 0) return cap;
                    if (!h.Inner(s.x, s.y, 0, h.wall + 1f)) return deckEdge;
                    if (Mathf.Abs(s.y) < 0.6f && s.x > 20.8f && s.x < 26f) return (r.Grid(s.x) & 1) == 0 ? C(70, 72, 86) : C(120, 124, 140);
                    // lưới vắt ra đuôi dưới cẩu
                    if (s.x < -22.6f && Mathf.Abs(s.y) < 6.4f)
                    {
                        int g = r.Grid(s.x) + r.Grid(s.y);
                        if (Noise.Hash(r.Grid(s.x), r.Grid(s.y), 93) > 0.86f) return buoy;
                        return (g & 1) == 0 ? netA : netD;
                    }
                    return Planks(ref s, deck, seam, 81);
                }
                if (h.In(s.x + s.nx * 1.7f, s.y + s.ny * 1.7f, s.k))
                    return ((r.Grid(s.x) % 4) + 4) % 4 == 0 ? innerHi : inner;
                int side = s.y >= 0 ? 1 : -1;
                bool vis = side * r.ca > 0;
                if (vis)
                {
                    // mắt thuyền ở mũi + mỏ neo + số đăng ký
                    char e = Decal(ref s, EyeDecal, 21.5f, side * h.Half(21.5f), 4);
                    if (e == 'W') { s.flat = true; return white; }
                    if (e == 'K') { s.flat = true; return C(20, 20, 28); }
                    if (Decal(ref s, AnchorDecal, 16.5f, side * h.Half(16.5f), 0) == 'A') return C(52, 54, 68);
                    if (s.k <= 0 && HullText(ref s, "BD 612", -5f, side * h.halfW, 0)) return white;
                }
                if (s.k == -h.depth) return boot;
                if (s.k == 1) return white;
                if (s.k > 1) return bulwark;
                int gx = r.Grid(s.x);
                bool scupper = ((gx % 8) + 8) % 8 == 2 && s.x > -22f && s.x < 14f;
                if (scupper && s.k == 0) return C(60, 18, 24);
                if (scupper && s.k >= -2) return Lerp(red, C(96, 58, 40), 0.55f);
                float n = Noise.Hash(gx, s.k, 83 + side);
                if (n > 0.92f) return Lerp(red, white, 0.2f);
                if (n < 0.08f) return Lerp(red, C(90, 52, 36), 0.55f);
                return red;
            }));

            // ---- lan can boong trên, cột, dây chằng treo đèn ----
            Color32 rail = C(236, 238, 242), mast = C(214, 218, 228), rig = C(74, 80, 100);
            Rail(m, new Vector2(hx0 + 0.3f, hy0 + 0.3f), new Vector2(hx0 + 0.3f, hy1 - 0.3f), 5, 2, rail);
            Rail(m, new Vector2(hx0 + 0.3f, hy0 + 0.3f), new Vector2(wx0, hy0 + 0.3f), 5, 2, rail);
            Rail(m, new Vector2(hx0 + 0.3f, hy1 - 0.3f), new Vector2(wx0, hy1 - 0.3f), 5, 2, rail);
            m.Line(new Vector3(7f, 0, 13), new Vector3(7f, 0, 17), mast);
            m.Line(new Vector3(7f, -2.6f, 16), new Vector3(7f, 2.6f, 16), mast);
            m.Line(new Vector3(7f, 0, 17), new Vector3(-24.8f, 0, 11), rig);
            m.Line(new Vector3(7f, 0, 17), new Vector3(26.5f, 0, 6), rig);
            for (int i = 1; i <= 3; i++)       // bóng đèn làm việc treo trên dây
            {
                var p = Vector3.Lerp(new Vector3(7f, 0, 17), new Vector3(-24.8f, 0, 11), i / 4f + 0.08f);
                m.lamps.Add(new Lamp { p = p, body = C(226, 214, 170), glow = WarmHi, layer = 2, halo = true });
            }
            m.lampMast = new Vector3(7f, 0f, 18f);
            m.lampPort = new Vector3(11f, wy0 - 0.2f, 13f);
            m.lampStar = new Vector3(11f, wy1 + 0.2f, 13f);
            NavLamps(m);
            m.lamps.Add(new Lamp { p = new Vector3(15f, 0f, 13f), body = C(220, 220, 200), glow = WarmHi, layer = 2 });
            m.animate = (r, c, f) =>
            {
                Radar(r, c, new Vector3(11.3f, 0f, 14f), f);
                Flag(r, c, new Vector3(-3.6f, 0f, 10f), f);
            };
            m.Line(new Vector3(-3.6f, 0f, 6), new Vector3(-3.6f, 0f, 10), C(170, 120, 70));
            m.Finish();
            return m;
        }

        // ------------------------- TÀU PHÁ BĂNG (lão thuyền trưởng · thuyền mua ở đảo băng) -------------------------
        static ShipModel BuildIcebreaker()
        {
            var m = new ShipModel { type = 3, S = BaseCanvas(3) };
            // mũi chồm mạnh (rake lớn) để trườn lên và đè vỡ băng
            var h = m.hull = new Hull { halfL = 32, halfW = 12, bowStart = 11, sternStart = -27, bowPow = 1.6f, depth = 6, rake = 0.9f, bulwark = 2, sheer = 3 };

            Color32 red = C(178, 34, 40), boot = C(28, 28, 38), belt = C(132, 138, 152), beltHi = C(176, 182, 196), white = C(240, 242, 246);
            Color32 deck = C(92, 108, 118), deckLine = C(70, 84, 94), deckEdge = C(60, 68, 80), hatch = C(232, 186, 54);
            Color32 wall = C(236, 238, 242), roof = C(206, 212, 222), trim = C(178, 34, 40), trimHi = C(226, 90, 80);
            Color32 yel = C(236, 186, 48), yelSh = C(182, 132, 30), orange = C(240, 120, 40), orangeSh = C(190, 84, 30);

            // ---- mũi: bích + tời neo ----
            for (int side = -1; side <= 1; side += 2)
                m.Add(Box(24.5f, 26f, side * 3f - 0.8f, side * 3f + 0.8f, 1, 2, (ref Surf s) => s.top ? SteelHi : Steel));
            m.Add(Box(20f, 23f, -2.6f, 2.6f, 1, 2, (ref Surf s) => s.top ? (Mathf.Abs(s.y) < 0.9f ? C(60, 62, 76) : SteelHi) : Steel));
            // nắp hầm hàng phía mũi, viền vàng cảnh báo
            m.Add(Box(13.5f, 18.5f, -4.5f, 4.5f, 1, 1, (ref Surf s) =>
                Edge(ref s, 13.5f, 18.5f, -4.5f, 4.5f, 0.8f) ? ((s.r.Grid(s.x) + s.r.Grid(s.y)) % 4 < 2 ? hatch : C(40, 40, 48)) : C(84, 98, 108)));

            // ---- đuôi: thùng hàng + cẩu vàng ----
            void Container(float x0, float x1, float y0, float y1, int k1, Color32 col)
            {
                m.Add(Box(x0, x1, y0, y1, 1, k1, (ref Surf s) =>
                {
                    if (s.top) return Edge(ref s, x0, x1, y0, y1, 0.7f) ? Lerp(col, white, 0.25f) : col;
                    return (s.r.Grid(s.x) + s.r.Grid(s.y)) % 2 == 0 ? col : Mul(col, 0.8f);   // vách gân sóng
                }));
            }
            Container(-26.5f, -21.5f, -9.5f, -4.5f, 4, C(52, 112, 190));
            Container(-26.5f, -21.5f, 4.5f, 9.5f, 4, orange);
            Container(-20.5f, -16.5f, 5f, 9.5f, 3, C(60, 150, 96));
            m.Add(Box(-14.8f, -12.8f, -1f, 1f, 1, 11, (ref Surf s) => s.top ? yel : (s.k % 3 == 0 ? C(40, 40, 48) : yelSh)));   // trụ cẩu
            m.Line(new Vector3(-13.8f, 0, 11), new Vector3(-27f, 0, 16), yel);                                                     // cần cẩu
            m.Line(new Vector3(-13.8f, 0, 12), new Vector3(-27f, 0, 17), yelSh);
            m.Line(new Vector3(-27f, 0, 16), new Vector3(-27f, 0, 8), C(60, 62, 76));                                               // dây móc
            m.Add(Box(-27.6f, -26.4f, -0.6f, 0.6f, 6, 7, (ref Surf s) => C(236, 186, 48)));                                          // móc

            // ---- khối thượng tầng trắng 2 tầng, hai hàng cửa sổ ----
            const float hx0 = -9f, hx1 = 12f, hy0 = -9.5f, hy1 = 9.5f;
            m.Add(Box(hx0, hx1, hy0, hy1, 1, 10, (ref Surf s) =>
            {
                if (s.top) return Edge(ref s, hx0, hx1, hy0, hy1, 1.1f) ? white : roof;
                Wall(ref s, hx0, hx1, hy0, hy1);
                if (s.k == 3 || s.k == 6 || s.k == 9)
                {
                    int per = s.r.diag ? 3 : 4;
                    if (s.col >= 2 && s.col < s.cols - 2 && (s.col - 2) % per < 2) return Glass(ref s, s.k, s.k, 1, 2);
                }
                if (s.face == 1 && Mathf.Abs(s.col - s.cols / 2) <= 1 && s.k <= 3) return s.k == 3 ? Glass(ref s, 3, 3, 1, 2) : C(60, 110, 130);   // cửa sau
                return s.k == 1 ? trim : s.k == 5 || s.k == 8 ? Mul(wall, 0.9f) : wall;
            }));
            // xuồng cứu sinh cam trên giá hai bên
            for (int side = -1; side <= 1; side += 2)
            {
                float yc = side * 10.6f;
                m.Add(Box(-6f, 3f, yc - 0.9f, yc + 0.9f, 6, 7, (ref Surf s) => s.top ? (Mathf.Abs(s.y - yc) < 0.4f ? orangeSh : orange) : orangeSh));
                m.Line(new Vector3(-5f, side * 9.5f, 8), new Vector3(-5f, yc, 8), Steel);
                m.Line(new Vector3(2f, side * 9.5f, 8), new Vector3(2f, yc, 8), Steel);
            }

            // ---- buồng lái kính bao quanh + cánh hai bên ----
            const float wx0 = -1f, wx1 = 10f, wy0 = -7.5f, wy1 = 7.5f;
            m.wx0 = wx0; m.wx1 = wx1; m.wy0 = wy0; m.wy1 = wy1; m.driver = new Vector2(7f, 2f); m.glass0 = 12; m.glass1 = 14;
            m.Add(Box(wx0, wx1, wy0, wy1, 11, 14, (ref Surf s) =>
            {
                if (s.top) return roof;
                Wall(ref s, wx0, wx1, wy0, wy1);
                if (s.k >= 12)
                {
                    int p = Pane(s.col, s.cols, 4, 1, 2, out int ip);
                    if (p >= 0) return Glass(ref s, 12, 14, ip, 1);
                }
                return s.k == 11 ? Mul(wall, 0.9f) : wall;
            }));
            m.Add(Box(wx0 - 0.6f, wx1 + 1.2f, wy0 - 0.6f, wy1 + 0.6f, 15, 15, (ref Surf s) =>
                !s.top ? trim : Edge(ref s, wx0 - 0.6f, wx1 + 1.2f, wy0 - 0.6f, wy1 + 0.6f, 1.1f) ? trimHi : roof));
            for (int side = -1; side <= 1; side += 2)
                m.Add(Box(5f, 9.5f, side > 0 ? wy1 : -10.8f, side > 0 ? 10.8f : wy0, 13, 13, (ref Surf s) => s.top ? white : Mul(wall, 0.86f)));

            // ---- ống khói vàng, đai đỏ, chóp đen ----
            const float fx = -6f;
            m.funnel = new Vector3(fx, 0f, 22f);
            m.Add(Cyl(fx, 0f, 3f, 11, 21, (ref Surf s) =>
            {
                if (s.top)
                {
                    float d2 = (s.x - fx) * (s.x - fx) + s.y * s.y;
                    s.flat = true;
                    return d2 < 3.6f ? C(14, 14, 20) : C(80, 82, 96);
                }
                if (s.k >= 20) return C(36, 38, 48);
                if (s.k == 17 || s.k == 18) return red;
                return yel;
            }));

            // ---- cột ra-đa giàn vàng ----
            Color32 mastC = C(232, 188, 60);
            m.Line(new Vector3(4.5f, -1.2f, 15), new Vector3(4.5f, 0f, 25), mastC);
            m.Line(new Vector3(4.5f, 1.2f, 15), new Vector3(4.5f, 0f, 25), mastC);
            m.Line(new Vector3(4.5f, -2.8f, 22), new Vector3(4.5f, 2.8f, 22), mastC);
            m.Line(new Vector3(4.5f, 0f, 25), new Vector3(30f, 0f, 5), C(74, 80, 100));          // dây chằng mũi
            m.Line(new Vector3(4.5f, 0f, 25), new Vector3(-28.5f, 0f, 9), C(74, 80, 100));       // dây chằng đuôi

            // ---- thân: đỏ, đai thép chống băng ở mép nước, mũi dao phá băng, số hiệu ----
            m.Add(HullPart(h, (ref Surf s) =>
            {
                var r = s.r;
                if (s.top)
                {
                    if (s.k > 0) return white;
                    if (!h.Inner(s.x, s.y, 0, h.wall + 1f)) return deckEdge;
                    int gx = r.Grid(s.x), gy = r.Grid(s.y);
                    if (((gx % 6) + 6) % 6 == 0 || ((gy % 5) + 5) % 5 == 0) return deckLine;    // ghép tấm thép
                    return Noise.Hash(gx, gy, 77) > 0.94f ? Lerp(deck, white, 0.18f) : deck;
                }
                if (h.In(s.x + s.nx * 1.7f, s.y + s.ny * 1.7f, s.k)) return C(150, 40, 44);
                int side = s.y >= 0 ? 1 : -1;
                if (side * r.ca > 0 && s.k <= -1 && HullText(ref s, "BH-01", 14f, side * h.halfW, -1)) return white;
                if (s.k == -h.depth) return boot;
                if (s.k <= -4) return s.x > 22f ? beltHi : belt;                                 // đai thép chống băng
                if (s.k >= 1) return s.k >= h.Top(s.x) ? white : red;                            // mạn đỏ tới mép boong, viền trắng
                float n = Noise.Hash(r.Grid(s.x), s.k, 85 + side);
                if (n > 0.93f) return Lerp(red, white, 0.18f);
                if (n < 0.06f) return Lerp(red, C(80, 44, 30), 0.5f);
                return red;
            }));

            // ---- lan can dọc mạn ----
            Color32 rail = C(236, 238, 242);
            for (int side = -1; side <= 1; side += 2)
            {
                Rail(m, new Vector2(-26f, side * 11.2f), new Vector2(hx0 - 0.5f, side * 11.2f), 2, 2, rail);
                Rail(m, new Vector2(hx1 + 0.5f, side * 11.2f), new Vector2(24f, side * 9.4f), 2, 2, rail);
            }

            // ---- đèn ----
            m.lampMast = new Vector3(4.5f, 0f, 26f);
            m.lampPort = new Vector3(7f, -10.6f, 14f);
            m.lampStar = new Vector3(7f, 10.6f, 14f);
            NavLamps(m);
            m.lamps.Add(new Lamp { p = new Vector3(11.2f, 0f, 15f), body = C(220, 220, 200), glow = WarmHi, layer = 2, halo = true });   // đèn pha boong
            m.lamps.Add(new Lamp { p = new Vector3(-13.8f, 0f, 12f), body = C(220, 220, 200), glow = WarmHi, layer = 2, halo = true });
            m.Line(new Vector3(-29f, 0f, 2), new Vector3(-29f, 0f, 9), C(170, 120, 70));
            m.animate = (r, c, f) =>
            {
                Radar(r, c, new Vector3(4.5f, 0f, 23f), f);
                Flag(r, c, new Vector3(-29f, 0f, 9f), f);
            };
            m.Finish();
            return m;
        }

        // ---------------------------------------------------------------------
        //  Người lái sau kính buồng lái (mũ len đỏ, áo mưa vàng của nhân vật)
        // ---------------------------------------------------------------------
        static readonly string[] DriverFront = { ".HPH.", "HHHHh", "SESES", "cCCCc" };
        static readonly string[] DriverFront4 = { "HPHh", "HHHh", "ESSE", "CCCc" };
        static readonly string[] DriverBack = { ".HPH.", "HHHHh", "RRRRR", "cCCCc" };
        static readonly string[] DriverSide = { "HHP.", "hHHH", "RSES", "cCCC" };

        static string[] PickDriver(int dir, int paneW) =>
            dir == 2 ? (paneW >= 5 ? DriverFront : DriverFront4) : dir == 6 ? (paneW >= 5 ? DriverBack : DriverSide) : DriverSide;

        static void DrawDriver(ShipModel m, Ctx r, PixelCanvas dst)
        {
            int S = r.S;
            // chiếu chỗ người lái lên vách ca-bin đang quay về phía người xem
            float sx = r.sa, sy = r.ca, t = float.MaxValue;
            if (sx > 0.01f) t = Mathf.Min(t, (m.wx1 - m.driver.x) / sx);
            if (sx < -0.01f) t = Mathf.Min(t, (m.wx0 - m.driver.x) / sx);
            if (sy > 0.01f) t = Mathf.Min(t, (m.wy1 - m.driver.y) / sy);
            if (sy < -0.01f) t = Mathf.Min(t, (m.wy0 - m.driver.y) / sy);
            float wx = m.driver.x + sx * t, wy = m.driver.y + sy * t;
            float ax = r.SX(wx, wy), ay = r.SY(wx, wy, (m.glass0 + m.glass1 + 1) / 2f);

            int best = -1; float bd = float.MaxValue;
            for (int i = 0; i < r.mark.Length; i++)
            {
                if (r.mark[i] != 1) continue;
                float ddx = i % S + 0.5f - ax, ddy = i / S + 0.5f - ay;
                float d = ddx * ddx + ddy * ddy * 0.25f;
                if (d < bd) { bd = d; best = i; }
            }
            if (best < 0) return;

            // loang ra cả ô kính chứa điểm đó
            var pane = new bool[S * S];
            var stack = new Stack<int>();
            stack.Push(best); pane[best] = true;
            int x0 = S, x1 = 0;
            while (stack.Count > 0)
            {
                int i = stack.Pop(), x = i % S, y = i / S;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
                for (int n = 0; n < 4; n++)
                {
                    int qx = x + (n == 0 ? 1 : n == 1 ? -1 : 0), qy = y + (n == 2 ? 1 : n == 3 ? -1 : 0);
                    if (qx < 0 || qy < 0 || qx >= S || qy >= S) continue;
                    int q = qy * S + qx;
                    if (pane[q] || r.mark[q] != 1) continue;
                    pane[q] = true; stack.Push(q);
                }
            }

            int pw = x1 - x0 + 1;
            bool left = r.dir >= 3 && r.dir <= 5;
            // thuyền phóng to: mỗi điểm của hình người là khối b×b px (nếu ô kính đủ rộng)
            int b = r.sc >= 1.25f ? 2 : 1;
            string[] fig = PickDriver(r.dir, pw / b);
            if (fig[0].Length * b > pw) { b = 1; fig = PickDriver(r.dir, pw); }
            int fw = fig[0].Length;
            // đứng lệch về phía mũi trong ô kính bên hông
            int fx0 = x0 + (pw - fw * b) / 2;
            for (int cix = 0; cix < fw * b; cix++)
            {
                int x = fx0 + cix, fc = cix / b;
                if (x < 0 || x >= S) continue;
                int top = -1;
                for (int y = 0; y < S; y++) if (pane[y * S + x]) { top = y; break; }
                if (top < 0) continue;
                for (int rp = 0; rp < fig.Length * b; rp++)
                {
                    int y = top + rp, row = rp / b;
                    if (y >= S || !pane[y * S + x]) continue;
                    char ch = fig[row][left ? fw - 1 - fc : fc];
                    Color32 col;
                    switch (ch)
                    {
                        case 'H': col = HAT; break;
                        case 'h': col = HAT_SH; break;
                        case 'P': col = HAT_HI; break;
                        case 'S': col = SKIN; break;
                        case 'E': col = EYE; break;
                        case 'R': col = HAIR; break;
                        case 'C': col = COAT; break;
                        case 'c': col = COAT_SH; break;
                        default: continue;
                    }
                    dst.Set(x, y, col);
                }
            }
        }

        // ---------------------------------------------------------------------
        //  Bọt nước ôm thân: ria mép rẽ nước ở mũi + bọt chân vịt sau đuôi
        // ---------------------------------------------------------------------
        const int WavePad = 12;
        static readonly Color32 FoamA = C(236, 244, 248), FoamB = C(160, 208, 228);

        static PixelCanvas ShipWave(ShipModel m, int dir, int tier, int frame, float sc)
        {
            var h = m.hull;
            int S = ShipPx(m.S, sc) + WavePadFor(sc) * 2;
            var c = new PixelCanvas(S, S);
            float ang = BoatAngle(dir) * Mathf.Deg2Rad, ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            float cx = S / 2f, cy = S / 2f + (3f + h.depth) * sc;   // mặt nước nằm thấp hơn boong `depth` px (đã phóng)
            float tip = h.halfL - h.depth * h.rake;
            float back = tier == 0 ? h.bowStart - 1f : h.bowStart - 9f, wMax = tier == 0 ? 2.4f : 4.4f;
            float wash = tier == 0 ? 4f : 9f;
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    // toạ độ mô hình (chia hệ số phóng); hạt bọt vẫn tính theo pixel màn hình nên mịn
                    float lx = (dx * ca + dy * sa) / sc, ly = (-dx * sa + dy * ca) / sc;
                    float n = Noise.Hash(x, y, 60 + frame * 7 + tier);
                    float dens = 0f;
                    if (lx > back && lx < tip + 2.5f)
                    {
                        float hh = h.HalfAt(Mathf.Min(lx, tip), -h.depth);
                        float d = lx > tip ? Mathf.Sqrt((lx - tip) * (lx - tip) + ly * ly) : Mathf.Abs(ly) - hh;
                        float w = Mathf.Lerp(1.3f, wMax, Mathf.Clamp01((tip - lx) / (tip - back)));
                        float fade = Mathf.Clamp01((lx - back) / 3f);
                        if (d > -0.5f && d <= w) dens = (1.15f - d / w) * fade;
                    }
                    else if (lx < -h.halfL + 1.5f && lx > -h.halfL - wash)
                    {
                        float u = (-h.halfL + 1.5f - lx) / (wash + 1.5f);
                        float hw = h.halfW * Mathf.Lerp(0.72f, 0.4f, u);
                        if (Mathf.Abs(ly) < hw) dens = (1f - u) * (1f - 0.5f * Mathf.Abs(ly) / hw);
                    }
                    if (dens <= 0f || n > dens) continue;
                    c.Set(x, y, n < dens * 0.55f ? FoamA : FoamB);
                }
            return c;
        }

        /// Cụm khói ống khói: 4 cỡ, loãng dần (lit).
        public static Sprite[] ShipSmoke()
        {
            var r = new Sprite[4];
            float[] rad = { 2.1f, 3.2f, 4.4f, 5.6f };
            float[] dens = { 1.3f, 1.1f, 0.82f, 0.5f };
            for (int i = 0; i < 4; i++)
            {
                int S = 13;
                var c = new PixelCanvas(S, S);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f;
                        // cụm khói lồi lõm: hai quả cầu lệch nhau
                        float d = Mathf.Min(Mathf.Sqrt(dx * dx + dy * dy) / rad[i],
                                            Mathf.Sqrt((dx - rad[i] * 0.5f) * (dx - rad[i] * 0.5f) + (dy + rad[i] * 0.35f) * (dy + rad[i] * 0.35f)) / (rad[i] * 0.7f));
                        if (d > 1f) continue;
                        if ((1.15f - d * d) * dens[i] < Noise.Bayer(x, y)) continue;
                        Color32 col = dx + dy * 1.4f < -rad[i] * 0.3f ? C(228, 230, 238) : dx + dy * 1.4f > rad[i] * 0.7f ? C(136, 138, 158) : C(186, 188, 204);
                        c.Set(x, y, col);
                    }
                r[i] = c.ToSprite(S / 2f, S / 2f);
            }
            return r;
        }

        /// Cầu ván bắc từ đầu bến ra mạn thuyền to (nhìn từ trên xuống): dài len px, pivot ở đầu phía bến (dưới).
        /// Hai bên có dây vịn căng giữa các cọc nhỏ.
        /// Cầu ván NẰM NGANG (thuyền neo dọc bên trái bến nhỏ): dài len px, pivot ở đầu phải (phía bến),
        /// nên các nấc dài dần trông như ván được đẩy từ bến ra mạn thuyền.
        public static Sprite GangplankH(int len)
        {
            const int H = 12;
            var c = new PixelCanvas(len, H);
            Color32 wood = C(184, 134, 86), woodLo = C(150, 106, 66), seam = C(108, 74, 46), edge = C(124, 86, 54);
            Color32 rope = C(220, 196, 146), ropeSh = C(160, 132, 92), post = C(96, 66, 42), postHi = C(140, 100, 64);
            for (int x = 0; x < len; x++)
            {
                for (int y = 3; y <= 8; y++)
                {
                    Color32 col = (x % 3 == 2) ? seam : (y == 3 || y == 8) ? edge : ((x / 3 + y) % 5 == 0 ? woodLo : wood);
                    if (y == 4 && x % 3 != 2) col = Lerp(col, C(240, 214, 170), 0.2f);            // mép xa bắt sáng
                    c.Set(x, y, col);
                }
                c.Set(x, 9, C(60, 44, 40, 160));                                                  // bóng ván đổ xuống nước
            }
            // dây vịn hai bên + cọc mỗi 7 px
            for (int side = 0; side < 2; side++)
            {
                int ry = side == 0 ? 1 : 10;
                for (int x = 1; x < len - 1; x++) c.Set(x, ry, side == 0 ? ropeSh : rope);
                for (int x = len - 2; x >= 1; x -= 7)
                {
                    c.Set(x, ry, postHi);
                    c.Set(x, ry + (side == 0 ? 1 : -1), post);
                }
            }
            c.Outline(C(26, 18, 22));
            return c.ToSprite(len, 6);
        }

        public static Sprite Gangplank(int len)
        {
            const int W = 13;
            var c = new PixelCanvas(W, len);
            Color32 wood = C(184, 134, 86), woodLo = C(150, 106, 66), seam = C(108, 74, 46), edge = C(124, 86, 54);
            Color32 rope = C(220, 196, 146), ropeSh = C(160, 132, 92), post = C(96, 66, 42), postHi = C(140, 100, 64);
            for (int y = 0; y < len; y++)
            {
                for (int x = 3; x <= 9; x++)
                {
                    Color32 col = (y % 3 == 2) ? seam : (x == 3 || x == 9) ? edge : ((y / 3 + x) % 5 == 0 ? woodLo : wood);
                    if (y % 3 == 0 && x > 3 && x < 9) col = Lerp(col, C(240, 214, 170), 0.18f);   // mép trên tấm ván bắt sáng
                    c.Set(x, y, col);
                }
                c.Set(10, y, C(60, 44, 40, 160));                                                 // bóng ván đổ sang phải
            }
            // dây vịn + cọc
            for (int side = 0; side < 2; side++)
            {
                int rx = side == 0 ? 1 : 11;
                for (int y = 1; y < len - 1; y++) c.Set(rx, y, side == 0 ? rope : ropeSh);
                for (int y = 1; y < len - 1; y += 7)
                {
                    c.Set(rx, y, postHi);
                    c.Set(rx + (side == 0 ? 1 : -1), y, post);
                }
                c.Set(rx, len - 2, postHi);
            }
            c.Outline(C(26, 18, 22));
            return c.ToSprite(W / 2f, len);
        }

        /// Mảng bọt trắng trên mặt nước: 4 cỡ, tan dần (lit).
        public static Sprite[] ShipFoam()
        {
            var r = new Sprite[4];
            float[] rx = { 2.4f, 3.6f, 4.8f, 6f };
            float[] dens = { 1.4f, 1.05f, 0.7f, 0.4f };
            for (int i = 0; i < 4; i++)
            {
                int W = 13, H = 9;
                var c = new PixelCanvas(W, H);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x + 0.5f - W / 2f) / rx[i], dy = (y + 0.5f - H / 2f) / (rx[i] * 0.6f);
                        float d = dx * dx + dy * dy;
                        if (d > 1f) continue;
                        float n = Noise.Hash(x, y, 50 + i);
                        if (n > (1.1f - d * 0.6f) * dens[i]) continue;
                        c.Set(x, y, n < 0.6f * dens[i] ? FoamA : FoamB);
                    }
                r[i] = c.ToSprite(W / 2f, H / 2f);
            }
            return r;
        }

        // ---------------------------------------------------------------------
        //  Gom sprite: trong lúc dựng cảnh thì vào atlas chung, còn thuyền mua sau thì gom riêng
        //  cả bộ vào MỘT texture (một lần tải lên GPU, các sprite vẫn vẽ gộp được với nhau).
        // ---------------------------------------------------------------------
        /// Chỉ công cụ Editor đặt: nhận tấm atlas tàu (texture đọc được, khung sprite, pivot 0..1) → trả sprite đã lưu thành asset.
        public static System.Func<Texture2D, Rect[], Vector2[], Sprite[]> ShipSheetBake;

        class SheetBuilder
        {
            struct Item { public PixelCanvas c; public float px, py; public System.Action<Sprite> set; }
            readonly List<Item> items = new List<Item>();

            public void Add(PixelCanvas c, float px, float py, System.Action<Sprite> set) =>
                items.Add(new Item { c = c, px = px, py = py, set = set });

            /// Cắt sát phần có màu (lớp đèn, bọt nước hầu hết trống) và dời pivot theo.
            public void AddCropped(PixelCanvas c, float px, float py, System.Action<Sprite> set)
            {
                int x0 = c.W, y0 = c.H, x1 = -1, y1 = -1;
                for (int y = 0; y < c.H; y++)
                    for (int x = 0; x < c.W; x++)
                        if (c.Opaque(x, y)) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
                if (x1 < 0) { Add(new PixelCanvas(1, 1), 0.5f, 0.5f, set); return; }
                var r = new PixelCanvas(x1 - x0 + 1, y1 - y0 + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) r.Set(x - x0, y - y0, c.Get(x, y));
                Add(r, px - x0, py - y0, set);
            }

            public void Build()
            {
                if (ShipSheetBake == null && (PixelCanvas.PreviewCapture != null || SpriteAtlas.Active))
                {
                    foreach (var it in items) it.set(it.c.ToSprite(it.px, it.py));
                    return;
                }
                const int W = 1024, Pad = 2;     // thuyền phóng to → tấm rộng hơn để chiều cao không vượt giới hạn texture của điện thoại
                var pos = new Vector2Int[items.Count];
                int sx = 0, sy = 0, shelf = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    int w = items[i].c.W + Pad, hh = items[i].c.H + Pad;
                    if (sx + w > W) { sx = 0; sy += shelf; shelf = 0; }
                    pos[i] = new Vector2Int(sx, sy);
                    sx += w;
                    if (hh > shelf) shelf = hh;
                }
                int H = sy + shelf;
                var buf = new Color32[W * H];
                for (int i = 0; i < items.Count; i++)
                {
                    var c = items[i].c;
                    for (int row = 0; row < c.H; row++)
                        System.Array.Copy(c.Px, row * c.W, buf, (pos[i].y + row) * W + pos[i].x, c.W);
                }
                if (ShipSheetBake != null)
                {
                    // Editor (BienDao/Dựng lại (đã chạy)/Xuất hình thuyền): ghi tấm atlas ra PNG, cắt thành sprite thật trong Assets
                    var bt = new Texture2D(W, H, TextureFormat.RGBA32, false);
                    bt.SetPixels32(buf);
                    bt.Apply(false, false);
                    var rects = new Rect[items.Count];
                    var pivots = new Vector2[items.Count];
                    for (int i = 0; i < items.Count; i++)
                    {
                        rects[i] = new Rect(pos[i].x, pos[i].y, items[i].c.W, items[i].c.H);
                        pivots[i] = new Vector2(items[i].px / items[i].c.W, (items[i].c.H - items[i].py) / items[i].c.H);
                    }
                    var baked = ShipSheetBake(bt, rects, pivots);
                    Object.DestroyImmediate(bt);
                    for (int i = 0; i < items.Count; i++) items[i].set(baked[i]);
                    return;
                }
                var tex = PixelCanvas.NewTexture(W, H);
                tex.name = "ShipSheet";
                tex.SetPixels32(buf);
                tex.Apply(false, true);
                for (int i = 0; i < items.Count; i++)
                {
                    var it = items[i];
                    var pivot = new Vector2(it.px / it.c.W, (it.c.H - it.py) / it.c.H);
                    it.set(Sprite.Create(tex, new Rect(pos[i].x, pos[i].y, it.c.W, it.c.H), pivot, BeachLayout.PPU, 0, SpriteMeshType.FullRect));
                }
            }
        }

        // =====================================================================
        //  CÁ MẬP
        // =====================================================================
        /// Bóng cá mập dưới nước nhìn từ trên xuống: [dir, frame] (frame: đuôi quẫy trái / phải).
        public static Sprite[,] SharkShadow()
        {
            var r = new Sprite[8, 2];
            for (int d = 0; d < 8; d++)
                for (int f = 0; f < 2; f++)
                {
                    float ang = BoatAngle(d) * Mathf.Deg2Rad;
                    float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                    var c = new PixelCanvas(56, 56);
                    float sway = f == 0 ? 0.35f : -0.35f;
                    for (int y = 0; y < 56; y++)
                        for (int x = 0; x < 56; x++)
                        {
                            float dx = x + 0.5f - 28, dy = y + 0.5f - 28;
                            float lx = dx * ca + dy * sa, ly = -dx * sa + dy * ca;
                            // đuôi quẫy: phần sau lệch ngang
                            if (lx < -6f) ly -= (lx + 6f) * sway * 0.35f;
                            float half = lx > 8f ? 5.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - (lx - 8f) * (lx - 8f) / 100f))
                                       : lx < -10f ? Mathf.Max(0f, 5.5f - (-10f - lx) * 0.55f) : 5.5f;
                            bool body = lx > -19f && lx < 18f && Mathf.Abs(ly) <= half;
                            bool tail = lx <= -17f && lx > -25f && Mathf.Abs(ly) < (-17f - lx) * 0.9f + 0.5f && Mathf.Abs(ly) > (-17f - lx) * 0.25f - 1f;
                            bool fins = lx > 0f && lx < 7f && Mathf.Abs(ly) > half - 0.5f && Mathf.Abs(ly) < half + (7f - lx) * 0.9f;
                            if (body || tail || fins) c.Set(x, y, C(8, 20, 38, 190));
                        }
                    r[d, f] = c.ToSprite(28, 28);
                }
            return r;
        }

        /// Vây lưng cá mập nhô khỏi mặt nước (lit), vây nghiêng về phía sau so với hướng bơi.
        public static Sprite SharkFin(bool facingRight)
        {
            var c = new PixelCanvas(13, 12);
            Color32 fin = C(96, 108, 124), finSh = C(62, 72, 88), hi = C(150, 162, 178), foam = C(220, 236, 240);
            for (int y = 0; y < 9; y++)
            {
                float t = y / 8f;                         // 0: đỉnh, 1: chân vây
                int left = Mathf.RoundToInt(Mathf.Lerp(7f, 2f, t)), right = Mathf.RoundToInt(Mathf.Lerp(8f, 9f, t * t));
                for (int x = left; x <= right; x++) c.Set(x, y + 1, x <= left + 1 ? hi : x >= right - 1 ? finSh : fin);
            }
            c.Rect(0, 10, 13, 1, foam);
            c.Set(1, 9, foam); c.Set(11, 9, foam);
            if (!facingRight) c.MirrorX();
            c.Outline(C(16, 18, 28));
            return c.ToSprite(6.5f, 10.5f);
        }

        /// Cá mập ngóc lên cắn: [0] vừa trồi lên, [1] há miệng to.
        public static Sprite[] SharkLunge()
        {
            var r = new Sprite[2];
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(34, 36);
                Color32 skin = C(110, 124, 140), skinSh = C(76, 88, 106), belly = C(224, 228, 228), mouth = C(120, 24, 36), tooth = C(246, 246, 236);
                int top = f == 0 ? 10 : 2;
                float open = f == 0 ? 2f : 6f;
                // thân đầu hình nón chĩa lên
                for (int y = top; y < 32; y++)
                {
                    float t = (y - top) / (float)(32 - top);
                    float half = Mathf.Lerp(3f, 11f, Mathf.Sqrt(t));
                    for (int x = Mathf.RoundToInt(17 - half); x <= Mathf.RoundToInt(17 + half); x++)
                    {
                        float u = (x - (17 - half)) / (2 * half);
                        Color32 col = u < 0.3f ? skin : u > 0.75f ? skinSh : Lerp(skin, belly, 0.55f);
                        c.Set(x, y, col);
                    }
                }
                // miệng há + hai hàm răng
                int my = top + 9;
                for (int y = 0; y < (int)open * 2; y++)
                {
                    float half = Mathf.Lerp(6.5f, 3f, Mathf.Abs(y - open) / open);
                    for (int x = Mathf.RoundToInt(17 - half); x <= Mathf.RoundToInt(17 + half); x++) c.Set(x, my + y, mouth);
                }
                for (int x = 12; x <= 22; x += 2) { c.Set(x, my, tooth); c.Set(x + 1, my + (int)open * 2 - 1, tooth); }
                // mắt
                c.Set(10, top + 6, C(16, 16, 22)); c.Set(24, top + 6, C(16, 16, 22));
                // nước bắn quanh chân
                Color32 foam = C(220, 238, 244), foam2 = C(150, 200, 220);
                for (int x = 2; x < 32; x++)
                {
                    int y = 32 + (int)(Mathf.Abs(Mathf.Sin(x * 0.9f)) * 2f);
                    c.Set(x, y, (x % 3 == 0) ? foam2 : foam);
                }
                c.Set(4, 29, foam); c.Set(29, 28, foam); c.Set(7, 26, foam2); c.Set(27, 25, foam2);
                c.Outline(C(14, 16, 26));
                r[f] = c.ToSprite(17, 33);
            }
            return r;
        }

        // =====================================================================
        //  ÔNG BÁN THUYỀN – mũ thuyền trưởng, áo sọc thuỷ thủ
        // =====================================================================
        public static Sprite[] BoatSeller()
        {
            return new[] { SellerFrame(0, false), SellerFrame(1, false), SellerFrame(0, true) };
        }

        static Sprite SellerFrame(int breath, bool blink)
        {
            var c = new PixelCanvas(16, 25);
            int y0 = 4 + breath;
            Color32 skin = C(220, 166, 120), skinSh = C(180, 126, 92), hair = C(40, 30, 32);
            Color32 capW = C(236, 236, 230), capSh = C(196, 198, 200), brim = C(30, 32, 44), badge = C(240, 200, 80);
            Color32 jacket = C(40, 56, 96), jacketSh = C(28, 38, 70), stripeA = C(236, 236, 232), stripeB = C(64, 96, 170);
            Color32 pants = C(46, 42, 54), boot = C(30, 24, 26), eye = C(26, 20, 24), gold = C(240, 200, 80);

            c.Rect(5, y0 + 15, 2, 21 - (y0 + 15), pants); c.Rect(9, y0 + 15, 2, 21 - (y0 + 15), pants);
            c.Rect(5, 21, 2, 1, boot); c.Rect(9, 21, 2, 1, boot);
            // áo khoác mở, bên trong áo sọc
            c.Rect(4, y0 + 9, 8, 6, jacket);
            c.Rect(10, y0 + 9, 2, 6, jacketSh);
            for (int y = y0 + 9; y < y0 + 14; y++) c.Rect(6, y, 4, 1, (y - y0) % 2 == 0 ? stripeA : stripeB);
            c.Set(5, y0 + 11, gold); c.Set(10, y0 + 11, gold);
            c.Rect(4, y0 + 14, 8, 1, jacketSh);
            // tay
            c.Rect(2, y0 + 9, 2, 4, jacket); c.Set(2, y0 + 10, jacketSh);
            c.Rect(12, y0 + 9, 2, 4, jacketSh);
            c.Rect(2, y0 + 13, 2, 1, skin); c.Rect(12, y0 + 13, 2, 1, skinSh);
            // mặt
            c.Rect(4, y0 + 5, 8, 3, skin);
            c.Rect(5, y0 + 8, 6, 1, skinSh);
            c.Set(4, y0 + 5, hair); c.Set(11, y0 + 5, hair);
            if (blink) { c.Set(6, y0 + 6, skinSh); c.Set(9, y0 + 6, skinSh); }
            else { c.Set(6, y0 + 6, eye); c.Set(9, y0 + 6, eye); }
            c.Rect(5, y0 + 7, 6, 1, hair);                    // ria mép đen rậm
            c.Set(5, y0 + 8, hair); c.Set(10, y0 + 8, hair);
            // mũ thuyền trưởng
            c.Rect(4, y0 + 1, 8, 3, capW);
            c.Rect(10, y0 + 1, 2, 3, capSh);
            c.Rect(5, y0, 6, 1, capW);
            c.Rect(3, y0 + 4, 10, 1, brim);
            c.Set(7, y0 + 2, badge); c.Set(8, y0 + 2, badge);
            c.Outline(C(24, 18, 28));
            return c.ToSprite(8, 23);
        }

        /// Icon thuyền vàng phát sáng nhảy trên đầu ông bán thuyền (unlit).
        public static Sprite BoatMark() => BoatMarkCanvas().ToSprite(9.5f, 16);

        /// Vẽ icon thuyền vàng vào một canvas khác (tiêu đề bảng).
        public static void BoatMarkInto(PixelCanvas dst, int x, int y) => Beach.Fishing.FishArt.Blit(dst, BoatMarkCanvas(), x, y);

        static PixelCanvas BoatMarkCanvas()
        {
            var c = new PixelCanvas(19, 17);
            Color32 g = C(255, 210, 60), hi = C(255, 248, 190), sh = C(214, 146, 26);
            // buồm
            c.Line(9, 2, 9, 10, sh);
            c.Poly(hi, new Vector2(10, 2), new Vector2(15, 9), new Vector2(10, 9));
            c.Poly(g, new Vector2(8, 3), new Vector2(4, 9), new Vector2(8, 9));
            // thân
            c.Rect(3, 10, 13, 2, g);
            c.Rect(4, 12, 11, 1, sh);
            c.Rect(3, 10, 13, 1, hi);
            c.Outline(C(120, 66, 10));
            c.Outline(C(255, 196, 60, 110));
            return c;
        }

        /// Icon trên đầu người chơi khi đứng trước ông bán thuyền: thuyền + đồng xu.
        public static Sprite BoatShopBadge(bool glow) => BadgeWith((c, ox, oy) =>
        {
            Color32 hull = C(52, 112, 214), hullD = C(36, 74, 160), cabin = C(184, 192, 206), coin = C(250, 200, 60);
            c.Rect(ox + 3, oy + 10, 11, 2, hull);
            c.Rect(ox + 4, oy + 12, 9, 1, hullD);
            c.Rect(ox + 5, oy + 6, 5, 4, cabin);
            c.Rect(ox + 6, oy + 7, 3, 1, C(40, 52, 72));
            c.Rect(ox + 7, oy + 3, 1, 3, C(46, 48, 58));
            c.Ellipse(ox + 13f, oy + 5f, 2.6f, 2.6f, coin);
            c.Set(ox + 12, oy + 4, C(255, 244, 170));
            for (int x = 2; x < 16; x++) c.Set(ox + x, oy + 14 + ((x / 2) % 2), C(110, 190, 230));
        }, glow);

        /// Icon cờ lê: thuyền đang hỏng, bấm để sửa.
        public static Sprite RepairBadge(bool glow) => BadgeWith((c, ox, oy) =>
        {
            Color32 m = C(200, 206, 220), md = C(140, 148, 166);
            c.Line(ox + 4, oy + 13, ox + 11, oy + 6, m);
            c.Line(ox + 5, oy + 13, ox + 12, oy + 6, md);
            c.Ellipse(ox + 12.5f, oy + 4.5f, 2.6f, 2.6f, m);
            c.Rect(ox + 12, oy + 3, 2, 2, C(36, 50, 90));
            c.Ellipse(ox + 4f, oy + 13f, 1.8f, 1.8f, m);
            c.Set(ox + 2, oy + 2, C(255, 120, 100)); c.Set(ox + 3, oy + 3, C(255, 120, 100));   // vết nứt đỏ
        }, glow);
    }
}
