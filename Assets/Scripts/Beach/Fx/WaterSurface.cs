using Unity.Collections;
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Mặt biển động vẽ từng pixel trên CPU:
    ///  - waterTex (lit): nước theo độ sâu, vệt sóng, bọt sóng tràn bờ, cát ướt, gợn quanh cọc/đá/phao.
    ///  - fxTex (unlit): ánh trăng lấp lánh, sao phản chiếu, sinh vật phát quang ở mép sóng.
    ///
    /// Hai texture chỉ to bằng khung hình camera (+ lề) và đi theo camera: biển rộng bao nhiêu
    /// thì mỗi khung hình vẫn chỉ vẽ phần đang nhìn thấy. Mọi phép tính đều theo toạ độ map
    /// nên mặt nước "đứng yên" trong thế giới dù cửa sổ vẽ di chuyển.
    /// </summary>
    public class WaterSurface : MonoBehaviour
    {
        const int TexW = BeachLayout.MaxViewW + 16;     // bề ngang vùng nhìn tối đa + lề
        const int TexH = 456;                       // đủ cho màn hình dọc rất dài (~180x440) + lề
        const float Fps = 30f;

        Texture2D waterTex, fxTex;
        Transform waterTr, fxTr;
        Camera cam;
        float[] edge, shoreC, sinC;
        bool[] adv;
        bool[] shadow;                              // mặt nạ bóng công trình, theo toạ độ thế giới
        int shadowX0, shadowY0, shadowW, shadowH;
        float timer;
        int tick;
        Vector3[] stars;
        int ox, oy;                                 // góc trên-trái (map px) của cửa sổ đang vẽ

        static readonly Color32[] Depth =
        {
            C(66, 158, 166), C(46, 124, 148), C(34, 94, 126), C(26, 70, 104), C(19, 54, 86), C(15, 44, 74)
        };
        static readonly float[] DepthEdge = { 6, 18, 40, 80, 150 };
        static readonly Color32 Crest = C(132, 204, 212), Foam = C(232, 246, 242), Foam2 = C(176, 224, 228);
        static readonly Color32 WetSand = C(66, 48, 38);
        static readonly Color32 Clear = C(0, 0, 0, 0);

        /// Mép dưới lớn nhất của mặt nước + cát ướt (map y): hàng nào thấp hơn thì chắc chắn trong suốt.
        const int WaterBottom = 236;

        public void Build(Material lit, Material unlit)
        {
            cam = BeachGame.Current != null ? BeachGame.Current.MainCamera : null;
            ResetFishingFx();
            if (UseGpu && TryBuildGpu()) return;

            // mặt nạ bóng công trình trên mặt nước
            shadowX0 = 0; shadowY0 = 0;                       // bóng công trình chỉ có quanh bến → mặt nạ nhỏ
            shadowW = BeachLayout.MapW + 16; shadowH = WaterBottom - shadowY0;
            shadow = new bool[shadowW * shadowH];
            foreach (var r in BeachLayout.WaterShadows)
                for (int y = (int)r.yMin; y < (int)r.yMax; y++)
                    for (int x = (int)r.xMin; x < (int)r.xMax; x++)
                    {
                        int sx = x - shadowX0, sy = y - shadowY0;
                        if (sx >= 0 && sy >= 0 && sx < shadowW && sy < shadowH) shadow[sy * shadowW + sx] = true;
                    }

            waterTex = PixelCanvas.NewTexture(TexW, TexH);
            fxTex = PixelCanvas.NewTexture(TexW, TexH);
            edge = new float[TexW];
            shoreC = new float[TexW];
            sinC = new float[TexW];
            adv = new bool[TexW];

            // sao phản chiếu rải khắp mặt biển (kể cả vùng biển mở rộng)
            var rng = new System.Random(3);
            stars = new Vector3[150];
            for (int i = 0; i < stars.Length; i++)
            {
                int x = rng.Next(BeachLayout.WorldX0 + 2, BeachLayout.WorldX0 + BeachLayout.WorldW - 2);
                int y = rng.Next(BeachLayout.WorldY0 + 2, (int)BeachLayout.Shore(x) - 26);
                stars[i] = new Vector3(x, y, (float)rng.NextDouble() * 10f);
            }

            waterTr = Make("Water", waterTex, lit, BeachLayout.OrderWater);
            fxTr = Make("WaterGlints", fxTex, unlit, BeachLayout.OrderWaterFx);
            Render(0);
        }

        Transform Make(string n, Texture2D tex, Material mat, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelCanvas.MakeSprite(tex, 0, 0);
            sr.sharedMaterial = mat;
            sr.sortingOrder = order;
            return go.transform;
        }

        void Update()
        {
            if (!gpu && waterTex == null) return;       // chưa Build (đảo đang dựng)
            if (gpu) { UpdateGpu(Time.time, Time.deltaTime); return; }
            timer += Time.deltaTime;
            if (timer < 1f / Fps) return;
            timer %= 1f / Fps;
            tick++;
            Render(Time.time);
        }

        // ---------------- chuyển đổi toạ độ map ↔ texture ----------------
        bool ToTex(int x, int y, out int i)
        {
            int tx = x - ox, ty = y - oy;
            i = 0;
            if (tx < 0 || ty < 0 || tx >= TexW || ty >= TexH) return false;
            i = (TexH - 1 - ty) * TexW + tx;
            return true;
        }

        float EdgeAt(int x) => (x - ox >= 0 && x - ox < TexW) ? edge[x - ox] : BeachLayout.WaterEdge(x, Time.time);

        void Render(float t)
        {
            // cửa sổ vẽ: căn giữa camera, toạ độ nguyên để giữ lưới pixel
            Vector2 c = cam != null ? BeachLayout.ToMap(cam.transform.position) : new Vector2(BeachLayout.MapW / 2f, 160);
            ox = Mathf.RoundToInt(c.x) - TexW / 2;
            oy = Mathf.RoundToInt(c.y) - TexH / 2;
            waterTr.position = BeachLayout.ToWorld(ox, oy);
            fxTr.position = waterTr.position;

            NativeArray<Color32> wp = waterTex.GetPixelData<Color32>(0);
            NativeArray<Color32> fp = fxTex.GetPixelData<Color32>(0);

            for (int i = 0; i < TexW; i++)
            {
                int x = ox + i;
                shoreC[i] = BeachLayout.Shore(x);
                sinC[i] = Mathf.Sin(x * 0.06f);
                edge[i] = shoreC[i] + BeachLayout.Wash(x, t);
                adv[i] = BeachLayout.WashAdvancing(x, t);
            }

            Vector2 boat = new Vector2(BoatState.x, BoatState.y);
            var rocks = BeachLayout.SeaRocks;

            for (int j = 0; j < TexH; j++)
            {
                int y = oy + j;
                int row = (TexH - 1 - j) * TexW;     // texture: hàng 0 ở dưới
                if (y >= WaterBottom)
                {
                    for (int i = 0; i < TexW; i++) { wp[row + i] = Clear; fp[row + i] = Clear; }
                    continue;
                }
                int sy = y - shadowY0;
                for (int i = 0; i < TexW; i++)
                {
                    int x = ox + i;
                    int idx = row + i;
                    float b = Noise.Bayer(x, y);
                    Color32 fx = Clear;
                    Color32 col;
                    float e = edge[i];

                    if (y < e)
                    {
                        float d = shoreC[i] - y;          // độ sâu tương đối
                        float de = e - y;                 // khoảng cách tới mép sóng
                        float dd = d + (b - 0.5f) * 7f;
                        int band = 0;
                        while (band < DepthEdge.Length && dd > DepthEdge[band]) band++;
                        col = Depth[band];

                        // vệt sóng chạy vào bờ
                        float cr = Mathf.Sin(y * 0.22f - t * 1.8f + 1.4f * sinC[i] + x * 0.004f);
                        if (cr > 0.93f && Noise.Hash(x >> 2, y >> 1, 31) > 0.3f)
                            col = d < 16 ? Foam2 : Lerp(col, Crest, 0.45f);
                        else if (cr > 0.86f && d < 12 && Noise.Hash(x, y, 32 + tick / 4) > 0.5f)
                            col = Lerp(col, Crest, 0.5f);

                        if (Noise.Hash(x, y, 33 + tick / 5) > 0.997f) col = Lerp(col, Crest, 0.6f);

                        // bọt sóng ở mép
                        if (de < 1.4f) col = Foam;
                        else if (de < 3.2f && Noise.Hash(x, y, 34 + tick / 6) > 0.4f) col = Foam2;

                        // đá ngầm và bọt quanh đá
                        for (int ri = 0; ri < rocks.Length; ri++)
                        {
                            if (BeachLayout.RockGone[ri]) continue;
                            var r = rocks[ri];
                            float rx = x - r.x, ry = (y - r.y) * 1.25f;
                            if (rx * rx + ry * ry > (r.z + 6f) * (r.z + 6f)) continue;
                            float rd = Mathf.Sqrt(rx * rx + ry * ry);
                            float ring = r.z + 1.6f + Mathf.Sin(t * 2.2f + Mathf.Atan2(ry, rx) * 3f) * 0.9f;
                            if (rd < ring) col = Noise.Hash(x, y, 35 + tick / 4) > 0.3f ? Foam : Foam2;
                            else if (rd < ring + 3f && cr > 0.7f) col = Lerp(col, Crest, 0.5f);
                        }

                        // bóng bến & thuyền đổ trên nước
                        int sx = x - shadowX0;
                        if (sy >= 0 && sx >= 0 && sx < shadowW && sy < shadowH && shadow[sy * shadowW + sx])
                            col = Mul(col, 0.55f);
                        float bx = (x - boat.x - 2) / 8.5f, by = (y - boat.y - 3) / 17f;
                        if (bx * bx + by * by < 1f) col = Mul(col, 0.6f);

                        col.a = 255;

                        // ----- FX phát sáng -----
                        // sinh vật phát quang khi sóng đánh vào
                        if (de < 4f && adv[i] && Noise.Hash(x, y, 37 + tick / 2) > 0.955f)
                            fx = C(96, 255, 226);
                        else if (d < 14 && cr > 0.9f && Noise.Hash(x, y, 38 + tick / 3) > 0.93f)
                            fx = C(70, 230, 210, 210);
                    }
                    else
                    {
                        // cát ướt (vẽ đè lên sprite cát nền)
                        float wet = Mathf.Clamp01((shoreC[i] + 12.5f - y) / 11f) + (b - 0.5f) * 0.3f;
                        col = Clear;
                        if (wet > 0.66f) col = C(WetSand.r, WetSand.g, WetSand.b, 112);
                        else if (wet > 0.33f) col = C(WetSand.r, WetSand.g, WetSand.b, 74);
                        else if (wet > 0.05f) col = C(WetSand.r, WetSand.g, WetSand.b, 36);
                        // vệt bọt còn sót khi nước rút
                        float trail = y - e;
                        if (trail < 2f && !adv[i] && Noise.Hash(x >> 1, y, 39 + tick / 8) > 0.55f)
                            col = C(222, 236, 232, 150);
                    }

                    wp[idx] = col;
                    fp[idx] = fx;
                }
            }

            // gợn tròn quanh cọc bến
            int[] posts = BeachArt.DockPostRows();
            for (int k = 0; k < posts.Length; k++)
            {
                float py = BeachArt.DockSpriteY + 4 + posts[k] + 5;
                Ripple(wp, BeachArt.DockSpriteX + 2, py, t * 4f + k * 1.3f, 5f);
                Ripple(wp, BeachArt.DockSpriteX + BeachLayout.DockX1 - BeachLayout.DockX0 + 4, py, t * 4f + k * 2.1f, 5f);
            }
            foreach (var s in BeachLayout.Stilts) Ripple(wp, s.x, s.y, t * 4f + s.x * 0.37f, 5f);
            // gợn quanh phao câu (càng mạnh khi cá rỉa / cắn)
            if (BobberActive)
            {
                float sp = 3f + BobberAgitation * 4f, rr = 7f + BobberAgitation * 3f;
                Ripple(wp, BobberPos.x, BobberPos.y + 1, t * sp, rr);
                Ripple(wp, BobberPos.x, BobberPos.y + 1, t * sp + rr * 0.5f, rr);
            }
            // vòng sóng lan ra khi có vật rơi xuống nước
            for (int k = splashes.Count - 1; k >= 0; k--)
            {
                var s = splashes[k];
                float age = t - s.z;
                if (age > 1.4f || age < 0) { splashes.RemoveAt(k); continue; }
                float r = 2f + age * 13f * s.w;
                SplashRing(wp, fp, s.x, s.y, r, 1f - age / 1.4f);
                if (age > 0.25f) SplashRing(wp, fp, s.x, s.y, r * 0.55f, 1f - age / 1.4f);
            }
            // giọt nước bắn (bay theo trục z, rơi lại mặt nước)
            float dt = 1f / Fps;
            for (int k = drops.Count - 1; k >= 0; k--)
            {
                var d = drops[k];
                d.vz -= 260f * dt;
                d.z += d.vz * dt;
                d.x += d.vx * dt;
                d.y += d.vy * dt;
                if (d.z < 0) { drops.RemoveAt(k); continue; }
                drops[k] = d;
                if (ToTex(Mathf.RoundToInt(d.x), Mathf.RoundToInt(d.y - d.z), out int di))
                    fp[di] = d.glow ? C(110, 255, 230) : C(214, 236, 246, 230);
            }

            // sao phản chiếu
            foreach (var s in stars)
            {
                int sx = (int)s.x, sy2 = (int)s.y;
                if (!ToTex(sx, sy2, out int si)) continue;
                float tw = Mathf.Sin(t * (1.5f + s.z * 0.2f) + s.z);
                if (tw < 0.1f) continue;
                if (sy2 >= EdgeAt(sx)) continue;
                byte a = (byte)(120 + tw * 135);
                fp[si] = C(200, 214, 255, a);
                if (tw > 0.85f && s.z > 7f)
                {
                    if (ToTex(sx - 1, sy2, out int l)) fp[l] = C(160, 180, 255, 120);
                    if (ToTex(sx + 1, sy2, out int rI)) fp[rI] = C(160, 180, 255, 120);
                }
            }

            waterTex.Apply(false);
            fxTex.Apply(false);
        }

        void Ripple(NativeArray<Color32> wp, float cx, float cy, float phase, float maxR)
        {
            float r = 1.5f + Mathf.Repeat(phase, maxR);
            float fade = 1f - (r - 1.5f) / maxR;
            int n = Mathf.CeilToInt(r * 5f);
            for (int k = 0; k < n; k++)
            {
                if (Noise.Hash(k, (int)phase, 40) > fade + 0.15f) continue;
                float a = k / (float)n * Mathf.PI * 2f;
                int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * r);
                int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * r * 0.55f);
                if (!ToTex(x, y, out int i) || y >= edge[x - ox]) continue;
                wp[i] = Lerp(wp[i], Crest, 0.7f);
            }
        }

        void SplashRing(NativeArray<Color32> wp, NativeArray<Color32> fp, float cx, float cy, float r, float fade)
        {
            int n = Mathf.CeilToInt(r * 6f);
            for (int k = 0; k < n; k++)
            {
                if (Noise.Hash(k, (int)(r * 3), 41) > fade + 0.2f) continue;
                float a = k / (float)n * Mathf.PI * 2f;
                int x = Mathf.RoundToInt(cx + Mathf.Cos(a) * r);
                int y = Mathf.RoundToInt(cy + Mathf.Sin(a) * r * 0.55f);
                if (!ToTex(x, y, out int i) || y >= edge[x - ox]) continue;
                wp[i] = Lerp(wp[i], Foam, 0.75f);
                if (Noise.Hash(k, (int)(r * 5), 42) > 0.86f) fp[i] = C(100, 255, 226, (byte)(255 * fade));
            }
        }

        public static float BoatBob(float t) => Mathf.Round(Mathf.Sin(t * 1.3f) * 1.2f);

        // =====================================================================
        //  CHẾ ĐỘ GPU – mặt nước tính trong shader (Assets/Resources/Shaders/BeachWater.hlsl)
        // =====================================================================
        /// Tắt đi để quay về vẽ mặt nước bằng CPU (chậm hơn nhiều, chỉ để dự phòng / so sánh).
        public static bool UseGpu = true;

        const int MaxRings = 64, MaxDrops = 64, MaxShadows = 8, MaxRocks = 48;

        /// Thuyền: xy vị trí (map px), zw hướng mũi (cos, sin). Do Boat cập nhật mỗi khung hình.
        public static Vector4 BoatState = new Vector4(-9999, -9999, 1, 0);
        /// Nửa dài / nửa rộng bóng thuyền trên mặt nước (thuyền to → bóng to).
        public static Vector2 BoatSize = new Vector2(16f, 8.5f);
        bool gpu;

        // ===================== Giao diện mặt biển (chỉnh trong Inspector) =====================
        [Header("Mặt biển GPU – màu & vật liệu")]
        [Tooltip("Bảng màu nước 16×2 px (Assets/Art/Water/WaterPalette.png). Tô lại bằng Aseprite là cả biển đổi theo. " +
                 "Hàng trên: 0–5 nông→sâu, 6 ngọn sóng, 7 bọt, 8 bọt nhạt, 9 cát ướt, 10 cát ướt Đảo Băng, 11 vệt bọt trên cát, " +
                 "12 sóng dữ sát mép biển, 13–15 băng trôi (thường/bóng/sáng). Hàng dưới: 0 giọt phát sáng, 1 giọt nước, " +
                 "2–3 lấp lánh, 4 bọt phát sáng, 5 sóng phát sáng, 6 vòng gợn phát sáng. Phải bật Read/Write khi import.")]
        [SerializeField] Texture2D palette;
        [Tooltip("Vật liệu lớp nước (shader Beach/WaterLit). Trống = tạo tạm lúc chạy.")]
        [SerializeField] Material waterMaterial;
        [Tooltip("Vật liệu lớp lấp lánh / phát sáng (shader Beach/WaterGlints). Trống = tạo tạm lúc chạy.")]
        [SerializeField] Material glintMaterial;
        [Tooltip("Nhịp 'khung' của bọt sóng nhấp nháy (lần / giây) – càng thấp càng giống pixel art cổ điển.")]
        [SerializeField] float tickRate = 30f;

        [System.Serializable]
        public struct ZoneTint
        {
            public string name;
            [Tooltip("Màu nhân thêm vào nước (trắng = không đổi).")] public Color tint;
            [Tooltip("Bắt đầu sẫm từ mét thứ…")] public float startMeters;
            [Tooltip("Chuyển dần trong chừng này mét.")] public float lengthMeters;
            public ZoneTint(string n, float r, float g, float b, float start, float len) { name = n; tint = new Color(r, g, b, 1f); startMeters = start; lengthMeters = len; }
        }
        [Tooltip("Nước sẫm dần theo khoảng cách tới bến. 0–2 Đảo Dừa · 3 Đảo Băng (màu gốc, không dùng mét) · 4–5 Đảo Băng.")]
        [SerializeField] ZoneTint[] zoneTints =
        {
            new ZoneTint("Đảo Dừa – Biển khơi", 0.72f, 0.78f, 0.9f, 180f, 2100f),
            new ZoneTint("Đảo Dừa – Biển sâu", 0.75f, 0.75f, 0.82f, 2400f, 2100f),
            new ZoneTint("Đảo Dừa – Vực thẳm (tím thẫm)", 0.62f, 0.55f, 0.78f, 4500f, 1800f),
            new ZoneTint("Đảo Băng – màu gốc nước giá", 0.74f, 0.9f, 1.04f, 0f, 1f),
            new ZoneTint("Đảo Băng – xa bờ", 0.7f, 0.74f, 0.92f, 120f, 1500f),
            new ZoneTint("Đảo Băng – Vực Giá", 0.72f, 0.7f, 0.86f, 2500f, 2500f),
        };

        /// Bảng màu mặc định (= màu cũ viết cứng trong shader) – dùng khi chưa có PNG và để công cụ Editor xuất PNG.
        public static readonly Color32[] DefaultPalette =
        {
            new Color32(66, 158, 166, 255), new Color32(46, 124, 148, 255), new Color32(34, 94, 126, 255), new Color32(26, 70, 104, 255),
            new Color32(19, 54, 86, 255), new Color32(15, 44, 74, 255), new Color32(132, 204, 212, 255), new Color32(232, 246, 242, 255),
            new Color32(176, 224, 228, 255), new Color32(66, 48, 38, 255), new Color32(92, 116, 150, 255), new Color32(222, 236, 232, 255),
            new Color32(10, 26, 48, 255), new Color32(196, 220, 238, 255), new Color32(140, 176, 206, 255), new Color32(232, 244, 252, 255),
            new Color32(110, 255, 230, 255), new Color32(214, 236, 246, 230), new Color32(200, 214, 255, 255), new Color32(160, 180, 255, 120),
            new Color32(96, 255, 226, 255), new Color32(70, 230, 210, 210), new Color32(100, 255, 226, 255), new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0),
            new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0),
        };

        static readonly int idPal = Shader.PropertyToID("_BW_Pal"), idTint = Shader.PropertyToID("_BW_Tint"), idTintRange = Shader.PropertyToID("_BW_TintRange");

        /// Gửi bảng màu + độ sẫm vùng biển lên shader (gọi lúc dựng và khi chỉnh Inspector lúc đang Play).
        void SendStyle()
        {
            var pal = new Vector4[32];
            Color32[] src = DefaultPalette;
            if (palette != null && palette.isReadable && palette.width >= 16)
            {
                var px = palette.GetPixels32();            // hàng dưới cùng của texture = hàng 1 trong ảnh (ảnh vẽ từ trên xuống)
                int w = palette.width, h = palette.height;
                src = new Color32[32];
                for (int i = 0; i < 32; i++)
                {
                    int row = i / 16, x = i % 16;
                    int ty = h - 1 - Mathf.Min(row, h - 1);
                    src[i] = px[ty * w + x];
                }
            }
            else if (palette != null) Debug.LogWarning("[BienDao] WaterPalette.png chưa bật Read/Write – dùng màu mặc định.");
            for (int i = 0; i < 32; i++) pal[i] = new Vector4(src[i].r / 255f, src[i].g / 255f, src[i].b / 255f, src[i].a / 255f);
            Shader.SetGlobalVectorArray(idPal, pal);
            var t = new Vector4[6]; var r = new Vector4[6];
            for (int i = 0; i < 6; i++)
            {
                var z = zoneTints != null && i < zoneTints.Length ? zoneTints[i] : new ZoneTint("", 1, 1, 1, 0, 1);
                t[i] = new Vector4(z.tint.r, z.tint.g, z.tint.b, 1f);
                r[i] = new Vector4(z.startMeters, Mathf.Max(1f, z.lengthMeters), 0f, 0f);
            }
            Shader.SetGlobalVectorArray(idTint, t);
            Shader.SetGlobalVectorArray(idTintRange, r);
        }

        void OnValidate() { if (Application.isPlaying && gpu) SendStyle(); }

        readonly Vector4[] ringBuf = new Vector4[MaxRings];
        readonly Vector4[] dropBuf = new Vector4[MaxDrops];
        int ringCount;

        static readonly int idTime = Shader.PropertyToID("_BW_Time"), idTick = Shader.PropertyToID("_BW_Tick");
        static readonly int idCounts = Shader.PropertyToID("_BW_Counts"), idBoat = Shader.PropertyToID("_BW_Boat");
        static readonly int idMoon = Shader.PropertyToID("_BW_Moon"), idRings = Shader.PropertyToID("_BW_Rings");
        static readonly int idDrops = Shader.PropertyToID("_BW_Drops"), idShadows = Shader.PropertyToID("_BW_Shadows");
        static readonly int idRocks = Shader.PropertyToID("_BW_Rocks");

        bool TryBuildGpu()
        {
            var litShader = Shader.Find("Beach/WaterLit");
            var fxShader = Shader.Find("Beach/WaterGlints");
            if (litShader == null || fxShader == null || !litShader.isSupported || !fxShader.isSupported)
            {
                Debug.LogWarning("[Beach] Shader mặt nước GPU không dùng được trên máy này – chuyển sang vẽ bằng CPU.");
                return false;
            }

            // một tấm phủ toàn bộ vùng biển (+ dải cát ướt, + khoảng trống cho giọt nước bắn)
            var white = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            white.SetPixel(0, 0, Color.white);
            white.Apply(false, true);
            var quad = Sprite.Create(white, new Rect(0, 0, 1, 1), new Vector2(0, 1), 1f, 0, SpriteMeshType.FullRect);
            float x0 = BeachLayout.WorldX0, y0 = BeachLayout.WorldY0, y1 = BeachLayout.WorldY0 + BeachLayout.WorldH;
            Vector3 scale = new Vector3(BeachLayout.WorldW / (float)BeachLayout.PPU, (y1 - y0) / BeachLayout.PPU, 1f);
            waterTr = MakeGpu("Water", quad, waterMaterial != null ? waterMaterial : new Material(litShader), BeachLayout.OrderWater, x0, y0, scale);
            fxTr = MakeGpu("WaterGlints", quad, glintMaterial != null ? glintMaterial : new Material(fxShader), BeachLayout.OrderWaterFx, x0, y0, scale);
            SendStyle();

            // dữ liệu tĩnh: bóng công trình, đá ngầm
            var shadows = new Vector4[MaxShadows];
            int ns = 0;
            foreach (var r in BeachLayout.WaterShadows)
                if (ns < MaxShadows) shadows[ns++] = new Vector4(r.xMin, r.yMin, r.xMax, r.yMax);
            // đá ngầm: biển rộng nên mỗi khung hình chỉ gửi cho shader những hòn gần camera (xem UpdateGpu)
            rockBuf = new Vector4[MaxRocks];
            Shader.SetGlobalVectorArray(idShadows, shadows);
            Shader.SetGlobalVectorArray(idRocks, rockBuf);
            Shader.SetGlobalVector(idMoon, new Vector4(BeachLayout.MoonX, 0, 0, 0));

            Shader.SetGlobalFloat("_BW_PxPerM", BeachLayout.PxPerMeter);
            Shader.SetGlobalVector("_BW_Ice", new Vector4(Islands.IsIce ? 1f : 0f, 0f, 0f, 0f));
            Shader.SetGlobalVector("_BW_Dip", new Vector4(BeachLayout.ShoreDipL, BeachLayout.ShoreDipR, 0, 0));
            gpuStatic = new Vector2(ns, 0);

            gpu = true;
            UpdateGpu(0f, 0f);
            return true;
        }

        Vector2 gpuStatic;
        Vector4[] rockBuf;
        Vector2 rockCam;
        int rockVer = -1;
        int rockCount = -1;

        Transform MakeGpu(string n, Sprite s, Material m, int order, float x, float y, Vector3 scale)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            go.transform.position = BeachLayout.ToWorld(x, y);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            return go.transform;
        }

        void AddRing(float x, float y, float r, float fade, int kind)
        {
            if (ringCount >= MaxRings || fade <= 0f) return;
            ringBuf[ringCount++] = new Vector4(x, y, r, kind * 2f + Mathf.Clamp01(fade));
        }

        void AddRipple(float cx, float cy, float phase, float maxR)
        {
            float r = 1.5f + Mathf.Repeat(phase, maxR);
            AddRing(cx, cy, r, 1f - (r - 1.5f) / maxR, 0);
        }

        void UpdateGpu(float t, float dt)
        {
            Shader.SetGlobalFloat(idTime, t);
            Shader.SetGlobalFloat(idTick, Mathf.Floor(t * tickRate));
            Shader.SetGlobalVector(idBoat, BoatState);
            Shader.SetGlobalVector("_BW_BoatSize", new Vector4(Mathf.Max(1f, BoatSize.x), Mathf.Max(1f, BoatSize.y), 0, 0));
            // vùng biển hiện được đi (co giãn theo thuyền) – để vẽ dải sóng dữ ở mép
            Shader.SetGlobalFloat("_BW_SeaBot", BeachLayout.SeaBotY);      // gửi mỗi khung: chỉnh SeaArea lúc Play thấy ngay
            Shader.SetGlobalFloat("_BW_Port", BeachLayout.PortY);
            Shader.SetGlobalVector("_BW_Sea", new Vector4(BeachLayout.SeaCX, BeachLayout.SeaTopY, BeachLayout.SeaHalfAt(BeachLayout.SeaTopY), BeachLayout.SeaHalfBot));

            // ---- đá ngầm trong tầm nhìn (shader chỉ lặp qua vài hòn thay vì cả trăm hòn) ----
            Vector2 camMap = cam != null ? BeachLayout.ToMap(cam.transform.position) : new Vector2(BeachLayout.SeaCX, 160);
            if (rockCount < 0 || rockVer != BeachLayout.RockVersion || (camMap - rockCam).sqrMagnitude > 24f * 24f)
            {
                rockCam = camMap;
                rockVer = BeachLayout.RockVersion;
                rockCount = 0;
                float rx = BeachLayout.RefW / 2f + 50f, ry = (cam != null ? cam.orthographicSize * BeachLayout.PPU : 160f) + 50f;
                var all = BeachLayout.SeaRocks;
                for (int i = 0; i < all.Length && rockCount < MaxRocks; i++)
                    if (!BeachLayout.RockGone[i] && Mathf.Abs(all[i].y - camMap.y) < ry && Mathf.Abs(all[i].x - camMap.x) < rx)
                        rockBuf[rockCount++] = new Vector4(all[i].x, all[i].y, all[i].z, 0);
                Shader.SetGlobalVectorArray(idRocks, rockBuf);
                gpuStatic.y = rockCount;
            }

            // ---- vòng gợn: cọc bến, cọc nhà bè, phao, vật rơi xuống nước ----
            ringCount = 0;
            int[] posts = BeachArt.DockPostRows();
            for (int k = 0; k < posts.Length; k++)
            {
                float py = BeachArt.DockSpriteY + 4 + posts[k] + 5;
                AddRipple(BeachArt.DockSpriteX + 2, py, t * 4f + k * 1.3f, 5f);
                AddRipple(BeachArt.DockSpriteX + BeachLayout.DockX1 - BeachLayout.DockX0 + 4, py, t * 4f + k * 2.1f, 5f);
            }
            foreach (var s in BeachLayout.Stilts) AddRipple(s.x, s.y, t * 4f + s.x * 0.37f, 5f);
            if (BobberActive)
            {
                float sp = 3f + BobberAgitation * 4f, rr = 7f + BobberAgitation * 3f;
                AddRipple(BobberPos.x, BobberPos.y + 1, t * sp, rr);
                AddRipple(BobberPos.x, BobberPos.y + 1, t * sp + rr * 0.5f, rr);
            }
            for (int k = splashes.Count - 1; k >= 0; k--)
            {
                var s = splashes[k];
                float age = t - s.z;
                if (age > 1.4f || age < 0) { splashes.RemoveAt(k); continue; }
                float r = 2f + age * 13f * s.w, fade = 1f - age / 1.4f;
                AddRing(s.x, s.y, r, fade, 1);
                if (age > 0.25f) AddRing(s.x, s.y, r * 0.55f, fade, 1);
            }
            Shader.SetGlobalVectorArray(idRings, ringBuf);

            // ---- giọt nước bắn ----
            int nd = 0;
            for (int k = drops.Count - 1; k >= 0; k--)
            {
                var d = drops[k];
                d.vz -= 260f * dt;
                d.z += d.vz * dt;
                d.x += d.vx * dt;
                d.y += d.vy * dt;
                if (d.z < 0) { drops.RemoveAt(k); continue; }
                drops[k] = d;
                if (nd < MaxDrops) dropBuf[nd++] = new Vector4(Mathf.Round(d.x), Mathf.Round(d.y - d.z), d.glow ? 1f : 0f, 0f);
            }
            Shader.SetGlobalVectorArray(idDrops, dropBuf);
            Shader.SetGlobalVector(idCounts, new Vector4(ringCount, nd, gpuStatic.x, gpuStatic.y));
        }

        // ---------------- Phao câu & bọt nước ----------------
        public static bool BobberActive;
        public static Vector2 BobberPos;
        /// 0 = yên, 1 = cá rỉa mồi, 2 = cá cắn câu
        public static float BobberAgitation;

        struct Drop { public float x, y, z, vx, vy, vz; public bool glow; }
        static readonly System.Collections.Generic.List<Vector4> splashes = new System.Collections.Generic.List<Vector4>();
        static readonly System.Collections.Generic.List<Drop> drops = new System.Collections.Generic.List<Drop>();

        /// Tạo vòng sóng + giọt nước bắn tại vị trí (map px). strength ~ 0.6..1.5
        public static void Splash(Vector2 p, float strength, int dropCount)
        {
            splashes.Add(new Vector4(p.x, p.y, Time.time, strength));
            for (int i = 0; i < dropCount; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float sp = (10f + Random.value * 22f) * strength;
                drops.Add(new Drop
                {
                    x = p.x, y = p.y, z = 1,
                    vx = Mathf.Cos(a) * sp, vy = Mathf.Sin(a) * sp * 0.5f,
                    vz = (45f + Random.value * 55f) * strength,
                    glow = Random.value < 0.35f
                });
            }
        }

        static void ResetFishingFx()
        {
            BobberActive = false;
            BobberAgitation = 0;
            splashes.Clear();
            drops.Clear();
        }
    }
}
