using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Beach.Pixel;

namespace Beach.UI
{
    /// <summary>
    /// Căn phòng bên trong thủy cung, tách lớp (AquariumArt):
    ///   phòng + nước nền → rong phía sau (đung đưa) → đá / san hô → rong phía trước (đung đưa) → CÁ → BONG BÓNG
    ///   → tia sáng / vệt sáng trên cát → khung kính → vệt sáng trượt trên kính → vệt sáng gợn trên sàn → dấu đích trên sàn
    ///   → đồ đạc + nhân vật (xếp theo chiều sâu – đứng sau đồ thì bị che) → quầng sáng của bể (hắt lên mọi thứ gần bể).
    /// Đồ đạc có vùng chặn: nhân vật tìm đường vòng (lưới 3 px). Đi sát chậu cây thì lá rung.
    /// Toạ độ "phòng" = canvas 180×400 của AquariumArt; đặt giữa màn hình (camera).
    ///
    /// Hiệu năng: mọi hình trong phòng nằm chung MỘT tấm atlas (đã cắt viền trong suốt) → các lớp liền thứ tự vẽ được gộp
    /// thành vài draw call, quad nhỏ nên ít tô đè. Art dựng từng phần theo ngân sách thời gian (BuildArt) – lúc màn hình
    /// loading, không đơ khi bước vào. Mỗi khung hình chỉ đổi sprite / vị trí bong bóng, không cấp phát bộ nhớ.
    /// </summary>
    public class AquariumRoom
    {
        /// Dấu trên sàn (vòng đích, chấm đường đi): trên sàn / vệt sáng, dưới mọi thứ đứng trên sàn.
        public const int FloorDecalOrder = 2921;
        const int OBack = 2900, OKelpRear = 2901, ODecor = 2902, OKelp = 2903, OBubble = 2916, OLight = 2917,
                  OGlass = 2918, OGlare = 2919, OCaustic = 2920, ODepth = 2930, OGlow = 3135;
        /// Thứ tự vẽ của con cá đầu tiên (các con sau +1… – nằm trên rong / san hô, dưới bong bóng).
        public const int FishOrder0 = 2904;
        const int MaxBubbles = 30, Cell = 3;

        /// Mép dưới vùng nhìn thấy (toạ độ phòng) – màn hình thấp (9:16) không thấy hết sàn; không cho đi ra ngoài khung hình.
        public static float ViewBottom = AquariumArt.FloorBottomY;

        /// Các lớp đặt sẵn trong scene (Hierarchy: Main Camera/AquariumRoom/…). Thiếu thì tự tạo như cũ.
        [System.Serializable]
        public class SceneRefs
        {
            public SpriteRenderer back, kelpRear, decor, kelp, light, glass, glare, caustic, glow;
            public SpriteRenderer[] props, bubbles;
        }

        SpriteRenderer back, glow, decor, kelpRear, kelp, light, glass, glare, caustic;
        /// Lớp nào có Animator (clip lặp trong scene) thì code không đổi hình của lớp đó nữa.
        Animator animKelp, animKelpRear, animLight, animCaustic;
        SpriteRenderer[] fixedLayers, props, bubbleSr;
        Sprite[] kelpRearF, kelpF, lightF, glareF, causticF, bubbleS;
        Sprite[][] propF;
        float[] rustleT;
        RuntimeAtlas atlas;

        /// Hình dùng ngoài lớp phòng nhưng nằm chung atlas (dấu đích, huy hiệu "ra ngoài") – có sau khi BuildArt xong.
        public Sprite[] RingFrames { get; private set; }
        public Sprite CenterDot { get; private set; }
        public Sprite PathDot { get; private set; }
        public Sprite ExitBadgeA { get; private set; }
        public Sprite ExitBadgeB { get; private set; }
        public bool HasArt { get; private set; }

        struct Bub { public Vector2 p; public float speed, phase, wob; public int size; public bool on; }
        readonly Bub[] bubs = new Bub[MaxBubbles];
        float bubblerT, sandT, fishBubT, glareT = 99f, glareWait = 3f;

