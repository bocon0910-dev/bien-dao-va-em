using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// Menu BienDao/Đưa vào scene/Đảo Băng: bộ câu cá + tàu phá băng + thủy cung + màu nước.
/// Mở Ice.unity rồi chạy: thay mọi thứ mà runtime đang tự dựng bằng code ở Đảo Băng bằng object thật trong scene
/// (y hệt Đảo Dừa). Mọi gán nằm trên instance của Systems trong scene (override của scene), KHÔNG đụng prefab gốc.
///  1) World/FishingRig  (gọi FishingRigBuilder)  → FishingController.rig
///  2) World/Icebreaker  (gọi IcebreakerSceneBuilder) → FerryUI.icebreaker
///  3) World/Aquarium/{AquariumPlot, Aquarium, AquariumGlow, Dust0..9, AquariumLight} bằng hình Đảo Băng → AquariumSite
///  4) WaterSurface.palette / waterMaterial / glintMaterial = tài nguyên Assets/Art/Water (như Đảo Dừa); giữ nguyên zoneTints.
/// Chạy lại an toàn: chỉ thêm phần thiếu, không đè chỉnh tay.
static class IceParitySceneBuilder
{
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat", UnlitPath = "Assets/Art/Materials/SpriteUnlit.mat";
    const string WaterDir = "Assets/Art/Water";
    const int DustCount = 10;

    [MenuItem("BienDao/Đưa vào scene/Đảo Băng: bộ câu cá + tàu phá băng + thủy cung + màu nước")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>(FindObjectsInactive.Include);
        if (map == null || map.island != IslandId.Ice)
        {
            EditorUtility.DisplayDialog("Sai scene", "Hãy mở Assets/Scenes/Ice.unity (IslandMap.island = Ice) rồi chạy lại.", "OK");
            return;
        }
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        if (lit == null || unlit == null) { EditorUtility.DisplayDialog("Thiếu tài nguyên", "Cần SpriteLit.mat và SpriteUnlit.mat trong Assets/Art/Materials.", "OK"); return; }

        var log = new System.Collections.Generic.List<string>();

        // 1) + 2) dùng lại builder có sẵn (chúng gán vào component của scene, không phải prefab)
        FishingRigBuilder.Build();
        log.Add("bộ câu cá (World/FishingRig)");
        IcebreakerSceneBuilder.Run();
        log.Add("tàu phá băng (World/Icebreaker)");

        // 3) thủy cung
        log.Add(BuildAquarium(lit, unlit));

        // 4) màu nước
        log.Add(BuildWater(map));

        var scene = map.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BienDao] Đảo Băng đồng bộ với Đảo Dừa: " + string.Join(" | ", log) + ". Đã lưu scene.");
    }

    static string BuildAquarium(Material lit, Material unlit)
    {
        var site = Object.FindAnyObjectByType<AquariumSite>(FindObjectsInactive.Include);
        if (site == null) return "thủy cung: BỎ QUA (scene thiếu AquariumSite)";
        var art = site.ArtAsset != null ? site.ArtAsset : AquariumArtAsset.Instance;
        if (art == null || art.plotIce == null || art.buildingIce == null)
            return "thủy cung: BỎ QUA (AquariumArtAsset thiếu plotIce/buildingIce – chạy menu 10. Thủy cung trước)";

        var prev = Islands.Current;
        Islands.Current = IslandId.Ice;      // để AquariumSite.Base trả vị trí Đảo Băng
        int made = 0;
        try
        {
            var home = SceneRoots.Ensure(SceneRoots.AquariumPath);
            Vector3 at = BeachLayout.ToWorld(AquariumSite.Base);
            int order = BeachLayout.Order(AquariumSite.Base.y);

            SpriteRenderer S(string n, Sprite s, Material m, int o)
            {
                var t = home.Find(n);
                GameObject go;
                if (t != null) go = t.gameObject;
                else
                {
                    go = new GameObject(n);
                    Undo.RegisterCreatedObjectUndo(go, n);
                    go.transform.SetParent(home, false);
                    go.transform.position = at;
                    made++;
                }
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr == null)
                {
                    sr = Undo.AddComponent<SpriteRenderer>(go);
                    sr.sprite = s; sr.sharedMaterial = m; sr.sortingOrder = o; sr.enabled = false;     // code bật theo trạng thái đã xây
                }
                return sr;
            }

            var so = new SerializedObject(site);
            Ref(so.FindProperty("plotSr"), () => S("AquariumPlot", art.plotIce, lit, order));
            Ref(so.FindProperty("buildSr"), () => S("Aquarium", art.buildingIce, lit, order));
            Ref(so.FindProperty("glowSr"), () => S("AquariumGlow", art.buildingGlow, unlit, order + 1));
            var dp = so.FindProperty("dust");
            if (dp.arraySize < DustCount) dp.arraySize = DustCount;
            for (int i = 0; i < DustCount; i++)
            {
                int k = i;
                Ref(dp.GetArrayElementAtIndex(i), () => S("Dust" + k, art.dust, unlit, order + 2));
            }
            Ref(so.FindProperty("doorLight"), () => { made++; return AquariumLightSceneBuilder.EnsureDoorLight(home, art.doorLightCookie); });
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(site);
        }
        finally { Islands.Current = prev; }
        return "thủy cung (World/Aquarium, " + (made == 0 ? "không thiếu gì" : "tạo " + made + " object") + ")";
    }

    /// Chỉ điền ô còn trống (không đè chỉnh tay).
    static void Ref(SerializedProperty p, System.Func<Object> make)
    {
        if (p != null && p.objectReferenceValue == null) p.objectReferenceValue = make();
    }

    static string BuildWater(IslandMap map)
    {
        if (map.water == null) return "màu nước: BỎ QUA (IslandMap.water trống)";
        var pal = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterDir + "/WaterPalette.png");
        var water = AssetDatabase.LoadAssetAtPath<Material>(WaterDir + "/Water.mat");
        var glint = AssetDatabase.LoadAssetAtPath<Material>(WaterDir + "/WaterGlints.mat");
        if (pal == null || water == null || glint == null)
            return "màu nước: BỎ QUA (thiếu file trong " + WaterDir + " – chạy menu 'Mặt biển → bảng màu + vật liệu' ở Đảo Dừa)";
        var so = new SerializedObject(map.water);
        Undo.RecordObject(map.water, "Màu nước Đảo Băng");
        Ref(so.FindProperty("palette"), () => pal);
        Ref(so.FindProperty("waterMaterial"), () => water);
        Ref(so.FindProperty("glintMaterial"), () => glint);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(map.water);
        return "màu nước (palette + 2 material)";
    }
}
