using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.Fishing;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Xuất hình câu cá: tư thế câu, phao, bong bóng, lấp lánh, mặt cá, gợn chạm, icon cần → PNG
/// (Assets/Art/Fishing, gom Sprite Atlas) + FishingArtAsset (Assets/Resources/Fishing/FishingArt.asset).
/// Đồng thời đặt "Xem thử thanh kéo" vào scene (chỉ Editor) trên đầu Player.
static class FishingArtBuilder
{
    const string Dir = "Assets/Art/Fishing";
    const string LightDir = "Assets/Art/Lights";
    const string DataDir = "Assets/Resources/Fishing";
    static readonly string[] FaceName = { "Down", "Up", "Right", "Left" };
    static readonly string[] PoseName = { "Hold", "Windup", "Pull1", "Pull2", "Lift1", "Lift2" };

    [MenuItem("BienDao/Dựng lại (đã chạy)/Xuất hình câu cá")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(Dir); Folder(DataDir); Folder(LightDir);
            EditorUtility.DisplayProgressBar("Câu cá", "Xuất PNG…", 0.3f);
            var a = AssetDatabase.LoadAssetAtPath<FishingArtAsset>(DataDir + "/FishingArt.asset");
            if (a == null) { a = ScriptableObject.CreateInstance<FishingArtAsset>(); AssetDatabase.CreateAsset(a, DataDir + "/FishingArt.asset"); }

            var poses = BeachArt.FishingPoses();
            a.poses = new Sprite[24];
            for (int d = 0; d < 4; d++)
                for (int p = 0; p < 6; p++)
                    a.poses[d * 6 + p] = ArtBaker.Bake(poses[d, p], Dir + "/Pose_" + FaceName[d] + "_" + PoseName[p] + ".png");
            a.bobber = ArtBaker.Bake(BeachArt.Bobber(out var glow), Dir + "/Bobber.png");
            a.bobberGlow = ArtBaker.Bake(glow, Dir + "/BobberGlow.png");
            a.bubbleDots = new[]
            {
                ArtBaker.Bake(FishArt.BubbleDots(1), Dir + "/BubbleDots_1.png"),
                ArtBaker.Bake(FishArt.BubbleDots(2), Dir + "/BubbleDots_2.png"),
                ArtBaker.Bake(FishArt.BubbleDots(3), Dir + "/BubbleDots_3.png"),
            };
            a.alert = ArtBaker.Bake(FishArt.BubbleAlert(false), Dir + "/BubbleAlert.png");
            a.alertFlash = ArtBaker.Bake(FishArt.BubbleAlert(true), Dir + "/BubbleAlertFlash.png");
            a.rodBadge = ArtBaker.Bake(FishArt.RodBadge(false), Dir + "/RodBadge.png");
            a.rodBadgeGlow = ArtBaker.Bake(FishArt.RodBadge(true), Dir + "/RodBadgeGlow.png");
            a.sparkle = ArtBaker.BakeFrames(FishArt.Sparkle(), Dir + "/Sparkle");
            a.moodAngry = ArtBaker.BakeFrames(FishArt.MoodAngry(), Dir + "/MoodAngry");
            a.moodSleep = ArtBaker.BakeFrames(FishArt.MoodSleep(), Dir + "/MoodSleep");
            a.tapRipple = ArtBaker.BakeFrames(FishArt.TapRipple(), Dir + "/TapRipple");
            a.bobberLightCookie = ArtBaker.Bake(BeachArt.LightCookie(10), LightDir + "/LightCookie10.png");
            a.showLightCookie = ArtBaker.Bake(BeachArt.LightCookie(34), LightDir + "/LightCookie34.png");
            EditorUtility.SetDirty(a);
            ArtBaker.EnsureAtlas(Dir + "/Fishing.spriteatlas", Dir);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayProgressBar("Câu cá", "Xem thử thanh kéo…", 0.9f);
            PlacePreview();
            Debug.Log("[BienDao] Đã xuất hình câu cá (Assets/Art/Fishing) và đặt \"Xem thử thanh kéo\" vào scene.");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    static void PlacePreview()
    {
        if (Object.FindAnyObjectByType<FightArcPreview>(FindObjectsInactive.Include) != null) return;
        var go = new GameObject("Xem thử thanh kéo (chỉ Editor)") { tag = "EditorOnly" };
        Undo.RegisterCreatedObjectUndo(go, "Xem thử thanh kéo");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/FightArc/FightArc.mat");          // shader thanh kéo (màu chỉnh trên Material)
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/FightArc/FightArcFrame.png");               // khung: lưới pixel + 2 con cá
        sr.sortingOrder = 3000;
        var pv = go.AddComponent<FightArcPreview>();
        pv.tuning = AssetDatabase.LoadAssetAtPath<FightTuning>("Assets/Resources/Data/FightTuning.asset");
        var player = Object.FindAnyObjectByType<PlayerController>();
        Vector2 foot = player != null ? BeachLayout.ToMap(player.transform.position) : BeachLayout.PlayerStart;
        go.transform.position = BeachLayout.ToWorld(foot + new Vector2(0, -30 - FishArt.ArcH / 2f));
        pv.Redraw();
        EditorSceneManager.MarkSceneDirty(go.scene);
        EditorSceneManager.SaveScene(go.scene);
    }

    static void Folder(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
