using UnityEditor;
using UnityEngine;
using Beach.Fishing;

/// Tự tạo file thông số trận kéo cá (Assets/Resources/Data/FightTuning.asset) với số hiện tại nếu chưa có,
/// và thêm menu BienDao/Dữ liệu/Mở thông số kéo cá để chọn nhanh file đó trong Inspector.
[InitializeOnLoad]
static class FightTuningSetup
{
    const string Path = "Assets/Resources/Data/FightTuning.asset";

    static FightTuningSetup() => EditorApplication.delayCall += () => Ensure();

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
