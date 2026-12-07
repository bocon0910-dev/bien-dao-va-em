using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Beach.Fishing;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// <summary>
    /// Giao diện nhiệm vụ + hướng dẫn:
    ///  - Thẻ nhiệm vụ nhỏ góc trên trái (dưới ô tiền; lái thuyền thì tụt xuống dưới thanh máu): icon, tên, nơi làm, tiến độ.
    ///    Xong nhiệm vụ: thẻ hiện "Hoàn thành!" + tiền thưởng rồi nhiệm vụ mới trượt vào.
    ///  - Mũi tên xanh nhấp nhô trên mục tiêu (mép nước, NPC, thuyền); mục tiêu ngoài màn hình → mũi tên ở mép màn hình.
    ///  - Hướng dẫn (tắt được trong Cài đặt): bàn tay chỉ vào nút cần bấm + một dòng mẹo ngắn;
    ///    con cá đầu tiên: cá nhỏ, kéo yếu và chậm (không giật) để kịp đọc cách kéo – không làm chậm cả game.
    ///  - Hộp thoại thuyền trưởng (chân dung + chữ hiện dần): chào mừng lúc mới vào game, lời chúc khi xong hết nhiệm vụ.
    /// Chạy sau SettingsUI, trước các bảng khác: cú chạm vào thẻ / hộp thoại không lọt xuống thành lệnh đi.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class QuestUI : MonoBehaviour
    {
        [Header("File dữ liệu (bấm vào ô để tới file)")]
        [Tooltip("Chuỗi nhiệm vụ + lời chào / lời kết của thuyền trưởng (Assets/Data/QuestDatabase.asset). Mỗi nhiệm vụ một file trong Assets/Data/Quests.")]
        [SerializeField] QuestDatabase questDatabase;
        public QuestDatabase QuestDb => questDatabase;

        public const int CardW = 100, CardMaxH = 50, RowH = 11;
        public const int DlgW = 172, DlgH = 56, DlgTextX = 40, DlgTextW = DlgW - DlgTextX - 6;
        const int OrderCard = 3149, OrderArrow = 3153, OrderHand = 3430, OrderTip = 3431, OrderDim = 3436, OrderDialog = 3440;
        const int ArrowSize = 11, ArrowDirs = 8;


        static readonly Color32 Mint = C(120, 236, 150), MintDark = C(46, 150, 92), PlaceCol = C(140, 206, 236);
        static readonly Color32 TipCol = C(255, 238, 150);


        PlayerController player;
        Camera cam;
        UiKit.Surface card, dialog;
        PixelCanvas cardC, dlgC;
        SpriteRenderer arrow, hand, tip, dim;
        Sprite[] arrowSprites;
        Sprite handUp, handDown;
        PixelCanvas[] icons;
        QuestView view;            // thẻ / mũi tên / bàn tay / mẹo trên Canvas (UI/View/Quest); không có thì vẽ bằng code cũ
        DialogView dlgView;        // hộp thoại trên Canvas (UI/View/Dialog); không có thì vẽ bằng code cũ
        readonly Dictionary<string, Sprite> faceFallback = new Dictionary<string, Sprite>();
        readonly Dictionary<string, PixelCanvas> faceCanvas = new Dictionary<string, PixelCanvas>();
        readonly Dictionary<string, Sprite> textCache = new Dictionary<string, Sprite>();

        // ---- thẻ ----
        long drawnKey = long.MinValue;
        int cardH = 25;
        readonly Queue<QuestDef> doneQueue = new Queue<QuestDef>();
        QuestDef showingDone;
        float doneT, slideT = 1f, startT;
        bool cardVisible;

        // ---- hộp thoại ----
        readonly List<string[]> pages = new List<string[]>();
        int page;
        float revealT, dlgOpenT;
        bool dialogOpen, farewell, wasLocked;
        int dlgDrawn = -1;

        // ---- mép nước (nhiệm vụ câu cá trên bờ) ----
        List<Vector2> shore;

        public static bool DialogOpen { get; private set; }
        /// Đang nói chuyện với ai (null = không) – NPC dùng để đổi khung hình "đang nói".
        public static string TalkingWith { get; private set; }
        string speaker = "Thuyền trưởng";
        PixelCanvas talkA, talkB;
        string talkId;
        bool npcTalk;

        /// Mở hộp thoại với một NPC bất kỳ (tên, các câu, chân dung thường / đang nói).
        public static void Talk(string who, string[] text, PixelCanvas portraitIdle, PixelCanvas portraitTalk)
        {
            var q = instance;
            if (q == null || q.dialogOpen) return;
            q.OpenDialog(text, false);
            q.speaker = who; q.talkA = portraitIdle; q.talkB = portraitTalk; q.talkId = null; q.npcTalk = true;
            TalkingWith = who;
        }

        /// Mở hộp thoại theo file hội thoại (người nói + chân dung + các câu nằm trong file).
        public static void Talk(DialogueAsset d)
        {
            if (d == null) { Debug.LogError("[BienDao] Ô hội thoại đang trống (kéo file trong Assets/Data/Dialogues vào)."); return; }
            Talk(d.speaker, d.lines, d.portraitId);
        }

        /// Mở hộp thoại với NPC có chân dung trong PortraitAsset (Assets/Resources/UI/Portraits.asset), vd. "khai", "captain".
        public static void Talk(string who, string[] text, string portraitId)
        {
            var q = instance;
            if (q == null || q.dialogOpen) return;
            q.OpenDialog(text, false);
            q.speaker = who; q.talkA = q.talkB = null; q.talkId = portraitId; q.npcTalk = true;
            TalkingWith = who;
        }
        static QuestUI instance;

        // =====================================================================
        public void Build(PlayerController p, Camera camera, Material unlit)
        {
            instance = this;
            player = p; cam = camera;
            ConfirmDialog.ExternalModal = false;
            DialogOpen = false;

            view = QuestView.Instance;
            dlgView = DialogView.Instance;
            if (dlgView != null) dlgView.Hide();
            else
            {
                dialog = new UiKit.Surface("CaptainDialog", DlgW, DlgH, cam.transform, unlit, OrderDialog);
                dlgC = new PixelCanvas(DlgW, DlgH);
                dim = UiKit.Dim(cam.transform, unlit, OrderDim);
            }
            if (view == null)
            {
                // Canvas chưa dựng (menu BienDao/Dựng lại (đã chạy)/Giao diện/7): vẽ bằng code cũ
                card = new UiKit.Surface("QuestCard", CardW, CardMaxH, cam.transform, unlit, OrderCard);
                cardC = new PixelCanvas(CardW, CardMaxH);
                arrow = UiKit.NewSr("QuestArrow", cam.transform, unlit, OrderArrow);
                hand = UiKit.NewSr("TutorialHand", cam.transform, unlit, OrderHand);
                tip = UiKit.NewSr("TutorialTip", cam.transform, unlit, OrderTip);

                arrowSprites = new Sprite[ArrowDirs];
                for (int d = 0; d < ArrowDirs; d++) arrowSprites[d] = ArrowCanvas(d).ToSprite(ArrowSize / 2, ArrowSize / 2);     // neo nguyên pixel
                handUp = QuestArt.Hand(false).ToSprite(QuestArt.HandW / 2f, QuestArt.HandH / 2f);
                handDown = QuestArt.Hand(true).ToSprite(QuestArt.HandW / 2f, QuestArt.HandH / 2f);
                icons = new PixelCanvas[10];
                for (int i = 0; i < icons.Length; i++) icons[i] = QuestArt.Icon((QuestIcon)i);
            }

            Quests.Completed += OnCompleted;
        }

        void OnDestroy()
        {
            Quests.Completed -= OnCompleted;
            ConfirmDialog.ExternalModal = false;
            DialogOpen = false;
            Time.timeScale = 1f;            // phòng hờ (domain reload đang tắt: giá trị cũ có thể còn sót giữa các lần Play)
        }

        void OnCompleted(QuestDef q)
        {
            if (q.Kind != QuestKind.Welcome) doneQueue.Enqueue(q);
        }

        /// Các bảng khác đang mở (không tính hộp thoại của chính QuestUI).
        static bool PanelsOpen => InventoryUI.IsOpen || ShopUI.IsOpen || UpgradeUI.IsOpen || BoatShopUI.IsOpen || FerryUI.IsOpen
                                  || ConfirmDialog.Asking || AlbumUI.IsOpen || SettingsUI.IsOpen || AchievementUI.IsOpen || AquariumUI.Inside;

        // =====================================================================
        void Update()
        {
            if (player == null || cam == null) return;
            float udt = Time.unscaledDeltaTime;
            startT = BeachGame.Continued ? startT + udt : 0f;     // bản web: đếm từ lúc bấm "Bấm để tiếp tục" ở màn hình loading
            if (!dialogOpen && !Quests.Is(QuestKind.Welcome)) Quests.Check();

            UpdateDialog(udt);
            bool panels = PanelsOpen || dialogOpen;
            UpdateCard(udt, panels);
            UpdateArrow(panels);
            UpdateGuide(panels);
        }

        // =====================================================================
        //  CỬA SỔ "CÁCH KÉO CÁ" (con cá đầu tiên cắn câu: game dừng hẳn, nền tối)
        // =====================================================================
        // =====================================================================
        //  HỘP THOẠI THUYỀN TRƯỞNG
        // =====================================================================
        void UpdateDialog(float udt)
        {
            if (!dialogOpen)
            {
                bool calm = !Islands.Travelling && !FishingController.Busy && !PanelsOpen;
                if (calm && Quests.Is(QuestKind.Welcome) && startT > 0.8f) OpenCaptain(questDatabase != null ? questDatabase.welcome : null, false);
                else if (calm && Quests.AllDone && !Quests.FarewellSaid && showingDone == null && doneQueue.Count == 0) OpenCaptain(questDatabase != null ? questDatabase.farewell : null, true);
                if (!dialogOpen)
                {
                    if (dlgView != null) { if (dlgView.panel.Shown) dlgView.Hide(); }
                    else { dialog.Sr.enabled = false; dim.enabled = false; }
                    return;
                }
            }

            UiKit.Consume();                       // hộp thoại đang mở: mọi cú chạm thuộc về hộp thoại
            dlgOpenT += udt;
            revealT += udt;
            var lines = pages[page];
            int total = 0;
            foreach (var l in lines) total += l.Length;
            int shown = Mathf.Min(total, Mathf.FloorToInt(revealT * 42f));

            var kb = Keyboard.current;
            bool tap = FishingController.PointerPressed(out _)
                       || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame));
            if (tap && dlgOpenT > 0.3f)
            {
                if (shown < total) { revealT = 99f; shown = total; }
                else
                {
                    page++;
                    revealT = 0f;
                    shown = 0;
                    if (page >= pages.Count) { CloseDialog(); return; }
                    lines = pages[page];
                    total = 0;
                    foreach (var l in lines) total += l.Length;
                }
            }

            // ---- vẽ ----
            bool talking = shown < total && Mathf.FloorToInt(revealT / 0.11f) % 2 == 0;
            bool more = shown >= total && Mathf.FloorToInt(Time.unscaledTime * 2.5f) % 2 == 0;
            int key = page * 100000 + shown * 4 + (talking ? 1 : 0) + (more ? 2 : 0);
            if (dlgView != null)
            {
                if (key != dlgDrawn)
                {
                    dlgView.Draw(speaker, lines, shown, FaceSprite(talking), more);
                    dlgDrawn = key;
                }
                if (!dlgView.panel.Shown) dlgView.Show();        // UiPanel lo phần trượt vào + lớp tối
                return;
            }
            if (key != dlgDrawn)
            {
                DrawDialog(dlgC, lines, shown, talking, more, FaceCanvas(false), FaceCanvas(true), speaker);
                dialog.Draw(dlgC);
                dlgDrawn = key;
            }
            float k = Mathf.Clamp01(dlgOpenT / 0.18f);
            float halfH = UiKit.HalfH(cam);
            dialog.Sr.enabled = true;
            dialog.Place(0, halfH - 14 - DlgH / 2f + Mathf.Round((1 - k) * (1 - k) * 16f));
            dim.enabled = true;
            dim.color = new Color(1, 1, 1, 0.35f * k);
        }

        string FaceId => talkId ?? "captain";

        /// Chân dung PNG (PortraitAsset); thiếu asset thì tạm dựng từ hình vẽ code cũ.
        Sprite FaceSprite(bool talking)
        {
            var sp = PortraitAsset.Get(FaceId, talking);
            if (sp != null) return sp;
            string key = FaceId + (talking ? "+" : "-");
            if (!faceFallback.TryGetValue(key, out sp))
            {
                var c = FaceCanvas(talking);
                sp = c != null ? c.ToSprite(c.W / 2f, c.H / 2f) : null;
                faceFallback[key] = sp;
            }
            return sp;
        }

        /// Chân dung vẽ bằng code (đường cũ / dự phòng).
        PixelCanvas FaceCanvas(bool talking)
        {
            if (npcTalk && talkA != null) return talking ? talkB : talkA;
            string id = FaceId, key = id + (talking ? "+" : "-");
            if (!faceCanvas.TryGetValue(key, out var c))
            {
                c = id == "khai" ? BeachArt.KhaiPortrait(talking) : QuestArt.CaptainPortrait(talking);
                faceCanvas[key] = c;
            }
            return c;
        }

        /// Lời chào / lời kết của thuyền trưởng (file trong Quest Database). Ô trống → báo đỏ và bỏ qua đoạn thoại để chuỗi nhiệm vụ không kẹt.
        void OpenCaptain(DialogueAsset d, bool isFarewell)
        {
            if (d == null)
            {
                Debug.LogError("[BienDao] Quest Database → " + (isFarewell ? "Farewell" : "Welcome") + " đang trống: bỏ qua đoạn thoại của thuyền trưởng.", questDatabase);
                if (isFarewell) Quests.SayFarewell(); else Quests.WelcomeDone();
                return;
            }
            OpenDialog(d.lines, isFarewell);
            speaker = d.speaker; talkId = d.portraitId;
        }

        void OpenDialog(string[] text, bool isFarewell)
        {
            pages.Clear();
            // câu dài hơn 3 dòng: tách sang trang sau (chạm để tiếp) thay vì dồn chữ thừa vào dòng cuối (tràn khung)
            foreach (var s in text)
            {
                var all = Wrap(s, DlgTextW, int.MaxValue);
                for (int i = 0; i < all.Length; i += 3)
                    pages.Add(all.Skip(i).Take(3).ToArray());
            }
            page = 0; revealT = 0f; dlgOpenT = 0f; dlgDrawn = -1;
            farewell = isFarewell;
            speaker = "Thuyền trưởng"; npcTalk = false; talkId = null; TalkingWith = null;
            dialogOpen = true;
            DialogOpen = true;
            ConfirmDialog.ExternalModal = true;
            wasLocked = player.Locked;
            player.Locked = true;
            player.ClearPath();
            UiKit.Consume();
        }

        void CloseDialog()
        {
            dialogOpen = false;
            DialogOpen = false;
            ConfirmDialog.ExternalModal = false;
            player.Locked = wasLocked;
            if (dlgView != null) dlgView.Hide();
            else { dialog.Sr.enabled = false; dim.enabled = false; }
            TalkingWith = null;
            if (npcTalk) { npcTalk = false; slideT = 0f; return; }       // NPC khác: không đụng tới nhiệm vụ
            if (farewell) Quests.SayFarewell();
            else Quests.WelcomeDone();
            slideT = 0f;
        }

        /// Ngắt câu thành các dòng vừa maxW px (tối đa maxLines dòng).
        public static string[] Wrap(string s, int maxW, int maxLines)
        {
            var lines = new List<string>();
            string cur = "";
            foreach (var w in s.Split(' '))
            {
                string t = cur.Length == 0 ? w : cur + " " + w;
                if (PixelFont.Measure(t) <= maxW || cur.Length == 0) cur = t;
                else { lines.Add(cur); cur = w; }
            }
            if (cur.Length > 0) lines.Add(cur);
            while (lines.Count > maxLines) { lines[maxLines - 1] += " " + lines[maxLines]; lines.RemoveAt(maxLines); }
            return lines.ToArray();
        }

        /// Vẽ hộp thoại (tĩnh – công cụ xem trước ngoài Unity cũng gọi được).
        public static void DrawDialog(PixelCanvas c, string[] lines, int shown, bool talking, bool more, PixelCanvas portraitA, PixelCanvas portraitB,
                                      string who = "Thuyền trưởng")
        {
            c.Clear();
            InventoryArt.Window(c, C(200, 160, 70));
            Blit(c, talking ? portraitB : portraitA, 6, (DlgH - QuestArt.PortraitSize) / 2);
            PixelFont.DrawShadowed(c, who, DlgTextX, 3, InventoryArt.Gold, InventoryArt.Shadow);
            int left = shown;
            for (int i = 0; i < lines.Length; i++)
            {
                if (left <= 0) break;
                string l = lines[i].Length <= left ? lines[i] : lines[i].Substring(0, left);
                left -= lines[i].Length;
                PixelFont.DrawShadowed(c, l, DlgTextX, 15 + i * 12, InventoryArt.TextMain, InventoryArt.Shadow);
            }
            if (more)
            {
                // tam giác nhỏ góc dưới phải: chạm để tiếp
                int x = DlgW - 11, y = DlgH - 9;
                for (int r = 0; r < 4; r++) c.Rect(x + r, y + r, 7 - r * 2, 1, InventoryArt.Gold);
            }
        }

        // =====================================================================
        //  THẺ NHIỆM VỤ
        // =====================================================================
        void UpdateCard(float udt, bool panels)
        {
            if (showingDone == null && doneQueue.Count > 0) { showingDone = doneQueue.Dequeue(); doneT = 0f; }
            var q = showingDone ?? Quests.Current;
            bool show = q != null && (showingDone != null || q.Kind != QuestKind.Welcome)
                        && !panels && !Islands.Travelling && !SeaHud.BannerShown && !TapMove.HomeLabelShown;
            cardVisible = show;
            if (view != null) { if (!show) view.HideCard(); }
            else card.Sr.enabled = show;
            if (!show) return;

            if (showingDone != null)
            {
                doneT += udt;
                if (doneT >= 2.2f) { showingDone = null; slideT = 0f; if (view != null) view.HideCard(); else card.Sr.enabled = false; return; }
            }
            slideT += udt;

            long key = CardKey(q);
            if (key != drawnKey)
            {
                if (view != null)
                {
                    var rows = new List<Row>();
                    CardInfo(q, showingDone != null, out var ic, out var title, out var place, rows);
                    var data = new QuestView.Row[rows.Count];
                    for (int i = 0; i < data.Length; i++) data[i] = new QuestView.Row { text = rows[i].Text, frac = rows[i].Frac, money = rows[i].Money };
                    view.SetCard((int)ic, title, place, showingDone != null, data);
                    cardH = 25 + rows.Count * RowH;
                }
                else
                {
                    cardH = DrawCard(cardC, q, showingDone != null, icons);
                    card.Draw(cardC);
                }
                drawnKey = key;
            }

            float top = UiKit.HudTop(cam) + InventoryArt.MoneyH + 3 + UiKit.DiamondRowH;     // thanh máu thuyền đã lên hàng trên: trên biển cũng sát như trên bờ
            float k = Mathf.Clamp01(slideT / 0.22f);
            float slide = Mathf.Round((1 - k) * (1 - k) * -(CardW + 8));
            float cx = -BeachLayout.RefW / 2f + 4 + CardW / 2f + slide;
            // vừa xong: nháy sáng vài lần
            float a = showingDone != null && doneT < 0.5f && Mathf.FloorToInt(doneT * 10f) % 2 == 1 ? 0.6f : 1f;
            if (view != null) { view.PlaceCard(slide, a); return; }       // thẻ Canvas chặn cú chạm tự động (Image bắt chạm)
            card.Place(cx, top + CardMaxH / 2f);
            card.Sr.color = new Color(1, 1, 1, a);

            // chạm vào thẻ: nuốt cú chạm (không thành lệnh đi)
            if (FishingController.PointerPressed(out Vector2 scr))
            {
                Vector2 sp = UiKit.ScreenPx(cam, scr);
                float left = cx - CardW / 2f;
                if (sp.x >= left && sp.x < left + CardW && sp.y >= top && sp.y < top + cardH) UiKit.Consume();
            }
        }

        long CardKey(QuestDef q)
        {
            long k = Quests.Index * 7L + (showingDone != null ? 3 : 0);
            k = k * 1000 + Quests.Have;
            if (Quests.Cost > 0) k = k * 1000003L + Mathf.Min(Progress.Money, Quests.Cost);
            if (q.Kind == QuestKind.UnlockIce) k = k * 101 + Progress.CaughtSpeciesCount;
            if (showingDone != null) k = k * 31 + System.Array.IndexOf(Quests.All, showingDone);
            return k;
        }

        struct Row { public string Text; public float Frac; public bool Money; }

        /// Vẽ thẻ nhiệm vụ, trả về chiều cao phần có nội dung (tĩnh – xem trước ngoài Unity).
        public static int DrawCard(PixelCanvas c, QuestDef q, bool done, PixelCanvas[] icons)
        {
            c.Clear();
            var rows = new List<Row>();
            CardInfo(q, done, out var icon, out var title, out var place, rows);
            return DrawCardArt(c, done, icons, icon, title, place, rows);
        }

        /// Nội dung thẻ (dùng chung cho thẻ Canvas và thẻ vẽ code).
        static void CardInfo(QuestDef q, bool done, out QuestIcon icon, out string title, out string place, List<Row> rows)
        {
            if (done)
            {
                icon = QuestIcon.Check;
                title = "Hoàn thành!";
                place = q.Title;
                if (q.Reward > 0) rows.Add(new Row { Text = "+" + InventoryArt.Money(q.Reward) + " xu", Frac = -1f, Money = true });
            }
            else
            {
                icon = q.Icon;
                title = q.Title;
                place = Place(q);
                switch (q.Kind)
                {
                    case QuestKind.Catch:
                    case QuestKind.CatchOnBoat:
                    case QuestKind.Hunt:
                        rows.Add(new Row { Text = Quests.Have + "/" + q.Need, Frac = Quests.Have / (float)q.Need });
                        break;
                    case QuestKind.UnlockIce:
                        rows.Add(new Row { Text = Mathf.Min(Progress.CaughtSpeciesCount, Progress.IceSpeciesNeeded) + "/" + Progress.IceSpeciesNeeded + " loài",
                                           Frac = Progress.CaughtSpeciesCount / (float)Progress.IceSpeciesNeeded });
                        rows.Add(MoneyRow(Quests.Cost));
                        break;
                    case QuestKind.OwnBoat:
                    case QuestKind.Harpoon:
                    case QuestKind.RodUpgrade:
                        rows.Add(MoneyRow(Quests.Cost));
                        break;
                }
            }
        }

        static int DrawCardArt(PixelCanvas c, bool done, PixelCanvas[] icons, QuestIcon icon, string title, string place, List<Row> rows)
        {
            int cardH = 25 + rows.Count * RowH;
            Color32 border = done ? InventoryArt.Gold : InventoryArt.Frame;
            c.Rect(1, 0, CardW - 2, cardH, border);
            c.Rect(0, 1, CardW, cardH - 2, border);
            c.Rect(1, 1, CardW - 2, cardH - 2, C(20, 24, 46, 238));
            c.Rect(2, 1, CardW - 4, 1, Lerp(border, C(255, 255, 255), 0.25f));

            Blit(c, icons[(int)icon], 3, 3);
            PixelFont.DrawShadowed(c, title, 17, 1, done ? InventoryArt.Gold : InventoryArt.TextMain, InventoryArt.Shadow);
            PixelFont.DrawShadowed(c, place, 4, 12, done ? InventoryArt.TextDim : PlaceCol, InventoryArt.Shadow);

            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                int top = 24 + i * RowH - 1;
                int tw = PixelFont.Measure(r.Text);
                Color32 tc = r.Money ? InventoryArt.Gold : r.Frac >= 1f ? Mint : InventoryArt.TextMain;
                if (r.Frac < 0f)
                {
                    PixelFont.DrawShadowed(c, r.Text, 4, top, tc, InventoryArt.Shadow);
                    continue;
                }
                PixelFont.DrawShadowed(c, r.Text, CardW - 5 - tw, top, tc, InventoryArt.Shadow);
                int bx = 4, bw = CardW - 5 - tw - 4 - bx, by = top + 6;
                if (bw < 6) continue;
                c.Rect(bx, by, bw, 4, C(10, 12, 24));
                int fw = Mathf.RoundToInt((bw - 2) * Mathf.Clamp01(r.Frac));
                Color32 fill = r.Money ? InventoryArt.Gold : Mint;
                if (fw > 0)
                {
                    c.Rect(bx + 1, by + 1, fw, 2, fill);
                    c.Rect(bx + 1, by + 1, fw, 1, Lerp(fill, C(255, 255, 255), 0.4f));
                }
            }
            return cardH;
        }

        static Row MoneyRow(int cost)
        {
            int have = Mathf.Min(Progress.Money, cost);
            return new Row { Text = Short(have) + "/" + Short(cost) + " xu", Frac = cost > 0 ? have / (float)cost : 1f, Money = true };
        }

        /// 3.200 · 15k · 52,3k – số tiền gọn cho thẻ nhỏ.
        static string Short(int v)
        {
            if (v < 10000) return InventoryArt.Money(v);
            if (v % 1000 == 0) return InventoryArt.Money(v / 1000) + "k";
            return (v / 1000f).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "k";
        }

        /// Nơi làm nhiệm vụ (dòng 2 của thẻ). Quá dài thì rút gọn còn tên người.
        static string Place(QuestDef q)
        {
            string s, shortS;
            switch (q.Kind)
            {
                case QuestKind.Catch: return "Mép nước";
                case QuestKind.Sell: s = Islands.Buyer + " · sạp cá"; shortS = Islands.Buyer; break;
                case QuestKind.RodUpgrade:
                case QuestKind.Harpoon: s = Islands.Smith + " · nhà bè"; shortS = Islands.Smith; break;
                case QuestKind.CatchOnBoat: return "Trên thuyền";
                case QuestKind.OwnBoat: s = "Chú Sáu · bến nhỏ"; shortS = "Chú Sáu"; break;
                case QuestKind.Hunt: return "Biển khơi trở ra";
                case QuestKind.UnlockIce: return "Thuyền trưởng";
                default: return "";
            }
            return PixelFont.Measure(s) <= CardW - 8 ? s : shortS;
        }

        // =====================================================================
        //  MŨI TÊN CHỈ ĐƯỜNG
        // =====================================================================
        void UpdateArrow(bool panels)
        {
            if (view == null) arrow.enabled = false;           // thẻ Canvas: QuestView tự ẩn khi khung hình này không đặt lại
            if (panels || Islands.Travelling || showingDone != null) return;
            if (!Target(out Vector2 map, out float lift, out float nearR, out bool edgeOnly)) return;
            Vector2 p = player.MapPos;
            if (nearR > 0f && Vector2.Distance(p, map) < nearR) return;

            Vector2 camMap = BeachLayout.ToMap(cam.transform.position);
            float halfW = BeachLayout.RefW / 2f, halfH = UiKit.HalfH(cam);
            Vector2 d = map + new Vector2(0, -lift) - camMap;
            float topLimit = UiKit.HudTop(cam) + 20;
            bool onScreen = d.x > -halfW + 8 && d.x < halfW - 8 && d.y > topLimit && d.y < halfH - 8;
            float t = Time.unscaledTime;
            if (onScreen)
            {
                if (edgeOnly) return;
                float hop = Mathf.Round(Mathf.Abs(Mathf.Sin(t * 4.2f)) * 4f);
                ArrowAt(2, d.x, d.y - ArrowSize / 2f - hop);
                return;
            }

            // ngoài màn hình: mũi tên ở mép, chỉ về phía mục tiêu (giống mũi tên cá mập nhưng màu xanh, không nháy)
            float left = -halfW + 9, right = halfW - 9, top = UiKit.HudTop(cam) + 52 + UiKit.DiamondRowH, bottom = halfH - 14;
            Vector2 dir = map - p;
            Vector2 from = p - camMap;           // tia đi từ nhân vật
            float kx = dir.x > 0 ? (right - from.x) / dir.x : dir.x < 0 ? (left - from.x) / dir.x : float.MaxValue;
            float ky = dir.y > 0 ? (bottom - from.y) / dir.y : dir.y < 0 ? (top - from.y) / dir.y : float.MaxValue;
            Vector2 e = from + dir * Mathf.Max(0f, Mathf.Min(kx, ky));
            e.x = Mathf.Clamp(e.x, left, right);
            e.y = Mathf.Clamp(e.y, top, bottom);
            float colTop = UiKit.SideColTop(cam);
            if (e.x > UiKit.SideColLeft - 6f && e.y > UiKit.SideColTopAll(cam) - 6f && e.y < colTop + UiKit.SideColFullH + 6f) e.x = UiKit.SideColLeft - 8f;
            float ang = Mathf.Atan2(dir.y, dir.x);
            int di = ((Mathf.RoundToInt(ang / (Mathf.PI * 2f) * ArrowDirs) % ArrowDirs) + ArrowDirs) % ArrowDirs;
            float push = Mathf.Round(Mathf.Abs(Mathf.Sin(t * 4.2f)) * 2f);
            Vector2 nd = new Vector2(Mathf.Cos(di * Mathf.PI / 4f), Mathf.Sin(di * Mathf.PI / 4f));
            ArrowAt(di, e.x + nd.x * push, e.y + nd.y * push);
        }

        void ArrowAt(int dir, float x, float y)
        {
            if (view != null) { view.SetArrow(dir, x, y); return; }
            arrow.sprite = arrowSprites[dir];
            PlaceUi(arrow, x, y);
            arrow.color = Color.white;
            arrow.enabled = true;
        }

        /// Mục tiêu của nhiệm vụ đang làm (toạ độ map). lift: đặt mũi tên cao hơn mục tiêu bao nhiêu px;
        /// nearR: tới gần hơn thì ẩn mũi tên; edgeOnly: chỉ hiện mũi tên ở mép (mục tiêu là cả một vùng biển).
        bool Target(out Vector2 map, out float lift, out float nearR, out bool edgeOnly)
        {
            map = default; lift = 30f; nearR = 24f; edgeOnly = false;
            var q = Quests.Current;
            if (q == null || q.Kind == QuestKind.Welcome) return false;
            var boat = Boat.Instance;
            bool inBoat = boat != null && boat.InBoat;
            switch (q.Kind)
            {
                case QuestKind.Catch:
                    if (inBoat || FishingController.Busy || FishingController.BadgeShown) return false;
                    if (!NearestShore(out map)) return false;
                    lift = 4f; nearR = 3f;
                    return true;

                case QuestKind.Sell:
                    if (inBoat || Backpack.Fish.Count == 0) return false;
                    map = ShopUI.NpcPos; lift = Lift(SpotRole.Shop, lift);
                    return true;

                case QuestKind.RodUpgrade:
                    if (inBoat || Progress.CheapestRodToBuy < 0 || Progress.Money < Progress.Rods[Progress.CheapestRodToBuy].Price) return false;
                    map = UpgradeUI.SmithPos; lift = Lift(SpotRole.Upgrade, 24f);
                    return true;

                case QuestKind.CatchOnBoat:
                    if (inBoat || boat == null) return false;
                    map = boat.Pos; lift = 12f; nearR = 18f;
                    return true;

                case QuestKind.OwnBoat:
                    if (inBoat || Progress.Money < BoatTypes.All[q.Arg].Price) return false;
                    map = BoatShopUI.SellerPos; lift = Lift(SpotRole.BoatSeller, lift);
                    return true;

                case QuestKind.Harpoon:
                    if (inBoat || Progress.Money < Progress.HarpoonPrice) return false;
                    map = UpgradeUI.SmithPos; lift = Lift(SpotRole.Upgrade, 24f);
                    return true;

                case QuestKind.Hunt:
                    if (boat == null) return false;
                    if (!inBoat) { map = boat.Pos; lift = 12f; nearR = 18f; return true; }
                    if (boat.Zone >= 1) return false;
                    // còn ở vùng nước nông: chỉ ra Biển khơi (có cá mập)
                    map = new Vector2(boat.Pos.x, BeachLayout.PortY - SeaZones.LimitPx(0) - 60f);
                    lift = 0f; nearR = 0f; edgeOnly = true;
                    return true;

                case QuestKind.UnlockIce:
                    if (inBoat || !Progress.CanUnlockIce) return false;
                    map = FerryUI.CaptainPos; lift = Lift(SpotRole.Captain, lift);
                    return true;
            }
            return false;
        }

        /// Độ cao mũi tên trên đầu NPC: lấy từ Interactable trong scene (Inspector), không có thì giá trị mặc định.
        static float Lift(SpotRole r, float fallback) { var it = Interactable.Get(r); return it != null ? it.arrowLift : fallback; }

        /// Chỗ đứng câu được trên bãi cát gần nhân vật nhất (tính sẵn một lượt dọc mép nước).
        bool NearestShore(out Vector2 best)
        {
            if (shore == null) BuildShore();
            best = default;
            float bd = float.MaxValue;
            Vector2 p = player.MapPos;
            foreach (var s in shore)
            {
                float d = (s - p).sqrMagnitude;
                if (d < bd) { bd = d; best = s; }
            }
            return shore.Count > 0;
        }

        void BuildShore()
        {
            shore = new List<Vector2>();
            for (int x = BeachLayout.LandX0 + 6; x <= BeachLayout.LandX1 - 6; x += 6)
            {
                float sy = BeachLayout.Shore(x);
                for (float y = Mathf.Ceil(sy) + 2f; y <= sy + 12f; y += 1f)
                {
                    var v = new Vector2(x, y);
                    if (!WalkGrid.CanStand(x, y) || !WalkGrid.SafeStand(x, y)) continue;
                    if (!FishingController.CanFishFrom(v)) continue;
                    if (ShopUI.TalkZone.Contains(v) || UpgradeUI.TalkZone.Contains(v) || BoatShopUI.TalkZone.Contains(v) || FerryUI.TalkZone.Contains(v)) break;
                    if (Vector2.Distance(v, BeachLayout.ChestPos) < InventoryUI.ChestRange + 6f) break;
                    shore.Add(v);
                    break;
                }
            }
        }

        // =====================================================================
        //  HƯỚNG DẪN: BÀN TAY CHỈ + MẸO
        // =====================================================================
        void UpdateGuide(bool panels)
        {
            if (view == null) { hand.enabled = false; tip.enabled = false; }
            if (!GameSettings.Tutorial || dialogOpen || Islands.Travelling) return;

            float halfH = UiKit.HalfH(cam);
            var q = Quests.Current;

            // ---- trong bảng NPC: chỉ vào nút cần bấm ----
            Vector2? pt = null;
            string say = null;
            if (q != null)
            {
                switch (q.Kind)
                {
                    case QuestKind.Sell: pt = ShopUI.TutorialPoint(); say = "Chọn cá rồi bấm Bán"; break;
                    case QuestKind.RodUpgrade: pt = UpgradeUI.TutorialPoint(false); say = "Bấm để mua"; break;
                    case QuestKind.Harpoon: pt = UpgradeUI.TutorialPoint(true); say = "Bấm để mua"; break;
                    case QuestKind.OwnBoat: pt = BoatShopUI.TutorialPoint(q.Arg); say = "Bấm để mua"; break;
                    case QuestKind.UnlockIce: pt = FerryUI.TutorialPoint(); say = "Bấm để mở đảo"; break;
                }
            }
            if (pt.HasValue) { ShowHand(pt.Value, say, false); return; }
            if (Quests.Is(QuestKind.RodUpgrade) && UpgradeUI.IsOpen && !ConfirmDialog.Asking)
            {
                ShowTip("Chưa đủ xu – câu thêm cá nhé", null, halfH - 22);       // ngay dưới bảng nâng cấp
                return;
            }
            if (panels) return;

            var boat = Boat.Instance;
            bool sailing = boat != null && boat.Sailing;

            // ---- con cá đầu tiên: hướng dẫn NGAY TRONG trận, gần như không chữ ----
            // bàn tay chạm ngay dưới thanh kéo khi vạch chưa vào vùng xanh; cá sắp húc (cục đỏ đang chạy tới) thì chạm dồn dập;
            // đang giữ tốt thì ẩn. Mặt giận / mặt ngủ trên thanh tự nói phần còn lại.
            float hintY = halfH - (GameSettings.UseJoystick ? VirtualJoystick.BaseSize + 30 : 64);
            if (Quests.FirstFishTutorial && FishingController.Waiting) { ShowTip("Đợi cá cắn câu...", null, hintY); return; }
            if (FishingController.TutorialFight && (FishingController.Biting || FishingController.Fighting))
            {
                // vạch bên trái vùng xanh (hoặc cá sắp húc): bàn tay ẤN GIỮ + mũi tên ››› trên thanh;
                // vạch bên phải: bàn tay NHẤC lên + mũi tên ‹‹‹; đang ở giữa vùng xanh: ẩn
                Vector2 at = UiKit.MapToScreenPx(cam, FishingController.ArcMap);
                bool jerkL = FishingController.JerkComing && !FishingController.JerkRight;
                bool jerkR = FishingController.JerkComing && FishingController.JerkRight;
                if (jerkR || (FishingController.NeedRelease && !jerkL)) ShowHandFixed(at, false);      // cá kéo về phải / vạch lố phải: thả
                else if (FishingController.Biting || FishingController.NeedTap || jerkL) ShowHandFixed(at, true);
                return;
            }

            // ---- balo đầy khi đang lái thuyền: về bờ ----
            if (sailing && Backpack.IsFull && TapMove.HomeShown && !boat.AutoHome && !FishingController.Busy)
            {
                ShowHand(TapMove.HomePoint(cam), "Balo đầy! Về bờ bán cá", false);
                return;
            }

            // ---- lần quăng cần đầu tiên (trên bờ / trên thuyền) ----
            bool firstCast = (Quests.Is(QuestKind.Catch) || Quests.Is(QuestKind.CatchOnBoat)) && Quests.Count == 0;
            if (firstCast && FishingController.BadgeShown && !FishingController.Busy)
            {
                Vector2 badge = UiKit.MapToScreenPx(cam, player.MapPos + player.DrawOffset + new Vector2(0, -36));
                // ô chữ neo theo chỗ đứng (không theo nhịp nhấp nhô của thuyền) – chữ đứng yên
                Vector2 badgeRest = UiKit.MapToScreenPx(cam, player.MapPos + new Vector2(0, -36));
                ShowHand(badge + new Vector2(3, 4), "Bấm để quăng cần", true, badgeRest + new Vector2(3, 2));      // chữ phía trên huy hiệu (không đè lên người)
                return;
            }

            // ---- lần đầu lái thuyền: chạm biển để đi ----
            if (Quests.Is(QuestKind.CatchOnBoat) && Quests.Count == 0 && sailing && !FishingController.Busy && !boat.AutoMoving
                && boat.NearHome)
            {
                if (GameSettings.UseJoystick) ShowTip("Kéo joystick để chèo đi", null, halfH - 60);
                else ShowHand(UiKit.MapToScreenPx(cam, boat.Pos + new Vector2(0, -64)), "Chạm biển để chèo đi", false);
            }
        }

        /// tipAt: điểm neo ô chữ (mặc định = target). Ô chữ luôn ĐỨNG YÊN – không nhún theo bàn tay / theo thuyền
        /// (chữ pixel nhích qua lại từng pixel trông nhoè trên điện thoại).
        /// Bàn tay đứng yên ở trạng thái ấn giữ (pressed) hoặc nhấc lên (thả) – hướng dẫn giữ / thả khi kéo cá.
        void ShowHandFixed(Vector2 target, bool pressed)
        {
            float lift = pressed ? 0f : 4f + Mathf.Round(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 2f);
            Vector2 c = new Vector2(Mathf.Round(target.x), Mathf.Round(target.y))
                        + new Vector2(QuestArt.HandW / 2f - QuestArt.HandTipX + lift, QuestArt.HandH / 2f - QuestArt.HandTipY + lift);
            HandAt(pressed, c.x, c.y);
        }

        void HandAt(bool pressed, float x, float y)
        {
            if (view != null) { view.SetHand(pressed, x, y); return; }
            hand.sprite = pressed ? handDown : handUp;
            PlaceUi(hand, x, y);
            hand.enabled = true;
        }

        void ShowHand(Vector2 target, string say, bool tipAbove, Vector2? tipAt = null, float period = 0.8f)
        {
            float t = Time.unscaledTime;
            bool pressed = Mathf.Repeat(t, period) > period * 0.69f;
            // đầu ngón trỏ (HandTipX, HandTipY) nằm đúng điểm cần bấm; tay hơi lùi ra khi nhấc lên
            float back = pressed ? 0f : Mathf.Round(1f + Mathf.Abs(Mathf.Sin(t * 3.9f)) * 2f);
            Vector2 c = new Vector2(Mathf.Round(target.x), Mathf.Round(target.y))
                        + new Vector2(QuestArt.HandW / 2f - QuestArt.HandTipX + back, QuestArt.HandH / 2f - QuestArt.HandTipY + back);
            HandAt(pressed, c.x, c.y);
            if (string.IsNullOrEmpty(say)) return;
            // mẹo: ô chữ dưới bàn tay (tipAbove: phía trên điểm chỉ), giữ trong màn hình. y = đáy ô chữ.
            float halfW = BeachLayout.RefW / 2f, halfH = UiKit.HalfH(cam);
            float w = PixelFont.Measure(say) + 12, h = 17;       // như UiKit.TipPanel: chữ + 12, 12 px mỗi dòng + 5
            Vector2 a = tipAt ?? target;
            Vector2 rest = new Vector2(Mathf.Round(a.x), Mathf.Round(a.y))
                           + new Vector2(QuestArt.HandW / 2f - QuestArt.HandTipX, QuestArt.HandH / 2f - QuestArt.HandTipY);   // tay lúc ấn (không nhún)
            float x = Mathf.Round(Mathf.Clamp(rest.x, -halfW + w / 2f + 2, halfW - w / 2f - 2));
            float y = tipAbove ? Mathf.Max(Mathf.Round(a.y) - 14f, UiKit.HudTop(cam) + 30f + h)
                               : Mathf.Min(rest.y + QuestArt.HandH / 2f + 6f + h, halfH - 6f);       // chừa chỗ tay nhún tối đa 3 px
            TipAt(say, null, x, y);
        }

        /// Ô mẹo 1–2 dòng giữa màn hình, đáy ô ở y.
        void ShowTip(string line1, string line2, float y)
        {
            TipAt(line1, line2, 0, y);
        }

        void TipAt(string line1, string line2, float x, float y)
        {
            if (view != null) { view.SetTip(line1, line2, x, y); return; }
            tip.sprite = Panel(line1, line2);
            PlaceUi(tip, x, y);
            tip.enabled = true;
        }

        /// Ô chữ nền tối có khung (UiKit.TipPanel) – pivot giữa đáy, tạo một lần rồi dùng lại.
        Sprite Panel(string line1, string line2)
        {
            string key = line2 == null ? line1 : line1 + "\n" + line2;
            if (!textCache.TryGetValue(key, out var sp))
            {
                sp = UiKit.TipSprite(line2 == null ? new[] { line1 } : new[] { line1, line2 }, TipCol);
                textCache[key] = sp;
            }
            return sp;
        }

        // =====================================================================
        //  TIỆN ÍCH
        // =====================================================================
        static void PlaceUi(SpriteRenderer sr, float x, float y) =>
            sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(x) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(y) / BeachLayout.PPU), 10);

        static void Blit(PixelCanvas dst, PixelCanvas src, int ox, int oy)
        {
            for (int y = 0; y < src.H; y++)
                for (int x = 0; x < src.W; x++)
                {
                    var p = src.Get(x, y);
                    if (p.a > 0) dst.Set(ox + x, oy + y, p);
                }
        }

        static readonly string[] ArrowCard = { "##.....", "####...", "######.", "#######", "######.", "####...", "##....." };
        static readonly string[] ArrowDiag = { "......#", ".....##", "....###", "...####", "..#####", ".######", "#######" };

        /// Mũi tên xanh chỉ đường. dir 0..7: 0 = phải, 2 = xuống, 4 = trái, 6 = lên (bước 45°).
        public static PixelCanvas ArrowCanvas(int dir)
        {
            var c = new PixelCanvas(ArrowSize, ArrowSize);
            var pat = dir % 2 == 0 ? ArrowCard : ArrowDiag;
            int turns = dir / 2, n = pat.Length, o = (ArrowSize - n) / 2;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (pat[y][x] != '#') continue;
                    int rx = x, ry = y;
                    for (int k = 0; k < turns; k++) { int t = rx; rx = n - 1 - ry; ry = t; }
                    c.Set(o + rx, o + ry, Mint);
                }
            for (int y = ArrowSize / 2 + 1; y < ArrowSize; y++)
                for (int x = 0; x < ArrowSize; x++)
                    if (c.Get(x, y).a > 0 && c.Get(x, y + 1).a == 0) c.Set(x, y, MintDark);
            c.Outline(C(10, 26, 18), true);
            return c;
        }
    }
}
