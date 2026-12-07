using System.Collections.Generic;
using UnityEngine;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Cá mập ở vùng biển xa (từ "Biển khơi" trở ra).
    ///  - Lượn lờ dưới nước (chỉ thấy bóng mờ). Thuyền đến gần → NỔI VÂY ~2 giây, quay về phía thuyền (cảnh báo) → rồi mới đuổi.
    ///  - Áp sát → ngóc đầu lên khỏi mặt nước cắn (trừ máu thuyền) → lặn xuống, bơi vòng ra rồi đuổi tiếp.
    ///  - Bỏ đi khi: thuyền về vùng an toàn (Nước nông), hoặc thuyền bỏ xa đủ lâu (cắt đuôi).
    ///  - Mũi tên ở mép màn hình chỉ về cá mập đang để ý / đuổi theo (vàng = sắp đuổi, đỏ = đang đuổi), nháy nhanh dần khi lại gần.
    ///  - Cá mập nhỉnh hơn thuyền cùng cấp một chút: phản ứng sớm thì chạy về kịp.
    /// </summary>
    public class Sharks : MonoBehaviour
    {
        static Sharks instance;

        enum S { Roam, Stalk, Chase, Bite, Rest, Leave, Breach }

        // ---- thú săn biển băng (kind 3..5) ----
        public const int Seal = 3, Greenland = 4, Orca = 5, Kinds = 6;
        static bool IsIceKind(int k) => k >= Seal;
        // [hải cẩu, Greenland, orca]
        static readonly float[] IceChase = { 66f, 48f, 70f }, IceDash = { 110f, 0f, 135f }, IceBite = { 40f, 60f, 120f }, IceKnock = { 26f, 34f, 70f };
        // theo vùng biển băng 0..2: lúc yên ổn / đang bị đuổi
        static readonly int[] IceCalm = { 1, 1, 1 }, IcePack = { 2, 2, 2 };
        // biển băng thưa hơn biển Đảo Dừa: khó (đòn đau) nhưng không dồn dập
        const float IceSpawnMin = 38f, IceSpawnMax = 65f, IceFirstMin = 14f, IceFirstMax = 24f, IcePackRush = 1.4f;
        const float PredatorFromPort = 480f;          // biển băng: cách bến 480 m trở ra mới có thú dữ (ra hẳn khỏi bến mới gặp)
        const float BreachTime = 1.1f, RamTime = 1.0f;

        class Shark
        {
            public Vector2 pos, home;
            public float heading, speed;
            public S state;
            public float t, lostTimer, phase, restTime;
            public float windT, dashT, dashCool;   // cú lao: gồng mình (windT) → phóng vụt (dashT) → hồi chiêu (dashCool)
            public SpriteRenderer shadow, fin, lunge, arrow, extra;   // shadow: thân bơi chìm · fin: thân nổi cắt mặt nước · lunge: ngóc lên cắn · extra: orca nhảy vọt
            public bool breachRight;
            public bool faceRight = true;          // hình nhìn nghiêng 3/4: chỉ quay trái / phải (lật hình)
            public int tilt;                       // -1 ngóc đầu (bơi lên màn hình) · 0 ngang · +1 chúc đầu
            public bool bitThisLunge;
            public bool drawn;     // bị mùi máu kéo tới: bơi thẳng về phía thuyền thay vì lượn quanh chỗ ở
            public int kind, id;                   // loài: 0 thường, 1 đầu búa, 2 trắng lớn
            public float hp, maxHp, hitAge = 99f;
            public readonly List<Vector2> stuck = new List<Vector2>();   // lao đang găm: (lx, ly) trên thân
            public SpriteRenderer hpSr;
            public SpriteRenderer[] stuckSr;
            public SharkRig rig;                    // prefab lấy từ pool (giữ để trả lại khi con cá biến mất)
        }

        // theo vùng 0..3: số cá mập tối đa, tốc độ đuổi, sát thương mỗi cú cắn
        // (thuyền: chèo 45 · máy 64 · tàu lớn 78 khi chạy hết tốc)
        static readonly int[] MaxCount = { 0, 1, 1, 2 };      // lúc yên ổn: số cá mập tối đa lượn quanh thuyền
        static readonly int[] MaxPack = { 0, 3, 4, 5 };       // đang bị đuổi: bầy kéo tới đông dần, tối đa chừng này con
        static readonly float[] ChaseSpeed = { 0, 55, 64, 76 };
        static readonly float[] BiteDamage = { 0, 50, 50, 50 };   // mỗi cú cắn 50 máu: thuyền chèo 2 phát, thuyền máy 5, tàu lớn 8

        const float GreenlandNotice = 50f;     // cá mập Greenland lờ đờ: phải lướt sát qua mới bị để ý
        const float NoticeRange = 130f, GiveUpRange = 210f, GiveUpTime = 3f, StalkTime = 2f;
        const float RoamSpeed = 20f, LeaveSpeed = 42f, RestMin = 0.8f, RestMax = 1.2f;

        // Cú lao: nhanh hơn mọi thuyền hiện có (tàu lớn 78) – chỉ một con tàu siêu tốc trong tương lai mới chạy thoát hẳn.
        // Né được bằng cách bẻ lái gấp lúc nó vừa phóng (cá mập lao gần như thẳng, quẹo chậm hơn thuyền).
        static readonly float[] DashSpeed = { 0, 100, 110, 120 };
        const float DashTime = 0.85f, WindTime = 0.35f, WindAfterBite = 0.25f;
        const float DashRange = 150f, DashCoolMin = 3.5f, DashCoolMax = 5.5f, DashTurn = 1.9f;
        const float SpawnMin = 22f, SpawnMax = 40f, FirstSpawnMin = 5f, FirstSpawnMax = 9f;
        const float CuriousSpeed = 16f;   // cá mập đang lượn ngầm: chỗ lượn trôi dần về phía thuyền (tò mò) → sớm muộn cũng chạm mặt
        const float PackRush = 2.5f;     // đang bị đuổi / thuyền vừa bị cắn: đồng hồ gọi thêm cá mập chạy nhanh gấp bấy nhiêu (mùi máu)
        public const int ArrowDirs = 8, ArrowSize = 11;

        // ---- loài & săn bằng lao ----
        // tỉ lệ loài theo vùng (thường, đầu búa, trắng lớn)
        static readonly float[][] KindOdds =
        {
            new[] { 1f, 0f, 0f },
            new[] { 0.85f, 0.15f, 0f },          // Biển khơi
            new[] { 0.30f, 0.60f, 0.10f },       // Biển sâu
            new[] { 0f, 0.35f, 0.65f },          // Vực thẳm
        };
        /// Số phát lao (chưa nâng cấp, 12 sát thương) để hạ từng loài.
        static readonly int[] HitsToKill = { 8, 11, 14, 8, 14, 20 };
        const float BaseHarpoon = 12f, RestDamageMul = 2f;

        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Hình từng loài thú săn: ô 0 Cá Mập Thường, 1 Đầu Búa, 2 Trắng Lớn, 3 Hải Cẩu Báo, 4 Greenland, 5 Cá Voi Sát Thủ.")]
        [SerializeField] PredatorArtAsset[] predatorArt = new PredatorArtAsset[8];
        [Tooltip("Hình dùng chung: lao bay / găm, thanh máu, mũi tên chỉ hướng, phao kéo xác.")]
        [SerializeField] PredatorArtAsset predatorCommon;
        public PredatorArtAsset[] PredatorArt => predatorArt;
        public PredatorArtAsset PredatorCommon => predatorCommon;

        [Tooltip("Loài ghi vào album / balo khi hạ từng thú (kéo file loài cá trong Assets/Data/Fish): cùng thứ tự với Predator Art – 0 Cá Mập Thường, 1 Đầu Búa, 2 Trắng Lớn, 3 Hải Cẩu Báo, 4 Greenland, 5 Cá Voi Sát Thủ.")]
        [SerializeField] Beach.Data.FishSpeciesAsset[] huntedSpecies = new Beach.Data.FishSpeciesAsset[6];
        public Beach.Data.FishSpeciesAsset[] HuntedSpecies => huntedSpecies;

        /// Loài của thú săn kind (ô Hunted Species). Ô trống / loài chưa có trong Fish Database → lỗi đỏ, null.
        public static Beach.Fishing.FishSpecies HuntedOf(int kind)
        {
            var a = instance != null && kind >= 0 && kind < instance.huntedSpecies.Length ? instance.huntedSpecies[kind] : null;
            var s = Beach.Fishing.FishData.Of(a);
            if (s == null) AssetLink.Missing("Systems/Sharks → Hunted Species [" + kind + "]" + (a != null ? " (loài " + a.name + " chưa có trong Fish Database)" : ""));
            return s;
        }

        [Header("Prefab (Assets/Prefabs/Sea) – sửa prefab là mọi con thú săn đổi theo")]
        [Tooltip("Một con thú săn: bóng, vây, đầu cắn, thanh máu, lao găm. Tạo bằng menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển.")]
        [SerializeField] SharkRig sharkPrefab;
        [Tooltip("Mũi tên cảnh báo ở mép màn hình (gắn vào camera).")]
        [SerializeField] SpriteRenderer arrowPrefab;
        [Tooltip("Tạo sẵn bấy nhiêu con khi vào game → bầy kéo tới không bị giật.")]
        [SerializeField, Min(0)] int prewarm = 5;

        PrefabPool<SharkRig> rigPool;
        PrefabPool<SpriteRenderer> arrowPool;
        Camera cam;
        Material lit, unlit;
        Sprite[,] arrowSprites;   // [0 = vàng (sắp đuổi) / 1 = đỏ (đang đuổi), hướng]
        // hình nhìn nghiêng 3/4, quay phải (lật X khi quay trái): [loài][tilt+1, khung]
        readonly Sprite[][,] swimK = new Sprite[Kinds][,], surfK = new Sprite[Kinds][,];
        readonly Sprite[][] biteK = new Sprite[Kinds][], biteLowK = new Sprite[Kinds][];
        readonly float[] surfTop = new float[Kinds];       // từ tâm thân lên mép trên hình nổi (đặt thanh máu)
        Sprite[] hpBar, stuckSprites, breach;
        public const float SwimDepth = 0.6f;
        static readonly float[] BreachBodyX = { 56f, 72f, 88f, 90f };   // tâm thân orca trong từng khung nhảy (để giữ đúng chỗ con cá)
        static int nextId;
        readonly List<Shark> sharks = new List<Shark>();
        float spawnTimer;
        bool wasSharkWater;
        // ---- yên ổn khi vừa ra vùng biển mới: SafeTime giây không sinh thêm cá mập / thủy quái nào ----
        const float SafeTime = 60f;
        float safeT;
        int lastZone = -1;

        public void Build(Camera camera, Material litMat, Material unlitMat)
        {
            instance = this;
            cam = camera; lit = litMat; unlit = unlitMat;
            rigPool = new PrefabPool<SharkRig>(sharkPrefab, transform, FallbackRig, prewarm);
            arrowPool = new PrefabPool<SpriteRenderer>(arrowPrefab, cam.transform,
                                                       p => UiKit.NewSr("SharkArrow", p, unlit, 3152), prewarm);
            // mỗi đảo chỉ dựng hình loài sống ở đó (đỡ tốn atlas + thời gian tải)
            int k0 = Islands.IsIce ? Seal : 0, k1 = Islands.IsIce ? Kinds : Seal;
            for (int k = k0; k < k1; k++)
            {
                Vector2 pw = BeachArt.PredPivot(k, BeachArt.PredSheetSwim), ps = BeachArt.PredPivot(k, BeachArt.PredSheetSurface), pb = BeachArt.PredPivot(k, BeachArt.PredSheetBite);
                var art = PredatorArtAsset.Kind(k);
                if (art != null)
                {
                    swimK[k] = art.Swim(); surfK[k] = art.Surf();
                    biteK[k] = art.bite; biteLowK[k] = art.biteLow;
                }
                else
                {
                    swimK[k] = new Sprite[3, BeachArt.PredSwimFrames];
                    surfK[k] = new Sprite[3, BeachArt.PredSurfaceFrames];
                    for (int t = -1; t <= 1; t++)
                    {
                        for (int f = 0; f < BeachArt.PredSwimFrames; f++) swimK[k][t + 1, f] = BeachArt.PredSwimCanvas(k, f, t, SwimDepth).ToSprite(pw.x, pw.y);
                        for (int f = 0; f < BeachArt.PredSurfaceFrames; f++) surfK[k][t + 1, f] = BeachArt.PredSurfaceCanvas(k, f, t).ToSprite(ps.x, ps.y);
                    }
                    biteK[k] = new Sprite[BeachArt.PredBiteFrames];
                    biteLowK[k] = new Sprite[BeachArt.PredBiteFrames];
                    for (int f = 0; f < BeachArt.PredBiteFrames; f++)
                    {
                        biteK[k][f] = BeachArt.PredBiteCanvas(k, f, 1f).ToSprite(pb.x, pb.y);
                        biteLowK[k][f] = BeachArt.PredBiteCanvas(k, f, 0.6f).ToSprite(pb.x, pb.y);
                    }
                }
                surfTop[k] = ps.y - 2f;
            }
            if (Islands.IsIce)
            {
                Vector2 pr = BeachArt.PredPivot(Orca, BeachArt.PredSheetBreach);
                var ba = PredatorArtAsset.Kind(Orca);
                if (ba != null) breach = ba.breach;
                else
                {
                    breach = new Sprite[BeachArt.PredBreachFrames];
                    for (int f = 0; f < breach.Length; f++) breach[f] = BeachArt.PredBreachCanvas(f).ToSprite(pr.x, pr.y);
                }
            }
            var common = PredatorArtAsset.Common;
            hpBar = common != null ? common.hpBar : BeachArt.SharkHpBar();
            stuckSprites = common != null ? common.harpoonStuck : BeachArt.HarpoonStuck();
            arrowSprites = new Sprite[2, ArrowDirs];
            for (int c = 0; c < 2; c++)
                for (int d = 0; d < ArrowDirs; d++)
                    arrowSprites[c, d] = common != null ? common.arrows[c * ArrowDirs + d] : ArrowCanvas(d, c == 1).ToSprite(ArrowSize / 2, ArrowSize / 2);     // neo nguyên pixel
        }

        // mũi tên vẽ tay: hướng phải + hướng chéo xuống-phải (y hướng xuống); xoay 90° để ra 8 hướng
        static readonly string[] ArrowCard = { "##.....", "####...", "######.", "#######", "######.", "####...", "##....." };
        static readonly string[] ArrowDiag = { "......#", ".....##", "....###", "...####", "..#####", ".######", "#######" };

        /// dir 0..7: 0 = phải, 2 = xuống, 4 = trái, 6 = lên (bước 45°).
        public static Beach.Pixel.PixelCanvas ArrowCanvas(int dir, bool red)
        {
            var c = new Beach.Pixel.PixelCanvas(ArrowSize, ArrowSize);
            var pat = dir % 2 == 0 ? ArrowCard : ArrowDiag;
            int turns = dir / 2, n = pat.Length, o = (ArrowSize - n) / 2;
            Color32 fill = red ? new Color32(250, 64, 56, 255) : new Color32(255, 204, 64, 255);
            Color32 shade = red ? new Color32(176, 30, 34, 255) : new Color32(214, 140, 30, 255);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (pat[y][x] != '#') continue;
                    int rx = x, ry = y;
                    for (int k = 0; k < turns; k++) { int t = rx; rx = n - 1 - ry; ry = t; }   // xoay 90° theo chiều kim đồng hồ
                    c.Set(o + rx, o + ry, fill);
                }
            // bóng nhẹ nửa dưới cho có khối
            for (int y = ArrowSize / 2 + 1; y < ArrowSize; y++)
                for (int x = 0; x < ArrowSize; x++)
                    if (c.Get(x, y).a > 0 && c.Get(x, y + 1).a == 0) c.Set(x, y, shade);
            c.Outline(new Color32(20, 8, 12, 255), true);
            return c;
        }

        /// Xoáy nước: thú dữ trong bán kính r bị kéo về tâm c (nhanh dần), chạm tâm (killR) là bị cuốn mất.
        public static void SuckIn(Vector2 c, float r, float killR, float pull, float dt)
        {
            if (instance == null || pull <= 0f) return;
            var list = instance.sharks;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var s = list[i];
                Vector2 d = c - s.pos;
                float dist = Mathf.Sqrt(d.x * d.x + (d.y * 2f) * (d.y * 2f));
                if (dist >= r) continue;
                float k = 1f - dist / r;
                s.pos += (d.normalized * pull * Mathf.Pow(k, 1.2f) + new Vector2(-d.y, d.x).normalized * 30f * k) * dt;
                if (dist < killR)
                {
                    WaterSurface.Splash(s.pos, 1.2f, 10);
                    instance.Despawn(s);
                    list.RemoveAt(i);
                }
            }
        }

        /// Xoá hết cá mập (khi vỡ thuyền / về bờ).
        public static void ClearAll()
        {
            if (instance == null) return;
            foreach (var s in instance.sharks) instance.Despawn(s);
            instance.sharks.Clear();
        }

        /// Con thú biến mất: trả prefab về pool (không Destroy → không tạo rác bộ nhớ).
        void Despawn(Shark s)
        {
            rigPool.Release(s.rig);
            arrowPool.Release(s.arrow);
            s.rig = null; s.arrow = null;
        }

        /// GIÀN GIÁO TẠM: chưa chạy menu tạo prefab thì dựng con thú bằng code y như prefab.
        SharkRig FallbackRig(Transform parent)
        {
            var go = new GameObject("Shark");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<SharkRig>();
            rig.shadow = UiKit.NewSr("Shadow", go.transform, lit, BeachLayout.OrderWaterFx + 2);
            rig.fin = UiKit.NewSr("Fin", go.transform, lit, 0);
            rig.lunge = UiKit.NewSr("Lunge", go.transform, lit, 0);
            rig.hp = UiKit.NewSr("Hp", go.transform, unlit, 2490);
            rig.extra = UiKit.NewSr("Extra", go.transform, lit, 0);
            rig.stuck = new SpriteRenderer[6];
            for (int i = 0; i < rig.stuck.Length; i++) rig.stuck[i] = UiKit.NewSr("Harpoon" + i, go.transform, lit, 0);
            return rig;
        }

        int CountKind(int kind) { int n = 0; foreach (var s in sharks) if (s.kind == kind) n++; return n; }

        int PickKind(int zone)
        {
            if (Islands.IsIce)
            {
                // Vịnh Băng: hải cẩu · Biển Tuyết: hải cẩu + Greenland · Vực Giá: Greenland + (hiếm) orca
                float r = Random.value;
                int k = zone <= 0 ? Seal : zone == 1 ? (r < 0.6f ? Seal : Greenland) : (r < 0.62f ? Greenland : Orca);
                if (k == Orca && CountKind(Orca) >= 1) k = Greenland;
                if (k == Greenland && CountKind(Greenland) >= 2) k = zone >= 2 ? Orca : Seal;
                if (k == Orca && CountKind(Orca) >= 1) k = Seal;
                return k;
            }
            var odds = KindOdds[Mathf.Clamp(zone, 0, 3)];
            float rr = Random.value;
            for (int k = 0; k < 3; k++) { rr -= odds[k]; if (rr <= 0f) return k; }
            return 0;
        }

        /// Vùng có thú dữ: Đảo Dừa từ Biển khơi trở ra; biển băng cách bến 200 m trở ra.
        static bool PredatorWater(float mapY) =>
            Islands.IsIce ? BeachLayout.PortY - mapY > BeachLayout.Px(PredatorFromPort) : SeaZones.ZoneAt(mapY) >= 1;

        static float ChaseSpd(Shark s, int zone) => IsIceKind(s.kind) ? IceChase[s.kind - Seal] : ChaseSpeed[zone];
        static float DashSpd(Shark s, int zone) => IsIceKind(s.kind) ? IceDash[s.kind - Seal] : DashSpeed[zone];
        static float BiteDmg(Shark s, int zone) => IsIceKind(s.kind) ? IceBite[s.kind - Seal] : BiteDamage[zone];

        Shark Spawn(Vector2 p, Vector2 home, int zone, int forceKind = -1)
        {
            int kind = forceKind >= 0 ? forceKind : PickKind(zone);
            var s = new Shark { pos = p, home = home, heading = Random.value * 6.28f, speed = RoamSpeed, state = S.Roam, phase = Random.value * 10f };
            s.kind = kind; s.id = ++nextId;
            s.faceRight = Mathf.Cos(s.heading) >= 0f;
            s.maxHp = s.hp = HitsToKill[kind] * BaseHarpoon;
            var rig = rigPool.Get();
            s.rig = rig;
            s.shadow = rig.shadow; s.fin = rig.fin; s.lunge = rig.lunge; s.hpSr = rig.hp;
            s.stuckSr = rig.stuck;
            s.extra = kind == Seal || kind == Orca ? rig.extra : null;   // loài khác: lớp phụ để tắt
            s.arrow = arrowPool.Get();
            s.shadow.enabled = true;
            sharks.Add(s);
            return s;
        }

        // =====================================================================
        //  SĂN BẰNG LAO
        // =====================================================================
        // thú biển băng bỏ đi vẫn bơi sát mặt nước → đuổi theo vẫn phóng lao được
        static bool Targetable(Shark s) => s.state == S.Stalk || s.state == S.Chase || s.state == S.Rest || s.state == S.Bite
                                           || (s.state == S.Leave && IsIceKind(s.kind));

        /// Cá mập đang nổi vây gần nhất trong tầm (để tự ném lao). vel: vận tốc hiện tại (để ném đón đầu).
        public static bool FindTarget(Vector2 from, float range, out int id, out Vector2 pos, out Vector2 vel)
        {
            id = 0; pos = vel = Vector2.zero;
            if (instance == null) return false;
            float best = range * range;
            foreach (var s in instance.sharks)
            {
                if (!Targetable(s)) continue;
                float d2 = (s.pos - from).sqrMagnitude;
                if (d2 > best) continue;
                best = d2; id = s.id; pos = s.pos;
                vel = new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading)) * s.speed;
            }
            return id != 0;
        }


        /// Vị trí + vận tốc hiện tại của một con cá mập (còn sống, đang nổi vây).
        public static bool TryGetShark(int id, out Vector2 pos, out Vector2 vel)
        {
            pos = vel = Vector2.zero;
            if (instance == null) return false;
            foreach (var s in instance.sharks)
            {
                if (s.id != id) continue;
                if (!Targetable(s)) return false;
                pos = s.pos;
                vel = new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading)) * s.speed;
                return true;
            }
            return false;
        }
        /// Lao bay tới điểm at: trúng nếu con cá mập (id) còn nằm quanh đó. Trả về true nếu trúng.
        public static bool TryHit(int id, Vector2 at, float damage)
        {
            if (instance == null) return false;
            var list = instance.sharks;
            for (int i = 0; i < list.Count; i++)
            {
                var s = list[i];
                if (s.id != id) continue;
                float radius = 9f * BeachArt.SharkScale(s.kind) + 3f;
                if (!Targetable(s) || (s.pos - at).magnitude > radius) return false;
                bool resting = s.state == S.Rest;
                s.hp -= damage * (resting ? RestDamageMul : 1f);
                s.hitAge = 0f;
                // lao găm trên lưng: lưu vị trí theo thân cá (giữ nguyên khi cá quay)
                Vector2 rel = at - s.pos, f = new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading));
                float sc = BeachArt.SharkScale(s.kind);
                float lx = Mathf.Clamp(Vector2.Dot(rel, f) / sc, -12f, 10f) + Random.Range(-2f, 2f);
                s.stuck.Add(new Vector2(Mathf.Clamp(lx, -12f, 11f), Random.Range(-2f, 2f)));
                WaterSurface.Splash(s.pos, resting ? 1f : 0.7f, resting ? 8 : 5);
                if (s.hp <= 0f) { instance.Kill(i); return true; }
                if (s.state == S.Leave) { s.state = S.Chase; s.t = 0f; s.lostTimer = 0f; s.windT = s.dashT = 0f; s.dashCool = 1f; }   // đang bỏ đi mà trúng lao: quay lại tấn công
                // trúng lúc đang gồng / đang ngó: nó hơi khựng lại
                if (s.state == S.Chase && s.dashT <= 0f) s.speed *= 0.6f;
                return true;
            }
            return false;
        }

        void Kill(int i)
        {
            var s = sharks[i];
            WaterSurface.Splash(s.pos, 1.6f, 16);
            Tow.AddCarcass(s.kind, s.pos, s.heading, s.stuck);
            Quests.OnHunt();
            Progress.AddHuntKill();          // thành tựu "Thợ săn thủy quái": đếm ngay lúc hạ gục
            Despawn(s);
            sharks.RemoveAt(i);
        }

        void Update()
        {
            var boat = Boat.Instance;
            float dt = Time.deltaTime;
            bool active = boat != null && boat.Sailing;
            int zone = active ? boat.Zone : 0;

            // ---- sinh cá mập quanh thuyền khi ở vùng có cá mập ----
            // vừa vào vùng có cá mập: cho câu yên ổn một lúc rồi mới có con đầu tiên; sau đó thưa thớt.
            // Nhưng nếu cứ để chúng bám đuổi thì bầy kéo tới đông dần (nhanh hơn, giới hạn cao hơn).
            bool ice = Islands.IsIce;
            bool sharkWater = active && PredatorWater(boat.Pos.y);
            // vừa ra một vùng biển mới (xa hơn vùng trước) hoặc vừa vào vùng có thú dữ: 1 phút yên ổn, không sinh con nào.
            // Hết giờ yên ổn → con đầu tiên tới sau 5–9 giây như bình thường. Quay vào vùng gần hơn thì không được thêm giờ yên ổn.
            if (!active) lastZone = -1;
            else
            {
                if (zone > lastZone || (sharkWater && !wasSharkWater)) safeT = SafeTime;
                lastZone = zone;
            }
            if (safeT > 0f)
            {
                safeT -= dt;
                if (safeT <= 0f) spawnTimer = ice ? Random.Range(IceFirstMin, IceFirstMax) : Random.Range(FirstSpawnMin, FirstSpawnMax);
            }
            else if (sharkWater && !wasSharkWater) spawnTimer = Mathf.Max(spawnTimer, ice ? Random.Range(IceFirstMin, IceFirstMax) : Random.Range(FirstSpawnMin, FirstSpawnMax));
            wasSharkWater = sharkWater;
            bool hunted = sharkWater && Hunting() > 0;
            if (sharkWater && safeT <= 0f) spawnTimer -= dt * (hunted ? (ice ? IcePackRush : PackRush) : 1f);
            int iz = Mathf.Clamp(zone, 0, 2);
            int roaming = sharks.Count;
            int limit = ice ? (hunted ? IcePack[iz] : IceCalm[iz]) : (hunted ? MaxPack[zone] : MaxCount[zone]);
            if (sharkWater && safeT <= 0f && roaming < limit && spawnTimer <= 0f)
            {
                spawnTimer = ice ? Random.Range(IceSpawnMin, IceSpawnMax) : Random.Range(SpawnMin, SpawnMax);
                for (int tries = 0; tries < 12; tries++)
                {
                    // ưu tiên sinh phía trước mũi thuyền (trong khoảng ±70°) để người chơi gặp được; thuyền đứng yên thì bất kỳ hướng nào
                    Vector2 bv = boat.Velocity;
                    float a = bv.sqrMagnitude > 25f && tries < 8 ? Mathf.Atan2(bv.y, bv.x) + Random.Range(-1.2f, 1.2f) : Random.value * Mathf.PI * 2f;
                    Vector2 p = boat.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(170f, 230f);
                    if (!PredatorWater(p.y) || !BeachLayout.OpenWater(p.x, p.y, BeachLayout.MaxSeaDistance)) continue;
                    Spawn(p, p, zone).drawn = hunted;
                    break;
                }
            }

            for (int i = sharks.Count - 1; i >= 0; i--)
            {
                var s = sharks[i];
                s.t += dt;
                Vector2 toBoat = active ? boat.Pos - s.pos : Vector2.zero;
                float dist = active ? toBoat.magnitude : 9999f;
                int sharkZone = Mathf.Clamp(Mathf.Max(1, SeaZones.ZoneAt(s.pos.y)), 1, 3);
                bool boatSafe = !active || !PredatorWater(boat.Pos.y);
                float hullGap = 9999f;
                if (active) boat.HullContact(s.pos, 0f, out _, out hullGap);

                switch (s.state)
                {
                    case S.Roam:
                    {
                        // lượn vòng quanh nơi ở
                        float a = Time.time * 0.4f + s.phase;
                        // con bị mùi máu kéo tới thì bơi ngầm thẳng về phía thuyền (mũi tên vàng báo trước)
                        bool coming = s.drawn && !boatSafe;
                        if (active && !boatSafe) s.home = Vector2.MoveTowards(s.home, boat.Pos, CuriousSpeed * dt);   // tò mò lại gần
                        Vector2 target = coming ? boat.Pos : s.home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 40f;
                        Steer(s, target - s.pos, coming ? ChaseSpd(s, sharkZone) * 0.8f : RoamSpeed, coming ? 2.2f : 1.6f, dt);
                        // phát hiện thuyền → nổi vây lên (cảnh báo) chứ chưa lao tới ngay
                        if (!boatSafe && dist < (s.kind == Greenland ? GreenlandNotice : NoticeRange)) { s.state = S.Stalk; s.t = 0; WaterSurface.Splash(s.pos, 0.9f, 6); }
                        if (dist > 400f || (s.drawn && boatSafe)) s.state = S.Leave;
                        break;
                    }
                    case S.Stalk:
                        // vây nổi lên, chậm rãi quay mũi về phía thuyền ~2 giây rồi mới đuổi
                        Steer(s, toBoat, RoamSpeed * 0.6f, 2.2f, dt);
                        if (boatSafe) { s.state = S.Leave; break; }
                        if (s.t > (s.kind == Seal ? 0.8f : StalkTime)) { s.state = S.Chase; s.t = 0; s.lostTimer = 0; s.windT = s.dashT = 0f; s.dashCool = 1.5f; WaterSurface.Splash(s.pos, 0.8f, 5); }
                        break;

                    case S.Breach:
                    {
                        // orca nhảy vọt khỏi mặt nước (báo trước), rơi xuống rồi húc thẳng vào thuyền
                        float bs = s.t < 0.25f ? 40f : s.t < 0.8f ? 75f : 30f;
                        s.speed = bs;
                        s.pos += new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading)) * bs * dt;
                        if (s.t - dt < 0.22f && s.t >= 0.22f) WaterSurface.Splash(s.pos, 1.8f, 18);
                        if (s.t - dt < 0.82f && s.t >= 0.82f) WaterSurface.Splash(s.pos, 2.4f, 26);
                        if (s.t >= BreachTime)
                        {
                            s.state = S.Chase; s.t = 0; s.windT = 0f; s.dashT = RamTime;
                            if (active) s.heading = Mathf.Atan2(toBoat.y, toBoat.x);
                        }
                        if (boatSafe) { s.state = S.Leave; s.dashT = 0f; }
                        break;
                    }

                    case S.Chase:
                        if (s.kind == Greenland)
                        {
                            // cá mập Greenland: chậm, không lao – nhưng bám dai, không bao giờ bỏ cuộc giữa biển
                            Steer(s, toBoat, ChaseSpd(s, sharkZone), 2.0f, dt);
                            if (boatSafe) { s.state = S.Leave; break; }
                            if (hullGap < 8f) { s.state = S.Bite; s.t = 0; s.bitThisLunge = false; }
                            break;
                        }
                        if (s.kind == Orca && s.windT <= 0f && s.dashT <= 0f)
                        {
                            Steer(s, toBoat, ChaseSpd(s, sharkZone), 2.2f, dt);
                            s.dashCool -= dt;
                            // đủ gần → nhảy vọt (báo trước) rồi húc
                            if (s.dashCool <= 0f && dist < 190f && dist > 70f)
                            {
                                s.state = S.Breach; s.t = 0f;
                                s.heading = Mathf.Atan2(toBoat.y, toBoat.x);
                                s.breachRight = Mathf.Cos(s.heading) >= 0f;
                                break;
                            }
                            if (boatSafe) { s.state = S.Leave; break; }
                            s.lostTimer = dist > GiveUpRange ? s.lostTimer + dt : Mathf.Max(0f, s.lostTimer - dt);
                            if (s.lostTimer > GiveUpTime * 2f) { s.state = S.Leave; break; }
                            if (hullGap < 8f) { s.state = S.Bite; s.t = 0; s.bitThisLunge = false; }
                            break;
                        }
                        if (s.windT > 0f)
                        {
                            // gồng mình trước cú lao: chậm lại, ngắm thẳng vào thuyền, vây rung (dấu hiệu để né)
                            s.windT -= dt;
                            Steer(s, toBoat, ChaseSpd(s, sharkZone) * 0.3f, 3.6f, dt, 160f);
                            // thú biển băng: chỉ phóng khi mũi đã chĩa vào thuyền (không phóng ngược hướng trông như bỏ chạy)
                            if (s.windT <= 0f && IsIceKind(s.kind) && active
                                && Mathf.Abs(Mathf.DeltaAngle(s.heading * Mathf.Rad2Deg, Mathf.Atan2(toBoat.y, toBoat.x) * Mathf.Rad2Deg)) > 30f) s.windT = 0.05f;
                            if (s.windT <= 0f) { s.dashT = DashTime; WaterSurface.Splash(s.pos, 1.1f, 8); }
                        }
                        else if (s.dashT > 0f)
                        {
                            // phóng vụt: rất nhanh nhưng quẹo chậm → bẻ lái gấp thì né được
                            s.dashT -= dt;
                            Steer(s, toBoat, DashSpd(s, sharkZone), DashTurn, dt, 420f);
                            if (s.dashT <= 0f) s.dashCool = s.kind == Seal ? Random.Range(2.5f, 4f) : Random.Range(DashCoolMin, DashCoolMax);
                        }
                        else
                        {
                            Steer(s, toBoat, ChaseSpd(s, sharkZone), 2.6f, dt);
                            s.dashCool -= dt;
                            if (s.dashCool <= 0f && dist < DashRange && hullGap > 22f) s.windT = WindTime;
                        }
                        if (boatSafe) { s.state = S.Leave; s.windT = s.dashT = 0f; break; }
                        // cắt đuôi: thuyền bỏ xa đủ lâu thì cá mập bỏ cuộc
                        s.lostTimer = dist > GiveUpRange ? s.lostTimer + dt : Mathf.Max(0f, s.lostTimer - dt);
                        if (s.lostTimer > (s.kind == Seal ? GiveUpTime * 3f : GiveUpTime)) { s.state = S.Leave; break; }
                        // tới sát MẠN thật (không phải tâm thuyền) thì ngóc lên cắn
                        if (hullGap < 8f) { s.state = S.Bite; s.t = 0; s.bitThisLunge = false; }
                        break;

                    case S.Bite:
                        // bám sát mạn thuyền, ngóc lên cắn
                        // bám ngay ngoài mạn, chỗ gần nhất (mũi / đuôi / hai bên) – không chồm lên boong
                        if (active) s.pos = Vector2.MoveTowards(s.pos, boat.HullContact(s.pos, 5f, out _, out _), 90f * dt);
                        if (!s.bitThisLunge && s.t > 0.28f && active)
                        {
                            s.bitThisLunge = true;
                            boat.Damage(BiteDmg(s, sharkZone), s.pos, IsIceKind(s.kind) ? IceKnock[s.kind - Seal] : 30f);
                        }
                        if (s.t > 0.65f)
                        {
                            s.state = S.Rest; s.t = 0; s.speed = 0f;
                            // cá mập biển dừa quay lưng lùi ra; thú biển băng vẫn nhìn thẳng vào thuyền (không quay đầu bỏ chạy)
                            s.heading = IsIceKind(s.kind) ? Mathf.Atan2(toBoat.y, toBoat.x) : Mathf.Atan2(-toBoat.y, -toBoat.x);
                            s.restTime = s.kind == Greenland ? Random.Range(0.4f, 0.7f) : s.kind == Orca ? Random.Range(1.6f, 2.2f) : s.kind == Seal ? Random.Range(1.4f, 2f) : Random.Range(RestMin, RestMax);
                            if (s.kind == Orca) s.dashCool = Random.Range(3f, 4.5f);
                        }
                        break;

                    case S.Rest:
                    {
                        // sau cú cắn: lùi ra một quãng ngắn, rồi nổi vây ĐỨNG IM thở một lúc (cơ hội để chạy… hoặc sau này để săn)
                        if (!IsIceKind(s.kind) && s.t < 0.5f && active) Steer(s, -toBoat, 40f, 6f, dt);
                        else
                        {
                            s.speed = Mathf.MoveTowards(s.speed, 0f, 80f * dt);
                            s.pos += new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading)) * s.speed * dt;
                            // từ từ quay mũi về phía thuyền
                            if (active && toBoat.sqrMagnitude > 1f)
                                s.heading = Mathf.MoveTowardsAngle(s.heading * Mathf.Rad2Deg, Mathf.Atan2(toBoat.y, toBoat.x) * Mathf.Rad2Deg, (IsIceKind(s.kind) ? 240f : 90f) * dt) * Mathf.Deg2Rad;
                        }
                        if (boatSafe) { s.state = S.Leave; break; }
                        // nghỉ chừng 1 giây rồi lao ngay vào thuyền (gồng ngắn hơn bình thường)
                        if (s.t > s.restTime) { s.state = S.Chase; s.t = 0; s.lostTimer = 0; s.dashT = 0f; s.windT = s.kind == Orca || s.kind == Greenland ? 0f : WindAfterBite; WaterSurface.Splash(s.pos, 0.8f, 5); }
                        break;
                    }

                    case S.Leave:
                        Steer(s, active ? -toBoat : new Vector2(0, -1), LeaveSpeed, 1.5f, dt);
                        if (dist > 320f || !active)
                        {
                            Despawn(s);
                            sharks.RemoveAt(i);
                            continue;
                        }
                        break;
                }

                // biển băng: thú đang nổi lưng húc trúng tảng băng thì băng vỡ tan (lặn sâu thì chui qua bên dưới)
                if (ice && Surfaced(s)) SmashBergs(s);

                // không bơi xuyên qua thân thuyền: lấn vào thì đẩy ra ngoài mạn
                if (active && s.state != S.Bite)
                {
                    Vector2 cp = boat.HullContact(s.pos, 4f, out bool inHull, out _);
                    if (inHull) s.pos = cp;
                }
                // không bơi vào bờ / ra ngoài biển
                if (s.pos.y > BeachLayout.Shore(s.pos.x) - 30f) s.pos.y = BeachLayout.Shore(s.pos.x) - 30f;

                Draw(s);
                DrawArrow(s, dist);
            }
        }

        /// Orca nhảy vọt khỏi mặt nước (4 khung, hình bay từ trái sang phải → lật khi nhảy sang trái).
        void DrawSpecial(Shark s, float time)
        {
            s.shadow.enabled = false; s.fin.enabled = false; s.lunge.enabled = false;
            foreach (var sr in s.stuckSr) if (sr.enabled) sr.enabled = false;
            var ex = s.extra;
            ex.enabled = true;
            int f = s.t < 0.25f ? 0 : s.t < 0.55f ? 1 : s.t < 0.82f ? 2 : 3;
            ex.sprite = breach[f];
            ex.flipX = !s.breachRight;
            Vector2 pv = BeachArt.PredPivot(Orca, BeachArt.PredSheetBreach);
            // khung nào cũng giữ thân orca ngay tại vị trí mô phỏng (hình có sẵn quãng bay ngang)
            float dx = (pv.x - BreachBodyX[f]) * (s.breachRight ? 1f : -1f);
            Vector3 bw = BeachLayout.ToWorld(s.pos + new Vector2(Mathf.Round(dx), 0f));
            bw.z = BeachLayout.ToWorld(s.pos).z;
            ex.transform.position = bw;
            ex.sortingOrder = BeachLayout.Order(s.pos.y);
            s.hitAge += Time.deltaTime;
            ex.color = s.hitAge < 0.18f ? new Color(1f, 0.55f, 0.5f) : Color.white;
            bool showHp = s.hp < s.maxHp;
            if (s.hpSr.enabled != showHp) s.hpSr.enabled = showHp;
            if (showHp)
            {
                s.hpSr.sprite = hpBar[Mathf.Clamp(Mathf.CeilToInt(s.hp / s.maxHp * 10f), 0, 10)];
                s.hpSr.transform.position = BeachLayout.ToWorld(s.pos + new Vector2(0, -64f));
            }
        }

        /// Mũi tên ở mép màn hình chỉ về cá mập đang để ý (vàng) / đang đuổi (đỏ) khi nó nằm ngoài khung hình.
        void DrawArrow(Shark s, float dist)
        {
            // có lao móc: cá mập đang lượn gần đó cũng hiện mũi tên (để đi săn)
            bool threat = s.state == S.Stalk || s.state == S.Chase || s.state == S.Rest || s.state == S.Breach
                          || (s.state == S.Roam && (s.drawn || (Progress.HasHarpoon && dist < 300f)));
            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float halfW = BeachLayout.RefW / 2f, halfH = UiKit.HalfH(cam);
            Vector2 d = s.pos - camMap;
            // vùng đặt mũi tên: chừa hàng HUD + thanh máu ở trên, joystick ở dưới
            float left = -halfW + 9, right = halfW - 9, top = UiKit.HudTop(cam) + 76 + UiKit.DiamondRowH, bottom = halfH - 12;
            bool onScreen = d.x > -halfW + 4 && d.x < halfW - 4 && d.y > -halfH + 4 && d.y < halfH - 4;
            s.arrow.enabled = threat && !onScreen && Mathf.Repeat(Time.time, BlinkPeriod(dist)) < BlinkPeriod(dist) * 0.62f;
            if (!s.arrow.enabled) return;

            // đi từ tâm màn hình theo hướng cá mập tới khi chạm khung
            float kx = d.x > 0 ? right / d.x : d.x < 0 ? left / d.x : float.MaxValue;
            float ky = d.y > 0 ? bottom / d.y : d.y < 0 ? top / d.y : float.MaxValue;
            Vector2 p = d * Mathf.Min(kx, ky);
            // mép phải giữa màn hình là cột nút balo / album: mũi tên rơi vào đó thì né sang trái cột
            float colTop = UiKit.SideColTop(cam);
            if (p.x > UiKit.SideColLeft - 6f && p.y > UiKit.SideColTopAll(cam) - 6f && p.y < colTop + UiKit.SideColFullH + 6f) p.x = UiKit.SideColLeft - 8f;
            float ang = Mathf.Atan2(d.y, d.x);
            int dir = ((Mathf.RoundToInt(ang / (Mathf.PI * 2f) * ArrowDirs) % ArrowDirs) + ArrowDirs) % ArrowDirs;
            s.arrow.sprite = arrowSprites[s.state == S.Chase || s.state == S.Breach ? 1 : 0, dir];
            s.arrow.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(p.x) / BeachLayout.PPU),
                                                          BeachLayout.Snap(-Mathf.Round(p.y) / BeachLayout.PPU), 10);
        }

        /// Càng gần càng nháy nhanh.
        static float BlinkPeriod(float dist) => Mathf.Lerp(0.18f, 0.7f, Mathf.InverseLerp(60f, 220f, dist));

        static bool Surfaced(Shark s) => s.state == S.Stalk || s.state == S.Chase || s.state == S.Rest || s.state == S.Bite
                                         || s.state == S.Breach || (s.state == S.Leave && IsIceKind(s.kind));

        /// Thân thú (nằm ngang theo hình nhìn nghiêng) chạm tảng băng → húc vỡ, khựng lại một chút.
        static void SmashBergs(Shark s)
        {
            var rocks = BeachLayout.SeaRocks;
            float halfX = BeachArt.HuntHalfLen(s.kind) * 0.8f, halfY = 3f + BeachArt.SharkScale(s.kind) * 2f;
            for (int i = 0; i < rocks.Length; i++)
            {
                if (BeachLayout.RockGone[i]) continue;
                var r = rocks[i];
                float dx = Mathf.Abs(r.x - s.pos.x), dy = Mathf.Abs(r.y - s.pos.y);
                if (dx > r.z + halfX || dy > r.z + halfY) continue;
                if (IceBergs.Smash(i, s.pos)) s.speed *= 0.6f;
            }
        }

        /// Số cá mập đang nhắm vào thuyền (để ý / đuổi / cắn / nghỉ sau cú cắn).
        int Hunting()
        {
            int n = 0;
            foreach (var s in sharks)
                if (s.state == S.Stalk || s.state == S.Chase || s.state == S.Bite || s.state == S.Rest || s.state == S.Breach) n++;
            return n;
        }

        void Steer(Shark s, Vector2 dir, float speed, float turn, float dt, float accel = 60f)
        {
            if (dir.sqrMagnitude > 0.01f)
            {
                float target = Mathf.Atan2(dir.y, dir.x);
                s.heading = Mathf.MoveTowardsAngle(s.heading * Mathf.Rad2Deg, target * Mathf.Rad2Deg, turn * Mathf.Rad2Deg * dt) * Mathf.Deg2Rad;
            }
            s.speed = Mathf.MoveTowards(s.speed, speed, accel * dt);
            s.pos += new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading)) * s.speed * dt;
        }

        /// Hướng nhìn: chỉ trái / phải + ngóc / chúc đầu, có trễ để không giật hình khi bơi chéo.
        static void UpdateFacing(Shark s, Vector2 look)
        {
            if (look.x > 0.2f) s.faceRight = true;
            else if (look.x < -0.2f) s.faceRight = false;
            // y bản đồ hướng xuống: bơi lên màn hình (y âm) → ngóc đầu (-1)
            if (look.y < -0.55f) s.tilt = -1;
            else if (look.y > 0.55f) s.tilt = 1;
            else if (Mathf.Abs(look.y) < 0.35f) s.tilt = 0;
        }

        /// Chỗ găm lao trên lưng (hoặc trên bụng xác) so với tâm hình, theo vị trí lưu lúc trúng (o.x dọc thân −12..11, o.y lệch ngang).
        public static Vector2 HarpoonOffset(int kind, int tilt, bool faceRight, Vector2 o, bool carcass)
        {
            float u = Mathf.Clamp01((o.x + 12f) / 23f);
            float t = kind == Orca ? 0.66f + u * 0.14f : 0.42f + u * 0.3f;      // orca: tránh chân vây lưng
            Vector2 d = BeachArt.PredBackPoint(kind, tilt, t, carcass) - BeachArt.PredPivot(kind, carcass ? BeachArt.PredSheetCarcass : BeachArt.PredSheetSwim);
            d.y += Mathf.Round(o.y * 0.3f);
            if (!faceRight) d.x = -d.x;
            return new Vector2(Mathf.Round(d.x), Mathf.Round(d.y));
        }

        void Draw(Shark s)
        {
            float time = Time.time;
            if (s.extra != null) s.extra.enabled = false;
            if (s.state == S.Breach)
            {
                DrawSpecial(s, time);
                return;
            }
            var boat = Boat.Instance;
            bool biting = s.state == S.Bite;
            Vector2 look = new Vector2(Mathf.Cos(s.heading), Mathf.Sin(s.heading));
            if (biting && boat != null)
            {
                // cắn: luôn quay mặt về phía thuyền, đầu ngang
                Vector2 tb = boat.Pos - s.pos;
                look = new Vector2(tb.x, 0f);
            }
            else if (s.state == S.Rest && s.speed < 5f && boat != null)
                look = (boat.Pos - s.pos).normalized;
            UpdateFacing(s, look);
            if (biting) s.tilt = 0;
            int ti = s.tilt + 1;
            bool flip = !s.faceRight;

            // lượn lờ / lặn / bỏ đi: chìm dưới nước (cả thân nhuộm màu nước). Để ý thuyền / đuổi / nghỉ: nổi lưng + vây cắt mặt nước.
            bool underwater = s.state == S.Roam || (s.state == S.Leave && !IsIceKind(s.kind));
            Color flash = s.hitAge < 0.18f ? new Color(1f, 0.55f, 0.5f) : Color.white;
            s.hitAge += Time.deltaTime;

            // ---- thân bơi chìm ----
            s.shadow.enabled = underwater && !biting;
            if (s.shadow.enabled)
            {
                int f = Mathf.FloorToInt(time * (s.speed > 40f ? 9f : 5f) + s.phase) % BeachArt.PredSwimFrames;
                s.shadow.sprite = swimK[s.kind][ti, f];
                s.shadow.flipX = flip;
                s.shadow.transform.position = BeachLayout.ToWorld(s.pos);
                s.shadow.color = new Color(1, 1, 1, s.state == S.Roam ? 0.85f : 0.7f);
            }

            // ---- nổi lưng / vây cắt mặt nước ----
            s.fin.enabled = !underwater && !biting;
            if (s.fin.enabled)
            {
                int f = Mathf.FloorToInt(time * 3f + s.phase) % BeachArt.PredSurfaceFrames;
                s.fin.sprite = surfK[s.kind][ti, f];
                s.fin.flipX = flip;
                // lúc mới để ý: trồi dần lên trong 0.4 giây đầu
                float rise = s.state == S.Stalk ? Mathf.Round((1f - Mathf.Clamp01(s.t / 0.4f)) * 5f) : 0f;
                // gồng mình trước cú lao: rung qua lại 1 px
                float shake = s.state == S.Chase && s.windT > 0f ? (Mathf.FloorToInt(time * 30f) % 2 == 0 ? 1f : -1f) : 0f;
                // xếp lớp theo CHỖ CON THÚ Ở TRÊN MẶT NƯỚC – chen đúng giữa các lát của thuyền
                Vector3 fp = BeachLayout.ToWorld(s.pos + new Vector2(shake, rise + Mathf.Round(Mathf.Sin(time * 3f + s.phase) * 0.6f)));
                fp.z = BeachLayout.ToWorld(s.pos).z;
                s.fin.transform.position = fp;
                s.fin.sortingOrder = BeachLayout.Order(s.pos.y);
                s.fin.color = flash;
                bool dashing = s.state == S.Chase && s.dashT > 0f;
                if (Mathf.Repeat(time + s.phase, dashing ? 0.07f : s.state == S.Chase ? 0.12f : 0.3f) < Time.deltaTime)
                    WaterSurface.Splash(s.pos + new Vector2(0, 2), s.state == S.Chase ? 0.35f : 0.2f, s.state == S.Chase ? 1 : 0);
            }

            // ---- ngóc lên cắn ----
            s.lunge.enabled = biting;
            if (biting)
            {
                // thuyền máy (mạn cao): bản thấp – không chồm qua mạn lên boong
                bool big = boat != null && boat.Type.Motor;
                s.lunge.sprite = (big ? biteLowK : biteK)[s.kind][s.t > 0.22f ? 1 : 0];
                s.lunge.flipX = flip;
                Vector3 lp = BeachLayout.ToWorld(s.pos);
                lp.z = BeachLayout.ToWorld(s.pos).z - 0.00001f;
                s.lunge.transform.position = lp;
                s.lunge.sortingOrder = BeachLayout.Order(s.pos.y);
                s.lunge.color = flash;
            }

            // ---- lao đang găm trên lưng (chỉ thấy khi nổi lên) ----
            bool surfaced = s.fin.enabled;
            for (int i = 0; i < s.stuckSr.Length; i++)
            {
                var sr = s.stuckSr[i];
                bool on = i < s.stuck.Count && surfaced;
                if (sr.enabled != on) sr.enabled = on;
                if (!on) continue;
                Vector2 o = s.stuck[i];
                sr.sprite = stuckSprites[o.y < 0f ? 0 : 1];
                sr.flipX = flip;
                Vector3 hp = BeachLayout.ToWorld(s.pos + HarpoonOffset(s.kind, s.tilt, s.faceRight, o, false));
                hp.z = BeachLayout.ToWorld(s.pos).z - 0.00002f;          // ngay trước thân, cùng lớp
                sr.transform.position = hp;
                sr.sortingOrder = BeachLayout.Order(s.pos.y);
            }

            // ---- thanh máu nhỏ trên đầu khi đã bị đâm ----
            bool showHp = s.hp < s.maxHp && !underwater;
            if (s.hpSr.enabled != showHp) s.hpSr.enabled = showHp;
            if (showHp)
            {
                s.hpSr.sprite = hpBar[Mathf.Clamp(Mathf.CeilToInt(s.hp / s.maxHp * 10f), 0, 10)];
                s.hpSr.transform.position = BeachLayout.ToWorld(s.pos + new Vector2(0, -surfTop[s.kind]));
            }
        }
    }
}
