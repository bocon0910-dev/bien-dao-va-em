using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Chú Sáu bán thuyền trên sàn bến nhỏ bên trái (cạnh chỗ neo thuyền).
    ///  - Trên đầu có icon chiếc thuyền vàng nhảy lên xuống.
    ///  - Đứng trước mặt chú: icon mua thuyền hiện trên đầu người chơi → bấm hoặc Space/E để mở bảng.
    ///  - Bảng liệt kê 4 thuyền: mua (tự trang bị luôn), hoặc chọn dùng lại thuyền đã có. Thuyền buồm: xem 1 quảng cáo là được (giá 0).
    /// </summary>
    [DefaultExecutionOrder(-58)]
    public class BoatShopUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool Near { get; private set; }

        // góc trên bên phải sàn bến nhỏ – lấy từ prefab chú Sáu trong scene nếu có
        static readonly Vector2 DefSellerPos = new Vector2(114, 128);
        public static Vector2 SellerPos => Interactable.FootOr(SpotRole.BoatSeller, DefSellerPos);
        public static Rect TalkZone => Interactable.ZoneOr(SpotRole.BoatSeller, new Rect(DefSellerPos.x - 18, DefSellerPos.y - 5, 28, 21));   // đứng trước mặt / cạnh ông

        const int PanelH = 356, CardH = 76;
        /// Thuyền bày bán ở đảo này (4 thẻ): Đảo Dừa chèo / máy / tàu cá / buồm; Đảo Băng máy / tàu cá / tàu phá băng / buồm.
        static int[] Shown => Islands.IsIce ? new[] { 1, 2, 3, 4 } : new[] { 0, 1, 2, 4 };

        /// Hướng dẫn mua thuyền loại boat (px so với tâm màn hình): nút Mua của thẻ thuyền đó, hoặc nút Có của hộp thoại xác nhận.
        public static Vector2? TutorialPoint(int boat)
        {
            if (!IsOpen || Progress.OwnsBoat(boat) || BoatTypes.All[boat].AdUnlock || Progress.Money < BoatTypes.All[boat].Price) return null;
            if (ConfirmDialog.Asking) return ConfirmDialog.YesCenter;
            int slot = System.Array.IndexOf(Shown, boat);
            if (slot < 0) return null;
            var r = ButtonRect(slot);
            return new Vector2(-InventoryArt.PanelW / 2f + r.x + r.width / 2f, -PanelH / 2f + r.y + r.height / 2f);
        }
        static RectInt CardRect(int i) => new RectInt(6, 38 + i * (CardH + 2), InventoryArt.PanelW - 12, CardH);
        static RectInt ButtonRect(int i) { var r = CardRect(i); return new RectInt(r.x + r.width - 54, r.y + r.height - 19, 50, 16); }

        PlayerController player;
        Camera cam;
        BoatShopView view;      // bảng Canvas đặt trong scene (UI/View/BoatShop)
        bool viewOpen;
        int drawnVersion = -1;
        bool dirty;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false; Near = false;

            if (Interactable.Get(SpotRole.BoatSeller) == null)
            {
                Debug.LogError("[BienDao] Scene thiếu NPC Chú Sáu (prefab Assets/Prefabs/NPC/ChuSau, Interactable role = BoatSeller) – tiệm thuyền bị tắt.");
                enabled = false; return;
            }

            view = BoatShopView.Instance;
            viewOpen = false;
            if (view == null)
            {
                Debug.LogError("[BienDao] Scene thiếu bảng BoatShopView (UI/View/BoatShop trong prefab UI) – tiệm thuyền bị tắt.");
                enabled = false; return;
            }
            view.CloseClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Close(); };
            view.BoatClicked = i => { if (IsOpen && !ConfirmDialog.IsOpen) Press(i); };
            view.Hide();
        }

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
            Near = !IsOpen && !inBoat && !FishingController.Busy && !InventoryUI.IsOpen && !ShopUI.IsOpen && !UpgradeUI.IsOpen
                   && !FerryUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen && TalkZone.Contains(p);

            if (!IsOpen)
            {
                if (Near && !UiKit.Consumed && (action || (pointer && HitBadge(sp, p)))) Open();
            }
            else if (!ConfirmDialog.IsOpen)
            {
                UiKit.Consume();
                if (esc) Close();
            }
            UpdateVisuals(p);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Right;
            dirty = true;
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
        }

        void Press(int i)
        {
            var b = BoatTypes.All[i];
            if (Progress.EquippedBoat == i) return;
            if (Progress.OwnsBoat(i))
            {
                Progress.EquipBoat(i);
                ShowToast("Đã chọn " + b.Name, C(140, 220, 255));
            }
            else if (b.AdUnlock)
            {
                // thuyền mở bằng quảng cáo: xem xong → nhận luôn (giá 0), báo như lúc mua
                if (RewardedAds.Busy) return;
                RewardedAds.Show("boat_sail", ok =>
                {
                    if (ok && Progress.TryBuyBoat(i)) { GameAudio.Play(Sfx.Purchase); ShowToast("Đã nhận " + b.Name + "!", C(140, 240, 150)); }
                    else if (!ok) ShowToast("Chưa xem được quảng cáo", C(255, 130, 110));
                    dirty = true;
                });
            }
            else
            {
                bool can = Progress.Money >= b.Price;
                ConfirmDialog.Instance.Ask("Mua " + b.Name + "?", can ? InventoryArt.Money(b.Price) + " xu" : "Cần " + InventoryArt.Money(b.Price) + " xu – chưa đủ!", "Mua", can, () =>
                {
                    if (Progress.TryBuyBoat(i)) ShowToast("Đã mua " + b.Name + "!", C(140, 240, 150));
                });
            }
            dirty = true;
        }

        void ShowToast(string text, Color32 col) => view.Toast(text, col);

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        void UpdateVisuals(Vector2 p)
        {
            if (Near) Beach.UI.HeadBadge.Show("boatshop");      // icon trên đầu người chơi = HeadBadge trong prefab Player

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
            view.SetMoney(InventoryArt.Money(Progress.Money));
            var shown = Shown;
            for (int s = 0; s < shown.Length && s < view.cards.Length; s++)
            {
                int i = shown[s];
                var b = BoatTypes.All[i];
                bool owned = Progress.OwnsBoat(i);
                view.SetCard(s, new BoatShopView.CardData
                {
                    boat = i, name = b.Name, hp = (int)b.MaxHP, speed = (int)b.FastSpeed,
                    bonusPct = b.Bonus > 0 ? Mathf.RoundToInt(b.Bonus * 100) : 0,
                    reach = "Tới " + SeaZones.ReachMeters(b) + " m", price = InventoryArt.Money(b.Price),
                    owned = owned, equipped = Progress.EquippedBoat == i, broken = owned && Progress.BoatBroken(i),
                    canBuy = b.AdUnlock || Progress.Money >= b.Price, ad = b.AdUnlock
                });
            }
        }
    }
}