        static Vector2 Center => new Vector2(AquariumArt.InW / 2f, AquariumArt.InH / 2f);

        public void Build(Transform parent, Material unlit, SceneRefs refs = null)
        {
            if (refs == null) refs = new SceneRefs();
            back = Use(refs.back, parent, unlit, "RoomBack", OBack);
            kelpRear = Use(refs.kelpRear, parent, unlit, "TankKelpRear", OKelpRear);
            decor = Use(refs.decor, parent, unlit, "TankDecor", ODecor);
            kelp = Use(refs.kelp, parent, unlit, "TankKelp", OKelp);
            light = Use(refs.light, parent, unlit, "TankLight", OLight);
            glass = Use(refs.glass, parent, unlit, "TankGlass", OGlass);
            glare = Use(refs.glare, parent, unlit, "TankGlare", OGlare);
            caustic = Use(refs.caustic, parent, unlit, "FloorCaustics", OCaustic);
            glow = Use(refs.glow, parent, unlit, "TankGlow", OGlow);
            animKelp = kelp.GetComponent<Animator>(); animKelpRear = kelpRear.GetComponent<Animator>();
            animLight = light.GetComponent<Animator>(); animCaustic = caustic.GetComponent<Animator>();
            fixedLayers = new[] { back, kelpRear, decor, kelp, light, glass, caustic, glow };
            foreach (var sr in fixedLayers) Place(sr, Center);                       // con của camera: đặt một lần là xong
            Place(glare, new Vector2(AquariumArt.GlassRect.x, AquariumArt.GlassRect.y));
            bubbleSr = new SpriteRenderer[MaxBubbles];
            for (int i = 0; i < MaxBubbles; i++)
                bubbleSr[i] = Use(refs.bubbles != null && i < refs.bubbles.Length ? refs.bubbles[i] : null, parent, unlit, "Bubble", OBubble);
            props = new SpriteRenderer[AquariumArt.PropCount];
            rustleT = new float[AquariumArt.PropCount];
            for (int i = 0; i < props.Length; i++)
            {
                var foot = AquariumArt.PropFoot[i];
                props[i] = Use(refs.props != null && i < refs.props.Length ? refs.props[i] : null, parent, unlit, "Prop_" + AquariumArt.PropNames[i], DepthOrder(foot.y));
                Place(props[i], new Vector2(foot.x, foot.y));
            }
        }

        /// Dùng lớp đặt sẵn trong scene (đổi vật liệu + thứ tự vẽ cho khớp game); không có thì tạo mới.
        static SpriteRenderer Use(SpriteRenderer scene, Transform parent, Material m, string n, int order)
        {
            if (scene == null) return UiKit.NewSr(n, parent, m, order);
            scene.sharedMaterial = m;
            scene.sortingOrder = order;
            scene.enabled = false;
            return scene;
        }

        /// Hình dấu đích (cho công cụ xuất PNG trong Editor – TapMove.RingArt là internal).
        public static PixelCanvas RingCanvas(int f) => TapMove.RingArt(f);
        public static PixelCanvas DotCanvas(bool center) => TapMove.DotArt(center);
        public static int RingFrameCount => TapMove.RingFrames;

        /// Dựng toàn bộ hình trong phòng, nhường khung hình mỗi khi đã chạy quá ~8 ms (gọi MoveNext() tới hết để dựng liền một mạch).
        /// decorateBack: vẽ thêm lên nền phòng (tên đảo trên biển).
        public IEnumerator BuildArt(System.Action<PixelCanvas> decorateBack, bool ice = false)
        {
            HasArt = false;
            atlas?.Destroy();
            atlas = null;
            var asset = AquariumArtAsset.Instance;
            if (asset != null && asset.RoomReady)
            {
                UseAsset(asset, ice);
                yield break;
            }
            var a = new RuntimeAtlas("AquariumAtlas", 2048, 1024);
            float cx = AquariumArt.InW / 2f, cy = AquariumArt.InH / 2f;
            float t0 = Time.realtimeSinceStartup;
            bool Over() => Time.realtimeSinceStartup - t0 > 0.008f;

            var b = AquariumArt.RoomBack();
            decorateBack?.Invoke(b);
            int iBack = a.Add(b, cx, cy);
            if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
            int iDecor = a.Add(AquariumArt.TankDecor(), cx, cy);
            if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
            int iGlass = a.Add(AquariumArt.Glass(), cx, cy);
            int iGlow = a.Add(AquariumArt.TankGlow(), cx, cy);
            if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }

