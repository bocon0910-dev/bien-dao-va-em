using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Beach.Fishing;
using Beach.Pixel;
using Beach.UI;

namespace Beach
{
    /// <summary>
    /// Thuyền của người chơi, neo ở đầu bến nhỏ bên trái. Loại thuyền = thuyền đang trang bị (Progress.EquippedBoat).
    ///  - Đứng trên bến cạnh thuyền: icon "Ra khơi" (hoặc cờ lê nếu thuyền đang vỡ) hiện trên đầu.
    ///  - Lái bằng joystick / WASD, có quán tính. Chỉ đi được tới vùng biển xa nhất của loại thuyền đó;
    ///    gần mép: sóng dữ đẩy lùi + nhắc nhở.
    ///  - Dừng thuyền thì câu cá được. Thuyền xịn cộng % sức khỏe / tốc độ kéo / may mắn khi câu trên thuyền.
    ///  - Cá mập cắn trừ máu thuyền; hết máu: thuyền chìm, màn hình tối dần, tỉnh dậy ở lửa trại, mất hết cá,
    ///    thuyền về chỗ neo nhưng bị vỡ – phải trả tiền sửa.
    ///  - Lái về gần chỗ neo: icon "Cập bến" → thuyền tự vào chỗ neo, máu được vá đầy.
    /// </summary>
    [DefaultExecutionOrder(-45)]
    public class Boat : MonoBehaviour
    {
        public static Boat Instance { get; private set; }

        [Header("File dữ liệu + hình (mọi hệ thống khác đọc qua các ô này – bấm vào ô để tới file)")]
        [Tooltip("Dữ liệu các loại thuyền: giá, tốc độ, máu, đi xa tới vùng nào.")]
        [SerializeField] Beach.Data.BoatDatabase boatDatabase;
        [Tooltip("Hình thuyền chèo.")]
        [SerializeField] BoatArtAsset boatArt;
        [Tooltip("Hình tàu máy theo loại: ô 1, 2, 3 = loại tàu 1, 2, 3 (ô 0 để trống – thuyền chèo dùng Boat Art).")]
        [SerializeField] ShipArtAsset[] shipArt = new ShipArtAsset[4];
        [Tooltip("Vùng biển Đảo Dừa (tên + mép xa từng vùng). Chỉnh trong World/Sea/SeaArea của Beach.unity.")]
        [SerializeField] Beach.Data.SeaZoneSet zonesBeach;
        [Tooltip("Vùng biển Đảo Băng. Chỉnh trong World/Sea/SeaArea của Ice.unity.")]
        [SerializeField] Beach.Data.SeaZoneSet zonesIce;
        public Beach.Data.BoatDatabase BoatDb => boatDatabase;
        public BoatArtAsset BoatArt => boatArt;
        public ShipArtAsset[] ShipArt => shipArt;
        public Beach.Data.SeaZoneSet ZonesBeach => zonesBeach;
        public Beach.Data.SeaZoneSet ZonesIce => zonesIce;
        /// Người chơi đang đứng cạnh thuyền neo (icon trên đầu đang hiện) – các hệ thống khác nhường.
        public static bool NearBoarding { get; private set; }

        enum State { Moored, Boarding, Sailing, Docking, Leaving, Sinking, Waking, Parked }

        [Header("Lái thuyền")]
        [Tooltip("Lực cản nước (thả ga thì chậm dần).")] [SerializeField] float Drag = 1.1f;
        [Tooltip("Phanh khi không lái (px/giây²).")] [SerializeField] float Brake = 28f;
        [Tooltip("Tốc độ quay mũi (rad/giây).")] [SerializeField] float TurnRate = 3.2f;
        [Tooltip("Cách mép biển bao xa (px) thì bắt đầu sóng lớn đẩy lùi + cảnh báo.")] [SerializeField] float RoughZone = 55f;
        [Tooltip("Cách chỗ neo bao xa (px) thì hiện nút cập bến.")] [SerializeField] float DockRange = 40f;
        [Tooltip("Chìm thuyền: tỉnh dậy ở chỗ này (px bản đồ, cạnh lửa trại).")] [SerializeField] Vector2 WakePos = new Vector2(122, 344);

        State state = State.Moored;
        float stateTime;
        Vector2 pos, vel, hopFrom;
        float heading;
        float rowPhase, still, wakeTimer, warnAge = 99f, warnCool, hitFlash;
        int lastFrame, type = -1;

        PlayerController player;
        Camera cam;
        Sprite[,] rowBoats;
        // tạo trong Build (KHÔNG khởi tạo ở đây: BoatTypes.All đọc file dữ liệu qua ô Boat Database (tìm hệ thống trong scene) – Unity cấm gọi lúc
        // dựng component đặt sẵn trong scene, làm hỏng mọi trường phía sau)
        BeachArt.ShipSet[] shipSets;

        // ---- hiệu ứng thuyền máy: lớp đèn sáng, bọt rẽ nước, khói, đèn Light2D (tất cả tạo một lần trong Build) ----
        [Header("Tàu máy: đèn + bọt nước")]
        [Tooltip("Độ sáng đèn hai mạn.")] [SerializeField] float SideLightPower = 0.9f;
        [Tooltip("Độ sáng đèn cột khi đang lái.")] [SerializeField] float MastLightPower = 0.85f;
        [Tooltip("Độ sáng đèn cột khi neo.")] [SerializeField] float MooredLightPower = 0.4f;
        [Tooltip("Tốc độ (px/giây) bắt đầu có bọt ôm mũi.")] [SerializeField] float WaveSpeed = 10f;
        [Tooltip("Tốc độ chuyển sang bọt lớn.")] [SerializeField] float WaveFastSpeed = 38f;
        [Tooltip("Người đứng trên boong tàu máy luôn vẽ đè lên mạn tàu và đồ thấp (thùng, cuộn dây) nằm giữa chân và mép boong phía người xem, cộng thêm chừng này px. Ca-bin phía trước vẫn che người. Còn mất chân thì tăng; người đè lên ca-bin thì giảm.")]
        [SerializeField] float DeckFeetMargin = 4f;
        [Header("Prefab thuyền")]
        [Tooltip("Prefab BoatRig (các lớp hình + 3 đèn). Để trống = dựng bằng code tạm. Tạo bằng menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển.")]
        [SerializeField] BoatRig rigPrefab;
        SpriteRenderer glowSr, waveSr;
        readonly Light2D[] navLights = new Light2D[3];          // 0 đỏ mạn trái, 1 xanh mạn phải, 2 trắng ấm đỉnh cột
        readonly SpriteRenderer[] smokeSr = new SpriteRenderer[ShipFx.MaxSmoke];
        readonly SpriteRenderer[] foamSr = new SpriteRenderer[ShipFx.MaxFoam];
        Sprite[] smokeSprites, foamSprites;
        readonly ShipFx fx = new ShipFx();
        Sprite[] seated;
        Sprite[,] seatedThrow;
        Sprite sailA, sailB, dockA, dockB, fixA, fixB, warnSprite;
        SpriteRenderer boatSr, seatSr, badge, warn, dmgText;
        float dmgAge = 99f;
        bool warnUiShown;
        readonly Dictionary<int, Sprite> dmgCache = new Dictionary<int, Sprite>();

        public BoatType Type => BoatTypes.All[Mathf.Max(0, type)];
        public float HP { get; private set; }
        /// Lớp vẽ của lát thân thuyền gần người xem nhất (dây câu / cá nhấc lên phải vẽ trên lớp này).
        public int FrontOrder { get; private set; }
        public float MaxHP => Type.MaxHP;
        public bool InBoat => state != State.Moored && state != State.Waking;
        /// TEST: sau khi dịch chuyển, mọi loại thuyền đi được tới Vực thẳm (không bị chặn bởi giới hạn vùng).
        public static bool DevAnyZone;

        /// TEST: dịch chuyển thuyền đang lái tới p (mũi hướng headingRad), camera nhảy theo ngay.
        public bool TeleportTo(Vector2 p, float headingRad)
        {
            if (state != State.Sailing) return false;
            DevAnyZone = true;                // test: bỏ giới hạn vùng của loại thuyền (đến lúc tắt game)
            vel = Vector2.zero; Current = Vector2.zero;
            pos = p; heading = headingRad;
            ResetAuto();
            player.SetPosition(Seat);
            player.ClearPath();
            var cf = cam != null ? cam.GetComponent<CameraFollow>() : null;
            if (cf != null) cf.Teleport();
            return true;
        }

        public bool Sailing => state == State.Sailing;
        public Vector2 Pos => pos;
        /// Dòng nước bên ngoài (px/giây) cộng vào bước đi frame này – xoáy nước đặt mỗi frame, Boat dùng xong thì xoá.
        public Vector2 Current;
        public Vector2 Velocity => vel;
        public float HalfLength => Type.HalfLength;
        public float Heading => heading;
        /// Chỗ người ném lao: giữa thuyền chèo / boong đuôi thuyền máy.
        public Vector2 ThrowOrigin => type == 0 ? pos + new Vector2(0, 1) : Seat;
        public int Zone => SeaZones.ZoneAt(pos.y);
        public bool NearDock => state == State.Sailing && (NearHomeDock || NearIsleDock);
        bool NearHomeDock => Vector2.Distance(pos, MoorFor(type)) < DockRange + HalfLength * 0.5f;
        bool NearIsleDock => Lighthouse.Instance != null && Vector2.Distance(pos, IsleMoorFor(type)) < DockRange + HalfLength * 0.5f;
        /// Chỗ neo ở bến đảo hải đăng của thuyền đang dùng (cho nút test dịch chuyển).
        public Vector2 IsleMoorPoint => IsleMoorFor(type);
        /// Chỗ đứng trên bến khi lên / xuống thuyền, theo bến thuyền đang neo (TapMove dẫn người tới đây).
        public Vector2 DisembarkSpot => Disembark;

        // ---- lái tự động: chạm biển để chạy tới / nút "Về bờ" ----
        enum Auto { None, Point, Home, Dir }   // Dir: giữ / vuốt ngón tay – joystick vô hình lấy tâm thuyền làm tâm
        Auto auto;
        Vector2 autoTarget, autoDir;
        float autoEval, autoCheckT, autoBestDist;
        int autoSide = 1, autoFails;
        Vector2 dirInput;
        /// Đang tự chạy về bến.
        public bool AutoHome => auto == Auto.Home;
        /// Đang tự chạy (chạm biển / giữ ngón tay / về bờ).
        public bool AutoMoving => auto != Auto.None;
        /// Còn quanh chỗ neo ở bến (hướng dẫn lần đầu lái thuyền).
        public bool NearHome => Vector2.Distance(pos, MoorPoint) < 70f;
        /// Đang tự chạy tới một điểm chạm (để vẽ dấu đích).
        public bool AutoPoint => auto == Auto.Point;
        public Vector2 AutoTarget => autoTarget;

