using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Điều khiển bằng chạm (thay joystick):
    ///  - Trên bờ: chạm chỗ đi được → nhân vật tự tìm đường (vòng qua vật cản) và chạy tới. Chạm đá / nước / ngoài đảo: không nhận.
    ///  - Trên bờ, giữ ngón tay: nhân vật chạy theo ngón tay.
    ///  - Đang lái, giữ ngón tay (quá HoldDelay) rồi di chuyển: joystick vô hình lấy tâm thuyền làm tâm – thuyền chạy hết tốc
    ///    theo hướng từ tâm thuyền tới ngón tay; thả tay thì thả trôi rồi dừng.
    ///  - Chạm NPC / rương / thuyền đang neo: đi tới đứng cạnh rồi tự mở (UiKit.AutoAction).
    ///  - Đang lái thuyền: chạm mặt biển → thuyền tự chạy hết tốc tới đó (tự né đá, tảng băng). Chạm đá / bờ: không nhận.
    ///  - Nút "Về bờ" (chỗ joystick cũ, chỉ hiện khi đang lái): thuyền tự chạy về chỗ neo rồi tự cập bến; bấm lần nữa để huỷ.
    /// Chạy SAU mọi hệ thống khác trong khung hình: cú chạm nào đã được nút / huy hiệu / bảng dùng (UiKit.Consumed,
    /// bảng đang mở, đang câu…) thì không thành lệnh đi.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class TapMove : MonoBehaviour
    {
        // nút "Về bờ": ô vuông cùng cỡ nút album, ngay dưới album ở cột phải
        public const int HomeW = AlbumUI.BtnW, HomeH = AlbumUI.BtnH;
        const int OrderHome = 3140, OrderLabel = 3158;
        internal const float RetargetEvery = 0.12f;       // giữ ngón tay: bao lâu đổi đích một lần
        const float HoldDelay = 0.18f;           // thuyền: giữ ngón tay lâu hơn chừng này → thành joystick vô hình (vuốt nhanh không tính)

        Camera cam;
        PlayerController player;
        SpriteRenderer homeSr, markSr, labelSr;
        readonly SpriteRenderer[] dotSr = new SpriteRenderer[3];
        Sprite homeIdle, homeActive;
        int labelW;
        TapMarkerView view;                      // dấu chạm + nút Về bờ trên Canvas đặt trong scene; không có thì vẽ bản cũ
        bool homeClicked;
        Sprite[] ringFrames;                     // vòng tròn nở ra rồi mờ dần ở đích
        Sprite centerDot, pathDot;
        SpriteRenderer centerSr;
        readonly SpriteRenderer[] dots = new SpriteRenderer[MaxDots];
        readonly List<Vector2> remain = new List<Vector2>();
        Vector2 shownAt;

        int holdId = NoHold;                     // ngón tay / chuột đang giữ
        internal const int NoHold = -2, MouseId = -1;
        float retargetT, pressT;
        Vector2 lastHoldMap;
        bool dirMode;                            // đang lái thuyền kiểu joystick vô hình (tâm = tâm thuyền)
        Vector2 holdMap;                         // chỗ ngón tay đang giữ (map) – vòng đích bám theo
        bool pendingOpen;                        // đang đi tới NPC / rương / thuyền: tới nơi thì tự mở
        float markAge;

        /// Một chỗ chạm để mở: vùng chạm (map) + vùng phải đứng để "ở gần".
        struct Spot
        {
            public System.Func<Vector2, bool> hit;
            public System.Func<Vector2?> stand;
        }
        readonly List<Spot> spots = new List<Spot>();
        readonly List<Vector2> pathBuf = new List<Vector2>();

        public void Build(Camera camera, PlayerController p, Material lit, Material unlit)
        {
            cam = camera; player = p;
            view = TapMarkerView.Instance;
            if (view != null) BuildFromView();
            else BuildCode(unlit);

            // NPC / rương / thuyền: chạm vào hình → đi tới vùng nói chuyện → tự mở
            // (NPC đặt trong scene: khung chạm / chỗ đứng lấy từ Interactable trên prefab – chỉnh trong Inspector)
            AddNpc(SpotRole.Shop, ShopUI.NpcPos, ShopUI.TalkZone, 9, 30, new Vector2(0, 12));
            // thủy cung (khu đất / toà nhà): đi tới trước cửa rồi tự mở (xây / vào trong)
            AddSpot(AquariumSite.TapRect, () => AquariumSite.StandPoint);
            AddNpc(SpotRole.Upgrade, UpgradeUI.SmithPos, UpgradeUI.TalkZone, 11, 22, new Vector2(0, 16));
            AddNpc(SpotRole.BoatSeller, BoatShopUI.SellerPos, BoatShopUI.TalkZone, 8, 26, new Vector2(0, 2));
            AddNpc(SpotRole.Captain, FerryUI.CaptainPos, FerryUI.TalkZone, 8, 28, new Vector2(0, 8));
            var chest = Interactable.Get(SpotRole.Chest);
            AddSpot(chest != null ? chest.TapRect : Box(BeachLayout.ChestPos, 10, 14), StandByChest);
            // đảo hải đăng: chạm Lão Khải → đi tới cạnh lửa rồi nói chuyện; chạm thuyền đang đậu → ra đầu bến rồi lên thuyền
            if (Lighthouse.Instance != null)
            {
                AddSpot(Box(Lighthouse.KhaiFoot, 9, 28), () => StandIn(Lighthouse.TalkZone, Lighthouse.KhaiFoot + new Vector2(12f, 6f)));
            }
            spots.Add(new Spot
            {
                hit = m => Boat.Instance != null && Boat.Instance.HitMoored(m),
                stand = () => (Vector2?)(Boat.Instance != null ? Boat.Instance.DisembarkSpot : BeachLayout.DisembarkPos)
            });
        }

        /// Dùng đối tượng dựng sẵn trong scene (TapMarkerView): hình PNG, nút / chữ Canvas. Thiếu chấm thì tạo thêm cho đủ.
        void BuildFromView()
        {
            ringFrames = view.ringFrames; centerDot = view.centerDot; pathDot = view.pathDot;
            markSr = view.ring; centerSr = view.center;
            for (int i = 0; i < dots.Length; i++)
            {
                if (view.dots != null && i < view.dots.Length && view.dots[i] != null) dots[i] = view.dots[i];
                else { dots[i] = UiKit.NewSr("TapDot", view.transform, view.ring.sharedMaterial, 0); dots[i].sprite = pathDot; }
            }
            view.onHomeClick = () => homeClicked = true;
            view.HideAll();
        }

        void BuildCode(Material unlit)
        {
            homeIdle = HomeArt(false).ToSprite(HomeW / 2f, HomeH / 2f);
            homeActive = HomeArt(true).ToSprite(HomeW / 2f, HomeH / 2f);
            homeSr = UiKit.NewSr("HomeButton", cam.transform, unlit, OrderHome);
            // dòng "Đang về bờ" + 3 chấm nhảy ở đầu màn hình (dưới thanh máu thuyền)
            const string label = "Đang về bờ";
            labelW = PixelFont.Measure(label) + 2;
            labelSr = UiKit.NewSr("HomeLabel", cam.transform, unlit, OrderLabel);
            labelSr.sprite = PixelFont.MakeSprite(label, C(255, 214, 80), InventoryArt.Ink);
            var dot = new PixelCanvas(4, 4);
            dot.Rect(1, 1, 2, 2, C(255, 214, 80));
            dot.Outline(InventoryArt.Ink);
            var dotSprite = dot.ToSprite(0f, 4f);
            for (int i = 0; i < dotSr.Length; i++) { dotSr[i] = UiKit.NewSr("HomeDot", cam.transform, unlit, OrderLabel); dotSr[i].sprite = dotSprite; }
            ringFrames = new Sprite[RingFrames];
            for (int f = 0; f < RingFrames; f++) ringFrames[f] = RingArt(f).ToSprite(RingW / 2f, RingH / 2f);
            centerDot = DotArt(true).ToSprite(1.5f, 1.5f);
            pathDot = DotArt(false).ToSprite(1.5f, 1.5f);
            // không nhuộm theo ánh sáng (ban đêm vẫn thấy); xếp lớp theo y như đồ vật → không bị bến / nhà bè / tuyết che
            markSr = UiKit.NewSr("TapRing", transform, unlit, 0);
            centerSr = UiKit.NewSr("TapCenter", transform, unlit, 0);
            centerSr.sprite = centerDot;
            for (int i = 0; i < dots.Length; i++) { dots[i] = UiKit.NewSr("TapDot", transform, unlit, 0); dots[i].sprite = pathDot; }
        }

        /// NPC: có Interactable trong scene thì dùng khung chạm / chỗ đứng của nó, không thì giá trị mặc định (Đảo Băng).
        void AddNpc(SpotRole role, Vector2 foot, Rect zone, float hw, float h, Vector2 stand)
        {
            var it = Interactable.Get(role);
            if (it != null) AddSpot(it.TapRect, () => StandIn(it.Zone, it.StandPoint));
            else AddSpot(Box(foot, hw, h), () => StandIn(zone, foot + stand));
        }

        void AddSpot(Rect r, System.Func<Vector2?> stand) => spots.Add(new Spot { hit = m => r.Contains(m), stand = stand });

        /// Khung chạm quanh hình một nhân vật đứng tại chân (x, y): rộng ±hw, cao h lên trên.
        static Rect Box(Vector2 foot, float hw, float h) => new Rect(foot.x - hw, foot.y - h, hw * 2f, h + 4f);

        /// Điểm đứng được trong vùng, gần điểm ưa thích nhất. Ưu tiên chỗ THOÁNG (còn đệm quanh) – khe hẹp kẹt giữa
        /// NPC và mép sàn tuy "đứng được" nhưng không đi tới được. Không có chỗ thoáng mới lấy chỗ sát mép.
        static Vector2? StandIn(Rect zone, Vector2 prefer)
        {
            Vector2? best = null, bestTight = null;
            float bd = float.MaxValue, bdTight = float.MaxValue;
            for (float y = Mathf.Ceil(zone.yMin) + 1; y < zone.yMax - 1; y += 1f)
                for (float x = Mathf.Ceil(zone.xMin) + 1; x < zone.xMax - 1; x += 1f)
                {
                    if (!WalkGrid.CanStand(x, y)) continue;
                    float d = (new Vector2(x, y) - prefer).sqrMagnitude;
                    if (WalkGrid.SafeStand(x, y)) { if (d < bd) { bd = d; best = new Vector2(x, y); } }
                    else if (d < bdTight) { bdTight = d; bestTight = new Vector2(x, y); }
                }
            return best ?? bestTight;
        }

        static Vector2? StandByChest()
        {
            Vector2 c = BeachLayout.ChestPos + new Vector2(0, -3);
            float r = InventoryUI.ChestRange - 3f;
            return StandIn(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), BeachLayout.ChestPos + new Vector2(0, 9)) is Vector2 v && (v - c).magnitude < r ? v : (Vector2?)null;
        }

        // =====================================================================
        static bool AnyUiOpen => InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                                 || ConfirmDialog.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AquariumUI.Inside;

        /// Có nhận lệnh đi không (không bảng nào mở, không đang câu – trừ lúc thả câu chờ, chạm để đi thì thu câu).
        bool CanMove => player != null && !GameSettings.UseJoystick && !AnyUiOpen && !Islands.Travelling
                        && (!FishingController.Busy || FishingController.Waiting);

        Vector2 HomeCenter => HomePoint(cam);
        /// Tâm nút "Về bờ" (px so với tâm màn hình). Nút chỉ hiện khi đang lái thuyền (HomeShown).
        public static Vector2 HomePoint(Camera cam) => new Vector2(BeachLayout.RefW / 2f - 4 - InventoryArt.HudW / 2f,
                                          UiKit.SideColTop(cam) + InventoryArt.HudH + UiKit.AlbumGap + AlbumUI.BtnH + UiKit.AlbumGap + HomeH / 2f);

        static void PlaceUi(SpriteRenderer sr, float x, float y) =>
            sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(y) / BeachLayout.PPU), 10);

        void Update()
        {
            if (cam == null || player == null) return;
            var boat = Boat.Instance;
            float dt = Time.deltaTime;

            // ---- nút "Về bờ" ----
            bool homeShow = boat != null && boat.Sailing && !AnyUiOpen && !FishingController.Busy && !Islands.Travelling;
            if (view != null) view.SetHome(homeShow, homeShow && boat.AutoHome);
            else homeSr.enabled = homeShow;
            if (homeShow && view == null)
            {
                homeSr.sprite = boat.AutoHome ? homeActive : homeIdle;
                Vector2 hc = HomeCenter;
                homeSr.transform.localPosition = new Vector3(BeachLayout.Snap(hc.x / BeachLayout.PPU), BeachLayout.Snap(-hc.y / BeachLayout.PPU), 10);
                homeSr.color = Color.white;
            }
            DrawHomeLabel(homeShow && boat.AutoHome);
            HomeShown = homeShow;
            HomeLabelShown = homeShow && boat.AutoHome;
            bool homeTappable = homeShow && view == null;      // bản Canvas: nút Về bờ là Button, bấm → homeClicked

            // ---- bấm nút Về bờ trên Canvas ----
            if (homeClicked)
            {
                homeClicked = false;
                if (homeShow && boat != null)
                {
                    UiKit.Consume();
                    if (dirMode) boat.StopAuto();
                    dirMode = false; pressT = 0f;
                    if (boat.AutoHome) boat.StopAuto(); else boat.ReturnHome();
                    holdId = NoHold;
                }
            }

            // ---- chạm mới ----
            if (Pressed(out int id, out Vector2 scr))
            {
                if (dirMode && boat != null) boat.StopAuto();
                dirMode = false; pressT = 0f;
                Vector2 sp = UiKit.ScreenPx(cam, scr);
                Vector2 hc = HomeCenter;
                if (homeTappable && Mathf.Abs(sp.x - hc.x) <= HomeW / 2f + 3 && Mathf.Abs(sp.y - hc.y) <= HomeH / 2f + 3)
                {
                    UiKit.Consume();
                    if (boat.AutoHome) boat.StopAuto(); else boat.ReturnHome();
                    holdId = NoHold;
                }
                else if (CanMove && !UiKit.Consumed)
                {
                    Vector2 m = ScreenToMap(scr);
                    if (boat != null && boat.Sailing && FishingController.Waiting) FishingController.RequestCancel();   // đang thả câu: thu câu rồi đi
                    if (Command(m, true)) { holdId = id; retargetT = RetargetEvery; lastHoldMap = m; }
                    else holdId = id;                    // chạm chỗ không đi được: giữ rồi kéo sang chỗ đi được vẫn bám theo
                }
            }
            // ---- giữ ngón tay: bám theo ----
            else if (holdId != NoHold)
            {
                if (!Held(holdId, out scr) || !CanMove)
                {
                    // thả tay khi đang lái kiểu joystick: thuyền thả trôi rồi dừng dần
                    if (dirMode && boat != null && boat.AutoDir) boat.StopAuto();
                    dirMode = false;
                    holdId = NoHold;
                }
                else if (boat != null && boat.Sailing)
                {
                    // thuyền: GIỮ ngón tay (rồi di chuyển) → joystick vô hình lấy tâm thuyền làm tâm, chạy theo HƯỚNG ngón tay
                    // (không dừng ở chỗ ngón tay). Chạm / vuốt nhanh rồi thả trước HoldDelay = chạm để chạy tới điểm đó.
                    pressT += dt;
                    if (!dirMode && pressT >= HoldDelay)
                    {
                        dirMode = true;
                        if (FishingController.Waiting) FishingController.RequestCancel();
                    }
                    if (dirMode)
                    {
                        holdMap = ScreenToMap(scr);
                        Vector2 d = holdMap - boat.Pos;
                        if (d.sqrMagnitude > 2f * 2f) boat.SteerDir(d);     // ngón tay sát tâm quá: giữ hướng cũ
                    }
                }
                else
                {
                    retargetT -= dt;
                    Vector2 m = ScreenToMap(scr);
                    if (retargetT <= 0f && (m - lastHoldMap).sqrMagnitude > 4f * 4f)
                    {
                        retargetT = RetargetEvery;
                        if (Command(m, false)) lastHoldMap = m;
                    }
                }
            }

            // ---- tới nơi: tự mở NPC / rương / lên thuyền ----
            if (pendingOpen)
            {
                if (player.ArrivedFrame == Time.frameCount) { pendingOpen = false; UiKit.AutoActionFrame = Time.frameCount + 1; }
                else if (!player.HasPath) pendingOpen = false;           // bị huỷ / kẹt dọc đường
            }

            DrawMark(boat, dt);
        }

        /// Ra lệnh đi tới điểm map m. fresh = cú chạm mới (không phải đang giữ kéo). Trả về false nếu không nhận.
        bool Command(Vector2 m, bool fresh)
        {
            var boat = Boat.Instance;
            if (boat != null && boat.InBoat)
            {
                if (!boat.Sailing) return false;
                // chạm cầu gỗ / bến (đảo nhà hoặc đảo hải đăng): tự chạy về bến đó rồi tự cập
                if (fresh)
                {
                    var deck = BeachLayout.DeckAt(m.x, m.y);
                    if (deck != null && deck.Place == "Bến nhỏ") { boat.ReturnHome(); return true; }
                    if (Lighthouse.Instance != null && (Lighthouse.OnPier(m.x, m.y) || Lighthouse.OnPier(m.x - 4f, m.y) || Lighthouse.OnPier(m.x + 4f, m.y)))
                    { boat.DockAtIsle(); return true; }
                }
                // chỉ nhận mặt nước thoáng (không phải đá, tảng băng, bến, bờ, ngoài vùng biển được đi)
                if (!BeachLayout.OpenWater(m.x, m.y)) return false;
                boat.SailTo(m);
                return true;
            }
            if (player.InBoat) return false;

            // chạm đúng huy hiệu trên đầu (quăng cần, nói chuyện…) mà hệ thống đó không nhận: không biến thành lệnh đi
            if (fresh && BadgeShown && HitHeadBadge(m)) return false;

            if (fresh)
                foreach (var s in spots)
                {
                    if (!s.hit(m)) continue;
                    Vector2? st = s.stand();
                    if (st == null) return false;
                    if (!WalkGrid.Find(player.MapPos, st.Value, pathBuf)) return false;
                    player.SetPath(pathBuf);
                    pendingOpen = true;
                        return true;
                }

            if (!WalkGrid.CanStand(m.x, m.y))
            {
                // chạm sát vật cản / mép nước: lấy chỗ đứng được gần nhất; chạm hẳn vào đá, nước, ngoài đảo: không nhận
                if (!WalkGrid.Nearest(m, fresh ? 8f : 22f, out m)) return false;
            }
            if (!WalkGrid.Find(player.MapPos, m, pathBuf)) return false;    // không có đường tới
            player.SetPath(pathBuf);
            pendingOpen = false;
            return true;
        }

        static bool BadgeShown => ShopUI.Near || UpgradeUI.Near || InventoryUI.NearChest || BoatShopUI.Near || FerryUI.Near
                                  || Boat.NearBoarding || FishingController.BadgeShown;

        bool HitHeadBadge(Vector2 m)
        {
            Vector2 c = player.MapPos + new Vector2(0, -36);
            return Mathf.Abs(m.x - c.x) <= 13 && Mathf.Abs(m.y - c.y) <= 14;
        }

        Vector2 ScreenToMap(Vector2 s)
        {
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(s.x, s.y, -cam.transform.position.z));
            return BeachLayout.ToMap(w);
        }

        // ---------------------------------------------------------------------
        internal static bool Pressed(out int id, out Vector2 screen)
        {
            var ts = Touchscreen.current;
            if (ts != null)
                foreach (var t in ts.touches)
                    if (t.press.wasPressedThisFrame && !UiCanvas.Blocks(t.position.ReadValue())) { id = t.touchId.ReadValue(); screen = t.position.ReadValue(); return true; }
            var m = Mouse.current;
            // chạm trúng giao diện Canvas (nút HUD…) thì không đi tới đó
            if (m != null && m.leftButton.wasPressedThisFrame && !UiCanvas.Blocks(m.position.ReadValue())) { id = MouseId; screen = m.position.ReadValue(); return true; }
            id = NoHold; screen = default;
            return false;
        }

        internal static bool Held(int id, out Vector2 screen)
        {
            screen = default;
            if (id == MouseId)
            {
                var m = Mouse.current;
                if (m == null || !m.leftButton.isPressed) return false;
                screen = m.position.ReadValue();
                return true;
            }
            var ts = Touchscreen.current;
            if (ts == null) return false;
            foreach (var t in ts.touches)
                if (t.touchId.ReadValue() == id && t.press.isPressed) { screen = t.position.ReadValue(); return true; }
            return false;
        }

        /// "Đang về bờ" + 3 chấm nhảy lần lượt, ngay dưới thanh máu thuyền.
        /// Nút "Về bờ" đang hiện / dòng chữ "Đang về bờ" đang hiện (thẻ nhiệm vụ né ra).
        public static bool HomeShown { get; private set; }
        public static bool HomeLabelShown { get; private set; }

        void DrawHomeLabel(bool on)
        {
            if (view != null) { view.SetLabel(on, Time.time); return; }
            labelSr.enabled = on;
            for (int i = 0; i < dotSr.Length; i++) dotSr[i].enabled = on;
            if (!on) return;
            float bottom = UiKit.HudTop(cam) + SeaHud.BarH + 14;        // đáy dòng chữ (pivot sprite chữ ở đáy)
            float total = labelW + 2 + dotSr.Length * 4;
            float left = -total / 2f;
            PlaceUi(labelSr, left + labelW / 2f, bottom);
            float t = Time.time;
            for (int i = 0; i < dotSr.Length; i++)
            {
                float hop = Mathf.Round(Mathf.Max(0f, Mathf.Sin(t * 7f - i * 0.9f)) * 3f);
                PlaceUi(dotSr[i], left + labelW + 1 + i * 4, bottom - 3 - hop);
            }
        }

        // ---------------------------------------------------------------------
        //  Dấu đích: cờ nhỏ cắm ở chỗ đang đi tới (trên biển: phao cắm cờ)
        // ---------------------------------------------------------------------
        public const int RingW = 21, RingH = 11, RingFrames = 7, MaxDots = 40;
        public const float RingPeriod = 0.9f;           // một nhịp vòng nở ra
        public const float DotGap = 7f;                 // khoảng cách giữa các chấm đường đi

        void DrawMark(Boat boat, float dt)
        {
            markAge += dt;
            Vector2 at;
            bool on, sea = boat != null && boat.InBoat;
            bool holding = holdId != NoHold;
            if (sea && dirMode && holding) { on = true; at = holdMap; }          // giữ để lái: vòng đích dưới ngón tay
            else if (sea) { on = boat.AutoPoint; at = boat.AutoTarget; }
            else { on = player.HasPath; at = player.PathEnd; }
            markSr.enabled = on; centerSr.enabled = on;
            if (!on)
            {
                shownAt = new Vector2(-9999f, -9999f);
                for (int i = 0; i < dots.Length; i++) if (dots[i].enabled) dots[i].enabled = false;
                return;
            }
            if (!holding && (at - shownAt).sqrMagnitude > 12f * 12f) markAge = 0f;     // đích mới: vòng nở lại từ đầu (đang giữ thì chỉ trượt theo tay)
            shownAt = at;
            Vector2 foot = new Vector2(Mathf.Round(at.x), Mathf.Round(at.y));
            int order = BeachLayout.Order(foot.y);

            // vòng nở ra rồi mờ dần (lặp lại), chấm nhỏ ở giữa đứng yên
            float period = view != null ? view.ringPeriod : RingPeriod, gap = view != null ? view.dotGap : DotGap;
            int f = Mathf.Min(ringFrames.Length - 1, Mathf.FloorToInt(Mathf.Repeat(markAge, period) / period * ringFrames.Length));
            markSr.sprite = ringFrames[f];
            markSr.transform.position = BeachLayout.ToWorld(foot);
            markSr.sortingOrder = order;
            centerSr.transform.position = BeachLayout.ToWorld(foot);
            centerSr.sortingOrder = order;

            // chấm nối từ người / thuyền tới đích, theo đúng đường sẽ đi. Chấm cố định trên đường (đếm từ đích ngược lại)
            // → đứng yên, người đi qua chấm nào thì chấm đó tắt.
            remain.Clear();
            if (sea) { remain.Add(boat.Pos); remain.Add(at); }
            else player.RemainingPath(remain);
            float total = 0f;
            for (int i = 1; i < remain.Count; i++) total += Vector2.Distance(remain[i - 1], remain[i]);
            int n = 0;
            float nearGap = sea ? boat.HalfLength + 4f : 6f;                // không vẽ chấm đè lên người / thân thuyền
            float d = gap + 4f;                                          // chừa chỗ cho vòng ở đích
            int seg = remain.Count - 1;
            float segStart = 0f;                                            // quãng (tính từ đích) tới đầu đoạn seg
            while (n < dots.Length && d < total - nearGap && seg >= 1)
            {
                Vector2 a = remain[seg], b = remain[seg - 1];                // đi ngược: từ đích về phía người
                float len = Vector2.Distance(a, b);
                if (d > segStart + len) { segStart += len; seg--; continue; }
                Vector2 q = Vector2.Lerp(a, b, len > 0.001f ? (d - segStart) / len : 0f);
                var sr = dots[n++];
                sr.enabled = true;
                Vector2 qp = new Vector2(Mathf.Round(q.x), Mathf.Round(q.y));
                sr.transform.position = BeachLayout.ToWorld(qp);
                sr.sortingOrder = BeachLayout.Order(qp.y);
                d += gap;
            }
            for (int i = n; i < dots.Length; i++) if (dots[i].enabled) dots[i].enabled = false;
        }

        // =====================================================================
        //  PIXEL ART
        // =====================================================================
        /// Vòng tròn (nhìn nghiêng 3/4 → bầu dục) nở từ nhỏ ra to, mờ dần; màu kem dịu + viền bóng tối mảnh để nổi trên cát / tuyết.
        public static PixelCanvas RingArt(int f)
        {
            var c = new PixelCanvas(RingW, RingH);
            float k = f / (float)(RingFrames - 1);
            float rx = Mathf.Lerp(3f, 9.6f, k), ry = rx * 0.5f;
            byte a = (byte)Mathf.RoundToInt(Mathf.Lerp(235f, 70f, k * k));
            Color32 ring = new Color32(255, 244, 214, a), shade = new Color32(30, 22, 26, (byte)(a * 0.55f));
            // nét bầu dục 1 px: chấm theo chu vi (đều, không nhọn ở đỉnh / đáy như cách lấy ngưỡng khoảng cách)
            float cx = (RingW - 1) / 2f, cy = (RingH - 1) / 2f;
            for (int t = 0; t < 96; t++)
            {
                float ang = t * (Mathf.PI * 2f / 96f);
                c.Set(Mathf.RoundToInt(cx + Mathf.Cos(ang) * rx), Mathf.RoundToInt(cy + Mathf.Sin(ang) * ry), ring);
            }
            // bóng mảnh ngay dưới nét vòng (nửa dưới) – giúp thấy rõ trên nền sáng
            for (int y = RingH - 1; y >= 1; y--)
                for (int x = 0; x < RingW; x++)
                    if (c.Get(x, y).a == 0 && c.Get(x, y - 1).a > 0 && c.Get(x, y - 1).r > 200 && y > RingH / 2) c.Set(x, y, shade);
            return c;
        }

        /// Chấm nhỏ: giữa đích (rõ hơn) / dọc đường đi (nhỏ, nhạt – vừa nhìn).
        public static PixelCanvas DotArt(bool center)
        {
            var c = new PixelCanvas(3, 3);
            if (center)
            {
                Color32 a = new Color32(255, 240, 200, 240), s = new Color32(30, 22, 26, 140);
                c.Set(1, 1, a); c.Set(0, 1, a); c.Set(2, 1, a);
                c.Set(1, 2, s);
            }
            else
            {
                Color32 a = new Color32(255, 246, 222, 190), s = new Color32(30, 22, 26, 90);
                c.Set(1, 1, a); c.Set(2, 1, a);
                c.Set(1, 2, s); c.Set(2, 2, s);
            }
            return c;
        }

        /// Nút "Về bờ": ô vuông như nút balo / album, mỏ neo ở giữa. active = đang tự chạy về (nút vàng lên).
        public static PixelCanvas HomeArt(bool active)
        {
            var c = new PixelCanvas(HomeW, HomeH);
            int ox = 2, oy = 1, w = 24, h = 24;
            Color32 fill = active ? C(214, 158, 46) : C(36, 50, 90), rim = active ? C(255, 226, 132) : C(78, 108, 168);
            c.Rect(ox + 1, oy, w - 2, h, fill);
            c.Rect(ox, oy + 1, w, h - 2, fill);
            c.Rect(ox + 1, oy + 1, w - 2, 1, rim); c.Rect(ox + 1, oy + 1, 1, h - 3, rim);
            c.Rect(ox + 1, oy + h - 2, w - 2, 1, Mul(fill, 0.7f));

            // mỏ neo (giữa ô): bóng đổ 1 px trước, nét sáng đè lên
            Color32 ink = active ? C(255, 250, 230) : C(220, 232, 255), sh = active ? C(150, 98, 24) : C(20, 28, 54);
            int ax = ox + w / 2, ay = oy + 4;
            for (int pass = 0; pass < 2; pass++)
            {
                int dx = pass == 0 ? 1 : 0;
                Color32 col = pass == 0 ? sh : ink;
                void D(int x, int y) => c.Set(ax + x + dx, ay + y + dx, col);
                D(0, 0); D(-1, 1); D(1, 1); D(0, 2);                       // vòng đầu neo
                for (int x = -3; x <= 3; x++) D(x, 4);                     // thanh ngang
                for (int y = 3; y <= 13; y++) D(0, y);                     // thân
                D(-6, 9); D(6, 9); D(-6, 10); D(6, 10);                    // hai đầu móc
                D(-5, 11); D(5, 11); D(-4, 12); D(4, 12);
                for (int x = -3; x <= 3; x++) D(x, 13);                    // đáy cong
            }
            c.Outline(InventoryArt.Ink);
            return c;
        }
    }

    /// <summary>
    /// Tìm đường đi bộ trên đảo: lưới 3 px, A* 8 hướng (không cắt góc vật cản), rồi kéo thẳng đường
    /// (bỏ các điểm mốc thừa khi nhìn thấy thẳng được). Ô đi được = chỗ nhân vật đứng được (giống PlayerController.TryMove).
    /// </summary>
    public static class WalkGrid
    {
        const int Cell = 3, MaxCells = 70000;
        const int MaxExpand = 4000;      // số ô tối đa xét trong một lần tìm đường (đủ cho cả đảo theo đường vòng; chặn trường hợp không tới được)

        public static bool CanStand(float x, float y) =>
            BeachLayout.Walkable(x - 3, y) && BeachLayout.Walkable(x + 3, y) && BeachLayout.Walkable(x, y - 2);

        /// Chỗ đứng được gần p nhất trong bán kính maxR (dò theo vòng 2 px, 12 hướng – chỉ chạy khi chạm, không mỗi khung).
        public static bool Nearest(Vector2 p, float maxR, out Vector2 result)
        {
            result = p;
            if (CanStand(p.x, p.y)) return true;
            for (float r = 2f; r <= maxR; r += 2f)
                for (int k = 0; k < 12; k++)
                {
                    float a = k * (Mathf.PI / 6f);
                    Vector2 q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (CanStand(q.x, q.y)) { result = new Vector2(Mathf.Round(q.x), Mathf.Round(q.y)); return true; }
                }
            return false;
        }

        /// Đường đi từ from tới to (không gồm from). false nếu không tới được.
        public static bool Find(Vector2 from, Vector2 to, List<Vector2> path)
        {
            path.Clear();
            if (StraightSafe(from, to)) { path.Add(to); return true; }
            if (Search(from, to, 48f, path)) return true;
            return Search(from, to, 150f, path);
        }

        /// Đứng được và còn chừa ~1.5 px quanh đó (không sát mép / góc vuông – sát quá thì bước lẻ pixel dễ bị kẹt).
        public static bool SafeStand(float x, float y) =>
            CanStand(x, y) && CanStand(x + 1.5f, y) && CanStand(x - 1.5f, y) && CanStand(x, y + 1.5f) && CanStand(x, y - 1.5f);

        /// Như Straight nhưng các điểm giữa đoạn phải chừa đệm (hai đầu đoạn được phép sát mép).
        public static bool StraightSafe(Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.CeilToInt(len / 1.5f);
            for (int i = 1; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                bool inner = i * 1.5f > 2.5f && (n - i) * 1.5f > 2.5f;
                if (!(inner ? SafeStand(p.x, p.y) : CanStand(p.x, p.y))) return false;
            }
            return true;
        }

        /// Đi thẳng từ a tới b có vướng gì không (dò mỗi 1.5 px).
        public static bool Straight(Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.CeilToInt(len / 1.5f);
            for (int i = 1; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                if (!CanStand(p.x, p.y)) return false;
            }
            return true;
        }

        // ---- A* ----
        static sbyte[] ok;          // 0 chưa xét, 1 đi được, 2 không
        static sbyte[] safe;        // 0 chưa xét, 1 còn đệm quanh, 2 sát mép
        static float[] g;
        static int[] parent;
        static bool[] closed;
        static readonly List<(float f, int i)> heap = new List<(float, int)>();
        static readonly List<Vector2> raw = new List<Vector2>();

        static bool Search(Vector2 from, Vector2 to, float margin, List<Vector2> path)
        {
            // khung tìm đường: đảo chính, hoặc đảo hải đăng ngoài khơi nếu đang ở đó
            bool isle = Lighthouse.Active && Lighthouse.InArea(from.x, from.y);
            float bx0 = isle ? Lighthouse.Center.x - 190f : BeachLayout.LandX0, bx1 = isle ? Lighthouse.Center.x + 190f : BeachLayout.LandX1;
            float by0 = isle ? Lighthouse.Center.y - 150f : 0f, by1 = isle ? Lighthouse.Center.y + 150f : BeachLayout.MapH;
            int x0 = Mathf.FloorToInt((Mathf.Max(bx0, Mathf.Min(from.x, to.x) - margin)) / Cell);
            int x1 = Mathf.CeilToInt((Mathf.Min(bx1, Mathf.Max(from.x, to.x) + margin)) / Cell);
            int y0 = Mathf.FloorToInt((Mathf.Max(by0, Mathf.Min(from.y, to.y) - margin)) / Cell);
            int y1 = Mathf.CeilToInt((Mathf.Min(by1, Mathf.Max(from.y, to.y) + margin)) / Cell);
            int W = x1 - x0 + 1, H = y1 - y0 + 1, N = W * H;
            if (W <= 0 || H <= 0 || N > MaxCells) return false;
            if (ok == null || ok.Length < N) { ok = new sbyte[N]; safe = new sbyte[N]; g = new float[N]; parent = new int[N]; closed = new bool[N]; }
            System.Array.Clear(ok, 0, N); System.Array.Clear(safe, 0, N); System.Array.Clear(closed, 0, N);
            for (int i = 0; i < N; i++) { g[i] = float.MaxValue; parent[i] = -1; }

            int Idx(int cx, int cy) => (cy - y0) * W + (cx - x0);
            bool Ok(int cx, int cy)
            {
                if (cx < x0 || cx > x1 || cy < y0 || cy > y1) return false;
                int i = Idx(cx, cy);
                if (ok[i] == 0) ok[i] = (sbyte)(CanStand(cx * Cell, cy * Cell) ? 1 : 2);
                return ok[i] == 1;
            }
            bool Safe(int cx, int cy)
            {
                int i = Idx(cx, cy);
                if (safe[i] == 0) safe[i] = (sbyte)(SafeStand(cx * Cell, cy * Cell) ? 1 : 2);
                return safe[i] == 1;
            }

            int sx = Mathf.RoundToInt(from.x / Cell), sy = Mathf.RoundToInt(from.y / Cell);
            int gx = Mathf.RoundToInt(to.x / Cell), gy = Mathf.RoundToInt(to.y / Cell);
            if (sx < x0 || sx > x1 || sy < y0 || sy > y1 || gx < x0 || gx > x1 || gy < y0 || gy > y1) return false;
            // ô đích bị làm tròn vào chỗ vướng: lấy ô đi được gần nhất quanh đó
            if (!Ok(gx, gy))
            {
                bool found = false;
                for (int r = 1; r <= 2 && !found; r++)
                    for (int dy = -r; dy <= r && !found; dy++)
                        for (int dx = -r; dx <= r && !found; dx++)
                            if (Ok(gx + dx, gy + dy)) { gx += dx; gy += dy; found = true; }
                if (!found) return false;
            }
            ok[Idx(sx, sy)] = 1;                                   // chỗ đang đứng luôn coi là đi được

            int start = Idx(sx, sy), goal = Idx(gx, gy);
            heap.Clear();
            g[start] = 0f;
            Push(HeuristicW * H8(sx, sy, gx, gy), start);
            bool reached = false;
            int expanded = 0;
            while (heap.Count > 0)
            {
                int cur = Pop();
                if (closed[cur]) continue;
                closed[cur] = true;
                if (++expanded > MaxExpand) break;                 // quá xa / không tới được: thôi, không quét tiếp
                if (cur == goal) { reached = true; break; }
                int cx = cur % W + x0, cy = cur / W + y0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = cx + dx, ny = cy + dy;
                        if (!Ok(nx, ny)) continue;
                        if (dx != 0 && dy != 0 && (!Ok(cx + dx, cy) || !Ok(cx, cy + dy))) continue;   // không cắt góc
                        int ni = Idx(nx, ny);
                        if (closed[ni]) continue;
                        // cả đoạn giữa hai ô cũng phải đứng được (vật cản mỏng như mép bến)
                        if (!EdgeOk(cx, cy, dx, dy)) continue;
                        float ng = g[cur] + (dx != 0 && dy != 0 ? 1.4142f : 1f);
                        // ô sát vật cản: đắt hơn → đường đi vòng ra ngoài góc thay vì cắt sát mép
                        if (!Safe(nx, ny)) ng += 0.9f;
                        if (ng >= g[ni]) continue;
                        g[ni] = ng; parent[ni] = cur;
                        Push(ng + HeuristicW * H8(nx, ny, gx, gy), ni);
                    }
            }
            if (!reached) return false;

            // dựng lại đường (bỏ ô xuất phát), điểm cuối = đúng chỗ chạm
            raw.Clear();
            for (int i = goal; i != start && i >= 0; i = parent[i]) raw.Add(new Vector2((i % W + x0) * Cell, (i / W + y0) * Cell));
            raw.Reverse();
            // điểm cuối = đúng chỗ chạm (nếu đứng được và đi thẳng tới được từ ô cuối)
            if (raw.Count == 0) raw.Add(to);
            else if (CanStand(to.x, to.y) && Straight(raw[raw.Count - 1], to)) raw.Add(to);

            // kéo thẳng: từ điểm hiện tại nhảy tới điểm mốc xa nhất còn đi thẳng được
            path.Clear();
            Vector2 at = from;
            int k = 0;
            while (k < raw.Count)
            {
                int far = k;
                for (int j = raw.Count - 1; j > k; j--)
                    if (StraightSafe(at, raw[j])) { far = j; break; }
                path.Add(raw[far]);
                at = raw[far];
                k = far + 1;
            }
            return true;
        }

        const float HeuristicW = 1.35f;   // A* có trọng số: dồn về phía đích, xét ít ô hơn hẳn (đường sau đó được nắn thẳng nên không thấy khác)

        /// Giữa hai ô kề nhau còn đứng được không (vật cản mỏng như mép bến): ô ngang / dọc dò điểm giữa,
        /// ô chéo dò 2 điểm 1/3 và 2/3 – hai đầu là tâm ô đã biết đi được.
        static bool EdgeOk(int cx, int cy, int dx, int dy)
        {
            float x = cx * Cell, y = cy * Cell;
            if (dx == 0 || dy == 0) return CanStand(x + dx * Cell * 0.5f, y + dy * Cell * 0.5f);
            return CanStand(x + dx * Cell / 3f, y + dy * Cell / 3f) && CanStand(x + dx * Cell * 2f / 3f, y + dy * Cell * 2f / 3f);
        }

        static float H8(int ax, int ay, int bx, int by)
        {
            int dx = Mathf.Abs(ax - bx), dy = Mathf.Abs(ay - by);
            return Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
        }

        static void Push(float f, int i)
        {
            heap.Add((f, i));
            int c = heap.Count - 1;
            while (c > 0)
            {
                int p = (c - 1) / 2;
                if (heap[p].f <= heap[c].f) break;
                (heap[p], heap[c]) = (heap[c], heap[p]);
                c = p;
            }
        }

        static int Pop()
        {
            int top = heap[0].i;
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);
            int c = 0;
            while (true)
            {
                int l = c * 2 + 1, r = l + 1, m = c;
                if (l < heap.Count && heap[l].f < heap[m].f) m = l;
                if (r < heap.Count && heap[r].f < heap[m].f) m = r;
                if (m == c) break;
                (heap[m], heap[c]) = (heap[c], heap[m]);
                c = m;
            }
            return top;
        }
    }
}
