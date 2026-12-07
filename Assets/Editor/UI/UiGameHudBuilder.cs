using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Beach;
using Beach.Fishing;
using Beach.Pixel;
using Beach.EditorTools;
using Beach.UI;
using static Beach.Pixel.Pal;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/11. Thẻ cá + HUD biển: dựng giao diện Canvas của thẻ cá (CatchCardView) và HUD khi ra khơi (SeaHudView)
/// trong UI/View + bake hình (PNG) vào Assets/Art/UI/GameHud.
static class UiGameHudBuilder
{
    const string ArtDir = "Assets/Art/UI/GameHud";
    static readonly Color32 Ink = new Color32(16, 12, 26, 255);

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/11. Thẻ cá + HUD biển")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;
        var oldCard = Object.FindAnyObjectByType<CatchCardView>(FindObjectsInactive.Include);
        var oldSea = Object.FindAnyObjectByType<SeaHudView>(FindObjectsInactive.Include);
        if ((oldCard != null || oldSea != null) &&
            !EditorUtility.DisplayDialog("Dựng lại?", "Scene đã có thẻ cá / HUD biển. Xoá bản cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            if (oldCard != null) Undo.DestroyObjectImmediate(oldCard.gameObject);
            if (oldSea != null)
            {
                if (oldSea.bar != null) Undo.DestroyObjectImmediate(oldSea.bar.gameObject);
                if (oldSea.banner != null) Undo.DestroyObjectImmediate(oldSea.banner.gameObject);
                Undo.DestroyObjectImmediate(oldSea.gameObject);
            }
            var ui = UiSceneBuilder.EnsureCanvas();
            var scene = ui.gameObject.scene;
            BuildCatchCard(ui);
            BuildSeaHud(ui);
            ArtBaker.EnsureAtlas(ArtDir + "/GameHud.spriteatlas", ArtDir);
            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[BienDao] Đã dựng thẻ cá (UI/View/CatchCard) + HUD biển (UI/View/SeaHud, SafeArea/SeaHudBar, SafeArea/SeaHudBanner). Hình: " + ArtDir);
        }
        finally { ArtBaker.EndBatch(); }
    }

    // =====================================================================
    //  THẺ CÁ
    // =====================================================================
    const int CW = 156, CH = 58;

    static void BuildCatchCard(UiCanvas ui)
    {
        var rootR = UiSceneBuilder.Rect("CatchCard", ui.view);
        Undo.RegisterCreatedObjectUndo(rootR.gameObject, "CatchCard");
        UiSceneBuilder.Stretch(rootR);
        var v = rootR.gameObject.AddComponent<CatchCardView>();

        v.frames = new Sprite[5];
        v.rarityColors = new Color[5];
        for (int r = 0; r < 5; r++)
        {
            v.frames[r] = UiSceneBuilder.Bake(CardFrame((Rarity)r), ArtDir + "/CatchCard_" + r + ".png");
            v.rarityColors[r] = FishData.RarityColor((Rarity)r);
        }

        var card = UiSceneBuilder.Rect("Card", rootR);
        UiSceneBuilder.Place(card, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -v.restTop), new Vector2(CW, CH));
        v.card = card;
        v.cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        v.cardGroup.blocksRaycasts = false; v.cardGroup.interactable = false;
        v.frame = card.gameObject.AddComponent<Image>();
        v.frame.sprite = v.frames[0]; v.frame.raycastTarget = false;

        var fish = UiSceneBuilder.Rect("Fish", card);
        UiSceneBuilder.PlaceTL(fish, 8, 12, 38, 30);
        v.fishImage = fish.gameObject.AddComponent<Image>();
        v.fishImage.raycastTarget = false; v.fishImage.enabled = false;

        var tm = UiSceneBuilder.TextMain; var sh = UiSceneBuilder.Shadow;
        var left = TextAlignmentOptions.TopLeft;
        var dim = new Color32(196, 210, 236, 255);
        v.nameText = UiSceneBuilder.ShadowText(card, "Name", "Cá thu", 53, 3, 100, left, tm, sh);
        v.rarityText = UiSceneBuilder.ShadowText(card, "Rarity", "Thường", 53, 16, 100, left, v.rarityColors[0], sh);
        v.sizeText = UiSceneBuilder.ShadowText(card, "Size", "30 cm", 53, 29, 60, left, dim, sh);
        v.kgText = UiSceneBuilder.ShadowText(card, "Weight", "350 g", 53 + 38 + 8, 29, 60, left, dim, sh);
        v.bigText = UiSceneBuilder.ShadowText(card, "BigMark", "Cỡ bự!", 53, 42, 100, left, new Color32(255, 170, 90, 255), sh);
        v.bigText.gameObject.SetActive(false); v.bigText.under.gameObject.SetActive(false);