        /// Chạm mặt biển: thuyền tự chạy (hết tốc) tới đó rồi dừng.
        public void SailTo(Vector2 p)
        {
            if (state != State.Sailing) return;
            bool fresh = auto != Auto.Point || (p - autoTarget).sqrMagnitude > 24f * 24f;
            auto = Auto.Point; autoTarget = p;
            if (fresh) ResetAuto();
        }

        /// Nút "Về bờ": tự chạy về chỗ neo rồi tự cập bến.
        public void ReturnHome()
        {
            if (state != State.Sailing) return;
            homeIsle = false;
            auto = Auto.Home; homeStage = 0;
            autoTarget = HomeGoal();
            ResetAuto();
        }

        /// Chạm cầu gỗ đảo hải đăng: tự chạy tới làn vào phía nam chỗ neo rồi đi thẳng lên cập bến (như "Về bờ" ở bến nhà).
        public void DockAtIsle()
        {
            if (state != State.Sailing || Lighthouse.Instance == null) return;
            homeIsle = true;
            auto = Auto.Home; homeStage = 0;
            autoTarget = HomeGoal();
            ResetAuto();
        }

        bool homeIsle;      // tự cập bến: true = bến đảo hải đăng, false = bến nhà
        int homeStage;      // về bờ: 0 = tới vùng nước thoáng thẳng phía trên chỗ đậu · 1 = đi thẳng xuống cập bến

        /// Đích hiện tại khi về bờ. Không nhắm thẳng chỗ đậu (sàn bến nhỏ, tảng băng sát bến chắn ngang):
        /// trước hết tới "làn vào" ngay phía trên chỗ đậu, rồi đi dọc làn xuống – đúng đường thuyền rời bến.
        Vector2 HomeGoal()
        {
            Vector2 m = homeIsle ? IsleMoorFor(type) : MoorFor(type);
            float halfL = BeachArt.HullHalfLen(Mathf.Max(0, type));
            // bến nhà: làn vào ở phía trên (ra biển); bến đảo: làn vào ở phía nam (mũi hướng lên đảo)
            float side = homeIsle ? 1f : -1f;
            Vector2 lane = m + new Vector2(0f, side * (halfL + 60f));
            bool inLane = Mathf.Abs(pos.x - m.x) < 12f && (pos.y - m.y) * side > 0f && (lane.y - pos.y) * side > -12f;
            if (homeStage == 0 && (inLane || (pos - lane).sqrMagnitude < 18f * 18f))
            {
                homeStage = 1;
                autoBestDist = (m - pos).magnitude; autoCheckT = 0f; autoFails = 0;
            }
            return homeStage == 0 ? lane : m;
        }

        public void StopAuto() => auto = Auto.None;

        /// Giữ / vuốt ngón tay: chạy hết tốc theo hướng d (từ tâm thuyền tới ngón tay), như kéo joystick. Thả tay → StopAuto.
        public void SteerDir(Vector2 d)
        {
            if (state != State.Sailing || d.sqrMagnitude < 0.0001f) return;
            auto = Auto.Dir;
            dirInput = d.normalized;
        }
        public bool AutoDir => auto == Auto.Dir;

        /// Chạm vào thuyền đang neo (map px) – TapMove dẫn nhân vật tới đầu cầu ván rồi tự lên thuyền.
        public bool HitMoored(Vector2 m)
        {
            if (state != State.Moored) return false;
            int t = Mathf.Max(0, type);
            Vector2 c = HullCenter;
            float halfW = BeachArt.HullHalfAt(t, 0f) + 3f, halfL = BeachArt.HullHalfLen(t) + 3f;
            // neo dọc: thân dài theo y; hình 3/4 nhô lên khỏi mặt nước thêm một đoạn
            return Mathf.Abs(m.x - c.x) <= halfW && m.y >= c.y - halfL - 6f - 8f * BeachArt.ShipScale(t) && m.y <= c.y + halfL;
        }

        void ResetAuto()
        {
            autoEval = 0f; autoCheckT = 0f; autoFails = 0;
            autoBestDist = (autoTarget - pos).magnitude;
        }

        // ---- chỗ đậu + cầu ván ----
        // Thuyền chèo nhỏ cập sát đầu bến. Thuyền máy / tàu cá to (vẽ phóng 1.5× / 2×) đậu lùi ra ngoài
        // cho khỏi đè lên bến; lúc lên / xuống thì một tấm cầu ván bắc từ đầu bến ra mạn thuyền.
        // Mọi thuyền neo DỌC (mũi hướng ra biển) sát mép TRÁI sàn bến nhỏ; thuyền to bắc cầu ván nằm ngang
        // từ sàn ra mạn phải của thuyền.
        const float PierSideX = 66f;                      // mép trái vùng cọc / sàn bến nhỏ (map x)
        const float PlankY = 136f, PlankFootX = 75f;      // cầu ván: chạy ngang ở y này, chân trên sàn bến
        const float WalkSpeed = 46f, PlankTime = 0.3f, HopTime = 0.28f;
        const int PlankStages = 6;
        const float MoorHeading = -Mathf.PI / 2f;         // mũi hướng lên (ra biển)

        static Vector2 MoorFor(int t)
        {
            float halfW = BeachArt.HullHalfAt(t, 0f), halfL = BeachArt.HullHalfLen(t);
            float cx = PierSideX - (t <= 0 ? 2f : 4f) - halfW;
            float cy = Mathf.Min(PlankY, 186f - halfL);              // đuôi thuyền dài không chạm bờ
            return new Vector2(Mathf.Round(cx), Mathf.Round(cy - BeachArt.HullWaterOffset(t)));
        }

        /// Bến đảo hải đăng: y hệt bến nhà (neo dọc sát mép trái cầu tàu, mũi hướng lên đảo, cầu ván ngang từ cầu tàu ra mạn phải),
        /// chỉ dời gốc toạ độ; mũi thuyền dài không cắm vào đảo.
        static Vector2 IsleMoorFor(int t)
        {
            float halfW = BeachArt.HullHalfAt(t, 0f), halfL = BeachArt.HullHalfLen(t);
            float cx = Lighthouse.PierSideX - (t <= 0 ? 2f : 4f) - halfW;
            float cy = Mathf.Max(Lighthouse.PlankY, Lighthouse.IsleSouthY + halfL);
            return new Vector2(Mathf.Round(cx), Mathf.Round(cy - BeachArt.HullWaterOffset(t)));
        }

        bool atIsle;            // đang neo / cập / rời ở bến đảo hải đăng (đang chạy thì luôn false)
        float SideX => atIsle ? Lighthouse.PierSideX : PierSideX;
        float PlankYc => atIsle ? Lighthouse.PlankY : PlankY;
        float FootX => SideX + (PlankFootX - PierSideX);
        Vector2 Disembark => atIsle ? new Vector2(SideX + (BeachLayout.DisembarkPos.x - PierSideX), PlankYc) : BeachLayout.DisembarkPos;

        Vector2 MoorPoint => atIsle ? IsleMoorFor(type) : MoorFor(type);
        Vector2 PlankFoot => new Vector2(FootX, PlankYc);
        Vector2 PlankHead => new Vector2(Mathf.Round(MoorPoint.x + BeachArt.HullHalfAt(type, 0f) + 1f), PlankYc);

        SpriteRenderer plankSr;
        readonly SpriteRenderer[] hullSl = new SpriteRenderer[BeachArt.MaxSlices], glowSl = new SpriteRenderer[BeachArt.MaxSlices];
        Sprite[] plankStages;
        float plankK;           // 0 = cầu ván thu vào, 1 = bắc ra hết
        public bool CanFish => state == State.Sailing && still > 0.3f && !NearDock;
        /// Phần trăm cộng thêm khi câu trên thuyền này (0..1).
        public float FishingBonus => Type.Bonus;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            Instance = this;
            NearBoarding = false;
            shipSets = new BeachArt.ShipSet[BoatTypes.All.Length];
            plankSets = new Sprite[BoatTypes.All.Length + 1][];
            player = p; cam = camera;
            pos = MoorFor(0);
            heading = MoorHeading;

            // hình đã xuất PNG (BienDao/Dựng lại (đã chạy)/Xuất hình thuyền); chưa xuất thì tạm vẽ bằng code
            var art = BoatArtAsset.Get;
            rowBoats = art != null ? art.RowBoats() : BeachArt.Boats();
            seated = art != null ? art.seated : BeachArt.SeatedCharacter();
            seatedThrow = art != null ? art.SeatedThrow() : BeachArt.SeatedThrow();
            if (SeaHudView.Instance == null)       // chưa dựng giao diện Canvas (menu 11): vẽ bằng code như cũ
                warnSprite = UiKit.TipSprite(new[] { "Sóng lớn quá, quay lại thôi!" }, new Color32(255, 200, 120, 255));

            // thuyền máy: lớp phát sáng, bọt, khói, 3 đèn – dựng sẵn trong prefab, lúc chơi chỉ bật/tắt
            smokeSprites = art != null ? art.smoke : BeachArt.ShipSmoke();
            foamSprites = art != null ? art.foam : BeachArt.ShipFoam();
            if (rigPrefab != null)
            {
                var rig = Instantiate(rigPrefab, transform);
                rig.name = "BoatRig";
                rig.transform.localPosition = Vector3.zero;
                boatSr = rig.hull; plankSr = rig.plank; seatSr = rig.rower;
                badge = rig.badge; warn = rig.warning; dmgText = rig.damage;
                glowSr = rig.glow; waveSr = rig.bowWave;
                TakeParts(hullSl, rig.slices, "BoatSlice", lit, 0);
                TakeParts(glowSl, rig.glowSlices, "BoatGlowSlice", unlit, 0);
                TakeParts(smokeSr, rig.smoke, "BoatSmoke", lit, 0);
                TakeParts(foamSr, rig.foam, "BoatFoam", lit, BeachLayout.OrderSeaRock);
                for (int i = 0; i < navLights.Length; i++) navLights[i] = rig.navLights[i];
                // trạng thái ban đầu như dựng bằng code: ẩn hết (Boat bật dần), riêng thân thuyền luôn bật
                for (int i = 0; i < navLights.Length; i++) { navLights[i].intensity = 0f; navLights[i].enabled = false; }
                foreach (var sr in rig.GetComponentsInChildren<SpriteRenderer>(true)) sr.enabled = false;
            }
            else FallbackRig(art, lit, unlit);
            boatSr.enabled = true;
            warn.sprite = warnSprite;

