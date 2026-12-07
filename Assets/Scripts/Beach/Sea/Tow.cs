using System.Collections.Generic;
using UnityEngine;
using Beach.Fishing;
using Beach.UI;
using Beach.Pixel;

namespace Beach
{
    /// <summary>
    /// Xác cá mập săn được: nổi bụng, buộc dây kéo theo sau đuôi thuyền (lao vẫn găm trên xác).
    ///  - Kéo tối đa: thuyền chèo 1, thuyền máy 2, tàu lớn 4. Mỗi xác làm thuyền chậm 10%.
    ///  - Thuyền hết chỗ kéo: xác nằm lại, 30 giây sau chìm mất.
    ///  - Hết chỗ kéo mà hạ thêm con đắt hơn: tự thả (các) con rẻ nhất ra để buộc con mới.
    ///  - Cập bến: xác chuyển vào balo; balo đầy thì chờ, có chỗ trống là tự vào ngay (Progress.PendingHunt).
    ///  - Vỡ thuyền: mất hết.
    /// </summary>
    public class Tow : MonoBehaviour
    {
        static Tow instance;

        [Header("Prefab (Assets/Prefabs/Sea) – tạo bằng menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển")]
        [Tooltip("Một xác cá mập nổi + các lao găm trên xác. Lấy từ kho, chìm / cập bến thì cất lại.")]
        [SerializeField] CarcassRig carcassPrefab;
        [Tooltip("Một chấm của sợi dây kéo xác (cần MaxRopeDots chấm, tạo một lần).")]
        [SerializeField] SpriteRenderer ropePrefab;
        [Tooltip("Tạo sẵn bấy nhiêu xác khi vào game.")]
        [SerializeField, Min(0)] int prewarm = 2;
        PrefabPool<CarcassRig> carcassPool;

        static readonly int[] CapacityByBoat = { 1, 2, 4, 4 };
        const float SlowPerCarcass = 0.1f, LooseSinkTime = 30f, RopeLen = 14f;
        const int MaxRopeDots = 64;

        class Carcass
        {
            public int kind;
            public Catch fish;
            public Vector2 pos;
            public float heading, age, phase;
            public bool faceRight = true;
            public int tilt;
            public List<Vector2> harpoons;
            public CarcassRig rig;
            public SpriteRenderer sr;
            public SpriteRenderer[] stuck;
        }

        readonly List<Carcass> towed = new List<Carcass>(), loose = new List<Carcass>();
        readonly Sprite[][] carcassSprites = new Sprite[Sharks.Kinds][];   // [loài][tilt+1]
        /// Xác orca to: chiếm 2 chỗ kéo, mỗi con làm chậm 25% (các loài khác 1 chỗ, 10%).
        static int Slots(int kind) => kind == Sharks.Orca ? 2 : 1;
        static float Slow(int kind) => kind == Sharks.Orca ? 0.25f : SlowPerCarcass;
        public static int UsedSlots { get { int n = 0; if (instance != null) foreach (var c in instance.towed) n += Slots(c.kind); return n; } }
        Sprite[] stuckSprites;
        Sprite ropeDot;
        readonly SpriteRenderer[] rope = new SpriteRenderer[MaxRopeDots];
        Material lit;
        readonly List<Catch> justDelivered = new List<Catch>();

        public static int Count => instance == null ? 0 : instance.towed.Count;
        public static int Capacity => CapacityByBoat[Mathf.Clamp(Progress.EquippedBoat, 0, CapacityByBoat.Length - 1)];
        /// Hệ số tốc độ thuyền khi đang kéo xác.
        public static float SpeedFactor { get { float f = 1f; if (instance != null) foreach (var c in instance.towed) f -= Slow(c.kind); return Mathf.Max(0.3f, f); } }

        /// Chấm dây kéo xác 2x2 (Editor xuất ra PNG).
        public static PixelCanvas RopeDotCanvas()
        {
            var dot = new PixelCanvas(2, 2);
            dot.Set(0, 0, new Color32(226, 204, 156, 255)); dot.Set(1, 0, new Color32(176, 150, 106, 255));
            dot.Set(0, 1, new Color32(150, 124, 86, 255));
            return dot;
        }

