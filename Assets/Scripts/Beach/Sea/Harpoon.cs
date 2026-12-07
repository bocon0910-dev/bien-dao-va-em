using UnityEngine;
using Beach.Fishing;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Lao móc săn cá mập – tự động: người chơi chỉ lái thuyền giữ khoảng cách, cá mập (đang nổi vây) vào tầm là ném.
    ///  - Thuyền chèo: ngồi, một tay vẫn chèo, tay kia giơ lao ném.
    ///  - Thuyền máy / tàu lớn: có cá mập quanh đó thì nhân vật ra boong đuôi đứng ném, thuyền vẫn chạy theo hướng lái.
    ///  - Ném đón đầu theo hướng bơi; con đang phóng vụt đổi hướng thì có thể trượt (lao rơi xuống nước).
    ///  - Trúng: lao găm luôn vào con cá (Sharks lưu lại), kéo xác về vẫn còn.
    /// Sức mạnh / tầm ném / tốc độ ném lấy từ Progress (nâng ở chú Ba).
    /// </summary>
    [DefaultExecutionOrder(-40)]    // chạy trước PlayerController để tư thế ném áp dụng ngay khung hình này
    public class Harpoon : MonoBehaviour
    {
        /// Thuyền máy / tàu lớn: nhân vật đang đứng ở boong đuôi để săn (Boat cho hiện người, ẩn người lái trong ca-bin).
        public static bool OnDeck { get; private set; }
        /// Đang dùng tư thế ném – FishingController không được xoá PoseOverride.
        public static bool PoseActive { get; private set; }
        /// Thuyền chèo: khung tư thế ngồi ném (-1 = không ném, 0 = gồng, 1 = vừa phóng).
        public static int SeatFrame { get; private set; } = -1;
        public static BeachArt.Facing ThrowFacing { get; private set; } = BeachArt.Facing.Right;

        const float WindupTime = 0.22f, ReleaseTime = 0.2f, ShotSpeed = 230f, DeckLinger = 2.2f;
        const int MaxShots = 6;

        class Shot
        {
            public bool on;
            public Vector2 from, to;
            public float t, dur, arc, dmg;
            public int target;
            public SpriteRenderer sr;
        }

        [Header("Prefab (Assets/Prefabs/Sea) – tạo bằng menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển")]
        [Tooltip("Lao cầm trên tay lúc gồng (thuyền máy). Một SpriteRenderer, hình đổi theo hướng ngắm lúc chơi.")]
        [SerializeField] SpriteRenderer heldPrefab;
        [Tooltip("Một mũi lao đang bay. Lấy từ kho (pool), bay xong cất lại – sửa prefab là mọi mũi lao đổi theo.")]
        [SerializeField] SpriteRenderer shotPrefab;
        [Tooltip("Tạo sẵn bấy nhiêu mũi lao khi vào game để không giật lúc ném.")]
        [SerializeField, Min(0)] int prewarm = MaxShots;

        readonly Shot[] shots = new Shot[MaxShots];
        PrefabPool<SpriteRenderer> shotPool;
        Sprite[] fly;
        Sprite[,] poses;
        SpriteRenderer held;
        PlayerController player;
        float cool, phaseT = -1f, deckT;
        int target;
        Vector2 aimPos;

        public void Build(PlayerController p, Material lit)
        {
            // thiếu prefab / hình → báo lỗi ghi rõ ô Inspector rồi tắt hệ thống (không vẽ thay thế)
            var common = PredatorArtAsset.Common;           // ô trống / thiếu hình: Slot đã báo lỗi
            if (heldPrefab == null) Debug.LogError("[BienDao] Ô Systems/Harpoon → Held Prefab đang trống – kéo prefab lao cầm tay vào. Phóng lao bị tắt.");
            if (shotPrefab == null) Debug.LogError("[BienDao] Ô Systems/Harpoon → Shot Prefab đang trống – kéo prefab mũi lao bay vào. Phóng lao bị tắt.");
            if (common == null || heldPrefab == null || shotPrefab == null) { enabled = false; return; }
            player = p;
            fly = common.harpoonFly;
            poses = Beach.Fishing.FishingArtAsset.LoadPoses();
            if (poses == null) { Debug.LogError("[Harpoon] Thiếu 24 hình tư thế câu (Systems/Fishing → Fishing Art → Poses): tắt lao cá.", this); enabled = false; return; }
            held = Instantiate(heldPrefab, transform, false); held.name = "HarpoonHeld"; held.gameObject.SetActive(true); held.enabled = false;
            shotPool = new PrefabPool<SpriteRenderer>(shotPrefab, transform, null, prewarm);
            for (int i = 0; i < shots.Length; i++) shots[i] = new Shot();
            OnDeck = PoseActive = false;
            SeatFrame = -1;
        }

        void Update()
        {
            if (player == null) return;
            var boat = Boat.Instance;
            float dt = Time.deltaTime;
            cool -= dt;

            bool can = boat != null && boat.Sailing && Progress.HasHarpoon && !FishingController.Busy;
            bool motor = can && boat.Type.Motor;
            Vector2 origin = boat != null ? boat.ThrowOrigin : player.MapPos;
            float range = Progress.HarpoonRange;

            int id = 0; Vector2 tp = Vector2.zero;
            bool found = can && Sharks.FindTarget(origin, range, out id, out tp, out _);
            // thuyền máy: cá mập lảng vảng gần (tầm + 40) là ra boong sẵn sàng; hết thì nán lại một chút rồi vào ca-bin
            if (motor && (found || Sharks.FindTarget(origin, range + 40f, out _, out _, out _))) deckT = DeckLinger;
            else deckT -= dt;
            OnDeck = motor && deckT > 0f;

            // ---- chuỗi ném: gồng → phóng → hồi ----
            if (!can) phaseT = -1f;
            if (phaseT < 0f && found && cool <= 0f) { phaseT = 0f; target = id; aimPos = tp; }
            if (phaseT >= 0f)
            {
                Vector2 vel = Vector2.zero;
                if (Sharks.TryGetShark(target, out Vector2 cur, out vel)) aimPos = cur;
                else if (phaseT < WindupTime) phaseT = -1f;           // con cá đã lặn / chết trước khi kịp ném
                if (phaseT >= 0f)
                {
                    float prev = phaseT;
                    phaseT += dt;
                    if (prev < WindupTime && phaseT >= WindupTime) Release(Hand(boat, origin), vel);
                    if (phaseT >= WindupTime + ReleaseTime) { phaseT = -1f; cool = Progress.HarpoonCooldown; }
                }
            }
            if (found || phaseT >= 0f) ThrowFacing = FacingTo(aimPos - origin);

            UpdatePose(boat, origin);
            UpdateShots(dt);
        }

        static BeachArt.Facing FacingTo(Vector2 d)
        {
            if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0 ? BeachArt.Facing.Right : BeachArt.Facing.Left;
            return d.y > 0 ? BeachArt.Facing.Down : BeachArt.Facing.Up;
        }

        /// Chỗ tay cầm lao (map px).
        Vector2 Hand(Boat boat, Vector2 origin)
        {
            if (boat == null || !boat.Type.Motor) return origin + new Vector2(ThrowFacing == BeachArt.Facing.Left ? -3 : 3, -13);
            BeachArt.RodGeometry(ThrowFacing, BeachArt.Pose.Windup, out Vector2 hand, out _);
            if (ThrowFacing == BeachArt.Facing.Left) hand.x = -hand.x;
            return origin + hand;
        }

        void Release(Vector2 from, Vector2 targetVel)
        {
            Shot s = null;
            foreach (var x in shots) if (!x.on) { s = x; break; }
            if (s == null) return;
            GameAudio.Play(Sfx.HarpoonThrow);
            // ném đón đầu: đoán chỗ con cá sẽ tới khi lao bay tới nơi
            float flight = Vector2.Distance(from, aimPos) / ShotSpeed;
            Vector2 to = aimPos + targetVel * flight;
            s.sr = shotPool.Get();                  // OnGet: bật object, renderer còn tắt
            s.on = true; s.from = from; s.to = to; s.t = 0f; s.target = target;
            s.dur = Mathf.Max(0.12f, Vector2.Distance(from, to) / ShotSpeed);
            s.arc = Mathf.Min(12f, Vector2.Distance(from, to) * 0.15f);
            s.dmg = Progress.HarpoonDamage;
            s.sr.enabled = true;
        }

        void UpdateShots(float dt)
        {
            foreach (var s in shots)
            {
                if (!s.on) continue;
                s.t += dt;
                float k = Mathf.Clamp01(s.t / s.dur);
                Vector2 p = Vector2.Lerp(s.from, s.to, k) + new Vector2(0, -Mathf.Sin(k * Mathf.PI) * s.arc);
                // hướng sprite theo tiếp tuyến đường bay (vòng cung)
                Vector2 v = (s.to - s.from) / s.dur + new Vector2(0, -Mathf.Cos(k * Mathf.PI) * Mathf.PI * s.arc / s.dur);
                s.sr.sprite = fly[DirIndex(v)];
                s.sr.transform.position = BeachLayout.ToWorld(p);
                s.sr.sortingOrder = BeachLayout.Order(Mathf.Max(p.y, s.to.y)) + 40;
                if (k < 1f) continue;
                s.on = false;
                shotPool.Release(s.sr); s.sr = null;
                if (Sharks.TryHit(s.target, s.to, s.dmg)) GameAudio.Play(Sfx.HarpoonHit);
                else { WaterSurface.Splash(s.to, 0.5f, 3); GameAudio.Play(Sfx.SplashSmall, 0.6f); }   // trượt: lao rơi xuống nước
            }
        }

        static int DirIndex(Vector2 v)
        {
            float a = Mathf.Atan2(v.y, v.x);
            return ((Mathf.RoundToInt(a / (Mathf.PI * 2f) * BeachArt.HarpoonDirs) % BeachArt.HarpoonDirs) + BeachArt.HarpoonDirs) % BeachArt.HarpoonDirs;
        }

        void UpdatePose(Boat boat, Vector2 origin)
        {
            bool winding = phaseT >= 0f && phaseT < WindupTime;
            bool motor = boat != null && boat.Type.Motor;

            // thuyền chèo: tư thế ngồi ném (Boat đổi sprite người ngồi)
            SeatFrame = !motor && phaseT >= 0f ? (winding ? 0 : 1) : -1;

            // thuyền máy: đứng ở boong ném – dùng tư thế gồng / phóng của bộ tư thế câu cá
            PoseActive = motor && OnDeck && phaseT >= 0f;
            if (PoseActive)
            {
                player.Facing = ThrowFacing;
                player.PoseOverride = poses[(int)ThrowFacing, (int)(winding ? BeachArt.Pose.Windup : BeachArt.Pose.Pull2)];
            }
            else if (motor && OnDeck) player.Facing = ThrowFacing;

            // lao cầm trên tay lúc gồng (thuyền máy); thuyền chèo đã vẽ sẵn trong tư thế ngồi
            bool showHeld = PoseActive && winding;
            if (held.enabled != showHeld) held.enabled = showHeld;
            if (showHeld)
            {
                Vector2 h = Hand(boat, origin);
                held.sprite = fly[DirIndex(aimPos - h)];
                held.transform.position = BeachLayout.ToWorld(h + player.DrawOffset);
                held.sortingOrder = (player.OrderOverride ?? BeachLayout.Order(player.MapPos.y)) + 1;
            }
        }
    }
}
