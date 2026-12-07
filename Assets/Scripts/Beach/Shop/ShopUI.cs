using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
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

        // vị trí lấy từ prefab ông Tư trong scene (Interactable); chưa có trong scene (Đảo Băng) → giá trị mặc định
        static readonly Vector2 DefNpcPos = new Vector2(224, 255);
        static readonly Rect DefTalkZone = new Rect(200, 262, 50, 32);
        public static Vector2 NpcPos => Interactable.FootOr(SpotRole.Shop, DefNpcPos);
        public static Vector2 CounterPos => NpcPos + new Vector2(0, 13);
        public static Rect TalkZone => Interactable.ZoneOr(SpotRole.Shop, DefTalkZone);

        const int OrderBadge = 2500, OrderDim = 3300, OrderPanel = 3310, OrderToast = 3330;

        PlayerController player;
        Camera cam;
        UiKit.Surface panel;
        ShopView view;             // bảng Canvas đặt trong scene (UI/View/ShopPanel); không có thì vẽ bảng cũ
        SpriteRenderer dim, badge, npc, dollar, toast;
        Sprite badgeA, badgeB;
        Material badgeMat;      // giữ để dựng icon dự phòng muộn
        Sprite[] npcFrames;
        Light2D dollarLight;
        readonly Dictionary<string, Sprite> toastCache = new Dictionary<string, Sprite>();

        int page;
        readonly HashSet<int> picked = new HashSet<int>();
        bool dirty;
        int drawnVersion = -1;
        float openT, toastT = 99f;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            player = p; cam = camera; badgeMat = unlit;
            IsOpen = false; Near = false;
            instance = this;

            if (Interactable.Get(SpotRole.Shop) == null)      // TẠM cho Đảo Băng (chưa có scene riêng): vẽ NPC bằng code
            {
                npcFrames = Islands.IsIce ? BeachArt.IceMerchant() : ShopArt.Merchant();
                npc = UiKit.NewSr("OngTu", transform, lit, BeachLayout.Order(NpcPos.y));
                npc.enabled = true;
                npc.sprite = npcFrames[0];
                npc.transform.position = BeachLayout.ToWorld(NpcPos);

                dollar = UiKit.NewSr("DollarMark", transform, unlit, OrderBadge - 1);
                dollar.sprite = ShopArt.DollarMark();
                dollar.enabled = true;
                var lgo = new GameObject("DollarLight");
                lgo.transform.SetParent(transform, false);
                dollarLight = lgo.AddComponent<Light2D>();
                dollarLight.lightType = Light2D.LightType.Sprite;
                dollarLight.lightCookieSprite = BeachArt.LightCookie(18);
                dollarLight.color = new Color(1f, 0.82f, 0.3f);
                dollarLight.intensity = 0.8f;
            }

            view = ShopView.Instance;
            if (view != null)
            {
                view.SlotClicked = ClickSlot;
                view.PrevClicked = () => ClickPage(-1);
                view.NextClicked = () => ClickPage(1);
                view.AllClicked = ClickAll;
                view.SellClicked = ClickSell;
                view.CloseClicked = () => { if (IsOpen) Close(); };
                view.panel.Hide();
                return;
            }
            panel = new UiKit.Surface("ShopPanel", InventoryArt.PanelW, ShopArt.ShopH, cam.transform, unlit, OrderPanel);
            dim = UiKit.Dim(cam.transform, unlit, OrderDim);
            toast = UiKit.NewSr("ShopToast", cam.transform, unlit, OrderToast);
        }

        // icon vẽ bằng code chỉ dựng khi chưa có PNG HeadBadge (lười: đường chính không tốn gì)
        void EnsureFallbackBadge()
        {
            if (badge != null) return;
            badgeA = ShopArt.ShopBadge(false);
            badgeB = ShopArt.ShopBadge(true);
            badge = UiKit.NewSr("ShopBadge", transform, badgeMat, OrderBadge);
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
                else if (pointer && view == null) Tap(sp);
            }
            UpdateVisuals(p);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Up;
            page = 0; openT = 0;
            picked.Clear();
            dirty = true;
            if (view != null) view.panel.Show();
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
            picked.Clear();
            if (view != null) view.panel.Hide();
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

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-InventoryArt.PanelW / 2f, PanelCy - ShopArt.ShopH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, InventoryArt.PanelW, ShopArt.ShopH))) { Close(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }

            // chọn cá (bấm lần nữa để bỏ chọn), chọn tất cả, bán
            var fish = Backpack.Fish;
            int pages = InventoryArt.Pages(Mathf.Max(fish.Count, 1));
            if (pages > 1 && UiKit.In(pp, InventoryArt.PrevRect, 2)) { ClickPage(-1); return; }
            if (pages > 1 && UiKit.In(pp, InventoryArt.NextRect, 2)) { ClickPage(1); return; }
            for (int s = 0; s < InventoryArt.PerPage; s++)
                if (UiKit.In(pp, InventoryArt.SlotRect(s), 1)) { ClickSlot(s); return; }
            if (UiKit.In(pp, ShopArt.AllRect, 2)) { ClickAll(); return; }
            if (UiKit.In(pp, ShopArt.SellRect, 2)) ClickSell();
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
            page = 0;
            ShowToast("+" + InventoryArt.Money(total) + " xu (" + n + " con)", new Color32(255, 214, 80, 255));
            dirty = true;
        }

        void ShowToast(string text, Color32 col)
        {
            if (view != null) { view.toast.Show(text, col); return; }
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

        // =====================================================================
        void UpdateVisuals(Vector2 p)
        {
            float time = Time.time;

            if (npc != null)        // NPC vẽ bằng code (Đảo Băng); trong scene thì Animator của prefab lo
            {
                // ông Tư: thở + chớp mắt
                bool blink = Mathf.Repeat(time, 3.3f) < 0.13f;
                npc.sprite = blink ? npcFrames[2] : npcFrames[Mathf.FloorToInt(time / 0.7f) % 2];

                // dấu $ nhảy lên xuống
                int[] hop = { 0, 1, 2, 3, 3, 2, 1, 0 };
                int h = hop[Mathf.FloorToInt(time * 8f) % hop.Length];
                Vector2 dp = NpcPos + new Vector2(0, -25 - h);
                dollar.transform.position = BeachLayout.ToWorld(dp);
                dollarLight.transform.position = BeachLayout.ToWorld(dp + new Vector2(0, -6));
                dollarLight.intensity = 0.65f + 0.2f * Mathf.Sin(time * 4f);
            }

            // icon trên đầu người chơi
            bool useFallback = Near && !Beach.UI.HeadBadge.Show("shop");
            if (useFallback) EnsureFallbackBadge();
            if (badge != null) badge.enabled = useFallback;
            if (useFallback)
            {
                int bob = Mathf.FloorToInt(time * 2.5f) % 2;
                badge.sprite = Mathf.FloorToInt(time * 2f) % 2 == 0 ? badgeA : badgeB;
                badge.transform.position = BeachLayout.ToWorld(p + new Vector2(0, -25 - bob));
            }

            if (view != null)       // bảng + thông báo nằm trên Canvas: chỉ cần cập nhật nội dung
            {
                if (IsOpen && (dirty || drawnVersion != Progress.Version)) Redraw();
                return;
            }

            // bảng
            dim.enabled = IsOpen;
            panel.Sr.enabled = IsOpen;
            if (IsOpen)
            {
                if (dirty || drawnVersion != Progress.Version) Redraw();
                openT += Time.deltaTime;
                float k = Mathf.Clamp01(openT / 0.12f);
                panel.Place(0, PanelCy + Mathf.Round((1 - k) * (1 - k) * 10f));
                dim.color = new Color(1, 1, 1, 0.6f * k);
            }

            // thông báo nổi phía trên bảng
            toastT += Time.deltaTime;
            toast.enabled = toastT < 1.6f;
            if (toast.enabled)
            {
                float y = PanelCy - ShopArt.ShopH / 2f - 4;          // đứng yên (chữ nhích từng pixel trông nhoè trên điện thoại)
                toast.transform.localPosition = new Vector3(0, BeachLayout.Snap(-y / BeachLayout.PPU), 10);
                float a = toastT > 1.2f ? 1f - (toastT - 1.2f) / 0.4f : 1f;
                toast.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }
        }

        void Redraw()
        {
            var fish = Backpack.Fish;
            picked.RemoveWhere(i => i >= fish.Count);
            page = Mathf.Clamp(page, 0, InventoryArt.Pages(Mathf.Max(fish.Count, 1)) - 1);
            if (view != null) view.Refresh(page, picked, fish, Backpack.Capacity);
            else panel.Draw(ShopArt.SellPanel(page, picked, fish, Backpack.Capacity));
            drawnVersion = Progress.Version;
            dirty = false;
        }
    }
}
