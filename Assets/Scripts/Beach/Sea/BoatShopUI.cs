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
    ///  - Bảng liệt kê 3 thuyền: mua (tự trang bị luôn), hoặc chọn dùng lại thuyền đã có.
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

        const int PanelH = 278, CardH = 76;
        /// Thuyền bày bán ở đảo này (3 thẻ): Đảo Dừa chèo / máy / tàu cá; Đảo Băng máy / tàu cá / tàu phá băng.
        static int[] Shown => Islands.IsIce ? new[] { 1, 2, 3 } : new[] { 0, 1, 2 };

        /// Hướng dẫn mua thuyền loại boat (px so với tâm màn hình): nút Mua của thẻ thuyền đó, hoặc nút Có của hộp thoại xác nhận.
        public static Vector2? TutorialPoint(int boat)
        {
            if (!IsOpen || Progress.OwnsBoat(boat) || Progress.Money < BoatTypes.All[boat].Price) return null;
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
        UiKit.Surface panel;
        SpriteRenderer dim, badge, npc, mark, toast;
        Sprite badgeA, badgeB;
        Material badgeMat;      // giữ để dựng icon dự phòng muộn
        Sprite[] npcFrames;
        PixelCanvas[] icons;
        BoatShopView view;      // bảng Canvas đặt trong scene (UI/View/BoatShop); không có thì vẽ bảng cũ
        bool viewOpen;
        readonly Dictionary<string, Sprite> toastCache = new Dictionary<string, Sprite>();
        int drawnVersion = -1;
        bool dirty;
        float openT, toastT = 99f;

        public void Build(PlayerController p, Camera camera, Material lit, Material unlit)
        {
            badgeMat = unlit;
            player = p; cam = camera;
            IsOpen = false; Near = false;

            if (Interactable.Get(SpotRole.BoatSeller) == null)      // TẠM cho Đảo Băng: vẽ NPC bằng code
            {
                npcFrames = BeachArt.BoatSeller();
                npc = UiKit.NewSr("ChuSau", transform, lit, BeachLayout.Order(SellerPos.y));
                npc.sprite = npcFrames[0]; npc.enabled = true;
                npc.transform.position = BeachLayout.ToWorld(SellerPos);
                BeachLayout.AddCircle(SellerPos.x, SellerPos.y - 1, 6);

                mark = UiKit.NewSr("BoatMark", transform, unlit, 2499);
                mark.sprite = BeachArt.BoatMark(); mark.enabled = true;
            }

            view = BoatShopView.Instance;
            viewOpen = false;
            if (view != null)
            {
                view.CloseClicked = () => { if (IsOpen && !ConfirmDialog.IsOpen) Close(); };
                view.BoatClicked = i => { if (IsOpen && !ConfirmDialog.IsOpen) Press(i); };
                view.Hide();
                return;
            }
            panel = new UiKit.Surface("BoatShopPanel", InventoryArt.PanelW, PanelH, cam.transform, unlit, 3310);
            dim = UiKit.Dim(cam.transform, unlit, 3300);
            toast = UiKit.NewSr("BoatShopToast", cam.transform, unlit, 3330);

            // hình minh hoạ từng thuyền (cắt sát)
            icons = new PixelCanvas[BoatTypes.All.Length];
            foreach (int i in Shown)
                icons[i] = Crop(i == 0 ? BeachArt.BoatCanvas(0f, 3) : BeachArt.MotorBoat(i, 0f, 0));
        }

        static PixelCanvas Crop(PixelCanvas c)
        {
            int x0 = c.W, y0 = c.H, x1 = 0, y1 = 0;
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (c.Opaque(x, y)) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
            var r = new PixelCanvas(x1 - x0 + 1, y1 - y0 + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) r.Set(x - x0, y - y0, c.Get(x, y));
            return r;
        }

        // icon vẽ bằng code chỉ dựng khi chưa có PNG HeadBadge (lười: đường chính không tốn gì)
        void EnsureFallbackBadge()
        {
            if (badge != null) return;
            badgeA = BeachArt.BoatShopBadge(false);
            badgeB = BeachArt.BoatShopBadge(true);
            badge = UiKit.NewSr("BoatShopBadge", transform, badgeMat, 2500);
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
                else if (pointer && view == null) Tap(sp);
            }
            UpdateVisuals(p);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            player.Facing = BeachArt.Facing.Right;
            openT = 0;
            dirty = true;
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
        }

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-InventoryArt.PanelW / 2f, -PanelH / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, InventoryArt.PanelW, PanelH))) { Close(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }
            for (int i = 0; i < Shown.Length; i++)
                if (UiKit.In(pp, ButtonRect(i), 2)) { Press(Shown[i]); return; }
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
                bool blink = Mathf.Repeat(time + 0.7f, 3.1f) < 0.13f;
                npc.sprite = blink ? npcFrames[2] : npcFrames[Mathf.FloorToInt(time / 0.75f) % 2];

                int[] hop = { 0, 1, 2, 3, 3, 2, 1, 0 };
                mark.transform.position = BeachLayout.ToWorld(SellerPos + new Vector2(0, -26 - hop[Mathf.FloorToInt(time * 8f + 5) % hop.Length]));
            }

            bool useFallback = Near && !Beach.UI.HeadBadge.Show("boatshop");
            if (useFallback) EnsureFallbackBadge();
            if (badge != null) badge.enabled = useFallback;
            if (useFallback)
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
                    panel.Draw(DrawPanel());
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
                    canBuy = Progress.Money >= b.Price
                });
            }
        }

        PixelCanvas DrawPanel()
        {
            var c = new PixelCanvas(InventoryArt.PanelW, PanelH);
            InventoryArt.Window(c, C(80, 140, 220));
            InventoryArt.Header(c, "Chú Sáu", null, false);
            BeachArt.BoatMarkInto(c, 4, 2);
            string m = InventoryArt.Money(Progress.Money);
            int mx = InventoryArt.CloseRect.x - 6 - PixelFont.Measure(m);
            InventoryArt.Coin(c, mx - 10, 4);
            PixelFont.DrawShadowed(c, m, mx, 3, InventoryArt.Gold, InventoryArt.Shadow);
            c.Rect(6, 19, InventoryArt.PanelW - 12, 15, InventoryArt.TabOn);
            string hint = "Thuyền xịn đi xa hơn";
            PixelFont.DrawShadowed(c, hint, (InventoryArt.PanelW - PixelFont.Measure(hint)) / 2, 20, InventoryArt.TextMain, InventoryArt.Shadow);

            var shown = Shown;
            for (int s = 0; s < shown.Length; s++) Card(c, s, shown[s]);
            return c;
        }

        void Card(PixelCanvas c, int slot, int i)
        {
            var b = BoatTypes.All[i];
            var r = CardRect(slot);
            bool owned = Progress.OwnsBoat(i), equipped = Progress.EquippedBoat == i, broken = owned && Progress.BoatBroken(i);
            Color32 border = equipped ? C(120, 236, 140) : owned ? C(110, 140, 200) : C(52, 64, 108);
            c.Rect(r.x, r.y, r.width, r.height, border);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, C(28, 34, 62));

            // hình thuyền
            var box = new RectInt(r.x + 3, r.y + 14, 58, 38);
            c.Rect(box.x, box.y, box.width, box.height, C(20, 46, 76));
            for (int x = box.x; x < box.x + box.width; x += 3) c.Set(x, box.y + box.height - 6 + (x / 3) % 2, C(46, 96, 140));
            var ic = icons[i];
            int ix = box.x + (box.width - ic.W) / 2, iy = box.y + (box.height - ic.H) / 2;
            for (int y = 0; y < ic.H; y++)
                for (int x = 0; x < ic.W; x++)
                {
                    int px = ix + x, py = iy + y;
                    if (px < box.x || py < box.y || px >= box.x + box.width || py >= box.y + box.height) continue;
                    var col = ic.Get(x, y);
                    if (col.a > 0) c.Set(px, py, col);
                }

            // thông số
            int tx = r.x + 65;
            PixelFont.DrawShadowed(c, b.Name, r.x + 4, r.y + 2, InventoryArt.TextMain, InventoryArt.Shadow);
            if (broken) PixelFont.DrawShadowed(c, "Hỏng", r.x + r.width - 4 - PixelFont.Measure("Hỏng"), r.y + 2, C(255, 120, 100), InventoryArt.Shadow);
            InventoryArt.Field(c, "Máu", ((int)b.MaxHP).ToString(), tx, r.y + 15);
            InventoryArt.Field(c, "Tốc độ", ((int)b.FastSpeed).ToString(), tx, r.y + 27);
            if (b.Bonus > 0) PixelFont.DrawShadowed(c, "Câu +" + Mathf.RoundToInt(b.Bonus * 100) + "%", tx, r.y + 39, InventoryArt.Gold, InventoryArt.Shadow);
            else PixelFont.DrawShadowed(c, "Khởi đầu", tx, r.y + 39, InventoryArt.TextDim, InventoryArt.Shadow);

            string reach = "Tới " + SeaZones.ReachMeters(b) + " m";
            PixelFont.DrawShadowed(c, reach, r.x + 4, r.y + r.height - 16, C(150, 210, 240), InventoryArt.Shadow);

            var btn = ButtonRect(slot);
            if (equipped)
            {
                PixelFont.DrawShadowed(c, "Đang dùng", btn.x + btn.width - PixelFont.Measure("Đang dùng"), btn.y + 1 - PixelFont.Above + 3, C(120, 236, 140), InventoryArt.Shadow);
            }
            else if (owned)
            {
                InventoryArt.Button(c, btn, C(60, 100, 170), "Dùng", InventoryArt.TextMain);
            }
            else
            {
                bool can = Progress.Money >= b.Price;
                Color32 bc = can ? C(62, 150, 84) : C(70, 74, 92);
                InventoryArt.Button(c, btn, bc, "", InventoryArt.TextMain);
                string p = InventoryArt.Money(b.Price);
                int w = PixelFont.Measure(p) + 10;
                int x = btn.x + (btn.width - w) / 2;
                InventoryArt.Coin(c, x, btn.y + 4);
                PixelFont.DrawShadowed(c, p, x + 10, btn.y + 5 - PixelFont.Above, can ? InventoryArt.TextMain : C(150, 154, 170), Mul(bc, 0.45f));
            }
        }
    }
}
