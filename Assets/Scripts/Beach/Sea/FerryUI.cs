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
        [Header("Tàu phá băng trong scene (BienDao/Đưa vào scene/Tàu phá băng ở bến)")]
        [SerializeField, Tooltip("Các lát thân + đèn của tàu neo ở bến (World/Icebreaker). Bắt buộc gán – trống thì bến tàu bị tắt.")] IcebreakerRig icebreaker;
        FerryView view;      // bảng Canvas đặt trong scene (UI/View/Ferry)
        bool viewOpen;
        BeachArt.ShipSlices ship;
        SpriteRenderer[] shipSr, shipGlow;
        int drawnVersion = -1;
        bool dirty;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false; Near = false;

            if (Interactable.Get(SpotRole.Captain) == null)
            {
                Debug.LogError("[BienDao] Scene thiếu NPC Thuyền trưởng (prefab Assets/Prefabs/NPC/ThuyenTruong, Interactable role = Captain) – bến tàu bị tắt.");
                enabled = false; return;
            }

            // tàu phá băng neo: vẽ bằng các lát như thuyền của người chơi (thuyền chạy ngang qua vẫn xếp lớp đúng)
            ship = ShipArtAsset.Load(ShipType, ShipDir).slices[ShipDir];
            bool rigOk = icebreaker != null && icebreaker.slices != null && icebreaker.glows != null
                         && icebreaker.slices.Length == ship.n && icebreaker.glows.Length == ship.n
                         && icebreaker.lamp != null && icebreaker.deck != null;
            if (rigOk) for (int i = 0; i < ship.n && rigOk; i++) rigOk = icebreaker.slices[i] != null && icebreaker.glows[i] != null;
            if (!rigOk)
            {
                Debug.LogError("[BienDao] Ô Systems/FerryUI → Icebreaker trống hoặc thiếu lát / đèn – chạy BienDao/Đưa vào scene/Tàu phá băng ở bến. Bến tàu bị tắt.");
                enabled = false; return;
            }
            view = FerryView.Instance;
            viewOpen = false;
            if (view == null)
            {
                Debug.LogError("[BienDao] Scene thiếu bảng FerryView (UI/View/Ferry trong prefab UI) – bến tàu bị tắt.");
                enabled = false; return;
            }
            shipSr = icebreaker.slices; shipGlow = icebreaker.glows;
            for (int i = 0; i < ship.n; i++)      // thứ tự vẽ theo vị trí tàu (nguồn sự thật nằm ở code, như bản cũ)
            {
                shipSr[i].sortingOrder = shipGlow[i].sortingOrder = BeachLayout.Order(ShipPos.y + ship.y[i]);
                shipSr[i].enabled = shipGlow[i].enabled = true;
                shipGlow[i].sprite = ship.glow[1, i];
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
            view.CloseClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Close(); };
            view.ActionClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Press(); };
            view.Hide();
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
            if (!IsOpen) GameAudio.Play(Sfx.UiOpen);
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Up;
            dirty = true;
        }

        void Close()
        {
            if (IsOpen) GameAudio.Play(Sfx.UiClose);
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

        void ShowToast(string text, Color32 col) => view.Toast(text, col);

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        void UpdateVisuals(Vector2 p)
        {
            float time = Time.time;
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

            if (Near) Beach.UI.HeadBadge.Show("ferry");      // icon trên đầu người chơi = HeadBadge trong prefab Player

            if (IsOpen != viewOpen) { viewOpen = IsOpen; if (IsOpen) view.Show(); else view.Hide(); }
            if (IsOpen && (dirty || drawnVersion != Progress.Version))
            {
                RefreshView();
                drawnVersion = Progress.Version;
                dirty = false;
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
    }
}