            var iKelpRear = new int[AquariumArt.KelpFrames];
            var iKelp = new int[AquariumArt.KelpFrames];
            for (int i = 0; i < iKelp.Length; i++)
            {
                iKelpRear[i] = a.Add(AquariumArt.KelpRear(i), cx, cy);
                iKelp[i] = a.Add(AquariumArt.Kelp(i), cx, cy);
                if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
            }
            var iLight = new int[AquariumArt.LightFrames];
            for (int i = 0; i < iLight.Length; i++)
            {
                iLight[i] = a.Add(AquariumArt.TankLight(i), cx, cy);
                if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
            }
            var iCaustic = new int[AquariumArt.CausticFrames];
            for (int i = 0; i < iCaustic.Length; i++) iCaustic[i] = a.Add(AquariumArt.FloorCaustics(i), cx, cy);
            var iGlare = new int[AquariumArt.GlareFrames];
            for (int i = 0; i < iGlare.Length; i++) iGlare[i] = a.Add(AquariumArt.Glare(i), 0, 0);   // góc trên trái = GlassRect
            if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
            var iBubble = new int[5];
            for (int s = 1; s <= 4; s++) { var bc = AquariumArt.Bubble(s); iBubble[s] = a.Add(bc, bc.W / 2, bc.H / 2); }
            var iProp = new int[AquariumArt.PropCount][];
            for (int i = 0; i < iProp.Length; i++)
            {
                iProp[i] = new int[Mathf.Max(1, AquariumArt.PropFrames[i])];
                for (int f = 0; f < iProp[i].Length; f++)
                {
                    var c = AquariumArt.Prop(i, f);
                    iProp[i][f] = a.Add(c, c.W / 2, c.H);                                     // giữa mép dưới = chân
                    if (Over()) { yield return null; t0 = Time.realtimeSinceStartup; }
                }
            }
            var iRing = new int[TapMove.RingFrames];
            for (int f = 0; f < iRing.Length; f++) iRing[f] = a.Add(TapMove.RingArt(f), TapMove.RingW / 2f, TapMove.RingH / 2f);
            int iCenter = a.Add(TapMove.DotArt(true), 1.5f, 1.5f), iDot = a.Add(TapMove.DotArt(false), 1.5f, 1.5f);
            int iExitA = a.Add(AquariumArt.ExitBadge(false), AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
            int iExitB = a.Add(AquariumArt.ExitBadge(true), AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);

            a.Build();
            atlas = a;
            back.sprite = a.Get(iBack);
            decor.sprite = a.Get(iDecor);
            glass.sprite = a.Get(iGlass);
            glow.sprite = a.Get(iGlow);
            kelpRearF = Map(a, iKelpRear); kelpF = Map(a, iKelp);
            lightF = Map(a, iLight); causticF = Map(a, iCaustic); glareF = Map(a, iGlare);
            bubbleS = Map(a, iBubble);
            propF = new Sprite[iProp.Length][];
            for (int i = 0; i < iProp.Length; i++) propF[i] = Map(a, iProp[i]);
            RingFrames = Map(a, iRing);
            CenterDot = a.Get(iCenter); PathDot = a.Get(iDot);
            ExitBadgeA = a.Get(iExitA); ExitBadgeB = a.Get(iExitB);
            for (int i = 0; i < bubs.Length; i++) bubs[i].on = false;
            for (int i = 0; i < props.Length; i++) props[i].sprite = propF[i][0];
            HasArt = true;
        }