            BeachLayout.DynamicBlock = (x, y) => HullContains(new Vector2(x, y), 4f);
            SyncType();
            pos = MoorPoint;
            HP = MaxHP;
            UpdateVisuals(0f);
        }

        /// Giàn giáo tạm khi chưa gán rigPrefab (chưa chạy menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển): dựng y như prefab bằng code.
        void FallbackRig(BoatArtAsset art, Material lit, Material unlit)
        {
            boatSr = UiKit.NewSr("BoatHull", transform, lit, 0);
            plankSr = UiKit.NewSr("BoatPlank", transform, lit, 0);
            for (int i = 0; i < hullSl.Length; i++)
            {
                hullSl[i] = UiKit.NewSr("BoatSlice", transform, lit, 0);
                glowSl[i] = UiKit.NewSr("BoatGlowSlice", transform, unlit, 0);
            }
            seatSr = UiKit.NewSr("BoatRower", transform, lit, 0);
            badge = UiKit.NewSr("BoatBadge", transform, unlit, 2500);
            warn = UiKit.NewSr("BoatWarning", transform, unlit, 2502);
            dmgText = UiKit.NewSr("BoatDamage", transform, unlit, 2503);
            glowSr = UiKit.NewSr("BoatGlow", transform, unlit, 0);
            waveSr = UiKit.NewSr("BoatBowWave", transform, lit, 0);
            for (int i = 0; i < smokeSr.Length; i++) smokeSr[i] = UiKit.NewSr("BoatSmoke", transform, lit, 0);
            for (int i = 0; i < foamSr.Length; i++) foamSr[i] = UiKit.NewSr("BoatFoam", transform, lit, BeachLayout.OrderSeaRock);
            var sideCookie = art != null ? art.sideLightCookie : BeachArt.LightCookie(13);
            navLights[0] = MakeLight("BoatLightPort", sideCookie, new Color(1f, 0.28f, 0.22f));
            navLights[1] = MakeLight("BoatLightStarboard", sideCookie, new Color(0.25f, 1f, 0.45f));
            navLights[2] = MakeLight("BoatLightMast", art != null ? art.mastLightCookie : BeachArt.LightCookie(30), new Color(1f, 0.88f, 0.64f));
        }

        /// Lấy các lớp từ prefab vào mảng cố định; prefab thiếu thì bù bằng lớp dựng code (để vòng lặp cập nhật không văng lỗi).
        void TakeParts(SpriteRenderer[] dst, SpriteRenderer[] src, string n, Material m, int order)
        {
            for (int i = 0; i < dst.Length; i++)
                dst[i] = src != null && i < src.Length && src[i] != null ? src[i] : UiKit.NewSr(n, transform, m, order);
        }

