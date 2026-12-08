using UnityEditor;
using UnityEngine;
using Beach;

/// Menu BienDao/Quảng cáo/Thêm RewardedAds vào Systems: thêm thành phần RewardedAds vào prefab Systems (chạy lại không thêm trùng).
static class RewardedAdsSetup
{
    const string SystemsPrefab = "Assets/Prefabs/Shared/Systems.prefab";

    [MenuItem("BienDao/Quảng cáo/Thêm RewardedAds vào Systems")]
    static void Add()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var root = PrefabUtility.LoadPrefabContents(SystemsPrefab);
        try
        {
            if (root.GetComponentInChildren<RewardedAds>(true) != null) { Debug.Log("[BienDao] Systems đã có RewardedAds."); return; }
            var go = new GameObject("RewardedAds");
            go.transform.SetParent(root.transform, false);
            go.AddComponent<RewardedAds>();
            PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefab);
            Debug.Log("[BienDao] Đã thêm Systems/RewardedAds (Simulate bật – chỉnh trong Inspector).");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