        /// Căn phòng dựng từ PNG đã xuất (không vẽ lại bằng code, không dựng atlas).
        void UseAsset(AquariumArtAsset a, bool ice)
        {
            back.sprite = a.RoomBack(ice);
            decor.sprite = a.tankDecor;
            glass.sprite = a.glass;
            glow.sprite = a.tankGlow;
            kelpF = a.kelp; kelpRearF = a.kelpRear; lightF = a.light; causticF = a.caustic; glareF = a.glare;
            bubbleS = new Sprite[5];
            for (int s = 1; s <= 4; s++) bubbleS[s] = a.bubbles[s - 1];
            propF = new Sprite[a.props.Length][];
            for (int i = 0; i < propF.Length; i++) propF[i] = a.props[i].frames;
            RingFrames = a.ringFrames;
            CenterDot = a.centerDot; PathDot = a.pathDot;
            ExitBadgeA = a.exitBadgeA; ExitBadgeB = a.exitBadgeB;
            kelp.sprite = kelpF[0]; kelpRear.sprite = kelpRearF[0]; light.sprite = lightF[0]; caustic.sprite = causticF[0];
            for (int i = 0; i < bubs.Length; i++) bubs[i].on = false;
            for (int i = 0; i < props.Length; i++) props[i].sprite = propF[i][0];
            HasArt = true;
        }

        static Sprite[] Map(RuntimeAtlas a, int[] idx)
        {
            var s = new Sprite[idx.Length];
            for (int i = 0; i < idx.Length; i++) s[i] = a.Get(idx[i]);
            return s;
        }

        public void Destroy()
        {
            atlas?.Destroy();
            atlas = null;
            HasArt = false;
        }

        public void SetVisible(bool v)
        {
            foreach (var sr in fixedLayers) if (sr.enabled != v) sr.enabled = v;
            if (!v && glare.enabled) glare.enabled = false;
            foreach (var p in props) if (p.enabled != v) p.enabled = v;
            if (animKelp != null && animKelp.enabled != v) animKelp.enabled = v;
            if (animKelpRear != null && animKelpRear.enabled != v) animKelpRear.enabled = v;
            if (animLight != null && animLight.enabled != v) animLight.enabled = v;
            if (animCaustic != null && animCaustic.enabled != v) animCaustic.enabled = v;
            if (!v) foreach (var b in bubbleSr) if (b.enabled) b.enabled = false;
        }

        /// Thứ tự vẽ theo chiều sâu (chân càng thấp trên màn hình càng vẽ sau / đè lên).
        public static int DepthOrder(float footY) => ODepth + Mathf.Clamp(Mathf.RoundToInt(footY - 272f), 0, 200);

        static void Place(SpriteRenderer sr, Vector2 room)
        {
            Vector2 s = room - Center;
            sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(s.x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(s.y) / BeachLayout.PPU), 10);
        }

        // =====================================================================
        /// Chạy hoạt ảnh. avatar = chân nhân vật (toạ độ phòng); fish = vị trí các con cá (để thả bong bóng).
        public void Tick(float dt, float time, Vector2 avatar, bool avatarMoving, IList<Vector2> fish)
        {
            if (!HasArt) return;
            // rong đung đưa (2 lớp lệch nhịp) · tia sáng lung linh · vệt sáng gợn trên sàn
            int kf = Mathf.FloorToInt(time * 5f);
            if (animKelp == null) kelp.sprite = kelpF[kf % kelpF.Length];
            if (animKelpRear == null) kelpRear.sprite = kelpRearF[(kf + 2) % kelpRearF.Length];
            if (animLight == null) light.sprite = lightF[Mathf.FloorToInt(time * 4f) % lightF.Length];
            light.color = new Color(1, 1, 1, 0.82f + 0.18f * Mathf.Sin(time * 1.3f));
            if (animCaustic == null) caustic.sprite = causticF[Mathf.FloorToInt(time * 3.5f) % causticF.Length];
            // bể hắt sáng nhè nhẹ, sáng tối rất chậm theo nhịp nước
            float pulse = 0.5f + 0.25f * Mathf.Sin(time * 0.9f) + 0.25f * Mathf.Sin(time * 1.7f + 1.3f);
            glow.color = new Color(1, 1, 1, 0.72f + 0.28f * pulse);
            caustic.color = new Color(1, 1, 1, 0.7f + 0.3f * pulse);

            // vệt sáng trượt ngang mặt kính, vài giây một lần
            glareT += dt;
            float glareDur = AquariumArt.GlareFrames / 16f;
            if (glareT > glareDur + glareWait) { glareT = 0f; glareWait = Random.Range(4.5f, 8.5f); }
            bool g = glareT < glareDur;
            if (glare.enabled != g) glare.enabled = g;
            if (g) glare.sprite = glareF[Mathf.Min(glareF.Length - 1, Mathf.FloorToInt(glareT * 16f))];

            UpdateBubbles(dt, time, fish);
            UpdateProps(dt, time, avatar, avatarMoving);
        }

