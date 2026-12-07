#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach.Pixel;

namespace Beach
{
    /// Dựng bản đồ một đảo (nền, bến, trại, cây, đá, đèn) – dùng ở 2 chế độ:
    ///  - ForScene = true (công cụ Editor "BienDao/Dựng bản đồ…"): hình được xuất ra PNG (hook Bake), vùng chặn thành
    ///    component MapObstacle, vật đứng có YSort → mọi thứ nằm sẵn trong scene, chỉnh được khi chưa Play.
    ///  - ForScene = false (lúc chạy): Đảo Băng tạm dựng bằng code cho tới khi có scene Ice.unity riêng.
    public class MapBuild
    {
        public Transform root;
        public Material lit, unlit;
        public bool ForScene;
        /// Đổi sprite dựng bằng code thành sprite file (Editor). Lúc chạy: giữ nguyên.
        public System.Func<Sprite, string, Sprite> Bake = (s, n) => s;
        public System.Func<Sprite[], string, Sprite[]> BakeFrames = (f, n) => f;

        readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();

        public Transform Group(string path)
        {
            if (string.IsNullOrEmpty(path)) return root;
            if (groups.TryGetValue(path, out var t)) return t;
            int slash = path.LastIndexOf('/');
            var parent = slash < 0 ? root : Group(path.Substring(0, slash));
            string name = slash < 0 ? path : path.Substring(slash + 1);
            // dùng lại nhóm cùng tên đã có (chạy menu nhiều lần không sinh thêm "Sea", "Sea"… trùng nhau)
            t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
            }
            groups[path] = t;
            return t;
        }

        /// Nhóm đang đặt vật vào (Ground, Dock, Camp, Nature/Palms…).
        public string Cur = "";

        public GameObject Place(string n, Sprite s, Vector2 mapPos, int order, bool emissive = false)
        {
            var go = new GameObject(n);
            go.transform.SetParent(Group(Cur), false);
            go.transform.position = BeachLayout.ToWorld(mapPos);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s != null ? Bake(s, n) : null;
            sr.sharedMaterial = emissive ? unlit : lit;
            sr.sortingOrder = order;
            return go;
        }

        /// Vật đứng: pivot ở chân, thứ tự vẽ theo y (trong scene có YSort để kéo đi chỗ khác vẫn đúng).
        public GameObject Prop(string n, Sprite s, Vector2 mapPos, float sortOffset = 0, int orderAdd = 0, bool emissive = false)
        {
            var go = Place(n, s, mapPos, BeachLayout.Order(mapPos.y + sortOffset) + orderAdd, emissive);
            if (ForScene) { var y = go.AddComponent<YSort>(); y.sortOffset = sortOffset; y.orderAdd = orderAdd; }
            return go;
        }

        public void Box(GameObject owner, float x0, float y0, float x1, float y1)
        {
            if (ForScene) owner.AddComponent<MapObstacle>().SetBox(x0, y0, x1, y1);
            else BeachLayout.AddBox(x0, y0, x1, y1);
        }

        public void Circle(GameObject owner, float x, float y, float r)
        {
            if (ForScene) owner.AddComponent<MapObstacle>().SetCircle(x, y, r);
            else BeachLayout.AddCircle(x, y, r);
        }

        public void Frames(GameObject go, Sprite[] frames, string name, float fps, float phase)
        {
            var baked = BakeFrames(frames, name);
            var loop = go.AddComponent<FrameLoop>();
            loop.frames = baked; loop.fps = fps; loop.phase = phase;
            var sr = go.GetComponent<SpriteRenderer>();
            if (sr.sprite == null && baked.Length > 0) sr.sprite = baked[0];    // Editor: thấy ngay khung đầu
        }

        public Light2D SpriteLight(string n, Vector2 mapPos, int radius, Color color, float intensity)
        {
            var go = new GameObject(n);
            go.transform.SetParent(Group(Cur), false);
            go.transform.position = BeachLayout.ToWorld(mapPos);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            l.lightCookieSprite = Bake(BeachArt.LightCookie(radius), "LightCookie" + radius);
            l.color = color;
            l.intensity = intensity;
            return l;
        }

