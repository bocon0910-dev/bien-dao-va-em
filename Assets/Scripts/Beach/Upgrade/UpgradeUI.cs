using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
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
        UiKit.Surface panel;
        UpgradeView view;          // bảng Canvas đặt trong scene (UI/View/UpgradePanel); không có thì vẽ bảng cũ
        SpriteRenderer dim, badge, smith, mark, toast;
        Sprite badgeA, badgeB;
        Material badgeMat;      // giữ để dựng icon dự phòng muộn
        Sprite[] smithFrames;
        Light2D markLight;
        readonly Dictionary<string, Sprite> toastCache = new Dictionary<string, Sprite>();

        int tab;
        bool dirty;
        int drawnVersion = -1;
        float openT, toastT = 99f;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            badgeMat = unlit;
            player = p; cam = camera;
            IsOpen = false; Near = false;
            instance = this;

            // chú Ba đứng trong ô cửa: vẽ đè lên tường nhà + ánh đèn bên trong
            if (Interactable.Get(SpotRole.Upgrade) == null)      // TẠM cho Đảo Băng: vẽ NPC bằng code
            {
                smithFrames = Islands.IsIce ? BeachArt.IceSmith() : BeachArt.Smith();
                smith = UiKit.NewSr("ChuBa", transform, lit, BeachLayout.Order(BeachLayout.HutWallY) + 2);
                smith.enabled = true;
                smith.sprite = smithFrames[0];
                smith.transform.position = BeachLayout.ToWorld(SmithPos);

                mark = UiKit.NewSr("UpgradeMark", transform, unlit, OrderBadge - 1);
                mark.sprite = UpgradeArt.UpgradeMark();
                mark.enabled = true;
                var lgo = new GameObject("UpgradeMarkLight");
                lgo.transform.SetParent(transform, false);
                markLight = lgo.AddComponent<Light2D>();
                markLight.lightType = Light2D.LightType.Sprite;
                markLight.lightCookieSprite = BeachArt.LightCookie(16);
                markLight.color = new Color(0.5f, 1f, 0.65f);
                markLight.intensity = 0.6f;
            }

            view = UpgradeView.Instance;
            if (view != null)
            {
                view.TabClicked = i => { tab = i; dirty = true; };
                view.RodClicked = RodButton;
                view.BagClicked = BuyBag;
                view.HarpoonClicked = BuyHarpoon;
                view.StatClicked = BuyHarpoonStat;
                view.CloseClicked = () => { if (IsOpen) Close(); };
                view.panel.Hide();
                return;
            }
            panel = new UiKit.Surface("UpgradePanel", InventoryArt.PanelW, UpgradeArt.PanelH, cam.transform, unlit, OrderPanel);
            dim = UiKit.Dim(cam.transform, unlit, OrderDim);
            toast = UiKit.NewSr("UpgradeToast", cam.transform, unlit, OrderToast);
        }

        // =====================================================================
        // icon vẽ bằng code chỉ dựng khi chưa có PNG HeadBadge (lười: đường chính không tốn gì)
        void EnsureFallbackBadge()
        {
            if (badge != null) return;
            badgeA = UpgradeArt.SmithBadge(false);
            badgeB = UpgradeArt.SmithBadge(true);
            badge = UiKit.NewSr("SmithBadge", transform, badgeMat, OrderBadge);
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
            Near = !IsOpen && !FishingController.Busy && !InventoryUI.IsOpen && !ShopUI.IsOpen && !BoatShopUI.IsOpen && !FerryUI.IsOpen && !ConfirmDialog.IsOpen && !AlbumUI.IsOpen && TalkZone.Contains(p);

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
            tab = 0; openT = 0;
            dirty = true;
            if (view != null) view.panel.Show();
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
            if (view != null) view.panel.Hide();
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

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-InventoryArt.PanelW / 2f, PanelCy - UpgradeArt.PanelH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, InventoryArt.PanelW, UpgradeArt.PanelH))) { Close(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }
            for (int i = 0; i < 3; i++)
                if (UiKit.In(pp, InventoryArt.TabRect(i, 3, tab)))
                {
                    tab = i; dirty = true;
                    return;
                }

            if (tab == 0)
            {
                for (int row = 0; row < Progress.RodsPerIsland; row++)
                    if (UiKit.In(pp, UpgradeArt.RodBuyRect(row), 2)) { RodButton(Progress.IslandRod0 + row); return; }
            }
            else if (tab == 1)
            {
                if (UiKit.In(pp, UpgradeArt.BagBuyRect, 2)) BuyBag();
            }
            else if (!Progress.HasHarpoon)
            {
                if (UiKit.In(pp, UpgradeArt.BagBuyRect, 2)) BuyHarpoon();
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    if (UiKit.In(pp, UpgradeArt.StatBuyRect(i), 2)) { BuyHarpoonStat(i); return; }
            }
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

            if (smith != null)      // NPC vẽ bằng code (Đảo Băng); trong scene thì Animator của prefab lo
            {
                // chú Ba: thở + chớp mắt
                bool blink = Mathf.Repeat(time + 1.4f, 3.7f) < 0.13f;
                smith.sprite = blink ? smithFrames[2] : smithFrames[Mathf.FloorToInt(time / 0.8f) % 2];

                // mũi tên nâng cấp nhảy trên mép mái
                int[] hop = { 0, 1, 2, 3, 3, 2, 1, 0 };
                int h = hop[Mathf.FloorToInt(time * 8f + 3) % hop.Length];
                Vector2 mp = SmithPos + new Vector2(0, -17 - h);
                mark.transform.position = BeachLayout.ToWorld(mp);
                markLight.transform.position = BeachLayout.ToWorld(mp + new Vector2(0, -6));
                markLight.intensity = 0.5f + 0.15f * Mathf.Sin(time * 4f);
            }

            // icon trên đầu người chơi
            bool useFallback = Near && !Beach.UI.HeadBadge.Show("smith");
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
                if (IsOpen && (dirty || drawnVersion != Progress.Version))
                {
                    view.Refresh(tab);
                    drawnVersion = Progress.Version;
                    dirty = false;
                }
                return;
            }

            // bảng
            dim.enabled = IsOpen;
            panel.Sr.enabled = IsOpen;
            if (IsOpen)
            {
                if (dirty || drawnVersion != Progress.Version)
                {
                    panel.Draw(UpgradeArt.Panel(tab));
                    drawnVersion = Progress.Version;
                    dirty = false;
                }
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
                float y = PanelCy - UpgradeArt.PanelH / 2f - 4;          // đứng yên (chữ nhích từng pixel trông nhoè trên điện thoại)
                toast.transform.localPosition = new Vector3(0, BeachLayout.Snap(-y / BeachLayout.PPU), 10);
                float a = toastT > 1.2f ? 1f - (toastT - 1.2f) / 0.4f : 1f;
                toast.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
            }
        }
    }
}