        public void Build(Material litMat)
        {
            instance = this;
            lit = litMat;
            int k0 = Islands.IsIce ? Sharks.Seal : 0, k1 = Islands.IsIce ? Sharks.Kinds : Sharks.Seal;
            for (int k = k0; k < k1; k++)
            {
                // xác nổi ngửa bụng nhìn nghiêng 3/4: [tilt+1], quay phải (lật X khi quay trái)
                Vector2 pv = BeachArt.PredPivot(k, BeachArt.PredSheetCarcass);
                var art = PredatorArtAsset.Kind(k);
                if (art != null) { carcassSprites[k] = art.carcass; continue; }
                carcassSprites[k] = new Sprite[3];
                for (int t = -1; t <= 1; t++) carcassSprites[k][t + 1] = BeachArt.PredCarcassCanvas(k, t).ToSprite(pv.x, pv.y);
            }
            var common = PredatorArtAsset.Common;
            stuckSprites = common != null ? common.harpoonStuck : BeachArt.HarpoonStuck();
            ropeDot = common != null ? common.ropeDot : RopeDotCanvas().ToSprite(1, 1);
            carcassPool = new PrefabPool<CarcassRig>(carcassPrefab, transform, FallbackCarcass, prewarm);
            for (int i = 0; i < rope.Length; i++)
            {
                if (ropePrefab != null)
                {
                    rope[i] = Instantiate(ropePrefab, transform, false);
                    rope[i].name = "TowRope"; rope[i].gameObject.SetActive(true); rope[i].enabled = false;
                }
                else rope[i] = UiKit.NewSr("TowRope", transform, lit, 0);
            }
        }

        /// Giàn giáo tạm khi chưa gán prefab: dựng y như CarcassRig mặc định.
        CarcassRig FallbackCarcass(Transform parent)
        {
            var go = new GameObject("SharkCarcass");
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<CarcassRig>();
            r.body = UiKit.NewSr("Body", go.transform, lit, 0);
            r.body.enabled = true;
            r.stuck = new SpriteRenderer[6];
            for (int i = 0; i < r.stuck.Length; i++) r.stuck[i] = UiKit.NewSr("Harpoon" + i, go.transform, lit, 0);
            return r;
        }

        // =====================================================================
        public static void AddCarcass(int kind, Vector2 pos, float heading, List<Vector2> harpoons)
        {
            if (instance == null) return;
            var sp = Sharks.HuntedOf(kind);
            if (sp == null) return;
            int cm = Mathf.RoundToInt(Mathf.Lerp(sp.MinCm, sp.MaxCm, Mathf.Pow(Random.value, 1.3f)));
            string place = SeaZones.Names[Mathf.Clamp(SeaZones.ZoneAt(pos.y), 0, SeaZones.Names.Length - 1)];
            var c = new Carcass
            {
                kind = kind, fish = FishData.Make(sp, cm, place, false), pos = pos, heading = heading,
                phase = Random.value * 6f, harpoons = new List<Vector2>(harpoons)
            };
            c.rig = instance.carcassPool.Get();
            c.sr = c.rig.body;
            c.stuck = new SpriteRenderer[Mathf.Min(c.rig.stuck.Length, c.harpoons.Count)];
            for (int i = 0; i < c.stuck.Length; i++) c.stuck[i] = c.rig.stuck[i];

            bool sailing = Boat.Instance != null && Boat.Instance.Sailing;
            int need = Slots(kind);
            // hết chỗ kéo: nếu con mới đắt hơn thì thả (các) con rẻ nhất ra cho đủ chỗ
            string swapped = null;
            if (sailing && UsedSlots + need > Capacity && need <= Capacity)
            {
                var cheap = new List<Carcass>(instance.towed);
                cheap.Sort((x, y) => FishData.Price(x.fish).CompareTo(FishData.Price(y.fish)));
                var drop = new List<Carcass>();
                int free = Capacity - UsedSlots, lostPrice = 0;
                foreach (var o in cheap)
                {
                    if (free >= need) break;
                    drop.Add(o); free += Slots(o.kind); lostPrice += FishData.Price(o.fish);
                }
                if (free >= need && lostPrice < FishData.Price(c.fish))
                {
                    foreach (var o in drop)
                    {
                        instance.towed.Remove(o);
                        o.age = 0f;
                        instance.loose.Add(o);                       // xác bị thả nổi lại rồi chìm dần
                        WaterSurface.Splash(o.pos, 0.9f, 8);
                    }
                    swapped = drop.Count == 1 ? drop[0].fish.Species.Name : drop.Count + " con rẻ hơn";
                }
            }
            if (sailing && UsedSlots + need <= Capacity)
            {
                instance.towed.Add(c);
                Msg("Hạ được " + sp.Name + "!",
                    swapped != null ? "Thả " + swapped + " để kéo con đắt hơn (" + UsedSlots + "/" + Capacity + " chỗ)"
                                    : "Đã buộc dây kéo theo (" + UsedSlots + "/" + Capacity + " chỗ)", new Color32(255, 214, 80, 255));
            }
            else
            {
                instance.loose.Add(c);
                Msg("Hạ được " + sp.Name + "!", "Thuyền hết chỗ kéo – xác sẽ chìm", new Color32(255, 170, 110, 255));
            }
            instance.Draw(c, Time.time, 1f);     // đặt hình + vị trí ngay (prefab còn hình xem trước)
        }

