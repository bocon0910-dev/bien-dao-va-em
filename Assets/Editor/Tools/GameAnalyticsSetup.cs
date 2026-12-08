using UnityEditor;
using UnityEngine;
using Beach;

/// Menu BienDao/Theo dõi người chơi/Thêm GameAnalytics vào Systems: thêm thành phần GameAnalytics vào prefab Systems (chạy lại không thêm trùng).
static class GameAnalyticsSetup
{
    const string SystemsPrefab = "Assets/Prefabs/Shared/Systems.prefab";

    [MenuItem("BienDao/Theo dõi người chơi/Thêm GameAnalytics vào Systems")]
    static void Add()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var root = PrefabUtility.LoadPrefabContents(SystemsPrefab);
        try
        {
            if (root.GetComponentInChildren<GameAnalytics>(true) != null) { Debug.Log("[BienDao] Systems đã có GameAnalytics."); return; }
            var go = new GameObject("GameAnalytics");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<GameAnalytics>();
            PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefab);
            Debug.Log("[BienDao] Đã thêm Systems/GameAnalytics (chỉnh trong Inspector).");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
