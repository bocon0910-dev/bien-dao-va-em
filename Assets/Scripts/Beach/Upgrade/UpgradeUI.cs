using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// <summary>
    /// Chú Ba – thợ cần câu trong nhà bè.
    ///  - Đứng trên hiên trước ô cửa quầy: icon nâng cấp hiện trên đầu người chơi, bấm icon hoặc Space/E để mở.
    ///  - Mục CẦN CÂU: 4 chiếc cần (cành cây → cần vàng) – mua, hoặc chọn dùng chiếc đã có.
    ///  - Mục BALO: nâng sức chứa balo.
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public class UpgradeUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool Near { get; private set; }

        /// Vùng hiên ngay trước quầy (chừa mép hiên phía ngoài để còn đứng câu).
        static readonly Rect DefTalkZone = new Rect(206, 126, 38, 12);
        public static Rect TalkZone => Interactable.ZoneOr(SpotRole.Upgrade, DefTalkZone);
        /// Chân chú Ba (lấy từ prefab trong scene nếu có).
        public static Vector2 SmithPos => Interactable.FootOr(SpotRole.Upgrade, BeachLayout.SmithPos);

        const int OrderBadge = 2500, OrderDim = 3300, OrderPanel = 3310, OrderToast = 3330;

        PlayerController player;
        Camera cam;
        UpgradeView view;          // bảng Canvas đặt trong scene (UI/View/UpgradePanel)

        int tab;
        bool dirty;
        int drawnVersion = -1;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false; Near = false;
            instance = this;

            if (Interactable.Get(SpotRole.Upgrade) == null)
            {
                Debug.LogError("[BienDao] Scene thiếu NPC Chú Ba (prefab Assets/Prefabs/NPC/ChuBa hoặc ChuBa_Ice, Interactable role = Upgrade) – tiệm nâng cấp bị tắt.");
                enabled = false; return;
            }

            view = UpgradeView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Scene thiếu bảng UpgradeView (UI/View/UpgradePanel trong prefab UI) – tiệm nâng cấp bị tắt.");
                enabled = false; return;
            }
            view.TabClicked = i => { tab = i; dirty = true; };
            view.RodClicked = RodButton;
            view.BagClicked = BuyBag;
            view.HarpoonClicked = BuyHarpoon;
            view.StatClicked = BuyHarpoonStat;
            view.CloseClicked = () => { if (IsOpen) Close(); };
            view.panel.Hide();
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
            Near = !IsOpen && !FishingController.Busy && !InventoryUI.IsOpen && !ShopUI.IsOpen && !BoatShopUI.IsOpen && !FerryUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen && TalkZone.Contains(p);

            if (!IsOpen)
            {
                if (Near && !UiKit.Consumed && (action || (pointer && HitBadge(sp, p)))) Open();
            }
            else
            {
                UiKit.Consume();
                if (esc) Close();
            }
            UpdateVisuals(p);
        }

        void Open()
        {
            if (!IsOpen) GameAudio.Play(Sfx.UiOpen);
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Up;
            tab = 0;
            dirty = true;
            view.panel.Show();
        }

        void Close()
        {
            if (IsOpen) GameAudio.Play(Sfx.UiClose);
            IsOpen = false;
            player.Locked = false;
            view.panel.Hide();
        }

        /// Xem thử từ UpgradeView (Play mode): mở bảng ngay ở thẻ tab, không cần đứng trước quầy.
        public static bool PreviewOpen(int tab)
        {
            if (instance == null) return false;
            if (instance.player == null) return true;
            if (!IsOpen) instance.Open();
            instance.tab = tab; instance.dirty = true;
            return true;
        }

        const float PanelCy = 0;

        static UpgradeUI instance;

        static Vector2 PanelPx(RectInt r) =>
            new Vector2(-InventoryArt.PanelW / 2f + r.x + r.width / 2f, PanelCy - UpgradeArt.PanelH / 2f + r.y + r.height / 2f);

        /// Hướng dẫn (px so với tâm màn hình): harpoon = false → nút mua chiếc cần rẻ nhất chưa có (đủ xu) ở thẻ "Cần";
        /// true → thẻ "Lao" rồi nút mua lao. Không đủ xu thì null.
        public static Vector2? TutorialPoint(bool harpoon)
        {
            var u = instance;
            if (u == null || !IsOpen) return null;
            if (harpoon)
            {
                if (Progress.HasHarpoon || Progress.Money < Progress.HarpoonPrice) return null;
                return u.tab != 2 ? PanelPx(InventoryArt.TabRect(2, 3, u.tab)) : PanelPx(UpgradeArt.BagBuyRect);
            }
            int best = Progress.CheapestRodToBuy;
            if (best < 0 || Progress.Rods[best].Price > Progress.Money) return null;
            return u.tab != 0 ? PanelPx(InventoryArt.TabRect(0, 3, u.tab)) : PanelPx(UpgradeArt.RodBuyRect(best - Progress.IslandRod0));
        }

        void BuyHarpoon()
        {
            if (Progress.TryBuyHarpoon()) ShowToast("Đã mua lao móc! Ra khơi săn cá mập", new Color32(140, 240, 150, 255));
            else ShowToast("Không đủ xu!", new Color32(255, 130, 110, 255));
            dirty = true;
        }

        void BuyHarpoonStat(int i)
        {
            if (Progress.HarpoonStat(i) >= Progress.MaxStat) return;
            if (Progress.TryBuyHarpoonStat(i))
                ShowToast(Progress.HarpoonStatNames[i] + " lên cấp " + Progress.HarpoonStat(i) + "!", new Color32(140, 240, 150, 255));
            else ShowToast("Không đủ xu!", new Color32(255, 130, 110, 255));
            dirty = true;
        }

        void RodButton(int i)
        {
            if (Progress.EquippedRod == i) return;
            if (Progress.OwnsRod(i))
            {
                Progress.EquipRod(i);
                ShowToast("Đang dùng " + Progress.Rods[i].Name, new Color32(140, 240, 150, 255));
            }
            else if (Progress.Rods[i].AdUnlock)
            {
                // cần mở bằng quảng cáo: xem xong mới nhận, không trừ xu (tiếng mua phát tay vì tiền không đổi)
                // báo ngay khi bấm (tải quảng cáo có thể mất vài giây) – bấm lại lúc đang tải cũng báo, không im lặng
                ShowToast("Đang tải quảng cáo...", new Color32(140, 220, 255, 255));
                if (RewardedAds.Busy) return;
                RewardedAds.Show("rod_" + i, ok =>
                {
                    if (ok && Progress.GrantAdRod(i))
                    {
                        GameAudio.Play(Sfx.Purchase);
                        ShowToast("Đã nhận " + Progress.Rods[i].Name + "!", new Color32(140, 240, 150, 255));
                    }
                    else if (!ok) ShowToast("Chưa xem được quảng cáo", new Color32(255, 130, 110, 255));
                    dirty = true;
                });
                return;
            }
            else if (Progress.TryBuyRod(i)) ShowToast("Đã mua " + Progress.Rods[i].Name + "!", new Color32(140, 240, 150, 255));
            else ShowToast("Không đủ xu!", new Color32(255, 130, 110, 255));
            dirty = true;
        }

        void BuyBag()
        {
            if (Progress.BagTier >= Progress.Bags.Length - 1) return;
            if (Progress.TryBuyBag()) ShowToast("Đã mua " + Progress.Bag.Name + "!", new Color32(140, 240, 150, 255));
            else ShowToast("Không đủ xu!", new Color32(255, 130, 110, 255));
            dirty = true;
        }

        void ShowToast(string text, Color32 col) => view.toast.Show(text, col);

        bool HitBadge(Vector2 sp, Vector2 playerMap)
        {
            Vector2 c = UiKit.MapToScreenPx(cam, playerMap) + new Vector2(0, -36);
            return Mathf.Abs(sp.x - c.x) <= 13 && Mathf.Abs(sp.y - c.y) <= 14;
        }

        // =====================================================================
        void UpdateVisuals(Vector2 p)
        {
            if (Near) Beach.UI.HeadBadge.Show("smith");      // icon trên đầu người chơi = HeadBadge trong prefab Player
            if (IsOpen && (dirty || drawnVersion != Progress.Version))
            {
                view.Refresh(tab);
                drawnVersion = Progress.Version;
                dirty = false;
            }
        }
    }
}