        void Spawn(Vector2 p, int size, float speed)
        {
            for (int i = 0; i < bubs.Length; i++)
            {
                if (bubs[i].on) continue;
                bubs[i] = new Bub { p = p, size = size, speed = speed, phase = Random.value * 6f, wob = Random.Range(0.6f, 1.4f), on = true };
                return;
            }
        }

        void UpdateBubbles(float dt, float time, IList<Vector2> fish)
        {
            var g = AquariumArt.GlassRect;
            // chuỗi bong bóng từ máy sủi khí
            bubblerT -= dt;
            if (bubblerT <= 0f)
            {
                bubblerT = Random.Range(0.12f, 0.26f);
                Spawn(new Vector2(AquariumArt.BubblerPos.x + Random.Range(-1, 2), AquariumArt.BubblerPos.y), Random.Range(1, 4), Random.Range(16f, 24f));
            }
            // lác đác bong bóng nhỏ từ cát
            sandT -= dt;
            if (sandT <= 0f)
            {
                sandT = Random.Range(0.7f, 1.6f);
                Spawn(new Vector2(Random.Range(g.xMin + 8, g.xMax - 8), g.yMax - 10), 1, Random.Range(10f, 15f));
            }
            // cá thở ra bong bóng
            fishBubT -= dt;
            if (fishBubT <= 0f && fish != null && fish.Count > 0)
            {
                fishBubT = Random.Range(1.4f, 3f);
                var f = fish[Random.Range(0, fish.Count)];
                Spawn(f + new Vector2(Random.Range(-3, 4), -3), Random.Range(1, 3), Random.Range(12f, 18f));
            }
            for (int i = 0; i < bubs.Length; i++)
            {
                var b = bubs[i];
                var sr = bubbleSr[i];
                if (!b.on) { if (sr.enabled) sr.enabled = false; continue; }
                b.p.y -= b.speed * dt;
                if (b.p.y <= AquariumArt.WaterTopY + 1) { b.on = false; sr.enabled = false; bubs[i] = b; continue; }      // vỡ ở mặt nước
                float x = b.p.x + Mathf.Sin(time * 3.2f * b.wob + b.phase) * (0.6f + 0.4f * b.size);
                sr.sprite = bubbleS[Mathf.Clamp(b.size, 1, 4)];
                Place(sr, new Vector2(x, b.p.y));
                if (!sr.enabled) sr.enabled = true;
                bubs[i] = b;
            }
        }

        void UpdateProps(float dt, float time, Vector2 avatar, bool moving)
        {
            for (int i = 0; i < props.Length; i++)
            {
                var frames = propF[i];
                if (frames.Length < 3) continue;                                           // đồ tĩnh: sprite đặt sẵn lúc dựng
                var foot = AquariumArt.PropFoot[i];
                // đi sát chậu cây: lá rung một lúc
                if (moving && Mathf.Abs(avatar.x - foot.x) < 16f && Mathf.Abs(avatar.y - foot.y) < 10f) rustleT[i] = 0.7f;
                rustleT[i] -= dt;
                props[i].sprite = rustleT[i] > 0f ? frames[1 + Mathf.FloorToInt(time * 9f) % 2] : frames[0];
            }
        }

