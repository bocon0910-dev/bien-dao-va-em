using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Lão thuyền trưởng ở cuối bến gỗ bên phải + con tàu phá băng của ông neo cạnh đó.
    ///  - Chưa mở khóa: cần câu được 30 loài (album) + trả 30.000 xu → mở tuyến Đảo Băng vĩnh viễn.
    ///  - Đã mở khóa: đi lại giữa Đảo Dừa ⇄ Đảo Băng miễn phí (tối màn hình → tới bến bên kia).
    /// </summary>
    [DefaultExecutionOrder(-57)]
    public class FerryUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool Near { get; private set; }

        /// Cuối bến gỗ bên phải: ông đứng, tàu neo bên phải ông (mũi quay sang phải).
        static readonly Vector2 DefCaptainPos = new Vector2(171, 66);
        public static Vector2 CaptainPos => Interactable.FootOr(SpotRole.Captain, DefCaptainPos);
        public static readonly Vector2 ShipPos = new Vector2(256, 10);    // đuôi tàu sát góc đầu bến, chừa cột nước trước đầu bến để quăng câu
        public static Rect TalkZone => Interactable.ZoneOr(SpotRole.Captain, new Rect(163, 56, 19, 24));     // chỉ quanh ông (mép trái) – mép phải đầu bến vẫn câu cá được
        public const int ShipType = 3, ShipDir = 0;
        // đèn tàu: màu / cường độ / bán kính cookie – builder cảnh dùng chung để scene y hệt bản dựng bằng code
        public static readonly Color LampColor = new Color(1f, 0.9f, 0.7f), DeckColor = new Color(1f, 0.78f, 0.5f);
        public const float LampIntensity = 0.7f, DeckIntensity = 0.55f;
        public const int LampRadius = 26, DeckRadius = 40;
        public static readonly Vector2 DeckLightOffset = new Vector2(-8f, 0f);   // ánh đèn boong / cửa sổ
        public static Vector2 LampLightOffset => BeachArt.ShipPoint(BeachArt.ShipLamp(ShipType, 2), 0f);
        const int PanelH = 120;

        PlayerController player;
        Camera cam;
        UiKit.Surface panel;
        SpriteRenderer dim, badge, npc, mark, toast;
        Sprite badgeA, badgeB;
        Material badgeUnlit;
        Sprite[] npcFrames;
        [Header("Tàu phá băng trong scene (BienDao/Đưa vào scene/Tàu phá băng ở bến; trống thì tự dựng)")]
        [SerializeField, Tooltip("Các lát thân + đèn của tàu neo ở bến. Để trống thì code tự dựng như cũ.")] IcebreakerRig icebreaker;
        FerryView view;      // bảng Canvas đặt trong scene (UI/View/Ferry); không có thì vẽ bảng cũ
        bool viewOpen;
        BeachArt.ShipSlices ship;
        SpriteRenderer[] shipSr, shipGlow;
        readonly Dictionary<string, Sprite> toastCache = new Dictionary<string, Sprite>();
        int drawnVersion = -1;
        bool dirty;
        float openT, toastT = 99f;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false; Near = false;

            if (Interactable.Get(SpotRole.Captain) == null)      // TẠM cho Đảo Băng: vẽ NPC bằng code
            {
                npcFrames = BeachArt.Captain();
                npc = UiKit.NewSr("LaoThuyenTruong", transform, lit, BeachLayout.Order(CaptainPos.y));
                npc.sprite = npcFrames[0]; npc.enabled = true;
                npc.transform.position = BeachLayout.ToWorld(CaptainPos);
                BeachLayout.AddCircle(CaptainPos.x, CaptainPos.y - 1, 5);

                mark = UiKit.NewSr("FerryMark", transform, unlit, 2499);
                mark.sprite = BeachArt.FerryMark(); mark.enabled = true;
            }
            badgeUnlit = unlit;      // huy hiệu vẽ code chỉ dựng lười khi HeadBadge chưa có icon "ferry"

            // tàu phá băng neo: vẽ bằng các lát như thuyền của người chơi (thuyền chạy ngang qua vẫn xếp lớp đúng)
            ship = ShipArtAsset.Load(ShipType, ShipDir).slices[ShipDir];
            bool rigOk = icebreaker != null && icebreaker.slices != null && icebreaker.glows != null
                         && icebreaker.slices.Length == ship.n && icebreaker.glows.Length == ship.n;
            if (rigOk) for (int i = 0; i < ship.n && rigOk; i++) rigOk = icebreaker.slices[i] != null && icebreaker.glows[i] != null;
            if (rigOk)
            {
                shipSr = icebreaker.slices; shipGlow = icebreaker.glows;
                for (int i = 0; i < ship.n; i++)      // thứ tự vẽ theo vị trí tàu (nguồn sự thật nằm ở code, như bản cũ)
                {
                    shipSr[i].sortingOrder = shipGlow[i].sortingOrder = BeachLayout.Order(ShipPos.y + ship.y[i]);
                    shipSr[i].enabled = shipGlow[i].enabled = true;
                    shipGlow[i].sprite = ship.glow[1, i];
                }
            }
            else
            {
                shipSr = new SpriteRenderer[ship.n];
                shipGlow = new SpriteRenderer[ship.n];
                for (int i = 0; i < ship.n; i++)
                {
                    shipSr[i] = UiKit.NewSr("IcebreakerSlice", transform, lit, BeachLayout.Order(ShipPos.y + ship.y[i]));
                    shipSr[i].sprite = ship.hull[0, i]; shipSr[i].enabled = true;
                    shipGlow[i] = UiKit.NewSr("IcebreakerGlow", transform, unlit, BeachLayout.Order(ShipPos.y + ship.y[i]));
                    shipGlow[i].sprite = ship.glow[1, i]; shipGlow[i].enabled = true;
                }
            }
            // thân tàu ở mặt nước chặn thuyền của người chơi
            // (ghép nhiều dải dọc thân theo đúng bề ngang ở mặt nước → mũi nhọn không chặn khoảng nước trống)
            float wy = ShipPos.y + BeachArt.HullWaterOffset(ShipType), L = BeachArt.HullHalfLen(ShipType);
            const int Strips = 12;
            float step = L * 2f / Strips;
            for (int s = 0; s < Strips; s++)
            {
                float lx0 = -L + s * step, lx1 = lx0 + step;
                float w = Mathf.Max(BeachArt.HullHalfAt(ShipType, lx0 + 0.5f), BeachArt.HullHalfAt(ShipType, lx1 - 0.5f), BeachArt.HullHalfAt(ShipType, (lx0 + lx1) * 0.5f));
                if (w <= 0f) continue;
                BeachLayout.ExtraObstacles.Add(new Rect(ShipPos.x + lx0, wy - w, step, w * 2f));
            }
            view = FerryView.Instance;
            viewOpen = false;
            if (!(rigOk && icebreaker.lamp != null && icebreaker.deck != null))      // thiếu đèn đặt sẵn trong scene thì tự dựng
            {
                AddLight(LampLightOffset, LampRadius, view != null ? view.lampCookie : null, LampColor, LampIntensity);
                AddLight(DeckLightOffset, DeckRadius, view != null ? view.deckCookie : null, DeckColor, DeckIntensity);
            }
            if (view != null)
            {
                view.CloseClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Close(); };
                view.ActionClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Press(); };
                view.Hide();
                return;
            }

            panel = new UiKit.Surface("FerryPanel", InventoryArt.PanelW, PanelH, cam.transform, unlit, 3310);
            dim = UiKit.Dim(cam.transform, unlit, 3300);
            toast = UiKit.NewSr("FerryToast", cam.transform, unlit, 3330);
        }

        void AddLight(Vector2 offset, int radius, Sprite cookie, Color col, float intensity)
        {
            var go = new GameObject("IcebreakerLight");
            go.transform.SetParent(transform, false);
            go.transform.position = BeachLayout.ToWorld(ShipPos + offset);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            l.lightCookieSprite = cookie != null ? cookie : BeachArt.LightCookie(radius);
            l.color = col;
            l.intensity = intensity;
        }

        // =====================================================================
        void Update()
        {
            if (player == null) return;
            var kb = Keyboard.current;
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool action = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || UiKit.AutoAction;   // AutoAction: chạm NPC / rương / thuyền → đi tới nơi rồi tự mở

            Vector2 p = player.MapPos;
            bool inBoat = Boat.Instance != null && Boat.Instance.InBoat;
            Near = !IsOpen && !inBoat && !Islands.Travelling && !FishingController.Busy && !InventoryUI.IsOpen && !ShopUI.IsOpen && !UpgradeUI.IsOpen
                   && !BoatShopUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen && TalkZone.Contains(p);

            if (!IsOpen)
            {
                if (Near && !UiKit.Consumed && (action || (pointer && HitBadge(sp, p)))) Open();
            }
            else if (!ConfirmDialog.IsOpen)
            {
                UiKit.Consume();
                if (esc) Close();
                else if (pointer && view == null) Tap(sp);
            }
#if UNITY_EDITOR
            if (kb != null && kb.f8Key.wasPressedThisFrame && !Progress.IceUnlocked)
            {
                Progress.DebugUnlockIce();
                ShowToast("Thử: đã mở tuyến Đảo Băng", C(140, 240, 150));
                dirty = true;
            }
#endif
            UpdateVisuals(p);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Up;
            openT = 0; dirty = true;
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
        }

        static readonly RectInt ActionRect = new RectInt(InventoryArt.PanelW / 2 - 40, PanelH - 26, 80, 18);

        /// Hướng dẫn mở Đảo Băng (px so với tâm màn hình): nút mở khoá khi đủ điều kiện, rồi nút Trả của hộp thoại.
        public static Vector2? TutorialPoint()
        {
            if (!IsOpen || Progress.IceUnlocked || !Progress.CanUnlockIce) return null;
            if (ConfirmDialog.Asking) return ConfirmDialog.YesCenter;
            return new Vector2(-InventoryArt.PanelW / 2f + ActionRect.x + ActionRect.width / 2f, -PanelH / 2f + ActionRect.y + ActionRect.height / 2f);
        }

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-InventoryArt.PanelW / 2f, -PanelH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, InventoryArt.PanelW, PanelH))) { Close(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }
            if (UiKit.In(pp, ActionRect, 2)) Press();
        }

        IslandId Destination => Islands.IsIce ? IslandId.Beach : IslandId.Ice;

        void Press()
        {
            if (!Progress.IceUnlocked)
            {
                if (!Progress.CanUnlockIce)
                {
                    ShowToast(Progress.CaughtSpeciesCount < Progress.IceSpeciesNeeded ? "Chưa đủ " + Progress.IceSpeciesNeeded + " loài cá!"
                                                                                      : "Chưa đủ " + InventoryArt.Money(Progress.IceUnlockPrice) + " xu!", C(255, 130, 110));
                    return;
                }
                ConfirmDialog.Instance.Ask("Mở tuyến Đảo Băng?", "Phí " + InventoryArt.Money(Progress.IceUnlockPrice) + " xu", "Trả", true, () =>
                {
                    if (Progress.TryUnlockIce()) ShowToast("Đã mở tuyến Đảo Băng!", C(140, 240, 150));
                    dirty = true;
                });
                return;
            }
            Close();
            player.Locked = true;
            Islands.TravelTo(Destination);
        }

        void ShowToast(string text, Color32 col)
        {
            if (view != null) { view.Toast(text, col); return; }
            string key = text + col.r;
            if (!toastCache.TryGetValue(key, out var s))
            {
                s = UiKit.TipSprite(new[] { text }, col);
                toastCache[key] = s;
            }
            toast.sprite = s;
            toastT = 0;
        }

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        void UpdateVisuals(Vector2 p)
        {
            float time = Time.time;
            if (npc != null)      // NPC vẽ bằng code (Đảo Băng); trong scene thì Animator của prefab lo
            {
                bool blink = Mathf.Repeat(time + 1.9f, 3.6f) < 0.13f;
                npc.sprite = blink ? npcFrames[2] : npcFrames[Mathf.FloorToInt(time / 0.9f) % 2];

                int[] hop = { 0, 1, 2, 3, 3, 2, 1, 0 };
                mark.transform.position = BeachLayout.ToWorld(CaptainPos + new Vector2(0, -29 - hop[Mathf.FloorToInt(time * 8f + 2) % hop.Length]));
            }

            // tàu nhấp nhô nhẹ theo sóng, cờ / ra-đa động
            float bob = Mathf.Round(Mathf.Sin(time * 1.1f) * 0.8f);
            int f = Mathf.FloorToInt(time * 3f) % BeachArt.ShipFrames;
            for (int i = 0; i < ship.n; i++)
            {
                var pos = BeachLayout.ToWorld(new Vector2(ShipPos.x, ShipPos.y + bob + ship.y[i]));
                shipSr[i].sprite = ship.hull[f, i];
                shipSr[i].transform.position = pos;
                pos.z -= 0.00003f;
                shipGlow[i].transform.position = pos;
            }

            bool wantBadge = Near && !Beach.UI.HeadBadge.Show("ferry");
            if (wantBadge && badge == null)       // lười: chỉ vẽ khi thật sự cần icon cũ
            {
                badgeA = BeachArt.FerryBadge(false);
                badgeB = BeachArt.FerryBadge(true);
                badge = UiKit.NewSr("FerryBadge", transform, badgeUnlit, 2500);
            }
            if (badge != null) badge.enabled = wantBadge;
            if (wantBadge)
            {
                badge.sprite = Mathf.FloorToInt(time * 2f) % 2 == 0 ? badgeA : badgeB;
                badge.transform.position = BeachLayout.ToWorld(p + new Vector2(0, -25 - Mathf.FloorToInt(time * 2.5f) % 2));
            }

            if (view != null)
            {
                if (IsOpen != viewOpen) { viewOpen = IsOpen; if (IsOpen) view.Show(); else view.Hide(); }
                if (IsOpen && (dirty || drawnVersion != Progress.Version))
                {
                    RefreshView();
                    drawnVersion = Progress.Version;
                    dirty = false;
                }
                return;
            }

            dim.enabled = IsOpen;
            panel.Sr.enabled = IsOpen;
            if (IsOpen)
            {
                if (dirty || drawnVersion != Progress.Version)
                {
                    panel.Draw(PanelArt());
                    drawnVersion = Progress.Version;
                    dirty = false;
                }
                openT += Time.deltaTime;
                float k = Mathf.Clamp01(openT / 0.12f);
                panel.Place(0, Mathf.Round((1 - k) * (1 - k) * 10f));
                dim.color = new Color(1, 1, 1, 0.6f * k);
            }

            toastT += Time.deltaTime;
            toast.enabled = toastT < 1.6f;
            if (toast.enabled)
            {
                float y = -PanelH / 2f - 4;          // đứng yên (chữ nhích từng pixel trông nhoè trên điện thoại)
                toast.transform.localPosition = new Vector3(0, BeachLayout.Snap(-y / BeachLayout.PPU), 10);
                float a = toastT > 1.2f ? 1f - (toastT - 1.2f) / 0.4f : 1f;
                toast.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }
        }

        // =====================================================================
        void RefreshView()
        {
            if (!Progress.IceUnlocked)
            {
                int n = Progress.CaughtSpeciesCount;
                bool okFish = n >= Progress.IceSpeciesNeeded, okMoney = Progress.Money >= Progress.IceUnlockPrice;
                view.ShowLocked("Câu được " + Mathf.Min(n, Progress.IceSpeciesNeeded) + "/" + Progress.IceSpeciesNeeded + " loài", okFish,
                                "Phí " + InventoryArt.Money(Progress.IceUnlockPrice) + " xu", okMoney,
                                "(Bạn có " + InventoryArt.Money(Progress.Money) + " xu)", okFish && okMoney);
            }
            else view.ShowOpen(Islands.IsIce ? "Về lại đảo dừa hả?" : "Lên tàu đi cháu!", "Đi " + Islands.Name(Destination));
        }

        /// Ô điều kiện 7×7: dấu ✓ xanh khi đạt, ✗ đỏ khi chưa.
        static void Tick(PixelCanvas c, int x, int y, bool ok)
        {
            c.Rect(x, y, 7, 7, C(14, 16, 30));
            Color32 col = ok ? C(110, 230, 120) : C(240, 96, 84);
            string[] pat = ok
                ? new[] { "     ", "    #", "   # ", "# #  ", " #   " }
                : new[] { "#   #", " # # ", "  #  ", " # # ", "#   #" };
            for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) if (pat[j][i] == '#') c.Set(x + 1 + i, y + 1 + j, col);
        }
        public PixelCanvas PanelArt()
        {
            int W = InventoryArt.PanelW;
            var c = new PixelCanvas(W, PanelH);
            InventoryArt.Window(c, C(150, 210, 240));
            InventoryArt.Header(c, "Thuyền trưởng", null, false);
            int x = 8, y = 20;
            Color32 ok = C(130, 236, 140), no = C(255, 130, 110);
            if (!Progress.IceUnlocked)
            {
                PixelFont.DrawShadowed(c, "Tàu ta đi Đảo Băng.", x, y, InventoryArt.TextMain, InventoryArt.Shadow);
                PixelFont.DrawShadowed(c, "Muốn lên tàu thì:", x, y + 13, InventoryArt.TextDim, InventoryArt.Shadow);
                int n = Progress.CaughtSpeciesCount;
                bool okFish = n >= Progress.IceSpeciesNeeded, okMoney = Progress.Money >= Progress.IceUnlockPrice;
                PixelFont.DrawShadowed(c, "Câu được " + Mathf.Min(n, Progress.IceSpeciesNeeded) + "/" + Progress.IceSpeciesNeeded + " loài", x + 10, y + 32, okFish ? ok : no, InventoryArt.Shadow);
                PixelFont.DrawShadowed(c, "Phí " + InventoryArt.Money(Progress.IceUnlockPrice) + " xu", x + 10, y + 45, okMoney ? ok : no, InventoryArt.Shadow);
                Tick(c, x, y + 36, okFish); Tick(c, x, y + 49, okMoney);
                PixelFont.DrawShadowed(c, "(Bạn có " + InventoryArt.Money(Progress.Money) + " xu)", x, y + 58, InventoryArt.TextDim, InventoryArt.Shadow);
                bool can = okFish && okMoney;
                InventoryArt.Button(c, ActionRect, can ? C(62, 150, 84) : C(70, 74, 92), "Mở tuyến", can ? InventoryArt.TextMain : C(150, 154, 170));
            }
            else
            {
                string dest = Islands.Name(Destination);
                PixelFont.DrawShadowed(c, Islands.IsIce ? "Về lại đảo dừa hả?" : "Lên tàu đi cháu!", x, y, InventoryArt.TextMain, InventoryArt.Shadow);
                PixelFont.DrawShadowed(c, "Thuyền của cháu", x, y + 18, InventoryArt.TextDim, InventoryArt.Shadow);
                PixelFont.DrawShadowed(c, "ta kéo theo luôn.", x, y + 31, InventoryArt.TextDim, InventoryArt.Shadow);
                PixelFont.DrawShadowed(c, "Miễn phí!", x, y + 50, InventoryArt.Gold, InventoryArt.Shadow);
                InventoryArt.Button(c, ActionRect, C(52, 120, 190), "Đi " + dest, InventoryArt.TextMain);
            }
            return c;
        }
    }
}
