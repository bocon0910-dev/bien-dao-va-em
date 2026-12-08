using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;
using static Beach.Pixel.Pal;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/5. Mua thuyền + Phà: dựng hai bảng Canvas (BoatShopView, FerryView) trong UI/View + bake hình (PNG).
static class UiBoatFerryBuilder
{
    const string ShopDir = "Assets/Art/UI/BoatShop", FerryDir = "Assets/Art/UI/Ferry", LightDir = "Assets/Art/Lights";
    const int PanelH = 356, CardH = 76, FerryH = 120;

    static PixelCanvas Crop(PixelCanvas c, out int ox, out int oy)
    {
        int x0 = c.W, y0 = c.H, x1 = -1, y1 = -1;
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Opaque(x, y)) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
        ox = x0; oy = y0;
        if (x1 < x0) return new PixelCanvas(1, 1);
        var r = new PixelCanvas(x1 - x0 + 1, y1 - y0 + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) r.Set(x - x0, y - y0, c.Get(x, y));
        return r;
    }

    static PixelCanvas Sub(PixelCanvas c, RectInt r)
    {
        var o = new PixelCanvas(r.width, r.height);
        for (int y = 0; y < r.height; y++)
            for (int x = 0; x < r.width; x++) o.Set(x, y, c.Get(r.x + x, r.y + y));
        return o;
    }

    static Sprite CloseSprite(string dir)
    {
        var c = new PixelCanvas(InventoryArt.PanelW, 20);
        InventoryArt.Header(c, "", null, false);
        return UiSceneBuilder.Bake(Sub(c, InventoryArt.CloseRect), dir + "/CloseButton.png");
    }

    static void Cleanup<T>(string what) where T : Component
    {
        var old = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
    }

    static Image Img(string n, Transform parent, float x, float y, float w, float h, Color32 col, Sprite sp = null)
    {
        var r = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(r, x, y, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = sp; i.color = col; i.raycastTarget = false;
        return i;
    }

    static Button CloseButton(Transform body, Sprite sp)
    {
        var cr = InventoryArt.CloseRect;
        var im = Img("CloseButton", body, cr.x, cr.y, cr.width, cr.height, new Color32(255, 255, 255, 255), sp);
        im.raycastTarget = true;
        im.raycastPadding = new Vector4(-3, -3, -3, -3);
        var b = im.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = im;
        return b;
    }

    static Button OutsideButton(UiPanel panel)
    {
        var ob = panel.dim.gameObject.AddComponent<Button>();
        ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
        return ob;
    }

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/5. Mua thuyền + Phà")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;
        bool exist = Object.FindAnyObjectByType<BoatShopView>(FindObjectsInactive.Include) != null || Object.FindAnyObjectByType<FerryView>(FindObjectsInactive.Include) != null;
        if (exist && !EditorUtility.DisplayDialog("Dựng lại?", "Scene đã có bảng Mua thuyền / Phà. Xoá và dựng lại?", "Dựng lại", "Huỷ")) return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Cleanup<BoatShopView>("BoatShop"); Cleanup<FerryView>("Ferry");
            var shop = BuildShop();
            var ferry = BuildFerry();
            ConfirmView.Instance?.transform.SetAsLastSibling();
            var cv = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (cv != null) cv.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(shop.gameObject.scene);
            EditorSceneManager.SaveScene(shop.gameObject.scene);
            Selection.activeGameObject = shop.gameObject;
            Debug.Log("[BienDao] Đã dựng bảng Mua thuyền (UI/View/BoatShop) + Phà (UI/View/Ferry) và bake hình vào Assets/Art/UI/BoatShop, Ferry, Lights.");
        }
        finally { ArtBaker.EndBatch(); }
    }

    // =====================================================================
    static BoatShopView BuildShop()
    {
        int W = InventoryArt.PanelW;
        Color32 TM = UiSceneBuilder.TextMain, SH = UiSceneBuilder.Shadow, Gold = UiSceneBuilder.Gold;
        Color32 useCol = C(60, 100, 170), buyOn = C(62, 150, 84), buyOff = C(70, 74, 92);

        // ---- hình ----
        var icons = new Sprite[BoatTypes.All.Length];
        for (int i = 0; i < icons.Length; i++)
        {
            var src = i == 0 ? BeachArt.BoatCanvas(0f, 3) : BeachArt.MotorBoat(i, 0f, 0);
            icons[i] = UiSceneBuilder.Bake(Crop(src, out _, out _), ShopDir + "/BoatIcon_" + i + ".png");
        }
        var box = new PixelCanvas(58, 38);
        box.Rect(0, 0, 58, 38, C(20, 46, 76));
        for (int x = 0; x < 58; x += 3) box.Set(x, 38 - 6 + ((x + 9) / 3) % 2, C(46, 96, 140));
        var boxSp = UiSceneBuilder.Bake(box, ShopDir + "/BoatBox.png");
        var markC = new PixelCanvas(40, 20);
        BeachArt.BoatMarkInto(markC, 0, 0);
        var markCrop = Crop(markC, out int mox, out int moy);
        var markSp = UiSceneBuilder.Bake(markCrop, ShopDir + "/BoatMark.png");
        var coin = new PixelCanvas(8, 8); InventoryArt.Coin(coin, 0, 0);
        var coinSp = UiSceneBuilder.Bake(coin, ShopDir + "/Coin.png");
        var closeSp = CloseSprite(ShopDir);
        var spUse = UiSceneBuilder.ButtonSprite(useCol);
        var spOn = UiSceneBuilder.ButtonSprite(buyOn);
        var spOff = UiSceneBuilder.ButtonSprite(buyOff);
        ArtBaker.EnsureAtlas(ShopDir + "/BoatShop.spriteatlas", ShopDir);

        // ---- bảng ----
        var panel = UiSceneBuilder.Panel("BoatShop", W, PanelH, 0, C(80, 140, 220), out var body);
        panel.slide = 10; panel.previewInEditor = false;
        var view = panel.gameObject.AddComponent<BoatShopView>();
        view.panel = panel;
        view.boatIcons = icons;
        view.coinSprite = coinSp;      // hình quảng cáo (adSprite) do menu BienDao/Thuyền buồm/Thêm hàng… gán
        view.lookUse = new BoatShopView.Look { sprite = spUse, label = TM, shadow = UiSceneBuilder.Mul(useCol, 0.45f) };
        view.lookBuyOn = new BoatShopView.Look { sprite = spOn, label = TM, shadow = UiSceneBuilder.Mul(buyOn, 0.45f) };
        view.lookBuyOff = new BoatShopView.Look { sprite = spOff, label = C(150, 154, 170), shadow = UiSceneBuilder.Mul(buyOff, 0.45f) };

        var title = UiSceneBuilder.ShadowText(body, "Title", "Chú Sáu", 23, 3, 80, TextAlignmentOptions.TopLeft, TM, SH);
        Img("BoatMark", body, 4 + mox, 2 + moy, markSp.rect.width, markSp.rect.height, new Color32(255, 255, 255, 255), markSp);
        var coinImg = Img("MoneyCoin", body, 90, 4, 8, 8, new Color32(255, 255, 255, 255), coinSp);
        view.moneyCoin = coinImg;
        view.moneyText = UiSceneBuilder.ShadowText(body, "Money", "1.250", 112 - 60, 3, 60, TextAlignmentOptions.TopRight, Gold, SH);
        Img("HintBar", body, 6, 19, W - 12, 15, InventoryArt.TabOn);
        UiSceneBuilder.ShadowText(body, "Hint", "Thuyền xịn đi xa hơn", 0, 20, W, TextAlignmentOptions.Top, TM, SH);
        view.closeButton = CloseButton(body, closeSp);
        view.outsideButton = OutsideButton(panel);

        view.cards = new BoatShopView.Card[4];     // chèo/máy/tàu cá/buồm (Đảo Băng: máy/tàu cá/phá băng/buồm)
        for (int s = 0; s < 4; s++) view.cards[s] = BuildCard(body, s, W, boxSp, coinSp, spUse, useCol);

        // thông báo nhỏ ngay trên bảng (đứng yên)
        view.toast = UiSceneBuilder.Tip(panel.transform, "Toast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, PanelH / 2f + 4), "Đã mua Thuyền máy!");
        view.toast.hideInEditor = true;
        view.Preview();
        EditorUtility.SetDirty(view);
        return view;
    }

    static BoatShopView.Card BuildCard(Transform body, int slot, int W, Sprite boxSp, Sprite coinSp, Sprite spUse, Color32 useCol)
    {
        Color32 TM = UiSceneBuilder.TextMain, SH = UiSceneBuilder.Shadow, Dim = InventoryArt.TextDim;
        var c = new BoatShopView.Card();
        int rw = W - 12;
        var rt = UiSceneBuilder.Rect("Card" + slot, body);
        UiSceneBuilder.PlaceTL(rt, 6, 38 + slot * (CardH + 2), rw, CardH);
        c.border = rt.gameObject.AddComponent<Image>(); c.border.color = C(52, 64, 108); c.border.raycastTarget = false;
        Img("Inner", rt, 1, 1, rw - 2, CardH - 2, C(28, 34, 62));
        var boxI = Img("Box", rt, 3, 14, 58, 38, new Color32(255, 255, 255, 255), boxSp);
        boxI.gameObject.AddComponent<RectMask2D>();
        c.icon = Img("Boat", boxI.transform, 0, 0, 40, 20, new Color32(255, 255, 255, 255));

        c.nameText = UiSceneBuilder.ShadowText(rt, "Name", "Thuyền", 4, 2, 100, TextAlignmentOptions.TopLeft, TM, SH);
        c.brokenText = UiSceneBuilder.ShadowText(rt, "Broken", "Hỏng", rw - 4 - 50, 2, 50, TextAlignmentOptions.TopRight, C(255, 120, 100), SH);
        int tx = 65;
        UiSceneBuilder.ShadowText(rt, "HpLabel", "Máu", tx, 15, 40, TextAlignmentOptions.TopLeft, Dim, SH);
        c.hpText = UiSceneBuilder.ShadowText(rt, "HpValue", "100", tx + PixelFont.Measure("Máu") + 4, 15, 40, TextAlignmentOptions.TopLeft, TM, SH);
        UiSceneBuilder.ShadowText(rt, "SpeedLabel", "Tốc độ", tx, 27, 50, TextAlignmentOptions.TopLeft, Dim, SH);
        c.speedText = UiSceneBuilder.ShadowText(rt, "SpeedValue", "40", tx + PixelFont.Measure("Tốc độ") + 4, 27, 40, TextAlignmentOptions.TopLeft, TM, SH);
        c.bonusText = UiSceneBuilder.ShadowText(rt, "Bonus", "Câu +5%", tx, 39, 70, TextAlignmentOptions.TopLeft, UiSceneBuilder.Gold, SH);
        c.reachText = UiSceneBuilder.ShadowText(rt, "Reach", "Tới 200 m", 4, CardH - 16, 60, TextAlignmentOptions.TopLeft, C(150, 210, 240), SH);

        var br = new RectInt(rw - 54, CardH - 19, 50, 16);
        c.equippedText = UiSceneBuilder.ShadowText(rt, "Equipped", "Đang dùng", br.x + br.width - 60, br.y, 60, TextAlignmentOptions.TopRight, C(120, 236, 140), SH);
        c.button = UiSceneBuilder.MakeButton(rt, "Button", br, useCol, "Dùng", TM, out c.buttonImage, out c.buttonLabel);
        c.buttonImage.raycastPadding = new Vector4(-2, -2, -2, -2);
        c.coin = Img("Coin", c.button.transform, 20, 4, 8, 8, new Color32(255, 255, 255, 255), coinSp);
        c.priceText = UiSceneBuilder.ShadowText(c.button.transform, "Price", "1.200", 30, 1, 40, TextAlignmentOptions.TopLeft, TM, UiSceneBuilder.Mul(useCol, 0.45f));
        return c;
    }

    // =====================================================================
    static FerryView BuildFerry()
    {
        int W = InventoryArt.PanelW;
        Color32 TM = UiSceneBuilder.TextMain, SH = UiSceneBuilder.Shadow, Gold = UiSceneBuilder.Gold, Dim = InventoryArt.TextDim;
        Color32 go = C(62, 150, 84), no = C(70, 74, 92), travel = C(52, 120, 190);

        var closeSp = CloseSprite(FerryDir);
        Sprite tick(bool ok)
        {
            var c = new PixelCanvas(7, 7);
            c.Rect(0, 0, 7, 7, C(14, 16, 30));
            Color32 col = ok ? C(110, 230, 120) : C(240, 96, 84);
            string[] pat = ok ? new[] { "     ", "    #", "   # ", "# #  ", " #   " } : new[] { "#   #", " # # ", "  #  ", " # # ", "#   #" };
            for (int j = 0; j < 5; j++) for (int i = 0; i < 5; i++) if (pat[j][i] == '#') c.Set(1 + i, 1 + j, col);
            return UiSceneBuilder.Bake(c, FerryDir + (ok ? "/TickOk.png" : "/TickNo.png"));
        }
        var tOk = tick(true); var tNo = tick(false);
        var spGo = UiSceneBuilder.ButtonSprite(go);
        var spNo = UiSceneBuilder.ButtonSprite(no);
        var spTravel = UiSceneBuilder.ButtonSprite(travel);
        var lamp = ArtBaker.Bake(BeachArt.LightCookie(26), LightDir + "/LightCookie26.png");
        var deck = ArtBaker.Bake(BeachArt.LightCookie(40), LightDir + "/LightCookie40.png");
        ArtBaker.EnsureAtlas(FerryDir + "/Ferry.spriteatlas", FerryDir);

        var panel = UiSceneBuilder.Panel("Ferry", W, FerryH, 0, C(150, 210, 240), out var body);
        panel.slide = 10; panel.previewInEditor = false;
        var view = panel.gameObject.AddComponent<FerryView>();
        view.panel = panel;
        view.tickOk = tOk; view.tickNo = tNo;
        view.lampCookie = lamp; view.deckCookie = deck;
        view.lookOpen = new FerryView.Look { sprite = spGo, label = TM, shadow = UiSceneBuilder.Mul(go, 0.45f) };
        view.lookOpenOff = new FerryView.Look { sprite = spNo, label = C(150, 154, 170), shadow = UiSceneBuilder.Mul(no, 0.45f) };
        view.lookTravel = new FerryView.Look { sprite = spTravel, label = TM, shadow = UiSceneBuilder.Mul(travel, 0.45f) };

        UiSceneBuilder.ShadowText(body, "Title", "Thuyền trưởng", 23, 3, 90, TextAlignmentOptions.TopLeft, TM, SH);
        view.closeButton = CloseButton(body, closeSp);
        view.outsideButton = OutsideButton(panel);

        const int x = 8, y = 20;
        var lg = UiSceneBuilder.Rect("Locked", body); UiSceneBuilder.Stretch(lg); view.lockedGroup = lg.gameObject;
        UiSceneBuilder.ShadowText(lg, "Line1", "Tàu ta đi Đảo Băng.", x, y, 120, TextAlignmentOptions.TopLeft, TM, SH);
        UiSceneBuilder.ShadowText(lg, "Line2", "Muốn lên tàu thì:", x, y + 13, 120, TextAlignmentOptions.TopLeft, Dim, SH);
        view.fishLine = UiSceneBuilder.ShadowText(lg, "Fish", "Câu được 12/30 loài", x + 10, y + 32, 116, TextAlignmentOptions.TopLeft, C(255, 130, 110), SH);
        view.moneyLine = UiSceneBuilder.ShadowText(lg, "Money", "Phí 30.000 xu", x + 10, y + 45, 116, TextAlignmentOptions.TopLeft, C(255, 130, 110), SH);
        view.tickFish = Img("TickFish", lg, x, y + 36, 7, 7, new Color32(255, 255, 255, 255), tNo);
        view.tickMoney = Img("TickMoney", lg, x, y + 49, 7, 7, new Color32(255, 255, 255, 255), tNo);
        view.haveLine = UiSceneBuilder.ShadowText(lg, "Have", "(Bạn có 1.250 xu)", x, y + 58, 120, TextAlignmentOptions.TopLeft, Dim, SH);

        var og = UiSceneBuilder.Rect("Open", body); UiSceneBuilder.Stretch(og); view.openGroup = og.gameObject;
        view.greetLine = UiSceneBuilder.ShadowText(og, "Greeting", "Lên tàu đi cháu!", x, y, 120, TextAlignmentOptions.TopLeft, TM, SH);
        UiSceneBuilder.ShadowText(og, "Line2", "Thuyền của cháu", x, y + 18, 120, TextAlignmentOptions.TopLeft, Dim, SH);
        UiSceneBuilder.ShadowText(og, "Line3", "ta kéo theo luôn.", x, y + 31, 120, TextAlignmentOptions.TopLeft, Dim, SH);
        UiSceneBuilder.ShadowText(og, "Free", "Miễn phí!", x, y + 50, 120, TextAlignmentOptions.TopLeft, Gold, SH);

        view.actionButton = UiSceneBuilder.MakeButton(body, "ActionButton", new RectInt(W / 2 - 40, FerryH - 26, 80, 18), go, "Mở tuyến", TM, out view.actionImage, out view.actionLabel);
        view.actionImage.raycastPadding = new Vector4(-2, -2, -2, -2);

        view.toast = UiSceneBuilder.Tip(panel.transform, "Toast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, FerryH / 2f + 4), "Chưa đủ 30 loài cá!");
        view.toast.hideInEditor = true;
        view.Preview(false);
        EditorUtility.SetDirty(view);
        return view;
    }
}