        // =====================================================================
        //  ĐI LẠI TRÊN SÀN: vùng sàn (hình thang lồi) trừ vùng chặn của đồ đạc; tìm đường bằng lưới 3 px
        // =====================================================================
        static float FloorInset(float y)
        {
            float k = Mathf.InverseLerp(AquariumArt.FloorTopY, AquariumArt.FloorBottomY, y);
            return Mathf.Lerp(AquariumArt.FloorTopInset, AquariumArt.FloorBottomInset, k) + 7f;
        }

        // vùng chặn (đã nới theo cỡ chân nhân vật): điểm nằm HẲN bên trong là không đứng được
        static float BlockX0(int i) => AquariumArt.PropBlock[i].xMin - 3;
        static float BlockX1(int i) => AquariumArt.PropBlock[i].xMax + 3;
        static float BlockY0(int i) => AquariumArt.PropBlock[i].yMin - 1;
        static float BlockY1(int i) => AquariumArt.PropBlock[i].yMax + 2;

        static bool InFloor(Vector2 p)
        {
            if (p.y < AquariumArt.FloorTopY + 6 || p.y > Mathf.Min(AquariumArt.FloorBottomY - 4, ViewBottom - 3)) return false;
            float inset = FloorInset(p.y);
            return p.x >= inset && p.x <= AquariumArt.InW - inset;
        }

        /// Chân nhân vật (hộp 6×4) đứng được ở p không.
        public static bool Walkable(Vector2 p)
        {
            if (!InFloor(p)) return false;
            for (int i = 0; i < AquariumArt.PropCount; i++)
                if (p.x > BlockX0(i) && p.x < BlockX1(i) && p.y > BlockY0(i) && p.y < BlockY1(i)) return false;
            return true;
        }

        /// Đi thẳng a → b được không. Sàn là hình lồi nên chỉ cần 2 đầu nằm trên sàn; còn lại kiểm tra đoạn thẳng có cắt
        /// vào trong vùng chặn nào không (Liang–Barsky, chính xác – không lấy mẫu nên không bao giờ "lướt" qua góc).
        static bool Straight(Vector2 a, Vector2 b)
        {
            if (!Walkable(a) || !Walkable(b)) return false;
            Vector2 d = b - a;
            for (int i = 0; i < AquariumArt.PropCount; i++)
            {
                float tIn = 0f, tOut = 1f;
                if (!Slab(a.x, d.x, BlockX0(i), BlockX1(i), ref tIn, ref tOut)) continue;
                if (!Slab(a.y, d.y, BlockY0(i), BlockY1(i), ref tIn, ref tOut)) continue;
                if (tIn < tOut) return false;                                              // có một đoạn nằm hẳn trong vùng chặn
            }
            return true;
        }

        static bool Slab(float p, float d, float lo, float hi, ref float tIn, ref float tOut)
        {
            if (Mathf.Abs(d) < 1e-6f) return p > lo && p < hi;
            float t1 = (lo - p) / d, t2 = (hi - p) / d;
            if (t1 > t2) { float s = t1; t1 = t2; t2 = s; }
            if (t1 > tIn) tIn = t1;
            if (t2 < tOut) tOut = t2;
            return tIn < tOut;
        }

