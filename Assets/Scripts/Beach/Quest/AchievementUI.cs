using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Thành tựu + kim cương:
    ///  - Nút cúp ngay TRÊN nút balo (cột phải); chấm đỏ khi có thưởng chờ nhận.
    ///  - Ô kim cương ngay DƯỚI ô xu (góc trên trái).
    ///  - Bảng "Thành tựu": 3 dòng (Nhà sưu tầm / Bậc thầy câu cá / Thợ săn thủy quái), mỗi dòng: bậc hiện tại,
    ///    thanh tiến độ, nút "Nhận +N kim cương" (sáng khi đủ mốc). Nhận xong mở bậc kế tiếp.
    /// Bảng đang mở: chặn input các hệ thống khác qua ConfirmDialog.ExternalModal.
    /// </summary>
    [DefaultExecutionOrder(-85)]
    public class AchievementUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static AchievementUI instance;
        /// Mở bảng (nút cúp / xem thử) nếu lúc này được phép.
        public static void RequestOpen() { if (instance != null) instance.TryOpen(); }

        const int W = InventoryArt.PanelW, RowH = 50, RowsTop = 22, H = RowsTop + Achievements.Tracks * (RowH + 2) + 4;
        const int BtnW = 58, BtnH = 16;
        const int OrderHud = 3150, OrderDim = 3300, OrderPanel = 3310, OrderToast = 3330;
        static readonly Color32 DiaCol = C(140, 226, 255);

        PlayerController player;
        Camera cam;
        AchievementView view;      // nút cúp / ô kim cương / bảng trên Canvas (UI/View/Achievements); không có thì vẽ bằng code cũ
        UiKit.Surface trophy, diamonds, panel;
        SpriteRenderer dim, toast;
        PixelCanvas trophyArt, diaIcon9, diaIcon11;
        PixelCanvas[] icons;
        int drawnAlert = -1, drawnDiamonds = -1, drawnPanel = -1;
        float openT, toastT = 99f;
        readonly System.Collections.Generic.Dictionary<string, Sprite> toastCache = new System.Collections.Generic.Dictionary<string, Sprite>();

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false;
            instance = this;
            view = AchievementView.Instance;
            if (view != null)
            {
                view.panel.Hide();
                view.TrophyClicked = TryOpen;
                view.CloseClicked = Close;
                view.ClaimClicked = Claim;
                return;
            }
            trophyArt = AquariumArt.TrophyButton();
            diaIcon9 = AquariumArt.Diamond(9);
            diaIcon11 = AquariumArt.Diamond(11);
            icons = new PixelCanvas[Achievements.Tracks];
            for (int i = 0; i < icons.Length; i++) icons[i] = AquariumArt.AchievementIcon(i);

            trophy = new UiKit.Surface("TrophyButton", AquariumArt.ButtonW, AquariumArt.ButtonH, cam.transform, unlit, OrderHud);
            trophy.Sr.enabled = true;
            diamonds = new UiKit.Surface("DiamondHud", InventoryArt.MoneyW, InventoryArt.MoneyH, cam.transform, unlit, OrderHud);
            diamonds.Sr.enabled = true;
            panel = new UiKit.Surface("AchievementPanel", W, H, cam.transform, unlit, OrderPanel);
            dim = UiKit.Dim(cam.transform, unlit, OrderDim);
            toast = UiKit.NewSr("AchievementToast", cam.transform, unlit, OrderToast);
        }

        void OnDestroy()
        {
            if (IsOpen) ConfirmDialog.ExternalModal = false;
            IsOpen = false;
            if (instance == this) instance = null;
            if (view != null) { view.TrophyClicked = null; view.CloseClicked = null; view.ClaimClicked = null; }
        }

        static bool Blocked => FishingController.Busy || OthersOpen || Islands.Travelling || !BeachGame.Continued;

        void TryOpen() { if (!IsOpen && !Blocked) Open(); }

        Vector2 TrophyCenter => new Vector2(BeachLayout.RefW / 2f - 4 - InventoryArt.HudW / 2f,
                                            UiKit.SideColTop(cam) - UiKit.AlbumGap - AquariumArt.ButtonH / 2f);
        Vector2 DiamondCenter => new Vector2(-BeachLayout.RefW / 2f + 4 + InventoryArt.MoneyW / 2f,
                                             UiKit.HudTop(cam) + InventoryArt.MoneyH + 2 + InventoryArt.MoneyH / 2f);
        const float PanelCy = -6f;

        static bool OthersOpen => InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                                  || ConfirmDialog.IsOpen || AlbumUI.IsOpen || SettingsUI.IsOpen || AquariumUI.EditOpen;

        void Update()
        {
            if (cam == null) return;
            var kb = Keyboard.current;
            if (view != null)
            {
                if (!IsOpen)
                {
                    if (kb != null && kb.tKey.wasPressedThisFrame) TryOpen();
                }
                else
                {
                    UiKit.Consume();                                        // bảng đang mở: mọi cú chạm thuộc về bảng
                    if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
                }
                UpdateView();
                return;
            }
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;

            if (!IsOpen)
            {
                bool blocked = FishingController.Busy || OthersOpen || Islands.Travelling || !BeachGame.Continued;
                Vector2 tc = TrophyCenter;
                bool hit = pointer && Mathf.Abs(sp.x - tc.x) <= AquariumArt.ButtonW / 2f + 2 && Mathf.Abs(sp.y - tc.y) <= AquariumArt.ButtonH / 2f + 2;
                if (hit) UiKit.Consume();                                   // chạm trúng nút: không thành lệnh đi
                bool key = kb != null && kb.tKey.wasPressedThisFrame;
                if ((hit || key) && !blocked) Open();
            }
            else
            {
                UiKit.Consume();                                            // bảng đang mở: mọi cú chạm thuộc về bảng
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
                else if (pointer) Tap(sp);
            }

            DrawHud();
            UpdatePanel();
        }

        void Open()
        {
            IsOpen = true;
            openT = 0f;
            drawnPanel = -1;
            ConfirmDialog.ExternalModal = true;
            if (view != null) { RefreshView(); view.panel.Show(); }
            UiKit.Consume();
        }

        void Close()
        {
            IsOpen = false;
            ConfirmDialog.ExternalModal = false;
            if (view != null) view.panel.Hide();
        }

        // =====================================================================
        //  BẢN CANVAS (AchievementView)
        // =====================================================================
        void UpdateView()
        {
            view.SetAlert(Achievements.AnyClaimable);
            view.SetTrophyBusy((FishingController.Busy || OthersOpen) && !IsOpen);
            if (Progress.Diamonds != drawnDiamonds)
            {
                view.SetDiamonds(InventoryArt.Money(Progress.Diamonds));
                drawnDiamonds = Progress.Diamonds;
            }
            if (IsOpen && Progress.Version != drawnPanel) RefreshView();
        }

        /// Nạp nội dung 3 dòng thành tựu vào bảng Canvas.
        void RefreshView()
        {
            drawnPanel = Progress.Version;
            for (int i = 0; i < Achievements.Tracks; i++)
            {
                bool done = Achievements.Finished(i), can = Achievements.CanClaim(i);
                int val = Achievements.Value(i), target = Achievements.Target(i);
                string title = done ? Achievements.Names[i] + " IV" : Achievements.Title(i);
                string prog = done ? "Hoàn thành!" : Mathf.Min(val, target) + "/" + target + " " + Achievements.Units[i];
                view.SetRow(i, title, done, can, Mathf.Clamp01(val / (float)target), prog, "Nhận " + Achievements.Reward(i));
            }
        }

        void Claim(int i)
        {
            if (!IsOpen) return;
            string name = Achievements.Title(i);
            int got = Achievements.Claim(i);
            if (got > 0) view.ShowToast("+" + got + " kim cương · " + name, true);
            else if (!Achievements.Finished(i)) view.ShowToast("Chưa đủ mốc!", false);
            RefreshView();
        }

        // =====================================================================
        //  HUD: nút cúp + ô kim cương
        // =====================================================================
        void DrawHud()
        {
            int alert = Achievements.AnyClaimable ? 1 : 0;
            if (alert != drawnAlert)
            {
                var c = new PixelCanvas(AquariumArt.ButtonW, AquariumArt.ButtonH);
                Blit(c, trophyArt, 0, 0);
                if (alert == 1)
                {
                    // chấm đỏ góc trên phải: có thưởng chờ nhận
                    c.Rect(21, 1, 5, 3, C(232, 64, 60)); c.Rect(22, 0, 3, 5, C(232, 64, 60));
                    c.Set(22, 1, C(255, 170, 160));
                }
                trophy.Draw(c);
                drawnAlert = alert;
            }
            Vector2 tc = TrophyCenter;
            trophy.Place(tc.x, tc.y);
            bool dimmed = FishingController.Busy || OthersOpen;
            trophy.Sr.color = new Color(1, 1, 1, dimmed && !IsOpen ? 0.45f : 1f);

            if (Progress.Diamonds != drawnDiamonds)
            {
                diamonds.Draw(DiamondHudArt(Progress.Diamonds, diaIcon9));
                drawnDiamonds = Progress.Diamonds;
            }
            Vector2 dc = DiamondCenter;
            diamonds.Place(dc.x, dc.y);
        }

        /// Ô kim cương (cùng kiểu ô xu): viên kim cương + số.
        public static PixelCanvas DiamondHudArt(int n, PixelCanvas icon)
        {
            var c = new PixelCanvas(InventoryArt.MoneyW, InventoryArt.MoneyH);
            string s = InventoryArt.Money(n);
            int w = Mathf.Min(InventoryArt.MoneyW - 2, PixelFont.Measure(s) + 15);
            c.Rect(1, 1, w, 12, C(20, 24, 46, 220));
            c.Rect(2, 0, w - 2, 14, C(20, 24, 46, 220));
            if (icon != null) Blit(c, icon, 2, 2);
            PixelFont.Draw(c, s, 13, 4 - PixelFont.Above, DiaCol);
            c.Outline(InventoryArt.Ink);
            return c;
        }

        // =====================================================================
        //  BẢNG THÀNH TỰU
        // =====================================================================
        static RectInt RowRect(int i) => new RectInt(6, RowsTop + i * (RowH + 2), W - 12, RowH);
        static RectInt ButtonRect(int i) { var r = RowRect(i); return new RectInt(r.x + r.width - BtnW - 4, r.y + r.height - BtnH - 4, BtnW, BtnH); }

        void UpdatePanel()
        {
            panel.Sr.enabled = IsOpen;
            dim.enabled = IsOpen;
            toastT += Time.unscaledDeltaTime;
            toast.enabled = IsOpen && toastT < 1.6f;
            if (!IsOpen) return;

            int key = Progress.Version;
            if (key != drawnPanel)
            {
                panel.Draw(PanelArt(icons, diaIcon11));
                drawnPanel = key;
            }
            openT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(openT / 0.12f);
            panel.Place(0, PanelCy + Mathf.Round((1 - k) * (1 - k) * 10f));
            dim.color = new Color(1, 1, 1, 0.6f * k);
            if (toast.enabled)
            {
                float a = toastT > 1.2f ? 1f - (toastT - 1.2f) / 0.4f : 1f;
                toast.color = new Color(1, 1, 1, Mathf.Ceil(a * 4f) / 4f);
                toast.transform.localPosition = new Vector3(0, BeachLayout.Snap(-(PanelCy - H / 2f - 4) / BeachLayout.PPU), 10);
            }
        }

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-W / 2f, PanelCy - H / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, W, H))) { Close(); return; }
            if (UiKit.In(pp, InventoryArt.CloseRect, 3)) { Close(); return; }
            for (int i = 0; i < Achievements.Tracks; i++)
            {
                if (!UiKit.In(pp, ButtonRect(i), 2)) continue;
                string name = Achievements.Title(i);
                int got = Achievements.Claim(i);
                if (got > 0) ShowToast("+" + got + " kim cương · " + name, DiaCol);
                else if (!Achievements.Finished(i)) ShowToast("Chưa đủ mốc!", C(255, 140, 120));
                drawnPanel = -1;
                return;
            }
        }

        void ShowToast(string text, Color32 col)
        {
            string k = text + col.r;
            if (!toastCache.TryGetValue(k, out var s))
            {
                s = UiKit.TipSprite(new[] { text }, col);
                toastCache[k] = s;
            }
            toast.sprite = s;
            toastT = 0f;
        }

        /// Vẽ bảng thành tựu (tĩnh – công cụ xem trước ngoài Unity cũng gọi được).
        public static PixelCanvas PanelArt(PixelCanvas[] icons, PixelCanvas diamond)
        {
            var c = new PixelCanvas(W, H);
            InventoryArt.Window(c, InventoryArt.Frame);
            InventoryArt.Header(c, "Thành tựu", null, false);
            for (int i = 0; i < Achievements.Tracks; i++)
            {
                var r = RowRect(i);
                bool done = Achievements.Finished(i), can = Achievements.CanClaim(i);
                Color32 edge = can ? InventoryArt.Gold : InventoryArt.SlotEdge;
                c.Rect(r.x + 1, r.y, r.width - 2, r.height, edge);
                c.Rect(r.x, r.y + 1, r.width, r.height - 2, edge);
                c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, InventoryArt.SlotIn);
                if (icons != null && icons[i] != null) Blit(c, icons[i], r.x + 4, r.y + 3);

                // tên bậc (I..IV) + số bậc đã xong
                string title = done ? Achievements.Names[i] + " IV" : Achievements.Title(i);
                PixelFont.DrawShadowed(c, title, r.x + 18, r.y + 1, done ? C(120, 236, 150) : InventoryArt.Gold, InventoryArt.Shadow);

                // thanh tiến độ
                int val = Achievements.Value(i), target = Achievements.Target(i);
                float frac = done ? 1f : Mathf.Clamp01(val / (float)target);
                int bx = r.x + 4, by = r.y + 17, bw = r.width - 8;
                c.Rect(bx, by, bw, 5, C(10, 12, 24));
                int fw = Mathf.RoundToInt((bw - 2) * frac);
                Color32 fill = done ? C(120, 236, 150) : can ? InventoryArt.Gold : C(120, 196, 236);
                if (fw > 0) { c.Rect(bx + 1, by + 1, fw, 3, fill); c.Rect(bx + 1, by + 1, fw, 1, Lerp(fill, C(255, 255, 255), 0.4f)); }

                string prog = done ? "Hoàn thành!" : Mathf.Min(val, target) + "/" + target + " " + Achievements.Units[i];
                PixelFont.DrawShadowed(c, prog, r.x + 4, r.y + r.height - 17, done ? C(120, 236, 150) : InventoryArt.TextMain, InventoryArt.Shadow);

                if (done) continue;
                // nút nhận: "Nhận" + số kim cương + viên kim cương
                var b = ButtonRect(i);
                Color32 bc = can ? C(62, 150, 84) : C(60, 62, 76);
                c.Rect(b.x + 1, b.y, b.width - 2, b.height, bc);
                c.Rect(b.x, b.y + 1, b.width, b.height - 2, bc);
                c.Rect(b.x + 1, b.y, b.width - 2, 1, Lerp(bc, C(255, 255, 255), 0.35f));
                c.Rect(b.x + 1, b.y + b.height - 2, b.width - 2, 1, Mul(bc, 0.7f));
                string label = "Nhận " + Achievements.Reward(i);
                int lw = PixelFont.Measure(label), iw = diamond != null ? diamond.W + 2 : 0;
                int lx = b.x + (b.width - lw - iw) / 2;
                PixelFont.DrawShadowed(c, label, lx, b.y + (b.height - 7) / 2 - PixelFont.Above, can ? InventoryArt.TextMain : C(130, 134, 150), Mul(bc, 0.45f));
                if (diamond != null) Blit(c, diamond, lx + lw + 2, b.y + (b.height - diamond.H) / 2);
            }
            return c;
        }

        static void Blit(PixelCanvas dst, PixelCanvas src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var p = src.Get(x, y);
                    if (p.a > 0) dst.Set(ox + x, oy + y, p);
                }
        }
    }
}
