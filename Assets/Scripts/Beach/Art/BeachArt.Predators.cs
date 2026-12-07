using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Thú săn mồi biển vẽ lại theo góc nhìn 3/4 NGHIÊNG (thấy sườn + một dải lưng), luôn quay mặt sang PHẢI (lật X khi cần):
    /// 0 cá mập thường · 1 đầu búa · 2 trắng lớn · 3 hải cẩu báo · 4 cá mập Greenland · 5 orca.
    /// Mỗi loài là một hàm "sơn" giải tích trong toạ độ thân (u: đuôi 0 → mũi L, v: xuống), lấy mẫu trực tiếp ở cỡ thật
    /// nên nghiêng (tilt = xô lệch dọc, vây vẫn dựng thẳng) hay ngóc lên cắn (xoay) đều giữ nét pixel, không xoay ảnh.
    /// Chưa nối vào gameplay – chỉ là bộ canvas để duyệt.
    /// </summary>
    public static partial class BeachArt
    {
        public const int PredKinds = 6;
        public const int PredSwimFrames = 4, PredSurfaceFrames = 2, PredBiteFrames = 2, PredBreachFrames = 4;
        public const int PredSheetSwim = 0, PredSheetSurface = 1, PredSheetBite = 2, PredSheetCarcass = 3, PredSheetBreach = 4;

        /// Chiều dài thân mũi→đuôi (px, cỡ game – không phóng lúc chạy).
        public static int PredLength(int kind) => PredArt.Len[PredArt.K(kind)];

        /// Bơi dưới nước, thấy cả thân, nhuộm màu nước. frame 0..3 = chu kỳ quẫy đuôi; tilt −1/0/+1 = chúc đầu lên/ngang/xuống màn hình; depth 0 nông → 1 sâu.
        public static PixelCanvas PredSwimCanvas(int kind, int frame, int tilt, float depth) => PredArt.Swim(PredArt.K(kind), frame, tilt, depth);

        /// Lướt sát mặt nước: vây lưng / lưng / đầu (hải cẩu) nhô lên đủ màu + bọt, phần chìm nhuộm nước. frame 0..1.
        public static PixelCanvas PredSurfaceCanvas(int kind, int frame, int tilt) => PredArt.Surface(PredArt.K(kind), frame, tilt);

        /// Chồm lên cắn: frame 0 ngóc lên ngậm miệng, 1 há to. tall 1 = chồm cao (thuyền nhỏ), 0.6 = thấp (thuyền máy lớn).
        public static PixelCanvas PredBiteCanvas(int kind, int frame, float tall) => PredArt.Bite(PredArt.K(kind), frame, tall);

        /// Xác nổi ngửa bụng trên mặt nước (đủ màu, mắt chữ X).
        public static PixelCanvas PredCarcassCanvas(int kind, int tilt) => PredArt.Carcass(PredArt.K(kind), tilt);

        /// Orca nhảy vọt, 4 khung: lao lên · bay · chúi mũi · đập nước tung cột bọt.
        public static PixelCanvas PredBreachCanvas(int frame) => PredArt.Breach(frame);

        /// Pivot (px, x từ trái, y từ TRÊN) = tâm thân tại mặt nước. sheet: 0 bơi, 1 nổi, 2 cắn, 3 xác, 4 nhảy vọt (bỏ qua kind).
        public static Vector2 PredPivot(int kind, int sheet) => PredArt.Pivot(PredArt.K(kind), sheet);

        /// Kích thước canvas (cố định theo loài + sheet).
        public static Vector2Int PredCanvasSize(int kind, int sheet) => PredArt.Size(PredArt.K(kind), sheet);

        /// Điểm trên sống lưng (hoặc giữa bụng nếu là xác) tại t = 0 đuôi … 1 mũi, theo px canvas của sheet bơi/nổi/xác (cùng cỡ, cùng pivot).
        /// Dùng để cắm lao: t ≈ 0.45–0.7 là vùng lưng dày nhất.
        public static Vector2 PredBackPoint(int kind, int tilt, float t, bool carcass = false) => PredArt.BackPoint(PredArt.K(kind), tilt, t, carcass);

        static class PredArt
        {
            const int Reef = 0, Hammer = 1, White = 2, Seal = 3, Greenland = 4, Orca = 5;
            public static readonly int[] Len = { 34, 40, 50, 35, 64, 81 };
            public static int K(int kind) => Mathf.Clamp(kind, 0, 5);

            // canvas bơi / nổi / xác (dùng chung): rộng, cao, pivot y (pivot x = W/2)
            static readonly int[] SwW = { 42, 48, 58, 46, 72, 90 };
            static readonly int[] SwH = { 40, 46, 56, 36, 58, 78 };
            static readonly int[] SwPy = { 20, 23, 28, 17, 26, 42 };
            // canvas cắn
            static readonly int[] BiW = { 44, 50, 62, 44, 76, 96 };
            static readonly int[] BiH = { 38, 44, 54, 38, 62, 84 };
            static readonly int[] BiPx = { 19, 22, 27, 19, 33, 42 };
            static readonly int[] BiPy = { 27, 31, 38, 27, 44, 60 };
            static readonly float[] BiFrac = { 0.5f, 0.5f, 0.5f, 0.56f, 0.46f, 0.47f };
            public const int BrW = 128, BrH = 104, BrPx = 64, BrPy = 90;

            const float TiltSin = 0.40f, TiltCos = 0.92f;
            static readonly Color32 Zero = C(0, 0, 0, 0);
            static readonly Color32 WaterBeach = C(24, 110, 130), WaterIce = C(20, 62, 96);
            static readonly Color32 Foam = C(236, 247, 251), Foam2 = C(170, 214, 232);
            static readonly Color32 MouthRed = C(132, 30, 44), Throat = C(74, 14, 28), Gum = C(184, 70, 84), Tooth = C(248, 248, 238);

            public static Vector2 Pivot(int kind, int sheet) =>
                sheet == 4 ? new Vector2(BrPx, BrPy) : sheet == 2 ? new Vector2(BiPx[kind], BiPy[kind]) : new Vector2(SwW[kind] / 2f, SwPy[kind]);

            public static Vector2Int Size(int kind, int sheet) =>
                sheet == 4 ? new Vector2Int(BrW, BrH) : sheet == 2 ? new Vector2Int(BiW[kind], BiH[kind]) : new Vector2Int(SwW[kind], SwH[kind]);

            // =====================================================================
            //  MÔ TẢ LOÀI
            // =====================================================================
            sealed class Fin
            {
                public int part;                 // 2 vây lưng chính · 3 vây khác · 4 đuôi
                public bool over;                // vẽ đè lên thân (vây gần người xem / vây lưng)
                public Vector2 F, B, T, swing;   // gốc trước, gốc sau, chóp; biên độ vẫy của chóp
                public float bulge, conc, tipAt = 2f, swingPhase, pad;   // pad > 0: chân chèo dạng mái chèo đầu tròn, bán kính pad ở chóp
                public Color32 col, colFlip, tipCol;
            }

            sealed class Def
            {
                public int kind, L;
                public float[] top, bot, mid;    // khoá (u, giá trị): nửa cao trên / dưới trục, độ lệch trục
                public float noseU, noseR, nosePow, tailU, ridge;
                public readonly List<Fin> fins = new List<Fin>();
                public Vector2 hinge, eye;
                public float jawUp, jawDn, jawR, mouthEnd, toothBand, toothStep = 3f, throatR;
                public float beatAmp, beatFrom;
                public Color32 back, flank, belly, ink;
            }

            struct Pose
            {
                public float phase, amp, mouth, archU, archHead, archTail;
                public bool flip, dead;
            }

            struct Place { public float ax, ay, ua, m00, m01, m10, m11, i00, i01, i10, i11; }

            static Place Shear(float ax, float ay, float ua, int tilt)
            {
                float kx = tilt == 0 ? 1f : TiltCos, sh = tilt * TiltSin;
                return new Place { ax = ax, ay = ay, ua = ua, m00 = kx, m01 = 0f, m10 = sh, m11 = 1f, i00 = 1f / kx, i01 = 0f, i10 = -sh / kx, i11 = 1f };
            }

            /// Xoay cứng: deg > 0 = ngóc mũi lên.
            static Place Rot(float ax, float ay, float ua, float deg)
            {
                float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                return new Place { ax = ax, ay = ay, ua = ua, m00 = c, m01 = s, m10 = -s, m11 = c, i00 = c, i01 = -s, i10 = s, i11 = c };
            }

            static float Key(float[] k, float x)
            {
                int n = k.Length / 2;
                if (x <= k[0]) return k[1];
                if (x >= k[2 * n - 2]) return k[2 * n - 1];
                int i = 0;
                while (i < n - 2 && x > k[2 * i + 2]) i++;
                float x0 = k[2 * i], y0 = k[2 * i + 1], x1 = k[2 * i + 2], y1 = k[2 * i + 3];
                float m0 = i > 0 ? (y1 - k[2 * i - 1]) / (x1 - k[2 * i - 2]) : (y1 - y0) / (x1 - x0);
                float m1 = i < n - 2 ? (k[2 * i + 5] - y0) / (k[2 * i + 4] - x0) : (y1 - y0) / (x1 - x0);
                float h = x1 - x0, t = (x - x0) / h, t2 = t * t, t3 = t2 * t;
                return (2 * t3 - 3 * t2 + 1) * y0 + (t3 - 2 * t2 + t) * h * m0 + (-2 * t3 + 3 * t2) * y1 + (t3 - t2) * h * m1;
            }

            static float NoseK(Def d, float u)
            {
                float r = (d.noseU - u) / d.noseR;
                if (r >= 1f) return 1f;
                if (r <= 0f) return 0f;
                return Mathf.Pow(1f - (1f - r) * (1f - r), d.nosePow);
            }

            static float Top(Def d, float u) => Key(d.top, u) * NoseK(d, u);
            static float Bot(Def d, float u) => Key(d.bot, u) * NoseK(d, u);
            static float Mid(Def d, float u) => d.mid == null ? 0f : Key(d.mid, u);
            static float RidgeIn(Def d, float depth) => Mathf.Min(d.ridge, depth * 0.24f);
            static float TopV(Def d, float u) => Mid(d, u) - Top(d, u);
            static float BotV(Def d, float u) => Mid(d, u) + Bot(d, u);
            static float RidgeV(Def d, float u) { float t = Top(d, u), b = Bot(d, u); return Mid(d, u) - t + RidgeIn(d, t + b); }

            static Fin AddFin(Def d, int part, bool over, float fx, float fy, float bx, float by, float tx, float ty, float bulge, float conc, Color32 col)
            {
                var f = new Fin { part = part, over = over, F = new Vector2(fx, fy), B = new Vector2(bx, by), T = new Vector2(tx, ty), bulge = bulge, conc = conc, col = col, colFlip = col, tipCol = col };
                d.fins.Add(f);
                return f;
            }

            /// Vây lưng: gốc nằm trên sống lưng (lùi vào trong viền trên → thấy được dải lưng phía xa).
            static Fin AddDorsal(Def d, int part, float uF, float uB, float uT, float height, float bulge, float conc, Color32 col) =>
                AddFin(d, part, true, uF, RidgeV(d, uF), uB, RidgeV(d, uB), uT, TopV(d, uT) - height, bulge, conc, col);

            static readonly Def[] defs = new Def[6];

            static Def D(int kind)
            {
                if (defs[kind] != null) return defs[kind];
                var d = new Def { kind = kind, L = Len[kind], noseU = Len[kind] };
                Color32 blackTip = C(26, 28, 38);
                Fin f;
                switch (kind)
                {
                    case Reef:
                        d.back = C(98, 112, 130); d.flank = C(142, 154, 168); d.belly = C(234, 236, 234); d.ink = C(18, 24, 40);
                        d.top = new[] { 7f, 1.1f, 13f, 2.2f, 20f, 3.4f, 26f, 3.3f, 30f, 2.6f, 34f, 1.5f };
                        d.bot = new[] { 7f, 0.9f, 13f, 2.0f, 20f, 3.1f, 26f, 3.0f, 30f, 2.2f, 34f, 1.0f };
                        d.noseR = 3f; d.nosePow = 0.7f; d.tailU = 6.5f; d.ridge = 1f;
                        f = AddFin(d, 3, true, 25.8f, 1.2f, 21.6f, 2.4f, 18.2f, 9f, 0.1f, 0.08f, Mul(d.back, 0.96f)); f.colFlip = d.belly; f.tipCol = blackTip; f.tipAt = 0.7f;
                        f = AddDorsal(d, 2, 22.8f, 17.2f, 16f, 6.4f, 0.12f, 0.16f, Mul(d.back, 0.94f)); f.tipCol = blackTip; f.tipAt = 0.6f;
                        f = AddDorsal(d, 3, 12.6f, 10.2f, 9.2f, 2.4f, 0.1f, 0.1f, Mul(d.back, 0.94f)); f.tipCol = blackTip; f.tipAt = 0.55f;
                        AddFin(d, 3, false, 15.2f, BotV(d, 15.2f) - 0.6f, 12.6f, BotV(d, 12.6f) - 0.6f, 11.2f, BotV(d, 11.2f) + 2.6f, 0.1f, 0.05f, d.flank);
                        f = AddFin(d, 4, false, 8.6f, -1.3f, 5.6f, 0.9f, 0.2f, -8.8f, 0.1f, 0.26f, d.back); f.tipCol = blackTip; f.tipAt = 0.78f;
                        f = AddFin(d, 4, false, 8.6f, 1.1f, 5.8f, -0.7f, 2.4f, 6f, 0.1f, 0.16f, d.back); f.tipCol = blackTip; f.tipAt = 0.62f;
                        d.hinge = new Vector2(27.6f, 1.1f); d.mouthEnd = 32.4f; d.jawUp = 0.36f; d.jawDn = 0.7f; d.jawR = 7.4f; d.toothBand = 0.6f; d.throatR = 3f;
                        d.eye = new Vector2(30.3f, -0.6f); d.beatAmp = 2.6f; d.beatFrom = 20f;
                        break;
                    case Hammer:
                        d.back = C(124, 114, 94); d.flank = C(160, 150, 128); d.belly = C(232, 228, 214); d.ink = C(30, 24, 28);
                        d.top = new[] { 9f, 1.2f, 16f, 2.5f, 24f, 3.8f, 30f, 3.6f, 35f, 2.8f, 40f, 2.4f };
                        d.bot = new[] { 9f, 1.0f, 16f, 2.2f, 24f, 3.3f, 30f, 3.2f, 35f, 2.4f, 40f, 2.0f };
                        d.noseU = 38.4f; d.noseR = 2.4f; d.nosePow = 0.5f; d.tailU = 8.5f; d.ridge = 1f;
                        f = AddFin(d, 3, true, 31f, 1.4f, 26.8f, 2.6f, 23.2f, 9.6f, 0.1f, 0.1f, Mul(d.back, 0.96f)); f.colFlip = d.belly;
                        AddDorsal(d, 2, 28f, 22.2f, 20.8f, 9.6f, 0.1f, 0.2f, Mul(d.back, 0.92f));
                        AddDorsal(d, 3, 13.8f, 11.4f, 10.2f, 2.4f, 0.1f, 0.1f, Mul(d.back, 0.92f));
                        AddFin(d, 3, false, 18.2f, BotV(d, 18.2f) - 0.6f, 15.4f, BotV(d, 15.4f) - 0.6f, 14f, BotV(d, 14f) + 2.8f, 0.1f, 0.05f, d.flank);
                        AddFin(d, 4, false, 10.6f, -1.4f, 7.6f, 0.9f, 0.2f, -10.6f, 0.08f, 0.28f, d.back);
                        AddFin(d, 4, false, 10.6f, 1.2f, 7.8f, -0.7f, 4.2f, 6f, 0.1f, 0.16f, d.back);
                        d.hinge = new Vector2(33.3f, 2.0f); d.mouthEnd = 36f; d.jawUp = 0f; d.jawDn = 0f; d.jawR = 6f; d.toothBand = 0.7f; d.throatR = 3f;
                        d.eye = new Vector2(38.4f, 5.2f); d.beatAmp = 3.2f; d.beatFrom = 24f;
                        break;
                    case White:
                        d.back = C(72, 82, 100); d.flank = C(102, 114, 132); d.belly = C(240, 240, 236); d.ink = C(16, 20, 34);
                        d.top = new[] { 10f, 1.5f, 18f, 3.4f, 28f, 5.7f, 36f, 5.7f, 42f, 4.5f, 47f, 3.1f, 50f, 2.0f };
                        d.bot = new[] { 10f, 1.4f, 18f, 3.2f, 28f, 5.4f, 36f, 5.4f, 42f, 4.2f, 47f, 2.7f, 50f, 1.4f };
                        d.noseR = 3.4f; d.nosePow = 0.7f; d.tailU = 9.5f; d.ridge = 1.5f;
                        f = AddFin(d, 3, true, 37.6f, 2.0f, 30.8f, 3.6f, 26.4f, 14f, 0.1f, 0.1f, Mul(d.back, 0.98f)); f.colFlip = d.belly; f.tipCol = C(40, 46, 60); f.tipAt = 0.78f;
                        AddDorsal(d, 2, 33.6f, 25.4f, 24.2f, 9.8f, 0.1f, 0.14f, Mul(d.back, 0.92f));
                        AddDorsal(d, 3, 16.4f, 14.2f, 13.4f, 1.8f, 0.1f, 0.05f, Mul(d.back, 0.92f));
                        AddFin(d, 3, false, 21.2f, BotV(d, 21.2f) - 0.8f, 18f, BotV(d, 18f) - 0.8f, 16.6f, BotV(d, 16.6f) + 3f, 0.1f, 0.05f, d.belly);
                        AddFin(d, 4, false, 12.2f, -1.9f, 8.2f, 0.9f, 0.3f, -12f, 0.1f, 0.24f, d.back);
                        AddFin(d, 4, false, 12.2f, 1.8f, 8.2f, -0.9f, 1.2f, 10.2f, 0.1f, 0.24f, d.back);
                        d.hinge = new Vector2(39.6f, 2.3f); d.mouthEnd = 47.8f; d.jawUp = 0.4f; d.jawDn = 0.72f; d.jawR = 11.5f; d.toothBand = 0.8f; d.throatR = 4.8f;
                        d.eye = new Vector2(45.2f, -0.9f); d.beatAmp = 3.4f; d.beatFrom = 30f;
                        break;
                    case Seal:
                        d.back = C(84, 94, 118); d.flank = C(150, 160, 178); d.belly = C(234, 236, 240); d.ink = C(14, 18, 34);
                        // đầu to kiểu bò sát · cổ thắt · vai phình · thân thoi thuôn dần về hông
                        d.top = new[] { 6f, 0.9f, 10f, 1.9f, 15f, 3.3f, 20f, 4.3f, 24.3f, 2.8f, 27f, 3.4f, 30f, 3.9f, 33f, 3.0f, 35f, 2.4f };
                        d.bot = new[] { 6f, 0.8f, 10f, 1.8f, 15f, 3.2f, 20f, 4.3f, 24.3f, 2.6f, 27f, 3.0f, 30f, 3.3f, 33f, 2.6f, 35f, 2.0f };
                        d.mid = new[] { 0f, 1.2f, 7f, 0.5f, 14f, 0.8f, 20f, 1.0f, 25f, 0f, 30f, -1.3f, 35f, -1.5f };
                        d.noseR = 2.2f; d.nosePow = 0.5f; d.tailU = 6f; d.ridge = 1f;
                        // chân chèo trước (phía gần): mái chèo dài đầu tròn, chĩa chéo ra khỏi thân
                        f = AddFin(d, 3, true, 23.2f, 3.2f, 19.8f, 4.6f, 13.6f, 10.6f, 0f, 0f, Mul(d.back, 0.8f)); f.pad = 1.5f; f.colFlip = Mul(d.flank, 0.86f); f.swing = new Vector2(2f, -1.6f); f.swingPhase = 0.8f;
                        // đôi chân chèo sau: hai mái chèo duỗi thẳng ra sau, xoè nhẹ hình quạt, đầu tròn (không chẻ nhọn như đuôi cá)
                        f = AddFin(d, 4, false, 7.6f, -0.4f, 7.6f, 0.9f, 1.4f, -1.5f, 0f, 0f, Mul(d.back, 0.92f)); f.pad = 1.5f; f.swing = new Vector2(0f, -1.1f);
                        f = AddFin(d, 4, false, 7.6f, 0.5f, 7.6f, 1.8f, 1.2f, 3.5f, 0f, 0f, Mul(d.back, 0.78f)); f.pad = 1.6f; f.swing = new Vector2(0f, 1.1f);
                        d.hinge = new Vector2(28.4f, -0.4f); d.mouthEnd = 34.8f; d.jawUp = 0.46f; d.jawDn = 0.66f; d.jawR = 7.6f; d.toothBand = 0.6f; d.throatR = 3.6f;
                        d.eye = new Vector2(31.2f, -2.9f); d.beatAmp = 2.0f; d.beatFrom = 20f;
                        break;
                    case Greenland:
                        d.back = C(84, 72, 66); d.flank = C(122, 106, 92); d.belly = C(162, 148, 130); d.ink = C(18, 14, 20);
                        // thân trụ nặng nề, mõm tù tròn, vây lưng bé tí lùi hẳn về sau, không vây hậu môn, thuỳ đuôi dưới yếu
                        d.top = new[] { 11f, 1.9f, 18f, 3.6f, 28f, 6.2f, 40f, 7.2f, 52f, 7.2f, 59f, 6.6f, 64f, 5.8f };
                        d.bot = new[] { 11f, 1.7f, 18f, 3.4f, 28f, 6.4f, 40f, 7.4f, 52f, 7.2f, 59f, 6.2f, 64f, 5.0f };
                        d.noseR = 5f; d.nosePow = 0.45f; d.tailU = 10.5f; d.ridge = 2f;
                        f = AddFin(d, 3, true, 49.6f, 3.4f, 44.4f, 4.8f, 40.4f, 11.6f, 0.24f, -0.08f, Mul(d.back, 0.86f)); f.colFlip = d.flank;
                        AddDorsal(d, 2, 35.5f, 30f, 29.2f, 2.8f, 0.18f, 0.02f, Mul(d.back, 0.82f));
                        AddDorsal(d, 3, 21.6f, 18f, 17.4f, 2.2f, 0.18f, 0.02f, Mul(d.back, 0.82f));
                        AddFin(d, 3, false, 26f, BotV(d, 26f) - 0.8f, 22.4f, BotV(d, 22.4f) - 0.8f, 20.6f, BotV(d, 20.6f) + 2.6f, 0.15f, 0f, Mul(d.flank, 0.9f));
                        AddFin(d, 4, false, 13.4f, -2.1f, 8.8f, 1.2f, 0.4f, -10.2f, 0.16f, 0.16f, Mul(d.back, 0.9f));
                        AddFin(d, 4, false, 13.4f, 1.9f, 10.2f, -0.8f, 6.6f, 5.2f, 0.18f, 0.04f, Mul(d.back, 0.9f));
                        d.hinge = new Vector2(55.6f, 2.8f); d.mouthEnd = 61.8f; d.jawUp = 0.3f; d.jawDn = 0.6f; d.jawR = 10.5f; d.toothBand = 0.8f; d.throatR = 4.2f;
                        d.eye = new Vector2(59.4f, -1.2f); d.beatAmp = 3.0f; d.beatFrom = 36f;
                        break;
                    default:
                        d.back = C(20, 22, 30); d.flank = C(20, 22, 30); d.belly = C(238, 242, 248); d.ink = C(8, 9, 16);
                        d.top = new[] { 12f, 2.0f, 20f, 4.0f, 32f, 8.2f, 46f, 10.6f, 58f, 10.4f, 68f, 9.0f, 75f, 7.4f, 81f, 5.8f };
                        d.bot = new[] { 12f, 1.8f, 20f, 3.8f, 32f, 7.6f, 46f, 9.8f, 58f, 9.8f, 68f, 8.4f, 75f, 6.4f, 81f, 4.2f };
                        d.mid = new[] { 0f, 0f, 60f, 0f, 81f, 1.3f };
                        d.noseR = 6f; d.nosePow = 0.5f; d.tailU = 11.5f; d.ridge = 2.4f;
                        f = AddFin(d, 3, true, 63f, 5f, 54.4f, 7.6f, 48.6f, 18.6f, 0.3f, -0.3f, C(18, 20, 28));
                        AddDorsal(d, 2, 52.5f, 41f, 43.6f, 20.5f, 0.07f, 0.1f, C(18, 20, 28));
                        f = AddFin(d, 4, false, 15f, -2f, 10f, 0.9f, 0.8f, -9.6f, 0.16f, 0.22f, C(18, 20, 28)); f.swing = new Vector2(0f, 1.2f);
                        f = AddFin(d, 4, false, 15f, 2f, 10f, -0.9f, 0.3f, 11.6f, 0.16f, 0.22f, C(22, 24, 34)); f.colFlip = C(214, 220, 230); f.swing = new Vector2(0f, -1.4f);
                        d.hinge = new Vector2(68.4f, 3.6f); d.mouthEnd = 80.4f; d.jawUp = 0.26f; d.jawDn = 0.56f; d.jawR = 15f; d.toothBand = 0.9f; d.toothStep = 3f; d.throatR = 7.5f;
                        d.eye = new Vector2(70.6f, 0.2f); d.beatAmp = 4.2f; d.beatFrom = 44f;
                        break;
                }
                defs[kind] = d;
                return d;
            }

            // =====================================================================
            //  HÌNH HỌC
            // =====================================================================
            /// Vây = tam giác (F, B, T) có mép trước lồi (bulge) và mép sau lõm (conc). s: 0 mép trước → 1 mép sau; t: 0 gốc → 1 chóp.
            static bool FinHit(Fin f, float u, float v, in Pose p, out float s, out float t)
            {
                s = 0f; t = 0f;
                Vector2 T = f.T, B = f.B;
                if (!p.dead && (f.swing.x != 0f || f.swing.y != 0f)) T += f.swing * (Mathf.Sin(p.phase + f.swingPhase) * p.amp);
                if (p.flip && f.over && f.part == 3)
                {
                    // xác ngửa bụng: vây ngực rũ xuống vắt ngang sườn (không dựng lên trời như vây lưng)
                    T = new Vector2(T.x, f.F.y - (T.y - f.F.y) * 0.8f); B = new Vector2(B.x, f.F.y - (B.y - f.F.y));
                }
                if (f.pad > 0f)
                {
                    float mx = (f.F.x + B.x) * 0.5f, my = (f.F.y + B.y) * 0.5f, ax = T.x - mx, ay = T.y - my, len = Mathf.Sqrt(ax * ax + ay * ay);
                    float r0 = 0.5f * Mathf.Sqrt((B.x - f.F.x) * (B.x - f.F.x) + (B.y - f.F.y) * (B.y - f.F.y));
                    float qx = u - mx, qy = v - my, al = (qx * ax + qy * ay) / len, side = (qx * ay - qy * ax) / len;
                    if (al < 0f) return false;
                    t = Mathf.Min(1f, al / len);
                    float rad = Mathf.Lerp(r0, f.pad, Mathf.Sqrt(t));
                    if (al > len) { float over = al - len; if (over * over + side * side > f.pad * f.pad) return false; }
                    else if (Mathf.Abs(side) > rad) return false;
                    s = Mathf.Clamp01(0.5f + side / (2f * rad));
                    return true;
                }
                float ex = B.x - f.F.x, ey = B.y - f.F.y, gx = T.x - f.F.x, gy = T.y - f.F.y;
                float det = ex * gy - ey * gx;
                if (Mathf.Abs(det) < 1e-4f) return false;
                float px = u - f.F.x, py = v - f.F.y;
                float a = (px * gy - py * gx) / det;
                t = (ex * py - ey * px) / det;
                if (t < 0f || t > 1f) return false;
                float k = 4f * t * (1f - t);
                float lead = -f.bulge * k, trail = (1f - t) - f.conc * k;
                if (a < lead || a > trail) return false;
                s = (a - lead) / Mathf.Max(0.001f, trail - lead);
                return true;
            }

            static float Bend(Def d, float u, in Pose p)
            {
                float b = 0f;
                if (p.amp != 0f)
                {
                    float w = Mathf.Clamp01((d.beatFrom - u) / d.beatFrom);
                    b += d.beatAmp * p.amp * w * w * Mathf.Sin(p.phase - 1.7f * w);
                    float hw = Mathf.Clamp01((u - d.beatFrom) / (d.L - d.beatFrom));
                    b -= 0.2f * d.beatAmp * p.amp * hw * hw * Mathf.Sin(p.phase);
                    if (d.kind == Seal) b += 0.95f * p.amp * Mathf.Sin(p.phase + u * 0.26f);          // thân uốn lượn như rắn
                }
                float x = u - p.archU;
                b += (x > 0f ? p.archHead : p.archTail) * x * x / d.L;
                return b;
            }

            static float JawG(float phi) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.2f, 2.6f, phi));
            static float JawFade(Def d, float r) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(d.jawR, d.jawR * 1.5f, r));

            /// Ngược của phép há hàm (xoay quanh khớp hàm theo góc cực). Trả true nếu rơi vào khe miệng đang mở.
            static bool JawInv(Def d, in Pose p, ref float u, ref float v, out float r)
            {
                float du = u - d.hinge.x, dv = v - d.hinge.y;
                r = Mathf.Sqrt(du * du + dv * dv);
                if (r < 0.01f) return false;
                float k = p.mouth * JawFade(d, r);
                if (k <= 0.001f) return false;
                float a1 = d.jawUp * k, a2 = d.jawDn * k, phi = Mathf.Atan2(-dv, du), pc;
                if (phi >= a1)
                {
                    pc = phi - a1;
                    for (int i = 0; i < 7; i++) pc = phi - a1 * JawG(pc);
                    if (pc < 0f) pc = 0f;
                }
                else if (phi <= -a2)
                {
                    pc = phi + a2;
                    for (int i = 0; i < 7; i++) pc = phi + a2 * JawG(-pc);
                    if (pc > 0f) pc = 0f;
                }
                else return true;
                u = d.hinge.x + r * Mathf.Cos(pc); v = d.hinge.y - r * Mathf.Sin(pc);
                return false;
            }

            static void JawFwd(Def d, in Pose p, ref float u, ref float v)
            {
                float du = u - d.hinge.x, dv = v - d.hinge.y, r = Mathf.Sqrt(du * du + dv * dv);
                if (r < 0.01f) return;
                float k = p.mouth * JawFade(d, r);
                float pc = Mathf.Atan2(-dv, du);
                float po = pc >= 0f ? pc + d.jawUp * k * JawG(pc) : pc - d.jawDn * k * JawG(-pc);
                u = d.hinge.x + r * Mathf.Cos(po); v = d.hinge.y - r * Mathf.Sin(po);
            }

            static Vector2 Fwd(Def d, Place pl, in Pose p, float u, float v)
            {
                if (p.mouth > 0.01f) JawFwd(d, p, ref u, ref v);
                v += Bend(d, u, p);
                if (p.flip) v = -v;
                float du = u - pl.ua;
                return new Vector2(pl.ax + pl.m00 * du + pl.m01 * v, pl.ay + pl.m10 * du + pl.m11 * v);
            }

            // =====================================================================
            //  SƠN
            // =====================================================================
            static Color32 Tone(Color32 c, int tone)
            {
                switch (tone)
                {
                    case 0: { var s = Lerp(Mul(c, 0.72f), C(18, 24, 62), 0.16f); s.a = c.a; return s; }
                    case 2: return Lerp(c, C(206, 224, 255), 0.15f);
                    case 3: return Lerp(c, C(228, 240, 255), 0.36f);
                    default: return c;
                }
            }

            static Color32 FinColor(Fin f, float s, float t, in Pose p)
            {
                Color32 c = p.flip ? f.colFlip : f.col;
                if (t > f.tipAt) c = f.tipCol;
                int tone = s > 0.72f ? 2 : s < 0.2f ? 0 : 1;
                if (f.part == 2 && t < 0.1f) tone = 0;
                return Tone(c, tone);
            }

            static Color32 Paint(Def d, float u, float v, in Pose p, out int part, out float hgt)
            {
                part = 0; hgt = 0f;
                float s, t;
                for (int i = 0; i < d.fins.Count; i++)
                {
                    var f = d.fins[i];
                    if (f.over && FinHit(f, u, v, p, out s, out t)) { part = f.part; hgt = t * (f.F.y - f.T.y); return FinColor(f, s, t, p); }
                }
                if (d.kind == Hammer)
                {
                    var hc = HammerHead(d, u, v, p);
                    if (hc.a != 0) { part = 1; return hc; }
                    if (p.mouth > 0.3f)
                    {
                        // hàm dưới trễ xuống (đầu búa không xoay hàm trên để khỏi xé cánh búa)
                        float jx = (u - 33.4f) / 2.9f, jy = (v - 4.0f) / 2.5f, jr = jx * jx + jy * jy;
                        if (jr < 1f)
                        {
                            part = 5;
                            if (jr > 0.62f && jy > -0.2f) { part = 1; return Tone(d.belly, jy > 0.5f ? 0 : 1); }
                            if (jy < -0.25f || jr > 0.4f) return (Mathf.FloorToInt(u * 1.01f) & 1) == 0 ? Tooth : Gum;
                            return jr < 0.16f ? Throat : MouthRed;
                        }
                    }
                }
                if (u >= d.tailU && u <= d.noseU)
                {
                    float mid = Mid(d, u), top = Top(d, u), bot = Bot(d, u);
                    if (top + bot > 0.35f && v >= mid - top && v <= mid + bot) { part = 1; return BodyColor(d, u, v, mid, top, bot, p); }
                }
                for (int i = 0; i < d.fins.Count; i++)
                {
                    var f = d.fins[i];
                    if (!f.over && FinHit(f, u, v, p, out s, out t)) { part = f.part; hgt = t * (f.F.y - f.T.y); return FinColor(f, s, t, p); }
                }
                return Zero;
            }

            /// Đầu búa: tấm ngang dẹt nhìn chếch từ trên → một thanh dọc trước mũi, cánh gần dài hơn (phối cảnh), mắt ở mút cánh.
            static Color32 HammerHead(Def d, float u, float v, in Pose p)
            {
                float vv = v - 0.4f;
                float half = vv > 0f ? 6.6f : 5.6f, a = vv / half;
                if (Mathf.Abs(a) >= 1f) return Zero;
                float front = 40f - 1.7f * a * a - 0.45f * Mathf.Exp(-vv * vv / 1.4f);
                float back = 37.1f - 0.9f * a * a;
                float cu = (front + back) * 0.5f, hw = (front - back) * 0.5f * Mathf.Sqrt(1f - Mathf.Pow(Mathf.Abs(a), 5f));
                if (Mathf.Abs(u - cu) > hw) return Zero;
                Color32 c = p.flip ? d.belly : d.back;
                int tone = u > front - 1.1f ? 3 : u < back + 0.9f ? 1 : 2;
                if (a > 0.72f) { c = p.flip ? d.belly : d.flank; tone = a > 0.9f ? 0 : 1; }
                if (a < -0.8f) tone = 1;
                return Tone(c, tone);
            }

            static Color32 BodyColor(Def d, float u, float v, float mid, float top, float bot, in Pose p)
            {
                float depth = top + bot, dvTop = v - (mid - top), bf = dvTop / depth;
                float dvS = p.flip ? depth - dvTop : dvTop, sf = dvS / depth;
                float rin = RidgeIn(d, depth);
                int tone = dvS < rin ? 1 : dvS < rin + 1.15f ? 3 : sf < 0.46f ? 2 : sf < 0.8f ? 1 : 0;
                if (depth - dvS < 1.05f && depth > 3.5f) tone = 0;
                Color32 m = Material(d, u, v, mid, top, bot, bf, dvTop, rin);
                // miệng
                if (d.kind != Hammer && u > d.hinge.x && u < d.mouthEnd)
                {
                    float ad = Mathf.Abs(v - d.hinge.y);
                    if (p.mouth > 0.3f)
                    {
                        if (ad < d.toothBand && u > d.hinge.x + 1f) return Mathf.FloorToInt(u) % (int)d.toothStep == 0 ? Gum : Tooth;
                    }
                    else if (ad < 0.56f) return Lerp(Mul(m, 0.42f), C(64, 30, 44), 0.35f);
                }
                else if (d.kind == Hammer && p.mouth <= 0.3f && u > d.hinge.x - 1.6f && u < d.hinge.x + 1.4f && Mathf.Abs(v - (mid + bot - 1.3f)) < 0.56f)
                    return Mul(m, 0.5f);
                return Tone(m, tone);
            }

            static readonly float[] OrcaWhite = { 14f, 9f, 22f, 3.7f, 30f, 3.5f, 40f, 5.4f, 54f, 6.0f, 64f, 5.2f, 68.4f, 3.6f, 81f, 3.6f };

            static Color32 Material(Def d, float u, float v, float mid, float top, float bot, float bf, float dvTop, float rin)
            {
                int cu = Mathf.FloorToInt(u), cv = Mathf.FloorToInt(v);
                switch (d.kind)
                {
                    case Reef:
                    {
                        float k = u > 29f ? (u - 29f) * 0.035f : 0f;
                        return bf < 0.42f + k ? d.back : bf < 0.64f + k ? d.flank : d.belly;
                    }
                    case Hammer:
                        return bf < 0.44f ? d.back : bf < 0.68f ? d.flank : d.belly;
                    case White:
                    {
                        // ranh xám/trắng sắc nét, lởm chởm nhẹ – nét nhận diện cá mập trắng
                        float bnd = 0.57f + 0.03f * Mathf.Sin(u * 1.15f) + 0.02f * Mathf.Sin(u * 2.9f + 1f);
                        if (u > 41f) bnd += (u - 41f) * 0.03f;
                        if (u < 20f) bnd -= (20f - u) * 0.015f;
                        return bf < bnd * 0.6f ? d.back : bf < bnd ? d.flank : d.belly;
                    }
                    case Greenland:
                    {
                        Color32 c = bf < 0.42f ? d.back : bf < 0.74f ? d.flank : d.belly;
                        // da lốm đốm: mảng nhạt lớn mờ + vài mảng sẫm, giữ ranh tông rõ để khỏi đục
                        float n = Noise.Value(u * 0.22f + 3f, v * 0.36f, 135);
                        if (n > 0.68f && bf < 0.74f) c = Lerp(c, C(168, 150, 128), 0.3f);
                        else if (n < 0.24f && bf > 0.1f) c = Mul(c, 0.86f);
                        if (Noise.Hash(cu, cv, 138) > 0.975f && bf < 0.7f) c = C(170, 156, 136);
                        return c;
                    }
                    case Seal:
                    {
                        if (u > d.hinge.x) return v < d.hinge.y - 0.45f ? d.back : d.belly;      // đỉnh đầu sẫm · hàm dưới + họng nhạt
                        float ss = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(23f, 28.4f, u));
                        float bBack = Mathf.Lerp(0.42f, 0.5f, ss);
                        if (bf < bBack) return d.back;
                        if (bf < bBack + 0.1f * (1f - ss)) return d.flank;
                        return d.belly;
                    }
                    default:
                    {
                        Color32 white = d.belly, gray = C(146, 152, 168);
                        float rv = v - mid;
                        float ex = (u - 66.4f) / 5.2f, ey = (rv + 3.3f + (u - 66.4f) * 0.1f) / 2.15f;
                        if (ex * ex + ey * ey < 1f) return white;                                // mảng trắng mắt
                        if (rv > Key(OrcaWhite, u)) return white;                                // cằm + bụng
                        float fu = u - 28f, fv = rv - 0.2f * fu - 2.5f;
                        if (fu * fu / 90f + fv * fv / 6.2f < 1f) return white;                   // mảng hông vểnh lên phía đuôi
                        float su = (u - 35.5f) / 8.5f, sv = (dvTop - rin - 1.4f) / 3.3f;
                        if (su * su + sv * sv < 1f && dvTop > rin * 0.5f) return gray;           // yên ngựa xám sau vây lưng
                        return d.back;
                    }
                }
            }

            // =====================================================================
            //  DỰNG ẢNH
            // =====================================================================
            sealed class Layer
            {
                public readonly int W, H;
                public readonly Color32[] col;
                public readonly byte[] part, src;
                public readonly float[] hgt, bu, bv;
                public Layer(int w, int h) { W = w; H = h; int n = w * h; col = new Color32[n]; part = new byte[n]; src = new byte[n]; hgt = new float[n]; bu = new float[n]; bv = new float[n]; }
                public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
                public bool Solid(int x, int y) => In(x, y) && part[y * W + x] != 0 && part[y * W + x] != 9;
            }

            static Layer Render(Def d, int W, int H, Place pl, in Pose p)
            {
                var L = new Layer(W, H);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float dx = x + 0.5f - pl.ax, dy = y + 0.5f - pl.ay;
                        float u = pl.ua + pl.i00 * dx + pl.i01 * dy, v = pl.i10 * dx + pl.i11 * dy;
                        if (p.flip) v = -v;
                        v -= Bend(d, u, p);
                        Color32 c; int part; float hgt;
                        if (p.mouth > 0.01f && JawInv(d, p, ref u, ref v, out float r))
                        {
                            if (r >= d.throatR) continue;
                            c = r < d.throatR * 0.6f ? Throat : MouthRed; part = 5; hgt = 0f;
                        }
                        else c = Paint(d, u, v, p, out part, out hgt);
                        if (c.a == 0) continue;
                        int i = y * W + x;
                        L.col[i] = c; L.part[i] = (byte)part; L.src[i] = (byte)part; L.hgt[i] = hgt; L.bu[i] = u; L.bv[i] = v;
                    }
                Clean(L);
                Marks(d, L, pl, p);
                Outline(d, L);
                return L;
            }

            /// Bỏ pixel mồ côi, lấp lỗ 1px – cho nét sạch như vẽ tay.
            static void Clean(Layer L)
            {
                for (int y = 0; y < L.H; y++)
                    for (int x = 0; x < L.W; x++)
                    {
                        int i = y * L.W + x;
                        int n = (L.Solid(x - 1, y) ? 1 : 0) + (L.Solid(x + 1, y) ? 1 : 0) + (L.Solid(x, y - 1) ? 1 : 0) + (L.Solid(x, y + 1) ? 1 : 0);
                        if (L.part[i] != 0 && n == 0) { L.part[i] = 0; L.col[i] = Zero; }
                        else if (L.part[i] == 0 && n == 4)
                        {
                            int j = i - 1;
                            L.col[i] = L.col[j]; L.part[i] = L.part[j]; L.src[i] = L.src[j]; L.hgt[i] = L.hgt[j]; L.bu[i] = L.bu[j]; L.bv[i] = L.bv[j];
                        }
                    }
            }

            /// Viền 1px, màu lấy theo pixel kề (viền sẫm có sắc, không đen tuyệt đối).
            static void Outline(Def d, Layer L)
            {
                var add = new List<int>();
                var from = new List<int>();
                for (int y = 0; y < L.H; y++)
                    for (int x = 0; x < L.W; x++)
                    {
                        if (L.part[y * L.W + x] != 0) continue;
                        int j = L.Solid(x, y + 1) ? (y + 1) * L.W + x : L.Solid(x, y - 1) ? (y - 1) * L.W + x : L.Solid(x - 1, y) ? y * L.W + x - 1 : L.Solid(x + 1, y) ? y * L.W + x + 1 : -1;
                        if (j < 0) continue;
                        add.Add(y * L.W + x); from.Add(j);
                    }
                for (int k = 0; k < add.Count; k++)
                {
                    int i = add[k], j = from[k];
                    var c = Lerp(Mul(L.col[j], 0.36f), d.ink, 0.55f); c.a = 255;
                    L.col[i] = c; L.part[i] = 9; L.src[i] = L.part[j]; L.hgt[i] = L.hgt[j]; L.bu[i] = L.bu[j]; L.bv[i] = L.bv[j];
                }
            }

            static void MarkLine(Def d, Layer L, Place pl, in Pose p, float u0, float v0, float u1, float v1, int mode, Color32 c)
            {
                Vector2 a = Fwd(d, pl, p, u0, v0), b = Fwd(d, pl, p, u1, v1);
                int x0 = Mathf.FloorToInt(a.x), y0 = Mathf.FloorToInt(a.y), x1 = Mathf.FloorToInt(b.x), y1 = Mathf.FloorToInt(b.y);
                int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1, dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1, err = dx + dy;
                while (true)
                {
                    if (L.In(x0, y0))
                    {
                        int i = y0 * L.W + x0;
                        if (L.part[i] == 1 || (mode == 0 && L.part[i] != 0))
                            L.col[i] = mode == 0 ? c : mode == 1 ? Mul(L.col[i], 0.64f) : Lerp(L.col[i], C(236, 240, 250), 0.34f);
                    }
                    if (x0 == x1 && y0 == y1) break;
                    int e2 = 2 * err;
                    if (e2 >= dy) { err += dy; x0 += sx; }
                    if (e2 <= dx) { err += dx; y0 += sy; }
                }
            }

            static void Dot(Def d, Layer L, Place pl, in Pose p, float u, float v, int mode, Color32 c) => MarkLine(d, L, pl, p, u, v, u, v, mode, c);

            /// Chi tiết nhỏ đóng dấu theo pixel (mắt, khe mang, sẹo…) để không bị mất/nhoè khi nghiêng hay xoay.
            static void Marks(Def d, Layer L, Place pl, in Pose p)
            {
                Color32 eye = C(12, 13, 20);
                switch (d.kind)
                {
                    case Reef:
                        for (int g = 0; g < 3; g++) MarkLine(d, L, pl, p, 26.4f - g * 1.25f, -1.1f, 26.1f - g * 1.25f, 1.4f, 1, Zero);
                        break;
                    case Hammer:
                        for (int g = 0; g < 3; g++) MarkLine(d, L, pl, p, 31.6f - g * 1.25f, -1.0f, 31.3f - g * 1.25f, 1.6f, 1, Zero);
                        break;
                    case White:
                        for (int g = 0; g < 5; g++) MarkLine(d, L, pl, p, 39.9f - g * 1.3f, -2.2f, 39.3f - g * 1.3f, 2.4f, 1, Zero);
                        Dot(d, L, pl, p, 48.4f, 0.6f, 1, Zero);                                           // lỗ mũi
                        MarkLine(d, L, pl, p, 28f, -1.6f, 31f, -0.4f, 2, Zero);                           // sẹo cũ
                        MarkLine(d, L, pl, p, 20.5f, 0.2f, 22f, 1.2f, 2, Zero);
                        break;
                    case Seal:
                        {
                            // đốm báo: chấm sẫm trên bụng/sườn nhạt, vài chấm nhạt trên lưng (đặt tay, không dùng nhiễu)
                            float[] sp = { 26.4f, 1.4f, 24f, 1.6f, 17.6f, 2.2f, 15.2f, 3.0f, 12.8f, 1.8f, 10.4f, 2.0f, 8.4f, 1.3f, 29.8f, 1.3f, 31.8f, 0.7f, 20.6f, 1.8f };
                            for (int k = 0; k < sp.Length; k += 2) Dot(d, L, pl, p, sp[k], sp[k + 1] + Mid(d, sp[k]) - 0.4f, 0, C(70, 78, 102));
                            float[] fl = { 18f, -2.2f, 14f, -1.2f, 10.6f, -0.6f };
                            for (int k = 0; k < fl.Length; k += 2) Dot(d, L, pl, p, fl[k], fl[k + 1] + Mid(d, fl[k]), 0, C(120, 128, 146));
                        }
                        Dot(d, L, pl, p, 34.5f, -2.6f, 1, Zero);                                          // lỗ mũi
                        Dot(d, L, pl, p, 33.2f, -1.3f, 1, Zero);                                          // gốc ria
                        if (p.mouth <= 0.3f) Dot(d, L, pl, p, 28.1f, -1.2f, 0, C(58, 40, 52));            // khoé miệng cong lên
                        break;
                    case Greenland:
                        for (int g = 0; g < 5; g++) MarkLine(d, L, pl, p, 53.6f - g * 1.4f, 0.4f, 53.2f - g * 1.4f, 3.2f, 1, Zero);
                        Dot(d, L, pl, p, 62.6f, 0.4f, 1, Zero);
                        MarkLine(d, L, pl, p, 38f, 1f, 41f, 2f, 1, Zero);                                 // vết xước
                        MarkLine(d, L, pl, p, 27f, -2f, 29f, -1.4f, 2, Zero);
                        break;
                    default:
                        MarkLine(d, L, pl, p, 33f, -6.4f, 36f, -5.6f, 1, Zero);                           // vết răng cào trên yên ngựa
                        MarkLine(d, L, pl, p, 34f, -4.6f, 36f, -4.2f, 1, Zero);
                        MarkLine(d, L, pl, p, 66f, TopV(d, 66f) + 0.6f, 67f, TopV(d, 67f) + 0.6f, 0, C(64, 70, 90));   // lỗ thở
                        break;
                }
                Vector2 e = Fwd(d, pl, p, d.eye.x, d.eye.y);
                int ex = Mathf.FloorToInt(e.x), ey = Mathf.FloorToInt(e.y);
                if (p.dead)
                {
                    Color32 xc = d.kind == Orca ? C(120, 130, 156) : C(20, 18, 28);
                    if (d.L < 45) { SetBody(L, ex - 1, ey, xc); SetBody(L, ex, ey, xc); SetBody(L, ex + 1, ey, xc); }       // loài nhỏ: mắt nhắm (gạch ngang)
                    else for (int k = -1; k <= 1; k++) { SetBody(L, ex + k, ey + k, xc); SetBody(L, ex + k, ey - k, xc); }
                }
                else if (d.kind == Orca) { SetBody(L, ex, ey, C(8, 8, 14)); SetBody(L, ex, ey - 1, C(96, 108, 140)); }
                else if (d.kind == Greenland)
                {
                    SetBody(L, ex, ey, C(150, 176, 188));                                                 // mắt đục nhỏ
                    Dot(d, L, pl, p, d.eye.x - 0.3f, d.eye.y + 1.1f, 0, C(232, 226, 200));                // ký sinh trắng bám mắt
                    Dot(d, L, pl, p, d.eye.x - 0.9f, d.eye.y + 2.1f, 0, C(206, 200, 176));
                }
                else
                {
                    SetBody(L, ex, ey, eye);
                    if (d.kind == White) { SetBody(L, ex + 1, ey, eye); }
                    if (d.kind == Seal) SetBody(L, ex, ey - 1, Tone(d.back, 3));
                }
            }

            static void SetBody(Layer L, int x, int y, Color32 c)
            {
                if (L.In(x, y) && L.part[y * L.W + x] != 0) L.col[y * L.W + x] = c;
            }

            static PixelCanvas ToCanvas(Layer L)
            {
                var c = new PixelCanvas(L.W, L.H);
                for (int y = 0; y < L.H; y++)
                    for (int x = 0; x < L.W; x++)
                        if (L.part[y * L.W + x] != 0) c.Set(x, y, L.col[y * L.W + x]);
                return c;
            }

            static Color32 Sub(Color32 c, int kind, float depth)
            {
                var w = kind >= 3 ? WaterIce : WaterBeach;
                float t0 = kind == Seal ? 0.08f : kind == Greenland ? 0.1f : 0.16f, t1 = kind == Seal ? 0.52f : kind == Greenland ? 0.64f : 0.76f;
                var r = Lerp(c, w, Mathf.Lerp(t0, t1, depth));
                r.a = (byte)(c.a * Mathf.Lerp(kind == Seal ? 0.98f : 0.96f, kind == Seal ? 0.66f : kind == Greenland ? 0.58f : 0.5f, depth));
                return r;
            }

            // =====================================================================
            //  CÁC SHEET
            // =====================================================================
            public static PixelCanvas Swim(int kind, int frame, int tilt, float depth)
            {
                var d = D(kind);
                var p = new Pose { phase = (frame & 3) * Mathf.PI * 0.5f, amp = 1f, archU = d.L * 0.5f };
                var L = Render(d, SwW[kind], SwH[kind], Shear(SwW[kind] / 2f, SwPy[kind], d.L / 2f, Mathf.Clamp(tilt, -1, 1)), p);
                depth = Mathf.Clamp01(depth);
                for (int i = 0; i < L.col.Length; i++)
                    if (L.part[i] != 0) L.col[i] = Sub(L.col[i], kind, depth);
                return ToCanvas(L);
            }

            /// Phần nhô khỏi mặt nước khi lướt nổi. contact = pixel sát mép nước (để mọc bọt quanh).
            static bool Emerge(Def d, int part, float u, float v, float hgt, int frame, out bool contact)
            {
                contact = false;
                float bob = frame == 0 ? 0f : 1f;
                bool patchKind = d.kind == White || d.kind == Greenland || d.kind == Orca;
                if (part == 2)
                {
                    if (patchKind) return true;
                    float cut = (d.kind == Hammer ? 1.6f : 1.2f) + bob * 0.9f;
                    contact = hgt < cut + 1.1f;
                    return hgt > cut;
                }
                if (part == 4)
                {
                    float cut = d.kind == Reef ? 4.6f : d.kind == Hammer ? 6.2f : d.kind == White ? 7.4f : 99f;
                    cut += bob * 0.8f;
                    contact = hgt < cut + 1.1f;
                    return hgt > cut;
                }
                if (part != 1) return false;
                float uc, ru, rv;
                switch (d.kind)
                {
                    case White: uc = 29.5f; ru = 7.5f; rv = 1.5f; break;
                    case Greenland: uc = 36.5f; ru = 14f; rv = 2.3f; break;
                    case Orca: uc = 47f; ru = 18f; rv = 3.8f; break;
                    case Seal: uc = 15.5f; ru = 6f; rv = 1.7f; break;
                    default: return false;
                }
                float k = 1f - bob * 0.14f;
                float top = Top(d, u), bot = Bot(d, u), dvTop = v - (Mid(d, u) - top), rin = RidgeIn(d, top + bot);
                float eu = (u - uc) / (ru * k), ev = (dvTop - rin - 0.3f) / (rv * k);
                if (eu * eu + ev * ev < 1f) { contact = true; return true; }
                if (d.kind == Seal && u > 27.4f && v < d.hinge.y + 0.5f - bob * 0.5f)
                {
                    contact = v > d.hinge.y - 0.7f - bob * 0.5f || u < 28.5f;
                    return true;
                }
                return false;
            }

            public static PixelCanvas Surface(int kind, int frame, int tilt)
            {
                var d = D(kind);
                frame &= 1;
                var p = new Pose { phase = Mathf.PI * 0.5f + frame * Mathf.PI, amp = 0.55f, archU = d.kind == Seal ? 24f : d.L * 0.5f };
                if (d.kind == Seal) p.archHead = -0.42f;                                    // ngẩng đầu khỏi mặt nước
                int W = SwW[kind], H = SwH[kind];
                var L = Render(d, W, H, Shear(W / 2f, SwPy[kind], d.L / 2f, Mathf.Clamp(tilt, -1, 1)), p);
                var em = new bool[W * H];
                var ct = new bool[W * H];
                for (int i = 0; i < em.Length; i++)
                {
                    if (L.part[i] == 0) continue;
                    em[i] = Emerge(d, L.src[i], L.bu[i], L.bv[i], L.hgt[i], frame, out bool contact);
                    ct[i] = contact && em[i] && L.part[i] != 9;
                }
                var c = new PixelCanvas(W, H);
                int fx0 = W, fx1 = -1, fy = 0;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (L.part[i] != 0) c.Set(x, y, em[i] ? L.col[i] : Sub(L.col[i], kind, 0.12f));
                        if (em[i]) continue;
                        bool near = (x > 0 && ct[i - 1]) || (x < W - 1 && ct[i + 1]) || (y > 0 && ct[i - W]) || (y < H - 1 && ct[i + W]);
                        if (!near) continue;
                        float h = Noise.Hash(x / 2, y, 31 + frame * 7);
                        bool far = y < H - 1 && ct[i + W] && !((x > 0 && ct[i - 1]) || (x < W - 1 && ct[i + 1]));
                        if (L.src[i] == 2 || L.src[i] == 4) h *= 0.6f;
                        if (h < (far ? 0.3f : 0.7f)) c.Set(x, y, h < (far ? 0.12f : 0.5f) ? Foam : Foam2);
                        if (x < fx0) fx0 = x;
                        if (x > fx1) fx1 = x;
                        if (y > fy) fy = y;
                    }
                // vệt sóng kéo phía sau + gợn trước mũi
                if (fx1 >= 0)
                {
                    int n = 2 + d.L / 24;
                    for (int k = 0; k < n; k++)
                    {
                        int x = fx0 - 2 - k * 4 - frame * 2, y = fy + (k & 1) + (tilt != 0 ? Mathf.RoundToInt(-tilt * TiltSin * (x - fx0)) : 0);
                        var col = k == 0 ? Foam : Foam2; col.a = (byte)(k == 0 ? 255 : 255 - k * 40);
                        c.Set(x, y, col); c.Set(x - 1, y, col);
                    }
                    c.Set(fx1 + 2 + frame, fy, Foam2);
                }
                return c;
            }

            public static PixelCanvas Carcass(int kind, int tilt)
            {
                var d = D(kind);
                var p = new Pose { flip = true, dead = true, mouth = 0.22f, archU = d.L * 0.5f, archHead = -0.05f, archTail = -0.1f };
                int W = SwW[kind], H = SwH[kind];
                var L = Render(d, W, H, Shear(W / 2f, SwPy[kind], d.L / 2f, Mathf.Clamp(tilt, -1, 1)), p);
                var sub = new bool[W * H];
                for (int i = 0; i < sub.Length; i++)
                {
                    if (L.part[i] == 0) continue;
                    int s = L.src[i];
                    if (s == 2) { sub[i] = true; continue; }
                    if (s == 3 && L.hgt[i] > 0.3f) { sub[i] = true; continue; }             // vây lưng phụ chĩa xuống nước
                    if (s == 4 && L.hgt[i] > 1.5f) { sub[i] = true; continue; }             // thuỳ đuôi trên chìm
                    if (s != 1) continue;
                    float u = L.bu[i], top = Top(d, u), bot = Bot(d, u), dvTop = L.bv[i] - (Mid(d, u) - top);
                    sub[i] = dvTop < Mathf.Max(0.9f, (top + bot) * 0.17f);
                }
                var c = new PixelCanvas(W, H);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (L.part[i] == 0) continue;
                        Color32 col = sub[i] ? Sub(L.col[i], kind, 0.3f) : L.col[i];
                        if (sub[i] && L.part[i] == 1 && y > 0 && !sub[i - W] && L.part[i - W] == 1 && Noise.Hash(x / 2, y, 57) < 0.42f) col = Foam;
                        c.Set(x, y, col);
                    }
                return c;
            }

            static void FoamRow(PixelCanvas c, int x0, int x1, int y, float dens, int seed)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float h = Noise.Hash(x, y, seed);
                    if (h < dens) c.Set(x, y, h < dens * 0.72f ? Foam : Foam2);
                }
            }

            /// Nhuộm + mờ dần phần thân dưới mặt nước (cảnh chồm lên / nhảy vọt), rồi viền bọt quanh chỗ thân xuyên mặt nước.
            static PixelCanvas WaterCut(Layer L, int kind, int wl, float fade, int seed, bool spray)
            {
                var c = new PixelCanvas(L.W, L.H);
                fade = Mathf.Min(fade, L.H - wl - 1);
                int bx0 = L.W, bx1 = -1;
                for (int y = 0; y < L.H; y++)
                    for (int x = 0; x < L.W; x++)
                    {
                        int i = y * L.W + x;
                        if (L.part[i] == 0) continue;
                        if (y < wl) { c.Set(x, y, L.col[i]); if (y >= wl - 2) { if (x < bx0) bx0 = x; if (x > bx1) bx1 = x; } continue; }
                        float f = (y - wl) / fade;
                        if (f >= 1f) continue;
                        var col = Sub(L.col[i], kind, 0.25f + 0.6f * f);
                        col.a = (byte)(col.a * (1f - f * f) * Mathf.Clamp01(Mathf.Min(x, L.W - 1 - x) / 5f));
                        c.Set(x, y, col);
                    }
                if (bx1 < 0) return c;
                FoamRow(c, bx0 - 1, bx1 + 1, wl - 2, 0.3f, seed);
                FoamRow(c, bx0 - 2, bx1 + 2, wl - 1, 0.72f, seed + 1);
                FoamRow(c, bx0 - 4, bx1 + 4, wl, 0.95f, seed + 2);
                FoamRow(c, bx0 - 6, bx1 + 6, wl + 1, 0.6f, seed + 3);
                FoamRow(c, bx0 - 8, bx1 + 8, wl + 2, 0.28f, seed + 4);
                if (spray)
                {
                    var rng = new System.Random(seed);
                    int n = 6 + (bx1 - bx0) / 3;
                    for (int k = 0; k < n; k++)
                    {
                        int x = bx0 - 5 + rng.Next(bx1 - bx0 + 11), y = wl - 3 - rng.Next(4 + (bx1 - bx0) / 3);
                        if (!c.Opaque(x, y)) c.Set(x, y, k % 3 == 0 ? Foam2 : Foam);
                    }
                    for (int k = 0; k < 3; k++) { c.Set(bx0 - 2, wl - 2 - k, Foam); c.Set(bx1 + 2, wl - 2 - k, k == 2 ? Foam2 : Foam); }
                    c.Set(bx0 - 3, wl - 2, Foam2); c.Set(bx1 + 3, wl - 2, Foam2);
                }
                return c;
            }

            public static PixelCanvas Bite(int kind, int frame, float tall)
            {
                var d = D(kind);
                frame &= 1;
                tall = Mathf.Clamp(tall, 0.4f, 1f);
                float e = d.L * BiFrac[kind] * tall * (frame == 0 ? 0.78f : 1f);
                float uw = d.L - e;
                float deg = (frame == 0 ? 32f : 48f) * Mathf.Lerp(0.8f, 1f, Mathf.InverseLerp(0.6f, 1f, tall));
                var p = new Pose { mouth = frame == 0 ? 0f : 1f, archU = uw, archHead = 0.1f, archTail = -0.22f };
                var L = Render(d, BiW[kind], BiH[kind], Rot(BiPx[kind], BiPy[kind], uw, deg), p);
                return WaterCut(L, kind, BiPy[kind], Mathf.Max(8f, d.L * 0.3f), 40 + kind * 3 + frame, frame == 1);
            }

            /// Cột nước tung: nhiều "lưỡi" bọt thuôn nhọn toả ra + giọt bắn + vành bọt trên mặt nước.
            static void Splash(PixelCanvas c, float cx, int wl, float w, float h, int tongues, int drops, int seed)
            {
                var rng = new System.Random(seed);
                for (int i = 0; i < tongues; i++)
                {
                    float a = tongues == 1 ? 0f : i / (float)(tongues - 1) * 2f - 1f;
                    a += ((float)rng.NextDouble() - 0.5f) * 0.2f;
                    float th = h * (1f - 0.6f * a * a) * (0.62f + 0.38f * (float)rng.NextDouble());
                    float bw = Mathf.Max(1.4f, w * 0.17f * (0.7f + 0.6f * (float)rng.NextDouble()));
                    float bx = cx + a * w * 0.62f, lean = a * 0.42f + ((float)rng.NextDouble() - 0.5f) * 0.12f;
                    for (int yy = 0; yy < th; yy++)
                    {
                        float t = yy / th, hw = bw * Mathf.Pow(1f - t, 0.8f) + 0.3f;
                        float x0 = bx + lean * yy * (1f + t * 0.7f);
                        int xa = Mathf.RoundToInt(x0 - hw), xb = Mathf.RoundToInt(x0 + hw);
                        for (int x = xa; x <= xb; x++)
                        {
                            bool shade = hw > 1.3f && x >= xb - (hw > 3f ? 1 : 0) && x > xa;
                            c.Set(x, wl - 1 - yy, shade || (Noise.Hash(x, yy, seed) > 0.9f && hw > 2f) ? Foam2 : Foam);
                        }
                    }
                }
                int puffs = Mathf.Max(3, tongues);
                for (int i = 0; i < puffs; i++)                                       // ụ bọt tròn dưới chân cột nước
                {
                    float a = i / (float)(puffs - 1) * 2f - 1f;
                    float px = cx + a * w * 0.85f, rx = w * (0.16f + 0.1f * (float)rng.NextDouble()), ry = Mathf.Max(1.6f, h * (0.07f + 0.07f * (float)rng.NextDouble()) * (1f - 0.4f * a * a));
                    for (int y = Mathf.FloorToInt(-ry); y <= 0; y++)
                        for (int x = Mathf.FloorToInt(px - rx); x <= Mathf.CeilToInt(px + rx); x++)
                        {
                            float ex = (x + 0.5f - px) / rx, ey = (y + 0.5f) / ry;
                            if (ex * ex + ey * ey > 1f) continue;
                            c.Set(x, wl - 1 + y, ex > 0.35f && ey > -0.55f ? Foam2 : Foam);
                        }
                }
                for (int k = 0; k < drops; k++)
                {
                    float a = (float)rng.NextDouble() * 2f - 1f, t = (float)rng.NextDouble();
                    int x = Mathf.RoundToInt(cx + a * w * 1.25f), y = Mathf.RoundToInt(wl - 2 - h * (0.25f + 0.95f * t) * (1f - 0.75f * a * a));
                    if (c.Opaque(x, y)) continue;
                    c.Set(x, y, k % 4 == 0 ? Foam2 : Foam);
                    if (k % 5 == 0) c.Set(x, y + 1, Foam2);
                }
                int iw = Mathf.RoundToInt(w);
                int icx = Mathf.RoundToInt(cx);
                FoamRow(c, icx - iw, icx + iw, wl, 0.95f, seed + 1);
                FoamRow(c, icx - iw - 3, icx + iw + 3, wl + 1, 0.7f, seed + 2);
                FoamRow(c, icx - iw - 6, icx + iw + 6, wl + 2, 0.45f, seed + 3);
                FoamRow(c, icx - iw - 9, icx + iw + 9, wl + 3, 0.22f, seed + 4);
            }

            public static PixelCanvas Breach(int f)
            {
                var d = D(Orca);
                f = Mathf.Clamp(f, 0, 3);
                int wl = BrPy;
                Place pl; Pose p;
                switch (f)
                {
                    case 0: pl = Rot(58f, wl, 36f, 60f); p = new Pose { archU = 40f, archHead = 0.08f, archTail = -0.05f }; break;
                    case 1: pl = Rot(64f, wl - 47f, 40.5f, 13f); p = new Pose { archU = 42f, archHead = 0.1f, archTail = 0.12f }; break;
                    case 2: pl = Rot(88f, wl, 63f, -47f); p = new Pose { archU = 40f, archHead = 0.05f, archTail = 0.08f }; break;
                    default: pl = Rot(58f, wl, 23f, -68f); p = new Pose { archU = 30f }; break;
                }
                var L = Render(d, BrW, BrH, pl, p);
                var c = WaterCut(L, Orca, wl, 12f, 70 + f, f != 1);
                if (f == 0) Splash(c, 56f, wl, 15f, 20f, 7, 26, 81);
                else if (f == 1)
                {
                    FoamRow(c, 36, 62, wl, 0.8f, 82); FoamRow(c, 32, 66, wl + 1, 0.5f, 83); FoamRow(c, 30, 68, wl + 2, 0.25f, 84);
                    var rng = new System.Random(85);                                  // nước rỏ theo thân
                    for (int k = 0; k < 16; k++)
                    {
                        int x = 28 + rng.Next(60), y = wl - 6 - rng.Next(26);
                        if (!c.Opaque(x, y)) { c.Set(x, y, k % 3 == 0 ? Foam2 : Foam); if (k % 2 == 0) c.Set(x, y + 1, Foam2); }
                    }
                }
                else if (f == 2) Splash(c, 92f, wl, 13f, 16f, 6, 22, 86);
                else Splash(c, 90f, wl, 28f, 56f, 13, 90, 87);
                return c;
            }

            public static Vector2 BackPoint(int kind, int tilt, float t, bool carcass)
            {
                var d = D(kind);
                float u = Mathf.Lerp(d.tailU, d.noseU - 1f, Mathf.Clamp01(t));
                var p = new Pose { flip = carcass, dead = carcass, archU = d.L * 0.5f, archHead = carcass ? -0.05f : 0f, archTail = carcass ? -0.1f : 0f };
                float v = carcass ? Mid(d, u) + Bot(d, u) * 0.55f : RidgeV(d, u);
                return Fwd(d, Shear(SwW[kind] / 2f, SwPy[kind], d.L / 2f, Mathf.Clamp(tilt, -1, 1)), p, u, v);
            }
        }
    }
}
