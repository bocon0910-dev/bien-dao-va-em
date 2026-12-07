using UnityEngine;

namespace Beach
{
    /// <summary>
    /// Mặt biển động tính hoàn toàn trong shader (GPU, Assets/Data/Shaders/BeachWater.hlsl):
    ///  - lớp "Water" (lit): nước theo độ sâu, vệt sóng, bọt sóng tràn bờ, cát ướt, gợn quanh cọc/đá/phao.
    ///  - lớp "WaterGlints" (unlit): ánh trăng lấp lánh, sao phản chiếu, sinh vật phát quang ở mép sóng.
    /// Hai SpriteRenderer (con của object này) cùng sprite 1x1 trắng đều đặt sẵn trong scene – menu
    /// BienDao/Đưa vào scene/Mặt biển → hai lớp renderer. Script chỉ căn vị trí / cỡ và gửi tham số cho shader.
    /// </summary>
    public class WaterSurface : MonoBehaviour
    {
        Transform waterTr, fxTr;
        Camera cam;

        /// Chữ ký cũ giữ nguyên (lit/unlit không còn dùng: vật liệu nước nằm ở ô Water Material / Glint Material).
        public void Build(Material lit, Material unlit)
        {
            cam = BeachGame.Current != null ? BeachGame.Current.MainCamera : null;
            ResetFishingFx();
            TryBuildGpu();
        }

        void Update()
        {
            if (!gpu) return;                       // chưa Build (đảo đang dựng) hoặc thiếu ô Inspector
            UpdateGpu(Time.time, Time.deltaTime);
        }


        public static float BoatBob(float t) => Mathf.Round(Mathf.Sin(t * 1.3f) * 1.2f);

        // =====================================================================
        //  CHẾ ĐỘ GPU – mặt nước tính trong shader (Assets/Data/Shaders/BeachWater.hlsl)
        // =====================================================================
        /// Không còn dùng (mặt nước luôn vẽ bằng GPU) – giữ để BeachGame / công cụ cũ vẫn biên dịch.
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
        [Tooltip("Vật liệu lớp nước (shader Beach/WaterLit, Assets/Art/Water/Water.mat). Bắt buộc.")]
        [SerializeField] Material waterMaterial;
        [Tooltip("Vật liệu lớp lấp lánh / phát sáng (shader Beach/WaterGlints, Assets/Art/Water/WaterGlints.mat). Bắt buộc.")]
        [SerializeField] Material glintMaterial;
        [Header("Mặt biển GPU – hai lớp renderer đặt sẵn")]
        [Tooltip("SpriteRenderer lớp nước (object con 'Water'). Sprite = WaterQuad.png; vị trí / cỡ / vật liệu do script đặt.")]
        [SerializeField] SpriteRenderer waterRenderer;
        [Tooltip("SpriteRenderer lớp lấp lánh (object con 'WaterGlints'). Sprite = WaterQuad.png.")]
        [SerializeField] SpriteRenderer glintRenderer;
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


        /// Bảng màu mặc định (= màu cũ viết cứng trong shader) – chỉ để công cụ Editor xuất WaterPalette.png lần đầu.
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
        bool SendStyle()
        {
            if (palette == null) { AssetLink.Missing("WaterSurface → Palette (Assets/Art/Water/WaterPalette.png)"); return false; }
            if (!palette.isReadable || palette.width < 16)
            {
                Debug.LogError("[BienDao] WaterPalette.png phải bật Read/Write và rộng ≥ 16 px – mặt biển tắt.");
                return false;
            }
            var pal = new Vector4[32];
            var px = palette.GetPixels32();            // hàng dưới cùng của texture = hàng 1 trong ảnh (ảnh vẽ từ trên xuống)
            int w = palette.width, h = palette.height;
            for (int i = 0; i < 32; i++)
            {
                int row = i / 16, x = i % 16;
                int ty = h - 1 - Mathf.Min(row, h - 1);
                Color32 c = px[ty * w + x];
                pal[i] = new Vector4(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
            }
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
            return true;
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
            if (waterRenderer == null || glintRenderer == null)
            {
                Debug.LogError("[BienDao] WaterSurface → Water Renderer / Glint Renderer trống (kéo hai object con 'Water' / 'WaterGlints' vào) – chạy menu BienDao/Đưa vào scene/Mặt biển → hai lớp renderer. Mặt biển tắt.");
                return false;
            }
            if (waterRenderer.sprite == null || glintRenderer.sprite == null)
            {
                Debug.LogError("[BienDao] Renderer 'Water' / 'WaterGlints' chưa có sprite (Assets/Art/Water/WaterQuad.png) – mặt biển tắt.");
                return false;
            }
            if (waterMaterial == null || glintMaterial == null)
            {
                AssetLink.Missing("WaterSurface → Water Material / Glint Material (Assets/Art/Water/Water.mat, WaterGlints.mat)");
                return false;
            }
            if (!SendStyle()) return false;

            // một tấm phủ toàn bộ vùng biển (+ dải cát ướt, + khoảng trống cho giọt nước bắn)
            float x0 = BeachLayout.WorldX0, y0 = BeachLayout.WorldY0, y1 = BeachLayout.WorldY0 + BeachLayout.WorldH;
            Vector3 scale = new Vector3(BeachLayout.WorldW / (float)BeachLayout.PPU, (y1 - y0) / BeachLayout.PPU, 1f);
            waterTr = SetupGpu(waterRenderer, waterMaterial, BeachLayout.OrderWater, x0, y0, scale);
            fxTr = SetupGpu(glintRenderer, glintMaterial, BeachLayout.OrderWaterFx, x0, y0, scale);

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

        /// Căn renderer đặt sẵn: vị trí + cỡ phủ vùng biển, vật liệu, thứ tự vẽ.
        Transform SetupGpu(SpriteRenderer sr, Material m, int order, float x, float y, Vector3 scale)
        {
            var tr = sr.transform;
            tr.position = BeachLayout.ToWorld(x, y);
            tr.localScale = scale;
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            return tr;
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