        /// Đèn có kính phát sáng chập chờn cùng đèn 2D.
        void Glow(GameObject glass, Light2D light, float minAlpha, float speed, int seed)
        {
            var fl = glass.AddComponent<Flicker>();
            fl.target = glass.GetComponent<SpriteRenderer>(); fl.light2D = light; fl.minAlpha = minAlpha; fl.speed = speed; fl.seed = seed;
        }

        // ---------------- Đảo Băng: phủ tuyết ----------------
        static void Frost(float cover, int seed = 0)
        {
            if (!Islands.IsIce) return;
            BeachArt.FrostCover = cover;
            BeachArt.FrostSeed = seed;
            PixelCanvas.Filter = BeachArt.FrostFilter;
        }

        static void Unfrost() { PixelCanvas.Filter = null; BeachArt.FrostLight = false; }

        // =====================================================================
        //  NỀN + MẶT BIỂN
        // =====================================================================
        public WaterSurface Ground()
        {
            Cur = "Ground";
            Place("Sand", Islands.IsIce ? BeachArt.SnowGround() : BeachArt.Ground(), new Vector2(BeachLayout.GroundX0, BeachLayout.GroundY0), BeachLayout.OrderSand);
            Cur = "Sea";
            var water = new GameObject("WaterSurface").AddComponent<WaterSurface>();
            water.transform.SetParent(Group(Cur), false);
            return water;
        }

        readonly Dictionary<int, Sprite> seaRockSprites = new Dictionary<int, Sprite>();

        /// Đá ngầm / tảng băng ngoài khơi (dữ liệu BeachLayout.SeaRocks – còn dựng lúc chạy, chuyển ở phần "ngoài khơi").
        public void SeaRocks(IceBergs bergs)
        {
            Cur = "Sea/Rocks";
            BeachArt.FrostLight = true;
            Frost(0f, 3);
            for (int i = 0; i < BeachLayout.SeaRocks.Length; i++)
            {
                var r = BeachLayout.SeaRocks[i];
                int rk = Mathf.RoundToInt(r.z);
                if (Islands.IsIce)
                {
                    int key = rk * 10 + i % 3;
                    if (!seaRockSprites.TryGetValue(key, out var bs)) seaRockSprites[key] = bs = BeachArt.IceBerg(r.z, i % 3);
                    bergs.Register(i, Prop("IceBerg", bs, new Vector2(r.x, r.y)));
                    continue;
                }
                if (!seaRockSprites.TryGetValue(rk, out var rs)) seaRockSprites[rk] = rs = BeachArt.SeaRock(r.z);
                var rgo = Place(ForScene ? "SeaRock_r" + rk : "SeaRock", rs, new Vector2(r.x, r.y), BeachLayout.OrderSeaRock);
                if (ForScene) rgo.AddComponent<SeaRock>().radius = r.z;
            }
            Unfrost();
        }

        /// Vách sông băng dọc hai mép biển băng – chỉ trang trí.
        public void GlacierWalls()
        {
            Cur = "Sea/Glacier";
            var walls = new[] { BeachArt.GlacierWall(1), BeachArt.GlacierWall(2), BeachArt.GlacierWall(3) };
            int k = 0;
            for (float y = BeachLayout.PortY - 120; y > BeachLayout.PortY - BeachLayout.Px(SeaZones.IceLimits[SeaZones.IceLimits.Length - 1]) - 200; y -= 230, k++)
            {
                float half = BeachLayout.SeaHalfAt(y) + 46f;
                Prop("Glacier", walls[k % 3], new Vector2(BeachLayout.SeaCX - half - (k % 2) * 10, y));
                Prop("Glacier", walls[(k + 1) % 3], new Vector2(BeachLayout.SeaCX + half + (k % 2) * 10, y + 115));
            }
        }

