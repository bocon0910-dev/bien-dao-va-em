using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Album cá dạng SÁCH (nút trên HUD dưới nút balo, phím J):
    ///  - Góc trên: 2 tab chọn đảo (Đảo Dừa / Đảo Băng – chưa mở thì có ổ khoá).
    ///  - Mép phải: kẹp sách màu, mỗi kẹp một vùng nước (số mét + nơi câu ghi ở đầu trang). Đảo Dừa thêm kẹp Cá mập.
    ///  - Lật trang: lăn chuột / vuốt ngang / mũi tên ◂ ▸ / phím ← →.
    ///  - Mỗi trang lưới 3×4 loài; chạm một loài để xem thông tin ở cuối trang.
    /// </summary>
    [DefaultExecutionOrder(-49)]
    public class AlbumUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        static bool hasNew;
        public static void MarkNew() { hasNew = true; }

        public const int W = 160, H = 286, BtnW = 28, BtnH = 26;
        public const int Cols = 3, Rows = 4, SlotW = 40, SlotH = 28;
        // khung sách (toạ độ trong ảnh)
        public const int CoverY = 10, PageX = 7, PageY = 15, PageW = 134, PageH = 265;
        const int OrderHud = 3150, OrderDim = 3300, OrderPanel = 3310, OrderFlip = 3312;

        public static readonly RectInt BeachTab = new RectInt(10, 0, 24, 14), IceTab = new RectInt(36, 0, 24, 14), CloseTab = new RectInt(128, 0, 14, 14);
        public static readonly RectInt PrevRect = new RectInt(10, 262, 18, 14), NextRect = new RectInt(120, 262, 18, 14);
        public static RectInt SlotRect(int i) => new RectInt(12 + (i % Cols) * (SlotW + 2), 60 + (i / Cols) * (SlotH + 2), SlotW, SlotH);
        public static RectInt RibbonRect(int i, bool on) => new RectInt(146, 26 + i * 34, on ? 14 : 10, 28);

        // giấy + mực
        public static readonly Color32 Clear = C(0, 0, 0, 0);
        public static readonly Color32 Paper = C(240, 226, 194), PaperSh = C(222, 204, 168), PaperDk = C(198, 176, 136);
        public static readonly Color32 InkC = C(58, 38, 26), InkDim = C(124, 96, 68), InkFaint = C(176, 148, 108);
        static readonly Color32 Leather = C(112, 60, 38), LeatherSh = C(78, 40, 28), LeatherHi = C(146, 84, 52), Brass = C(222, 182, 92);
        public static readonly Color32[] RibbonCols = { C(70, 170, 160), C(60, 120, 200), C(110, 80, 190), C(150, 50, 90), C(200, 70, 60) };
        public static readonly Color32[] IceRibbonCols = { C(90, 190, 220), C(110, 160, 230), C(150, 140, 230), C(120, 90, 200) };

        PlayerController player;
        Camera cam;
        AlbumView view;            // bảng + nút Canvas đặt trong scene (UI/View/Album…); không có thì vẽ bằng code như cũ
        int openReq = -10;
        UiKit.Surface button, panel, flip;
        SpriteRenderer dim;
        int island, page, selected = -1, drawnVersion = -1, btnState = -1;
        bool dirty;
        float openT, flipT = 99f, wheelCool;
        int flipDir;
        PixelCanvas lastArt;
        Vector2 pressPos;
        bool pressing;

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            player = p; cam = camera;
            IsOpen = false;
            view = AlbumView.Instance;
            if (view != null)
            {
                view.Closed = () => { if (IsOpen) Close(); };
                view.OpenTapped = () => openReq = Time.frameCount;
                view.IslandTapped = i => { if (IsOpen) GoTo(i, 0, i == 0 ? -1 : 1); };
                view.PrevTapped = () => { if (IsOpen) Turn(-1); };
                view.NextTapped = () => { if (IsOpen) Turn(1); };
                view.RibbonTapped = i => { if (IsOpen && !IceLocked) GoTo(island, i, i > page ? 1 : -1); };
                view.CardTapped = i => { if (IsOpen && !IceLocked) { selected = selected == i ? -1 : i; dirty = true; } };
                view.Hide();
                return;
            }
            button = new UiKit.Surface("AlbumButton", BtnW, BtnH, cam.transform, unlit, OrderHud);
            button.Sr.enabled = true;
            panel = new UiKit.Surface("AlbumBook", W, H, cam.transform, unlit, OrderPanel);
            flip = new UiKit.Surface("AlbumFlip", PageW, PageH, cam.transform, unlit, OrderFlip);
            dim = UiKit.Dim(cam.transform, unlit, OrderDim);
        }

        // =====================================================================
        Vector2 ButtonCenter => new Vector2(BeachLayout.RefW / 2f - 4 - InventoryArt.HudW / 2f,
                                            UiKit.SideColTop(cam) + InventoryArt.HudH + UiKit.AlbumGap + BtnH / 2f);

        void Update()
        {
            if (player == null) return;
            var kb = Keyboard.current;
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;
            bool toggle = kb != null && kb.jKey.wasPressedThisFrame;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            bool blocked = FishingController.Busy || InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen || ConfirmDialog.IsOpen || UiKit.Consumed;

            if (!IsOpen)
            {
                bool hit = view == null && pointer && Mathf.Abs(sp.x - ButtonCenter.x) <= BtnW / 2f + 2 && Mathf.Abs(sp.y - ButtonCenter.y) <= BtnH / 2f + 2;
                if ((toggle || hit || openReq >= Time.frameCount - 1) && !blocked) { openReq = -10; Open(); }
            }
            else
            {
                UiKit.Consume();
                if (toggle || esc) Close();
                else
                {
                    if (view == null) { if (pointer) { Tap(sp); pressPos = sp; pressing = true; } }
                    else { var pt = Pointer.current; if (pt != null && pt.press.wasPressedThisFrame) { pressPos = UiKit.ScreenPx(cam, pt.position.ReadValue()); pressing = true; } }
                    HandleSwipe();
                    wheelCool -= Time.deltaTime;
                    float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
                    if (wheelCool <= 0f && Mathf.Abs(wheel) > 0.1f) { Turn(wheel < 0 ? 1 : -1); wheelCool = 0.22f; }
                    if (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) Turn(1);
                    if (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)) Turn(-1);
                }
            }
            UpdateVisuals();
        }

        /// Vuốt ngang trên sách (thả tay cách chỗ chạm > 26 px) → lật trang.
        void HandleSwipe()
        {
            var ptr = Pointer.current;
            if (ptr == null || !pressing) return;
            if (!ptr.press.wasReleasedThisFrame) return;
            pressing = false;
            Vector2 up = UiKit.ScreenPx(cam, ptr.position.ReadValue());
            Vector2 d = up - pressPos;
            if (Mathf.Abs(d.x) > 26f && Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.3f) Turn(d.x < 0 ? 1 : -1);
        }

        void Open()
        {
            IsOpen = true;
            UiKit.Consume();
            player.Locked = true;
            hasNew = false;
            openT = 0f;
            island = Islands.IsIce ? 1 : 0;
            page = 0;
            selected = -1;
            flipT = 99f;
            pressing = false;
            dirty = true;
        }

        void Close()
        {
            IsOpen = false;
            player.Locked = false;
        }

        // ---------------- trang ----------------
        public class Page { public string title, range, where; public List<FishSpecies> fish; public Color32 ribbon; public int rib; }

        static string M(int m) => InventoryArt.Money(m) + " m";

        public static List<Page> PagesFor(int isl)
        {
            var list = new List<Page>();
            if (isl == 0)
            {
                var lim = SeaZones.BeachLimits;
                for (int z = 0; z < 4; z++)
                {
                    var fish = new List<FishSpecies>();
                    foreach (var s in FishData.InZone(z)) if (!s.Hunted) fish.Add(s);
                    list.Add(new Page
                    {
                        title = SeaZones.BeachNames[z], fish = fish, ribbon = RibbonCols[z], rib = z,
                        range = (z == 0 ? "0" : InventoryArt.Money(lim[z - 1])) + " – " + M(lim[z]),
                        where = z == 0 ? "Bờ cát, bến gỗ, nhà bè" : "Ngoài khơi, trên thuyền",
                    });
                }
                var sharks = new List<FishSpecies>();
                foreach (var s in FishData.All) if (s.Hunted && s.Zone < FishData.IceLake) sharks.Add(s);
                list.Add(new Page { title = "Cá mập", fish = sharks, ribbon = RibbonCols[4], rib = 4, range = "Từ " + M(lim[0]), where = "Săn bằng lao móc" });
            }
            else
            {
                list.Add(new Page { title = "Hồ băng", fish = FishData.InZone(FishData.IceLake), ribbon = IceRibbonCols[0], rib = 5, range = "Trên đảo", where = "4 lỗ câu trên mặt hồ" });
                var lim = SeaZones.IceLimits;
                for (int z = 0; z < 3; z++)
                    list.Add(new Page
                    {
                        title = SeaZones.IceNames[z], fish = NotHunted(FishData.InZone(FishData.IceSea0 + z)), ribbon = IceRibbonCols[z + 1], rib = 6 + z,
                        range = M(SeaZones.IceOffset + (z == 0 ? 0 : lim[z - 1])) + " – " + M(SeaZones.IceOffset + lim[z]),
                        where = z == 0 ? "Bờ băng, bến, ngoài khơi" : "Ngoài khơi, trên thuyền",
                    });
                var beasts = new List<FishSpecies>();
                foreach (var s in FishData.All) if (s.Hunted && s.Zone >= FishData.IceLake) beasts.Add(s);
                list.Add(new Page { title = "Thú săn", fish = beasts, ribbon = RibbonCols[4], rib = 4, range = "Từ " + M(SeaZones.IceOffset + 480), where = "Săn bằng lao móc" });
            }
            return list;
        }

        static List<FishSpecies> NotHunted(List<FishSpecies> src)
        {
            var r = new List<FishSpecies>();
            foreach (var s in src) if (!s.Hunted) r.Add(s);
            return r;
        }

        bool IceLocked => island == 1 && !Progress.IceUnlocked;
        int PageCount => IceLocked ? 1 : PagesFor(island).Count;

        void Turn(int dir)
        {
            int n = PageCount;
            int np = Mathf.Clamp(page + dir, 0, n - 1);
            if (np == page) return;
            GoTo(island, np, dir);
        }

        void GoTo(int isl, int pg, int dir)
        {
            if (isl == island && pg == page) return;
            // lật trang: chụp trang cũ, gập dần về phía gáy sách
            if (view != null) { if (IsOpen) view.StartFlip(dir); }
            else if (lastArt != null)
            {
                var fc = new PixelCanvas(PageW, PageH);
                for (int y = 0; y < PageH; y++)
                    for (int x = 0; x < PageW; x++) fc.Set(x, y, lastArt.Get(PageX + x, PageY + y));
                flip.Draw(fc);
                flipT = 0f;
                flipDir = dir;
            }
            island = isl; page = pg; selected = -1; dirty = true;
        }

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-W / 2f, -H / 2f);
            if (!UiKit.In(pp, new RectInt(0, 0, W, H))) { Close(); return; }
            if (UiKit.In(pp, CloseTab, 2)) { Close(); return; }
            if (UiKit.In(pp, BeachTab, 1)) { GoTo(0, 0, -1); return; }
            if (UiKit.In(pp, IceTab, 1)) { GoTo(1, 0, 1); return; }
            if (UiKit.In(pp, PrevRect, 3)) { Turn(-1); return; }
            if (UiKit.In(pp, NextRect, 3)) { Turn(1); return; }
            if (IceLocked) return;
            var pages = PagesFor(island);
            for (int i = 0; i < pages.Count; i++)
                if (UiKit.In(pp, RibbonRect(i, true), 1)) { GoTo(island, i, i > page ? 1 : -1); return; }
            var fish = pages[page].fish;
            for (int i = 0; i < Mathf.Min(fish.Count, Cols * Rows); i++)
                if (UiKit.In(pp, SlotRect(i), 1)) { selected = selected == i ? -1 : i; dirty = true; return; }
        }

        void UpdateVisuals()
        {
            if (view != null) { UpdateView(); return; }
            int st = hasNew ? 1 : 0;
            if (st != btnState) { btnState = st; button.Draw(ButtonArt(hasNew)); }
            var bc = ButtonCenter;
            button.Place(bc.x, bc.y);
            button.Sr.color = new Color(1, 1, 1, FishingController.Busy || InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen ? 0.45f : 1f);

            dim.enabled = IsOpen;
            panel.Sr.enabled = IsOpen;
            if (!IsOpen) { flip.Sr.enabled = false; return; }
            if (dirty || drawnVersion != Progress.Version)
            {
                lastArt = BookArt(island, page, selected);
                panel.Draw(lastArt);
                drawnVersion = Progress.Version;
                dirty = false;
            }
            openT += Time.deltaTime;
            float k = Mathf.Clamp01(openT / 0.12f);
            float oy = Mathf.Round((1 - k) * (1 - k) * 10f);
            panel.Place(0, oy);
            dim.color = new Color(1, 1, 1, 0.6f * k);

            // trang cũ gập về gáy (tiến) hoặc mở ra từ gáy (lùi) trong 0,2 s
            flipT += Time.deltaTime;
            float f = Mathf.Clamp01(flipT / 0.2f);
            flip.Sr.enabled = f < 1f;
            if (flip.Sr.enabled)
            {
                float w = Mathf.Max(1f, Mathf.Round(PageW * (1f - f * f)));
                float left = -W / 2f + PageX + (flipDir >= 0 ? 0f : PageW - w);
                flip.Sr.transform.localScale = new Vector3(w / PageW, 1f, 1f);
                flip.Place(left + w / 2f, -H / 2f + PageY + PageH / 2f + oy);
                float shade = 1f - 0.35f * f;
                flip.Sr.color = new Color(shade, shade, shade * 0.95f, 1f);
            }
        }

        /// Bảng Canvas: nút (chấm đỏ + mờ khi bận), mở / đóng bảng, vẽ lại nội dung khi đổi.
        void UpdateView()
        {
            bool busy = FishingController.Busy || InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen;
            view.SetButton(hasNew, busy);
            if (IsOpen != view.panel.Shown) { if (IsOpen) view.Show(); else view.Hide(); }
            if (!IsOpen) return;
            if (dirty || drawnVersion != Progress.Version)
            {
                bool locked = IceLocked;
                var pages = locked ? null : PagesFor(island);
                view.Render(island, page, selected, pages, Progress.IceUnlocked);
                drawnVersion = Progress.Version;
                dirty = false;
            }
        }

        // =====================================================================
        //  HÌNH
        // =====================================================================
        /// Nút album: cuốn sổ bìa da có hình cá, chấm đỏ khi có loài mới.
        public static PixelCanvas ButtonArt(bool isNew)
        {
            var c = new PixelCanvas(BtnW, BtnH);
            InventoryArt.ButtonFrame(c, 2, 1, 24, 24);
            Color32 cover = C(176, 92, 60), coverSh = C(128, 62, 44), coverHi = C(214, 130, 84), page = C(246, 236, 210), fish = C(250, 214, 110);
            int x = 8, y = 5;
            c.Rect(x, y, 13, 16, cover);
            c.Rect(x, y, 2, 16, coverSh);
            c.Rect(x + 2, y, 11, 1, coverHi);
            c.Rect(x + 13, y + 1, 1, 15, page);
            c.Rect(x + 2, y + 16, 12, 1, page);
            c.Rect(x + 5, y + 7, 5, 3, fish);
            c.Set(x + 4, y + 8, fish); c.Set(x + 3, y + 7, fish); c.Set(x + 3, y + 9, fish);
            c.Set(x + 8, y + 8, C(60, 40, 30));
            c.Outline(InventoryArt.Ink);
            if (isNew)
            {
                c.Rect(BtnW - 8, 1, 5, 5, C(236, 60, 56));
                c.Rect(BtnW - 7, 2, 2, 1, C(255, 150, 140));
            }
            return c;
        }

        public static PixelCanvas Silhouette(PixelCanvas src, Color32 col)
        {
            var c = new PixelCanvas(src.W, src.H);
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                    if (src.Opaque(x, y)) c.Set(x, y, col);
            return c;
        }

        public static void Frame(PixelCanvas c, RectInt r, Color32 col)
        {
            c.Rect(r.x, r.y, r.width, 1, col); c.Rect(r.x, r.y + r.height - 1, r.width, 1, col);
            c.Rect(r.x, r.y, 1, r.height, col); c.Rect(r.x + r.width - 1, r.y, 1, r.height, col);
        }

        public static List<string> Wrap(string text, int maxW)
        {
            var lines = new List<string>();
            string cur = "";
            foreach (var w in text.Split(' '))
            {
                string test = cur.Length == 0 ? w : cur + " " + w;
                if (PixelFont.Measure(test) > maxW && cur.Length > 0) { lines.Add(cur); cur = w; }
                else cur = test;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines;
        }

        static void Ink(PixelCanvas c, string s, int x, int y, Color32 col) => PixelFont.Draw(c, s, x, y, col);

        /// Màu độ hiếm in trên giấy (đậm hơn để đọc được trên nền sáng).
        public static Color32 PaperRarity(Rarity r) => r == Rarity.Common ? InkDim : Mul(FishData.RarityColor(r), r == Rarity.Legendary ? 0.72f : 0.78f);

        // ---------------- icon nhỏ ----------------
        public static void PalmIcon(PixelCanvas c, int x, int y, bool on)
        {
            Color32 leaf = on ? C(90, 170, 80) : C(70, 110, 64), trunk = on ? C(170, 120, 70) : C(120, 90, 60);
            c.Line(x + 4, y + 9, x + 5, y + 3, trunk);
            c.Line(x + 5, y + 2, x + 1, y + 4, leaf); c.Line(x + 5, y + 2, x + 9, y + 4, leaf);
            c.Line(x + 5, y + 2, x + 2, y + 1, leaf); c.Line(x + 5, y + 2, x + 8, y + 1, leaf);
            c.Set(x + 5, y + 3, C(110, 70, 40));
        }

        static void SnowIcon(PixelCanvas c, int x, int y, bool on)
        {
            Color32 a = on ? C(130, 210, 250) : C(100, 130, 160), b = on ? C(240, 250, 255) : C(150, 170, 190);
            c.Line(x + 5, y, x + 5, y + 9, a); c.Line(x + 1, y + 2, x + 9, y + 7, a); c.Line(x + 9, y + 2, x + 1, y + 7, a);
            c.Set(x + 5, y + 4, b); c.Set(x + 5, y + 5, b);
        }

        static void LockIcon(PixelCanvas c, int x, int y, Color32 body)
        {
            c.Rect(x + 1, y, 3, 1, C(170, 170, 180)); c.Set(x, y + 1, C(170, 170, 180)); c.Set(x + 4, y + 1, C(170, 170, 180));
            c.Set(x, y + 2, C(170, 170, 180)); c.Set(x + 4, y + 2, C(170, 170, 180));
            c.Rect(x - 1, y + 3, 7, 5, body); c.Set(x + 2, y + 5, C(40, 30, 20));
        }

        public static void HarpoonMark(PixelCanvas c, int x, int y)
        {
            c.Rect(x, y, 6, 1, C(150, 104, 60)); c.Set(x + 6, y, C(90, 96, 110)); c.Set(x + 7, y, C(90, 96, 110)); c.Set(x + 6, y - 1, C(90, 96, 110));
        }

        // ---------------- cả cuốn sách ----------------
        // Các hàm Draw* bên dưới là phần VẼ TĨNH của cuốn sách: menu Giao diện → 6 dùng chúng để xuất PNG
        // (Assets/Art/UI/Album); lúc chơi chỉ chạy khi scene chưa có bảng Canvas (AlbumView).

        /// Tab chọn đảo (vẽ đè lên mép trên bìa). which: 0 Đảo Dừa, 1 Đảo Băng.
        public static void DrawIslandTab(PixelCanvas c, RectInt r, bool on, int which, bool iceOpen)
        {
            int top = on ? r.y : r.y + 3;
            Color32 bg = on ? Paper : LeatherSh;
            c.Rect(r.x + 1, top, r.width - 2, CoverY + 3 - top, bg);
            c.Rect(r.x, top + 1, r.width, CoverY + 2 - top, bg);
            Frame(c, new RectInt(r.x, top, r.width, CoverY + 3 - top), on ? C(150, 110, 70) : C(56, 30, 22));
            if (which == 0) PalmIcon(c, r.x + 6, top + 1, on);
            else
            {
                SnowIcon(c, r.x + 4, top + 1, on && iceOpen);
                if (!iceOpen) LockIcon(c, r.x + 15, top + 3, C(200, 160, 70));
            }
        }

        /// Kẹp sách màu (thò ra mép phải, nằm SAU bìa).
        public static void DrawRibbon(PixelCanvas c, int i, bool on, Color32 ribbon)
        {
            var r = RibbonRect(i, on);
            Color32 rc = on ? ribbon : Mul(ribbon, 0.72f);
            c.Rect(r.x - 6, r.y, r.width + 6, r.height, rc);
            c.Rect(r.x - 6, r.y, r.width + 6, 1, Lerp(rc, C(255, 255, 255), 0.35f));
            c.Rect(r.x - 6, r.y + r.height - 1, r.width + 6, 1, Mul(rc, 0.7f));
            // đuôi kẹp cắt chữ V
            int tipX = r.x + r.width - 1;
            for (int k = 0; k < 4; k++) { c.Set(tipX - k, r.y + r.height / 2 - k + 3, Clear); c.Set(tipX - k, r.y + r.height / 2 + k - 3, Clear); }
            for (int k = 0; k < 3; k++) c.Rect(tipX - 2 - k, r.y + r.height / 2 - 2 + k, 3 + k, 1, Clear);
        }

        /// Bìa da + gáy + góc đồng + xấp giấy + trang giấy (chưa có tab, kẹp sách, chữ).
        public static void DrawBookBase(PixelCanvas c)
        {
            // bìa da
            c.Rect(0, CoverY, 148, H - CoverY, Leather);
            c.Rect(0, CoverY, 148, 1, LeatherHi);
            c.Rect(0, CoverY, 6, H - CoverY, LeatherSh);                       // gáy
            for (int y = CoverY + 4; y < H - 3; y += 3) c.Set(3, y, C(176, 120, 74));   // đường chỉ khâu gáy
            for (int x = 0; x < 148; x++) for (int y = CoverY; y < H; y++)
                    if (Noise.Hash(x, y, 120) > 0.93f && c.Get(x, y).r == Leather.r) c.Set(x, y, Mul(Leather, 0.9f));
            // góc đồng
            c.Rect(141, CoverY, 7, 3, Brass); c.Rect(145, CoverY, 3, 7, Brass);
            c.Rect(141, H - 3, 7, 3, Brass); c.Rect(145, H - 7, 3, 7, Brass);
            // xấp giấy (mép dưới / phải)
            for (int k = 0; k < 3; k++)
            {
                c.Rect(PageX + 2, PageY + PageH + k, PageW - 1, 1, k % 2 == 0 ? PaperDk : PaperSh);
                c.Rect(PageX + PageW + k, PageY + 2, 1, PageH - 1, k % 2 == 0 ? PaperDk : PaperSh);
            }
            // trang giấy
            c.Rect(PageX, PageY, PageW, PageH, Paper);
            for (int y = PageY; y < PageY + PageH; y++)
                for (int x = PageX; x < PageX + PageW; x++)
                {
                    float n = Noise.Hash(x / 3, y / 3, 121);
                    if (n > 0.9f) c.Set(x, y, PaperSh);
                    int d = x - PageX;
                    if (d < 5 && Noise.Bayer(x, y) < (5 - d) / 6f) c.Set(x, y, d < 2 ? PaperDk : PaperSh);   // bóng gáy
                }
        }

        /// Nút đóng (tab đỏ có dấu X) ở mép trên bìa.
        public static void DrawCloseTab(PixelCanvas c)
        {
            c.Rect(CloseTab.x + 1, CloseTab.y, CloseTab.width - 2, CoverY + 3, C(176, 52, 60));
            c.Rect(CloseTab.x, CloseTab.y + 1, CloseTab.width, CoverY + 2, C(176, 52, 60));
            for (int i = 0; i < 6; i++) { c.Set(CloseTab.x + 4 + i, CloseTab.y + 3 + i, InventoryArt.TextMain); c.Set(CloseTab.x + 9 - i, CloseTab.y + 3 + i, InventoryArt.TextMain); }
        }

        /// Đường chấm ngăn (rộng 124 px).
        public static void DrawDots(PixelCanvas c, int x, int y) { for (int i = 12; i < 137; i += 3) c.Set(x + i - 12, y, InkFaint); }

        /// Tranh trang khoá: bông tuyết lớn + ổ khoá.
        public static void DrawLockedArt(PixelCanvas c)
        {
            int cx = PageX + PageW / 2;
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.PI / 3f;
                int dx = Mathf.RoundToInt(Mathf.Cos(a) * 18), dy = Mathf.RoundToInt(Mathf.Sin(a) * 18);
                c.Line(cx - dx, 90 - dy, cx + dx, 90 + dy, C(150, 190, 220));
            }
            LockIcon(c, cx - 2, 104, C(200, 160, 70));
        }

        public static string[] LockedLines() => new[] { "Đảo Băng chưa mở", "", "Gặp thuyền trưởng", "ở cuối bến bên phải.", "", "Cần câu được " + Progress.IceSpeciesNeeded + " loài", "và " + InventoryArt.Money(Progress.IceUnlockPrice) + " xu." };

        public static PixelCanvas BookArt(int isl, int pg, int selected)
        {
            var c = new PixelCanvas(W, H);
            bool iceOpen = Progress.IceUnlocked;
            var pages = isl == 1 && !iceOpen ? null : PagesFor(isl);

            // kẹp sách (sau bìa, thò ra mép phải)
            if (pages != null)
                for (int i = 0; i < pages.Count; i++) DrawRibbon(c, i, i == pg, pages[i].ribbon);

            DrawBookBase(c);
            DrawIslandTab(c, BeachTab, isl == 0, 0, iceOpen);
            DrawIslandTab(c, IceTab, isl == 1, 1, iceOpen);
            DrawCloseTab(c);
            // tổng số loài đã có
            int total = FishData.All.Length, found = 0;
            foreach (var s in FishData.All) if (Progress.Discovered(s.Id)) found++;
            string tot = found + "/" + total;
            PixelFont.DrawShadowed(c, tot, CloseTab.x - 4 - PixelFont.Measure(tot), -2, C(246, 232, 200), InventoryArt.Shadow);

            if (pages == null) { LockedPage(c); return c; }
            var p = pages[Mathf.Clamp(pg, 0, pages.Count - 1)];

            // đầu trang
            int known = 0;
            foreach (var s in p.fish) if (Progress.Discovered(s.Id)) known++;
            Ink(c, p.title, 13, 14, InkC);
            string cnt = known + "/" + p.fish.Count;
            Ink(c, cnt, 136 - PixelFont.Measure(cnt), 14, known == p.fish.Count && p.fish.Count > 0 ? C(176, 120, 20) : InkDim);
            Ink(c, p.range, 13, 27, InkDim);
            Ink(c, p.where, 13, 39, InkDim);
            for (int x = 12; x < 137; x += 3) c.Set(x, 56, InkFaint);

            // lưới loài
            for (int i = 0; i < p.fish.Count && i < Cols * Rows; i++)
            {
                var sp = p.fish[i];
                var r = SlotRect(i);
                bool kn = Progress.Discovered(sp.Id);
                c.Rect(r.x, r.y, r.width, r.height, PaperDk);
                c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, kn ? C(250, 240, 214) : PaperSh);
                // góc dán băng keo
                c.Rect(r.x - 1, r.y - 1, 4, 2, C(226, 214, 170, 200)); c.Rect(r.x + r.width - 3, r.y - 1, 4, 2, C(226, 214, 170, 200));
                var art = FishData.Icon(sp, r.width - 6, r.height - 8);
                if (!kn) art = Silhouette(art, C(120, 98, 74));
                FishArt.Blit(c, art, r.x + r.width / 2 - art.W / 2, r.y + (r.height - 3) / 2 - art.H / 2);
                if (kn) c.Rect(r.x + 2, r.y + r.height - 3, r.width - 4, 1, PaperRarity(sp.Rarity));
                else Ink(c, "?", r.x + r.width - 7, r.y - 2, InkDim);
                if (sp.Hunted) HarpoonMark(c, r.x + 3, r.y + 3);
                if (i == selected) { Frame(c, r, C(190, 60, 40)); Frame(c, new RectInt(r.x - 1, r.y - 1, r.width + 2, r.height + 2), C(190, 60, 40)); }
            }
            for (int x = 12; x < 137; x += 3) c.Set(x, 182, InkFaint);

            // thông tin loài đang chọn
            int tx = 13, ty = 183;
            if (selected < 0 || selected >= p.fish.Count)
            {
                Ink(c, "Chạm vào một loài", tx, ty + 14, InkDim);
                Ink(c, "để đọc ghi chép", tx, ty + 27, InkDim);
            }
            else
            {
                var s2 = p.fish[selected];
                if (!Progress.Discovered(s2.Id))
                {
                    Ink(c, "???", tx, ty, InkC);
                    Ink(c, "Chưa bắt được", tx, ty + 13, InkDim);
                    Ink(c, UnknownHabitat(s2, p), tx, ty + 26, InkDim);
                    Ink(c, s2.Hunted ? "Săn bằng lao móc" : "Thử câu ở vùng này", tx, ty + 39, s2.Hunted ? C(170, 70, 40) : InkDim);
                }
                else
                {
                    Color32 col = PaperRarity(s2.Rarity);
                    Ink(c, s2.Name, tx, ty, col);
                    string rar = FishData.RarityName(s2.Rarity);
                    Ink(c, rar, tx, ty + 12, col);
                    int stars = (int)s2.Rarity + 1;
                    for (int i = 0; i < stars; i++) FishArt.Star(c, tx + PixelFont.Measure(rar) + 5 + i * 7, ty + 17, col);
                    Ink(c, BestLine(s2), tx, ty + 24, InkDim);
                    var lines = Wrap(s2.Info ?? "", 122);
                    for (int i = 0; i < lines.Count && i < 3; i++) Ink(c, lines[i], tx, ty + 37 + i * 12, InkC);
                }
            }

            // chân trang: ◂ số trang ▸
            Color32 on = InkC, off = InkFaint;
            Ink(c, "<", PrevRect.x + 5, PrevRect.y - 2, pg > 0 ? on : off);
            Ink(c, ">", NextRect.x + 8, NextRect.y - 2, pg < pages.Count - 1 ? on : off);
            string num = (pg + 1) + "/" + pages.Count;
            Ink(c, num, PageX + (PageW - PixelFont.Measure(num)) / 2, 260, InkDim);
            return c;
        }

        public static string UnknownHabitat(FishSpecies s2, Page p) =>
            "Sống ở: " + (s2.Hunted ? (s2.Zone >= FishData.IceSea0 ? SeaZones.IceNames[Mathf.Clamp(s2.Zone - FishData.IceSea0, 0, 2)] : SeaZones.BeachNames[Mathf.Clamp(s2.Zone, 0, 3)]) : p.title);

        public static string BestLine(FishSpecies s2) =>
            "Lớn nhất " + FishData.LengthText(Progress.AlbumBest(s2.Id)) + " · " + Progress.AlbumCount(s2.Id) + " con";

        static void LockedPage(PixelCanvas c)
        {
            int cx = PageX + PageW / 2;
            DrawLockedArt(c);
            var lines = LockedLines();
            for (int i = 0; i < lines.Length; i++)
                if (lines[i].Length > 0) Ink(c, lines[i], cx - PixelFont.Measure(lines[i]) / 2, 130 + i * 13, i == 0 ? InkC : InkDim);
        }
    }
}