        Light2D MakeLight(string n, Sprite cookie, Color color)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            l.lightCookieSprite = cookie;
            l.color = color;
            l.intensity = 0f;
            l.enabled = false;
            return l;
        }

        void OnDestroy()
        {
            if (Instance == this) { Instance = null; BeachLayout.DynamicBlock = null; }
        }

        /// Đổi sang loại thuyền đang trang bị (chỉ khi đang neo).
        void SyncType()
        {
            int t = Progress.EquippedBoat;
            if (t == type) return;
            type = t;
            if (type > 0 && shipSets[type] == null) shipSets[type] = ShipArtAsset.Load(type);
            HP = MaxHP;
            pos = MoorPoint;          // mỗi loại thuyền đậu một chỗ (thuyền to lùi xa bến hơn)
            heading = MoorHeading;
            BuildPlank();
        }

        /// Cầu ván cho thuyền đang dùng: PlankStages sprite từ ngắn tới dài (bắc ra / thu về từ phía bến).
        void BuildPlank()
        {
            plankK = 0f;
            if (type <= 0) return;
            if (plankSets[type] == null) plankSets[type] = BoatArtAsset.Get?.PlankStages(type);
            if (plankSets[type] == null)
            {
                int len = Mathf.Max(6, Mathf.RoundToInt(PlankFootX + 3f - PlankHead.x) + 2);
                var st = plankSets[type] = new Sprite[PlankStages];
                for (int i = 0; i < PlankStages; i++)
                    st[i] = BeachArt.GangplankH(Mathf.Max(3, Mathf.RoundToInt(len * (i + 1f) / PlankStages)));
            }
            plankStages = plankSets[type];
        }

        /// Độ dài cầu ván (px) của loại thuyền t khi neo ở bến nhà – công cụ xuất hình dùng để vẽ sẵn các nấc.
        public static int PlankLength(int t)
        {
            float headX = Mathf.Round(MoorFor(t).x + BeachArt.HullHalfAt(t, 0f) + 1f);
            return Mathf.Max(6, Mathf.RoundToInt(PlankFootX + 3f - headX) + 2);
        }
        public const int PlankStageCount = PlankStages;

        Sprite[][] plankSets;

        Vector2 Forward => new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
        Vector2 Right => new Vector2(-Mathf.Sin(heading), Mathf.Cos(heading));

        bool HullContains(Vector2 p, float margin)
        {
            HullContact(p, margin, out bool inside, out _);
            return inside;
        }

        /// Chỗ nhân vật: ghế giữa (thuyền chèo) hoặc boong đuôi (thuyền máy – lúc đứng câu).
        Vector2 Seat => type == 0 ? pos + new Vector2(0, 2)
                      : pos + SpriteForward * BeachArt.AftDeck(type) + SpriteRight * (fishSide * BeachArt.SideDeck(type))
                        + new Vector2(0, 3f * BeachArt.ShipScale(type) - 1f);
        Vector2 SpriteRight { get { var f = SpriteForward; return new Vector2(-f.y, f.x); } }

        // ---- câu cá trên thuyền: quăng sang MẠN (vuông góc thân thuyền, ra phía biển) ----
        int fishSide = 1;            // +1 mạn phải / -1 mạn trái (theo hướng hình thuyền đang hiện)
        /// Hướng quăng câu (map): ra mạn đã chọn.
        public Vector2 FishDir => SpriteRight * fishSide;
        /// Khoảng cách từ chỗ đứng tới ngoài mạn (phao phải rơi xa hơn chừng này để không rơi lên thân thuyền).
        public float FishMin => type == 0 ? 14f : BeachArt.HullHalfAt(type, BeachArt.AftDeck(type)) - BeachArt.SideDeck(type) + 10f;

        /// Chọn mạn để câu khi thuyền đang đứng: ưu tiên mạn quay xuống dưới màn hình (dây + phao không bị thân thuyền che),
        /// mạn đó vướng đá / bến thì sang mạn kia. Không đổi khi đang câu / đang đứng trên boong ném lao.
        void PickFishSide()
        {
            if (FishingController.Busy || Harpoon.OnDeck || player == null || !player.HideBody) return;
            Vector2 r = SpriteRight;
            int pref = r.y > 0.05f ? 1 : r.y < -0.05f ? -1 : (r.x >= 0f ? 1 : -1);
            if (SideOpen(pref)) fishSide = pref;
            else if (SideOpen(-pref)) fishSide = -pref;
        }

        bool SideOpen(int side)
        {
            Vector2 seat0 = pos + SpriteForward * BeachArt.AftDeck(type) + SpriteRight * (side * BeachArt.SideDeck(type));
            Vector2 t = seat0 + SpriteRight * side * (FishMin + 12f);
            return BeachLayout.OpenWater(t.x, t.y);
        }
        /// Hướng mũi của HÌNH đang hiện (8 hướng) – chỗ đứng trên boong bám theo hình, không trượt khi bẻ lái.
        Vector2 SpriteForward { get { float a = BeachArt.BoatAngle(DirIndex) * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } }

        // =====================================================================
        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            stateTime += dt;
            warnAge += dt; warnCool -= dt; dmgAge += dt;
            hitFlash = Mathf.Max(0f, hitFlash - dt * 3f);

            BeachLayout.SeaLimit = DevAnyZone ? BeachLayout.MaxSeaDistance : SeaZones.LimitPx(SeaZones.MaxZoneFor(Type));      // px (mốc mét × PxPerMeter)

            var kb = Keyboard.current;
            bool action = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || UiKit.AutoAction;   // AutoAction: chạm NPC / rương / thuyền → đi tới nơi rồi tự mở
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            bool uiOpen = InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen;
            if (uiOpen || UiKit.Consumed) { action = false; pointer = false; }
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;

            NearBoarding = false;
            switch (state)
            {
                case State.Moored:
                {
                    SyncType();
                    Vector2 pp = player.MapPos;
                    var deck = BeachLayout.DeckAt(pp.x, pp.y);
                    bool onPier = atIsle ? Lighthouse.OnPier(pp.x, pp.y) && Mathf.Abs(pp.y - Disembark.y) < 16f
                                         : deck != null && deck.Place == "Bến nhỏ" && pp.x < 92f && Mathf.Abs(pp.y - BeachLayout.DisembarkPos.y) < 16f;
                    NearBoarding = !uiOpen && !FishingController.Busy && onPier;
                    if (NearBoarding && (action || (pointer && HitBadge(sp))))
                    {
                        UiKit.Consume();
                        if (Progress.BoatBroken(type)) AskRepair();
                        else
                        {
                            hopFrom = pp;
                            player.InBoat = true;
                            player.Facing = BeachArt.Facing.Up;
                            SetState(State.Boarding);
                        }
                    }
                    break;
                }

                case State.Boarding:
                {
                    if (type == 0)
                    {
                        // thuyền chèo cập sát bến: nhảy xuống
                        float t = Mathf.Clamp01(stateTime / 0.4f);
                        player.SetPosition(Arc(hopFrom, Seat, 10f, t));
                        if (t >= 1f) { player.HideBody = true; SetState(State.Sailing); }
                        break;
                    }
                    // thuyền to: bắc cầu ván → đi ra đầu ván → bước theo ván lên mạn → bước xuống boong → thu ván → chạy
                    float tt = stateTime;
                    float d1 = Vector2.Distance(hopFrom, PlankFoot) / WalkSpeed, d2 = Vector2.Distance(PlankFoot, PlankHead) / WalkSpeed;
                    float a0 = PlankTime, a1 = a0 + d1, a2 = a1 + d2, a3 = a2 + HopTime, a4 = a3 + PlankTime;
                    plankK = tt < a3 ? Mathf.Clamp01(tt / PlankTime) : 1f - Mathf.Clamp01((tt - a3) / PlankTime);
                    if (tt < a0) player.SetPosition(hopFrom);
                    else if (tt < a1) player.WalkTo(Vector2.Lerp(hopFrom, PlankFoot, (tt - a0) / Mathf.Max(0.01f, d1)));
                    else if (tt < a2) player.WalkTo(Vector2.Lerp(PlankFoot, PlankHead, (tt - a1) / Mathf.Max(0.01f, d2)));
                    else if (tt < a3) player.SetPosition(Arc(PlankHead, Seat, 5f, (tt - a2) / HopTime));
                    else player.HideBody = true;                       // vào ca-bin cầm lái
                    if (tt >= a4) { plankK = 0f; SetState(State.Sailing); }
                    break;
                }

                case State.Sailing:
                    Steer(dt, uiOpen);
                    PickFishSide();
                    Vector2 hm = homeIsle ? IsleMoorFor(type) : MoorFor(type);
                    bool autoDock = auto == Auto.Home && homeStage == 1 && Mathf.Abs(pos.x - hm.x) < 16f && (homeIsle ? NearIsleDock : NearHomeDock) && !uiOpen;     // tự cập bến: chỉ khi đã vào làn thẳng tới chỗ đậu
                    if (NearDock && !FishingController.Busy && (autoDock || action || (pointer && HitBadge(sp))))
                    {
                        auto = Auto.None;
                        UiKit.Consume();
                        hopFrom = pos;
                        atIsle = autoDock ? homeIsle : !NearHomeDock && NearIsleDock;
                        SetState(State.Docking);
                    }
                    break;

                case State.Docking:
                {
                    float t = Mathf.Clamp01(stateTime / (type == 0 ? 0.9f : 1.3f));
                    float e = t * t * (3f - 2f * t);
                    pos = Vector2.Lerp(hopFrom, MoorPoint, e);
                    heading = Mathf.LerpAngle(heading * Mathf.Rad2Deg, MoorHeading * Mathf.Rad2Deg, e) * Mathf.Deg2Rad;
                    vel = Vector2.zero;
                    player.SetPosition(Seat);
                    rowPhase += dt * 1.5f;
                    if (t >= 1f)
                    {
                        if (!atIsle)                              // bến đảo hải đăng: chỉ đậu
                        {
                            if (HP < MaxHP) SeaHudMessage("Đã vá thuyền", "Máu thuyền đầy lại", new Color32(140, 240, 150, 255), 1.8f);
                            HP = MaxHP;                           // cập bến nhà là vá đầy miễn phí
                            Tow.DeliverAll();                     // xác cá mập đang kéo → balo
                        }
                        player.HideBody = type > 0;              // thuyền to: còn trong ca-bin, lát nữa mới bước ra mạn
                        hopFrom = Seat;
                        SetState(State.Leaving);
                    }
                    break;
                }

                case State.Leaving:
                {
                    if (type == 0)
                    {
                        float t = Mathf.Clamp01(stateTime / 0.4f);
                        player.SetPosition(Arc(hopFrom, Disembark, 10f, t));
                        if (t >= 1f)
                        {
                            player.InBoat = false;
                            player.Facing = BeachArt.Facing.Down;
                            SetState(State.Moored);
                        }
                        break;
                    }
                    // thuyền to: bắc ván → từ boong bước lên mạn → đi theo ván vào bến → thu ván
                    float tt = stateTime;
                    float d2 = Vector2.Distance(PlankHead, Disembark) / WalkSpeed;
                    float a0 = PlankTime, a1 = a0 + HopTime, a2 = a1 + d2, a3 = a2 + PlankTime;
                    plankK = tt < a2 ? Mathf.Clamp01(tt / PlankTime) : 1f - Mathf.Clamp01((tt - a2) / PlankTime);
                    if (tt < a0) { player.HideBody = true; player.SetPosition(Seat); }
                    else if (tt < a1) { player.HideBody = false; player.Facing = BeachArt.Facing.Down; player.SetPosition(Arc(Seat, PlankHead, 5f, (tt - a0) / HopTime)); }
                    else if (tt < a2) player.WalkTo(Vector2.Lerp(PlankHead, Disembark, (tt - a1) / Mathf.Max(0.01f, d2)));
                    else
                    {
                        player.SetPosition(Disembark);
                        player.InBoat = false;
                        player.Facing = BeachArt.Facing.Down;
                    }
                    if (tt >= a3) { plankK = 0f; player.InBoat = false; SetState(State.Moored); }
                    break;
                }

                case State.Sinking:
                {
                    // thuyền chìm dần, màn hình tối lại
                    vel *= Mathf.Exp(-2f * dt);
                    pos += vel * dt;
                    player.SetPosition(Seat);
                    if (Random.value < dt * 10f) WaterSurface.Splash(pos + Random.insideUnitCircle * HalfLength * 0.6f, 0.4f, 2);
                    if (stateTime >= 2.6f) Wreck();
                    break;
                }

                case State.Waking:
                    if (stateTime >= 1.6f) SetState(State.Moored);
                    break;
            }

            UpdateVisuals(dt);
        }

        void SetState(State s) { state = s; stateTime = 0; if (s != State.Sailing) auto = Auto.None; else atIsle = false; }

        static Vector2 Arc(Vector2 a, Vector2 b, float h, float t) =>
            Vector2.Lerp(a, b, t) + new Vector2(0, -h * 4f * t * (1 - t));

        bool HitBadge(Vector2 sp)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, player.MapPos) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        static void SeaHudMessage(string a, string b, Color32 col, float t)
        {
            if (SeaHud.Instance != null) SeaHud.Instance.ShowMessage(a, b, col, t);
        }

        void AskRepair()
        {
            int cost = Type.RepairCost;
            bool can = Progress.Money >= cost;
            ConfirmDialog.Instance.Ask("Sửa " + Type.Name + "?", can ? "Tốn " + InventoryArt.Money(cost) + " xu" : "Cần " + InventoryArt.Money(cost) + " xu – chưa đủ!", "Sửa", can, () =>
            {
                if (Progress.TryRepairBoat(type))
                {
                    HP = MaxHP;
                    SeaHudMessage("Đã sửa xong thuyền!", null, new Color32(140, 240, 150, 255), 1.8f);
                }
            });
        }

        // =====================================================================
        //  BỊ CÁ MẬP CẮN / VỠ THUYỀN
        // =====================================================================
        public void Damage(float amount, Vector2 from, float knock = 30f)
        {
            if (state != State.Sailing) return;
            HP = Mathf.Max(0f, HP - amount);
            hitFlash = 1f;
            GameAudio.Play(Sfx.BoatHit, Mathf.Clamp(0.6f + amount / 100f, 0.6f, 1.1f));
            CameraFollow.Shake(0.9f);
            vel += (pos - from).normalized * knock;                  // cú cắn hất thuyền văng ra
            WaterSurface.Splash(Vector2.Lerp(pos, from, 0.5f), 1.4f, 14);
            FishingController.Interrupt(Islands.IsIce ? "Thú dữ làm sổng cá!" : "Cá mập làm sổng cá!");
            int dmg = Mathf.RoundToInt(amount);
            if (SeaHudView.Instance != null && SeaHudView.Instance.damageText != null) SeaHudView.Instance.SetDamage(dmg);
            else
            {
                if (!dmgCache.TryGetValue(dmg, out var s))
                {
                    s = PixelFont.MakeSprite("-" + dmg, new Color32(255, 90, 80, 255), new Color32(20, 6, 10, 255));
                    dmgCache[dmg] = s;
                }
                dmgText.sprite = s;
            }
            dmgAge = 0f;
            if (HP <= 0f)
            {
                SetState(State.Sinking);
                player.HideBody = true;
                if (SeaHud.Instance != null) SeaHud.Instance.FadeTo(1f, 2.4f);
                SeaHudMessage("Thuyền vỡ rồi!", null, new Color32(255, 110, 96, 255), 2.4f);
            }
        }

        void Wreck()
        {
            int lost = Backpack.LoseAll();
            Progress.SetBoatBroken(type, true);
            Sharks.ClearAll();
            Tow.ClearAll();
            atIsle = false;
            pos = MoorPoint;
            heading = MoorHeading;
            vel = Vector2.zero;
            HP = MaxHP;
            player.InBoat = false;
            player.HideBody = false;
            player.OrderOverride = null;
            player.Facing = BeachArt.Facing.Down;
            player.SetPosition(WakePos);
            var follow = cam.GetComponent<CameraFollow>();
            if (follow != null) follow.Teleport();
            if (SeaHud.Instance != null) SeaHud.Instance.FadeTo(0f, 1.6f);
            SeaHudMessage("Bạn tỉnh dậy bên lửa trại...", lost > 0 ? "Mất hết " + lost + " con cá trong balo" : "Thuyền cần được sửa",
                          new Color32(255, 214, 120, 255), 3.5f);
            SetState(State.Waking);
        }

        // =====================================================================
        //  LÁI THUYỀN
        // =====================================================================
        void Steer(float dt, bool uiOpen)
        {
            var t = Type;
            Vector2 input = player.InputDir;
            if (FishingController.Busy || uiOpen) input = Vector2.zero;
            // bấm phím lái tay thì thôi lái tự động
            if (input.sqrMagnitude > 0.0001f) auto = Auto.None;
            float autoTop = 0f;
            bool autoDrive = false;
            if (auto != Auto.None && !FishingController.Busy && !uiOpen)
            {
                input = AutoSteer(dt, out autoTop);
                autoDrive = input.sqrMagnitude > 0.0001f;
            }
            if (input.sqrMagnitude > 0.0001f)
            {
                // lái tự động: luôn hết tốc (chậm lại khi gần tới); bàn phím: Shift để chạy nhanh
                float top = autoDrive ? autoTop
                          : player.AnalogMove >= 0f ? Mathf.Lerp(t.Speed * 0.45f, t.FastSpeed, player.AnalogMove)
                          : player.RunHeld ? t.FastSpeed : t.Speed;
                top *= Tow.SpeedFactor;                                 // kéo xác cá mập: mỗi xác chậm 10%
                vel = Vector2.MoveTowards(vel, input.normalized * top, t.Accel * dt);
            }
            else
            {
                vel = Vector2.MoveTowards(vel, Vector2.zero, Brake * dt);
                vel *= Mathf.Exp(-Drag * dt);
            }

            // sóng dữ sát mép vùng biển được đi: đẩy thuyền vào trong
            float edge = BeachLayout.SeaEdgeDistance(pos.x, pos.y);
            if (edge < RoughZone)
            {
                Vector2 inward = BeachLayout.SeaInward(pos.x, pos.y);
                float k = 1f - Mathf.Max(0f, edge) / RoughZone;
                vel += inward * (40f * k * k) * dt * 2f;
                vel += Right * Mathf.Sin(Time.time * 5f) * 18f * k * dt;
                if (edge < RoughZone * 0.6f && warnCool <= 0f) { warnAge = 0f; warnCool = 4f; }
                if (Random.value < k * dt * 6f) WaterSurface.Splash(pos + Random.insideUnitCircle * 14f, 0.8f, 3);
            }
            if (edge < 0f) pos += BeachLayout.SeaInward(pos.x, pos.y) * (-edge);

            float speed = vel.magnitude;
            if (speed > 4f)
            {
                // xoay mũi theo hướng chạy, nhưng không xoay khi việc xoay làm thân thuyền quét vào bến / đá
                // (tàu dài: xoay tại chỗ sát bến là đuôi đâm vào sàn → kẹt)
                float target = Mathf.Atan2(vel.y, vel.x);
                float next = Mathf.MoveTowardsAngle(heading * Mathf.Rad2Deg, target * Mathf.Rad2Deg, TurnRate * Mathf.Rad2Deg * dt) * Mathf.Deg2Rad;
                Probe(pos, heading, 0f, out float dCur);
                Probe(pos, next, 0f, out float dNext);
                if (dNext <= dCur + 0.01f) heading = next;
                else
                {
                    // xoay chiều kia (vd quay đầu 180° sát bến: cho mũi quét ra phía biển thay vì quét vào bến)
                    float alt = heading - Mathf.DeltaAngle(heading * Mathf.Rad2Deg, next * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    Probe(pos, alt, 0f, out float dAlt);
                    if (dAlt <= dCur + 0.01f) heading = alt;
                }
            }
            still = speed < 4f && player.InputDir.sqrMagnitude < 0.01f && auto == Auto.None ? still + dt : 0f;

            RamIce(pos + vel * (dt * 3f));
            Vector2 step = (vel + Current) * dt;      // + dòng nước bên ngoài (xoáy nước kéo)
            Current = Vector2.zero;
            // đang lỡ chạm vật cản: chỉ cho đi theo hướng KHÔNG LÚN SÂU THÊM (lùi ra / trượt dọc mép) – không trườn xuyên qua
            int now = Probe(pos, heading, 0f, out float dNow);
            float dStep = 0f;
            if (now > 0) Probe(pos + step, heading, 0f, out dStep);
            if (now > 0 && dStep <= dNow + 0.01f) pos += step;
            else if (now > 0 && Probe(pos + new Vector2(step.x, 0), heading, 0f, out float dX) >= 0 && dX <= dNow + 0.01f) { pos.x += step.x; vel.y *= 0.3f; }
            else if (now > 0 && Probe(pos + new Vector2(0, step.y), heading, 0f, out float dY) >= 0 && dY <= dNow + 0.01f) { pos.y += step.y; vel.x *= 0.3f; }
            else if (now == 0 && !Blocked(pos + step)) pos += step;
            else if (!Blocked(pos + new Vector2(step.x, 0))) { pos.x += step.x; vel.y *= 0.3f; }
            else if (!Blocked(pos + new Vector2(0, step.y))) { pos.y += step.y; vel.x *= 0.3f; }
            else
            {
                if (speed > 25f) WaterSurface.Splash(pos + Forward * HalfLength, 0.6f, 4);
                vel *= -0.25f;
            }

            // vệt sóng sau đuôi. Thuyền máy: vệt bọt chính do ShipFx vẽ bằng sprite (xem UpdateVisuals),
            // ở đây chỉ thả vòng gợn + giọt nước thưa hơn để không chiếm hết số vòng gợn của shader nước.
            wakeTimer -= dt;
            if (speed > 9f && wakeTimer <= 0f)
            {
                wakeTimer = t.Motor ? 0.24f : 0.13f;
                Vector2 stern = pos - Forward * (HalfLength - 1f);
                if (t.Motor) stern.y += BeachArt.ShipDraft(type);
                WaterSurface.Splash(stern, 0.22f + speed / 160f, t.Motor ? (speed > 40f ? 3 : 2) : (speed > 40f ? 1 : 0));
            }

            player.SetPosition(Seat);
        }

        /// Lái tự động: hướng muốn đi (đã né đá / tảng băng / bến) + tốc độ tối đa. Trả về 0 khi tới nơi / bó tay.
        Vector2 AutoSteer(float dt, out float top)
        {
            var t = Type;
            top = t.FastSpeed * Tow.SpeedFactor;
            if (auto == Auto.Dir) return dirInput;              // joystick vô hình: lái tay, va chạm như thường
            if (auto == Auto.Home) autoTarget = HomeGoal();
            Vector2 to = autoTarget - pos;
            float d = to.magnitude;
            if (auto == Auto.Point)
            {
                if (d < 6f) { auto = Auto.None; return Vector2.zero; }
                top = Mathf.Min(top, Mathf.Max(14f, d * 1.4f));          // gần tới thì chậm lại, dừng êm
            }

            // không tiến gần thêm được một lúc (kẹt sau đá, bến…): đổi phía vòng; vẫn kẹt thì thôi
            autoCheckT += dt;
            if (d < autoBestDist - 3f) { autoBestDist = d; autoCheckT = 0f; autoFails = 0; }
            else if (autoCheckT > 1.6f)
            {
                autoCheckT = 0f; autoFails++; autoSide = -autoSide; autoEval = 0f;
                if (autoFails >= 3)
                {
                    if (auto == Auto.Home) SeaHudMessage("Không tìm được đường về", "Lái ra chỗ thoáng rồi bấm lại nhé", new Color32(255, 170, 110, 255), 2.4f);
                    auto = Auto.None;
                    return Vector2.zero;
                }
            }

            // chọn hướng thoáng gần hướng đích nhất (dò thân thuyền theo vài điểm phía trước), 0.12 giây tính lại một lần
            autoEval -= dt;
            if (autoEval <= 0f)
            {
                autoEval = 0.12f;
                autoDir = Vector2.zero;
                float want = Mathf.Atan2(to.y, to.x);
                float look = Mathf.Min(Mathf.Clamp(vel.magnitude * 0.8f + HalfLength * 0.6f + 10f, 24f, 90f), Mathf.Max(8f, d - 2f));   // không dò quá đích (đích sát bến)
                const float Step = 22.5f * Mathf.Deg2Rad;
                // lượt 1: giữ cách vật cản AutoPad px; không có hướng nào (vd đang đậu sát bến) → lượt 2 cho đi sát như lái tay
                for (int pass = 0; pass < 2 && autoDir == Vector2.zero; pass++)
                {
                    // chặng cuối về bờ: đi đúng làn sát bến như lúc rời bến (không nới khoảng cách)
                    float pad = pass == 0 && !(auto == Auto.Home && homeStage == 1) ? AutoPad : 0f;
                    for (int k = 0; k <= 7 && autoDir == Vector2.zero; k++)
                        for (int s = 0; s < (k == 0 ? 1 : 2); s++)
                        {
                            int sgn = s == 0 ? autoSide : -autoSide;
                            float a = want + sgn * k * Step;
                            if (!AutoClear(a, look, pad)) continue;
                            if (k > 0) autoSide = sgn;                   // giữ phía đã vòng – không lắc qua lắc lại
                            autoDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                            break;
                        }
                }
            }
            return autoDir;
        }

        const float AutoPad = 6f;     // lái tự động: giữ cách đá / tảng băng / bến chừng này px

        bool AutoClear(float ang, float look, float pad)
        {
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            bool avoidRocks = !RamsIce;                 // tàu lớn ở biển băng: cứ húc thẳng, băng vỡ
            Probe(pos, heading, pad, out float dNow, avoidRocks);
            for (int i = 1; i <= 3; i++)
            {
                Vector2 p = pos + dir * (look * i / 3f);
                Probe(p, ang, pad, out float dp, avoidRocks);
                // điểm đầu: đang sát vật cản thì chỉ cần không lại gần thêm; các điểm sau phải thoáng hẳn
                if (i == 1 ? dp > dNow * 0.9f + 0.01f : dp > 0f) return false;
                if (BeachLayout.SeaEdgeDistance(p.x, p.y) < 4f) return false;
            }
            return true;
        }

        /// Tàu lớn (tàu cá, tàu phá băng) ở biển băng: húc vào tảng băng là băng vỡ.
        bool RamsIce => Islands.IsIce && type >= 2;

        /// Thân tàu (đặt ở chỗ sắp tới) chạm tảng băng nào thì tảng đó vỡ – tàu khựng lại chút, màn hình rung nhẹ.
        void RamIce(Vector2 next)
        {
            if (!RamsIce || vel.sqrMagnitude < 5f * 5f) return;
            Probe(next, heading, 0f, out _, false);                  // chỉ để dựng các điểm dò thân ở chỗ sắp tới
            var sea = BeachLayout.SeaRocks;
            Vector2 c = next + new Vector2(0f, BeachArt.HullWaterOffset(type));
            float L = BeachArt.HullHalfLen(type) + 30f;
            bool hit = false;
            for (int i = 0; i < sea.Length; i++)
            {
                if (BeachLayout.RockGone[i]) continue;
                Vector2 rc = new Vector2(sea[i].x, sea[i].y);
                if ((rc - c).sqrMagnitude > (L + sea[i].z) * (L + sea[i].z)) continue;
                float rr = sea[i].z + 4f;
                foreach (var q in probe)
                    if ((q - rc).sqrMagnitude < rr * rr) { if (IceBergs.Smash(i, pos)) hit = true; break; }
            }
            if (!hit) return;
            vel *= type == 3 ? 0.85f : 0.6f;                          // tàu phá băng mũi dao: khựng ít hơn
            CameraFollow.Shake(type == 3 ? 0.25f : 0.45f);
        }

        static readonly List<Vector2> probe = new List<Vector2>(8);

        bool Blocked(Vector2 p) => Hits(p, heading) > 0;

        static readonly List<Vector3> nearRocks = new List<Vector3>(16);
        const int HullStations = 9;          // số mặt cắt dọc thân để dò mạn

        int Hits(Vector2 p, float ang) => Probe(p, ang, 0f, out _);

        /// Thân thuyền thật (đúng viền mũi / mạn / đuôi theo loại thuyền, như khi tính va chạm) có điểm nào nằm trong vùng inside không.
        /// Dùng cho vòng vàng kho báu: thuyền to chạm mép vòng là ăn, không cần đưa tâm vào.
        public bool HullTouches(System.Func<Vector2, bool> inside)
        {
            Vector2 f = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)), r = new Vector2(-f.y, f.x);
            Vector2 c = pos + new Vector2(0f, BeachArt.HullWaterOffset(type));
            float L = BeachArt.HullHalfLen(type);
            if (inside(c + f * L) || inside(c - f * L)) return true;
            for (int i = 0; i <= 12; i++)
            {
                float lx = Mathf.Lerp(-L, L, i / 12f), h = BeachArt.HullHalfAt(type, lx);
                if (inside(c + f * lx + r * h) || inside(c + f * lx - r * h)) return true;
            }
            return false;
        }

        /// Số điểm dò của THÂN THUYỀN Ở MẶT NƯỚC (thuyền đặt tại p, mũi hướng ang) đang chạm bờ / bến / đá / phao.
        /// Điểm dò gồm đường viền (theo đúng đường cong mũi / đuôi của mô hình) + các điểm trong lòng thuyền
        /// (đường giữa + hai đường nửa mạn) – để đá / tảng băng nhỏ không lọt vào giữa hai mạn của tàu to.
        /// depth = tổng độ lún vào vật cản (đá: theo bán kính, bờ / bến: theo khoảng cách tới mép) – để chỉ cho đi
        /// khi không lún sâu thêm (trượt dọc / lùi ra được, nhưng không trườn xuyên qua).
        /// pad: nới vật cản rộng thêm (lái tự động giữ khoảng cách).
        /// Góc nhìn 3/4 vẽ thuyền lệch lên: chỗ thân chạm nước thấp hơn p một đoạn HullWaterOffset → dò ở đó.
        int Probe(Vector2 p, float ang, float pad, out float depth) => Probe(p, ang, pad, out depth, true);

        int Probe(Vector2 p, float ang, float pad, out float depth, bool rocks)
        {
            Vector2 f = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)), r = new Vector2(-f.y, f.x);
            Vector2 c = p + new Vector2(0f, BeachArt.HullWaterOffset(type));
            float L = BeachArt.HullHalfLen(type) - 0.5f;
            probe.Clear();
            probe.Add(c + f * L); probe.Add(c - f * L);
            for (int i = 0; i < HullStations; i++)
            {
                float lx = Mathf.Lerp(-L + 1f, L - 1f, i / (float)(HullStations - 1));
                float h = BeachArt.HullHalfAt(type, lx);
                probe.Add(c + f * lx);                                   // đường giữa (sống thuyền)
                if (h <= 0.5f) continue;
                probe.Add(c + f * lx + r * (h - 0.5f));
                probe.Add(c + f * lx - r * (h - 0.5f));
                if (h > 6f) { probe.Add(c + f * lx + r * (h * 0.5f)); probe.Add(c + f * lx - r * (h * 0.5f)); }
            }
            // đá / phao ở gần mới cần xét
            nearRocks.Clear();
            float reach = (L + 30f + pad) * (L + 30f + pad);
            var sea = BeachLayout.SeaRocks;
            if (rocks)
                for (int i = 0; i < sea.Length; i++)
                    if (!BeachLayout.RockGone[i] && (new Vector2(sea[i].x, sea[i].y) - c).sqrMagnitude < reach) nearRocks.Add(sea[i]);
            foreach (var b in BeachLayout.Buoys)
                if ((b - c).sqrMagnitude < reach) nearRocks.Add(new Vector3(b.x, b.y, 4f));

            int n = 0;
            depth = 0f;
            foreach (var q in probe)
            {
                float dq = q.y - (BeachLayout.Shore(q.x) - 4f - pad);
                foreach (var rc in BeachLayout.WaterObstacles) dq = Mathf.Max(dq, RectDepth(rc, q, pad));
                foreach (var rc in BeachLayout.ExtraObstacles) dq = Mathf.Max(dq, RectDepth(rc, q, pad));
                foreach (var rk in nearRocks)
                {
                    float dx = q.x - rk.x, dy = q.y - rk.y, rr = rk.z + 2f + pad;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < rr * rr) dq = Mathf.Max(dq, rr - Mathf.Sqrt(d2));
                }
                if (dq > 0f) { n++; depth += dq; }
            }
            return n;
        }

        /// q nằm trong hình chữ nhật (nới thêm pad) sâu bao nhiêu tính từ mép gần nhất; âm / 0 = ở ngoài.
        static float RectDepth(Rect rc, Vector2 q, float pad)
        {
            float dx = Mathf.Min(q.x - (rc.xMin - pad), (rc.xMax + pad) - q.x);
            float dy = Mathf.Min(q.y - (rc.yMin - pad), (rc.yMax + pad) - q.y);
            return Mathf.Min(dx, dy);
        }

        // ---------------------------------------------------------------------
        //  Đường viền thân ở mặt nước – cho cá mập, xác kéo theo, phao câu…
        // ---------------------------------------------------------------------
        /// Tâm thân thuyền ở mặt nước (map px).
        public Vector2 HullCenter => pos + new Vector2(0f, BeachArt.HullWaterOffset(Mathf.Max(0, type)));
        public float HullHalfLen => BeachArt.HullHalfLen(Mathf.Max(0, type));

        /// Điểm trên mạn gần p nhất, đẩy ra ngoài mạn thêm margin px.
        /// inside: p đang lấn vào trong (thân + margin). gap: khoảng cách từ p tới mạn (âm nếu đang ở trong).
        public Vector2 HullContact(Vector2 p, float margin, out bool inside, out float gap)
        {
            int t = Mathf.Max(0, type);
            Vector2 c = HullCenter, f = Forward, r = Right, d = p - c;
            float lx = Vector2.Dot(d, f), ly = Vector2.Dot(d, r);
            float L = BeachArt.HullHalfLen(t);
            float lc = Mathf.Clamp(lx, -L + 0.5f, L - 0.5f);
            float h = Mathf.Max(0f, BeachArt.HullHalfAt(t, lc));
            float side = Mathf.Abs(ly) - h, end = Mathf.Abs(lx) - L;
            // khoảng cách tới mạn: âm = đang ở trong thân
            float sOut = Mathf.Max(0f, side), eOut = Mathf.Max(0f, end);
            gap = side < 0f && end < 0f ? Mathf.Max(side, end) : Mathf.Sqrt(sOut * sOut + eOut * eOut);
            inside = gap < margin;
            // hai ứng viên: điểm trên mạn bên (cùng lx) và điểm ở mũi / đuôi
            Vector2 sideP = new Vector2(lc, Mathf.Sign(ly == 0f ? 1f : ly) * (h + margin));
            Vector2 endP = new Vector2(Mathf.Sign(lx == 0f ? 1f : lx) * (L + margin), Mathf.Clamp(ly, -h, h));
            Vector2 loc = new Vector2(lx, ly);
            Vector2 best = (sideP - loc).sqrMagnitude <= (endP - loc).sqrMagnitude || Mathf.Abs(lx) < L * 0.8f ? sideP : endP;
            return c + f * best.x + r * best.y;
        }

        // =====================================================================
        //  HÌNH ẢNH
        // =====================================================================
        int shownDir = -1;
        /// Hướng của HÌNH (8 hướng) có độ trễ: khi đang chạy chỉ đổi hình khi mũi lệch hẳn khỏi hướng đang hiện
        /// (> 22,5° + 9°) – lái chéo gần ranh giới không còn bị nháy qua lại giữa hình đi thẳng và đi chéo.
        int DirIndex
        {
            get
            {
                float deg = heading * Mathf.Rad2Deg;
                int raw = ((Mathf.RoundToInt(deg / 45f) % 8) + 8) % 8;
                if (shownDir < 0 || state != State.Sailing || Mathf.Abs(Mathf.DeltaAngle(deg, shownDir * 45f)) > 31.5f) shownDir = raw;
                return shownDir;
            }
        }

        static BeachArt.Facing FacingFor(int dir)
        {
            switch (dir)
            {
                case 2: return BeachArt.Facing.Down;
                case 3: case 4: case 5: return BeachArt.Facing.Left;
                case 6: return BeachArt.Facing.Up;
                default: return BeachArt.Facing.Right;
            }
        }

        /// Phần "oách" của thuyền máy: đèn hành trình + cửa sổ sáng (lớp unlit), bóng người lái sau kính,
        /// bọt rẽ nước ở mũi, vệt bọt chân vịt, khói ống khói, 3 đèn Light2D. Không cấp phát gì mỗi khung hình.
        void UpdateShipFx(float dt, float time, int dir, Vector2 drawPos, float alpha, bool fishing)
        {
            bool motor = type > 0;
            bool aboard = motor && state != State.Moored && state != State.Waking;
            bool lampsOn = motor && !(state == State.Moored && Progress.BoatBroken(type));
            float speed = state == State.Sailing ? vel.magnitude : 0f;
            float ang = BeachArt.BoatAngle(dir) * Mathf.Deg2Rad;      // góc của sprite đang hiện (8 hướng)
            int order = boatSr.sortingOrder;

            // lớp phát sáng (đã cắt lát như thân): 0 chỉ đèn hành trình (đang neo), 1 thêm cửa sổ sáng, 2 thêm người lái sau kính
            if (glowSr.enabled) glowSr.enabled = false;
            var sl = motor ? shipSets[type].slices[dir] : null;
            bool driver = (state == State.Sailing && !fishing && !Harpoon.OnDeck) || state == State.Docking || state == State.Sinking;
            int level = aboard ? (driver ? 2 : 1) : 0;
            for (int i = 0; i < glowSl.Length; i++)
            {
                var g = glowSl[i];
                bool on = lampsOn && i < sl.n;
                if (g.enabled != on) g.enabled = on;
                if (!on) continue;
                g.sprite = sl.glow[level, i];
                Vector3 w = BeachLayout.ToWorld(new Vector2(Mathf.Round(drawPos.x), Mathf.Round(drawPos.y) + sl.y[i]));
                w.z -= 0.00003f;                                          // ngay trước lát thân cùng chỗ, sau mọi thứ ở gần hơn
                g.transform.position = w;
                g.sortingOrder = sliceOrder[i];                            // cùng lớp với lát thân (z đặt ngay trước)
                g.color = new Color(1f, 1f, 1f, alpha);
            }

            // bọt ôm mũi + sau đuôi (trên mặt nước, dưới mọi thứ), lớn dần theo tốc độ
            bool wave = motor && speed > WaveSpeed;
            if (waveSr.enabled != wave) waveSr.enabled = wave;
            if (wave)
            {
                waveSr.sprite = shipSets[type].wave[dir, (speed > WaveFastSpeed ? 2 : 0) + Mathf.FloorToInt(time * 8f) % 2];
                waveSr.transform.position = BeachLayout.ToWorld(pos);
                waveSr.sortingOrder = BeachLayout.OrderWaterFx + 1;
            }

            // đèn: mạn trái đỏ, mạn phải xanh, đỉnh cột trắng ấm (đang neo chỉ để đèn cột mờ)
            for (int i = 0; i < navLights.Length; i++)
            {
                var l = navLights[i];
                bool on = lampsOn && (i == 2 || aboard);
                if (l.enabled != on) l.enabled = on;
                if (!on) continue;
                l.transform.position = BeachLayout.ToWorld(drawPos + BeachArt.ShipPoint(BeachArt.ShipLamp(type, i), ang));
                l.intensity = (i < 2 ? SideLightPower : aboard ? MastLightPower : MooredLightPower) * alpha;
            }

            // khói + vệt bọt
            Vector2 f = Forward, r = Right;
            Vector2 water = motor ? pos + new Vector2(0f, BeachArt.ShipDraft(type)) : pos;
            Vector2 funnel = motor ? drawPos + BeachArt.ShipPoint(BeachArt.ShipFunnel(type), ang) : pos;
            float hl = HalfLength, hw = Type.HalfWidth;
            fx.Step(dt, aboard && state != State.Sinking, motor ? speed : 0f, funnel,
                    water - f * (hl - 1f), water + f * (hl * 0.5f), f, r, hw);
            for (int i = 0; i < smokeSr.Length; i++)
            {
                var sr = smokeSr[i];
                int st = ShipFx.Stage(fx.smoke[i]);
                if (sr.enabled != (st >= 0)) sr.enabled = st >= 0;
                if (st < 0) continue;
                sr.sprite = smokeSprites[st];
                sr.transform.position = BeachLayout.ToWorld(Mathf.Round(fx.smoke[i].x), Mathf.Round(fx.smoke[i].y));
                sr.sortingOrder = BeachLayout.Order(pos.y + 80f);          // khói bay trên cao: trước cả thuyền
                sr.color = new Color(1f, 1f, 1f, st == 3 ? 0.6f : st == 2 ? 0.8f : 1f);
            }
            for (int i = 0; i < foamSr.Length; i++)
            {
                var sr = foamSr[i];
                int st = ShipFx.Stage(fx.foam[i]);
                if (sr.enabled != (st >= 0)) sr.enabled = st >= 0;
                if (st < 0) continue;
                sr.sprite = foamSprites[st];
                sr.transform.position = BeachLayout.ToWorld(Mathf.Round(fx.foam[i].x), Mathf.Round(fx.foam[i].y));
            }
        }

        // ---------- xếp lớp thân tàu máy ----------
        // Ngoài khơi (y âm) BeachLayout.Order bị nén để mọi vật ngoài biển luôn nằm trên mặt nước → xa bờ, các lát thân tàu và người
        // đứng trên boong ra CÙNG một số sortingOrder; Unity vẽ các hình bằng lớp theo thứ tự tuỳ ý mỗi khung → chân nhấp nháy.
        // Cách sửa: giữ đúng thứ tự cũ (theo độ sâu), chỉ ép các lát cách nhau ≥ 2 bậc (từ đuôi tới mũi) và cho người số LẺ nằm giữa
        // lát ngay sau và ngay trước chỗ đứng → không bao giờ trùng. Dây câu / phao / lao vẫn xếp theo BodyOrder, FrontOrder như cũ.
        const int SliceGap = 2;
        readonly int[] sliceOrder = new int[BeachArt.MaxSlices];
        readonly int[] sliceRank = new int[BeachArt.MaxSlices];      // chỉ số lát theo thứ tự đuôi → mũi (y tăng dần)

        void SpreadSliceOrders(BeachArt.ShipSlices sl)
        {
            int n = sl.n;
            for (int i = 0; i < n; i++) sliceRank[i] = i;
            for (int i = 1; i < n; i++)                               // sắp xếp chèn theo y (n nhỏ, không cấp phát)
            {
                int k = sliceRank[i], j = i - 1;
                while (j >= 0 && sl.y[sliceRank[j]] > sl.y[k]) { sliceRank[j + 1] = sliceRank[j]; j--; }
                sliceRank[j + 1] = k;
            }
            int prev = int.MinValue / 2;
            for (int r = 0; r < n; r++)
            {
                int i = sliceRank[r];
                int o = Mathf.Max(BeachLayout.Order(pos.y + sl.y[i]), prev + SliceGap);
                sliceOrder[i] = o;
                prev = o;
            }
        }

        /// Mép boong phía người xem (độ lệch y so với gốc tàu) ngay trước chỗ đứng: mạn tàu, thùng hàng giữa chân và mép này
        /// thấp hơn người nên KHÔNG được che chân (hình chiếu nghiêng làm chúng xếp sau chân về độ sâu nhưng vẽ trùng lên ống chân).
        float DeckFrontY(Vector2 off)
        {
            Vector2 f = SpriteForward, r = SpriteRight;
            Vector2 flat = off - new Vector2(0f, 3f * BeachArt.ShipScale(type) - 1f);     // bỏ độ nâng boong (xem Seat)
            float along = Vector2.Dot(flat, f), lat = Vector2.Dot(flat, r);
            float half = BeachArt.HullHalfAt(type, along);
            float side = r.y >= 0f ? 1f : -1f;                                         // mạn nào quay xuống dưới màn hình
            float toEdge = half > 0f ? Mathf.Max(0f, half - lat * side) * Mathf.Abs(r.y) : 0f;
            return off.y + toEdge + DeckFeetMargin;
        }

        /// Lớp của người đứng trên boong (độ lệch y so với gốc tàu): ngay trên lát cuối cùng nằm sau chân, dưới lát kế tiếp.
        int DeckOrder(BeachArt.ShipSlices sl, float offY)
        {
            int below = int.MinValue;
            for (int r = 0; r < sl.n; r++)
            {
                int i = sliceRank[r];
                if (sl.y[i] <= offY) below = sliceOrder[i]; else break;
            }
            return below == int.MinValue ? sliceOrder[sliceRank[0]] - 1 : below + 1;
        }

        void UpdateVisuals(float dt)
        {
            float time = Time.time;
            float bob = WaterSurface.BoatBob(time);
            int dir = DirIndex;
            bool fishing = FishingController.Busy && state == State.Sailing;

            Vector2 drawPos = pos + new Vector2(0, bob);
            if (state == State.Sinking) drawPos.y += Mathf.Floor(stateTime * 3f);   // chìm dần

            // dán nhân vật vào boong: cùng nhấp nhô với thuyền, cùng làm tròn pixel một lần (gốc thuyền + độ lệch nguyên)
            bool glued = state == State.Sailing || state == State.Docking || state == State.Sinking;
            if (glued)
            {
                Vector2 off = player.MapPos - pos;
                Vector2 vis = new Vector2(Mathf.Round(drawPos.x), Mathf.Round(drawPos.y)) + new Vector2(Mathf.Round(off.x), Mathf.Round(off.y));
                player.DrawOffset = vis - player.MapPos;
            }
            else player.DrawOffset = Vector2.zero;

            if (type == 0)
            {
                int frame = 0;
                bool rowing = (state == State.Sailing && vel.magnitude > 3f && !fishing) || state == State.Docking;
                if (rowing)
                {
                    rowPhase += dt * (1.4f + vel.magnitude / 20f);
                    frame = 1 + Mathf.FloorToInt(rowPhase * 4f) % 4;
                    if (frame == 1 && lastFrame != 1)
                        for (int s = -1; s <= 1; s += 2)
                            WaterSurface.Splash(pos + BeachArt.OarTip(heading, s), 0.35f, 1);
                }
                lastFrame = frame;
                boatSr.sprite = rowBoats[dir, frame];
            }
            if (boatSr.enabled != (type == 0)) boatSr.enabled = type == 0;   // thuyền máy vẽ bằng các lát bên dưới

            boatSr.transform.position = BeachLayout.ToWorld(drawPos);
            boatSr.sortingOrder = BeachLayout.Order(pos.y);
            float a = state == State.Sinking ? Mathf.Clamp01(1f - stateTime / 2.4f) : 1f;
            Color tint = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), Mathf.Round(hitFlash * 3f) / 3f);
            if (Progress.BoatBroken(type) && state == State.Moored) tint = new Color(0.6f, 0.55f, 0.55f);   // thuyền vỡ: sạm màu
            tint.a = a;
            boatSr.color = tint;

            // thuyền máy: từng lát theo chiều sâu, mỗi lát xếp lớp theo vị trí mặt đất của nó
            var sl = type > 0 ? shipSets[type].slices[dir] : null;
            int hf = Mathf.FloorToInt(time * 4f) % BeachArt.ShipFrames;
            int front = boatSr.sortingOrder;
            if (sl != null) SpreadSliceOrders(sl);
            for (int i = 0; i < hullSl.Length; i++)
            {
                var sr = hullSl[i];
                bool on = sl != null && i < sl.n;
                if (sr.enabled != on) sr.enabled = on;
                if (!on) continue;
                sr.sprite = sl.hull[hf, i];
                sr.transform.position = BeachLayout.ToWorld(new Vector2(Mathf.Round(drawPos.x), Mathf.Round(drawPos.y) + sl.y[i]));
                sr.sortingOrder = sliceOrder[i];
                if (sr.sortingOrder > front) front = sr.sortingOrder;
                sr.color = tint;
            }
            FrontOrder = front;

            // cầu ván (thuyền to đậu xa bến): bắc ra / thu về từ phía bến, gác lên mạn gần → nằm trước thân thuyền
            bool plank = type > 0 && plankK > 0.001f && plankStages != null;
            if (plankSr.enabled != plank) plankSr.enabled = plank;
            int plankOrder = BeachLayout.Order(PlankYc + 5f);
            if (plank)
            {
                plankSr.sprite = plankStages[Mathf.Clamp(Mathf.CeilToInt(plankK * PlankStages) - 1, 0, PlankStages - 1)];
                plankSr.transform.position = BeachLayout.ToWorld(FootX + 3f, PlankYc);
                plankSr.sortingOrder = plankOrder;
            }
            UpdateShipFx(dt, time, dir, drawPos, a, fishing);

            // thuyền chèo: người ngồi chèo; thuyền máy: người lái trong ca-bin (không thấy)
            bool seatedVisible = type == 0 && (state == State.Sailing || state == State.Docking) && !fishing;
            seatSr.enabled = seatedVisible;
            if (seatedVisible)
            {
                // một tay vẫn chèo, tay kia giơ lao ném
                seatSr.sprite = Harpoon.SeatFrame >= 0 ? seatedThrow[(int)Harpoon.ThrowFacing, Harpoon.SeatFrame] : seated[(int)FacingFor(dir)];
                seatSr.transform.position = BeachLayout.ToWorld(drawPos + new Vector2(0, 1));
                seatSr.sortingOrder = boatSr.sortingOrder + 1;
            }
            if (state == State.Sailing) player.HideBody = !fishing && !Harpoon.OnDeck;     // ra boong săn cá mập thì hiện người
            // thuyền chèo: người ngồi lọt thỏm trong lòng thuyền → vẽ trên thân. Thuyền máy: người tự xếp lớp theo chỗ đứng
            // giữa các lát (ca-bin phía trước che người, boong phía sau nằm dưới chân). Đi trên cầu ván: trên ván.
            bool onPlank = type > 0 && (state == State.Boarding || state == State.Leaving) && plankK > 0.001f;
            bool glued2 = state == State.Sailing || state == State.Docking || state == State.Sinking;
            player.OrderOverride = onPlank ? plankOrder + 1
                                 : type == 0 && glued2 ? boatSr.sortingOrder + 2
                                 : type > 0 && glued2 && sl != null ? DeckOrder(sl, DeckFrontY(player.MapPos - pos))
                                 : (int?)null;

            // bóng thuyền trên mặt nước: tâm ở mặt nước dưới thân, cỡ theo thuyền
            float shadowY = type > 0 ? BeachArt.ShipDraft(type) - 3f : 0f;
            WaterSurface.BoatState = new Vector4(pos.x, pos.y + bob + shadowY, Mathf.Cos(heading), Mathf.Sin(heading));
            WaterSurface.BoatSize = type > 0 ? new Vector2(HalfLength * 0.95f, Type.HalfWidth * 1.05f) : new Vector2(16f, 8.5f);

            // icon trên đầu
            bool broken = Progress.BoatBroken(type);
            bool showBoard = NearBoarding;
            bool showDock = NearDock && !fishing;
            badge.enabled = (showBoard || showDock) && !Beach.UI.HeadBadge.Show(showBoard ? (broken ? "repair" : "sail") : "dock");
            if (badge.enabled)
            {
                if (sailA == null)      // icon vẽ code chỉ dựng khi chưa có PNG HeadBadge
                {
                    sailA = BeachArt.SailBadge(false); sailB = BeachArt.SailBadge(true);
                    dockA = BeachArt.DockBadge(false); dockB = BeachArt.DockBadge(true);
                    fixA = BeachArt.RepairBadge(false); fixB = BeachArt.RepairBadge(true);
                }
                bool glow = Mathf.FloorToInt(time * 2f) % 2 == 0;
                badge.sprite = showBoard ? (broken ? (glow ? fixB : fixA) : (glow ? sailB : sailA)) : (glow ? dockB : dockA);
                int hop = Mathf.FloorToInt(time * 2.5f) % 2;
                badge.transform.position = BeachLayout.ToWorld(player.MapPos + new Vector2(0, -25 - hop));
            }

            // nhắc nhở vùng sóng dữ
            var hud = SeaHudView.Instance;
            bool warnOn = warnAge < 2.2f && state == State.Sailing;
            if (hud != null && hud.boatWarnTip != null)
            {
                warn.enabled = false;
                if (warnOn)
                {
                    if (!warnUiShown) { warnUiShown = true; hud.boatWarnTip.hold = 1.6f; hud.boatWarnTip.fade = 0.6f; hud.boatWarnTip.Show("Sóng lớn quá, quay lại thôi!", hud.boatWarnColor, 1.6f); }
                    Vector2 wp = UiKit.MapToScreenPx(cam, pos + new Vector2(0, -34));      // chữ không trôi (nhoè trên điện thoại)
                    ((RectTransform)hud.boatWarnTip.transform).anchoredPosition = new Vector2(Mathf.Round(wp.x), Mathf.Round(-wp.y));
                }
                else if (warnUiShown) { warnUiShown = false; hud.boatWarnTip.Hide(); }
            }
            else warn.enabled = warnOn;
            if (warn.enabled)
            {
                warn.transform.position = BeachLayout.ToWorld(pos + new Vector2(0, -34));      // chữ không trôi (nhoè trên điện thoại)
                float wa = warnAge > 1.6f ? 1f - (warnAge - 1.6f) / 0.6f : 1f;
                warn.color = new Color(1, 1, 1, Mathf.Ceil(wa * 4f) / 4f);
            }

            // số máu bị trừ
            if (hud != null && hud.damageText != null)
            {
                dmgText.enabled = false;
                Vector2 dp = UiKit.MapToScreenPx(cam, pos + new Vector2(0, -26 - Mathf.Min(8f, Mathf.Floor(dmgAge * 40f))));     // bật lên rồi đứng yên
                hud.PlaceDamage(dmgAge < 1f, dp, dmgAge > 0.7f ? 0.5f : 1f);
            }
            else dmgText.enabled = dmgAge < 1f;
            if (dmgText.enabled)
            {
                dmgText.transform.position = BeachLayout.ToWorld(pos + new Vector2(0, -26 - Mathf.Min(8f, Mathf.Floor(dmgAge * 40f))));     // bật lên rồi đứng yên
                dmgText.color = new Color(1, 1, 1, dmgAge > 0.7f ? 0.5f : 1f);
            }
        }
    }

    /// <summary>
    /// Hạt khói ống khói + bọt nước của thuyền máy. Chỉ là dữ liệu trong mảng cố định (không cấp phát lúc chơi);
    /// Boat gán từng hạt cho một SpriteRenderer có sẵn trong bể.
    /// </summary>
    public class ShipFx
    {
        public const int MaxSmoke = 8, MaxFoam = 22;
        const float TopSpeed = 70f;

        public struct P { public float x, y, vx, vy, age, life; }
        public readonly P[] smoke = new P[MaxSmoke];
        public readonly P[] foam = new P[MaxFoam];

        float smokeT, sternT, bowT;
        uint seed = 20240917u;

        float Rnd() { seed = seed * 1664525u + 1013904223u; return (seed >> 8) / 16777216f; }

        /// Cỡ sprite của hạt theo tuổi (0 nhỏ đặc → 3 to loãng), -1 nếu hạt đã tắt.
        public static int Stage(in P p)
        {
            if (p.life <= 0f || p.age >= p.life) return -1;
            float k = p.age / p.life;
            return k < 0.18f ? 0 : k < 0.42f ? 1 : k < 0.72f ? 2 : 3;
        }

        // ô trống, hoặc hạt già nhất nếu bể đã đầy
        static int Slot(P[] a)
        {
            int best = 0; float bk = -1f;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i].life <= 0f || a[i].age >= a[i].life) return i;
                float k = a[i].age / a[i].life;
                if (k > bk) { bk = k; best = i; }
            }
            return best;
        }

        /// engine: máy đang nổ (có người trên thuyền). speed: px/giây. Các điểm tính theo map px:
        /// funnel = miệng ống khói, stern = mép nước sau đuôi, bow = mép nước giữa vai mũi; fwd/right = hướng thuyền.
        public void Step(float dt, bool engine, float speed, Vector2 funnel, Vector2 stern, Vector2 bow, Vector2 fwd, Vector2 right, float halfW)
        {
            float k = Mathf.Clamp01(speed / TopSpeed);

            // ---- khói: máy nổ là có, chạy càng nhanh phụt càng dày ----
            if (engine)
            {
                smokeT -= dt;
                if (smokeT <= 0f)
                {
                    float gap = Mathf.Lerp(0.62f, 0.16f, k);
                    smokeT = gap * (0.85f + Rnd() * 0.3f);
                    int i = Slot(smoke);
                    smoke[i] = new P
                    {
                        x = funnel.x + Rnd() * 2f - 1f, y = funnel.y,
                        vx = 3f + Rnd() * 4f - fwd.x * speed * 0.1f, vy = -(11f + Rnd() * 5f) - fwd.y * speed * 0.1f,
                        life = Mathf.Clamp(MaxSmoke * gap * 0.95f, 1.1f, 2.2f)
                    };
                }
            }
            for (int i = 0; i < smoke.Length; i++)
            {
                if (smoke[i].life <= 0f) continue;
                smoke[i].age += dt;
                smoke[i].x += smoke[i].vx * dt;
                smoke[i].y += smoke[i].vy * dt;
                smoke[i].vy *= Mathf.Exp(-0.7f * dt);
            }

            // ---- vệt bọt chân vịt sau đuôi ----
            if (speed > 8f)
            {
                sternT -= dt;
                if (sternT <= 0f)
                {
                    sternT = Mathf.Lerp(0.17f, 0.1f, k);
                    int i = Slot(foam);
                    Vector2 p = stern + right * ((Rnd() - 0.5f) * halfW * 0.8f);
                    foam[i] = new P { x = p.x, y = p.y, vx = -fwd.x * speed * 0.12f, vy = -fwd.y * speed * 0.12f, life = 1f + Rnd() * 0.2f };
                }
            }
            // ---- hai vệt chữ V toé ra từ vai mũi ----
            if (speed > 14f)
            {
                bowT -= dt;
                if (bowT <= 0f)
                {
                    bowT = Mathf.Lerp(0.24f, 0.13f, k);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int i = Slot(foam);
                        Vector2 p = bow + right * (s * (halfW + 1f));
                        float push = 7f + speed * 0.14f;
                        foam[i] = new P { x = p.x, y = p.y, vx = right.x * s * push - fwd.x * speed * 0.05f, vy = right.y * s * push - fwd.y * speed * 0.05f, life = 0.55f + Rnd() * 0.15f };
                    }
                }
            }
            for (int i = 0; i < foam.Length; i++)
            {
                if (foam[i].life <= 0f) continue;
                foam[i].age += dt;
                float damp = Mathf.Exp(-2.2f * dt);
                foam[i].vx *= damp; foam[i].vy *= damp;
                foam[i].x += foam[i].vx * dt;
                foam[i].y += foam[i].vy * dt;
            }
        }
    }
}
