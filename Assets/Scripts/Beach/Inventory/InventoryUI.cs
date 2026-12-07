using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// <summary>
    /// Balo + ô tiền trên màn hình.
    ///  - Mở bằng nút balo ở góc trên-phải (phím I / B / Tab), hoặc đứng cạnh hòm đồ ở lửa trại rồi bấm icon balo trên đầu.
    ///  - Hai mục: Cá (sức chứa theo cấp balo, chia trang 10 ô) và Vật phẩm (balo + cần câu đang dùng).
    ///  - Bấm vào ô để xem thông tin; bấm ra chỗ khác để tắt cửa sổ thông tin; bấm ra ngoài bảng / X / Esc để đóng.
    ///  - F9: xoá file lưu, chơi lại từ đầu (để test).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class InventoryUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool NearChest { get; private set; }
        /// Giữ để tương thích – dùng UiKit.ConsumedFrame.
        public static int ConsumedFrame => UiKit.ConsumedFrame;

        const int InfoGap = 4;
        const int OrderBadge = 2500, OrderHud = 3150, OrderDim = 3300, OrderPanel = 3310, OrderInfo = 3320;
        public const float ChestRange = 22f;

        PlayerController player;
        Camera cam;
        UiKit.Surface hud, money, panel, info;
        SpriteRenderer dim, badge;
        Sprite badgeA, badgeB;
        Material badgeMat;      // giữ để dựng icon dự phòng muộn
        int badgeTier = -1;

        InventoryView view;        // bảng Canvas đặt trong scene (UI/View/Inventory); không có thì vẽ bảng cũ bằng code
        int tab, page, selected = -1;
        bool confirmRelease, dirty;
        int drawnVersion = -1, hudVersion = -1;
        float openT;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            badgeMat = unlit;
            player = p; cam = camera;
            IsOpen = false;
            NearChest = false;

            if (HudView.Instance == null)      // HUD Canvas chưa đặt trong scene: vẽ HUD cũ bằng code
            {
                hud = new UiKit.Surface("InventoryButton", InventoryArt.HudW, InventoryArt.HudH, cam.transform, unlit, OrderHud);
                hud.Sr.enabled = true;
                money = new UiKit.Surface("MoneyHud", InventoryArt.MoneyW, InventoryArt.MoneyH, cam.transform, unlit, OrderHud);
                money.Sr.enabled = true;
            }
            view = InventoryView.Instance;
            if (view != null) { WireView(); view.Hide(); }
            else
            {
                panel = new UiKit.Surface("InventoryPanel", InventoryArt.PanelW, InventoryArt.PanelH, cam.transform, unlit, OrderPanel);
                info = new UiKit.Surface("InventoryInfo", InventoryArt.InfoW, InventoryArt.InfoH, cam.transform, unlit, OrderInfo);
                dim = UiKit.Dim(cam.transform, unlit, OrderDim);
            }
        }

        /// Nối các nút của bảng Canvas vào đúng logic bấm cũ (Tap).
        void WireView()
        {
            view.Closed = () => { if (IsOpen) Close(); };
            view.Outside = () => { if (!IsOpen) return; if (selected >= 0) Select(-1); else Close(); };
            view.BodyTapped = () => { if (IsOpen) Select(-1); };
            view.InfoTapped = () => { if (IsOpen && confirmRelease) { confirmRelease = false; dirty = true; } };
            view.ReleaseTapped = () =>
            {
                if (!IsOpen || selected < 0 || tab != 0) return;
                if (!confirmRelease) { confirmRelease = true; dirty = true; }
                else { Backpack.RemoveAt(selected); Select(-1); }
            };
            view.TabTapped = i => { if (!IsOpen) return; tab = i; page = 0; Select(-1); };
            view.PrevTapped = () => { if (IsOpen) { page = Mathf.Max(0, page - 1); Select(-1); } };
            view.NextTapped = () => { if (IsOpen) { page = Mathf.Min(InventoryArt.Pages(Backpack.Capacity) - 1, page + 1); Select(-1); } };
            view.SlotTapped = s =>
            {
                if (!IsOpen) return;
                int i = tab == 0 ? page * InventoryArt.PerPage + s : s;
                int count = tab == 0 ? Backpack.Fish.Count : 2;
                Select(i < count && i != selected ? i : -1);
            };
        }

        // =====================================================================
        void Update()
        {
            if (player == null) return;
            var kb = Keyboard.current;

#if UNITY_EDITOR || BIENDAO_TEST
            // F9 (Editor / bản test): xoá file lưu + nhiệm vụ rồi nạp lại cảnh – chơi lại từ đầu thật sự
            if (kb != null && kb.f9Key.wasPressedThisFrame && !Islands.Travelling)
            {
                Debug.Log("[Beach] F9: đã xoá file lưu – chơi lại từ đầu.");
                Progress.WipeAndRestart();
                return;
            }
            // F10 (Editor / bản test): +100.000 xu để test
            if (kb != null && kb.f10Key.wasPressedThisFrame)
            {
                Progress.AddMoney(100000);
                Debug.Log("[Beach] F10: +100.000 xu → " + Progress.Money);
            }
            // F11 (Editor / bản test): dịch chuyển thuyền đang lái tới đảo hải đăng
            if (kb != null && kb.f11Key.wasPressedThisFrame)
                Debug.Log(Lighthouse.DevTeleportBoat() ? "[Beach] F11: thuyền tới đảo hải đăng." : "[Beach] F11: cần đang lái thuyền ở Đảo Dừa.");
#endif

            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;
            bool toggle = kb != null && (kb.iKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame);
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool action = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) || UiKit.AutoAction;   // AutoAction: chạm NPC / rương / thuyền → đi tới nơi rồi tự mở

            bool blocked = FishingController.Busy || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen || UiKit.Consumed;
            Vector2 p = player.MapPos;
            NearChest = !IsOpen && !FishingController.Busy && !ShopUI.IsOpen && !UpgradeUI.IsOpen && !BoatShopUI.IsOpen && !FerryUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen &&
                        Vector2.Distance(p, BeachLayout.ChestPos + new Vector2(0, -3)) < ChestRange;

            if (!IsOpen)
            {
                bool open = toggle || (pointer && HitHud(sp)) || openRequested == Time.frameCount || (NearChest && (action || (pointer && HitBadge(sp, p))));
                if (open && !blocked) Open();
            }
            else
            {
                UiKit.Consume();
                if (toggle) Close();
                else if (esc) { if (selected >= 0) Select(-1); else Close(); }
                else if (pointer && view == null) Tap(sp);
            }

            UpdateVisuals(p);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            tab = 0;
            page = 0;
            openT = 0;
            Select(-1);
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
            selected = -1;
        }

        void Select(int i)
        {
            selected = i;
            confirmRelease = false;
            dirty = true;
        }

        int InfoH => tab == 0 ? InventoryArt.InfoH : InventoryArt.ItemInfoH;

        void Tap(Vector2 sp)
        {
            if (selected >= 0)
            {
                Vector2 ip = sp - new Vector2(-InventoryArt.InfoW / 2f, InfoTop);
                if (tab == 0 && UiKit.In(ip, InventoryArt.ReleaseRect(confirmRelease), 2))
                {
                    if (!confirmRelease) { confirmRelease = true; dirty = true; }
                    else { Backpack.RemoveAt(selected); Select(-1); }
                    return;
                }
                if (UiKit.In(ip, new RectInt(0, 0, InventoryArt.InfoW, InfoH)))
                {
                    if (confirmRelease) { confirmRelease = false; dirty = true; }
                    return;
                }
            }

            Vector2 pp = sp - new Vector2(-InventoryArt.PanelW / 2f, PanelCy - InventoryArt.PanelH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, InventoryArt.PanelW, InventoryArt.PanelH)))
            {
                if (selected >= 0) Select(-1); else Close();
                return;
            }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }
            for (int i = 0; i < 2; i++)
                if (UiKit.In(pp, InventoryArt.TabRect(i, 2, tab)))
                {
                    tab = i; page = 0;
                    Select(-1);
                    return;
                }
            int pages = tab == 0 ? InventoryArt.Pages(Backpack.Capacity) : 1;
            if (pages > 1 && UiKit.In(pp, InventoryArt.PrevRect, 2)) { page = Mathf.Max(0, page - 1); Select(-1); return; }
            if (pages > 1 && UiKit.In(pp, InventoryArt.NextRect, 2)) { page = Mathf.Min(pages - 1, page + 1); Select(-1); return; }

            for (int s = 0; s < InventoryArt.PerPage; s++)
                if (UiKit.In(pp, InventoryArt.SlotRect(s), 1))
                {
                    int i = tab == 0 ? page * InventoryArt.PerPage + s : s;
                    int count = tab == 0 ? Backpack.Fish.Count : 2;
                    Select(i < count && i != selected ? i : -1);
                    return;
                }
            Select(-1);
        }

        // =====================================================================
        /// Tâm bảng so với tâm màn hình (px, y hướng xuống): đẩy lên trên để chừa chỗ cho cửa sổ thông tin.
        float PanelCy => -UiKit.HalfH(cam) + 10 + InventoryArt.PanelH / 2f;
        float InfoTop => PanelCy + InventoryArt.PanelH / 2f + InfoGap;
        Vector2 HudCenter => new Vector2(BeachLayout.RefW / 2f - 4 - InventoryArt.HudW / 2f, UiKit.SideColTop(cam) + InventoryArt.HudH / 2f);

        /// Nút balo trên Canvas (HudView) bấm → mở balo ở khung hình này (vẫn qua cùng điều kiện như chạm nút cũ).
        static int openRequested = -1;
        public static void RequestOpen() => openRequested = Time.frameCount;
        /// Nút balo đang mờ (bận câu cá / đang mở bảng khác).
        public static bool HudBusy { get; private set; }

        bool HitHud(Vector2 sp)
        {
            if (hud == null) return false;
            Vector2 d = sp - HudCenter;
            return Mathf.Abs(d.x) <= InventoryArt.HudW / 2f + 3 && Mathf.Abs(d.y) <= InventoryArt.HudH / 2f + 3;
        }

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        void UpdateVisuals(Vector2 p)
        {
            bool busy = FishingController.Busy;
            float halfH = UiKit.HalfH(cam);

            // HUD: nút balo + tiền
            HudBusy = busy || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen;
            if (hud != null)
            {
            if (hudVersion != Progress.Version)
            {
                hudVersion = Progress.Version;
                hud.Draw(InventoryArt.Hud(Backpack.Fish.Count, Backpack.Capacity, Progress.BagTier));
                money.Draw(InventoryArt.MoneyHud(Progress.Money));
            }
            Vector2 hc = HudCenter;
            hud.Place(hc.x, hc.y);
            hud.Sr.color = new Color(1, 1, 1, busy || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen ? 0.45f : 1f);
            money.Place(-BeachLayout.RefW / 2f + 4 + InventoryArt.MoneyW / 2f, UiKit.HudTop(cam) + InventoryArt.MoneyH / 2f);
            }

            // icon balo trên đầu khi đứng cạnh hòm
            bool useFallback = NearChest && !Beach.UI.HeadBadge.Show("bag" + Progress.BagTier);
            if (useFallback && badge == null) badge = UiKit.NewSr("BagBadge", transform, badgeMat, OrderBadge);
            if (badge != null) badge.enabled = useFallback;
            if (useFallback)
            {
                if (badgeTier != Progress.BagTier)
                {
                    badgeTier = Progress.BagTier;
                    badgeA = InventoryArt.BagBadge(false);
                    badgeB = InventoryArt.BagBadge(true);
                }
                float time = Time.time;
                int bob = Mathf.FloorToInt(time * 2.5f) % 2;
                badge.sprite = Mathf.FloorToInt(time * 2f) % 2 == 0 ? badgeA : badgeB;
                badge.transform.position = BeachLayout.ToWorld(p + new Vector2(0, -25 - bob));
            }

            // bảng balo
            if (view != null)
            {
                if (IsOpen != view.panel.Shown) { if (IsOpen) view.Show(); else view.Hide(); }
                if (IsOpen && (dirty || drawnVersion != Progress.Version)) Redraw();
                return;
            }
            dim.enabled = IsOpen;
            panel.Sr.enabled = IsOpen;
            if (!IsOpen) { info.Sr.enabled = false; return; }

            if (dirty || drawnVersion != Progress.Version) Redraw();
            info.Sr.enabled = selected >= 0;

            openT += Time.deltaTime;
            float k = Mathf.Clamp01(openT / 0.12f);
            panel.Place(0, PanelCy + Mathf.Round((1 - k) * (1 - k) * 10f));
            info.Place(0, InfoTop + InventoryArt.InfoH / 2f);
            dim.color = new Color(1, 1, 1, 0.6f * k);
        }

        void Redraw()
        {
            int pages = InventoryArt.Pages(Backpack.Capacity);
            page = Mathf.Clamp(page, 0, pages - 1);
            int count = tab == 0 ? Backpack.Fish.Count : 2;
            if (selected >= count) { selected = -1; confirmRelease = false; }
            if (view != null) { view.Render(tab, page, selected, confirmRelease, Backpack.Fish, Backpack.Capacity); drawnVersion = Progress.Version; dirty = false; return; }
            panel.Draw(InventoryArt.Panel(tab, page, selected, Backpack.Fish, Backpack.Capacity));
            if (selected >= 0)
            {
                // cửa sổ vật phẩm thấp hơn → vẽ vào canvas cùng cỡ, căn trên
                var c = new PixelCanvas(InventoryArt.InfoW, InventoryArt.InfoH);
                var src = tab == 0 ? InventoryArt.Info(Backpack.Fish[selected], confirmRelease) : InventoryArt.ItemInfo(selected);
                FishArt.Blit(c, src, 0, 0);
                info.Draw(c);
            }
            drawnVersion = Progress.Version;
            dirty = false;
        }
    }
}
