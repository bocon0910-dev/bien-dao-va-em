using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Ngọn lửa + tàn lửa (unlit) và khói (lit) mô phỏng từng pixel ở ~15 fps
    /// để có cảm giác hoạt hình pixel cổ điển. Đồng thời làm ánh sáng lửa chập chờn.
    /// </summary>
    public class CampfireFx : MonoBehaviour
    {
        const int FW = 56, FH = 100, BaseX = 28, BaseY = 90;
        const int SW = 72, SH = 140, SBaseX = 24, SBaseY = 132;
        const float Fps = 15f;

        struct P { public float x, y, vx, vy, life, max, seed; }

        Texture2D flameTex, smokeTex;
        readonly List<P> licks = new List<P>(), embers = new List<P>(), smoke = new List<P>();
        float timer;
        int tick;
        Light2D fireLight;
        float baseIntensity;
        System.Random rng = new System.Random(11);

        /// Vị trí lửa trại đang cháy (px bản đồ) – bóng người chơi đổ ra xa lửa.
        public static Vector2 MapPos { get; internal set; } = BeachLayout.FirePos;

        public void Build(Material lit, Material unlit, Light2D light)
        {
            fireLight = light;
            baseIntensity = light != null ? light.intensity : 1f;
            flameTex = PixelCanvas.NewTexture(FW, FH);
            smokeTex = PixelCanvas.NewTexture(SW, SH);

            var mapPos = BeachLayout.ToMap(transform.position);      // đặt ở đâu trong scene thì lửa cháy ở đó
            MapPos = mapPos;
            flameSr = Make("Flames", flameTex, unlit, BaseX, BaseY, mapPos, BeachLayout.Order(mapPos.y + 6) + 1);
            smokeSr = Make("Smoke", smokeTex, lit, SBaseX, SBaseY, mapPos, BeachLayout.OrderSmoke);
        }

        SpriteRenderer flameSr, smokeSr;

        SpriteRenderer Make(string n, Texture2D tex, Material mat, float px, float py, Vector2 mapPos, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.position = BeachLayout.ToWorld(mapPos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelCanvas.MakeSprite(tex, px, py);
            sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return sr;
        }

        float R() => (float)rng.NextDouble();
        bool skipEmbers;

        public const int FlameW = FW, FlameH = FH, FlameBaseX = BaseX, FlameBaseY = BaseY;

        /// Chỉ công cụ Editor dùng: chạy mô phỏng lửa cũ (ở 15 lần/giây) rồi chụp `count` khung ngọn lửa cách nhau
        /// 1/fps giây (không kèm tàn lửa) → làm điểm khởi đầu cho sprite sheet vẽ tay. Mỗi khung: Color32[] FW×FH (hàng dưới trước).
        public static Color32[][] CaptureFlames(int count, float fps, int warmupSteps = 45)
        {
            var go = new GameObject("CampfireCapture") { hideFlags = HideFlags.HideAndDontSave };
            var fx = go.AddComponent<CampfireFx>();
            fx.enabled = false;
            fx.skipEmbers = true;
            fx.flameTex = PixelCanvas.NewTexture(FW, FH);
            fx.smokeTex = PixelCanvas.NewTexture(SW, SH);
            var res = new Color32[count][];
            float dt = 1f / Fps;
            int captured = 0;
            for (int step = 0; captured < count && step < 100000; step++)
            {
                fx.tick++;
                float t = fx.tick * dt;
                fx.Spawn(dt);
                Step(fx.licks, dt, 0f);
                Step(fx.embers, dt, 1f);
                Step(fx.smoke, dt, 0.5f);
                fx.DrawFlames(t);
                int at = warmupSteps + Mathf.RoundToInt(captured * Fps / fps);
                if (step == at) res[captured++] = fx.flameTex.GetPixels32();
            }
            Object.DestroyImmediate(fx.flameTex);
            Object.DestroyImmediate(fx.smokeTex);
            Object.DestroyImmediate(go);
            return res;
        }

        void Update()
        {
            if (flameSr == null) return;            // chưa Build (đảo đang dựng)
            // lửa ngoài khung hình: không mô phỏng, không cập nhật texture
            if (!flameSr.isVisible && !smokeSr.isVisible) return;
            timer += Time.deltaTime;
            if (timer < 1f / Fps) return;
            float dt = 1f / Fps;
            timer %= dt;
            tick++;
            float t = Time.time;

            Spawn(dt);
            Step(licks, dt, 0f);
            Step(embers, dt, 1f);
            Step(smoke, dt, 0.5f);
            DrawFlames(t);
            DrawSmoke();

            if (fireLight != null)
            {
                float n = Noise.Value1(t * 7f, 50) * 0.7f + Noise.Value1(t * 19f, 51) * 0.3f;
                fireLight.intensity = baseIntensity * (0.82f + n * 0.32f);
            }
        }

        void Spawn(float dt)
        {
            for (int i = 0; i < 3; i++)
                licks.Add(new P { x = (R() - 0.5f) * 8f, y = -3, vx = (R() - 0.5f) * 6f, vy = -(36 + R() * 30), life = 0, max = 0.25f + R() * 0.3f, seed = R() * 10 });
            if (R() < 0.45f)
                embers.Add(new P { x = (R() - 0.5f) * 6f, y = -6, vx = (R() - 0.5f) * 14f, vy = -(22 + R() * 26), life = 0, max = 1.4f + R() * 2.2f, seed = R() * 10 });
            if (R() < 0.6f)
                smoke.Add(new P { x = (R() - 0.5f) * 4f, y = -20, vx = 3f + R() * 4f, vy = -(9 + R() * 6), life = 0, max = 4f + R() * 3f, seed = R() * 10 });
        }

        static void Step(List<P> list, float dt, float wobble)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var p = list[i];
                p.life += dt;
                if (p.life >= p.max) { list.RemoveAt(i); continue; }
                p.x += (p.vx + Mathf.Sin(p.life * 4f + p.seed) * 8f * wobble) * dt;
                p.y += p.vy * dt;
                list[i] = p;
            }
        }

        static readonly Color32 White = C(255, 248, 214), Yellow = C(255, 214, 92), Orange = C(255, 142, 48), Red = C(226, 72, 40), Deep = C(150, 40, 36);

        static Color32 Heat(float h)
        {
            if (h > 0.82f) return White;
            if (h > 0.6f) return Yellow;
            if (h > 0.38f) return Orange;
            if (h > 0.16f) return Red;
            return Deep;
        }

        void DrawFlames(float t)
        {
            NativeArray<Color32> px = flameTex.GetPixelData<Color32>(0);
            for (int i = 0; i < px.Length; i++) px[i] = default;

            // than hồng dưới chân củi
            for (int dx = -7; dx <= 7; dx++)
                for (int dy = -2; dy <= 1; dy++)
                {
                    if (dx * dx / 49f + dy * dy / 4f > 1f) continue;
                    float h = Noise.Hash(dx, dy, 60 + tick / 2);
                    if (h > 0.35f) Put(px, BaseX + dx, BaseY + dy, h > 0.85f ? Yellow : h > 0.6f ? Orange : Red);
                }

            // lưỡi lửa chính
            for (int dx = -6; dx <= 6; dx++)
            {
                float n = Noise.Value1(t * 6f + dx * 0.9f, 61);
                float h = Mathf.Max(0f, (7 - Mathf.Abs(dx)) * 2.3f + (n - 0.45f) * 9f);
                int top = Mathf.RoundToInt(h);
                for (int k = 0; k <= top; k++)
                {
                    float rel = k / Mathf.Max(1f, h);
                    int sx = Mathf.RoundToInt(Mathf.Sin(k * 0.45f - t * 9f + dx) * 0.9f * rel);
                    float heat = 1f - rel * 0.95f - Mathf.Abs(dx) * 0.07f;
                    if (k == top && Noise.Hash(dx, k, 62 + tick) > 0.6f) continue;
                    Put(px, BaseX + dx + sx, BaseY - 2 - k, Heat(heat));
                }
            }

            // lưỡi lửa rời bay lên
            foreach (var p in licks)
            {
                float heat = 0.75f - p.life / p.max * 0.75f;
                int x = BaseX + Mathf.RoundToInt(p.x), y = BaseY + Mathf.RoundToInt(p.y);
                Put(px, x, y, Heat(heat));
                if (p.life / p.max < 0.4f) Put(px, x, y + 1, Heat(heat + 0.1f));
            }

            // tàn lửa (khi chụp khung cho sprite sheet thì bỏ – tàn lửa giờ là Particle System)
            if (!skipEmbers) foreach (var p in embers)
            {
                float k = p.life / p.max;
                bool blink = Noise.Hash((int)(p.seed * 100), tick, 63) > 0.25f;
                if (!blink) continue;
                Color32 c = k < 0.3f ? C(255, 230, 140) : k < 0.7f ? C(255, 156, 60) : C(200, 70, 40, 200);
                Put(px, BaseX + Mathf.RoundToInt(p.x), BaseY + Mathf.RoundToInt(p.y), c);
            }

            flameTex.Apply(false);
        }

        void DrawSmoke()
        {
            NativeArray<Color32> px = smokeTex.GetPixelData<Color32>(0);
            for (int i = 0; i < px.Length; i++) px[i] = default;
            foreach (var p in smoke)
            {
                float k = p.life / p.max;
                float density = (1f - k) * Mathf.Clamp01(k * 6f);
                int r = 1 + Mathf.RoundToInt(k * 3f);
                int cx = SBaseX + Mathf.RoundToInt(p.x), cy = SBaseY + Mathf.RoundToInt(p.y);
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = cx + dx, y = cy + dy;
                        if (density * 0.85f < Noise.Bayer(x, y)) continue;
                        Put(px, x, y, C(132, 134, 152, 120), SW, SH);
                    }
            }
            smokeTex.Apply(false);
        }

        static void Put(NativeArray<Color32> px, int x, int y, Color32 c, int w = FW, int h = FH)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[(h - 1 - y) * w + x] = c;
        }
    }
}
