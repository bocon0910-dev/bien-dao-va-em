using System.IO;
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

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/7: dựng trên Canvas (UI/View) thẻ nhiệm vụ + mũi tên + bàn tay + mẹo (QuestView),
/// hộp thoại NPC (DialogView + PortraitAsset) và thành tựu (AchievementView). Mọi hình bake ra PNG trong
/// Assets/Art/UI/Quest, Portraits, Achievements; chân dung gom trong Assets/Resources/UI/Portraits.asset.
static class UiQuestBuilder
{
    const string QuestDir = "Assets/Art/UI/Quest", PortraitDir = "Assets/Art/UI/Portraits", AchDir = "Assets/Art/UI/Achievements";
    const string PortraitAssetPath = "Assets/Resources/UI/Portraits.asset";
    const int CardW = 100, DlgW = 172, DlgH = 56, AchW = InventoryArt.PanelW, AchRowH = 50, AchRowsTop = 22;
    static readonly Color32 Mint = C(120, 236, 150), PlaceCol = C(140, 206, 236), TipCol = C(255, 238, 150);

    static void EnsureFolder(string dir)
    {
        if (AssetDatabase.IsValidFolder(dir)) return;
        string parent = Path.GetDirectoryName(dir).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(dir));
    }

    static void Kill(Object o) { if (o != null) Undo.DestroyObjectImmediate(o); }

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/7. Nhiệm vụ + Hộp thoại + Thành tựu")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel") == null) return;

        var oldQ = Object.FindAnyObjectByType<QuestView>(FindObjectsInactive.Include);
        var oldD = Object.FindAnyObjectByType<DialogView>(FindObjectsInactive.Include);
        var oldA = Object.FindAnyObjectByType<AchievementView>(FindObjectsInactive.Include);
        if ((oldQ != null || oldD != null || oldA != null) &&
            !EditorUtility.DisplayDialog("Dựng lại?", "Scene đã có nhiệm vụ / hộp thoại / thành tựu trên Canvas. Xoá bản cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            if (oldQ != null) { Kill(oldQ.card != null ? oldQ.card.gameObject : null); Kill(oldQ.gameObject); }
            Kill(oldD != null ? oldD.gameObject : null);
            if (oldA != null)
            {
                Kill(oldA.trophyButton != null ? oldA.trophyButton.gameObject : null);
                Kill(oldA.diamondBox != null ? oldA.diamondBox.gameObject : null);
                Kill(oldA.gameObject);
            }

            var ui = UiSceneBuilder.EnsureCanvas();
            BuildQuest(ui);
            BuildDialog(ui);
            BuildAchievements(ui);

            var confirm = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (confirm != null) confirm.transform.SetAsLastSibling();       // hộp xác nhận luôn trên cùng

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            EditorSceneManager.SaveScene(ui.gameObject.scene);
            Debug.Log("[BienDao] Đã dựng nhiệm vụ (thẻ, mũi tên, bàn tay, mẹo), hộp thoại NPC + chân dung, thành tựu trên Canvas.");
        }
        finally { ArtBaker.EndBatch(); }
    }

    // ---------------------------------------------------------------- tiện ích
    static Image Img(Transform parent, string n, Sprite s, float x, float y, float w, float h, bool raycast = false, bool sliced = false)
    {
        var r = UiSceneBuilder.Rect(n, parent);
        UiSceneBuilder.PlaceTL(r, x, y, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = s; i.raycastTarget = raycast;
        if (sliced) i.type = Image.Type.Sliced;
        return i;
    }

    static Image Solid(Transform parent, string n, Color32 col, float x, float y, float w, float h)
    {
        var i = Img(parent, n, null, x, y, w, h);
        i.color = col;
        return i;
    }

    static void OverrideCanvas(GameObject go, int order)
    {
        var c = go.AddComponent<Canvas>();
        c.overrideSorting = true; c.sortingOrder = order; c.pixelPerfect = true;
    }

    static Sprite Bake(PixelCanvas c, string path) => UiSceneBuilder.Bake(c, path);

    // ---------------------------------------------------------------- nhiệm vụ
    static PixelCanvas CardArt(Color32 border)
    {
        const int W = 8, H = 8;
        var c = new PixelCanvas(W, H);
        c.Rect(1, 0, W - 2, H, border);
        c.Rect(0, 1, W, H - 2, border);
        c.Rect(1, 1, W - 2, H - 2, C(20, 24, 46, 238));
        c.Rect(2, 1, W - 4, 1, Lerp(border, C(255, 255, 255), 0.25f));
        return c;
    }

    static void BuildQuest(UiCanvas ui)
    {
        // ---- hình ----
        var frameNormal = UiSceneBuilder.BakeSliced(CardArt(InventoryArt.Frame), QuestDir + "/CardFrame.png", new Vector4(2, 2, 2, 2));
        var frameDone = UiSceneBuilder.BakeSliced(CardArt(InventoryArt.Gold), QuestDir + "/CardDone.png", new Vector4(2, 2, 2, 2));
        var icons = new Sprite[10];
        for (int i = 0; i < icons.Length; i++) icons[i] = Bake(QuestArt.Icon((QuestIcon)i), QuestDir + "/Icon_" + i + ".png");
        var arrows = new Sprite[8];
        for (int d = 0; d < arrows.Length; d++)
            arrows[d] = ArtBaker.Bake(QuestUI.ArrowCanvas(d).ToSprite(5, 5), QuestDir + "/Arrow_" + d + ".png");     // tâm neo nguyên pixel như cũ
        var handUp = Bake(QuestArt.Hand(false), QuestDir + "/Hand_Up.png");
        var handDown = Bake(QuestArt.Hand(true), QuestDir + "/Hand_Down.png");
        UiSceneBuilder.TipSprite();
        ArtBaker.EnsureAtlas(QuestDir + "/Quest.spriteatlas", QuestDir);

        // ---- thẻ (trong vùng an toàn, góc trên-trái, dưới ô xu + ô kim cương) ----
        var card = UiSceneBuilder.Rect("QuestCard", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(card.gameObject, "QuestCard");
        UiSceneBuilder.PlaceTL(card, 4, 45, CardW, 25);
        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.sprite = frameNormal; cardImg.type = Image.Type.Sliced;          // bắt chạm: cú chạm vào thẻ không thành lệnh đi
        var cg = card.gameObject.AddComponent<CanvasGroup>();
        var icon = Img(card, "Icon", icons[0], 3, 3, 11, 11);
        var title = UiSceneBuilder.ShadowText(card, "Title", "Câu 5 con cá", 17, 1, 80, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        var place = UiSceneBuilder.ShadowText(card, "Place", "Mép nước", 4, 12, CardW - 8, TextAlignmentOptions.TopLeft, PlaceCol, UiSceneBuilder.Shadow);
        var rows = new QuestView.RowUi[2];
        for (int i = 0; i < rows.Length; i++)
        {
            var r = new QuestView.RowUi();
            r.text = UiSceneBuilder.ShadowText(card, "Row" + i, "", 4, 24 + i * QuestView.RowH - 1, CardW - 9, TextAlignmentOptions.TopRight, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
            r.barBack = Solid(card, "Bar" + i, C(10, 12, 24), 4, 30 + i * QuestView.RowH, 40, 4);
            r.fill = Solid(r.barBack.transform, "Fill", Mint, 1, 1, 10, 2);
            r.shine = Solid(r.barBack.transform, "Shine", Lerp(Mint, C(255, 255, 255), 0.4f), 1, 1, 10, 1);
            rows[i] = r;
        }
        card.SetAsFirstSibling();

        // ---- mũi tên / bàn tay / mẹo (giữa màn hình, toạ độ px) ----
        var root = UiSceneBuilder.Rect("Quest", ui.view);
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Quest");
        UiSceneBuilder.Stretch(root);
        var qv = root.gameObject.AddComponent<QuestView>();

        var arrowR = UiSceneBuilder.Rect("Arrow", root);
        UiSceneBuilder.Place(arrowR, new Vector2(0.5f, 0.5f), new Vector2(5f / 11f, 5f / 11f), new Vector2(0, 20), new Vector2(11, 11));
        var arrow = arrowR.gameObject.AddComponent<Image>();
        arrow.sprite = arrows[2]; arrow.raycastTarget = false;

        var handR = UiSceneBuilder.Rect("Hand", root);
        UiSceneBuilder.Place(handR, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40, -10), new Vector2(QuestArt.HandW, QuestArt.HandH));
        var hand = handR.gameObject.AddComponent<Image>();
        hand.sprite = handUp; hand.raycastTarget = false;
        OverrideCanvas(handR.gameObject, 11);          // bàn tay luôn trên mọi bảng (kể cả hộp xác nhận)

        var tip = UiSceneBuilder.Tip(root, "Tip", 2, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0, -70), "Bấm để quăng cần");
        OverrideCanvas(tip.gameObject, 11);

        qv.card = card; qv.cardGroup = cg; qv.cardFrame = cardImg; qv.frameNormal = frameNormal; qv.frameDone = frameDone;
        qv.cardIcon = icon; qv.icons = icons; qv.title = title; qv.place = place; qv.rows = rows;
        qv.arrow = arrow; qv.arrowSprites = arrows; qv.hand = hand; qv.handUp = handUp; qv.handDown = handDown; qv.tip = tip;
        qv.tipColor = TipCol;
        root.SetAsFirstSibling();

        // mẫu hiện sẵn trong scene để chỉnh tay
        qv.SetCard(0, "Câu 5 con cá", "Mép nước", false, new[] { new QuestView.Row { text = "2/5", frac = 0.4f } });
        tip.Show("Bấm để quăng cần", TipCol, 0f);
        EditorUtility.SetDirty(qv);
    }

    // ---------------------------------------------------------------- hộp thoại
    static void BuildDialog(UiCanvas ui)
    {
        // chân dung 30×30 (thường / đang nói) → PNG + PortraitAsset
        var cIdle = Bake(QuestArt.CaptainPortrait(false), PortraitDir + "/Captain_Idle.png");
        var cTalk = Bake(QuestArt.CaptainPortrait(true), PortraitDir + "/Captain_Talk.png");
        var kIdle = Bake(BeachArt.KhaiPortrait(false), PortraitDir + "/Khai_Idle.png");
        var kTalk = Bake(BeachArt.KhaiPortrait(true), PortraitDir + "/Khai_Talk.png");
        ArtBaker.EnsureAtlas(PortraitDir + "/Portraits.spriteatlas", PortraitDir);
        EnsureFolder("Assets/Resources/UI");
        var pa = AssetDatabase.LoadAssetAtPath<PortraitAsset>(PortraitAssetPath);
        if (pa == null) { pa = ScriptableObject.CreateInstance<PortraitAsset>(); AssetDatabase.CreateAsset(pa, PortraitAssetPath); }
        pa.entries = new[]
        {
            new PortraitAsset.Entry { id = "captain", idle = cIdle, talking = cTalk },
            new PortraitAsset.Entry { id = "khai", idle = kIdle, talking = kTalk },
        };
        EditorUtility.SetDirty(pa);

        // tam giác "chạm để tiếp" 7×4
        var tri = new PixelCanvas(7, 4);
        for (int r = 0; r < 4; r++) tri.Rect(r, r, 7 - r * 2, 1, InventoryArt.Gold);
        var more = Bake(tri, QuestDir + "/DialogMore.png");
        ArtBaker.EnsureAtlas(QuestDir + "/Quest.spriteatlas", QuestDir);

        var rootR = UiSceneBuilder.Rect("Dialog", ui.view);
        Undo.RegisterCreatedObjectUndo(rootR.gameObject, "Dialog");
        UiSceneBuilder.Stretch(rootR);
        rootR.gameObject.AddComponent<CanvasGroup>();
        var panel = rootR.gameObject.AddComponent<UiPanel>();
        var dimR = UiSceneBuilder.Rect("Dim", rootR);
        dimR.anchorMin = Vector2.zero; dimR.anchorMax = Vector2.one;
        dimR.offsetMin = new Vector2(-600, -600); dimR.offsetMax = new Vector2(600, 600);
        var dim = dimR.gameObject.AddComponent<Image>();
        var dc = (Color)(Color32)UiSceneBuilder.DimColor; dc.a = 0.35f; dim.color = dc;
        dim.raycastTarget = false;                       // chạm xuyên qua: QuestUI đọc cú chạm để sang trang
        var body = UiSceneBuilder.Rect("Body", rootR);
        UiSceneBuilder.Place(body, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -14), new Vector2(DlgW, DlgH));
        var bi = body.gameObject.AddComponent<Image>();
        bi.sprite = UiSceneBuilder.WindowSprite(C(200, 160, 70)); bi.type = Image.Type.Sliced; bi.raycastTarget = false;
        panel.body = body; panel.dim = dim; panel.dimAlpha = 0.35f; panel.openTime = 0.18f; panel.slide = 16f; panel.previewInEditor = false;

        var view = rootR.gameObject.AddComponent<DialogView>();
        view.panel = panel;
        view.portrait = Img(body, "Portrait", cIdle, 6, (DlgH - QuestArt.PortraitSize) / 2, QuestArt.PortraitSize, QuestArt.PortraitSize);
        view.nameText = UiSceneBuilder.ShadowText(body, "Name", "Thuyền trưởng", 40, 3, 126, TextAlignmentOptions.TopLeft, UiSceneBuilder.Gold, UiSceneBuilder.Shadow);
        view.lines = new PixelText[3];
        string[] sample = { "Chào mừng tới Đảo Dừa!", "Ta là thuyền trưởng ở bến này.", "" };
        for (int i = 0; i < 3; i++)
            view.lines[i] = UiSceneBuilder.ShadowText(body, "Line" + i, sample[i], 40, 15 + i * 12, 126, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        view.moreArrow = Img(body, "More", more, DlgW - 11, DlgH - 9, 7, 4);
        EditorUtility.SetDirty(view);
    }

    // ---------------------------------------------------------------- thành tựu
    static PixelCanvas RowArt(Color32 edge)
    {
        var c = new PixelCanvas(8, 8);
        c.Rect(1, 0, 6, 8, edge);
        c.Rect(0, 1, 8, 6, edge);
        c.Rect(1, 1, 6, 6, InventoryArt.SlotIn);
        return c;
    }

    static void BuildAchievements(UiCanvas ui)
    {
        var trophySp = Bake(AquariumArt.TrophyButton(), AchDir + "/Trophy.png");
        var dot = new PixelCanvas(5, 5);
        dot.Rect(0, 1, 5, 3, C(232, 64, 60)); dot.Rect(1, 0, 3, 5, C(232, 64, 60)); dot.Set(1, 1, C(255, 170, 160));
        var dotSp = Bake(dot, AchDir + "/AlertDot.png");
        var dia9 = Bake(AquariumArt.Diamond(9), AchDir + "/Diamond9.png");
        var dia11 = Bake(AquariumArt.Diamond(11), AchDir + "/Diamond11.png");
        var bg = new PixelCanvas(20, 14);
        bg.Rect(1, 1, 18, 12, C(20, 24, 46, 220));
        bg.Rect(2, 0, 16, 14, C(20, 24, 46, 220));
        bg.Outline(UiSceneBuilder.Ink);
        var diaBg = UiSceneBuilder.BakeSliced(bg, AchDir + "/DiamondBg.png", new Vector4(3, 3, 3, 3));
        var icons = new Sprite[Achievements.Tracks];
        for (int i = 0; i < icons.Length; i++) icons[i] = Bake(AquariumArt.AchievementIcon(i), AchDir + "/Icon_" + i + ".png");
        var rowN = UiSceneBuilder.BakeSliced(RowArt(InventoryArt.SlotEdge), AchDir + "/Row.png", new Vector4(2, 2, 2, 2));
        var rowG = UiSceneBuilder.BakeSliced(RowArt(InventoryArt.Gold), AchDir + "/RowReady.png", new Vector4(2, 2, 2, 2));
        var x = new PixelCanvas(12, 12);
        x.Rect(1, 0, 10, 12, C(176, 52, 60)); x.Rect(0, 1, 12, 10, C(176, 52, 60)); x.Rect(1, 10, 10, 1, C(126, 30, 44));
        for (int i = 0; i < 6; i++) { x.Set(3 + i, 3 + i, InventoryArt.TextMain); x.Set(8 - i, 3 + i, InventoryArt.TextMain); }
        var closeSp = Bake(x, AchDir + "/Close.png");
        Color32 on = C(62, 150, 84), off = C(60, 62, 76);
        var btnOn = UiSceneBuilder.ButtonSprite(on);
        var btnOff = UiSceneBuilder.ButtonSprite(off);
        UiSceneBuilder.TipSprite();
        ArtBaker.EnsureAtlas(AchDir + "/Achievements.spriteatlas", AchDir);
        ArtBaker.EnsureAtlas(UiSceneBuilder.CommonDir + "/UiCommon.spriteatlas", UiSceneBuilder.CommonDir);

        int H = AchRowsTop + Achievements.Tracks * (AchRowH + 2) + 4;
        var panel = UiSceneBuilder.Panel("AchievementPanel", AchW, H, 6, InventoryArt.Frame, out var body);
        panel.dimAlpha = 0.6f; panel.slide = 10f; panel.openTime = 0.12f; panel.previewInEditor = false;
        var av = panel.gameObject.AddComponent<AchievementView>();
        av.panel = panel;
        var ob = panel.dim.gameObject.AddComponent<Button>();
        ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
        av.outsideButton = ob;
        UiSceneBuilder.ShadowText(body, "Title", "Thành tựu", 23, 3, 90, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);
        var cr = InventoryArt.CloseRect;
        var closeImg = Img(body, "CloseButton", closeSp, cr.x, cr.y, cr.width, cr.height, true);
        var closeBtn = closeImg.gameObject.AddComponent<Button>();
        closeBtn.transition = Selectable.Transition.None; closeBtn.targetGraphic = closeImg;
        av.closeButton = closeBtn;

        av.rows = new AchievementView.RowUi[Achievements.Tracks];
        for (int i = 0; i < Achievements.Tracks; i++)
        {
            int rx = 6, ry = AchRowsTop + i * (AchRowH + 2), rw = AchW - 12;
            var r = new AchievementView.RowUi();
            r.back = Img(body, "Row" + i, rowN, rx, ry, rw, AchRowH, false, true);
            var rt = r.back.transform;
            r.icon = Img(rt, "Icon", icons[i], 4, 3, 11, 11);
            r.title = UiSceneBuilder.ShadowText(rt, "Title", "Nhà sưu tầm I", 18, 1, rw - 20, TextAlignmentOptions.TopLeft, UiSceneBuilder.Gold, UiSceneBuilder.Shadow);
            r.barBack = Solid(rt, "Bar", C(10, 12, 24), 4, 17, rw - 8, 5);
            r.fill = Solid(r.barBack.transform, "Fill", C(120, 196, 236), 1, 1, 10, 3);
            r.shine = Solid(r.barBack.transform, "Shine", Lerp(C(120, 196, 236), C(255, 255, 255), 0.4f), 1, 1, 10, 1);
            r.progress = UiSceneBuilder.ShadowText(rt, "Progress", "0/5 loài", 4, AchRowH - 17, rw - 8, TextAlignmentOptions.TopLeft, UiSceneBuilder.TextMain, UiSceneBuilder.Shadow);

            r.claimImage = Img(rt, "Claim", btnOff, rw - 58 - 4, AchRowH - 16 - 4, 58, 16, true, true);
            r.claim = r.claimImage.gameObject.AddComponent<Button>();
            r.claim.transition = Selectable.Transition.None; r.claim.targetGraphic = r.claimImage;
            r.claimLabel = UiSceneBuilder.ShadowText(r.claimImage.transform, "Label", "Nhận 5", 8, (16 - 7) / 2 - PixelFont.Above, 50, TextAlignmentOptions.TopLeft,
                                                      UiSceneBuilder.TextMain, UiSceneBuilder.Mul(off, 0.45f));
            r.claimDiamond = Img(r.claimImage.transform, "Diamond", dia11, 40, 2, 11, 11);
            av.rows[i] = r;
        }
        av.rowNormal = rowN; av.rowGold = rowG; av.buttonOn = btnOn; av.buttonOff = btnOff;
        av.toast = UiSceneBuilder.Tip(panel.transform, "Toast", 1, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0, 6 + H / 2f + 4), "Chưa đủ mốc!");

        // nút cúp: cột phải, ngay trên nút balo (balo: neo (1, 0.575), đỉnh +32, cách 2 px)
        var tr = UiSceneBuilder.Rect("TrophyButton", ui.view);
        Undo.RegisterCreatedObjectUndo(tr.gameObject, "TrophyButton");
        UiSceneBuilder.Place(tr, new Vector2(1, 0.575f), new Vector2(1, 0), new Vector2(-4, 34), new Vector2(28, 26));
        var ti = tr.gameObject.AddComponent<Image>(); ti.sprite = trophySp;
        var tb = tr.gameObject.AddComponent<Button>(); tb.transition = Selectable.Transition.None; tb.targetGraphic = ti;
        var tg = tr.gameObject.AddComponent<CanvasGroup>();
        var dotImg = Img(tr, "Alert", dotSp, 21, 0, 5, 5);
        av.trophyButton = tb; av.trophyGroup = tg; av.alertDot = dotImg;
        panel.transform.SetAsLastSibling();

        // ô kim cương: ngay dưới ô xu (vùng an toàn, góc trên-trái)
        var db = UiSceneBuilder.Rect("DiamondBox", ui.safeArea);
        Undo.RegisterCreatedObjectUndo(db.gameObject, "DiamondBox");
        UiSceneBuilder.PlaceTL(db, 4, 28, 70, 14);
        var dbi = db.gameObject.AddComponent<Image>();
        dbi.sprite = diaBg; dbi.type = Image.Type.Sliced; dbi.raycastTarget = false;
        Img(db, "Icon", dia9, 2, 2, 9, 9);
        var dt = UiSceneBuilder.OutlinedText("DiamondText", db, "25", C(140, 226, 255), TextAlignmentOptions.TopLeft, "BienDaoPixel-Outline");
        UiSceneBuilder.PlaceTL(dt.rectTransform, 13, 4 - PixelFont.Above, 60, 13);
        av.diamondBox = db; av.diamondText = dt;

        // nội dung mẫu để xem ngay trong scene
        av.SetAlert(true);
        av.SetDiamonds("25");
        av.SetRow(0, "Nhà sưu tầm II", false, true, 1f, "10/10 loài", "Nhận 10");
        av.SetRow(1, "Bậc thầy câu cá I", false, false, 0.4f, "8/20 con", "Nhận 5");
        av.SetRow(2, "Thợ săn thủy quái IV", true, false, 1f, "Hoàn thành!", "");
        EditorUtility.SetDirty(av);
    }
}
