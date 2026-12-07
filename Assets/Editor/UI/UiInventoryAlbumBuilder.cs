using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Beach.EditorTools;
using Beach.Fishing;
using Beach.Pixel;
using Beach.UI;
using static Beach.Pixel.Pal;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/6. Balo + Album: dựng bảng Balo (UI/View/Inventory), bảng Album (UI/View/Album) và nút Album
/// (UI/View/AlbumButton, cột phải dưới nút balo) trên Canvas; mọi hình xuất ra PNG trong Assets/Art/UI/Inventory và Assets/Art/UI/Album.
/// Chạy lại được: xoá bản cũ của chính các đối tượng này rồi dựng lại.
static class UiInventoryAlbumBuilder
{
    const string InvDir = "Assets/Art/UI/Inventory", AlbDir = "Assets/Art/UI/Album";
    static readonly Color32 Ink = new Color32(16, 12, 26, 255);

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/6. Balo + Album")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;
        var oldInv = Object.FindAnyObjectByType<InventoryView>(FindObjectsInactive.Include);
        var oldAlb = Object.FindAnyObjectByType<AlbumView>(FindObjectsInactive.Include);
        if ((oldInv != null || oldAlb != null) &&
            !EditorUtility.DisplayDialog("Dựng lại Balo + Album?", "Scene đã có bảng Balo / Album. Xoá bản cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            if (oldAlb != null)
            {
                if (oldAlb.openButton != null) Undo.DestroyObjectImmediate(oldAlb.openButton.gameObject);
                Undo.DestroyObjectImmediate(oldAlb.gameObject);
            }
            if (oldInv != null) Undo.DestroyObjectImmediate(oldInv.gameObject);

            var ui = UiSceneBuilder.EnsureCanvas();
            var albumBtn = BuildAlbumButton(ui);
            var inv = BuildInventory();
            var alb = BuildAlbum(albumBtn);
            alb.openButton = albumBtn.GetComponent<Button>();

            ArtBaker.EnsureAtlas(InvDir + "/Inventory.spriteatlas", InvDir);
            ArtBaker.EnsureAtlas(AlbDir + "/Album.spriteatlas", AlbDir);
            ArtBaker.EnsureAtlas(UiSceneBuilder.CommonDir + "/UiCommon.spriteatlas", UiSceneBuilder.CommonDir);

            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();

            // nội dung mẫu để thấy ngay trong scene (bảng vẫn ẩn khi Play: previewInEditor = false)
            Preview(inv, "PreviewFish");
            Preview(alb, "PreviewBeach");
            inv.panel.previewInEditor = false;
            alb.panel.previewInEditor = false;

            EditorUtility.SetDirty(inv); EditorUtility.SetDirty(alb);
            var scene = inv.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = inv.gameObject;
            Debug.Log("[BienDao] Đã dựng Balo (UI/View/Inventory), Album (UI/View/Album) + nút Album (UI/View/AlbumButton).");
        }
        finally { ArtBaker.EndBatch(); }
    }

    static void Preview(Component c, string method)
    {
        try { c.GetType().GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(c, null); }
        catch (System.Exception e) { Debug.LogWarning("[BienDao] Không dựng được nội dung mẫu (" + method + "): " + e.GetBaseException().Message); }
    }

    // =====================================================================
    //  tiện ích
    // =====================================================================
    static Sprite Bake(PixelCanvas c, string path) => UiSceneBuilder.Bake(c, path);