        v.hintTip = UiSceneBuilder.Tip(rootR, "HintTip", 1, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 64), "Chạm hoặc giữ để kéo!");
        v.hintTip.hideInEditor = true;
        v.floatTip = UiSceneBuilder.Tip(rootR, "FloatTip", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, 0), "Loài mới! Đã ghi vào album");
        v.floatTip.hideInEditor = true;
        v.floatTip.hold = 1f; v.floatTip.fade = 0.4f;
        v.hintColor = new Color32(255, 226, 120, 255);
        v.previewInEditor = false;
        EditorUtility.SetDirty(v);
    }

    /// Khung thẻ cá y hệt FishArt.CatchCard (không chữ, không hình cá): viền độ hiếm, ô cá lốm đốm, tia sáng cá cực hiếm, sao.
    static PixelCanvas CardFrame(Rarity rar)
    {
        var c = new PixelCanvas(CW, CH);
        Color32 rc = FishData.RarityColor(rar);
        Color32 bg = C(20, 24, 46, 244), slot = C(34, 42, 76);
        c.Rect(1, 0, CW - 2, CH, rc);
        c.Rect(0, 1, CW, CH - 2, rc);
        c.Rect(2, 2, CW - 4, CH - 4, Mul(rc, 0.45f));
        c.Rect(3, 3, CW - 6, CH - 6, bg);
        c.Rect(7, 7, 40, 40, slot);
        for (int y = 7; y < 47; y++)
            for (int x = 7; x < 47; x++)
            {
                float dx = x - 27, dy = y - 27;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d < 19 && Noise.Bayer(x, y) < (1 - d / 19f) * 0.7f) c.Set(x, y, Lerp(slot, rc, 0.25f));
            }
        if (rar >= Rarity.Epic)
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2;
                for (int r = 9; r < 19; r += 2)
                    c.Set(27 + Mathf.RoundToInt(Mathf.Cos(a) * r), 27 + Mathf.RoundToInt(Mathf.Sin(a) * r), Lerp(slot, rc, 0.5f));
            }
        int stars = (int)rar + 1;
        int s0 = 27 - (stars * 7 - 2) / 2;
        for (int i = 0; i < stars; i++) Star(c, s0 + i * 7, 40, rc);
        return c;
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

    // =====================================================================
    //  HUD BIỂN
    // =====================================================================
    static Image Solid(Transform parent, string n, Color32 col, float x, float y, float w, float h)
    {
        var r = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(r, x, y, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.color = col; i.raycastTarget = false;
        return i;
    }

    static Image Pic(Transform parent, string n, Sprite s, float x, float y, float w, float h)
    {
        var r = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(r, x, y, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = s; i.raycastTarget = false;
        return i;
    }

    static CanvasGroup Group(GameObject go)
    {
        var g = go.AddComponent<CanvasGroup>();
        g.blocksRaycasts = false; g.interactable = false;
        return g;
    }

    static void BuildSeaHud(UiCanvas ui)
    {
        const int BarW = SeaHud.BarW, BarH = SeaHud.BarH, HpW = SeaHud.HpW, BannerW = SeaHud.BannerW, BannerH = SeaHud.BannerH;
        var rootR = UiSceneBuilder.Rect("SeaHud", ui.view);
        Undo.RegisterCreatedObjectUndo(rootR.gameObject, "SeaHud");
        UiSceneBuilder.Stretch(rootR);
        var v = rootR.gameObject.AddComponent<SeaHudView>();
        v.barW = BarW; v.hpW = HpW;

        // ---- hình ----
        var heartC = new PixelCanvas(7, 6);
        string[] heart = { " ## ## ", "#######", "#######", " ##### ", "  ###  ", "   #   " };
        for (int y = 0; y < heart.Length; y++)
            for (int x = 0; x < 7; x++)
                if (heart[y][x] == '#') heartC.Set(x, y, y == 0 || (y == 1 && x < 2) ? C(255, 150, 140) : C(232, 58, 64));
        var heartS = UiSceneBuilder.Bake(heartC, ArtDir + "/Heart.png");
        var backC = new PixelCanvas(HpW, 11);
        var back = C(14, 16, 30, 220);
        backC.Rect(1, 0, HpW - 2, 11, back);
        backC.Rect(0, 1, HpW, 9, back);
        var backS = UiSceneBuilder.Bake(backC, ArtDir + "/HpBack.png");
        v.frameCalm = UiSceneBuilder.WindowSprite(C(86, 170, 160));
        v.frameShark = UiSceneBuilder.WindowSprite(C(210, 70, 64));

        // ---- thanh máu (SafeArea, góc trên-phải; mép phải sát nút cài đặt, hàng trên cùng) ----
        var barR = UiSceneBuilder.Rect("SeaHudBar", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(barR.gameObject, "SeaHudBar");
        UiSceneBuilder.Place(barR, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-(4 + SettingsUI.BtnW + 3), -12), new Vector2(BarW, BarH));
        v.bar = barR; v.barGroup = Group(barR.gameObject);
        int x0 = BarW - HpW;
        Pic(barR, "HpBack", backS, x0, 0, HpW, 11);
        Pic(barR, "Heart", heartS, x0 + 3, 2, 7, 6);
        v.trackBack = Solid(barR, "Track", C(40, 30, 50), x0 + 12, 2, 40, 7);
        v.fill = Solid(barR, "Fill", C(96, 220, 110), x0 + 13, 3, 30, 5);
        v.fillHighlight = Solid(barR, "FillHighlight", C(180, 240, 190), x0 + 13, 3, 30, 1);
        v.fillShade = Solid(barR, "FillShade", C(67, 154, 77), x0 + 13, 7, 30, 1);
        v.hpText = UiSceneBuilder.Text("HpText", barR, "80/100", Color.white, TextAlignmentOptions.TopRight);
        UiSceneBuilder.PlaceTL(v.hpText.rectTransform, x0, 2 - PixelFont.Above, BarW - 3 - x0, 13);
        var zb = Solid(barR, "ZoneBack", C(14, 16, 30, 210), 0, 11, BarW, 12);
        v.zoneBack = zb.rectTransform;
        v.zoneText = UiSceneBuilder.Text("ZoneText", barR, "Biển khơi · 120 m", C(200, 226, 240), TextAlignmentOptions.TopLeft);
        UiSceneBuilder.PlaceTL(v.zoneText.rectTransform, 3, 13 - PixelFont.Above, BarW, 13);

        // ---- bảng tên vùng biển ----
        var banR = UiSceneBuilder.Rect("SeaHudBanner", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(banR.gameObject, "SeaHudBanner");
        UiSceneBuilder.Place(banR, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -v.bannerTop), new Vector2(BannerW, BannerH));
        v.banner = banR; v.bannerGroup = Group(banR.gameObject);
        v.bannerFrame = banR.gameObject.AddComponent<Image>();
        v.bannerFrame.sprite = v.frameCalm; v.bannerFrame.type = Image.Type.Sliced; v.bannerFrame.raycastTarget = false;
        var top = TextAlignmentOptions.Top;
        v.bannerName = UiSceneBuilder.ShadowText(banR, "ZoneName", "Biển khơi", 0, 2, BannerW, top, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        v.bannerSub = UiSceneBuilder.ShadowText(banR, "ZoneSub", "Cách bờ 120 m", 0, 16, BannerW, top, v.subColor, UiSceneBuilder.Shadow);

        // ---- trên thuyền: số máu bị trừ + nhắc sóng lớn (nằm dưới màn tối) ----
        var dmgR = UiSceneBuilder.Rect("BoatDamage", rootR);
        UiSceneBuilder.Place(dmgR, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), Vector2.zero, new Vector2(60, 15));
        v.damageRoot = dmgR; v.damageGroup = Group(dmgR.gameObject);
        var dt = UiSceneBuilder.OutlinedText("Text", dmgR, "-18", new Color32(255, 90, 80, 255), top, "BienDaoPixel-Outline8");
        UiSceneBuilder.PlaceTL(dt.rectTransform, 0, 1, 60, 13);
        var dpx = dt.GetComponent<PixelText>();
        dpx.under.color = new Color32(20, 6, 10, 255);
        v.damageText = dpx;
        v.boatWarnTip = UiSceneBuilder.Tip(rootR, "BoatWarnTip", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0), new Vector2(0, 40), "Sóng lớn quá, quay lại thôi!");
        v.boatWarnTip.hideInEditor = true;
        v.boatWarnTip.hold = 1.6f; v.boatWarnTip.fade = 0.6f;

        // ---- màn tối + thông báo lớn ----
        var fadeR = UiSceneBuilder.Rect("ScreenFade", rootR);
        fadeR.anchorMin = Vector2.zero; fadeR.anchorMax = Vector2.one;
        fadeR.offsetMin = new Vector2(-600, -600); fadeR.offsetMax = new Vector2(600, 600);
        v.fade = fadeR.gameObject.AddComponent<Image>();
        v.fade.color = new Color(0, 0, 0, 0); v.fade.raycastTarget = false;
        var msgR = UiSceneBuilder.Rect("BigMessage", rootR);
        UiSceneBuilder.Place(msgR, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(172, 30));
        v.message = Group(msgR.gameObject);
        var l1 = UiSceneBuilder.OutlinedText("Line1", msgR, "Thuyền vỡ rồi!", new Color32(255, 110, 96, 255), top, "BienDaoPixel-Outline8");
        UiSceneBuilder.PlaceTL(l1.rectTransform, 0, 0, 172, 13);
        var l2 = UiSceneBuilder.OutlinedText("Line2", msgR, "Mất hết 3 con cá trong balo", v.line2Color, top, "BienDaoPixel-Outline8");
        UiSceneBuilder.PlaceTL(l2.rectTransform, 0, 14, 172, 13);
        v.line1 = l1.GetComponent<PixelText>(); v.line2 = l2.GetComponent<PixelText>();
        v.line1.under.color = v.line2.under.color = new Color32(8, 6, 14, 255);

        v.SetBar(80, 100, SeaZones.Names[Mathf.Min(1, SeaZones.Names.Length - 1)], false, 120);
        v.SetBanner(SeaZones.Names[Mathf.Min(1, SeaZones.Names.Length - 1)], "Cách bờ 120 m", false);
        v.previewInEditor = false;
        EditorUtility.SetDirty(v);
        Selection.activeGameObject = rootR.gameObject;
    }
}
