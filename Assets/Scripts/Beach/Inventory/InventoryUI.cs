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

        public const float ChestRange = 22f;

        PlayerController player;
        Camera cam;

        InventoryView view;        // bảng Canvas đặt trong scene (UI/View/Inventory)
        int tab, page, selected = -1;
        bool confirmRelease, dirty;
        int drawnVersion = -1;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false;
            NearChest = false;

            view = InventoryView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Thiếu InventoryView: kéo prefab Assets/Prefabs/Shared/UI.prefab (UI/View/Inventory) vào scene. Balo bị tắt.");
                enabled = false;
                return;
            }
            WireView();
            view.Hide();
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
                bool open = toggle || openRequested == Time.frameCount || (NearChest && (action || (pointer && HitBadge(sp, p))));
                if (open && !blocked) Open();
            }
            else
            {
                UiKit.Consume();
                if (toggle) Close();
                else if (esc) { if (selected >= 0) Select(-1); else Close(); }
            }

            UpdateVisuals();
        }

        void Open()
        {
            if (!IsOpen) GameAudio.Play(Sfx.UiOpen);
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            tab = 0;
            page = 0;
            Select(-1);
        }

        void Close()
        {
            if (IsOpen) GameAudio.Play(Sfx.UiClose);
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

        /// Nút balo trên Canvas (HudView) bấm → mở balo ở khung hình này.
        static int openRequested = -1;
        public static void RequestOpen() => openRequested = Time.frameCount;
        /// Nút balo đang mờ (bận câu cá / đang mở bảng khác).
        public static bool HudBusy { get; private set; }

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        void UpdateVisuals()
        {
            // HUD: trạng thái mờ nút balo (HudView đọc HudBusy)
            HudBusy = FishingController.Busy || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || AlbumUI.IsOpen;

            // icon balo trên đầu khi đứng cạnh hòm
            if (NearChest) HeadBadge.Show("bag" + Progress.BagTier);

            // bảng balo
            if (IsOpen != view.panel.Shown) { if (IsOpen) view.Show(); else view.Hide(); }
            if (IsOpen && (dirty || drawnVersion != Progress.Version)) Redraw();
        }

        void Redraw()
        {
            int pages = InventoryArt.Pages(Backpack.Capacity);
            page = Mathf.Clamp(page, 0, pages - 1);
            int count = tab == 0 ? Backpack.Fish.Count : 2;
            if (selected >= count) { selected = -1; confirmRelease = false; }
            view.Render(tab, page, selected, confirmRelease, Backpack.Fish, Backpack.Capacity);
            drawnVersion = Progress.Version;
            dirty = false;
        }
    }
}