        // =====================================================================
        //  BẾN
        // =====================================================================
        public void Dock()
        {
            Cur = "Dock";
            Frost(0.28f, 1);
            Place("Dock", BeachArt.Dock(), new Vector2(BeachArt.DockSpriteX, BeachArt.DockSpriteY), BeachLayout.OrderDock);
            Place("LeftPier", BeachArt.LeftPier(), BeachArt.LeftPierOrigin, BeachLayout.OrderDock);

            // nhà bè chú Ba (chú Ba + bảng nâng cấp do UpgradeUI dựng)
            Cur = "Dock/RaftHouse";
            Place("RaftDeck", BeachArt.RaftDeck(), BeachArt.RaftDeckOrigin, BeachLayout.OrderDock);
            Vector2 hut = BeachArt.HutPos;
            Prop("RaftHut", BeachArt.RaftHut(out var hutGlow), hut);
            var hg = Prop("RaftHutGlow", hutGlow, hut, 0, 1, true);
            Glow(hg, SpriteLight("RaftHutLight", BeachLayout.SmithPos + new Vector2(0, 2), 52, new Color(1f, 0.74f, 0.42f), 1.15f), 0.82f, 4f, 95);

            // đèn bão cuối bến
            Cur = "Dock/Lantern";
            Vector2 postFoot = new Vector2(BeachLayout.LanternPos.x, BeachLayout.LanternPos.y + 26);
            var post = Prop("LanternPost", BeachArt.LanternPost(out var lanternGlow), postFoot);
            var lg = Prop("LanternGlass", lanternGlow, postFoot, 0, 1, true);
            Glow(lg, SpriteLight("LanternLight", BeachLayout.LanternPos, 50, new Color(1f, 0.8f, 0.5f), 1.05f), 0.8f, 5f, 70);
            Circle(post, postFoot.x, postFoot.y - 1, 3);
            Unfrost();
        }

        // =====================================================================
        //  TRẠI: lửa, ghế gỗ, lều / nhà gỗ, hòm đồ, quầy ông Tư
        // =====================================================================
        /// Trả về (đèn lửa, object lửa trại). Ngọn lửa / khói: menu BienDao/Đưa vào scene/Lửa trại (PNG + Animator + hạt).
        public Campfire Camp(Color fireColor, float fireIntensity, out Light2D fireLight)
        {
            Cur = "Camp/Campfire";
            Vector2 fire = BeachLayout.FirePos;
            Frost(0.1f, 5);
            var fb = Prop("CampfireBase", BeachArt.CampfireBase(), fire + new Vector2(0, 3), 3);
            Unfrost();
            Circle(fb, fire.x, fire.y, 13);
            fireLight = SpriteLight("FireLight", fire + new Vector2(0, -4), 96, fireColor, fireIntensity);
            var fx = new GameObject("Campfire").AddComponent<Campfire>();
            fx.transform.SetParent(Group(Cur), false);
            fx.transform.position = BeachLayout.ToWorld(fire);

            Cur = "Camp/Logs";
            Frost(0.12f, 6);
            Box(Prop("LogBack", BeachArt.LogSeat(18), new Vector2(97, 300)), 86, 293, 108, 301);
            Box(Prop("LogLeft", BeachArt.LogSeat(14), new Vector2(68, 334)), 60, 327, 77, 335);
            Box(Prop("LogRight", BeachArt.LogSeat(16), new Vector2(126, 333)), 117, 326, 136, 334);
            Unfrost();

            Vector2 tent = BeachLayout.TentBase;
            if (Islands.IsIce)
            {
                Cur = "Camp/Cabin";
                var cabin = Prop("Cabin", BeachArt.Cabin(out var cabinGlow), tent);
                var cg = Prop("CabinGlow", cabinGlow, tent, 0, 1, true);
                Glow(cg, SpriteLight("CabinLight", tent + new Vector2(-10, -8), 40, new Color(1f, 0.7f, 0.4f), 1f), 0.75f, 5f, 81);
                Box(cabin, tent.x - BeachArt.CabinHalfW, tent.y - BeachArt.CabinDepth, tent.x + BeachArt.CabinHalfW, tent.y);
            }
            else
            {
                Cur = "Camp/Tent";
                var tentGo = Prop("Tent", BeachArt.Tent(out var tentGlow), tent);
                var tg = Prop("TentGlow", tentGlow, tent, 0, 1, true);
                Glow(tg, SpriteLight("TentLight", tent + new Vector2(0, -6), 30, new Color(1f, 0.62f, 0.32f), 0.9f), 0.65f, 6f, 80);
                Box(tentGo, tent.x - 22, tent.y - 26, tent.x + 22, tent.y);
            }

            // hòm đồ: đứng cạnh sẽ hiện icon balo trên đầu
            Cur = "Camp";
            Frost(0.25f, 7);
            var chest = Prop("Chest", Beach.UI.InventoryArt.Chest(), BeachLayout.ChestPos);
            Box(chest, 68, 283, 86, 292);
            if (ForScene)       // kéo hòm đi đâu thì chỗ mở balo theo đó
            {
                var it = chest.AddComponent<Interactable>();
                it.role = SpotRole.Chest; it.tapSize = new Vector2(10, 14); it.standOffset = new Vector2(0, 9);
            }
            if (!Islands.IsIce) Place("Driftwood", BeachArt.Driftwood(), new Vector2(132, 258), BeachLayout.OrderGroundDecal);
            Unfrost();

            // quầy cá ông Tư (nhân vật ông Tư do ShopUI dựng)
            Cur = "Camp/ShopStall";
            Vector2 counter = Beach.UI.ShopUI.CounterPos;
            Frost(0.18f, 8);
            var ctr = Prop("ShopCounter", Beach.UI.ShopArt.Counter(), counter);
            Box(ctr, counter.x - 20, counter.y - 13, counter.x + 20, counter.y + 1);
            if (!ForScene) Circle(ctr, Beach.UI.ShopUI.NpcPos.x, Beach.UI.ShopUI.NpcPos.y - 1, 6);   // trong scene: vùng chặn nằm trên prefab ông Tư
            Vector2 sp = new Vector2(249, 266);
            var spost = Prop("ShopLanternPost", BeachArt.LanternPost(out var glow), sp);
            var slg = Prop("ShopLanternGlass", glow, sp, 0, 1, true);
            Glow(slg, SpriteLight("ShopLanternLight", sp + new Vector2(0, -26), 46, new Color(1f, 0.78f, 0.45f), 1f), 0.8f, 4.5f, 90);
            Circle(spost, sp.x, sp.y - 1, 3);
            Unfrost();
            return fx;
        }

