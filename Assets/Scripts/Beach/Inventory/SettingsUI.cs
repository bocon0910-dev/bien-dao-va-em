using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>Cài đặt người chơi (lưu PlayerPrefs, tách khỏi file lưu game).</summary>
    public static class GameSettings
    {
        const string ControlKey = "BienDao.Control";
        /// true = di chuyển bằng joystick ảo; false = chạm / giữ để đi (chỉ điểm).
        public static bool UseJoystick { get; private set; }

        const string TutorialKey = "BienDao.Tutorial";
        /// true = hiện hướng dẫn (bàn tay chỉ, mẹo ngắn, con cá đầu chạy chậm). Thẻ nhiệm vụ + mũi tên luôn có.
        public static bool Tutorial { get; private set; } = true;

        public static void Load()
        {
            UseJoystick = SaveStore.GetInt(ControlKey, 0) == 1;
            Tutorial = SaveStore.GetInt(TutorialKey, 1) == 1;
        }

        public static void SetTutorial(bool on)
        {
            if (Tutorial == on) return;
            Tutorial = on;
            SaveStore.SetInt(TutorialKey, on ? 1 : 0);
            SaveStore.Flush();
        }

        public static void SetJoystick(bool on)
        {
            if (UseJoystick == on) return;
            UseJoystick = on;
            SaveStore.SetInt(ControlKey, on ? 1 : 0);
            SaveStore.Flush();
        }
    }

    /// <summary>
    /// Nút cài đặt (bánh răng) ở góc trên bên phải – ngang hàng, đối xứng với ô tiền bên trái.
    /// Bảng cài đặt: chọn cách di chuyển "Chạm để đi" (chỉ điểm) hoặc "Joystick", mỗi lựa chọn có hình minh hoạ.
    /// Chạy TRƯỚC các hệ thống khác (DefaultExecutionOrder) để cú chạm vào nút / bảng không lọt xuống thành lệnh đi.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SettingsUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        public const int BtnW = 16, BtnH = 16;
        public const int W = InventoryArt.PanelW, H = 214;
        const int OrderHud = 3150, OrderDim = 3300, OrderPanel = 3310;
        public static readonly RectInt CardTap = new RectInt(8, 38, 58, 78), CardJoy = new RectInt(70, 38, 58, 78);
        /// Nút bật / tắt hướng dẫn (dòng cuối bảng).
        public static readonly RectInt TutRect = new RectInt(W - 8 - 36, 120, 36, 14);

        // ---- âm thanh (toàn icon): trình phát kiểu Spotify + 2 thanh âm lượng 5 nấc ----
        public static readonly RectInt DiscRect = new RectInt(8, 142, 12, 12);
        public static readonly RectInt SeekRect = new RectInt(24, 146, W - 32, 5);
        public static readonly RectInt PrevRect = new RectInt(W / 2 - 33, 157, 18, 14);
        public static readonly RectInt PlayRect = new RectInt(W / 2 - 11, 156, 22, 16);
        public static readonly RectInt NextRect = new RectInt(W / 2 + 15, 157, 18, 14);
        public static readonly RectInt MusicIcon = new RectInt(8, 176, 12, 12), SfxIcon = new RectInt(8, 193, 12, 12);
        public static RectInt VolBar(int row, int i) => new RectInt(26 + i * 20, row == 0 ? 174 : 191, 17, 15);

        PlayerController player;
        Camera cam;
        UiKit.Surface button, panel;
        SpriteRenderer dim;
        float openT;
        int drawnMode = -1;
        SettingsView view;         // bảng Canvas đặt trong scene (UI/View/Settings + UI/SafeArea/SettingsButton); không có thì vẽ bảng cũ
        static int openRequested = -100;

        /// Nút bánh răng trên Canvas bấm → mở bảng ở khung hình này (vẫn qua cùng điều kiện như chạm nút cũ).
        public static void RequestOpen() => openRequested = Time.frameCount;

        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            GameSettings.Load();
            player = p; cam = camera;
            IsOpen = false;
            view = SettingsView.Instance;
            if (view != null)
            {
                view.onGear = RequestOpen; view.onClose = Close; view.onMode = SetMode;
                view.onTutorial = () => GameSettings.SetTutorial(!GameSettings.Tutorial);
                view.panel.Hide();
                return;
            }
            button = new UiKit.Surface("SettingsButton", BtnW, BtnH, cam.transform, unlit, OrderHud);
            button.Sr.enabled = true;
            button.Draw(ButtonArt());
            panel = new UiKit.Surface("SettingsPanel", W, H, cam.transform, unlit, OrderPanel);
            dim = UiKit.Dim(cam.transform, unlit, OrderDim);
        }

        /// Đối xứng với ô tiền (InventoryUI đặt ô tiền ở -RefW/2 + 4 + MoneyW/2, cùng hàng HudTop).
        Vector2 BtnCenter => new Vector2(BeachLayout.RefW / 2f - 4 - BtnW / 2f, UiKit.HudTop(cam) + InventoryArt.MoneyH / 2f);
        const float PanelCy = -10f;

        static bool OthersOpen => InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                                  || ConfirmDialog.IsOpen || AlbumUI.IsOpen;

        void Update()
        {
            if (cam == null) return;
            var kb = Keyboard.current;
            if (view != null) { UpdateView(kb); return; }
            bool pointer = FishingController.PointerPressed(out Vector2 scr);
            Vector2 sp = pointer ? UiKit.ScreenPx(cam, scr) : Vector2.zero;
            bool blocked = FishingController.Busy || OthersOpen || Islands.Travelling;

            if (!IsOpen)
            {
                Vector2 bc = BtnCenter;
                bool hit = pointer && Mathf.Abs(sp.x - bc.x) <= BtnW / 2f + 3 && Mathf.Abs(sp.y - bc.y) <= BtnH / 2f + 3;
                if (hit) UiKit.Consume();                 // chạm trúng nút: không thành lệnh đi dù đang bận
                if (hit && !blocked) Open();
            }
            else
            {
                UiKit.Consume();                          // bảng đang mở: mọi cú chạm thuộc về bảng
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
                else if (pointer) Tap(sp);
            }

            // ---- vẽ ----
            Vector2 c = BtnCenter;
            button.Place(c.x, c.y);
            button.Sr.color = new Color(1, 1, 1, blocked && !IsOpen ? 0.45f : 1f);

            panel.Sr.enabled = IsOpen;
            dim.enabled = IsOpen;
            if (!IsOpen) return;
            // vẽ lại khi có gì đổi (kể cả thanh tiến độ bài nhạc nhích từng px)
            int prog = Mathf.FloorToInt(GameAudio.Progress01 * SeekRect.width);
            int mode = (GameSettings.UseJoystick ? 1 : 0) + (GameSettings.Tutorial ? 2 : 0) + GameAudio.MusicLevel * 4 + GameAudio.SfxLevel * 20
                       + GameAudio.Track * 100 + (GameAudio.Paused ? 1000 : 0) + prog * 2000;
            if (mode != drawnMode) { panel.Draw(PanelArt(GameSettings.UseJoystick, GameSettings.Tutorial)); drawnMode = mode; }
            openT += Time.deltaTime;
            float k = Mathf.Clamp01(openT / 0.12f);
            panel.Place(0, PanelCy + Mathf.Round((1 - k) * (1 - k) * 10f));
            dim.color = new Color(1, 1, 1, 0.6f * k);
        }

        /// Bản Canvas: nút bánh răng / thẻ / nút trong bảng là Button của Unity UI; ở đây chỉ còn điều kiện mở + phím Esc.
        void UpdateView(Keyboard kb)
        {
            bool blocked = FishingController.Busy || OthersOpen || Islands.Travelling;
            if (!IsOpen)
            {
                if (Time.frameCount - openRequested <= 1)
                {
                    openRequested = -100;
                    UiKit.Consume();                      // chạm trúng nút: không thành lệnh đi dù đang bận
                    if (!blocked) Open();
                }
                view.SetGearBusy(blocked);
            }
            else
            {
                UiKit.Consume();                          // bảng đang mở: mọi cú chạm thuộc về bảng
                if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
            }
        }

        void Open() { IsOpen = true; openT = 0f; drawnMode = -1; if (view != null) { view.panel.Show(); view.Refresh(); } }
        void Close() { IsOpen = false; if (view != null) view.panel.Hide(); }

        void Tap(Vector2 sp)
        {
            Vector2 pp = sp - new Vector2(-W / 2f, PanelCy - H / 2f);
            if (pp.x < 0 || pp.y < 0 || pp.x >= W || pp.y >= H) { Close(); return; }      // chạm ra ngoài bảng: đóng
            if (UiKit.In(pp, InventoryArt.CloseRect, 2)) { Close(); return; }
            if (UiKit.In(pp, CardTap, 1)) SetMode(false);
            else if (UiKit.In(pp, CardJoy, 1)) SetMode(true);
            else if (UiKit.In(pp, TutRect, 2)) GameSettings.SetTutorial(!GameSettings.Tutorial);
            else if (TapAudio(pp)) GameAudio.Play(Sfx.UiClick);
        }

        /// Chạm vào phần âm thanh: trả về true nếu trúng nút nào.
        static bool TapAudio(Vector2 pp)
        {
            if (UiKit.In(pp, PrevRect, 2)) { GameAudio.Prev(); return true; }
            if (UiKit.In(pp, PlayRect, 2)) { GameAudio.TogglePause(); return true; }
            if (UiKit.In(pp, NextRect, 2)) { GameAudio.Next(); return true; }
            if (UiKit.In(pp, new RectInt(SeekRect.x, SeekRect.y - 4, SeekRect.width, SeekRect.height + 8), 0))
            {
                GameAudio.Seek((pp.x - SeekRect.x) / SeekRect.width);
                return true;
            }
            if (UiKit.In(pp, MusicIcon, 3)) { GameAudio.ToggleMusicMute(); return true; }
            if (UiKit.In(pp, SfxIcon, 3)) { GameAudio.ToggleSfxMute(); return true; }
            for (int i = 0; i < GameAudio.Levels - 1; i++)
            {
                if (UiKit.In(pp, VolBar(0, i), 1)) { GameAudio.SetMusicLevel(i + 1); return true; }
                if (UiKit.In(pp, VolBar(1, i), 1)) { GameAudio.SetSfxLevel(i + 1); return true; }
            }
            return false;
        }

        void SetMode(bool joystick)
        {
            if (GameSettings.UseJoystick == joystick) return;
            GameSettings.SetJoystick(joystick);
            // đổi cách điều khiển: huỷ lệnh đi / lái tự động đang dở
            if (player != null) player.ClearPath();
            if (Boat.Instance != null && !Boat.Instance.AutoHome) Boat.Instance.StopAuto();
        }

        // =====================================================================
        //  PIXEL ART
        // =====================================================================
        /// Nút bánh răng: khung như các nút HUD, bánh răng 8 răng sáng ở giữa.
        public static PixelCanvas ButtonArt()
        {
            var c = new PixelCanvas(BtnW, BtnH);
            Color32 fill = C(36, 50, 90), rim = C(78, 108, 168);
            c.Rect(2, 1, BtnW - 4, BtnH - 2, fill);
            c.Rect(1, 2, BtnW - 2, BtnH - 4, fill);
            c.Rect(2, 2, BtnW - 4, 1, rim); c.Rect(2, 2, 1, BtnH - 5, rim);
            c.Rect(2, BtnH - 3, BtnW - 4, 1, Mul(fill, 0.7f));
            Color32 gear = C(222, 230, 246), gearSh = C(150, 162, 196), hole = C(30, 40, 74);
            float cx = BtnW / 2f, cy = BtnH / 2f;
            for (int y = 0; y < BtnH; y++)
                for (int x = 0; x < BtnW; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    bool tooth = Mathf.Repeat(ang + Mathf.PI / 8f, Mathf.PI / 4f) < Mathf.PI / 8f;
                    bool body = d <= 3.7f || (tooth && d <= 5.2f);
                    if (!body) continue;
                    c.Set(x, y, d < 1.6f ? hole : (dx + dy > 1.5f ? gearSh : gear));
                }
            c.Outline(InventoryArt.Ink);
            return c;
        }

        /// Bảng cài đặt: tiêu đề + nút đóng, mục "Điều khiển" với 2 thẻ lựa chọn có hình minh hoạ.
        public static PixelCanvas PanelArt(bool joystick, bool tutorial = true)
        {
            var c = new PixelCanvas(W, H);
            InventoryArt.Window(c, InventoryArt.Frame);
            InventoryArt.Header(c, "Cài đặt", null, false);
            PixelFont.DrawShadowed(c, "Điều khiển", 8, 22, InventoryArt.TextMain, InventoryArt.Shadow);
            Card(c, CardTap, !joystick, "Chỉ điểm", "chạm · giữ", false);
            Card(c, CardJoy, joystick, "Joystick", "kéo cần", true);
            // dòng cuối: bật / tắt hướng dẫn
            PixelFont.DrawShadowed(c, "Hướng dẫn", 8, TutRect.y + 1, InventoryArt.TextMain, InventoryArt.Shadow);
            InventoryArt.Button(c, TutRect, tutorial ? C(62, 150, 84) : C(70, 74, 92), tutorial ? "Bật" : "Tắt",
                                tutorial ? InventoryArt.TextMain : C(170, 176, 196));
            AudioArt(c);
            return c;
        }

        // =====================================================================
        //  ÂM THANH – chỉ icon, không chữ
        // =====================================================================
        public static readonly Color32 IconC = C(226, 234, 250), IconDim = C(110, 120, 150), MusicC = C(96, 214, 190), SfxC = C(250, 204, 92);

        public static readonly Color32 DiscLabel0 = C(250, 132, 110), DiscLabel1 = C(120, 180, 255);

        /// Đĩa nhạc 12×12 tại (ox, oy) với màu nhãn cho trước.
        public static void DiscDraw(PixelCanvas c, int ox, int oy, Color32 label)
        {
            for (int y = 0; y < 12; y++)
                for (int x = 0; x < 12; x++)
                {
                    float dx = x - 5.5f, dy = y - 5.5f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 6f) continue;
                    Color32 col = d > 5.2f ? InventoryArt.Ink : d < 1f ? InventoryArt.Ink : d < 2.6f ? label : (((int)(d * 2f)) % 2 == 0 ? C(40, 44, 64) : C(58, 62, 86));
                    if (d >= 2.6f && d <= 5.2f && dx < -1f && dy < -1f && dx > dy - 2f && dx < dy + 2f) col = C(120, 126, 156);   // ánh sáng
                    c.Set(ox + x, oy + y, col);
                }
        }

        /// Nền thanh tiến độ (chưa có phần đã chạy) rộng w, cao 5, tại (x, y).
        public static void SeekBarDraw(PixelCanvas c, int x, int y, int w)
        {
            c.Rect(x, y, w, 5, InventoryArt.Ink);
            c.Rect(x + 1, y + 1, w - 2, 3, C(40, 46, 74));
        }

        /// Vạch ngăn mảnh giữa phần điều khiển và âm thanh (cao 1 px, x lẻ chẵn như vẽ cũ: vẽ ở các x chẵn của bảng, bắt đầu x = 10).
        public static PixelCanvas DividerArt()
        {
            var c = new PixelCanvas(W - 20, 1);
            for (int x = 10; x < W - 10; x++) if (x % 2 == 0) c.Set(x - 10, 0, InventoryArt.SlotEdge);
            return c;
        }

        /// Nút đóng đỏ 12×12 (như InventoryArt.Header).
        public static PixelCanvas CloseArt()
        {
            var c = new PixelCanvas(12, 12);
            c.Rect(1, 0, 10, 12, C(176, 52, 60));
            c.Rect(0, 1, 12, 10, C(176, 52, 60));
            c.Rect(1, 10, 10, 1, C(126, 30, 44));
            for (int i = 0; i < 6; i++) { c.Set(3 + i, 3 + i, InventoryArt.TextMain); c.Set(8 - i, 3 + i, InventoryArt.TextMain); }
            return c;
        }

        /// Dấu tích vàng ở góc thẻ đang chọn (9×10).
        public static PixelCanvas CheckArt()
        {
            var c = new PixelCanvas(9, 10);
            c.Rect(0, 1, 9, 8, InventoryArt.Gold);
            c.Rect(1, 0, 7, 10, InventoryArt.Gold);
            Color32 ink = C(40, 30, 10);
            c.Set(2, 5, ink); c.Set(3, 6, ink); c.Set(4, 7, ink); c.Set(5, 6, ink); c.Set(6, 5, ink); c.Set(7, 4, ink);
            return c;
        }

        static void AudioArt(PixelCanvas c)
        {
            // vạch ngăn mảnh
            for (int x = 10; x < W - 10; x++) if (x % 2 == 0) c.Set(x, 137, InventoryArt.SlotEdge);

            // đĩa nhạc: màu nhãn theo bài
            DiscDraw(c, DiscRect.x, DiscRect.y, GameAudio.Track == 0 ? DiscLabel0 : DiscLabel1);

            // thanh tiến độ
            var sr = SeekRect;
            SeekBarDraw(c, sr.x, sr.y, sr.width);
            int fill = Mathf.RoundToInt(GameAudio.Progress01 * (sr.width - 2));
            if (fill > 0) c.Rect(sr.x + 1, sr.y + 1, fill, sr.height - 2, MusicC);
            int hx = sr.x + 1 + fill;
            c.Rect(hx - 1, sr.y - 1, 3, sr.height + 2, IconC);                   // núm

            // ⏮ ⏯ ⏭
            IconButton(c, PrevRect); IconButton(c, PlayRect, true); IconButton(c, NextRect);
            PrevGlyph(c, PrevRect); NextGlyph(c, NextRect);
            if (GameAudio.Paused) PlayGlyph(c, PlayRect); else PauseGlyph(c, PlayRect);

            // âm lượng
            NoteIcon(c, MusicIcon, GameAudio.MusicLevel == 0);
            SpeakerIcon(c, SfxIcon, GameAudio.SfxLevel == 0);
            for (int i = 0; i < GameAudio.Levels - 1; i++)
            {
                VolumeBar(c, VolBar(0, i), i, GameAudio.MusicLevel > i, MusicC);
                VolumeBar(c, VolBar(1, i), i, GameAudio.SfxLevel > i, SfxC);
            }
        }

        public static void IconButton(PixelCanvas c, RectInt r, bool main = false)
        {
            Color32 fill = main ? C(62, 150, 120) : C(52, 64, 108), rim = main ? C(120, 220, 180) : C(90, 108, 160);
            c.Rect(r.x + 1, r.y, r.width - 2, r.height, InventoryArt.Ink);
            c.Rect(r.x, r.y + 1, r.width, r.height - 2, InventoryArt.Ink);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, fill);
            c.Rect(r.x + 2, r.y + 1, r.width - 4, 1, rim);
            c.Rect(r.x + 1, r.y + r.height - 2, r.width - 2, 1, Mul(fill, 0.7f));
        }

        static void Tri(PixelCanvas c, int x, int cy, int h, bool right, Color32 col)
        {
            for (int k = 0; k < h; k++)
                for (int y = cy - (h - 1 - k); y <= cy + (h - 1 - k); y++)
                    c.Set(right ? x + k : x - k, y, col);
        }

        public static void PlayGlyph(PixelCanvas c, RectInt r) { Tri(c, r.x + 8, r.y + r.height / 2, 5, true, IconC); }
        public static void PauseGlyph(PixelCanvas c, RectInt r)
        {
            int cy = r.y + r.height / 2;
            c.Rect(r.x + 7, cy - 4, 3, 8, IconC); c.Rect(r.x + 12, cy - 4, 3, 8, IconC);
        }
        public static void PrevGlyph(PixelCanvas c, RectInt r)
        {
            int cy = r.y + r.height / 2;
            c.Rect(r.x + 4, cy - 3, 2, 7, IconC);
            Tri(c, r.x + 10, cy, 4, false, IconC); Tri(c, r.x + 14, cy, 4, false, IconC);
        }
        public static void NextGlyph(PixelCanvas c, RectInt r)
        {
            int cy = r.y + r.height / 2;
            Tri(c, r.x + 4, cy, 4, true, IconC); Tri(c, r.x + 8, cy, 4, true, IconC);
            c.Rect(r.x + 12, cy - 3, 2, 7, IconC);
        }

        /// Nốt nhạc ♪ (tắt: gạch chéo đỏ).
        public static void NoteIcon(PixelCanvas c, RectInt r, bool muted)
        {
            Color32 col = muted ? IconDim : MusicC;
            int x = r.x, y = r.y;
            c.Rect(x + 6, y, 2, 9, col);                       // thân
            c.Rect(x + 8, y, 3, 2, col); c.Set(x + 10, y + 2, col);   // cờ
            c.Rect(x + 2, y + 8, 5, 3, col); c.Rect(x + 3, y + 7, 3, 5, col);   // đầu nốt
            if (muted) Slash(c, r);
        }

        /// Loa phát (tắt: gạch chéo đỏ).
        public static void SpeakerIcon(PixelCanvas c, RectInt r, bool muted)
        {
            Color32 col = muted ? IconDim : SfxC;
            int x = r.x, y = r.y;
            c.Rect(x, y + 4, 3, 4, col);
            for (int k = 0; k < 4; k++) c.Rect(x + 3 + k, y + 3 - k, 1, 6 + 2 * k, col);
            if (!muted)
            {
                c.Set(x + 9, y + 4, col); c.Set(x + 9, y + 7, col); c.Set(x + 10, y + 5, col); c.Set(x + 10, y + 6, col);
                c.Set(x + 11, y + 2, col); c.Set(x + 12, y + 3, col); c.Set(x + 12, y + 4, col); c.Set(x + 12, y + 7, col); c.Set(x + 12, y + 8, col); c.Set(x + 11, y + 9, col);
                c.Rect(x + 13, y + 5, 1, 2, col);
            }
            else Slash(c, r);
        }

        static void Slash(PixelCanvas c, RectInt r)
        {
            Color32 red = C(240, 84, 76);
            for (int k = 0; k < 12; k++) { c.Set(r.x + k, r.y + k, red); c.Set(r.x + k + 1, r.y + k, red); }
        }

        /// Cột âm lượng thứ i: cao dần (4 → 12 px), sáng màu khi đang bật.
        public static void VolumeBar(PixelCanvas c, RectInt r, int i, bool on, Color32 col)
        {
            int h = 6 + i * 3;                                   // 6 · 9 · 12 · 15
            int y0 = r.y + r.height - h;
            c.Rect(r.x + 2, y0, r.width - 4, h, InventoryArt.Ink);
            c.Rect(r.x + 3, y0 + 1, r.width - 6, h - 2, on ? col : C(44, 52, 82));
            if (on) c.Rect(r.x + 3, y0 + 1, r.width - 6, 1, Lerp(col, C(255, 255, 255), 0.45f));
        }

        /// Thân thẻ lựa chọn (khung + hình minh hoạ, KHÔNG chữ, KHÔNG dấu tích) 58×78 – để nướng thành PNG.
        public static PixelCanvas CardArt(bool joy, bool on)
        {
            var c = new PixelCanvas(CardTap.width, CardTap.height);
            CardBody(c, new RectInt(0, 0, CardTap.width, CardTap.height), on, joy);
            return c;
        }

        static void CardBody(PixelCanvas c, RectInt r, bool on, bool joy)
        {
            Color32 fill = on ? C(48, 62, 110) : InventoryArt.SlotBg, rim = on ? InventoryArt.Gold : InventoryArt.SlotEdge;
            c.Rect(r.x + 1, r.y, r.width - 2, r.height, rim);
            c.Rect(r.x, r.y + 1, r.width, r.height - 2, rim);
            c.Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2, fill);
            // khung minh hoạ
            var ill = new RectInt(r.x + 4, r.y + 4, r.width - 8, 44);
            c.Rect(ill.x, ill.y, ill.width, ill.height, on ? C(30, 74, 104) : C(26, 40, 66));
            for (int x = ill.x; x < ill.x + ill.width; x++)
                for (int y = ill.y; y < ill.y + ill.height; y++)
                    if (((x * 7 + y * 3) % 23) == 0) c.Set(x, y, on ? C(52, 102, 134) : C(36, 54, 84));   // gợn nước lấm tấm
            if (joy) JoystickIllus(c, ill, on); else TapIllus(c, ill, on);
        }

        static void Card(PixelCanvas c, RectInt r, bool on, string title, string sub, bool joy)
        {
            CardBody(c, r, on, joy);
            int tw = PixelFont.Measure(title);
            PixelFont.DrawShadowed(c, title, r.x + (r.width - tw) / 2, r.y + 50, on ? InventoryArt.Gold : InventoryArt.TextMain, InventoryArt.Shadow);
            int sw = PixelFont.Measure(sub);
            PixelFont.DrawShadowed(c, sub, r.x + (r.width - sw) / 2, r.y + 62, InventoryArt.TextDim, InventoryArt.Shadow);
            if (on)
            {
                // dấu tích góc trên phải
                int bx = r.x + r.width - 9, by = r.y - 2;
                c.Rect(bx, by, 9, 8, InventoryArt.Gold);
                c.Rect(bx + 1, by - 1, 7, 10, InventoryArt.Gold);
                Color32 ink = C(40, 30, 10);
                c.Set(bx + 2, by + 4, ink); c.Set(bx + 3, by + 5, ink); c.Set(bx + 4, by + 6, ink);
                c.Set(bx + 5, by + 5, ink); c.Set(bx + 6, by + 4, ink); c.Set(bx + 7, by + 3, ink);
            }
        }

        /// Chỉ điểm: người nhỏ – hàng chấm – vòng đích.
        static void TapIllus(PixelCanvas c, RectInt a, bool on)
        {
            Color32 ink = C(255, 246, 222), dimc = C(170, 180, 206);
            // người nhỏ (dưới trái)
            int px = a.x + 9, py = a.y + 33;
            c.Rect(px - 1, py - 8, 3, 3, C(244, 200, 160));      // đầu
            c.Rect(px - 2, py - 9, 5, 2, C(150, 50, 40));        // tóc
            c.Rect(px - 2, py - 5, 5, 4, C(236, 186, 48));       // áo
            c.Rect(px - 1, py - 1, 1, 2, C(60, 70, 110)); c.Rect(px + 1, py - 1, 1, 2, C(60, 70, 110));
            // vòng đích (trên phải)
            int tx = a.x + a.width - 13, ty = a.y + 15;
            for (int t = 0; t < 48; t++)
            {
                float ang = t * Mathf.PI * 2f / 48f;
                c.Set(tx + Mathf.RoundToInt(Mathf.Cos(ang) * 7f), ty + Mathf.RoundToInt(Mathf.Sin(ang) * 3.5f), on ? ink : dimc);
            }
            c.Set(tx, ty, on ? ink : dimc); c.Set(tx + 1, ty, on ? ink : dimc);
            // hàng chấm nối người → đích
            for (int i = 1; i <= 5; i++)
            {
                float k = i / 6f;
                int x = Mathf.RoundToInt(Mathf.Lerp(px + 3, tx - 7, k)), y = Mathf.RoundToInt(Mathf.Lerp(py - 4, ty + 2, k));
                c.Set(x, y, on ? ink : dimc); c.Set(x + 1, y, on ? ink : dimc);
            }
        }

        /// Joystick: đế tròn có 4 mũi tên, núm lệch lên phải.
        static void JoystickIllus(PixelCanvas c, RectInt a, bool on)
        {
            float cx = a.x + a.width / 2f, cy = a.y + a.height / 2f;
            Color32 ring = on ? C(130, 170, 236) : C(90, 112, 160), fillc = on ? C(26, 34, 66) : C(22, 28, 52), arrow = on ? C(200, 226, 255) : C(120, 140, 180);
            for (int y = a.y; y < a.y + a.height; y++)
                for (int x = a.x; x < a.x + a.width; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 17f) continue;
                    c.Set(x, y, d > 15f ? ring : fillc);
                }
            int m0 = Mathf.RoundToInt(cx), n0 = Mathf.RoundToInt(cy);
            for (int k = 0; k < 3; k++)
                for (int w = -k; w <= k; w++)
                {
                    c.Set(m0 + w, n0 - 13 + k, arrow); c.Set(m0 + w, n0 + 12 - k, arrow);
                    c.Set(m0 - 13 + k, n0 + w, arrow); c.Set(m0 + 12 - k, n0 + w, arrow);
                }
            // núm (lệch lên phải – đang kéo)
            float kx = cx + 5f, ky = cy - 5f;
            Color32 body = on ? C(236, 194, 82) : C(170, 178, 204), hi = on ? C(255, 240, 180) : C(220, 226, 244), sh = on ? C(184, 132, 44) : C(120, 130, 164);
            for (int y = a.y; y < a.y + a.height; y++)
                for (int x = a.x; x < a.x + a.width; x++)
                {
                    float dx = x + 0.5f - kx, dy = y + 0.5f - ky, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 6.5f) continue;
                    float lit = (-dx - dy) / 8f;
                    c.Set(x, y, lit > 0.3f ? hi : lit < -0.3f ? sh : body);
                }
        }
    }
}
