using System.Collections;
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
    /// HUD (xu, kim cương, balo, album, cúp, cài đặt) vẫn dùng được. Thế giới bên ngoài không nhận lệnh đi khi đang ở trong.
    /// </summary>
    [DefaultExecutionOrder(50)]         // SAU các nút HUD (balo, album, cúp, cài đặt) – chạm vào chúng không bị nuốt; trước TapMove
    public class AquariumUI : MonoBehaviour
    {
        public static bool Inside { get; private set; }
        public static bool EditOpen { get; private set; }

        static AquariumUI instance;
        public static void Enter() { if (instance != null) instance.DoEnter(); }

        const int OrderBackdrop = 2899, OrderExitBadge = 3137, OrderButton = 3150;
        const float DoorReach = 20f;        // đứng trong tầm này quanh chỗ trước cửa thì hiện huy hiệu "ra ngoài"
        const int OrderDim = 3300, OrderPanel = 3310, OrderToast = 3330, OrderCard = 3200;
        const int MaxFishLen = 48;          // cá dài quá thì thu nhỏ cho vừa bể (px)
        const float WalkSpeed = 52f;

        [Header("Hình đặt sẵn trong scene (BienDao/Dựng lại (đã chạy)/Giao diện/10. Thủy cung) – thiếu thì tự tạo")]
        public AquariumRoom.SceneRefs roomRefs;
        public SpriteRenderer sceneBackdrop, sceneAvatar, sceneExitBadge, sceneRing, sceneCenter;
        public SpriteRenderer[] sceneDots, sceneFish;

        PlayerController player;
        AquariumView view;                  // bảng + nút + chữ nhắc trên Canvas (UI/View/AquariumEditPanel); không có thì vẽ bản cũ
        Camera cam;
        Material unlit;
        SpriteRenderer avatar, backdrop, card, toast, dim, exitBadge;
        float doorPushT;

        // ---- hiệu năng ----
        /// Lớp riêng cho HUD + thủy cung. Ở trong thủy cung camera CHỈ vẽ lớp này: đảo, biển, nước (shader) phía sau bị phòng che kín
        /// nên khỏi vẽ – đỡ phần nặng nhất cho GPU điện thoại.
        const int HudLayer = 6;
        int savedMask;
        bool worldCulled;
        LiveAtlas fishAtlas;                // cá trong bể chung 1 texture → 12 con = 1 draw call
        IEnumerator artIt;                  // đang dựng art (chia nhiều khung hình)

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
        UiKit.Surface editBtn, panel;
        Sprite[,] chars;
        readonly SpriteRenderer[] fishSr = new SpriteRenderer[Progress.TankCapacity];
        readonly Dictionary<long, Sprite> fishSprites = new Dictionary<long, Sprite>();
        readonly Dictionary<string, Sprite> toastCache = new Dictionary<string, Sprite>();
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

        // ---- thẻ cá / thông báo / bảng chỉnh sửa ----
        float cardT = 99f, toastT = 99f, panelT;
        Sprite cardSprite;
        int page, drawnPanel = -1;

        static Vector2 DoorStand => new Vector2(AquariumArt.DoorRect.x + AquariumArt.DoorRect.width + 6, AquariumArt.FloorTopY + 10);

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material unlitMat)
        {
            instance = this;
            player = p; cam = camera; unlit = unlitMat;
            Inside = false; EditOpen = false;

            view = AquariumView.Instance;
            var art = AquariumArtAsset.Instance;
            backdrop = Sr("AquariumBackdrop", OrderBackdrop, sceneBackdrop);
            if (art != null && art.backdrop != null) backdrop.sprite = art.backdrop;
            else
            {
                var bd = new PixelCanvas(4, 4);
                bd.Rect(0, 0, 4, 4, C(10, 8, 14));
                backdrop.sprite = bd.ToSpriteOwn(2, 2);
            }
            backdrop.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 4, 180, 1);
            room.Build(cam.transform, unlit, roomRefs);
            avatar = Sr("AquariumAvatar", AquariumRoom.DepthOrder(DoorStand.y), sceneAvatar);
            for (int i = 0; i < fishSr.Length; i++)
                fishSr[i] = Sr("TankFish", AquariumRoom.FishOrder0 + i, sceneFish != null && i < sceneFish.Length ? sceneFish[i] : null);
            // dấu đích + huy hiệu: hình lấy từ asset PNG (hoặc atlas của phòng) – gán khi dựng art xong
            ringSr = Sr("AquariumTapRing", AquariumRoom.FloorDecalOrder, sceneRing);
            centerSr = Sr("AquariumTapCenter", AquariumRoom.FloorDecalOrder, sceneCenter);
            for (int i = 0; i < dotSr.Length; i++)
                dotSr[i] = Sr("AquariumTapDot", AquariumRoom.FloorDecalOrder, sceneDots != null && i < sceneDots.Length ? sceneDots[i] : null);
            exitBadge = Sr("AquariumExitBadge", OrderExitBadge, sceneExitBadge);
            card = Sr("AquariumCard", OrderCard);

            chars = art != null && art.AvatarReady ? art.AvatarGrid() : BeachArt.Character();   // PNG nhân vật; thiếu thì vẽ như cũ
            if (view != null)
            {
                view.OnEdit = OnEditClicked; view.OnClose = CloseEdit;
                view.OnTank = TankTap; view.OnBag = BagTap; view.OnPage = PageStep;
                view.HideAll();
            }
            else
            {
                toast = Sr("AquariumToast", OrderToast);
                dim = UiKit.Dim(cam.transform, unlit, OrderDim);
                editBtn = new UiKit.Surface("AquariumEditButton", AquariumArt.ButtonW, AquariumArt.ButtonH, cam.transform, unlit, OrderButton);
                if (art != null && art.editButton != null) editBtn.Sr.sprite = art.editButton;
                else editBtn.Draw(AquariumArt.EditButton());
                panel = new UiKit.Surface("AquariumEditPanel", PanelW, PanelH, cam.transform, unlit, OrderPanel);
            }
        }

        SpriteRenderer Sr(string n, int order, SpriteRenderer scene = null)
        {
            if (scene == null) return UiKit.NewSr(n, cam.transform, unlit, order);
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
            fishAtlas?.Destroy();
            if (view != null) { view.OnEdit = view.OnClose = null; view.OnTank = view.OnBag = view.OnPage = null; }
        }

        /// Dựng sẵn hình bên trong (gọi lúc màn hình loading, chia nhỏ theo khung hình) – bước vào thủy cung không bị khựng.
        public IEnumerator PrebuildArt()
        {
            if (artIt == null && builtFor != Progress.CurrentIsland) artIt = ArtSteps();
            while (artIt != null && artIt.MoveNext()) yield return null;
            artIt = null;
        }

        /// Dựng hình bên trong cho đảo hiện tại ngay lập tức (nếu chưa dựng sẵn xong).
        void EnsureArt()
        {
            if (builtFor == Progress.CurrentIsland && artIt == null) return;
            if (artIt == null) artIt = ArtSteps();
            while (artIt.MoveNext()) { }
            artIt = null;
        }

        IEnumerator ArtSteps()
        {
            var id = Progress.CurrentIsland;
            string name = "Thủy cung " + Islands.Name(id);
            var room = this.room;
            var it = room.BuildArt(b =>
            {
                var pr = AquariumArt.PlaqueRect;
                string n = name;
                int tw = PixelFont.Measure(n);
                if (tw > pr.width - 4) n = "Thủy cung";
                tw = PixelFont.Measure(n);
                PixelFont.DrawShadowed(b, n, pr.x + (pr.width - tw) / 2, pr.y + (pr.height - 7) / 2 - PixelFont.Above, C(70, 44, 16), C(255, 236, 170));
            }, id == IslandId.Ice);
            while (it.MoveNext()) yield return null;
            centerSr.sprite = room.CenterDot;
            foreach (var d in dotSr) d.sprite = room.PathDot;
            builtFor = id;
        }

        /// Ở trong: camera chỉ vẽ HUD + thủy cung. Gắn lớp HudLayer cho mọi sprite thứ tự vẽ ≥ nền thủy cung (HUD, bảng, nút…)
        /// – thế giới đảo luôn < 1000 nên không bị lẫn.
        void CullWorld(bool inside)
        {
            if (cam == null) return;
            if (inside)
            {
                foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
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
            EnsureArt();
            Inside = true;
            EditOpen = false;
            player.Locked = true;
            player.ClearPath();
            avPos = DoorStand;
            path.Clear();
            holdId = TapMove.NoHold;
            walking = false; exitOnArrive = false;
            avDir = 2;
            cardT = 99f; toastT = 99f;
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
            if (cam == null) return;
            bool show = Inside;
            float halfH = UiKit.HalfH(cam);
            // nền tối chỉ cần khi màn hình cao hơn cả căn phòng (400 px) – còn lại phòng đã phủ kín, khỏi tô thêm một lớp
            bool needBackdrop = show && halfH > AquariumArt.InH / 2f;
            if (backdrop.enabled != needBackdrop) backdrop.enabled = needBackdrop;
            if (avatar.enabled != show) avatar.enabled = show;
            room.SetVisible(show);
            if (editBtn != null && editBtn.Sr.enabled != show) editBtn.Sr.enabled = show;
            if (!show)
            {
                if (worldCulled) CullWorld(false);
                foreach (var f in fishSr) if (f.enabled) f.enabled = false;
                card.enabled = exitBadge.enabled = false;
                HideViewCard();
                if (toast != null) toast.enabled = false;
                if (dim != null) dim.enabled = false;
                if (panel != null) panel.Sr.enabled = false;
                if (view != null) view.HideAll();
                HideMark();
                // thủy cung vừa xây xong trong lúc chơi: dựng sẵn hình bên trong từ từ (vài khung hình) trước khi bước vào
                if (artIt == null && builtFor != Progress.CurrentIsland && Progress.AquariumBuilt(Progress.CurrentIsland)) StartCoroutine(PrebuildArt());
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
                else if (pointer && view == null) TapPanel(sp);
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

            // nút chỉnh sửa (chỗ nút "Về bờ")
            Vector2 hc = TapMove.HomePoint(cam);
            if (view == null && Mathf.Abs(sp.x - hc.x) <= AquariumArt.ButtonW / 2f + 3 && Mathf.Abs(sp.y - hc.y) <= AquariumArt.ButtonH / 2f + 3)
            {
                UiKit.Consume();
                OpenEdit();
                return;
            }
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

        /// Cho hình con cá vào atlas cá (nếu chưa có). false = atlas đầy.
        bool CacheFish(Catch c)
        {
            long key = FishKey(c, out int L);
            if (fishSprites.ContainsKey(key)) return true;
            // hình cá đã xuất ra PNG (cỡ gần nhất) – tâm giữa hình như hình cũ
            if (FishSpriteAsset.TryGet(c.Species.Id, L, out var fs) && fs.Sprite != null) { fishSprites[key] = fs.Sprite; return true; }
            if (fishAtlas == null) fishAtlas = new LiveAtlas("AquariumFish", 256);
            var cv = c.Species.Shape(L, out _);
            if (!fishAtlas.TryAdd(cv, cv.W / 2, cv.H / 2, out var s))
            {
                if (cv.W <= 256 && cv.H <= 256) return false;
                s = cv.ToSpriteOwn(cv.W / 2, cv.H / 2);                   // (không xảy ra: cá tối đa 48 px)
            }
            fishSprites[key] = s;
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
            // hình cá: chung 1 atlas; đầy thì xoá làm lại cho đúng mấy con đang trong bể (hiếm – khi đổi cá nhiều lần)
            for (int pass = 0; pass < 2; pass++)
            {
                bool ok = true;
                for (int i = 0; i < tank.Count && i < fishSr.Length; i++) if (!CacheFish(tank[i])) { ok = false; break; }
                if (ok) break;
                if (fishAtlas != null) fishAtlas.Reset();
                fishSprites.Clear();
            }
            if (fishAtlas != null) fishAtlas.ApplyIfDirty();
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
            cardT = 0f;
            // thẻ cá dùng chung màn CatchCardView với lúc câu (Canvas); chưa dựng thì vẽ như cũ
            var cv = CatchCardView.Instance;
            if (cv != null) { card.sprite = null; cv.ShowCard(c); cardOnView = true; return; }
            if (cardSprite != null) { Destroy(cardSprite.texture); Destroy(cardSprite); }
            cardSprite = FishArt.CatchCard(c);
            card.sprite = cardSprite;
        }

        /// Thẻ cá đang hiện trên CatchCardView (Canvas) – phải tự ẩn khi hết giờ / chạm / rời phòng.
        bool cardOnView;

        void HideViewCard()
        {
            if (cardOnView && CatchCardView.Instance != null) CatchCardView.Instance.HideCard();
            cardOnView = false;
        }

        void ShowToast(string text, Color32 col)
        {
            if (view != null) { view.ShowToast(text, col); return; }
            string k = text + col.r;
            if (!toastCache.TryGetValue(k, out var s)) { s = UiKit.TipSprite(new[] { text }, col); toastCache[k] = s; }
            toast.sprite = s;
            toastT = 0f;
        }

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
            card.enabled = cardT < 3f && card.sprite != null;
            if (card.enabled) Place(card, 0, UiKit.HalfH(cam) - 40);

            if (view != null) { UpdateOverlayView(); return; }

            toastT += Time.unscaledDeltaTime;
            toast.enabled = toastT < 1.6f;
            if (toast.enabled)
            {
                float y = EditOpen ? PanelCy - PanelH / 2f - 4 : UiKit.HalfH(cam) - 20;
                Place(toast, 0, y);
                float a = toastT > 1.2f ? 1f - (toastT - 1.2f) / 0.4f : 1f;
                toast.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }

            Vector2 hc = TapMove.HomePoint(cam);
            editBtn.Place(hc.x, hc.y);
            editBtn.Sr.color = new Color(1, 1, 1, EditOpen ? 0.45f : 1f);

            panel.Sr.enabled = dim.enabled = EditOpen;
            if (EditOpen)
            {
                int key = Progress.Version * 16 + page;
                if (key != drawnPanel) { panel.Draw(PanelArt()); drawnPanel = key; }
                panelT += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(panelT / 0.12f);
                panel.Place(0, PanelCy + Mathf.Round((1 - k) * (1 - k) * 10f));
                dim.color = new Color(1, 1, 1, 0.6f * k);
            }
        }

        /// Bản Canvas: bảng / nút / chữ nhắc do AquariumView lo; ở đây chỉ đẩy dữ liệu khi đổi.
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
        const int PanelW = InventoryArt.PanelW, PanelH = 228, SlotW = 30, SlotH = 24, Cols = 4;
        const float PanelCy = -4f;
        const int TankTop = 34, BagTop = 128, PerPage = 12;
        static RectInt SlotRect(int top, int i) => new RectInt(6 + (i % Cols) * (SlotW + 2), top + (i / Cols) * (SlotH + 2), SlotW, SlotH);
        static readonly RectInt PrevRect = new RectInt(6, PanelH - 20, 22, 14), NextRect = new RectInt(PanelW - 28, PanelH - 20, 22, 14);

        void OpenEdit()
        {
            EditOpen = true;
            panelT = 0f; page = 0; drawnPanel = -1;
            ConfirmDialog.ExternalModal = true;
            if (view != null) view.ShowPanel();
        }

        void CloseEdit()
        {
            EditOpen = false;
            ConfirmDialog.ExternalModal = false;
            if (view != null) view.HidePanel();
        }

        /// Nút chỉnh sửa trên Canvas được bấm (cùng điều kiện như khi chạm nút cũ).
        void OnEditClicked()
        {
            if (!Inside || EditOpen || InventoryUI.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen || ConfirmDialog.IsOpen) return;
            UiKit.Consume();
            OpenEdit();
        }

        /// Xem thử bảng chỉnh sửa (ContextMenu của AquariumView lúc đang Play).
        public static void PreviewEdit()
        {
            if (instance == null) return;
            if (!Inside) instance.DoEnter();
            if (!EditOpen) instance.OpenEdit();
        }

        int BagPages => Mathf.Max(1, (Backpack.Fish.Count + PerPage - 1) / PerPage);

        void TapPanel(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-PanelW / 2f, PanelCy - PanelH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, PanelW, PanelH))) { CloseEdit(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { CloseEdit(); return; }
            for (int i = 0; i < Progress.TankCapacity; i++)
                if (UiKit.In(pp, SlotRect(TankTop, i), 1)) { TankTap(i); return; }
            for (int s = 0; s < PerPage; s++)
                if (UiKit.In(pp, SlotRect(BagTop, s), 1)) { BagTap(s); return; }
            if (BagPages > 1 && UiKit.In(pp, PrevRect, 2)) PageStep(-1);
            else if (BagPages > 1 && UiKit.In(pp, NextRect, 2)) PageStep(1);
        }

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

        PixelCanvas PanelArt()
        {
            var c = new PixelCanvas(PanelW, PanelH);
            InventoryArt.Window(c, InventoryArt.Frame);
            InventoryArt.Header(c, "Chỉnh sửa bể", null, false);
            var id = Progress.CurrentIsland;
            var tank = Progress.Tank(id);
            PixelFont.DrawShadowed(c, "Trong bể " + tank.Count + "/" + Progress.TankCapacity, 6, TankTop - 13, InventoryArt.Gold, InventoryArt.Shadow);
            for (int i = 0; i < Progress.TankCapacity; i++) Slot(c, SlotRect(TankTop, i), i < tank.Count ? tank[i] : (Catch?)null, C(40, 70, 96));
            var fish = Backpack.Fish;
            PixelFont.DrawShadowed(c, "Balo " + fish.Count + "/" + Backpack.Capacity, 6, BagTop - 13, InventoryArt.Gold, InventoryArt.Shadow);
            for (int s = 0; s < PerPage; s++)
            {
                int i = page * PerPage + s;
                Slot(c, SlotRect(BagTop, s), i < fish.Count ? fish[i] : (Catch?)null, InventoryArt.SlotBg);
            }
            const string hint = "Chạm cá để chuyển";
            if (BagPages > 1)
            {
                InventoryArt.Button(c, PrevRect, C(70, 74, 92), "<", InventoryArt.TextMain);
                InventoryArt.Button(c, NextRect, C(70, 74, 92), ">", InventoryArt.TextMain);
                string pg = (page + 1) + "/" + BagPages;
                PixelFont.DrawShadowed(c, pg, (PanelW - PixelFont.Measure(pg)) / 2, PanelH - 19, InventoryArt.TextDim, InventoryArt.Shadow);
            }
            else PixelFont.DrawShadowed(c, hint, (PanelW - PixelFont.Measure(hint)) / 2, PanelH - 19, InventoryArt.TextDim, InventoryArt.Shadow);
            return c;
        }

        static void Slot(PixelCanvas c, RectInt r, Catch? f, Color32 bg)
        {
            Color32 edge = f.HasValue ? FishData.RarityColor(f.Value.Species.Rarity) : InventoryArt.SlotEdge;
            c.Rect(r.x + 1, r.y, r.width - 2, r.height, Mul(edge, f.HasValue ? 0.8f : 1f));
            c.Rect(r.x, r.y + 1, r.width, r.height - 2, Mul(edge, f.HasValue ? 0.8f : 1f));
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, bg);
            if (!f.HasValue) return;
            var sp = f.Value.Species;
            var icon = FishData.Icon(sp, r.width - 4, r.height - 4);
            int ox = r.x + (r.width - icon.W) / 2, oy = r.y + (r.height - icon.H) / 2;
            for (int y = 0; y < icon.H; y++)
                for (int x = 0; x < icon.W; x++)
                {
                    var p = icon.Get(x, y);
                    if (p.a > 0) c.Set(ox + x, oy + y, sp.Hunted ? Mul(p, 0.45f) : p);
                }
        }
    }
}