        // =====================================================================
        //  THIÊN NHIÊN ĐẢO DỪA
        // =====================================================================
        public void NatureCoconut()
        {
            Cur = "Nature/Palms";
            int[,] palms =
            {
                { 16, 398, 44, 6, 1 }, { 246, 352, 50, -9, 2 }, { 222, 448, 40, -5, 3 }, { 46, 470, 46, 4, 4 },
                { 150, 466, 38, 7, 5 }, { 252, 410, 48, -7, 6 },
                { -30, 300, 46, 6, 7 },  { -62, 352, 52, -4, 8 },  { -24, 420, 42, 5, 9 },  { -78, 450, 48, 7, 10 },
                { -50, 520, 44, -6, 11 }, { 290, 296, 48, -6, 12 }, { 318, 350, 44, 5, 13 },  { 284, 420, 50, -8, 14 },
                { 330, 460, 42, 4, 15 },  { 300, 528, 46, 6, 16 },  { 20, 540, 50, 5, 17 },   { 92, 512, 44, -5, 18 },
                { 130, 566, 48, 7, 19 },  { 196, 520, 46, -6, 20 }, { 240, 576, 42, 4, 21 },  { 60, 600, 46, -4, 22 },
            };
            var shadow = BeachArt.BlobShadow(14, 5, 90);
            for (int i = 0; i < palms.GetLength(0); i++)
            {
                Vector2 b = new Vector2(palms[i, 0], palms[i, 1]);
                var trunk = BeachArt.PalmTrunk(palms[i, 2], palms[i, 3], out var crown);
                Palm("Palm" + i, b, shadow, trunk, crown, BeachArt.PalmCanopy(palms[i, 4] * 17), "PalmCanopy" + palms[i, 4], i * 0.7f);
            }

            // bãi kéo dài hai bên: 6 kiểu thân + 6 kiểu tán dùng chung
            int[,] trunkKinds = { { 44, 6 }, { 50, -8 }, { 40, -5 }, { 46, 4 }, { 52, -4 }, { 42, 7 } };
            var trunkVar = new Sprite[6];
            var crownVar = new Vector2[6];
            var canopyVar = new Sprite[6][];
            for (int k = 0; k < 6; k++)
            {
                trunkVar[k] = BeachArt.PalmTrunk(trunkKinds[k, 0], trunkKinds[k, 1], out var cr);
                crownVar[k] = cr;
                canopyVar[k] = BeachArt.PalmCanopy(300 + k * 17);
            }
            var prng = new System.Random(11);
            var placed = new List<Vector2>();
            int pi = 0;
            for (int side = 0; side < 2; side++)
            {
                int xa = side == 0 ? BeachLayout.LandX0 - 60 : 350, xb = side == 0 ? -95 : BeachLayout.LandX1 + 60;
                int made = 0, guard = 0;
                while (made < 18 && guard++ < 400)
                {
                    var b = new Vector2(prng.Next(xa, xb), prng.Next(292, 612));
                    if (AquariumSite.Blocks(b)) continue;
                    if (b.y < 330 && prng.Next(0, 3) != 0) continue;
                    bool close = false;
                    foreach (var o in placed) if (Vector2.Distance(o, b) < 38f) close = true;
                    if (close) continue;
                    placed.Add(b);
                    int k = prng.Next(0, 6);
                    Palm("PalmEdge" + (pi++), b, shadow, trunkVar[k], crownVar[k], canopyVar[k], "PalmCanopyV" + k, made * 0.7f + side);
                    made++;
                }
            }

            // đá trên bãi
            Cur = "Nature/Rocks";
            var rockA = BeachArt.RockCluster(1);
            var rockB = BeachArt.RockCluster(2);
            Box(Prop("RocksA", rockA, new Vector2(20, 240)), 9, 230, 32, 241);
            Box(Prop("RocksB", rockB, new Vector2(238, 380)), 227, 370, 250, 381);
            for (int side = 0; side < 2; side++)
                for (int k = 0; k < 6; k++)
                {
                    int xa = side == 0 ? BeachLayout.LandX0 + 24 : 330, xb = side == 0 ? -70 : BeachLayout.LandX1 - 24;
                    var p = new Vector2(prng.Next(xa, xb), prng.Next(236, 404));
                    if (AquariumSite.Blocks(p)) continue;
                    Box(Prop(k % 2 == 0 ? "RocksA" : "RocksB", k % 2 == 0 ? rockA : rockB, p), p.x - 11, p.y - 10, p.x + 12, p.y + 1);
                }
            // ghềnh đá chắn hai đầu bãi
            Cur = "Nature/EdgeRocks";
            for (int k = 0; k < 11; k++)
            {
                float y = 236 + k * 22;
                Prop("EdgeRocksL" + k, BeachArt.RockCluster(30 + k), new Vector2(BeachLayout.LandX0 - 9 + (k % 2) * 3, y));
                Prop("EdgeRocksR" + k, BeachArt.RockCluster(60 + k), new Vector2(BeachLayout.LandX1 + 9 - (k % 2) * 3, y + 11));
            }

            // bụi cỏ lay trong gió: 12 kiểu dùng chung
            Cur = "Nature/Grass";
            var tuftVar = new Sprite[12][];
            for (int k = 0; k < tuftVar.Length; k++) tuftVar[k] = BeachArt.GrassTuft(100 + k);
            var rng = new System.Random(5);
            for (int i = 0; i < 190; i++)
            {
                float x = rng.Next(BeachLayout.GroundX0 + 6, BeachLayout.GroundX0 + BeachLayout.GroundW - 6);
                float y = BeachLayout.GrassTop(x) + rng.Next(-6, 180);
                if (y > BeachLayout.MapH + BeachLayout.PadBottom - 6) continue;
                float fps = 2.5f + (float)rng.NextDouble(), ph = (float)rng.NextDouble() * 3f;
                var tuft = Prop("Grass", null, new Vector2(x, y));
                Frames(tuft, tuftVar[i % tuftVar.Length], "Grass" + (i % tuftVar.Length), fps, ph);
            }

            // đom đóm
            Cur = "Nature/Fireflies";
            var ffSprite = BeachArt.Firefly();
            int span = BeachLayout.LandX1 - BeachLayout.LandX0 - 24;
            for (int i = 0; i < 30; i++)
            {
                var home = i < 14 ? new Vector2(12 + (i * 37) % 232, 424 + (i * 13) % 46)
                                  : new Vector2(BeachLayout.LandX0 + 12 + (i * 197) % span, 424 + (i * 13) % 46);
                var go = Place("Firefly", ffSprite, home, BeachLayout.Order(home.y) + 40, true);
                var f = go.AddComponent<Firefly>();
                f.home = home;
                f.seed = i * 1.37f;
            }
        }

