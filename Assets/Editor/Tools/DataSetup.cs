using UnityEditor;
using UnityEngine;
using Beach.Data;

/// Menu BienDao/Dữ liệu/... để chọn nhanh file dữ liệu trong Inspector (chưa có thì tạo với số mặc định – chỉ khi bấm menu).
/// Game đọc các file này qua ô trên Systems/Fishing, Systems/Boat (xem BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống).
static class DataSetup
{
    const string Dir = "Assets/Resources/Data";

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