        /// Điểm đứng được gần p nhất (chạm vào đồ / ngoài sàn → đứng sát cạnh).
        public static Vector2 NearestWalkable(Vector2 p)
        {
            if (Walkable(p)) return p;
            for (int r = 1; r < 90; r++)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    var q = new Vector2(Mathf.Round(p.x + Mathf.Cos(a) * r), Mathf.Round(p.y + Mathf.Sin(a) * r));
                    if (Walkable(q)) return q;
                }
            return p;
        }

        // ---- bộ đệm dùng lại cho tìm đường (không cấp phát mỗi lần chạm / giữ tay) ----
        static readonly int Cols = AquariumArt.InW / Cell + 1, Rows = (AquariumArt.FloorBottomY - AquariumArt.FloorTopY) / Cell + 1;
        static readonly bool[] gridOk = new bool[Cols * Rows];
        static float gridFor = float.NaN;
        static readonly int[] prev = new int[Cols * Rows];
        static readonly Queue<int> queue = new Queue<int>(Cols * Rows);
        static readonly List<Vector2> cells = new List<Vector2>(Cols * Rows);
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        static Vector2 CellPos(int cx, int cy) => new Vector2(cx * Cell + 1, AquariumArt.FloorTopY + cy * Cell + 1);
        static bool CellOk(int cx, int cy) => cx >= 0 && cy >= 0 && cx < Cols && cy < Rows && gridOk[cy * Cols + cx];

        static void EnsureGrid()
        {
            if (gridFor == ViewBottom) return;
            gridFor = ViewBottom;
            for (int cy = 0; cy < Rows; cy++)
                for (int cx = 0; cx < Cols; cx++) gridOk[cy * Cols + cx] = Walkable(CellPos(cx, cy));
        }

        /// Đường đi (tiện cho công cụ / kiểm thử – có cấp phát).
        public static List<Vector2> FindPath(Vector2 from, Vector2 to)
        {
            var l = new List<Vector2>();
            FindPath(from, to, l);
            return l;
        }

        /// Đường đi từ from tới gần to nhất có thể, ghi vào path (các điểm, chưa gồm from; rỗng = đứng yên).
        public static void FindPath(Vector2 from, Vector2 to, List<Vector2> path)
        {
            path.Clear();
            to = NearestWalkable(to);
            if (!Walkable(from)) { from = NearestWalkable(from); path.Add(from); }      // lỡ đứng lệch ra ngoài (vd. màn hình đổi cỡ): bước vào sàn trước
            if (Straight(from, to)) { if ((to - from).sqrMagnitude > 0.01f) path.Add(to); return; }
            EnsureGrid();

            // ô xuất phát: ô đứng được gần nhất mà đi thẳng tới được
            int start = -1; float bestD = float.MaxValue;
            int fcx = Mathf.RoundToInt((from.x - 1) / Cell), fcy = Mathf.RoundToInt((from.y - 1 - AquariumArt.FloorTopY) / Cell);
            for (int oy = -2; oy <= 2; oy++)
                for (int ox = -2; ox <= 2; ox++)
                {
                    int cx = fcx + ox, cy = fcy + oy;
                    if (!CellOk(cx, cy)) continue;
                    var cp = CellPos(cx, cy);
                    float d = (cp - from).sqrMagnitude;
                    if (d < bestD && Straight(from, cp)) { bestD = d; start = cy * Cols + cx; }
                }
            if (start < 0) { path.Add(to); return; }

            for (int i = 0; i < prev.Length; i++) prev[i] = -2;
            queue.Clear();
            prev[start] = -1;
            queue.Enqueue(start);
            // ô tới được gần đích nhất (đích bị kẹt hẳn thì đi tới sát nhất có thể)
            int best = start; float bestT = (CellPos(start % Cols, start / Cols) - to).sqrMagnitude;
            bool reached = false;
            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % Cols, cy = cur / Cols;
                var cpos = CellPos(cx, cy);
                float dt = (cpos - to).sqrMagnitude;
                if (dt < bestT) { bestT = dt; best = cur; }
                if (dt <= Cell * Cell * 2f && Straight(cpos, to)) { best = cur; reached = true; break; }
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], ny = cy + DY[k];
                    if (!CellOk(nx, ny) || prev[ny * Cols + nx] != -2) continue;
                    if (k >= 4 && (!CellOk(cx + DX[k], cy) || !CellOk(cx, cy + DY[k]))) continue;   // không cắt góc
                    prev[ny * Cols + nx] = cur;
                    queue.Enqueue(ny * Cols + nx);
                }
            }
            cells.Clear();
            for (int c = best; c >= 0; c = prev[c]) cells.Add(CellPos(c % Cols, c / Cols));
            cells.Reverse();
            if (reached) cells.Add(to);
            // rút gọn: bỏ các điểm giữa nếu đi thẳng được
            Vector2 at = from;
            int iAt = 0;
            while (iAt < cells.Count)
            {
                int far = iAt;
                for (int j = cells.Count - 1; j > iAt; j--) if (Straight(at, cells[j])) { far = j; break; }
                path.Add(cells[far]);
                at = cells[far];
                iAt = far + 1;
            }
        }
    }
}
