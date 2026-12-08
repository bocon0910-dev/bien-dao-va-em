using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Beach;
using Beach.Fishing;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;
using static Beach.Pixel.Pal;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/4. Bán cá + Nâng cấp: dựng bảng bán cá của ông Tư (ShopView) và bảng nâng cấp của chú Ba (UpgradeView)
/// trên Canvas, xuất mọi hình nền ra PNG (Assets/Art/UI/Shop, Assets/Art/UI/Upgrade). Chạy lại được (xoá bản cũ trước).
static class UiShopUpgradeBuilder
{
    const string ShopDir = "Assets/Art/UI/Shop", UpDir = "Assets/Art/UI/Upgrade";
    static readonly Color32 White = new Color32(255, 255, 255, 255);
    static readonly Color32 TextMain = UiSceneBuilder.TextMain, Shadow = UiSceneBuilder.Shadow, Gold = UiSceneBuilder.Gold;
    static readonly Color32 TextDim = InventoryArt.TextDim, TabOn = InventoryArt.TabOn, TabOff = InventoryArt.TabOff;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/4. Bán cá + Nâng cấp")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;

        var oldShop = Object.FindAnyObjectByType<ShopView>(FindObjectsInactive.Include);
        var oldUp = Object.FindAnyObjectByType<UpgradeView>(FindObjectsInactive.Include);
        if ((oldShop != null || oldUp != null) &&
            !EditorUtility.DisplayDialog("Dựng lại?", "Scene đã có bảng Bán cá / Nâng cấp. Xoá bản cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            if (oldShop != null) { if (oldShop.toast != null) Undo.DestroyObjectImmediate(oldShop.toast.gameObject); Undo.DestroyObjectImmediate(oldShop.gameObject); }
            if (oldUp != null) { if (oldUp.toast != null) Undo.DestroyObjectImmediate(oldUp.toast.gameObject); Undo.DestroyObjectImmediate(oldUp.gameObject); }

            var shop = BuildShop();
            var up = BuildUpgrade();

            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();      // hộp xác nhận luôn trên cùng

            ArtBaker.EnsureAtlas(ShopDir + "/Shop.spriteatlas", ShopDir);
            ArtBaker.EnsureAtlas(UpDir + "/Upgrade.spriteatlas", UpDir);
            EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
            EditorSceneManager.SaveScene(shop.gameObject.scene);
            Selection.activeGameObject = shop.gameObject;
            Debug.Log("[BienDao] Đã dựng bảng Bán cá (UI/View/ShopPanel) + Nâng cấp (UI/View/UpgradePanel) trên Canvas.");
        }
        finally { ArtBaker.EndBatch(); }
    }

    // =====================================================================
    //  tiện ích
    // =====================================================================
    static RectTransform Group(Transform p, string n, float x, float y, float w, float h)
    {
        var r = UiSceneBuilder.Rect(n, p);
        UiSceneBuilder.PlaceTL(r, x, y, w, h);
        return r;
    }

