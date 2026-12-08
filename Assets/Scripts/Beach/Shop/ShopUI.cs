using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;

namespace Beach.UI
{
    /// <summary>
    /// Ông Tư bán cá ở cạnh bến gỗ.
    ///  - Trên đầu ông có dấu $ vàng phát sáng nhảy lên xuống.
    ///  - Đứng trước quầy: icon bán cá hiện trên đầu người chơi, bấm icon hoặc Space/E để mở.
    ///  - Ông chỉ thu mua cá: bấm từng con để chọn (chọn được nhiều), nút Bán xám khi chưa chọn, sáng khi đã chọn.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public class ShopUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool Near { get; private set; }

        [Header("File dữ liệu (mọi hệ thống khác đọc qua ô này)")]
        [Tooltip("Số liệu kinh tế: giá lao, phí mở Đảo Băng, giá thủy cung, tiền khởi đầu… (Assets/Data/EconomyData.asset).")]
        [SerializeField] Beach.Data.EconomyData economyData;
        public Beach.Data.EconomyData EconomyDb => economyData;

        // vị trí lấy từ prefab ông Tư trong scene (Interactable); chưa có trong scene (Đảo Băng) → giá trị mặc định
        static readonly Vector2 DefNpcPos = new Vector2(224, 255);
        static readonly Rect DefTalkZone = new Rect(200, 262, 50, 32);
        public static Vector2 NpcPos => Interactable.FootOr(SpotRole.Shop, DefNpcPos);
        public static Vector2 CounterPos => NpcPos + new Vector2(0, 13);
        public static Rect TalkZone => Interactable.ZoneOr(SpotRole.Shop, DefTalkZone);

        const int OrderBadge = 2500, OrderDim = 3300, OrderPanel = 3310, OrderToast = 3330;

        PlayerController player;
        Camera cam;
        ShopView view;             // bảng Canvas đặt trong scene (UI/View/ShopPanel)

        int page;
        readonly HashSet<int> picked = new HashSet<int>();
        bool dirty;
        int drawnVersion = -1;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false; Near = false;
            instance = this;

            if (Interactable.Get(SpotRole.Shop) == null)
            {
                Debug.LogError("[BienDao] Scene thiếu NPC Ông Tư (prefab Assets/Prefabs/NPC/OngTu hoặc OngTu_Ice, Interactable role = Shop) – tiệm bán cá bị tắt.");
                enabled = false; return;
            }

            view = ShopView.Instance;
            if (view == null)
            {
                Debug.LogError("[BienDao] Scene thiếu bảng ShopView (UI/View/ShopPanel trong prefab UI) – tiệm bán cá bị tắt.");
                enabled = false; return;
            }
            view.SlotClicked = ClickSlot;
            view.PrevClicked = () => ClickPage(-1);
            view.NextClicked = () => ClickPage(1);
            view.AllClicked = ClickAll;
            view.SellClicked = ClickSell;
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
            Near = !IsOpen && !FishingController.Busy && !InventoryUI.IsOpen && !UpgradeUI.IsOpen && !BoatShopUI.IsOpen && !FerryUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen && TalkZone.Contains(p);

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
            page = 0;
            picked.Clear();
            dirty = true;
            view.panel.Show();
        }

        void Close()
        {
            if (IsOpen) GameAudio.Play(Sfx.UiClose);
            IsOpen = false;
            player.Locked = false;
            picked.Clear();
            view.panel.Hide();
        }

        /// Xem thử từ ShopView (Play mode): mở bảng ngay, không cần đứng trước quầy.
        public static bool PreviewOpen()
        {
            if (instance == null || instance.player == null || IsOpen) return instance != null;
            instance.Open();
            return true;
        }

        float PanelCy => 6;

        static ShopUI instance;

        /// Hướng dẫn bán cá: chỗ bàn tay chỉ (px so với tâm màn hình) – chưa chọn con nào thì chỉ nút "Tất cả", đã chọn thì chỉ nút Bán.
        public static Vector2? TutorialPoint()
        {
            var s = instance;
            if (s == null || !IsOpen || Backpack.Fish.Count == 0) return null;
            var r = s.picked.Count == 0 ? ShopArt.AllRect : ShopArt.SellRect;
            return new Vector2(-InventoryArt.PanelW / 2f + r.x + r.width / 2f, s.PanelCy - ShopArt.ShopH / 2f + r.y + r.height / 2f);
        }

        void ClickPage(int d)
        {
            int pages = InventoryArt.Pages(Mathf.Max(Backpack.Fish.Count, 1));
            if (pages <= 1) return;
            page = Mathf.Clamp(page + d, 0, pages - 1);
            dirty = true;
        }

        void ClickSlot(int s)
        {
            var fish = Backpack.Fish;
            int i = page * InventoryArt.PerPage + s;
            if (i < fish.Count) { if (!picked.Remove(i)) picked.Add(i); dirty = true; }
        }

        void ClickAll()
        {
            var fish = Backpack.Fish;
            if (fish.Count == 0) return;
            if (picked.Count == fish.Count) picked.Clear();
            else for (int i = 0; i < fish.Count; i++) picked.Add(i);
            dirty = true;
        }

        void ClickSell() { if (picked.Count > 0) Sell(); }

        void Sell()
        {
            var fish = Backpack.Fish;
            int total = 0, n = 0;
            foreach (int i in picked)
                if (i < fish.Count) { total += FishData.Price(fish[i]); n++; }
            Backpack.RemoveMany(picked);
            picked.Clear();
            Progress.AddMoney(total);
            Quests.OnSell(n);
            GameAnalytics.OnSell(total, n);
            page = 0;
            ShowToast("+" + InventoryArt.Money(total) + " xu (" + n + " con)", new Color32(255, 214, 80, 255));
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
            if (Near) Beach.UI.HeadBadge.Show("shop");      // icon trên đầu người chơi = HeadBadge trong prefab Player
            if (IsOpen && (dirty || drawnVersion != Progress.Version)) Redraw();
        }

        void Redraw()
        {
            var fish = Backpack.Fish;
            picked.RemoveWhere(i => i >= fish.Count);
            page = Mathf.Clamp(page, 0, InventoryArt.Pages(Mathf.Max(fish.Count, 1)) - 1);
            view.Refresh(page, picked, fish, Backpack.Capacity);
            drawnVersion = Progress.Version;
            dirty = false;
        }
    }
}
