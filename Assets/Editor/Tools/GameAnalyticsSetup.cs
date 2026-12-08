using UnityEditor;
using UnityEngine;
using Beach;

/// Menu BienDao/Theo dõi người chơi/Thêm GameAnalytics vào Systems: thêm thành phần GameAnalytics vào prefab Systems
/// (chạy lại không thêm trùng) và điền ô Tutorial Goal = nhiệm vụ "Săn cá mập" nếu còn trống (đổi tay trong Inspector được).
static class GameAnalyticsSetup
{
    const string SystemsPrefab = "Assets/Prefabs/Shared/Systems.prefab";
    const string GoalQuest = "Assets/Data/Quests/SanCaMap.asset";

    [MenuItem("BienDao/Theo dõi người chơi/Thêm GameAnalytics vào Systems")]
    static void Add()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var root = PrefabUtility.LoadPrefabContents(SystemsPrefab);
        try
        {
            var ga = root.GetComponentInChildren<GameAnalytics>(true);
            bool added = false;
            if (ga == null)
            {
                var go = new GameObject("GameAnalytics");
                go.transform.SetParent(root.transform, false);
                ga = go.AddComponent<GameAnalytics>();
                added = true;
            }

            var so = new SerializedObject(ga);
            var goal = so.FindProperty("tutorialGoal");
            bool filled = false;
            if (goal != null && goal.objectReferenceValue == null)
            {
                var q = AssetDatabase.LoadAssetAtPath<QuestDef>(GoalQuest);
                if (q != null) { goal.objectReferenceValue = q; filled = true; }
                else Debug.LogWarning("[BienDao] Không thấy " + GoalQuest + " – hãy kéo nhiệm vụ đích vào ô Tutorial Goal bằng tay.");
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            if (!added && !filled) { Debug.Log("[BienDao] Systems đã có GameAnalytics (Tutorial Goal đã điền)."); return; }
            PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefab);
            Debug.Log("[BienDao] Systems/GameAnalytics: " + (added ? "đã thêm" : "đã có") + (filled ? ", Tutorial Goal = Săn cá mập" : "") + " (chỉnh trong Inspector).");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