    static Image Img(Transform p, string n, float x, float y, float w, float h, Color32 col, Sprite sp = null, bool sliced = false, bool raycast = false)
    {
        var r = Group(p, n, x, y, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = sp; i.color = col; i.raycastTarget = raycast;
        if (sliced) i.type = Image.Type.Sliced;
        return i;
    }

    static Button ImgButton(Transform p, string n, RectInt r, Sprite sp, out Image img)
    {
        img = Img(p, n, r.x, r.y, r.width, r.height, White, sp, false, true);
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = img;
        return b;
    }

    static Sprite Px(PixelCanvas c, string path) => UiSceneBuilder.Bake(c, path);

    static PixelCanvas CloseArt()
    {
        var c = new PixelCanvas(12, 12);
        Color32 red = C(176, 52, 60);
        c.Rect(1, 0, 10, 12, red); c.Rect(0, 1, 12, 10, red);
        c.Rect(1, 10, 10, 1, C(126, 30, 44));
        for (int i = 0; i < 6; i++) { c.Set(3 + i, 3 + i, TextMain); c.Set(8 - i, 3 + i, TextMain); }
        return c;
    }

    static PixelCanvas CoinArt() { var c = new PixelCanvas(8, 8); InventoryArt.Coin(c, 0, 0); return c; }

    /// Cửa sổ chung: tiêu đề + tiền + nút đóng. Trả về các thành phần.
    static void Header(Transform body, string title, Sprite coin, Sprite close, out PixelText titleT, out PixelText moneyT, out RectTransform moneyCoin, out Button closeBtn)
    {
        titleT = UiSceneBuilder.ShadowText(body, "Title", title, 23, 3, 80, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        int right = InventoryArt.CloseRect.x - 6;
        moneyT = UiSceneBuilder.ShadowText(body, "Money", "1.250", right - 60, 3, 60, TextAlignmentOptions.TopRight, Gold, Shadow);
        moneyCoin = Img(body, "MoneyCoin", right - 40, 4, 8, 8, White, coin).rectTransform;
        closeBtn = ImgButton(body, "CloseButton", InventoryArt.CloseRect, close, out _);
    }

    // =====================================================================
    //  BÁN CÁ
    // =====================================================================
    static ShopView BuildShop()
    {
        const int W = InventoryArt.PanelW, H = ShopArt.ShopH;
        var coin = Px(CoinArt(), ShopDir + "/Coin.png");
        var close = Px(CloseArt(), ShopDir + "/Close.png");
        var glow = Px(GlowArt(), ShopDir + "/SlotGlow.png");
        var check = Px(CheckArt(), ShopDir + "/SlotCheck.png");
        var star = Px(StarArt(), ShopDir + "/SlotStar.png");
        var lockS = Px(LockArt(), ShopDir + "/SlotLock.png");
        var hollow = new PixelCanvas(3, 3);
        hollow.Rect(0, 0, 3, 3, White); hollow.Rect(1, 1, 1, 1, new Color32(0, 0, 0, 0));
        var borderS = UiSceneBuilder.BakeSliced(hollow, ShopDir + "/SlotBorder.png", new Vector4(1, 1, 1, 1));

        var panel = UiSceneBuilder.Panel("ShopPanel", W, H, -6, C(200, 160, 70), out var body);
        panel.slide = 10f; panel.dimAlpha = 0.6f;
        var view = panel.gameObject.AddComponent<ShopView>();
        view.panel = panel;

        Img(body, "Coin", 7, 5, 8, 8, White, coin);
        Header(body, "Ông Tư", coin, close, out view.title, out view.moneyText, out view.moneyCoin, out view.closeButton);
        var ob = panel.dim.gameObject.AddComponent<Button>();
        ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
        view.outsideButton = ob;

        // dải hướng dẫn thay hàng tab
        Img(body, "HintStrip", 6, 19, W - 12, 15, TabOn);
        Img(body, "HintStripLine", 6, 34, W - 12, 2, TabOn);
        UiSceneBuilder.ShadowText(body, "Hint", "Chọn cá để bán", 0, 20, W, TextAlignmentOptions.Top, TextMain, Shadow);
        view.emptyText = UiSceneBuilder.ShadowText(body, "EmptyText", "Balo chưa có cá", 0, 60, W, TextAlignmentOptions.Top, TextDim, Shadow);

        // 10 ô cá
        var slotsRoot = Group(body, "Slots", 0, 0, W, H);
        view.slots = new ShopView.SlotView[InventoryArt.PerPage];
        for (int s = 0; s < view.slots.Length; s++)
        {
            var sr = InventoryArt.SlotRect(s);
            var sv = new ShopView.SlotView();
            sv.root = Group(slotsRoot, "Slot" + s, sr.x, sr.y, sr.width, sr.height);
            sv.frame = Img(sv.root, "Frame", 0, 0, sr.width, sr.height, InventoryArt.SlotEdge, null, false, true);
            sv.button = sv.root.gameObject.AddComponent<Button>();
            sv.button.transition = Selectable.Transition.None; sv.button.targetGraphic = sv.frame;
            sv.fill = Img(sv.root, "Fill", 1, 1, sr.width - 2, sr.height - 2, InventoryArt.SlotBg);
            sv.edgeTop = Img(sv.root, "EdgeTop", 1, 1, sr.width - 2, 1, InventoryArt.SlotIn);
            sv.edgeLeft = Img(sv.root, "EdgeLeft", 1, 1, 1, sr.height - 2, InventoryArt.SlotIn);
            sv.glow = Img(sv.root, "Glow", 2, 2, 56, 23, White, glow);
            sv.fish = Img(sv.root, "Fish", 0, 0, 16, 8, White);
            sv.rarityLine = Img(sv.root, "RarityLine", 2, sr.height - 3, sr.width - 4, 1, White);
            sv.star = Img(sv.root, "Star", sr.width - 8, 3, 5, 5, White, star);
            sv.tagBg = Img(sv.root, "PriceBg", 20, 15, 38, 10, new Color32(14, 16, 30, 230));
            sv.coin = Img(sv.root, "PriceCoin", 21, 16, 8, 8, White, coin);
            var pt = UiSceneBuilder.Text("PriceText", sv.root, "123", Gold, TextAlignmentOptions.TopLeft);
            UiSceneBuilder.PlaceTL(pt.rectTransform, 30, 16 + 1 - PixelFont.Above, 40, 13);
            sv.priceText = pt;
            sv.border = Img(sv.root, "CheckedBorder", -1, -1, sr.width + 2, sr.height + 2, White, borderS, true);
            sv.border.fillCenter = false;
            sv.check = Img(sv.root, "CheckMark", 2, 2, 9, 8, White, check);
            sv.lockIcon = Img(sv.root, "Lock", sr.width / 2 - 3, sr.height / 2 - 4, 7, 8, White, lockS);
            view.slots[s] = sv;
        }

        // nút trang
        Color32 blue = C(60, 80, 136), off = C(40, 46, 70), green = C(60, 140, 90), orange = C(226, 150, 40), grey = C(70, 74, 92);
        view.prevButton = UiSceneBuilder.MakeButton(body, "PrevButton", InventoryArt.PrevRect, blue, "<", TextMain, out view.prevImage, out view.prevLabel);
        view.nextButton = UiSceneBuilder.MakeButton(body, "NextButton", InventoryArt.NextRect, blue, ">", TextMain, out view.nextImage, out view.nextLabel);
        view.pageText = UiSceneBuilder.ShadowText(body, "PageText", "Trang 1/2", 0, InventoryArt.PrevRect.y + 1 - PixelFont.Above + 3, W, TextAlignmentOptions.Top, TextDim, Shadow);

        // chân bảng
        Img(body, "FooterLine", 6, 210, W - 12, 1, TabOn);
        view.allButton = UiSceneBuilder.MakeButton(body, "AllButton", ShopArt.AllRect, blue, "Tất cả", TextMain, out view.allImage, out view.allLabel);
        Img(body, "TotalCoin", 47, 219, 8, 8, White, coin);
        view.totalText = UiSceneBuilder.ShadowText(body, "TotalText", "0", 57, 219 - PixelFont.Above + 1, 36, TextAlignmentOptions.TopLeft, TextDim, Shadow);
        view.sellButton = UiSceneBuilder.MakeButton(body, "SellButton", ShopArt.SellRect, grey, "Bán", TextMain, out view.sellImage, out view.sellLabel);

        view.pagerOn = Style(blue, TextMain); view.pagerOff = Style(off, TextDim);
        view.allEmpty = Style(off, TextDim); view.allPicked = Style(green, TextMain); view.allNormal = Style(blue, TextMain);
        view.sellOn = Style(orange, TextMain); view.sellOff = Style(grey, new Color32(140, 144, 160, 255));

        // thông báo nổi phía trên bảng (đáy ô nhắc cách mép trên bảng 4 px)
        var ui = UiSceneBuilder.EnsureCanvas();
        view.toast = UiSceneBuilder.Tip(ui.view, "ShopToast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, H / 2f + 4 - 6), "+1.250 xu (3 con)");
        view.toast.hideInEditor = true;
        Undo.RegisterCreatedObjectUndo(view.toast.gameObject, "ShopToast");

        try { Sample(view); } catch (System.Exception e) { Debug.LogWarning("[BienDao] Không điền được cá mẫu: " + e.Message); }
        EditorUtility.SetDirty(view);
        panel.previewInEditor = false;
        return view;
    }

    static ShopView.BtnStyle Style(Color32 body, Color32 label)
    {
        return new ShopView.BtnStyle { sprite = UiSceneBuilder.ButtonSprite(body), body = body, label = label };
    }

    static void Sample(ShopView view)
    {
        var list = new List<Catch>();
        var all = FishData.All;
        for (int i = 0; i < 13 && all.Length > 0; i++)
        {
            var sp = all[(i * 5) % all.Length];
            float cm = Mathf.Lerp(sp.MinCm, sp.MaxCm, 0.4f), ratio = cm / sp.MaxCm;
            list.Add(new Catch { Species = sp, Cm = Mathf.RoundToInt(cm), Kg = sp.KgAtMax * ratio * ratio * ratio, Big = i % 4 == 1, Place = "" });
        }
        view.Refresh(0, new HashSet<int> { 0, 2 }, list, 15);
    }

    // ---- hình ô cá ----
    static PixelCanvas GlowArt()
    {
        var c = new PixelCanvas(56, 23);
        var r0 = InventoryArt.SlotRect(0);                // toạ độ tuyệt đối để vân chấm giống bản vẽ cũ
        int cx = r0.x + r0.width / 2, cy = r0.y + 10;
        for (int y = r0.y + 2; y < r0.y + r0.height - 3; y++)
            for (int x = r0.x + 2; x < r0.x + r0.width - 2; x++)
            {
                float dx = (x - cx) / 26f, dy = (y - cy) / 12f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < 1f && Noise.Bayer(x, y) < (1 - d) * 0.6f) c.Set(x - r0.x - 2, y - r0.y - 2, White);
            }
        return c;
    }

    static PixelCanvas CheckArt()
    {
        var c = new PixelCanvas(9, 8);
        c.Rect(0, 0, 9, 8, C(40, 140, 70));
        Color32 w = TextMain; int x = 1, y = 1;
        c.Set(x + 1, y + 3, w); c.Set(x + 2, y + 4, w); c.Set(x + 3, y + 5, w);
        c.Set(x + 4, y + 4, w); c.Set(x + 5, y + 3, w); c.Set(x + 6, y + 2, w); c.Set(x + 6, y + 1, w);
        return c;
    }

    static PixelCanvas StarArt()      // như FishArt.Star
    {
        var c = new PixelCanvas(5, 5);
        Color32 col = C(255, 196, 92), d = Mul(col, 0.6f);
        c.Set(2, 0, col); c.Rect(1, 1, 3, 1, col); c.Rect(0, 2, 5, 1, col); c.Rect(1, 3, 3, 1, col);
        c.Set(0, 4, d); c.Set(4, 4, d); c.Set(2, 2, C(255, 255, 240));
        return c;
    }

    static PixelCanvas LockArt()
    {
        var c = new PixelCanvas(7, 8);
        Color32 l = C(70, 78, 106);
        c.Rect(1, 0, 5, 1, l); c.Set(1, 1, l); c.Set(5, 1, l); c.Set(1, 2, l); c.Set(5, 2, l);
        c.Rect(0, 3, 7, 5, l);
        c.Set(3, 5, C(16, 18, 32));
        return c;
    }

    // =====================================================================
    //  NÂNG CẤP
    // =====================================================================
    static UpgradeView BuildUpgrade()
    {
        const int W = InventoryArt.PanelW, H = UpgradeArt.PanelH;
        var coin = Px(CoinArt(), UpDir + "/Coin.png");
        coinSprite = coin;
        var close = Px(CloseArt(), UpDir + "/Close.png");

        // cần câu theo từng chiếc, balo theo cấp
        int nRods = Beach.Progress.Rods.Length;
        var rodIcons = new Sprite[nRods];
        for (int i = 0; i < nRods; i++) { var c = new PixelCanvas(18, 18); InventoryArt.DrawRod(c, 0, 0, i); rodIcons[i] = Px(c, UpDir + "/Rod_" + i + ".png"); }
        int nBags = Beach.Progress.Bags.Length;
        var bagIcons = new Sprite[nBags];
        for (int i = 0; i < nBags; i++) { var c = new PixelCanvas(13, 14); InventoryArt.DrawBackpack(c, 0, 0, i); bagIcons[i] = Px(c, UpDir + "/Bag_" + i + ".png"); }
        var weightIcon = Px(StatIconArt(0), UpDir + "/StatWeight.png");
        var luckIcon = Px(StatIconArt(1), UpDir + "/StatLuck.png");
        var adSprite = Px(AdIconArt(), UpDir + "/AdPlay.png");
        var harpIcons = new Sprite[3];
        for (int i = 0; i < 3; i++) { var c = new PixelCanvas(9, 9); UpgradeArt.HarpoonIcon(c, 0, 0, i); harpIcons[i] = Px(c, UpDir + "/Harpoon_" + i + ".png"); }
        var bigHarp = new PixelCanvas(46, 24); UpgradeArt.DrawHarpoonBig(bigHarp, 2, 4, 40);
        var harpBig = Px(bigHarp, UpDir + "/HarpoonBig.png");
        var tabNotch = new PixelCanvas(3, 3); tabNotch.Rect(1, 0, 1, 3, White); tabNotch.Rect(0, 1, 3, 2, White);
        var tabBg = UiSceneBuilder.BakeSliced(tabNotch, UpDir + "/TabBg.png", new Vector4(1, 1, 1, 1));

        var panel = UiSceneBuilder.Panel("UpgradePanel", W, H, 0, C(86, 170, 160), out var body);
        panel.slide = 10f; panel.dimAlpha = 0.6f;
        var view = panel.gameObject.AddComponent<UpgradeView>();
        view.panel = panel;
        view.rodIcons = rodIcons; view.bagIcons = bagIcons;
        adIconSprite = adSprite;

        view.headerRod = Img(body, "HeaderRod", 2, 0, 18, 18, White, rodIcons[0]);
        Header(body, "Chú Ba", coin, close, out view.title, out view.moneyText, out view.moneyCoin, out view.closeButton);
        var ob = panel.dim.gameObject.AddComponent<Button>();
        ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
        view.outsideButton = ob;

        // ---- 3 thẻ ----
        Img(body, "TabLine", 6, 34, W - 12, 2, TabOn);
        var icons = new[] { InventoryArt.TabIcon.Rod, InventoryArt.TabIcon.Bag, InventoryArt.TabIcon.Harpoon };
        var names = new[] { "Cần câu", "Balo", "Lao" };
        var tabNames = new[] { "Rod", "Bag", "Harpoon" };
        view.tabs = new UpgradeView.TabView[3];
        for (int i = 0; i < 3; i++)
        {
            var tv = new UpgradeView.TabView();
            var r = InventoryArt.TabRect(i, 3, 0);
            tv.root = Group(body, "Tab" + tabNames[i], r.x, r.y, r.width, r.height);
            tv.bg = Img(tv.root, "Bg", 0, 0, r.width, r.height, i == 0 ? TabOn : TabOff, tabBg, true, true);
            tv.button = tv.root.gameObject.AddComponent<Button>();
            tv.button.transition = Selectable.Transition.None; tv.button.targetGraphic = tv.bg;
            tv.hi = Img(tv.root, "Highlight", 1, 0, r.width - 2, 1, C(120, 150, 214));
            var on = InventoryArt.TabIconArt(icons[i]);
            var offc = InventoryArt.TabIconArt(icons[i]);
            for (int k = 0; k < offc.Px.Length; k++) { var p = offc.Px[k]; if (p.a > 0) offc.Px[k] = Lerp(p, TabOff, 0.45f); }
            tv.iconOn = Px(on, UpDir + "/Tab" + tabNames[i] + "_On.png");
            tv.iconOff = Px(offc, UpDir + "/Tab" + tabNames[i] + "_Off.png");
            tv.icon = Img(tv.root, "Icon", 6, 2, 12, 11, White, tv.iconOn);
            tv.label = UiSceneBuilder.ShadowText(tv.root, "Label", names[i], 21, 1, 60, TextAlignmentOptions.TopLeft, TextMain, Shadow);
            view.tabs[i] = tv;
        }

        Color32 green = C(62, 150, 84), grey = C(70, 74, 92), use = C(52, 116, 108);
        view.btnGreen = UiSceneBuilder.ButtonSprite(green); view.btnGrey = UiSceneBuilder.ButtonSprite(grey); view.btnUse = UiSceneBuilder.ButtonSprite(use);

        // ---- thẻ Cần câu ----
        var rodsG = Group(body, "RodsTab", 0, 0, W, H);
        view.rodsGroup = rodsG.gameObject;
        view.rods = new UpgradeView.RodRow[Beach.Progress.RodsPerIsland + 1];     // +1 = hàng cần mở bằng quảng cáo
        for (int row = 0; row < view.rods.Length; row++)
        {
            var rr = new UpgradeView.RodRow();
            var r = UpgradeArt.RodRowRect(row);
            var root = Group(rodsG, "Rod" + row, r.x, r.y, r.width, r.height);
            rr.root = root.gameObject;
            rr.frame = Img(root, "Frame", 0, 0, r.width, r.height, C(52, 64, 108));
            rr.fill = Img(root, "Fill", 1, 1, r.width - 2, r.height - 2, C(28, 34, 62));
            rr.icon = Img(root, "RodIcon", 3, 13, 18, 18, White, rodIcons[Mathf.Min(row, nRods - 1)]);
            root.name = row < Beach.Progress.RodsPerIsland ? "Rod" + row : "RodAd";
            rr.name = UiSceneBuilder.ShadowText(root, "Name", "Cần Gỗ", 24, 2, 96, TextAlignmentOptions.TopLeft, TextMain, Shadow);
            rr.powerIcon = Img(root, "PowerIcon", 24, 14, 9, 10, White, weightIcon);
            rr.power = UiSceneBuilder.ShadowText(root, "Power", "12", 35, 11, 30, TextAlignmentOptions.TopLeft, C(244, 110, 80), Shadow);
            rr.luckIcon = Img(root, "LuckIcon", 59, 14, 9, 10, White, luckIcon);
            rr.luck = UiSceneBuilder.ShadowText(root, "Luck", "+2", 70, 11, 30, TextAlignmentOptions.TopLeft, C(120, 226, 110), Shadow);
            var br = UpgradeArt.RodBuyRect(row); br.x -= r.x; br.y -= r.y;
            rr.buy = MakeBuy(root, "Buy", br, br.y + 4, green, use);
            view.rods[row] = rr;
        }

        // ---- thẻ Balo ----
        var bagG = Group(body, "BagTab", 0, 0, W, H);
        view.bagGroup = bagG.gameObject;
        var card = UpgradeArt.BagCard;
        var bag = Group(bagG, "BagCard", card.x, card.y, card.width, card.height);
        Img(bag, "Frame", 0, 0, card.width, card.height, C(52, 64, 108));
        Img(bag, "Fill", 1, 1, card.width - 2, card.height - 2, C(28, 34, 62));
        view.bagIconCur = Img(bag, "BagCurrent", 6, 6, 13, 14, White, bagIcons[0]);
        var arrow = UiSceneBuilder.Text("Arrow", bag, "→", TextDim, TextAlignmentOptions.TopLeft);
        UiSceneBuilder.PlaceTL(arrow.rectTransform, 24, 10 - PixelFont.Above, 10, 13);
        view.bagArrow = arrow;
        view.bagIconNext = Img(bag, "BagNext", 35, 6, 13, 14, White, bagIcons[Mathf.Min(1, nBags - 1)]);
        view.bagName = UiSceneBuilder.ShadowText(bag, "Name", "Balo vải", 5, 23, 110, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        view.bagCapLabel = UiSceneBuilder.ShadowText(bag, "CapacityLabel", "Sức chứa:", 5, 36, 60, TextAlignmentOptions.TopLeft, TextDim, Shadow);
        view.bagCapValue = UiSceneBuilder.ShadowText(bag, "CapacityValue", "10 → 15 con", 5 + PixelFont.Measure("Sức chứa:") + 4, 36, 80, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        view.bagBarOuter = new Image[nBags]; view.bagBarInner = new Image[nBags];
        for (int k = 0; k < nBags; k++)
        {
            view.bagBarOuter[k] = Img(bag, "Mark" + k, 5 + k * 29, 54, 27, 5, C(150, 96, 40));
            view.bagBarInner[k] = Img(view.bagBarOuter[k].transform, "Inner", 1, 1, 25, 3, C(238, 164, 74));
        }
        var bb = UpgradeArt.BagBuyRect; bb.x -= card.x; bb.y -= card.y;
        view.bagBuy = MakeBuy(bag, "Buy", bb, bb.y + 1, green, use);

        // ---- thẻ Lao: thẻ mua ----
        var hbG = Group(body, "HarpoonBuyTab", card.x, card.y, card.width, card.height);
        view.harpoonBuyGroup = hbG.gameObject;
        Img(hbG, "Frame", 0, 0, card.width, card.height, C(52, 64, 108));
        Img(hbG, "Fill", 1, 1, card.width - 2, card.height - 2, C(28, 34, 62));
        Img(hbG, "HarpoonBig", 4, 0, 46, 24, White, harpBig);
        UiSceneBuilder.ShadowText(hbG, "Name", "Lao móc", 52, 4, 70, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        UiSceneBuilder.ShadowText(hbG, "Sub", "Săn cá mập", 52, 16, 70, TextAlignmentOptions.TopLeft, Gold, Shadow);
        UiSceneBuilder.ShadowText(hbG, "Desc1", "Cá mập nổi vây", 5, 34, 115, TextAlignmentOptions.TopLeft, TextDim, Shadow);
        UiSceneBuilder.ShadowText(hbG, "Desc2", "trong tầm là tự ném", 5, 46, 115, TextAlignmentOptions.TopLeft, TextDim, Shadow);
        UiSceneBuilder.ShadowText(hbG, "Forever", "Dùng mãi", 5, 72, 60, TextAlignmentOptions.TopLeft, TextMain, Shadow);
        view.harpoonBuy = MakeBuy(hbG, "Buy", bb, bb.y + 1, green, use);

        // ---- thẻ Lao: 3 chỉ số ----
        var stG = Group(body, "HarpoonStatsTab", 0, 0, W, H);
        view.harpoonStatsGroup = stG.gameObject;
        view.stats = new UpgradeView.StatRow[3];
        Color32[] hcol = view.harpoonColors;
        for (int i = 0; i < 3; i++)
        {
            var s = new UpgradeView.StatRow();
            var r = UpgradeArt.RowRect(i);
            var root = Group(stG, "Stat" + i, r.x, r.y, r.width, r.height);
            s.root = root.gameObject;
            Img(root, "Frame", 0, 0, r.width, r.height, C(52, 64, 108));
            Img(root, "Fill", 1, 1, r.width - 2, r.height - 2, C(28, 34, 62));
            s.icon = Img(root, "Icon", 4, 4, 9, 9, White, harpIcons[i]);
            s.name = UiSceneBuilder.ShadowText(root, "Name", "Sức mạnh", 16, 1, 70, TextAlignmentOptions.TopLeft, TextMain, Shadow);
            s.level = UiSceneBuilder.ShadowText(root, "Level", "0/10", r.width - 5 - 50, 1, 50, TextAlignmentOptions.TopRight, TextDim, Shadow);
            int n = Beach.Progress.MaxStat;
            s.barOuter = new Image[n]; s.barInner = new Image[n]; s.barHi = new Image[n];
            for (int k = 0; k < n; k++)
            {
                s.barOuter[k] = Img(root, "Bar" + k, 5 + k * 11, 17, 10, 5, C(18, 22, 40));
                s.barInner[k] = Img(s.barOuter[k].transform, "Inner", 1, 1, 8, 3, C(38, 46, 78));
                s.barHi[k] = Img(s.barOuter[k].transform, "Highlight", 1, 1, 8, 1, White);
            }
            s.effect = UiSceneBuilder.ShadowText(root, "Effect", "10 → 12", 5, 27, 110, TextAlignmentOptions.TopLeft, TextMain, Shadow);
            var br = UpgradeArt.StatBuyRect(i); br.x -= r.x; br.y -= r.y;
            s.buy = MakeBuy(root, "Buy", br, br.y + 1, green, use);
            view.stats[i] = s;
        }

        // thông báo nổi phía trên bảng
        var ui = UiSceneBuilder.EnsureCanvas();
        view.toast = UiSceneBuilder.Tip(ui.view, "UpgradeToast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, H / 2f + 4), "Đã mua Cần Gỗ!");
        view.toast.hideInEditor = true;
        Undo.RegisterCreatedObjectUndo(view.toast.gameObject, "UpgradeToast");

        try { view.Refresh(0); } catch (System.Exception e) { Debug.LogWarning("[BienDao] Không điền được nội dung mẫu: " + e.Message); }
        EditorUtility.SetDirty(view);
        panel.previewInEditor = false;
        return view;
    }

    /// Nút mua: khung nút + đồng xu + giá + chữ "Dùng"; dòng trạng thái ("Đang dùng", "Tối đa") đặt ngay cạnh, canh phải theo mép phải nút.
    static UpgradeView.BuyBtn MakeBuy(Transform parent, string n, RectInt r, int statusTop, Color32 green, Color32 use)
    {
        var b = new UpgradeView.BuyBtn();
        b.button = UiSceneBuilder.MakeButton(parent, n, r, green, "Dùng", TextMain, out b.image, out b.label);
        b.coin = Img(b.button.transform, "Coin", 0, 4, 8, 8, White, coinSprite).rectTransform;
        b.price = UiSceneBuilder.ShadowText(b.button.transform, "Price", "500", 10, 5 - PixelFont.Above, 40, TextAlignmentOptions.TopLeft, TextMain, UiSceneBuilder.Mul(green, 0.45f));
        b.adIcon = Img(b.button.transform, "AdIcon", 3, 4, 8, 8, White, adIconSprite);
        b.adIcon.gameObject.SetActive(false);
        b.status = UiSceneBuilder.ShadowText(parent, n + "Status", "Tối đa", r.x, statusTop, r.width, TextAlignmentOptions.TopRight, C(120, 236, 140), Shadow);
        return b;
    }

    static Sprite coinSprite, adIconSprite;

    /// Biểu tượng ▶ (xem quảng cáo) 8×8 – cạnh chữ "Xem QC" trên nút của hàng cần quảng cáo.
    static PixelCanvas AdIconArt()
    {
        var c = new PixelCanvas(8, 8);
        Color32 w = TextMain;
        int[] hs = { 8, 7, 5, 4, 2, 1 };       // tam giác ▶ thu dần về phải
        for (int x = 0; x < hs.Length; x++) c.Rect(1 + x, (8 - hs[x]) / 2, 1, hs[x], w);
        return c;
    }

    static PixelCanvas StatIconArt(int stat)
    {
        var c = new PixelCanvas(9, 10);
        UpgradeArt.StatIcon(c, 0, 0, stat);
        return c;
    }
}