        /// Cập bến: chuyển các xác đang kéo vào balo (hoặc hàng chờ khi balo đầy).
        public static int DeliverAll()
        {
            if (instance == null || instance.towed.Count == 0) return 0;
            int n = instance.towed.Count;
            foreach (var c in instance.towed)
            {
                if (Progress.RecordCatch(c.fish, false)) AlbumUI.MarkNew();     // album: cá mập săn được
                Progress.AddPendingHunt(c.fish);
                instance.Remove(c);
            }
            instance.towed.Clear();
            instance.justDelivered.Clear();
            Progress.DeliverPendingHunt(instance.justDelivered);
            int waiting = Progress.PendingHunt.Count;
            if (waiting > 0)
                Msg("Balo đầy!", "Giải phóng chỗ để nhận " + waiting + (Islands.IsIce ? " con thú săn" : " cá mập"), new Color32(255, 150, 110, 255));
            else
                Msg("Đã mang về " + n + (Islands.IsIce ? " con thú săn" : " cá mập"), (Islands.IsIce ? "Đem bán cho bà Sương nhé" : "Đem bán cho ông Tư nhé"), new Color32(255, 214, 80, 255));
            return n;
        }

        /// Vỡ thuyền: mất hết xác.
        public static void ClearAll()
        {
            if (instance == null) return;
            foreach (var c in instance.towed) instance.Remove(c);
            foreach (var c in instance.loose) instance.Remove(c);
            instance.towed.Clear();
            instance.loose.Clear();
        }

        void Remove(Carcass c)
        {
            carcassPool.Release(c.rig);
        }

        static void Msg(string a, string b, Color32 col)
        {
            if (SeaHud.Instance != null) SeaHud.Instance.ShowMessage(a, b, col, 2.4f);
        }