    static PixelCanvas Crop(PixelCanvas s, int x, int y, int w, int h)
    {
        var c = new PixelCanvas(w, h);
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) c.Set(i, j, s.Get(x + i, y + j));
        return c;
    }

    static Image Img(string n, Transform parent, Sprite sp, float x, float y, bool raycast = false)
    {
        var rt = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(rt, x, y, sp != null ? sp.rect.width : 0, sp != null ? sp.rect.height : 0);
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = sp; im.raycastTarget = raycast;
        return im;
    }

    static Image Solid(string n, Transform parent, Color col, float x, float y, float w, float h)
    {
        var rt = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(rt, x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = col; im.raycastTarget = false;
        return im;
    }

    /// Vùng bấm trong suốt có Button.
    static Button HitButton(string n, Transform parent, float x, float y, float w, float h)
    {
        var rt = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(rt, x, y, w, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = new Color(1, 1, 1, 0);
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = im;
        return b;
    }

    static TextMeshProUGUI Txt(string n, Transform parent, string s, float x, float top, float w, TextAlignmentOptions al, Color32 col)
    {
        var t = UiSceneBuilder.Text(n, parent, s, col, al);
        UiSceneBuilder.PlaceTL(t.rectTransform, x, top, w, 13);
        return t;
    }

    static void Star(PixelCanvas c, int x, int y, Color32 col)
    {
        Color32 d = Mul(col, 0.6f);
        c.Set(x + 2, y, col);
        c.Rect(x + 1, y + 1, 3, 1, col);
        c.Rect(x, y + 2, 5, 1, col);
        c.Rect(x + 1, y + 3, 3, 1, col);
        c.Set(x, y + 4, d); c.Set(x + 4, y + 4, d);
        c.Set(x + 2, y + 2, C(255, 255, 240));
    }

    static void Hollow(PixelCanvas c, int w, int h, Color32 col)
    {
        c.Rect(0, 0, w, 1, col); c.Rect(0, h - 1, w, 1, col);
        c.Rect(0, 0, 1, h, col); c.Rect(w - 1, 0, 1, h, col);
    }

    static int MaxFishId()
    {
        int n = 0;
        foreach (var s in FishData.All) n = Mathf.Max(n, s.Id + 1);
        return n;
    }

    // =====================================================================
    //  NÚT ALBUM (cột phải, dưới nút balo)
    // =====================================================================
    static RectTransform BuildAlbumButton(UiCanvas ui)
    {
        var off = Bake(AlbumUI.ButtonArt(false), AlbDir + "/AlbumButton.png");
        var on = Bake(AlbumUI.ButtonArt(true), AlbDir + "/AlbumButton_New.png");
        var rt = UiSceneBuilder.Rect("AlbumButton", ui.view);
        Undo.RegisterCreatedObjectUndo(rt.gameObject, "AlbumButton");
        // cùng cột với UI/View/BagButton: neo phải, cao 57,5 %; nút balo cao 36 + khe 2 → nút album lệch xuống 38 px
        UiSceneBuilder.Place(rt, new Vector2(1, 0.575f), new Vector2(1, 1), new Vector2(-4, 32 - InventoryArt.HudH - UiKit.AlbumGap), new Vector2(AlbumUI.BtnW, AlbumUI.BtnH));
        var im = rt.gameObject.AddComponent<Image>();
        im.sprite = off;
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = im;
        rt.gameObject.AddComponent<CanvasGroup>();
        return rt;
    }

    // =====================================================================
    //  BALO
    // =====================================================================
    static InventoryView BuildInventory()
    {
        const int PW = InventoryArt.PanelW, PH = InventoryArt.PanelH, IW = InventoryArt.InfoW;
        string fishDir = InvDir + "/Fish";

        // ---- hình ----
        var bagIcons = new Sprite[4];
        for (int t = 0; t < 4; t++) { var c = new PixelCanvas(13, 14); InventoryArt.DrawBackpack(c, 0, 0, t); bagIcons[t] = Bake(c, InvDir + "/Bag_" + t + ".png"); }
        int rods = 8;
        try { rods = Mathf.Max(8, Beach.Progress.Rods.Length); } catch { }
        var rodIcons = new Sprite[rods];
        for (int t = 0; t < rods; t++) { var c = new PixelCanvas(18, 18); InventoryArt.DrawRod(c, 0, 0, t); rodIcons[t] = Bake(c, InvDir + "/Rod_" + t + ".png"); }

        var slotByRarity = new Sprite[5];
        var infoByRarity = new Sprite[5];
        var starByRarity = new Sprite[5];
        for (int r = 0; r < 5; r++)
        {
            Color32 rc = FishData.RarityColor((Rarity)r);
            var c = new PixelCanvas(60, 28);
            c.Rect(0, 0, 60, 28, Mul(rc, 0.55f));
            c.Rect(1, 1, 58, 26, InventoryArt.SlotBg);
            c.Rect(1, 1, 58, 1, InventoryArt.SlotIn);
            c.Rect(1, 1, 1, 26, InventoryArt.SlotIn);
            int cx = 30, cy = 13;
            for (int y = 2; y < 25; y++)
                for (int x = 2; x < 58; x++)
                {
                    float dx = (x - cx) / 26f, dy = (y - cy) / 12f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 1f && Noise.Bayer(x + 6, y + 38) < (1 - d) * 0.6f) c.Set(x, y, Lerp(InventoryArt.SlotBg, rc, 0.22f));
                }
            c.Rect(2, 25, 56, 1, rc);
            slotByRarity[r] = Bake(c, InvDir + "/Slot_" + r + ".png");
            infoByRarity[r] = UiSceneBuilder.WindowSprite(rc);
            var sc = new PixelCanvas(5, 5); Star(sc, 0, 0, rc);
            starByRarity[r] = Bake(sc, InvDir + "/Star_" + r + ".png");
        }
        var infoItem = UiSceneBuilder.WindowSprite(C(200, 170, 100));
        var bigStarC = new PixelCanvas(5, 5); Star(bigStarC, 0, 0, C(255, 196, 92));
        var bigStar = Bake(bigStarC, InvDir + "/StarBig.png");
        var emptyC = new PixelCanvas(60, 28); InventoryArt.EmptySlot(emptyC, new RectInt(0, 0, 60, 28), false);
        var emptySlot = Bake(emptyC, InvDir + "/SlotEmpty.png");
        var lockC = new PixelCanvas(60, 28); InventoryArt.EmptySlot(lockC, new RectInt(0, 0, 60, 28), true);
        var lockedSlot = Bake(lockC, InvDir + "/SlotLocked.png");
        var itemC = new PixelCanvas(60, 28);
        itemC.Rect(0, 0, 60, 28, C(120, 100, 60)); itemC.Rect(1, 1, 58, 26, InventoryArt.SlotBg);
        var itemSlot = Bake(itemC, InvDir + "/SlotItem.png");
        var selC = new PixelCanvas(62, 30); Hollow(selC, 62, 30, C(255, 244, 190));
        var selSprite = Bake(selC, InvDir + "/SlotSelected.png");

        var closeC = new PixelCanvas(12, 12);
        closeC.Rect(1, 0, 10, 12, C(176, 52, 60)); closeC.Rect(0, 1, 12, 10, C(176, 52, 60));
        closeC.Rect(1, 10, 10, 1, C(126, 30, 44));
        for (int i = 0; i < 6; i++) { closeC.Set(3 + i, 3 + i, InventoryArt.TextMain); closeC.Set(8 - i, 3 + i, InventoryArt.TextMain); }
        var closeSprite = Bake(closeC, InvDir + "/Close.png");

        Sprite TabBg(bool on)
        {
            var c = new PixelCanvas(8, 8);
            Color32 col = on ? InventoryArt.TabOn : InventoryArt.TabOff;
            c.Rect(1, 0, 6, 8, col); c.Rect(0, 1, 8, 7, col);
            if (on) c.Rect(1, 0, 6, 1, C(120, 150, 214));
            return UiSceneBuilder.BakeSliced(c, InvDir + (on ? "/TabOn.png" : "/TabOff.png"), new Vector4(1, 1, 1, 1));
        }
        var tabOn = TabBg(true); var tabOff = TabBg(false);
        var tabIcons = new[] { InventoryArt.TabIcon.Fish, InventoryArt.TabIcon.Items };
        var iconOn = new Sprite[2]; var iconOff = new Sprite[2];
        for (int i = 0; i < 2; i++)
        {
            var ic = InventoryArt.TabIconArt(tabIcons[i]);
            iconOn[i] = Bake(ic, InvDir + "/TabIcon_" + i + "_on.png");
            var dk = InventoryArt.TabIconArt(tabIcons[i]);
            for (int k = 0; k < dk.Px.Length; k++) { var p = dk.Px[k]; if (p.a > 0) dk.Px[k] = Lerp(p, InventoryArt.TabOff, 0.45f); }
            iconOff[i] = Bake(dk, InvDir + "/TabIcon_" + i + "_off.png");
        }

        Color32 pOn = C(60, 80, 136), pOff = C(40, 46, 70);
        var pagerOn = UiSceneBuilder.ButtonSprite(pOn); var pagerOff = UiSceneBuilder.ButtonSprite(pOff);
        Color32 relCol = C(52, 116, 108), relConfirm = C(196, 56, 62);

        // cá: hình thu nhỏ trong ô (54 x 22, đúng như FishData.Icon cũ)
        int n = MaxFishId();
        var fishIcons = new Sprite[n];
        foreach (var sp in FishData.All) fishIcons[sp.Id] = Bake(FishData.Icon(sp, 54, 22), fishDir + "/Fish_" + sp.Id + ".png");

        // ---- cảnh ----
        var panel = UiSceneBuilder.Panel("Inventory", PW, PH, 0, InventoryArt.Frame, out var body);
        panel.dimAlpha = 0.6f; panel.slide = 10f;
        var view = panel.gameObject.AddComponent<InventoryView>();
        view.panel = panel;
        UiSceneBuilder.Place(body, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(PW, PH));
        var bodyImg = body.GetComponent<Image>();
        view.bodyButton = AddButton(body.gameObject, bodyImg);
        view.outsideButton = AddButton(panel.dim.gameObject, panel.dim);

        view.bagIcons = bagIcons; view.rodIcons = rodIcons;
        view.bagIcon = Img("BagIcon", body, bagIcons[0], 6, 4);
        UiSceneBuilder.ShadowText(body, "Title", "Balo", 23, 3, 90, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        view.count = UiSceneBuilder.ShadowText(body, "Count", "0/10", 23, 3, 91, TextAlignmentOptions.TopRight, InventoryArt.TextDim, UiSceneBuilder.Shadow);
        var close = Img("Close", body, closeSprite, PW - 18, 4, true);
        view.closeButton = AddButton(close.gameObject, close);

        // tab
        view.tabOn = tabOn; view.tabOff = tabOff;
        view.tabs = new InventoryView.TabUi[2];
        string[] names = { "Cá", "Vật phẩm" };
        for (int i = 0; i < 2; i++)
        {
            var rt = UiSceneBuilder.Rect("Tab_" + i, body);
            UiSceneBuilder.PlaceTL(rt, 6, 19, 24, 15);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = i == 0 ? tabOn : tabOff; bg.type = Image.Type.Sliced;
            var t = new InventoryView.TabUi { rt = rt, bg = bg, iconOn = iconOn[i], iconOff = iconOff[i] };
            t.button = AddButton(rt.gameObject, bg);
            t.icon = Img("Icon", rt, iconOn[i], 6, 2);
            t.label = UiSceneBuilder.ShadowText(rt, "Label", names[i], 18, 1, 80, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
            view.tabs[i] = t;
        }
        Solid("TabLine", body, InventoryArt.TabOn, 6, 34, PW - 12, 2);

        // ô
        view.fishSlotByRarity = slotByRarity; view.emptySlot = emptySlot; view.lockedSlot = lockedSlot; view.itemSlot = itemSlot;
        view.fishIcons = fishIcons;
        view.slots = new InventoryView.SlotUi[InventoryArt.PerPage];
        for (int s = 0; s < view.slots.Length; s++)
        {
            var r = InventoryArt.SlotRect(s);
            var rt = UiSceneBuilder.Rect("Slot_" + s, body);
            UiSceneBuilder.PlaceTL(rt, r.x, r.y, r.width, r.height);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = s == 0 ? slotByRarity[0] : emptySlot;
            var u = new InventoryView.SlotUi { rt = rt, bg = bg };
            u.button = AddButton(rt.gameObject, bg);
            u.icon = Img("Icon", rt, null, 0, 0); u.icon.enabled = false;
            u.star = Img("Star", rt, bigStar, r.width - 8, 3); u.star.enabled = false;
            u.selected = Img("Selected", rt, selSprite, -1, -1); u.selected.enabled = false;
            view.slots[s] = u;
        }

        // lật trang
        var pager = UiSceneBuilder.Rect("Pager", body);
        UiSceneBuilder.PlaceTL(pager, 0, 0, PW, PH);
        view.pager = pager;
        view.pagerOn = pagerOn; view.pagerOff = pagerOff;
        view.pagerOnCol = pOn; view.pagerOffCol = pOff;
        var pr = InventoryArt.PrevRect; var nr = InventoryArt.NextRect;
        view.prevButton = UiSceneBuilder.MakeButton(pager, "Prev", pr, pOn, "<", UiSceneBuilder.TextMain, out view.prevImage, out view.prevLabel);
        view.nextButton = UiSceneBuilder.MakeButton(pager, "Next", nr, pOn, ">", UiSceneBuilder.TextMain, out view.nextImage, out view.nextLabel);
        view.pageText = UiSceneBuilder.ShadowText(pager, "PageText", "Trang 1/2", 0, pr.y + 1 - PixelFont.Above + 3, PW, TextAlignmentOptions.Top, InventoryArt.TextDim, UiSceneBuilder.Shadow);

        // cửa sổ thông tin (dưới bảng, cách 4 px)
        var info = UiSceneBuilder.Rect("Info", panel.transform);
        UiSceneBuilder.Place(info, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -(10 + PH + 4)), new Vector2(IW, InventoryArt.InfoH));
        view.info = info;
        var ibg = UiSceneBuilder.Rect("Bg", info);
        UiSceneBuilder.Stretch(ibg);
        view.infoBg = ibg.gameObject.AddComponent<Image>();
        view.infoBg.sprite = infoByRarity[0]; view.infoBg.type = Image.Type.Sliced;
        view.infoButton = AddButton(ibg.gameObject, view.infoBg);
        view.infoBgByRarity = infoByRarity; view.infoBgItem = infoItem;
        view.starSprites = starByRarity;
        view.nameText = UiSceneBuilder.ShadowText(info, "Name", "Cá", 7, 3, 110, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        view.rarityText = UiSceneBuilder.ShadowText(info, "Rarity", "Thường", 7, 15, 80, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        view.stars = new Image[5];
        for (int i = 0; i < 5; i++) view.stars[i] = Img("Star_" + i, info, starByRarity[0], IW - 13 - i * 7, 20);
        view.rows = new InventoryView.Row[4];
        float[] tops = { 27, 39, 51, 63 };
        for (int i = 0; i < 4; i++)
            view.rows[i] = new InventoryView.Row
            {
                label = UiSceneBuilder.ShadowText(info, "Row" + i + "_Label", "Dài:", 7, tops[i], 70, TextAlignmentOptions.TopLeft, InventoryArt.TextDim, UiSceneBuilder.Shadow),
                value = UiSceneBuilder.ShadowText(info, "Row" + i + "_Value", "0", 30, tops[i], 110, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow),
            };
        var rr = InventoryArt.ReleaseRect(false);
        view.releaseOff = UiSceneBuilder.ButtonSprite(relCol); view.releaseOn = UiSceneBuilder.ButtonSprite(relConfirm);
        view.releaseCol = relCol; view.releaseConfirmCol = relConfirm;
        view.releaseButton = UiSceneBuilder.MakeButton(info, "Release", rr, relCol, "Thả", UiSceneBuilder.TextMain, out view.releaseImage, out view.releaseLabel);
        var rrc = InventoryArt.ReleaseRect(true);
        view.releaseRect = new Vector4(rr.x, rr.y, rr.width, rr.height);
        view.releaseConfirmRect = new Vector4(rrc.x, rrc.y, rrc.width, rrc.height);
        return view;
    }

    static Button AddButton(GameObject go, Graphic target)
    {
        var b = go.GetComponent<Button>() ?? go.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = target;
        return b;
    }

    // =====================================================================
    //  ALBUM
    // =====================================================================
    static AlbumView BuildAlbum(RectTransform albumBtn)
    {
        const int W = AlbumUI.W, H = AlbumUI.H;
        string fishDir = AlbDir + "/Fish";
        Color32 clearC = new Color32(0, 0, 0, 0);

        // ---- hình ----
        var bookC = new PixelCanvas(W, H); AlbumUI.DrawBookBase(bookC);
        var book = Bake(bookC, AlbDir + "/Book.png");
        var pageBg = Bake(Crop(bookC, AlbumUI.PageX, AlbumUI.PageY, AlbumUI.PageW, AlbumUI.PageH), AlbDir + "/PageBg.png");
        var closeC = new PixelCanvas(W, H); AlbumUI.DrawCloseTab(closeC);
        var closeSprite = Bake(Crop(closeC, AlbumUI.CloseTab.x, 0, AlbumUI.CloseTab.width, AlbumUI.CoverY + 3), AlbDir + "/Close.png");

        Sprite Tab(RectInt r, bool on, int which, bool iceOpen, string name)
        {
            var c = new PixelCanvas(W, H);
            AlbumUI.DrawIslandTab(c, r, on, which, iceOpen);
            int top = on ? r.y : r.y + 3;
            return Bake(Crop(c, r.x, top, r.width, AlbumUI.CoverY + 3 - top), AlbDir + "/" + name + ".png");
        }
        var beachOn = Tab(AlbumUI.BeachTab, true, 0, true, "Tab_Beach_on");
        var beachOff = Tab(AlbumUI.BeachTab, false, 0, true, "Tab_Beach_off");
        var iceOnOpen = Tab(AlbumUI.IceTab, true, 1, true, "Tab_Ice_on");
        var iceOffOpen = Tab(AlbumUI.IceTab, false, 1, true, "Tab_Ice_off");
        var iceOnLocked = Tab(AlbumUI.IceTab, true, 1, false, "Tab_IceLocked_on");
        var iceOffLocked = Tab(AlbumUI.IceTab, false, 1, false, "Tab_IceLocked_off");

        var palette = new List<Color32>(AlbumUI.RibbonCols);
        palette.AddRange(AlbumUI.IceRibbonCols);
        var ribOn = new Sprite[palette.Count]; var ribOff = new Sprite[palette.Count];
        for (int i = 0; i < palette.Count; i++)
            for (int k = 0; k < 2; k++)
            {
                bool on = k == 0;
                var c = new PixelCanvas(W, H);
                AlbumUI.DrawRibbon(c, 0, on, palette[i]);
                var r = AlbumUI.RibbonRect(0, on);
                var sp = Bake(Crop(c, r.x - 6, r.y, r.width + 6, r.height), AlbDir + "/Ribbon_" + i + (on ? "_on" : "_off") + ".png");
                if (on) ribOn[i] = sp; else ribOff[i] = sp;
            }

        var dotsC = new PixelCanvas(124, 1); AlbumUI.DrawDots(dotsC, 0, 0);
        var dots = Bake(dotsC, AlbDir + "/Dots.png");
        var lockC = new PixelCanvas(W, H); AlbumUI.DrawLockedArt(lockC);
        var lockArt = Bake(Crop(lockC, 54, 70, 40, 44), AlbDir + "/LockedArt.png");

        // ô loài 42 x 30 (kèm băng keo), viền chọn, mũi lao
        Sprite Card(bool known)
        {
            var c = new PixelCanvas(42, 30);
            c.Rect(1, 1, 40, 28, AlbumUI.PaperDk);
            c.Rect(2, 2, 38, 26, known ? C(250, 240, 214) : AlbumUI.PaperSh);
            c.Rect(0, 0, 4, 2, C(226, 214, 170, 200)); c.Rect(38, 0, 4, 2, C(226, 214, 170, 200));
            return Bake(c, AlbDir + (known ? "/Card_known.png" : "/Card_unknown.png"));
        }
        var cardKnown = Card(true); var cardUnknown = Card(false);
        var selC = new PixelCanvas(42, 30); Hollow(selC, 42, 30, C(190, 60, 40));
        selC.Rect(1, 1, 40, 1, C(190, 60, 40)); selC.Rect(1, 28, 40, 1, C(190, 60, 40)); selC.Rect(1, 1, 1, 28, C(190, 60, 40)); selC.Rect(40, 1, 1, 28, C(190, 60, 40));
        var cardSel = Bake(selC, AlbDir + "/CardSelected.png");
        var harC = new PixelCanvas(8, 2); AlbumUI.HarpoonMark(harC, 0, 1);
        var harpoon = Bake(harC, AlbDir + "/Harpoon.png");

        var starByRarity = new Sprite[5];
        for (int r = 0; r < 5; r++) { var sc = new PixelCanvas(5, 5); Star(sc, 0, 0, AlbumUI.PaperRarity((Rarity)r)); starByRarity[r] = Bake(sc, AlbDir + "/Star_" + r + ".png"); }

        int nId = MaxFishId();
        var icons = new Sprite[nId]; var sils = new Sprite[nId];
        foreach (var sp in FishData.All)
        {
            var art = FishData.Icon(sp, AlbumUI.SlotW - 6, AlbumUI.SlotH - 8);
            icons[sp.Id] = Bake(art, fishDir + "/Fish_" + sp.Id + ".png");
            sils[sp.Id] = Bake(AlbumUI.Silhouette(art, C(120, 98, 74)), fishDir + "/Silhouette_" + sp.Id + ".png");
        }

        // ---- cảnh ----
        var panel = UiSceneBuilder.Panel("Album", W, H, 0, InventoryArt.Frame, out var body);
        panel.dimAlpha = 0.6f; panel.slide = 10f;
        Object.DestroyImmediate(body.GetComponent<Image>());
        var view = panel.gameObject.AddComponent<AlbumView>();
        view.panel = panel;
        view.outsideButton = AddButton(panel.dim.gameObject, panel.dim);
        view.buttonImage = albumBtn.GetComponent<Image>();
        view.buttonSprite = view.buttonImage.sprite;
        view.buttonNewSprite = AssetDatabase.LoadAssetAtPath<Sprite>(AlbDir + "/AlbumButton_New.png");
        view.buttonGroup = albumBtn.GetComponent<CanvasGroup>();

        // kẹp sách (sau sách)
        view.ribbonOn = ribOn; view.ribbonOff = ribOff;
        view.ribbons = new AlbumView.RibbonUi[5];
        for (int i = 0; i < 5; i++)
        {
            var r = AlbumUI.RibbonRect(i, i == 0);
            var im = Img("Ribbon_" + i, body, i == 0 ? ribOn[i] : ribOff[i], r.x - 6, r.y, true);
            view.ribbons[i] = new AlbumView.RibbonUi { img = im, button = AddButton(im.gameObject, im) };
        }
        Img("Book", body, book, 0, 0, true);

        // nội dung trang (nhân đôi khi lật)
        var content = UiSceneBuilder.Rect("Content", body);
        UiSceneBuilder.PlaceTL(content, 0, 0, W, H);
        view.content = content;
        Img("PageBg", content, pageBg, AlbumUI.PageX, AlbumUI.PageY);

        var locked = UiSceneBuilder.Rect("Locked", content);
        UiSceneBuilder.PlaceTL(locked, 0, 0, W, H);
        view.lockedGroup = locked.gameObject;
        Img("Art", locked, lockArt, 54, 70);
        var lines = AlbumUI.LockedLines();
        view.lockedLines = new TMP_Text[lines.Length];
        for (int i = 0; i < lines.Length; i++)
            view.lockedLines[i] = Txt("Line" + i, locked, lines[i], AlbumUI.PageX, 130 + i * 13, AlbumUI.PageW, TextAlignmentOptions.Top, i == 0 ? AlbumUI.InkC : AlbumUI.InkDim);

        var pg = UiSceneBuilder.Rect("Page", content);
        UiSceneBuilder.PlaceTL(pg, 0, 0, W, H);
        view.pageGroup = pg.gameObject;
        view.title = Txt("Title", pg, "Bờ cát", 13, 14, 90, TextAlignmentOptions.TopLeft, AlbumUI.InkC);
        view.countText = Txt("Count", pg, "0/0", 13, 14, 124, TextAlignmentOptions.TopRight, AlbumUI.InkDim);
        view.range = Txt("Range", pg, "0 – 100 m", 13, 27, 120, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        view.where = Txt("Where", pg, "Bờ cát", 13, 39, 120, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        Img("Dots1", pg, dots, 12, 56);
        Img("Dots2", pg, dots, 12, 182);

        view.cardKnown = cardKnown; view.cardUnknown = cardUnknown;
        view.fishIcons = icons; view.silhouettes = sils;
        view.cards = new AlbumView.CardUi[AlbumUI.Cols * AlbumUI.Rows];
        for (int i = 0; i < view.cards.Length; i++)
        {
            var r = AlbumUI.SlotRect(i);
            var rt = UiSceneBuilder.Rect("Card_" + i, pg);
            UiSceneBuilder.PlaceTL(rt, r.x, r.y, r.width, r.height);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = new Color(1, 1, 1, 0);
            var u = new AlbumView.CardUi { rt = rt };
            u.button = AddButton(rt.gameObject, hit);
            u.bg = Img("Bg", rt, cardKnown, -1, -1);
            u.icon = Img("Icon", rt, null, 0, 0); u.icon.enabled = false;
            u.line = Solid("Rarity", rt, Color.white, 2, r.height - 3, r.width - 4, 1);
            u.harpoon = Img("Harpoon", rt, harpoon, 3, 2);
            u.qmark = Txt("Unknown", rt, "?", r.width - 7, -2, 8, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
            u.sel = Img("Selected", rt, cardSel, -1, -1); u.sel.enabled = false;
            view.cards[i] = u;
        }

        // thông tin loài đang chọn
        int tx = 13, ty = 183;
        view.hint1 = Txt("Hint1", pg, "Chạm vào một loài", tx, ty + 14, 120, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        view.hint2 = Txt("Hint2", pg, "để đọc ghi chép", tx, ty + 27, 120, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        view.unknownLines = new TMP_Text[4];
        int[] ut = { 0, 13, 26, 39 };
        for (int i = 0; i < 4; i++)
            view.unknownLines[i] = Txt("Unknown" + i, pg, i == 0 ? "???" : "", tx, ty + ut[i], 122, TextAlignmentOptions.TopLeft, i == 0 ? AlbumUI.InkC : AlbumUI.InkDim);
        view.nameText = Txt("Name", pg, "Tên cá", tx, ty, 122, TextAlignmentOptions.TopLeft, AlbumUI.InkC);
        view.rarityText = Txt("RarityName", pg, "Thường", tx, ty + 12, 80, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        view.bestText = Txt("Best", pg, "Lớn nhất", tx, ty + 24, 122, TextAlignmentOptions.TopLeft, AlbumUI.InkDim);
        view.starSprites = starByRarity;
        view.stars = new Image[5];
        for (int i = 0; i < 5; i++) view.stars[i] = Img("Star_" + i, pg, starByRarity[0], tx + 5 + i * 7, ty + 17);
        view.descLines = new TMP_Text[3];
        for (int i = 0; i < 3; i++) view.descLines[i] = Txt("Desc" + i, pg, "", tx, ty + 37 + i * 12, 124, TextAlignmentOptions.TopLeft, AlbumUI.InkC);

        // chân trang
        view.prevText = Txt("PrevText", pg, "<", AlbumUI.PrevRect.x + 5, AlbumUI.PrevRect.y - 2, 12, TextAlignmentOptions.TopLeft, AlbumUI.InkC);
        view.nextText = Txt("NextText", pg, ">", AlbumUI.NextRect.x + 8, AlbumUI.NextRect.y - 2, 12, TextAlignmentOptions.TopLeft, AlbumUI.InkC);
        view.num = Txt("PageNum", pg, "1/5", AlbumUI.PageX, 260, AlbumUI.PageW, TextAlignmentOptions.Top, AlbumUI.InkDim);
        view.prevButton = HitButton("PrevButton", body, AlbumUI.PrevRect.x - 3, AlbumUI.PrevRect.y - 3, AlbumUI.PrevRect.width + 6, AlbumUI.PrevRect.height + 6);
        view.nextButton = HitButton("NextButton", body, AlbumUI.NextRect.x - 3, AlbumUI.NextRect.y - 3, AlbumUI.NextRect.width + 6, AlbumUI.NextRect.height + 6);

        // tab đảo + nút đóng + tổng số loài (trên cùng)
        view.beachOn = beachOn; view.beachOff = beachOff; view.iceOnOpen = iceOnOpen; view.iceOffOpen = iceOffOpen;
        view.iceOnLocked = iceOnLocked; view.iceOffLocked = iceOffLocked;
        view.islandTabs = new AlbumView.TabUi[2];
        for (int i = 0; i < 2; i++)
        {
            var r = i == 0 ? AlbumUI.BeachTab : AlbumUI.IceTab;
            var b = HitButton("IslandTab_" + i, body, r.x, r.y, r.width, r.height);
            var art = Img("Art", b.transform, i == 0 ? beachOn : iceOffOpen, 0, i == 0 ? 0 : 3);
            view.islandTabs[i] = new AlbumView.TabUi { button = b, art = art };
        }
        var cb = HitButton("CloseButton", body, AlbumUI.CloseTab.x, AlbumUI.CloseTab.y, AlbumUI.CloseTab.width, AlbumUI.CloseTab.height);
        Img("Art", cb.transform, closeSprite, 0, 0);
        view.closeButton = cb;
        view.total = UiSceneBuilder.ShadowText(body, "Total", "0/0", 0, -2, AlbumUI.CloseTab.x - 4 + 1, TextAlignmentOptions.TopRight, C(246, 232, 200), UiSceneBuilder.Shadow);
        return view;
    }

}
