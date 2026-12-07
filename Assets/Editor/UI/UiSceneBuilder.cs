using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/…: nền tảng giao diện Canvas.
///  - Tạo font TextMeshPro từ Assets/Fonts/BienDaoPixel*.ttf (dựng bằng Tools/make_pixel_font.py từ đúng font pixel của game).
///  - Dựng Canvas "UI" (UiCanvas: phóng nguyên theo zoom game, ô View = khung hình game) + EventSystem.
///  - Nhóm 1 – HUD: ô tiền + nút balo (HudView). InventoryUI thấy HudView thì thôi vẽ HUD cũ.
static class UiSceneBuilder
{
    public const string FontDir = "Assets/Fonts";
    const string ArtDir = "Assets/Art/UI/Hud";
    public static readonly Color32 Ink = new Color32(16, 12, 26, 255);

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/1. Tạo font chữ pixel (TextMeshPro)")]
    public static void BuildFonts()
    {
        if (!EnsureTmp()) return;
        foreach (var n in new[] { "BienDaoPixel", "BienDaoPixel-Outline", "BienDaoPixel-Outline8" })
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontDir + "/" + n + ".ttf");
            if (ttf == null) { EditorUtility.DisplayDialog("Thiếu font", "Không thấy " + FontDir + "/" + n + ".ttf – chạy: python Tools/make_pixel_font.py", "OK"); return; }
            string path = FontDir + "/" + n + ".asset";
            AssetDatabase.DeleteAsset(path);
            var fa = TMP_FontAsset.CreateFontAsset(ttf, 13, 2, GlyphRenderMode.RASTER, 512, 512, AtlasPopulationMode.Dynamic, false);
            fa.name = n;
            var chars = new StringBuilder();
            for (int c = 0x20; c < 0x2200; c++) if (ttf.HasCharacter((char)c)) chars.Append((char)c);
            fa.TryAddCharacters(chars.ToString(), out _);
            fa.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(fa, path);
            var tex = fa.atlasTexture;
            tex.name = n + " Atlas";
            tex.filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(tex, fa);
            var bmp = Shader.Find("TextMeshPro/Bitmap");
            if (bmp != null) fa.material.shader = bmp;
            fa.material.name = n + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            EditorUtility.SetDirty(fa);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Đã tạo font TextMeshPro: Assets/Fonts/BienDaoPixel*.asset");
    }

    public static bool EnsureTmp()
    {
        if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
        EditorUtility.DisplayDialog("Cần TextMeshPro",
            "Dự án chưa có TMP Essential Resources.\nVào Window → TextMeshPro → Import TMP Essential Resources, bấm Import, rồi chạy lại lệnh này.", "OK");
        return false;
    }

    public static TMP_FontAsset Font(string n) => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontDir + "/" + n + ".asset");

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/2. Dựng Canvas + HUD (tiền, nút balo)")]
    static void BuildHud()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!EnsureTmp()) return;
        if (Font("BienDaoPixel") == null) BuildFonts();
        if (Font("BienDaoPixel") == null) return;
        if (Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include) != null &&
            !EditorUtility.DisplayDialog("Dựng lại HUD?", "Scene đã có HUD Canvas. Xoá HUD cũ và dựng lại?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            var old = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var ui = EnsureCanvas();

            // ---- hình HUD (PNG) ----
            var moneyBg = BakeSliced(MoneyBgArt(), ArtDir + "/MoneyBg.png", new Vector4(3, 3, 3, 3));
            var coin = Bake(CoinArt(), ArtDir + "/Coin.png");
            var bags = new Sprite[4];
            for (int t = 0; t < 4; t++) bags[t] = Bake(BagArt(t), ArtDir + "/BagButton_" + t + ".png");
            ArtBaker.EnsureAtlas(ArtDir + "/Hud.spriteatlas", ArtDir);

            // ---- HUD ----
            var hud = Rect("HUD", ui.view);
            Stretch(hud);
            var hv = hud.gameObject.AddComponent<HudView>();
            Undo.RegisterCreatedObjectUndo(hud.gameObject, "HUD");

            // ô tiền: góc trên-trái vùng an toàn, cách mép 4 px, mép trên 12 px
            var money = Rect("Money", ui.safeArea);
            Place(money, new Vector2(0, 1), new Vector2(0, 1), new Vector2(4, -12), new Vector2(70, 14));
            var mbg = money.gameObject.AddComponent<Image>();
            mbg.sprite = moneyBg; mbg.type = Image.Type.Sliced; mbg.raycastTarget = false;
            var coinR = Rect("Coin", money);
            Place(coinR, new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -3), new Vector2(8, 8));
            var ci = coinR.gameObject.AddComponent<Image>(); ci.sprite = coin; ci.raycastTarget = false;
            var mt = Text("MoneyText", money, "1.250", new Color32(255, 214, 80, 255), TextAlignmentOptions.TopLeft);
            Place(mt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(13, 0), new Vector2(60, 13));

            // nút balo: cột phải, nhích lên 15% nửa màn hình (như cũ)
            var bag = Rect("BagButton", ui.view);
            Place(bag, new Vector2(1, 0.575f), new Vector2(1, 1), new Vector2(-4, 32), new Vector2(28, 36));
            var hit = bag.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0);   // vùng bấm (trong suốt)
            var btn = bag.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = hit;
            var grp = bag.gameObject.AddComponent<CanvasGroup>();
            var icon = Rect("Icon", bag);
            Place(icon, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(28, 27));
            var ii = icon.gameObject.AddComponent<Image>(); ii.sprite = bags[0]; ii.raycastTarget = false;
            var cnt = OutlinedText("Count", bag, "0/10", new Color32(255, 252, 244, 255), TextAlignmentOptions.Top, "BienDaoPixel-Outline8");
            Place(cnt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -23), new Vector2(36, 13));
            cnt.GetComponent<PixelText>().Set("0/10");

            hv.moneyBox = money; hv.moneyText = mt;
            hv.bagButton = btn; hv.bagImage = ii; hv.bagByTier = bags; hv.bagCount = cnt; hv.bagGroup = grp;
            EditorUtility.SetDirty(hv);

            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            Selection.activeGameObject = hud.gameObject;
            Debug.Log("[BienDao] Đã dựng Canvas \"UI\" + HUD (ô tiền, nút balo).");
        }
        finally
        {
            ArtBaker.EndBatch();
        }
    }

    // =====================================================================
    //  BỘ KHUNG CHUNG (các màn khác dùng lại – xem BuildConfirm làm mẫu)
    //  Toạ độ: (x, y) = góc trên-trái tính bằng px từ góc trên-trái của cha (y hướng XUỐNG, như code vẽ cũ).
    // =====================================================================
    public const string CommonDir = "Assets/Art/UI/Common";
    public static readonly Color32 TextMain = new Color32(255, 252, 244, 255), Shadow = new Color32(6, 8, 18, 255);
    public static readonly Color32 Gold = new Color32(255, 214, 80, 255), DimColor = new Color32(4, 6, 16, 255);

    static string Hex(Color32 c) => c.r.ToString("X2") + c.g.ToString("X2") + c.b.ToString("X2") + (c.a < 255 ? c.a.ToString("X2") : "");
    public static Color32 Mul(Color32 c, float k) => new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

    /// Khung cửa sổ 9-slice như InventoryArt.Window(c, border): viền màu border, gờ tối, nền xanh đêm.
    public static Sprite WindowSprite(Color32 border)
    {
        var c = new PixelCanvas(12, 12);
        InventoryArt.Window(c, border);
        return BakeSliced(c, CommonDir + "/Window_" + Hex(border) + ".png", new Vector4(4, 4, 4, 4));
    }

    /// Nút bo góc 9-slice như InventoryArt.Button (không chữ – chữ là TextMeshPro).
    public static Sprite ButtonSprite(Color32 col)
    {
        var c = new PixelCanvas(8, 8);
        InventoryArt.Button(c, new RectInt(0, 0, 8, 8), col, "", col);
        return BakeSliced(c, CommonDir + "/Button_" + Hex(col) + ".png", new Vector4(1, 2, 1, 1));
    }

    public static void PlaceTL(RectTransform r, float x, float y, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0, 1);
        r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(w, h);
    }

    /// Bảng mới trong UI/View: gốc (CanvasGroup + UiPanel) → Dim (lớp tối, chạm được) → Body (khung w×h, tâm lệch lên `up` px).
    public static UiPanel Panel(string name, int w, int h, float up, Color32 border, out RectTransform body)
    {
        var ui = EnsureCanvas();
        var root = Rect(name, ui.view);
        Undo.RegisterCreatedObjectUndo(root.gameObject, name);
        Stretch(root);
        root.gameObject.AddComponent<CanvasGroup>();
        var panel = root.gameObject.AddComponent<UiPanel>();
        var dim = Rect("Dim", root);
        dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
        dim.offsetMin = new Vector2(-600, -600); dim.offsetMax = new Vector2(600, 600);   // phủ cả viền đen ngoài khung game
        var di = dim.gameObject.AddComponent<Image>();
        var dc = (Color)(Color32)DimColor; dc.a = 0.55f; di.color = dc;
        body = Rect("Body", root);
        Place(body, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, up), new Vector2(w, h));
        var bi = body.gameObject.AddComponent<Image>();
        bi.sprite = WindowSprite(border); bi.type = Image.Type.Sliced;
        panel.body = body; panel.dim = di;
        return panel;
    }

    /// Chữ có bóng đổ 1 px phía dưới (như PixelFont.DrawShadowed). top = mép trên dòng (như tham số top khi vẽ cũ).
    public static PixelText ShadowText(Transform parent, string n, string s, float x, float top, float w, TextAlignmentOptions align, Color32 col, Color32 shadow)
    {
        var under = Text(n + " (bóng)", parent, s, shadow, align);
        var main = Text(n, parent, s, col, align);
        PlaceTL(main.rectTransform, x, top, w, 13);
        PlaceTL(under.rectTransform, x, top + 1, w, 13);
        var px = main.gameObject.AddComponent<PixelText>();
        px.under = under; px.shadow = true;
        return px;
    }

    /// Nút như InventoryArt.Button: khung màu col, chữ giữa có bóng (màu col × 0,45). r = (x, y, w, h) trong cha.
    public static Button MakeButton(Transform parent, string n, RectInt r, Color32 col, string label, Color32 textCol, out Image img, out PixelText text)
    {
        var rt = Rect(n, parent);
        PlaceTL(rt, r.x, r.y, r.width, r.height);
        img = rt.gameObject.AddComponent<Image>();
        img.sprite = ButtonSprite(col); img.type = Image.Type.Sliced;
        var b = rt.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None; b.targetGraphic = img;
        text = ShadowText(rt, "Label", label, 0, (r.height - 7) / 2 - PixelFont.Above, r.width, TextAlignmentOptions.Top, textCol, Mul(col, 0.45f));
        return b;
    }

    /// Khung ô nhắc chữ 9-slice như UiKit.TipPanel: viền InventoryArt.Frame, nền tối, gờ sáng ở mép trên.
    public static Sprite TipSprite()
    {
        int W = 8, H = 8;
        var c = new PixelCanvas(W, H);
        Color32 edge = InventoryArt.Frame, bg = new Color32(16, 20, 40, 236);
        c.Rect(1, 0, W - 2, H, edge);
        c.Rect(0, 1, W, H - 2, edge);
        c.Rect(1, 1, W - 2, H - 2, bg);
        c.Rect(2, 1, W - 4, 1, Color32.Lerp(edge, new Color32(255, 255, 255, 255), 0.25f));
        return BakeSliced(c, CommonDir + "/Tip.png", new Vector4(2, 1, 2, 2));
    }

    /// Ô nhắc chữ (UiTip) tối đa `maxLines` dòng. Neo tại anchor/pivot cho trước (vd. giữa-đáy = (0.5, 0)), pos theo đơn vị px.
    public static UiTip Tip(Transform parent, string n, int maxLines, Vector2 anchor, Vector2 pivot, Vector2 pos, string sample)
    {
        var r = Rect(n, parent);
        Place(r, anchor, pivot, pos, new Vector2(80, maxLines * 12 + 5));
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = TipSprite(); img.type = Image.Type.Sliced; img.raycastTarget = false;
        var tip = r.gameObject.AddComponent<UiTip>();
        tip.box = img;
        tip.lines = new PixelText[maxLines];
        for (int i = 0; i < maxLines; i++)
        {
            var lt = ShadowText(r, "Line" + i, i == 0 ? sample : "", 0, 2 + i * 12, 80, TextAlignmentOptions.Top, TextMain, Shadow);
            var a = lt.GetComponent<RectTransform>();
            a.anchorMin = new Vector2(0, 1); a.anchorMax = new Vector2(1, 1); a.offsetMin = new Vector2(0, a.offsetMin.y); a.offsetMax = new Vector2(0, a.offsetMax.y);
            tip.lines[i] = lt;
        }
        return tip;
    }

    // =====================================================================
    //  MÀN MẪU: hộp xác nhận (ConfirmDialog → ConfirmView)
    // =====================================================================
    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/3. Hộp xác nhận (màn mẫu)")]
    static void BuildConfirm()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!EnsureTmp()) return;
        if (Font("BienDaoPixel") == null) BuildFonts();
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            var old = Object.FindAnyObjectByType<ConfirmView>(FindObjectsInactive.Include);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

            const int W = 148, H = 64;
            Color32 off = new Color32(60, 62, 76, 255), on = new Color32(62, 150, 84, 255), cancel = new Color32(70, 74, 92, 255);
            var panel = Panel("ConfirmDialog", W, H, 10, new Color32(200, 160, 70, 255), out var body);
            var view = panel.gameObject.AddComponent<ConfirmView>();
            view.panel = panel;
            view.line1 = ShadowText(body, "Line1", "Sửa thuyền?", 0, 4, W, TextAlignmentOptions.Top, TextMain, Shadow);
            view.line2 = ShadowText(body, "Line2", "300 xu", 0, 17, W, TextAlignmentOptions.Top, Gold, Shadow);
            view.noButton = MakeButton(body, "NoButton", new RectInt(8, H - 22, 54, 16), cancel, "Hủy", TextMain, out _, out _);
            view.yesButton = MakeButton(body, "YesButton", new RectInt(W - 62, H - 22, 54, 16), on, "Sửa", TextMain, out var yi, out var yl);
            view.yesImage = yi; view.yesLabel = yl;
            view.yesOn = ButtonSprite(on); view.yesOff = ButtonSprite(off);
            view.yesShadowOn = Mul(on, 0.45f); view.yesShadowOff = Mul(off, 0.45f);
            var ob = panel.dim.gameObject.AddComponent<Button>();
            ob.transition = Selectable.Transition.None; ob.targetGraphic = panel.dim;
            view.outsideButton = ob;
            panel.transform.SetAsLastSibling();            // trên mọi bảng khác
            ArtBaker.EnsureAtlas(CommonDir + "/UiCommon.spriteatlas", CommonDir);
            EditorUtility.SetDirty(view);
            EditorSceneManager.MarkSceneDirty(panel.gameObject.scene);
            EditorSceneManager.SaveScene(panel.gameObject.scene);
            Selection.activeGameObject = panel.gameObject;
            Debug.Log("[BienDao] Đã dựng hộp xác nhận trên Canvas (UI/View/ConfirmDialog).");
        }
        finally { ArtBaker.EndBatch(); }
    }

    // =====================================================================
    //  Canvas + EventSystem
    // =====================================================================
    public static UiCanvas EnsureCanvas()
    {
        // Canvas giao diện CHÍNH = UiCanvas có hideUntilReady (Canvas màn loading thì không)
        foreach (var c in Object.FindObjectsByType<UiCanvas>(FindObjectsInactive.Include))
            if (c.hideUntilReady) return c;
        UiCanvas ui;
        var go = new GameObject("UI", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "UI Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = true;
        canvas.sortingOrder = 10;
        go.AddComponent<GraphicRaycaster>();
        ui = go.AddComponent<UiCanvas>();
        var view = Rect("View", go.transform);
        var safe = Rect("SafeArea", view);
        Stretch(safe);
        ui.view = view; ui.safeArea = safe;

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(es, "EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
        return ui;
    }

    // =====================================================================
    //  tiện ích dựng
    // =====================================================================
    public static RectTransform Rect(string n, Transform parent)
    {
        var go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = pivot;
        r.anchoredPosition = pos;
        r.sizeDelta = size;
    }

    public static TextMeshProUGUI Text(string n, Transform parent, string s, Color32 col, TextAlignmentOptions align, string font = "BienDaoPixel")
    {
        var t = Rect(n, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Font(font);
        t.fontSize = 13;
        t.color = col;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = false;
        t.raycastTarget = false;
        t.margin = Vector4.zero;
        t.text = s;
        return t;
    }

    /// Chữ có viền 1 px: chữ lót (font viền, màu mực) ngay trước + chữ chính có PixelText trỏ tới chữ lót.
    public static TextMeshProUGUI OutlinedText(string n, Transform parent, string s, Color32 col, TextAlignmentOptions align, string outlineFont)
    {
        var under = Text(n + " (viền)", parent, s, Ink, align, outlineFont);
        var main = Text(n, parent, s, col, align);
        var px = main.gameObject.AddComponent<PixelText>();
        px.under = under;
        return main;
    }

    public static Sprite Bake(PixelCanvas c, string path) => ArtBaker.Bake(c.ToSprite(c.W / 2f, c.H / 2f), path);

    public static Sprite BakeSliced(PixelCanvas c, string path, Vector4 border)
    {
        var s = Bake(c, path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        if (imp.spriteBorder != border) { imp.spriteBorder = border; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---- hình HUD: vẽ y hệt InventoryArt.MoneyHud / Hud (bỏ phần chữ – chữ giờ là TextMeshPro) ----
    static PixelCanvas MoneyBgArt()
    {
        var c = new PixelCanvas(20, 14);
        int w = 18;
        c.Rect(1, 1, w, 12, new Color32(20, 24, 46, 220));
        c.Rect(2, 0, w - 2, 14, new Color32(20, 24, 46, 220));
        c.Outline(Ink);
        return c;
    }

    static PixelCanvas CoinArt()
    {
        var c = new PixelCanvas(8, 8);
        InventoryArt.Coin(c, 0, 0);
        return c;
    }

    static PixelCanvas BagArt(int tier)
    {
        var c = new PixelCanvas(InventoryArt.HudW, 27);
        InventoryArt.ButtonFrame(c, 2, 1, 24, 24);
        InventoryArt.DrawBackpack(c, 7, 6, tier);
        c.Outline(Ink);
        return c;
    }
}
