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

/// Menu BienDao/Dựng lại (đã chạy)/Giao diện/9. Màn loading: xuất toàn bộ hình màn loading ra PNG (Assets/Art/UI/Loading + LoadingArt.asset trong Resources)
/// và dựng Canvas riêng "LoadingCanvas" (gốc scene) với LoadingView. LoadingScreen (logic) tìm LoadingView và điều khiển.
static class UiLoadingBuilder
{
    const string ArtDir = "Assets/Art/UI/Loading";
    const string AssetPath = "Assets/Resources/UI/LoadingArt.asset";

    // toạ độ tính từ TÂM màn hình, y hướng xuống (như LoadingScreen.Layout cũ)
    const float SceneY = -8f;

    static void PlaceC(RectTransform r, float x, float yDown, float w, float h)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -yDown);
        r.sizeDelta = new Vector2(w, h);
    }

    static Image Img(string n, Transform parent, Sprite s, float x, float yDown, float w, float h)
    {
        var r = UiSceneBuilder.Rect(n, parent);
        PlaceC(r, x, yDown, w, h);
        var i = r.gameObject.AddComponent<Image>();
        i.sprite = s; i.raycastTarget = false;
        return i;
    }

    /// Chữ giữa màn hình, viền 8 hướng màu (8,8,18) như LoadingArt.Text. centerY = tâm dòng cũ (px, y xuống).
    static PixelText Line(Transform parent, string n, string s, Color32 col, float centerY)
    {
        var main = UiSceneBuilder.OutlinedText(n, parent, s, col, TextAlignmentOptions.Top, "BienDaoPixel-Outline8");
        var px = main.GetComponent<PixelText>();
        px.under.color = C(8, 8, 18);
        // dòng chữ cũ: sprite cao 15 (tâm hàng 7), chữ bắt đầu ở hàng 1 → mép trên dòng = tâm - 6
        foreach (var t in new[] { main, px.under })
            PlaceC(t.rectTransform, -100, centerY - 6, 200, 13);
        t_FixPivot(main.rectTransform); t_FixPivot(px.under.rectTransform);
        return px;
    }

    // PlaceC dùng pivot trái-trên; chữ căn giữa nên đặt lại: neo giữa, pivot (0.5, 1)
    static void t_FixPivot(RectTransform r)
    {
        var p = r.anchoredPosition;
        r.pivot = new Vector2(0.5f, 1);
        r.anchoredPosition = new Vector2(0, p.y);
    }

    [MenuItem("BienDao/Dựng lại (đã chạy)/Giao diện/9. Màn loading")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!UiSceneBuilder.EnsureTmp()) return;
        if (UiSceneBuilder.Font("BienDaoPixel") == null) UiSceneBuilder.BuildFonts();
        if (UiSceneBuilder.Font("BienDaoPixel-Outline8") == null) return;
        var old = Object.FindAnyObjectByType<LoadingView>(FindObjectsInactive.Include);
        if (old != null && !EditorUtility.DisplayDialog("Dựng lại màn loading?", "Scene đã có LoadingCanvas. Xoá và dựng lại?", "Dựng lại", "Huỷ")) return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            // bảo đảm đã có Canvas giao diện chính (+ EventSystem) trước khi tạo Canvas loading
            bool hasMain = false;
            foreach (var u in Object.FindObjectsByType<UiCanvas>(FindObjectsInactive.Include)) if (u.hideUntilReady) hasMain = true;
            if (!hasMain) UiSceneBuilder.EnsureCanvas();

            // ---- hình (PNG) ----
            LoadingArt.Prepare();
            const int W = LoadingArt.W, H = LoadingArt.H;
            var asset = AssetDatabase.LoadAssetAtPath<LoadingArtAsset>(AssetPath);
            if (asset == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
                if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");
                asset = ScriptableObject.CreateInstance<LoadingArtAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            asset.idle = new Sprite[LoadingArt.IdleFrames];
            for (int i = 0; i < asset.idle.Length; i++) asset.idle[i] = UiSceneBuilder.Bake(LoadingArt.Idle(i), ArtDir + "/Idle_" + i + ".png");
            asset.bite = new Sprite[LoadingArt.BiteFrames];
            for (int i = 0; i < asset.bite.Length; i++) asset.bite[i] = UiSceneBuilder.Bake(LoadingArt.Bite(i), ArtDir + "/Bite_" + i + ".png");
            asset.pull = new Sprite[LoadingArt.PullFrames];
            for (int i = 0; i < asset.pull.Length; i++) asset.pull[i] = UiSceneBuilder.Bake(LoadingArt.Pull(i), ArtDir + "/Pull_" + i + ".png");
            asset.fish = new LoadingArtAsset.BigFish[LoadingArt.BigFish.Length];
            for (int k = 0; k < asset.fish.Length; k++)
            {
                var fishArt = LoadingArt.BigFishArt(k, out string label);
                var bf = new LoadingArtAsset.BigFish { label = label, lift = new Sprite[LoadingArt.LiftFrames] };
                for (int f = 0; f < bf.lift.Length; f++) bf.lift[f] = UiSceneBuilder.Bake(LoadingArt.Lift(f, fishArt), ArtDir + "/Lift_" + k + "_" + f + ".png");
                asset.fish[k] = bf;
            }
            const int BarW = 80;
            var bc = new PixelCanvas(BarW + 4, 7);
            bc.Rect(1, 0, BarW + 2, 7, C(78, 108, 168));
            bc.Rect(0, 1, BarW + 4, 5, C(78, 108, 168));
            bc.Rect(2, 2, BarW, 3, C(20, 26, 51));
            var barBackSp = UiSceneBuilder.Bake(bc, ArtDir + "/BarBack.png");
            var fc = new PixelCanvas(1, 3);
            fc.Rect(0, 0, 1, 3, C(255, 214, 80));
            var barFillSp = UiSceneBuilder.Bake(fc, ArtDir + "/BarFill.png");
            var dc = new PixelCanvas(4, 4);
            dc.Rect(0, 0, 4, 4, C(6, 9, 20));
            var bgSp = UiSceneBuilder.Bake(dc, ArtDir + "/Bg.png");
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            ArtBaker.EnsureAtlas(ArtDir + "/Loading.spriteatlas", ArtDir);

            // ---- Canvas riêng ----
            var go = new GameObject("LoadingCanvas", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "LoadingCanvas");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 200;                      // trên Canvas giao diện chính (10)
            var group = go.AddComponent<CanvasGroup>();
            group.interactable = false; group.blocksRaycasts = false;
            var ui = go.AddComponent<UiCanvas>();
            ui.hideUntilReady = false;
            var view = UiSceneBuilder.Rect("View", go.transform);
            var safe = UiSceneBuilder.Rect("SafeArea", view);
            UiSceneBuilder.Stretch(safe);
            ui.view = view; ui.safeArea = safe;
            var lv = go.AddComponent<LoadingView>();
            lv.art = asset; lv.group = group;

            // nền tối phủ kín cả viền ngoài khung game
            var bgR = UiSceneBuilder.Rect("Bg", go.transform);
            UiSceneBuilder.Stretch(bgR);
            bgR.offsetMin = new Vector2(-600, -600); bgR.offsetMax = new Vector2(600, 600);
            var bgI = bgR.gameObject.AddComponent<Image>();
            bgI.sprite = bgSp; bgI.raycastTarget = false;
            bgR.SetAsFirstSibling();

            float top = SceneY - H / 2f, bottom = SceneY + H / 2f;
            lv.scene = Img("Scene", view, asset.idle[0], -W / 2f, SceneY - H / 2f, W, H);
            lv.title = Line(view, "Title", "Biển Đảo & Em", C(255, 214, 80), top - 12);
            lv.barBack = Img("BarBack", view, barBackSp, -(BarW + 4) / 2f, bottom + 10 - 3, BarW + 4, 7);
            lv.barFill = Img("BarFill", view, barFillSp, -BarW / 2f, bottom + 10 - 1, BarW, 3);
            lv.barFill.type = Image.Type.Simple;
            lv.hint = Line(view, "Hint", "Đang dựng đảo...", C(150, 164, 200), bottom + 22);
            lv.fishLabel = Line(view, "FishLabel", asset.fish[0].label, C(255, 214, 80), bottom + 10);
            lv.tapText = Line(view, "TapText", "Bấm để tiếp tục", C(255, 252, 244), bottom + 28);
            lv.barWidth = BarW;
            lv.previewInEditor = false;
            lv.group.alpha = 0f;
            EditorUtility.SetDirty(lv);

            go.transform.SetAsLastSibling();
            EditorSceneManager.MarkSceneDirty(go.scene);
            EditorSceneManager.SaveScene(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("[BienDao] Đã dựng màn loading: LoadingCanvas (gốc scene) + hình PNG trong " + ArtDir + " + " + AssetPath + ". Xem thử: chuột phải LoadingView → Xem thử.");
        }
        finally { ArtBaker.EndBatch(); }
    }
}
