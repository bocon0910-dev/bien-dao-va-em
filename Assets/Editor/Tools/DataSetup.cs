using UnityEditor;
using UnityEngine;
using Beach.Data;

/// Tự tạo 3 file dữ liệu (Assets/Resources/Data/FishDatabase, RodDatabase, BoatDatabase .asset) với số mặc định nếu chưa có,
/// và thêm menu BienDao/Dữ liệu/... để chọn nhanh trong Inspector.
[InitializeOnLoad]
static class DataSetup
{
    const string Dir = "Assets/Resources/Data";

    static DataSetup() => EditorApplication.delayCall += () => EnsureAll();

    static void EnsureAll()
    {
        Ensure<FishDatabase>("FishDatabase");
        Ensure<RodDatabase>("RodDatabase");
        Ensure<BoatDatabase>("BoatDatabase");
    }

    static T Ensure<T>(string file) where T : ScriptableObject
    {
        string path = Dir + "/" + file + ".asset";
        var t = AssetDatabase.LoadAssetAtPath<T>(path);
        if (t != null) return t;
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources", "Data");
        t = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(t, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Đã tạo " + path + " (dữ liệu mặc định).");
        return t;
    }

    static void Open<T>(string file) where T : ScriptableObject
    {
        var t = Ensure<T>(file);
        Selection.activeObject = t;
        EditorGUIUtility.PingObject(t);
    }

    [MenuItem("BienDao/Dữ liệu/Mở dữ liệu cá")]
    static void OpenFish() => Open<FishDatabase>("FishDatabase");

    [MenuItem("BienDao/Dữ liệu/Mở dữ liệu cần câu")]
    static void OpenRods() => Open<RodDatabase>("RodDatabase");

    [MenuItem("BienDao/Dữ liệu/Mở dữ liệu thuyền")]
    static void OpenBoats() => Open<BoatDatabase>("BoatDatabase");
}
