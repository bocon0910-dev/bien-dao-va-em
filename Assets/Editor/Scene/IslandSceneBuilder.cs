using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene:
/// chạy đúng code vẽ + đặt vật của game nhưng trong Edit mode → xuất mọi hình ra PNG (Assets/Art/CoconutIsland),
/// tạo GameObject thật trong scene đang mở (gốc "World" có IslandMap), vùng chặn = MapObstacle, thứ tự vẽ = YSort,
/// gom PNG vào Sprite Atlas để ít draw call. Sau đó bạn chỉnh tay trong scene như bình thường.
static class IslandSceneBuilder
{
    const string ArtDir = "Assets/Art/CoconutIsland";
    const string LightDir = "Assets/Art/Lights";
    const string PreviewDir = "Assets/Art/EditorPreview";
    const string MatDir = "Assets/Art/Materials";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var old = Object.FindAnyObjectByType<IslandMap>();
        if (old != null && !EditorUtility.DisplayDialog("Dựng lại bản đồ?",
                "Scene đã có bản đồ \"" + old.name + "\". Dựng lại sẽ XOÁ nó (mọi chỉnh tay trong đó sẽ mất) rồi tạo lại từ đầu.",
                "Xoá và dựng lại", "Huỷ"))
            return;
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        BuildMap(IslandId.Beach, ArtDir);
    }

    /// Dựng bản đồ một đảo vào scene đang mở (gốc "World" + IslandMap), xuất hình ra artDir. Dùng chung cho Đảo Dừa / Đảo Băng.
    /// Code vẽ + đặt vật giống hệt lúc chạy (MapBuild) nên hình y như bản dựng bằng code; Đảo Băng tự phủ tuyết theo Islands.Current.
    internal static IslandMap BuildMap(IslandId island, string artDir)
    {
        string label = Islands.Name(island);
        var prevIsland = Islands.Current;
        Islands.Current = island;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            EditorUtility.DisplayProgressBar(label, "Tạo vật liệu…", 0.05f);
            var lit = Mat("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            var unlit = Mat("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");

            var root = new GameObject("World");
            Undo.RegisterCreatedObjectUndo(root, "Dựng bản đồ " + label);
            var map = root.AddComponent<IslandMap>();
            map.island = island;
            map.lit = lit; map.unlit = unlit;

            var names = new Dictionary<Sprite, string>();
            var used = new Dictionary<string, int>();
            string PathFor(string dir, string n)
            {
                used.TryGetValue(n, out int k);
                used[n] = k + 1;
                return dir + "/" + n + (k > 0 ? "_" + k : "") + ".png";
            }
            var mb = new MapBuild
            {
                root = root.transform, lit = lit, unlit = unlit, ForScene = true,
                Bake = (s, n) =>
                {
                    if (s == null) return null;
                    if (!names.TryGetValue(s, out var path))
                        names[s] = path = PathFor(n.StartsWith("LightCookie") ? LightDir : artDir, n);
                    return ArtBaker.Bake(s, path);
                },
                BakeFrames = (f, n) =>
                {
                    var r = new Sprite[f.Length];
                    for (int i = 0; i < f.Length; i++)
                    {
                        if (f[i] == null) continue;
                        if (!names.TryGetValue(f[i], out var path)) names[f[i]] = path = artDir + "/" + n + "_f" + i + ".png";
                        r[i] = ArtBaker.Bake(f[i], path);
                    }
                    return r;
                },
            };

            bool ice = island == IslandId.Ice;
            EditorUtility.DisplayProgressBar(label, "Nền + mặt biển…", 0.15f);
            map.water = mb.Ground();
            map.editorPreviews = new[] { SeaPreview(mb, lit) };
            EditorUtility.DisplayProgressBar(label, "Bến + nhà bè…", 0.3f);
            mb.Dock();
            EditorUtility.DisplayProgressBar(label, "Trại…", 0.45f);
            mb.Camp(new Color(1f, 0.56f, 0.26f), 1.35f, out map.fireLight);   // ngọn lửa: menu Đưa vào scene/Lửa trại
            var game = Object.FindAnyObjectByType<BeachGame>();
            if (game != null) { map.fireLight.color = game.fireColor; map.fireLight.intensity = game.fireIntensity; }
            EditorUtility.DisplayProgressBar(label, "Cây cối, đá, trang trí…", 0.6f);
            if (ice) mb.NatureIce(); else mb.NatureCoconut();
            EditorUtility.DisplayProgressBar(label, ice ? "Tảng băng + vách băng…" : "Đá ngầm ngoài khơi…", 0.8f);
            if (ice)
            {
                // tảng băng nổi: vật thật trong World/Sea/Rocks, danh sách + prefab mảnh vỡ nằm ở World/Sea/IceBergs
                var bergs = new GameObject("IceBergs").AddComponent<IceBergs>();
                bergs.transform.SetParent(mb.Group("Sea"), false);
                var so = new SerializedObject(bergs);
                so.FindProperty("chunkPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SpriteRenderer>("Assets/Prefabs/Sea/IceChunk.prefab");
                so.ApplyModifiedPropertiesWithoutUndo();
                BeachLayout.ResetSeaRocks();          // danh sách tảng băng mặc định (cùng dữ liệu lúc chạy)
                mb.SeaRocks(bergs);
                EditorUtility.SetDirty(bergs);
                map.bergs = bergs;
                mb.GlacierWalls();
            }
            else mb.SeaRocks(null);

            EditorUtility.DisplayProgressBar(label, "Sprite Atlas…", 0.9f);
            string atlasName = ice ? "IceIsland" : "CoconutIsland";
            ArtBaker.EnsureAtlas(artDir + "/" + atlasName + ".spriteatlas", artDir);

            EditorSceneManager.MarkSceneDirty(root.scene);
            EditorSceneManager.SaveScene(root.scene);
            Selection.activeGameObject = root;
            Debug.Log("[BienDao] Đã dựng bản đồ " + label + " vào scene " + root.scene.name + " (" + root.GetComponentsInChildren<Transform>().Length + " vật).");
            return map;
        }
        finally
        {
            ArtBaker.EndBatch();
            PixelCanvas.Filter = null;
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    /// Chỉ thêm / đặt lại đá ngầm ngoài khơi vào bản đồ đang có (không đụng các vật khác đã chỉnh tay).
    [MenuItem("BienDao/Dựng lại (đã chạy)/Đặt đá ngầm vào scene")]
    static void PlaceSeaRocks()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null) { EditorUtility.DisplayDialog("Chưa có bản đồ", "Hãy chạy BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene trước.", "OK"); return; }
        var old = map.GetComponentsInChildren<SeaRock>(true);
        if (old.Length > 0 && !EditorUtility.DisplayDialog("Đặt lại đá ngầm?", "Scene đã có " + old.Length + " tảng đá ngầm. Xoá và đặt lại theo vị trí mặc định?", "Đặt lại", "Huỷ"))
            return;
        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            foreach (var r in old) Undo.DestroyObjectImmediate(r.gameObject);
            BeachLayout.ResetSeaRocks();
            var names = new Dictionary<Sprite, string>();
            var mb = new MapBuild
            {
                root = map.transform, lit = map.lit, unlit = map.unlit, ForScene = true,
                Bake = (sp, n) =>
                {
                    if (sp == null) return null;
                    if (!names.TryGetValue(sp, out var path)) names[sp] = path = ArtDir + "/" + n + ".png";
                    return ArtBaker.Bake(sp, path);
                },
            };
            mb.SeaRocks(null);
            foreach (var r in map.GetComponentsInChildren<SeaRock>(true)) Undo.RegisterCreatedObjectUndo(r.gameObject, "Đá ngầm");
            EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
            EditorSceneManager.SaveScene(map.gameObject.scene);
            Debug.Log("[BienDao] Đã đặt " + map.GetComponentsInChildren<SeaRock>(true).Length + " tảng đá ngầm vào World/Sea/Rocks.");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
        }
    }

    static Material Mat(string name, string shader)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Art", "Materials");
        m = new Material(Shader.Find(shader) ?? Shader.Find("Sprites/Default"));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// Ảnh mặt biển tĩnh quanh đảo – chỉ để nhìn trong Editor (mặt biển thật là hiệu ứng động, dựng lúc Play).
    static GameObject SeaPreview(MapBuild mb, Material lit)
    {
        Color32[] depth = { new Color32(66, 158, 166, 255), new Color32(46, 124, 148, 255), new Color32(34, 94, 126, 255),
                            new Color32(26, 70, 104, 255), new Color32(19, 54, 86, 255), new Color32(15, 44, 74, 255) };
        float[] edges = { 6, 18, 40, 80, 150 };
        int x0 = BeachLayout.GroundX0 - 160, x1 = BeachLayout.GroundX0 + BeachLayout.GroundW + 160;
        int y0 = -420, y1 = 236;
        var c = new PixelCanvas(x1 - x0, y1 - y0);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float d = BeachLayout.Shore(x) - y;
                if (d < 0) continue;
                int k = 0;
                while (k < edges.Length && d > edges[k]) k++;
                c.Set(x - x0, y - y0, d < 2 ? new Color32(232, 246, 242, 255) : depth[k]);
            }
        var s = ArtBaker.Bake(c.ToSpriteOwn(0, 0), PreviewDir + "/SeaPreview.png");
        var go = new GameObject("SeaPreview (chỉ Editor)") { tag = "EditorOnly" };
        go.transform.SetParent(mb.Group("Sea"), false);
        go.transform.position = BeachLayout.ToWorld(x0, y0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sharedMaterial = lit; sr.sortingOrder = BeachLayout.OrderWater;
        return go;
    }
}