        void Palm(string n, Vector2 b, Sprite shadow, Sprite trunk, Vector2 crown, Sprite[] canopy, string canopyName, float phase)
        {
            var parentCur = Cur;
            Cur = parentCur + "/" + n;
            Place("PalmShadow", shadow, b, BeachLayout.OrderShadow);
            var t = Prop("PalmTrunk", trunk, b);
            // tán: thứ tự vẽ = thân + 1 (tính theo chân cây)
            var canopyGo = Prop("PalmCanopy", null, b + crown, b.y - (b.y + crown.y), 1);
            Frames(canopyGo, canopy, canopyName, 2.2f, phase);
            Circle(t, b.x, b.y, 4);
            Cur = parentCur;
        }

        // =====================================================================
        //  THIÊN NHIÊN ĐẢO BĂNG (tạm dựng lúc chạy)
        // =====================================================================
        public void NatureIce()
        {
            Cur = "Nature/IceHoles";
            var holeFrames = BeachArt.IceHole();
            for (int i = 0; i < BeachLayout.IceHoles.Length; i++)
            {
                var h = BeachLayout.IceHoles[i];
                var hole = Place("IceHole", null, h, BeachLayout.OrderGroundDecal);
                Frames(hole, holeFrames, "IceHole", 2.2f, i * 0.9f);
                Circle(hole, h.x, h.y, 6);
            }

            Cur = "Nature/Pines";
            int[] heights = { 38, 44, 50, 56, 62, 48, 42, 58 };
            var pines = new Sprite[heights.Length];
            for (int k = 0; k < pines.Length; k++) pines[k] = BeachArt.PineTree(heights[k], k * 7 + 3);
            var rng = new System.Random(23);
            var placed = new List<Vector2>();
            int guard = 0;
            while (placed.Count < 64 && guard++ < 8000)
            {
                var b = new Vector2(rng.Next(BeachLayout.LandX0 - 40, BeachLayout.LandX1 + 40), rng.Next(250, 620));
                if (AquariumSite.Blocks(b)) continue;
                if (b.y < BeachLayout.Shore(b.x) + 30) continue;
                if (BeachLayout.IceLakeE(b.x, b.y) < 1.6f || BeachLayout.IcePathDist(b.x, b.y) < 14f) continue;
                if (b.x > -4 && b.x < 272 && b.y < 412) continue;
                if (b.y < 330 && rng.Next(0, 3) != 0) continue;
                bool close = false;
                foreach (var o in placed) if ((o - b).sqrMagnitude < 34f * 34f) { close = true; break; }
                if (close) continue;
                placed.Add(b);
                Circle(Prop("Pine", pines[rng.Next(0, pines.Length)], b), b.x, b.y, 4);
            }

            Cur = "Nature/Rocks";
            BeachArt.FrostLight = true;
            Frost(0f, 9);
            var rocks = new Sprite[BeachArt.RockKinds];
            for (int k = 0; k < rocks.Length; k++) rocks[k] = BeachArt.Rock(k, 40 + k);
            Unfrost();
            BeachArt.FrostLight = false;
            void RockAt(int kind, Vector2 p) => Box(Prop("Rock", rocks[kind % rocks.Length], p), p.x - 10, p.y - 8, p.x + 10, p.y + 1);
            RockAt(0, new Vector2(20, 240));
            RockAt(1, new Vector2(238, 380));
            for (int side = 0, made = 0; side < 2; side++)
                for (int k = 0, tries = 0; k < 7 && tries < 80; tries++)
                {
                    int xa = side == 0 ? BeachLayout.LandX0 + 24 : 330, xb = side == 0 ? -70 : BeachLayout.LandX1 - 24;
                    var p = new Vector2(rng.Next(xa, xb), rng.Next(236, 404));
                    if (AquariumSite.Blocks(p)) continue;
                    if (BeachLayout.IceLakeE(p.x, p.y) < 1.5f || BeachLayout.IcePathDist(p.x, p.y) < 12f) continue;
                    RockAt(made++, p);
                    k++;
                }
            Cur = "Nature/EdgeRocks";
            for (int k = 0; k < 11; k++)
            {
                float y = 236 + k * 22;
                Prop("EdgeRock", rocks[k % rocks.Length], new Vector2(BeachLayout.LandX0 - 9 + (k % 2) * 3, y));
                Prop("EdgeRock", rocks[(k + 3) % rocks.Length], new Vector2(BeachLayout.LandX1 + 9 - (k % 2) * 3, y + 11));
            }
        }
    }
}
#endif
