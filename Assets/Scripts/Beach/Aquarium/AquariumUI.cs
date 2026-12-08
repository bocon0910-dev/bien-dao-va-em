using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using Beach.UI;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Bên trong thủy cung (nhìn chính diện, hơi nghiêng – khác góc nhìn từ trên của đảo):
    ///  - Bể kính lớn phía trên, cá trong bể bơi qua lại (cá khổng lồ thu nhỏ cho vừa bể). Chạm một con → thẻ thông tin.
    ///  - Nhân vật đứng trên sàn gỗ, chạm sàn để đi; đi tới cửa bên trái là ra ngoài.
    ///  - Chỗ nút "Về bờ" đổi thành nút chỉnh sửa (cờ lê + tua vít): bảng chuyển cá giữa bể (tối đa 12) và balo.
    /// Mọi hình / nút / bảng là object đặt sẵn trong scene (Main Camera, UI/View/AquariumView) hoặc PNG trong AquariumArt.asset –
    /// code không vẽ gì; thiếu ô nào thì báo lỗi ghi rõ ô đó và thủy cung không mở.
    /// HUD (xu, kim cương, balo, album, cúp, cài đặt) vẫn dùng được. Thế giới bên ngoài không nhận lệnh đi khi đang ở trong.
    /// </summary>
    [DefaultExecutionOrder(50)]         // SAU các nút HUD (balo, album, cúp, cài đặt) – chạm vào chúng không bị nuốt; trước TapMove
    public class AquariumUI : MonoBehaviour
    {
        public static bool Inside { get; private set; }
        public static bool EditOpen { get; private set; }

        static AquariumUI instance;
        public static void Enter() { if (instance != null) instance.DoEnter(); }

        const int OrderBackdrop = 2899, OrderExitBadge = 3137;
        const float DoorReach = 20f;        // đứng trong tầm này quanh chỗ trước cửa thì hiện huy hiệu "ra ngoài"
        const int MaxFishLen = 48;          // cá dài quá thì thu nhỏ cho vừa bể (px)
        const float WalkSpeed = 52f;

        [Header("Hình đặt sẵn trong scene (BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung) – bắt buộc, thiếu thì báo lỗi")]
        public AquariumRoom.SceneRefs roomRefs;
        public SpriteRenderer sceneBackdrop, sceneAvatar, sceneExitBadge, sceneRing, sceneCenter;
        public SpriteRenderer[] sceneDots, sceneFish;

        PlayerController player;
        AquariumView view;                  // bảng + nút + chữ nhắc trên Canvas (UI/View/AquariumEditPanel) – bắt buộc
        bool ready;                         // Build đủ mọi ô – thiếu thì thủy cung không mở
        Camera cam;
        Material unlit;
        SpriteRenderer avatar, backdrop, exitBadge;
        float doorPushT;

        // ---- hiệu năng ----
        /// Lớp riêng cho HUD + thủy cung. Ở trong thủy cung camera CHỈ vẽ lớp này: đảo, biển, nước (shader) phía sau bị phòng che kín
        /// nên khỏi vẽ – đỡ phần nặng nhất cho GPU điện thoại.
        const int HudLayer = 6;
        int savedMask;
        bool worldCulled;

        // ---- giữ ngón tay để bám theo + dấu đích (vòng nở + chấm giữa + chấm dọc đường) – giống ngoài đảo (TapMove) ----
        int holdId = TapMove.NoHold;
        float retargetT, markAge;
        Vector2 lastHoldPt, shownAt;
        SpriteRenderer ringSr, centerSr;
        readonly SpriteRenderer[] dotSr = new SpriteRenderer[TapMove.MaxDots];
        readonly List<Vector2> remain = new List<Vector2>();
        readonly AquariumRoom room = new AquariumRoom();
        readonly List<Vector2> path = new List<Vector2>();
        int pathIdx;
        readonly List<Vector2> fishPts = new List<Vector2>();
        Sprite[,] chars;
        readonly SpriteRenderer[] fishSr = new SpriteRenderer[Progress.TankCapacity];
        readonly Dictionary<long, Sprite> fishSprites = new Dictionary<long, Sprite>();
        IslandId builtFor = (IslandId)(-1);

        // ---- nhân vật trong thủy cung (toạ độ canvas bên trong, chân) ----
        Vector2 avPos;
        bool walking, exitOnArrive;
        int avDir = 1, avFrame;           // dir: 0 xuống, 1 lên, 2 phải, 3 trái (giống BeachArt.Facing)
        float stepDist, breathT;

        // ---- cá trong bể ----
        struct Swim { public Vector2 pos, target; public float speed, phase, wait; public int w, h; public bool left; }
        readonly List<Swim> swims = new List<Swim>();
        int swimsFor = -1;

        // ---- thẻ cá / bảng chỉnh sửa ----
        float cardT = 99f;
        int page, drawnPanel = -1;

        static Vector2 DoorStand => new Vector2(AquariumArt.DoorRect.x + AquariumArt.DoorRect.width + 6, AquariumArt.FloorTopY + 10);

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material unlitMat)
        {
            instance = this;
            player = p; cam = camera; unlit = unlitMat;
            Inside = false; EditOpen = false;

            ready = false;
            bool all = true;
            view = AquariumView.Instance;
            if (view == null) { AssetLink.Missing("UI/View/AquariumView (bảng + nút chỉnh sửa thủy cung trong UI.prefab)"); all = false; }
            var art = AquariumArtAsset.Instance;          // ô trống: đã báo lỗi
            if (art == null) all = false;
            else
            {
                if (art.backdrop == null) { AssetLink.Missing("Systems/AquariumSite → Aquarium Art → Backdrop"); all = false; }
                if (!art.AvatarReady) { AssetLink.Missing("Systems/AquariumSite → Aquarium Art → Avatar Frames (đủ 4 hướng × 6 khung)"); all = false; }
            }
            backdrop = Sr("Scene Backdrop", OrderBackdrop, sceneBackdrop, ref all);
            avatar = Sr("Scene Avatar", AquariumRoom.DepthOrder(DoorStand.y), sceneAvatar, ref all);
            for (int i = 0; i < fishSr.Length; i++)
                fishSr[i] = Sr("Scene Fish[" + i + "]", AquariumRoom.FishOrder0 + i, sceneFish != null && i < sceneFish.Length ? sceneFish[i] : null, ref all);
            // dấu đích + huy hiệu: hình lấy từ AquariumArt.asset – gán khi UseArt
            ringSr = Sr("Scene Ring", AquariumRoom.FloorDecalOrder, sceneRing, ref all);
            centerSr = Sr("Scene Center", AquariumRoom.FloorDecalOrder, sceneCenter, ref all);
            for (int i = 0; i < dotSr.Length; i++)
                dotSr[i] = Sr("Scene Dots[" + i + "]", AquariumRoom.FloorDecalOrder, sceneDots != null && i < sceneDots.Length ? sceneDots[i] : null, ref all);
            exitBadge = Sr("Scene Exit Badge", OrderExitBadge, sceneExitBadge, ref all);
            room.Build(unlit, roomRefs);
            if (!all) return;                              // đã báo ô nào thiếu – không mở được thủy cung

            backdrop.sprite = art.backdrop;
            backdrop.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 4, 180, 1);
            chars = art.AvatarGrid();
            view.OnEdit = OnEditClicked; view.OnClose = CloseEdit;
            view.OnTank = TankTap; view.OnBag = BagTap; view.OnPage = PageStep;
            view.HideAll();
            ready = true;
        }

        /// Lớp đặt sẵn trong scene (đổi vật liệu + thứ tự vẽ cho khớp game). Thiếu → lỗi đỏ ghi rõ ô, ok = false.
        SpriteRenderer Sr(string slot, int order, SpriteRenderer scene, ref bool all)
        {
            if (scene == null) { AssetLink.Missing("Systems/AquariumUI → " + slot); all = false; return null; }
            scene.sharedMaterial = unlit;
            scene.sortingOrder = order;
            scene.enabled = false;
            return scene;
        }

        void OnDestroy()
        {
            if (EditOpen) ConfirmDialog.ExternalModal = false;
            Inside = false; EditOpen = false;
            if (worldCulled && cam != null) cam.cullingMask = savedMask | (1 << HudLayer);
            worldCulled = false;
            room.Destroy();
            if (view != null) { view.OnEdit = view.OnClose = null; view.OnTank = view.OnBag = view.OnPage = null; }
        }

        /// Gán hình bên trong (AquariumArt.asset) vào các lớp đặt sẵn cho đảo hiện tại – gọi lúc loading; chỉ gán hình, không vẽ.
        public void PrebuildArt() => EnsureArt();

        void EnsureArt()
        {
            if (!ready || builtFor == Progress.CurrentIsland) return;
            var id = Progress.CurrentIsland;
            room.UseArt(id == IslandId.Ice);
            centerSr.sprite = room.CenterDot;
            foreach (var d in dotSr) d.sprite = room.PathDot;
            builtFor = id;                                  // lỡ thiếu hình: đã báo lỗi một lần, không thử lại mỗi khung hình
        }

        /// Ở trong: camera chỉ vẽ HUD + thủy cung. Gắn lớp HudLayer cho sprite con của Main Camera / AquariumUI có thứ tự vẽ ≥ nền thủy cung
        /// – thế giới đảo luôn < 1000 nên không bị lẫn.
        void CullWorld(bool inside)
        {
            if (cam == null) return;
            if (inside)
            {
                // chỉ hình thuộc camera (phòng thủy cung, viền tối, HUD bám màn hình) và của chính hệ thống này – không đụng object khác trong scene
                foreach (var root in new[] { cam.transform, transform })
                    foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                        if (sr.sortingOrder >= OrderBackdrop && sr.gameObject.layer == 0) sr.gameObject.layer = HudLayer;
                if (!worldCulled) savedMask = cam.cullingMask;
                cam.cullingMask = 1 << HudLayer;
                worldCulled = true;
            }
            else if (worldCulled)
            {
                cam.cullingMask = savedMask | (1 << HudLayer);
                worldCulled = false;
            }
        }

        void DoEnter()
        {
            if (!ready) return;
            EnsureArt();
            if (!room.HasArt) return;                       // thiếu hình căn phòng: đã báo lỗi, không vào
            Inside = true;
            EditOpen = false;
            player.Locked = true;
            player.ClearPath();
            avPos = DoorStand;
            path.Clear();
            holdId = TapMove.NoHold;
            walking = false; exitOnArrive = false;
            avDir = 2;
            cardT = 99f;
            swimsFor = -1;
            CullWorld(true);
            UiKit.Consume();
        }

        void Exit()
        {
            Inside = false;
            holdId = TapMove.NoHold;
            path.Clear();
            CullWorld(false);
            if (EditOpen) CloseEdit();
            player.Locked = false;
            player.Facing = BeachArt.Facing.Down;
            UiKit.Consume();
        }

        // =====================================================================
        void Update()
        {
            if (cam == null || !ready) return;
            bool show = Inside;
            float halfH = UiKit.HalfH(cam);
            // nền tối chỉ cần khi màn hình cao hơn cả căn phòng (400 px) – còn lại phòng đã phủ kín, khỏi tô thêm một lớp
            bool needBackdrop = show && halfH > AquariumArt.InH / 2f;
            if (backdrop.enabled != needBackdrop) backdrop.enabled = needBackdrop;
            if (avatar.enabled != show) avatar.enabled = show;
            room.SetVisible(show);
            if (!show)
            {
                if (worldCulled) CullWorld(false);
                foreach (var f in fishSr) if (f.enabled) f.enabled = false;
                exitBadge.enabled = false;
                HideViewCard();
                view.HideAll();
                HideMark();
                // thủy cung vừa xây xong trong lúc chơi: gán sẵn hình bên trong trước khi bước vào
                if (builtFor != Progress.CurrentIsland && Progress.AquariumBuilt(Progress.CurrentIsland)) EnsureArt();
                return;
            }
            float dt = Time.deltaTime;
            backdrop.transform.localPosition = new Vector3(0, 0, 10);
            AquariumRoom.ViewBottom = AquariumArt.InH / 2f + halfH;

            HandleInput();
            UpdateHold(dt);
            UpdateAvatar(dt);
            if (!Inside) { HideMark(); return; }
            UpdateFish(dt);
            room.Tick(dt, Time.time, avPos, walking, fishPts);
            DrawMark(dt);
            UpdateOverlay(dt);
        }

        static Vector2 ToCanvas(Vector2 screenPx) => screenPx + new Vector2(AquariumArt.InW / 2f, AquariumArt.InH / 2f);
        static Vector2 ToScreen(Vector2 canvas) => canvas - new Vector2(AquariumArt.InW / 2f, AquariumArt.InH / 2f);

        void HandleInput()
        {
            var kb = Keyboard.current;
            bool pointer = TapMove.Pressed(out int pid, out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;

            if (EditOpen)
            {
                UiKit.Consume();
                if (kb != null && kb.escapeKey.wasPressedThisFrame) CloseEdit();
                return;
            }
            // HUD khác (balo, album, cúp, cài đặt) đang mở thì để chúng xử lý
            if (InventoryUI.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen || ConfirmDialog.IsOpen) return;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Exit(); return; }
            // đứng gần cửa: E / Space / Enter để ra ngoài (như nói chuyện với NPC)
            //  (cùng khung hình vừa bấm E để vào thì UiKit.Consumed = true – không ra ngay)
            if (NearDoor && !UiKit.Consumed && kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) { Exit(); return; }
            if (!pointer || UiKit.Consumed) return;

            // chạm huy hiệu "ra ngoài" trên đầu nhân vật
            if (NearDoor)
            {
                Vector2 bc = ExitBadgePos() + new Vector2(0, -11);
                if (Mathf.Abs(sp.x - bc.x) <= 13 && Mathf.Abs(sp.y - bc.y) <= 14) { Exit(); return; }
            }

            // (nút chỉnh sửa là nút Canvas của AquariumView → OnEditClicked)
            UiKit.Consume();
            if (cardT < 3f) { cardT = 99f; return; }          // chạm để đóng thẻ cá

            Vector2 cp = ToCanvas(sp);
            // chạm một con cá trong bể → thẻ thông tin
            var tank = Progress.Tank(Progress.CurrentIsland);
            for (int i = swims.Count - 1; i >= 0; i--)
            {
                if (i >= tank.Count) continue;
                var s = swims[i];
                if (Mathf.Abs(cp.x - s.pos.x) <= s.w / 2f + 3 && Mathf.Abs(cp.y - s.pos.y) <= s.h / 2f + 3)
                {
                    ShowCard(tank[i]);
                    return;
                }
            }
            // chạm cửa → đi tới cửa rồi ra ngoài
            if (UiKit.In(cp, AquariumArt.DoorRect, 4))
            {
                WalkTo(DoorStand, true);
                return;
            }
            // chạm sàn (hay chạm đồ đạc) → tìm đường vòng qua đồ đạc tới đó; giữ ngón tay rồi kéo thì nhân vật bám theo
            // (chạm chỗ không đi được, vd. mặt kính trống, rồi kéo xuống sàn cũng bám theo – giống ngoài đảo)
            holdId = pid; retargetT = TapMove.RetargetEvery; lastHoldPt = cp;
            if (OnFloor(cp)) WalkTo(cp, false);
        }

        static bool OnFloor(Vector2 cp) => cp.y >= AquariumArt.FloorTopY - 6;

        /// Đang giữ ngón tay: đổi đích theo ngón tay (mỗi RetargetEvery giây, khi tay đã dịch quá 4 px).
        void UpdateHold(float dt)
        {
            if (holdId == TapMove.NoHold) return;
            bool blocked = !Inside || EditOpen || InventoryUI.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen || ConfirmDialog.IsOpen;
            if (blocked || !TapMove.Held(holdId, out Vector2 scr)) { holdId = TapMove.NoHold; return; }
            retargetT -= dt;
            Vector2 cp = ToCanvas(UiKit.ScreenPx(cam, scr));
            if (retargetT > 0f || (cp - lastHoldPt).sqrMagnitude <= 4f * 4f || !OnFloor(cp)) return;
            retargetT = TapMove.RetargetEvery;
            lastHoldPt = cp;
            WalkTo(cp, false);
        }

        // =====================================================================
        //  DẤU ĐÍCH: vòng nở ra rồi mờ dần + chấm giữa ở đích, chấm nhỏ dọc đường sẽ đi (đi qua chấm nào tắt chấm đó)
        // =====================================================================
        void HideMark()
        {
            ringSr.enabled = centerSr.enabled = false;
            shownAt = new Vector2(-9999f, -9999f);
            foreach (var d in dotSr) if (d.enabled) d.enabled = false;
        }

        void DrawMark(float dt)
        {
            markAge += dt;
            bool on = pathIdx < path.Count && !EditOpen && room.HasArt;
            if (!on) { HideMark(); return; }
            Vector2 at = path[path.Count - 1];
            bool holding = holdId != TapMove.NoHold;
            if (!holding && (at - shownAt).sqrMagnitude > 12f * 12f) markAge = 0f;      // đích mới: vòng nở lại từ đầu
            shownAt = at;
            Vector2 foot = ToScreen(new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)));
            int f = Mathf.Min(TapMove.RingFrames - 1, Mathf.FloorToInt(Mathf.Repeat(markAge, TapMove.RingPeriod) / TapMove.RingPeriod * TapMove.RingFrames));
            ringSr.sprite = room.RingFrames[f];
            ringSr.enabled = centerSr.enabled = true;
            Place(ringSr, foot.x, foot.y);
            Place(centerSr, foot.x, foot.y);

            // chấm cố định trên đường (đếm từ đích ngược về người) → đứng yên, người đi qua thì tắt
            remain.Clear();
            remain.Add(avPos);
            for (int i = pathIdx; i < path.Count; i++) remain.Add(path[i]);
            float total = 0f;
            for (int i = 1; i < remain.Count; i++) total += Vector2.Distance(remain[i - 1], remain[i]);
            int n = 0, seg = remain.Count - 1;
            float d = TapMove.DotGap + 4f, segStart = 0f, nearGap = 6f;
            while (n < dotSr.Length && d < total - nearGap && seg >= 1)
            {
                Vector2 a = remain[seg], b = remain[seg - 1];
                float len = Vector2.Distance(a, b);
                if (d > segStart + len) { segStart += len; seg--; continue; }
                Vector2 q = Vector2.Lerp(a, b, len > 0.001f ? (d - segStart) / len : 0f);
                var sr = dotSr[n++];
                if (!sr.enabled) sr.enabled = true;
                Vector2 qs = ToScreen(new Vector2(Mathf.Round(q.x), Mathf.Round(q.y)));
                Place(sr, qs.x, qs.y);
                d += TapMove.DotGap;
            }
            for (int i = n; i < dotSr.Length; i++) if (dotSr[i].enabled) dotSr[i].enabled = false;
        }

        void WalkTo(Vector2 target, bool exit)
        {
            AquariumRoom.FindPath(avPos, target, path);
            pathIdx = 0;
            exitOnArrive = exit;
            walking = path.Count > 0;
            if (!walking && exit) Exit();
        }

        bool NearDoor => (avPos - DoorStand).sqrMagnitude < DoorReach * DoorReach;

        /// Chân huy hiệu "ra ngoài" (px so với tâm màn hình): ngay trên đầu nhân vật, nhún nhẹ.
        Vector2 ExitBadgePos()
        {
            int bob = Mathf.FloorToInt(Time.time * 2.5f) % 2;
            return ToScreen(new Vector2(Mathf.Round(avPos.x), Mathf.Round(avPos.y))) + new Vector2(0, -25 - bob);
        }

        /// Joystick ảo / phím mũi tên / WASD trong thủy cung: đi trượt dọc theo đồ đạc.
        /// Đứng trước cửa mà giữ hướng sang trái một chút (đi thẳng vào cửa) thì ra ngoài.
        bool ManualMove(float dt)
        {
            if (EditOpen || ConfirmDialog.IsOpen || InventoryUI.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen) return false;
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            float speed = WalkSpeed;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y -= 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y += 1;
            }
            Vector2 joy = VirtualJoystick.Value;                    // y hướng xuống, dài 0..1
            if (input.sqrMagnitude < 0.01f && joy.sqrMagnitude > 0.0001f)
            {
                input = joy;
                speed = WalkSpeed * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(joy.magnitude / 0.9f));
            }
            if (input.sqrMagnitude < 0.01f) { doorPushT = 0f; return false; }
            path.Clear(); exitOnArrive = false;
            Vector2 step = input.normalized * speed * dt;
            Vector2 np = avPos + step;
            bool pushingDoor = false;
            if (AquariumRoom.Walkable(np)) avPos = np;
            else if (AquariumRoom.Walkable(new Vector2(np.x, avPos.y))) avPos.x = np.x;
            else if (AquariumRoom.Walkable(new Vector2(avPos.x, np.y))) avPos.y = np.y;
            else pushingDoor = input.x < -0.5f * input.magnitude && (avPos - DoorStand).sqrMagnitude < 8f * 8f;
            doorPushT = pushingDoor ? doorPushT + dt : 0f;
            if (doorPushT > 0.25f) { doorPushT = 0f; Exit(); return true; }
            avDir = Mathf.Abs(input.x) >= Mathf.Abs(input.y) ? (input.x > 0 ? 2 : 3) : (input.y > 0 ? 0 : 1);
            stepDist += step.magnitude;
            if (stepDist >= 6f) { stepDist -= 6f; avFrame = (avFrame + 1) % 4; }
            return true;
        }

        void UpdateExitBadge()
        {
            exitBadge.enabled = Inside && NearDoor && !EditOpen && !ConfirmDialog.IsOpen && !InventoryUI.IsOpen && !AlbumUI.IsOpen
                                && !SettingsUI.IsOpen && !AchievementUI.IsOpen;
            if (!exitBadge.enabled) return;
            exitBadge.sprite = Mathf.FloorToInt(Time.time * 2f) % 2 == 1 ? room.ExitBadgeB : room.ExitBadgeA;
            Vector2 b = ExitBadgePos();
            Place(exitBadge, b.x, b.y);
        }

        // =====================================================================
        //  NHÂN VẬT
        // =====================================================================
        void UpdateAvatar(float dt)
        {
            bool keyMove = ManualMove(dt);
            if (!Inside) return;
            if (keyMove) walking = true;
            else if (pathIdx < path.Count)
            {
                walking = true;
                float step = WalkSpeed * dt;
                while (step > 0f && pathIdx < path.Count)
                {
                    Vector2 d = path[pathIdx] - avPos;
                    float dist = d.magnitude;
                    if (dist > 0.01f) avDir = Mathf.Abs(d.x) >= Mathf.Abs(d.y) ? (d.x > 0 ? 2 : 3) : (d.y > 0 ? 0 : 1);
                    if (dist <= step) { avPos = path[pathIdx]; pathIdx++; step -= dist; stepDist += dist; }
                    else { avPos += d / dist * step; stepDist += step; step = 0f; }
                }
                while (stepDist >= 6f) { stepDist -= 6f; avFrame = (avFrame + 1) % 4; }
                if (pathIdx >= path.Count)
                {
                    path.Clear(); walking = false;
                    if (exitOnArrive) { Exit(); return; }
                }
            }
            else walking = false;
            breathT += dt;
            int frame = walking ? avFrame : (Mathf.FloorToInt(breathT / 0.6f) % 2 == 0 ? 4 : 5);
            avatar.sprite = chars[avDir, frame];
            avatar.sortingOrder = AquariumRoom.DepthOrder(avPos.y);
            Vector2 s = ToScreen(new Vector2(Mathf.Round(avPos.x), Mathf.Round(avPos.y)));
            Place(avatar, s.x, s.y);
            UpdateExitBadge();
        }

        // =====================================================================
        //  CÁ TRONG BỂ
        // =====================================================================
        static long FishKey(Catch c, out int len)
        {
            len = Mathf.Min(FishData.DisplayLength(c.Cm), MaxFishLen);
            return c.Species.Id * 1000L + len;
        }

        /// Ghi nhớ hình con cá (PNG của loài).
        bool CacheFish(Catch c)
        {
            long key = FishKey(c, out int L);
            if (fishSprites.ContainsKey(key)) return true;
            // hình cá = PNG kéo vào file loài (một hình mỗi loài); thiếu hình thì không hiện con đó
            if (c.Species.Sprite != null) fishSprites[key] = c.Species.Sprite;
            return true;
        }

        Sprite FishSprite(Catch c, out int w, out int h)
        {
            fishSprites.TryGetValue(FishKey(c, out _), out var s);
            w = s != null ? Mathf.RoundToInt(s.rect.width) : 8; h = s != null ? Mathf.RoundToInt(s.rect.height) : 4;
            return s;
        }

        void UpdateFish(float dt)
        {
            var tank = Progress.Tank(Progress.CurrentIsland);
            var area = AquariumArt.TankSwim;
            for (int i = 0; i < tank.Count && i < fishSr.Length; i++) CacheFish(tank[i]);
            if (swimsFor != Progress.Version)
            {
                // dựng lại danh sách (giữ vị trí cũ nếu còn)
                while (swims.Count > tank.Count) swims.RemoveAt(swims.Count - 1);
                while (swims.Count < tank.Count)
                {
                    var sw = new Swim { phase = Random.value * 6f };
                    sw.pos = new Vector2(Random.Range(area.xMin + 10, area.xMax - 10), Random.Range(area.yMin + 8, area.yMax - 8));
                    sw.target = sw.pos;
                    swims.Add(sw);
                }
                swimsFor = Progress.Version;
            }
            float t = Time.time;
            fishPts.Clear();
            for (int i = 0; i < fishSr.Length; i++)
            {
                var sr = fishSr[i];
                if (i >= tank.Count) { if (sr.enabled) sr.enabled = false; continue; }
                var s = swims[i];
                sr.sprite = FishSprite(tank[i], out s.w, out s.h);
                float halfW = s.w / 2f + 2, halfH = s.h / 2f + 2;
                // bơi tới điểm đích, tới nơi thì nghỉ một chút rồi chọn điểm mới (cá to bơi chậm)
                s.speed = Mathf.Lerp(20f, 8f, s.w / (float)MaxFishLen);
                Vector2 d = s.target - s.pos;
                if (d.magnitude < 2f)
                {
                    s.wait -= dt;
                    if (s.wait <= 0f)
                    {
                        s.target = new Vector2(Random.Range(area.xMin + halfW, area.xMax - halfW), Random.Range(area.yMin + halfH, area.yMax - halfH));
                        s.wait = Random.Range(0.4f, 2.2f);
                    }
                }
                else
                {
                    Vector2 v = d.normalized * s.speed * dt;
                    v.y *= 0.6f;                                    // cá bơi ngang là chính
                    s.pos += v;
                    if (Mathf.Abs(d.x) > 1f) s.left = d.x < 0;
                }
                s.pos.x = Mathf.Clamp(s.pos.x, area.xMin + halfW, area.xMax - halfW);
                s.pos.y = Mathf.Clamp(s.pos.y, area.yMin + halfH, area.yMax - halfH);
                swims[i] = s;
                fishPts.Add(s.pos + new Vector2(s.left ? -s.w / 2f + 2 : s.w / 2f - 2, 0));      // bong bóng ra từ miệng
                float bob = Mathf.Round(Mathf.Sin(t * 1.6f + s.phase) * 1f);
                Vector2 scr = ToScreen(new Vector2(Mathf.Round(s.pos.x), Mathf.Round(s.pos.y) + bob));
                sr.flipX = s.left;
                Place(sr, scr.x, scr.y);
                if (!sr.enabled) sr.enabled = true;
            }
        }

        // =====================================================================
        //  THẺ CÁ + THÔNG BÁO
        // =====================================================================
        void ShowCard(Catch c)
        {
            // thẻ cá dùng chung màn CatchCardView với lúc câu (Canvas)
            var cv = CatchCardView.Instance;
            if (cv == null) { AssetLink.Missing("UI/View/CatchCardView (thẻ cá trong UI.prefab)"); return; }
            cardT = 0f;
            cv.ShowCard(c);
            cardOnView = true;
        }

        /// Thẻ cá đang hiện trên CatchCardView (Canvas) – phải tự ẩn khi hết giờ / chạm / rời phòng.
        bool cardOnView;

        void HideViewCard()
        {
            if (cardOnView && CatchCardView.Instance != null) CatchCardView.Instance.HideCard();
            cardOnView = false;
        }

        void ShowToast(string text, Color32 col) => view.ShowToast(text, col);

        void UpdateOverlay(float dt)
        {
            cardT += dt;
            if (cardOnView)
            {
                var cv = CatchCardView.Instance;
                if (cv == null) cardOnView = false;
                else if (cardT < 3f) cv.PlaceCard(cardT);
                else HideViewCard();
            }

            UpdateOverlayView();
        }

        /// Bảng / nút / chữ nhắc do AquariumView (Canvas) lo; ở đây chỉ đẩy dữ liệu khi đổi.
        void UpdateOverlayView()
        {
            view.SetEditButton(true, EditOpen, TapMove.HomePoint(cam));
            view.PlaceToast(EditOpen ? PanelCy - PanelH / 2f - 4 : UiKit.HalfH(cam) - 20);
            if (!EditOpen) return;
            int key = Progress.Version * 16 + page;
            if (key == drawnPanel) return;
            drawnPanel = key;
            view.Fill(Progress.Tank(Progress.CurrentIsland), Backpack.Fish, Progress.TankCapacity, Backpack.Capacity, page, PerPage, BagPages);
        }

        static void Place(SpriteRenderer sr, float x, float y) =>
            sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(y) / BeachLayout.PPU), 10);

        // =====================================================================
        //  BẢNG CHỈNH SỬA BỂ
        // =====================================================================
        const int PanelH = 228, PerPage = 12;
        const float PanelCy = -4f;

        void OpenEdit()
        {
            if (!EditOpen) GameAudio.Play(Sfx.UiOpen);
            EditOpen = true;
            page = 0; drawnPanel = -1;
            ConfirmDialog.ExternalModal = true;
            view.ShowPanel();
        }

        void CloseEdit()
        {
            if (EditOpen) GameAudio.Play(Sfx.UiClose);
            EditOpen = false;
            ConfirmDialog.ExternalModal = false;
            view.HidePanel();
        }

        /// Nút chỉnh sửa trên Canvas được bấm.
        void OnEditClicked()
        {
            if (!Inside || EditOpen || InventoryUI.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen || ConfirmDialog.IsOpen) return;
            UiKit.Consume();
            OpenEdit();
        }

        /// Xem thử bảng chỉnh sửa (ContextMenu của AquariumView lúc đang Play).
        public static void PreviewEdit()
        {
            if (instance == null || !instance.ready) return;
            if (!Inside) instance.DoEnter();
            if (!EditOpen) instance.OpenEdit();
        }

        int BagPages => Mathf.Max(1, (Backpack.Fish.Count + PerPage - 1) / PerPage);

        /// Chạm ô thứ i trong bể → vớt vào balo.
        void TankTap(int i)
        {
            if (!EditOpen) return;
            var id = Progress.CurrentIsland;
            var tank = Progress.Tank(id);
            if (i >= tank.Count) return;
            if (Backpack.IsFull) ShowToast("Balo đầy rồi!", C(255, 140, 120));
            else if (Progress.MoveToBag(id, i)) ShowToast("Đã vớt vào balo", C(140, 240, 150));
            page = Mathf.Min(page, BagPages - 1);
        }

        /// Chạm ô s của trang balo hiện tại → thả vào bể.
        void BagTap(int s)
        {
            if (!EditOpen) return;
            var id = Progress.CurrentIsland;
            var tank = Progress.Tank(id);
            var fish = Backpack.Fish;
            int i = page * PerPage + s;
            if (i >= fish.Count) return;
            if (fish[i].Species.Hunted) ShowToast("Xác thú săn không thả được", C(255, 140, 120));
            else if (tank.Count >= Progress.TankCapacity) ShowToast("Bể đầy rồi (12 con)", C(255, 140, 120));
            else if (Progress.MoveToTank(id, i)) ShowToast("Đã thả vào bể", C(140, 240, 150));
            page = Mathf.Min(page, BagPages - 1);
        }

        void PageStep(int d)
        {
            if (!EditOpen || BagPages <= 1) return;
            page = (page + BagPages + d) % BagPages;
        }

    }
}
