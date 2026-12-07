using System;
using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Hình cho màn hình loading (dùng chung cho bản web – xuất sẵn thành ảnh trong template – và bản chạy trong Unity):
    /// đêm trăng, người đứng câu ở đầu bến gỗ. Các khung: Idle 4 (phao nhấp nhô) · Bite 2 (cá cắn, nước bắn) ·
    /// Pull 2 (giật cần) · Lift 2 (giơ con cá lớn qua đầu, lấp lánh). Khung W×H px.
    /// Tư thế người / phao / lấp lánh lấy đúng art trong game (bắt canvas qua PixelCanvas.PreviewCapture).
    /// </summary>
    public static class LoadingArt
    {
        public const int W = 128, H = 120;
        public const int IdleFrames = 4, BiteFrames = 2, PullFrames = 2, LiftFrames = 2;
        /// Các loài cá lớn có thể được kéo lên ở màn hình loading.
        public static readonly string[] BigFish = { "Cá Kiếm", "Cá Cờ", "Cá Ngừ Đại Dương", "Cá Mập Hổ", "Cá Ngừ Vây Vàng", "Cá Mặt Trăng" };

        static readonly Vector2 Feet = new Vector2(40, 94);
        static readonly Vector2 BobberAt = new Vector2(100, 106);

        /// Gọi hàm art của game nhưng chỉ lấy canvas (không tạo texture).
        public static List<PixelCanvas> Capture(Action a)
        {
            var l = new List<PixelCanvas>();
            var prev = PixelCanvas.PreviewCapture;
            PixelCanvas.PreviewCapture = c => l.Add(c);
            try { a(); }
            catch (Exception e) { Debug.LogWarning("[Beach] LoadingArt: " + e.Message); }
            finally { PixelCanvas.PreviewCapture = prev; }
            return l;
        }

        /// Chữ pixel viền tối (canvas).
        public static PixelCanvas Text(string s, Color32 col)
        {
            var l = Capture(() => PixelFont.MakeSprite(s, col, C(8, 8, 18)));
            return l.Count > 0 ? l[0] : new PixelCanvas(1, 1);
        }

        /// Ảnh con cá lớn thứ i (BigFish) cỡ to + nhãn "Tên · dài".
        public static PixelCanvas BigFishArt(int i, out string label)
        {
            label = "";
            FishSpecies sp = null;
            foreach (var s in FishData.All) if (s.Name == BigFish[i]) { sp = s; break; }
            if (sp == null) return new PixelCanvas(1, 1);
            int cm = Mathf.RoundToInt(Mathf.Lerp(sp.MinCm, sp.MaxCm, 0.8f));
            int L = Mathf.Min(FishData.DisplayLength(cm), 64);
            label = sp.Name + " · " + FishData.LengthText(cm);
            return new PixelCanvas(Mathf.Max(1, L), 1);   // cá giờ là PNG trong file loài – không vẽ bằng code nữa (ảnh giơ cá đã nằm sẵn trong LoadingArt.asset)
        }

        /// Chuẩn bị art dùng chung (tư thế, phao, lấp lánh) – gọi trước Idle/Bite/Pull/Lift.
        public static void Prepare()
        {
            if (poses != null) return;
            var capPoses = Capture(() => BeachArt.FishingPoses());
            poses = new PixelCanvas[4, 6];
            for (int d = 0; d < 4; d++) for (int p = 0; p < 6; p++) poses[d, p] = capPoses[d * 6 + p];
            var bob = Capture(() => BeachArt.Bobber(out _));
            bobber = bob.Count > 0 ? bob[0] : new PixelCanvas(3, 3);
            sparkles = Capture(() => FishArt.Sparkle());
        }

        static void Blit(PixelCanvas dst, PixelCanvas s, int x0, int y0)
        {
            for (int y = 0; y < s.H; y++)
                for (int x = 0; x < s.W; x++)
                {
                    var p = s.Get(x, y);
                    if (p.a == 0 || !dst.In(x0 + x, y0 + y)) continue;
                    var d = dst.Get(x0 + x, y0 + y);
                    float a = p.a / 255f;
                    dst.Set(x0 + x, y0 + y, new Color32((byte)(p.r * a + d.r * (1 - a)), (byte)(p.g * a + d.g * (1 - a)), (byte)(p.b * a + d.b * (1 - a)), 255));
                }
        }
    
        static void Plot(PixelCanvas c, Vector2 p, Color32 col)
        {
            int x = Mathf.RoundToInt(p.x), y = Mathf.RoundToInt(p.y);
            if (c.In(x, y)) c.Set(x, y, col);
        }
    
        static Vector2 Bez(Vector2 a, Vector2 b, Vector2 c, float t) => (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c;
    
        // ---------------- cảnh nền: trời đêm, biển, bến gỗ ----------------
        static PixelCanvas Background(int frame)
        {
            var c = new PixelCanvas(W, H);
            const int sea = 46;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    Color32 col;
                    if (y < sea)
                    {
                        float k = y / (float)sea;
                        col = Lerp(C(6, 9, 22), C(20, 34, 68), k);
                        if (Noise.Bayer(x, y) < k * 0.35f) col = Lerp(col, C(28, 46, 84), 0.5f);
                    }
                    else
                    {
                        float k = (y - sea) / (float)(H - sea);
                        col = Lerp(C(22, 52, 92), C(10, 26, 54), k);
                        if (Noise.Bayer(x, y) < 0.25f * (1 - k)) col = Lerp(col, C(30, 66, 108), 0.6f);
                    }
                    c.Set(x, y, col);
                }
            // sao
            int[,] stars = { { 8, 6 }, { 22, 14 }, { 37, 4 }, { 55, 11 }, { 70, 3 }, { 84, 18 }, { 63, 24 }, { 14, 26 }, { 118, 27 }, { 46, 20 }, { 92, 7 } };
            for (int i = 0; i < stars.GetLength(0); i++)
            {
                bool tw = (i + frame) % 4 == 0;
                c.Set(stars[i, 0], stars[i, 1], tw ? C(255, 246, 200) : C(170, 180, 220));
            }
            // trăng
            Vector2 moon = new Vector2(106, 13);
            for (int y = -6; y <= 6; y++)
                for (int x = -6; x <= 6; x++)
                {
                    float d = Mathf.Sqrt(x * x + y * y);
                    if (d <= 5.2f) c.Set((int)moon.x + x, (int)moon.y + y, d > 4.2f ? C(214, 214, 190) : (x + y > 1 ? C(232, 230, 206) : C(250, 248, 228)));
                    else if (d <= 6.4f) c.Blend((int)moon.x + x, (int)moon.y + y, C(200, 210, 255, 40));
                }
            // đường chân trời + vệt trăng trên mặt nước
            for (int x = 0; x < W; x++) c.Set(x, sea, C(40, 76, 120));
            for (int y = sea + 1; y < H; y += 2)
            {
                int half = 2 + (y - sea) / 10;
                int sh = ((y / 2 + frame) % 3) - 1;
                for (int x = -half; x <= half; x += 2)
                    if (Noise.Hash(x + frame, y, 5) > 0.35f) c.Set((int)moon.x + x + sh, y, C(120, 156, 196));
            }
            // gợn sóng chạy ngang
            for (int i = 0; i < 26; i++)
            {
                int y = sea + 4 + (int)(Noise.Hash(i, 1, 9) * (H - sea - 8));
                int x0 = (int)(Noise.Hash(i, 2, 9) * W) + ((frame * (1 + i % 3)) % 8) - 4;
                int len = 3 + (int)(Noise.Hash(i, 3, 9) * 5);
                for (int x = x0; x < x0 + len; x++) if (c.In(x, y)) c.Set(x, y, C(58, 100, 146));
            }
    
            // ---- bến gỗ (nhìn 3/4): mặt sàn + mép trước + cọc ----
            int top = 82, front = 98, x1 = 58;
            for (int y = top; y < front; y++)
                for (int x = 0; x <= x1; x++)
                {
                    bool seam = x % 7 == 6;
                    Color32 col = seam ? C(86, 56, 36) : ((x / 7) % 2 == 0 ? C(150, 104, 62) : C(140, 96, 58));
                    if (!seam && y == top) col = C(186, 136, 86);
                    if (!seam && Noise.Hash(x, y, 4) > 0.9f) col = Mul(col, 0.88f);
                    c.Set(x, y, col);
                }
            for (int y = front; y < front + 5; y++)
                for (int x = 0; x <= x1; x++) c.Set(x, y, y == front ? C(112, 76, 46) : C(84, 56, 34));
            foreach (int px in new[] { 4, 26, 50 })
                for (int y = front + 5; y < H - 4; y++)
                    for (int x = px; x < px + 4; x++) c.Set(x, y, x == px ? C(110, 76, 48) : C(70, 46, 30));
            for (int y = top - 1; y <= front + 4; y++) c.Set(x1 + 1, y, C(40, 26, 18));
            // đèn lồng nhỏ ở đầu bến
            c.Rect(6, 72, 3, 10, C(70, 46, 30));
            c.Rect(4, 68, 7, 5, C(255, 196, 96));
            c.Rect(5, 69, 5, 3, C(255, 236, 170));
            for (int y = 60; y < 82; y++)
                for (int x = -6; x < 22; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(7, 70));
                    if (d < 12 && c.In(x, y)) c.Blend(x, y, C(255, 190, 90, (int)(40 * (1 - d / 12f))));
                }
            return c;
        }
    
        static void Ripple(PixelCanvas c, Vector2 at, float r, Color32 col)
        {
            for (int t = 0; t < 40; t++)
            {
                float a = t * Mathf.PI * 2f / 40f;
                Plot(c, at + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.4f), col);
            }
        }
        static PixelCanvas[,] poses;   // [facing, pose]
        static PixelCanvas bobber;
        static List<PixelCanvas> sparkles;
    
        static void Character(PixelCanvas c, BeachArt.Facing f, BeachArt.Pose p, int bob = 0)
        {
            var s = poses[(int)f, (int)p];
            Blit(c, s, (int)Feet.x - 8, (int)Feet.y - 23 + bob);
        }
    
        /// Cần câu (cong về phía dây khi kéo) + dây tới điểm "to".
        static void RodAndLine(PixelCanvas c, BeachArt.Pose p, Vector2? to, float bendAmt, float sag)
        {
            BeachArt.RodGeometry(BeachArt.Facing.Right, p, out var hand, out var tip);
            hand += Feet; tip += Feet;
            Vector2 bend = to.HasValue ? (to.Value - tip).normalized * bendAmt : Vector2.zero;
            Vector2 tipB = tip + bend, ctrl = (hand + tipB) * 0.5f + bend * 0.4f;
            Beach.Fishing.FishingController.RodColors(1, out var grip, out var rodC, out var rodHi, out var reel);
            for (int i = 0; i <= 30; i++)
            {
                float t = i / 30f;
                Plot(c, Bez(hand, ctrl, tipB, t), t < 0.22f ? grip : t > 0.82f ? rodHi : rodC);
            }
            Vector2 r0 = Bez(hand, ctrl, tipB, 0.14f);
            Plot(c, r0 + new Vector2(0, 1), reel); Plot(c, r0 + new Vector2(1, 1), reel);
            if (!to.HasValue) return;
            Vector2 mid = (tipB + to.Value) * 0.5f + new Vector2(0, sag);
            int m = Mathf.Max(10, Mathf.CeilToInt(Vector2.Distance(tipB, to.Value) * 1.4f));
            for (int i = 0; i <= m; i++)
            {
                var q = Bez(tipB, mid, to.Value, i / (float)m);
                int x = Mathf.RoundToInt(q.x), y = Mathf.RoundToInt(q.y);
                if (c.In(x, y)) c.Blend(x, y, C(228, 236, 250, 210));
            }
        }
    
        public static PixelCanvas Idle(int f)
        {
            var c = Background(f);
            int[] bob = { 0, 1, 0, -1 };
            Vector2 b = BobberAt + new Vector2(0, bob[f]);
            Ripple(c, BobberAt + new Vector2(0, 2), 4 + f % 2, C(90, 136, 180));
            Blit(c, bobber, (int)b.x - bobber.W / 2, (int)b.y - bobber.H + 2);
            Character(c, BeachArt.Facing.Right, BeachArt.Pose.Hold, f == 2 ? 1 : 0);
            RodAndLine(c, BeachArt.Pose.Hold, b + new Vector2(0, -2), 0f, 5f);
            return c;
        }
    
        public static PixelCanvas Bite(int f)
        {
            var c = Background(f);
            Vector2 b = BobberAt + new Vector2(0, 2);
            Ripple(c, BobberAt + new Vector2(0, 2), 5 + f * 2, C(150, 196, 230));
            Ripple(c, BobberAt + new Vector2(0, 2), 2 + f, C(210, 236, 255));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + f;
                Plot(c, BobberAt + new Vector2(Mathf.Cos(a) * (3 + f * 2), -2 - Mathf.Abs(Mathf.Sin(a)) * (3 + f * 2)), C(220, 240, 255));
            }
            Character(c, BeachArt.Facing.Right, BeachArt.Pose.Hold);
            RodAndLine(c, BeachArt.Pose.Hold, b, 2.5f + f, 0f);
            return c;
        }
    
        public static PixelCanvas Pull(int f)
        {
            var c = Background(f + 2);
            Vector2 hook = new Vector2(92 - f * 4, 105);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.63f + f * 0.4f;
                float r = 4 + (i % 3) * 2;
                Plot(c, hook + new Vector2(Mathf.Cos(a) * r, -Mathf.Abs(Mathf.Sin(a)) * r * 1.4f), i % 2 == 0 ? C(230, 244, 255) : C(150, 196, 230));
            }
            Ripple(c, hook + new Vector2(0, 1), 6, C(150, 196, 230));
            Character(c, BeachArt.Facing.Right, f == 0 ? BeachArt.Pose.Pull1 : BeachArt.Pose.Pull2);
            RodAndLine(c, f == 0 ? BeachArt.Pose.Pull1 : BeachArt.Pose.Pull2, hook, 6f, 0f);
            return c;
        }
    
        public static PixelCanvas Lift(int f, PixelCanvas fish)
        {
            var c = Background(f * 2);
            var p = f == 0 ? BeachArt.Pose.Lift1 : BeachArt.Pose.Lift2;
            Character(c, BeachArt.Facing.Down, p);
            // cá giơ qua đầu: giống lúc khoe cá trong game (tâm cá ngay trên tay)
            float cy = Feet.y + BeachArt.LiftHandY(p) - fish.H / 2f + 2;
            Blit(c, fish, Mathf.RoundToInt(Feet.x - fish.W / 2f), Mathf.RoundToInt(cy - fish.H / 2f));
            // lấp lánh quanh cá
            if (sparkles.Count > 0)
            {
                var spk = sparkles[(f * 2) % sparkles.Count];
                Blit(c, spk, (int)Feet.x - fish.W / 2 - 4, (int)cy - 10);
                var spk2 = sparkles[(f * 2 + 1) % sparkles.Count];
                Blit(c, spk2, (int)Feet.x + fish.W / 2 - 2, (int)cy + 2);
            }
            return c;
        }
    
    }
}
