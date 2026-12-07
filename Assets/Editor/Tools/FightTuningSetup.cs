using UnityEditor;
using UnityEngine;
using Beach.Fishing;

/// Menu BienDao/Dữ liệu/Mở thông số kéo cá: chọn nhanh file Assets/Resources/Data/FightTuning.asset (chưa có thì tạo – chỉ khi bấm menu).
/// Game đọc file này qua ô Systems/Fishing → Fight Tuning.
static class FightTuningSetup
{
    const string Path = "Assets/Resources/Data/FightTuning.asset";

    static FightTuning Ensure()
    {
        var t = AssetDatabase.LoadAssetAtPath<FightTuning>(Path);
        if (t != null) return t;
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Data")) AssetDatabase.CreateFolder("Assets/Resources", "Data");
        t = ScriptableObject.CreateInstance<FightTuning>();
        AssetDatabase.CreateAsset(t, Path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Đã tạo " + Path + " (thông số trận kéo cá).");
        return t;
    }

    [MenuItem("BienDao/Dữ liệu/Mở thông số kéo cá")]
    static void Open()
    {
        var t = Ensure();
        Selection.activeObject = t;
        EditorGUIUtility.PingObject(t);
    }
}