        // =====================================================================
        void Update()
        {
            float dt = Time.deltaTime, time = Time.time;

            // cá mập đang chờ: balo vừa có chỗ là tự vào
            if (Progress.PendingHunt.Count > 0 && !Backpack.IsFull)
            {
                justDelivered.Clear();
                if (Progress.DeliverPendingHunt(justDelivered) > 0)
                {
                    string name = justDelivered.Count == 1 ? justDelivered[0].Species.Name : justDelivered.Count + " cá mập";
                    int left = Progress.PendingHunt.Count;
                    Msg("Đã nhận " + name + " vào balo", left > 0 ? "Còn " + left + " con đang chờ chỗ trống" : null, new Color32(140, 240, 150, 255));
                }
            }

            // kéo theo: mỗi xác bám vào đuôi của cái phía trước bằng một sợi dây
            var boat = Boat.Instance;
            int dots = 0;
            if (boat != null && towed.Count > 0)
            {
                Vector2 fw = new Vector2(Mathf.Cos(boat.Heading), Mathf.Sin(boat.Heading));
                Vector2 anchor = boat.HullCenter - fw * (boat.HullHalfLen - 1f);      // móc kéo ở đuôi, ngay mặt nước
                foreach (var c in towed)
                {
                    float half = BeachArt.HuntHalfLen(c.kind);
                    Vector2 d = c.pos - anchor;
                    float len = d.magnitude, want = RopeLen + half;
                    if (len > want) { c.pos = anchor + d / len * want; len = want; }
                    if (len > 0.5f) c.heading = Mathf.Atan2(-d.y, -d.x);           // đầu xác hướng về phía dây kéo
                    // xác không được lấn vào thân thuyền (lúc thuyền quay gắt / lùi): xét đầu, giữa, đuôi xác
                    Vector2 cdir = new Vector2(Mathf.Cos(c.heading), Mathf.Sin(c.heading));
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 q = c.pos + cdir * (half * 0.8f * k);
                        Vector2 cp = boat.HullContact(q, 5f * BeachArt.SharkScale(c.kind), out bool inHull, out _);
                        if (inHull) c.pos += cp - q;
                    }
                    Vector2 head = c.pos + new Vector2(Mathf.Cos(c.heading), Mathf.Sin(c.heading)) * half;
                    // dây: chấm cách 3 px từ móc kéo tới đầu xác
                    float ropeLen = Vector2.Distance(anchor, head);
                    for (float s = 2f; s < ropeLen && dots < rope.Length; s += 3f)
                    {
                        Vector2 p = Vector2.Lerp(anchor, head, s / ropeLen) + new Vector2(0, Mathf.Sin(s / ropeLen * Mathf.PI) * 1.5f);
                        var sr = rope[dots++];
                        sr.enabled = true;
                        sr.sprite = ropeDot;
                        sr.transform.position = BeachLayout.ToWorld(p);
                        sr.sortingOrder = BeachLayout.Order(p.y) - 1;
                    }
                    // xác bị kéo rẽ nước
                    if (boat.Velocity.sqrMagnitude > 200f && Mathf.Repeat(time + c.phase, 0.35f) < dt)
                        WaterSurface.Splash(head, 0.3f, 0);
                    anchor = c.pos - new Vector2(Mathf.Cos(c.heading), Mathf.Sin(c.heading)) * half;
                }
            }
            for (int i = dots; i < rope.Length; i++) if (rope[i].enabled) rope[i].enabled = false;

            foreach (var c in towed) Draw(c, time, 1f);
            for (int i = loose.Count - 1; i >= 0; i--)
            {
                var c = loose[i];
                c.age += dt;
                if (c.age >= LooseSinkTime) { WaterSurface.Splash(c.pos, 0.8f, 6); Remove(c); loose.RemoveAt(i); continue; }
                float a = c.age > LooseSinkTime - 5f ? Mathf.Ceil((LooseSinkTime - c.age) / 5f * 4f) / 4f : 1f;
                Draw(c, time, a);
            }
        }

        void Draw(Carcass c, float time, float alpha)
        {
            Vector2 fw = new Vector2(Mathf.Cos(c.heading), Mathf.Sin(c.heading));
            if (fw.x > 0.2f) c.faceRight = true; else if (fw.x < -0.2f) c.faceRight = false;
            if (fw.y < -0.55f) c.tilt = -1; else if (fw.y > 0.55f) c.tilt = 1; else if (Mathf.Abs(fw.y) < 0.35f) c.tilt = 0;
            float bob = Mathf.Round(Mathf.Sin(time * 1.6f + c.phase) * 0.8f);
            Vector2 p = c.pos + new Vector2(0, bob);
            c.sr.sprite = carcassSprites[c.kind][c.tilt + 1];
            c.sr.flipX = !c.faceRight;
            Vector3 cw = BeachLayout.ToWorld(p);
            cw.z = BeachLayout.ToWorld(c.pos).z;            // xếp lớp theo chỗ nổi trên mặt nước
            c.sr.transform.position = cw;
            int order = BeachLayout.Order(c.pos.y);
            c.sr.sortingOrder = order;
            c.sr.color = new Color(1, 1, 1, alpha);
            // lao vẫn găm trên xác (ngửa bụng)
            for (int i = 0; i < c.stuck.Length; i++)
            {
                Vector2 o = c.harpoons[i];
                var sr = c.stuck[i];
                sr.enabled = true;
                sr.sprite = stuckSprites[o.y < 0f ? 1 : 0];
                sr.flipX = !c.faceRight;
                Vector3 hw = BeachLayout.ToWorld(p + Sharks.HarpoonOffset(c.kind, c.tilt, c.faceRight, o, true));
                hw.z = cw.z - 0.00002f;                          // ngay trên xác, cùng lớp
                sr.transform.position = hw;
                sr.sortingOrder = order;
                sr.color = new Color(1, 1, 1, alpha);
            }
        }
    }
}
