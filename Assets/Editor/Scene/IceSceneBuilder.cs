using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Mỗi đảo một scene, phần dùng chung là PREFAB (sửa prefab = cả hai đảo đổi theo):
///   Beach.unity / Ice.unity = [Systems] [UI] [Main Camera] [BeachGame] [EventSystem] … (prefab dùng chung)
///                             + World (bản đồ riêng) + NPCs (riêng) + Offshore (chỉ Đảo Dừa: hải đăng).
/// Bước 1 – "Prefab dùng chung": biến các gốc dùng chung trong scene đang mở thành prefab ở Assets/Prefabs/Shared
///          (object trong scene trở thành bản của prefab; tham chiếu tới World / NPC được giữ lại dạng "override" của scene).
/// Bước 2 – "Tạo scene Đảo Băng": chép Beach.unity → Ice.unity, bỏ World / NPCs / Offshore của Đảo Dừa, dựng bản đồ Đảo Băng
///          (tuyết, hồ băng, tảng băng, vách băng – hình xuất ra Assets/Art/IceIsland), thêm Ice.unity vào danh sách build.
/// Sau bước 2: các hệ thống chưa có hình riêng cho Đảo Băng (NPC, tuyết rơi, thủy cung, bộ câu…) tạm dựng bằng code (dòng [Audit]).
/// </summary>
static class IceSceneBuilder
{
    const string SharedDir = "Assets/Prefabs/Shared";
    const string BeachScene = "Assets/Scenes/Beach.unity";
    const string IceScene = "Assets/Scenes/Ice.unity";
    const string IceArt = "Assets/Art/IceIsland";
    /// Gốc RIÊNG của từng đảo – mọi gốc khác trong scene là dùng chung.
    static readonly string[] IslandOnly = { "World", "NPCs", "Offshore" };

    [MenuItem("BienDao/Đưa vào scene/Đảo Băng: 1. Prefab dùng chung (Systems, UI, Camera…)")]
    static void MakeShared()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != BeachScene) { EditorUtility.DisplayDialog("Mở Beach.unity", "Hãy mở scene Assets/Scenes/Beach.unity rồi chạy lại.", "OK"); return; }
        if (!AssetDatabase.IsValidFolder(SharedDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Shared");
        var made = new List<string>();
        foreach (var go in scene.GetRootGameObjects())
        {
            if (IslandOnly.Contains(go.name) || go.CompareTag("EditorOnly") || go.name.Contains("(chỉ Editor)")) continue;
            if (PrefabUtility.IsPartOfPrefabInstance(go)) continue;              // đã là prefab (Player…)
            string path = SharedDir + "/" + go.name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            { Debug.LogWarning("[BienDao] Đã có " + path + " nhưng " + go.name + " trong scene chưa nối – bỏ qua (xoá file prefab nếu muốn tạo lại)."); continue; }
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.UserAction);
            made.Add(go.name);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BienDao] Prefab dùng chung: " + (made.Count > 0 ? "đã tạo " + string.Join(", ", made) + " trong " + SharedDir : "đủ cả rồi, không đổi gì")
                  + ". Tham chiếu tới World / NPC nằm trong scene (chữ đậm ở Inspector = override của scene).");
    }

    [MenuItem("BienDao/Đưa vào scene/Đảo Băng: 2. Tạo scene Đảo Băng (Ice.unity)")]
    static void MakeIceScene()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(IceScene) != null &&
            !EditorUtility.DisplayDialog("Đã có Ice.unity", "Scene Đảo Băng đã có. Tạo lại sẽ XOÁ nó (mất chỉnh tay trong đó). Tiếp tục?", "Tạo lại", "Huỷ"))
            return;
        // phần dùng chung phải là prefab trước, nếu không 2 scene sẽ là 2 bản chép rời nhau
        var beach = EditorSceneManager.OpenScene(BeachScene);
        var loose = beach.GetRootGameObjects().Where(g => !IslandOnly.Contains(g.name) && !g.CompareTag("EditorOnly")
                                                          && !g.name.Contains("(chỉ Editor)") && !PrefabUtility.IsPartOfPrefabInstance(g)).Select(g => g.name).ToList();
        if (loose.Count > 0)
        { EditorUtility.DisplayDialog("Chưa có prefab dùng chung", "Các gốc sau chưa là prefab: " + string.Join(", ", loose) + ".\nChạy bước 1 trước.", "OK"); return; }

        AssetDatabase.DeleteAsset(IceScene);
        if (!AssetDatabase.CopyAsset(BeachScene, IceScene)) { Debug.LogError("[BienDao] Không chép được " + BeachScene); return; }
        var ice = EditorSceneManager.OpenScene(IceScene);
        foreach (var go in ice.GetRootGameObjects())
            if (IslandOnly.Contains(go.name)) Object.DestroyImmediate(go);

        if (!AssetDatabase.IsValidFolder(IceArt)) AssetDatabase.CreateFolder("Assets/Art", "IceIsland");
        var map = IslandSceneBuilder.BuildMap(IslandId.Ice, IceArt);

        // ánh sáng chung theo màu Đảo Băng
        foreach (var l in Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Include))
            if (l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
            {
                var game = Object.FindAnyObjectByType<BeachGame>();
                if (game != null) { l.color = game.iceAmbientColor; l.intensity = game.iceAmbientIntensity; }
            }

        AddToBuild(IceScene);
        EditorSceneManager.MarkSceneDirty(ice);
        EditorSceneManager.SaveScene(ice);
        Selection.activeGameObject = map != null ? map.gameObject : null;
        Debug.Log("[BienDao] Đã tạo " + IceScene + ": prefab dùng chung + bản đồ Đảo Băng (hình ở " + IceArt + "), đã thêm vào danh sách build. "
                  + "Các hệ thống chưa có hình riêng cho Đảo Băng tạm dựng bằng code – xem dòng [Audit] khi Play.");
    }

    static void AddToBuild(string path)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == path)) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
