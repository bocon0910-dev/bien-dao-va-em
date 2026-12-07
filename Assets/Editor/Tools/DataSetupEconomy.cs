using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Data;

/// <summary>
/// Menu BienDao/Dữ liệu/Tạo file dữ liệu kinh tế + thú săn + thành tựu.
/// Tạo 3 file (chỉ khi chưa có, số mặc định = số cũ của game) rồi điền ô còn trống trên prefab Systems:
///   Shop → Economy Data · Sharks → Predator Data · Achievements → Achievement Data.
/// Ô đã gán (kể cả file khác) giữ nguyên. Chạy lại bao nhiêu lần cũng an toàn.
/// </summary>
static class DataSetupEconomy
{
    const string Systems = "Assets/Prefabs/Shared/Systems.prefab";
    const string EconomyFile = "Assets/Data/EconomyData.asset";
    const string PredatorFile = "Assets/Data/PredatorDatabase.asset";
    const string AchievementFile = "Assets/Data/AchievementDatabase.asset";

    [MenuItem("BienDao/Dữ liệu/Tạo file dữ liệu kinh tế + thú săn + thành tựu", priority = 41)]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var log = new System.Text.StringBuilder();
        Ensure<EconomyData>(EconomyFile, log);
        Ensure<PredatorDatabase>(PredatorFile, log);
        Ensure<AchievementDatabase>(AchievementFile, log);
        AssetDatabase.SaveAssets();

        if (AssetDatabase.LoadAssetAtPath<GameObject>(Systems) == null) { Debug.LogError("[BienDao] Không thấy prefab " + Systems); return; }
        var root = PrefabUtility.LoadPrefabContents(Systems);
        try
        {
            bool c = false;
            c |= Wire<Beach.UI.ShopUI>(root, "economyData", EconomyFile, "Systems/Shop → Economy Data", log);
            c |= Wire<Sharks>(root, "predatorData", PredatorFile, "Systems/Sharks → Predator Data", log);
            c |= Wire<Beach.UI.AchievementUI>(root, "achievementData", AchievementFile, "Systems/Achievements → Achievement Data", log);
            if (c) PrefabUtility.SaveAsPrefabAsset(root, Systems);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Dữ liệu kinh tế + thú săn + thành tựu:\n" + (log.Length > 0 ? log.ToString() : "  không đổi gì (đã đủ)."));
    }

    static void Ensure<T>(string path, System.Text.StringBuilder log) where T : ScriptableObject
    {
        if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
        log.AppendLine("  tạo file " + path);
    }

    static bool Wire<T>(GameObject root, string field, string file, string where, System.Text.StringBuilder log) where T : Component
    {
        var comp = root.GetComponentInChildren<T>(true);
        if (comp == null) { log.AppendLine("  THIẾU " + where + " (prefab không có " + typeof(T).Name + ")"); return false; }
        var so = new SerializedObject(comp);
        var p = so.FindProperty(field);
        if (p == null) { log.AppendLine("  THIẾU ô " + field + " trên " + typeof(T).Name); return false; }
        if (p.objectReferenceValue != null) return false;
        p.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>(file);
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("  điền ô " + where + " = " + file);
        return true;
    }
}
