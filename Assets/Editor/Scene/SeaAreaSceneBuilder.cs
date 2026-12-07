using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.Data;

/// <summary>
/// Menu BienDao/Đưa vào scene/Vùng biển (khung lái thuyền) – chạy một lần cho MỖI scene đảo (Beach.unity, Ice.unity):
///  1. Tạo file vùng biển Assets/Resources/Data/SeaZones_Beach.asset + SeaZones_Ice.asset (nếu chưa có) với số đang dùng.
///  2. Đặt World/Sea/SeaArea vào scene đang mở (hình thang đúng như cũ), nối vào IslandMap → Sea.
/// AN TOÀN KHI CHẠY LẠI: file / object đã có thì giữ nguyên chỉnh tay.
/// </summary>
static class SeaAreaSceneBuilder
{
    const string Dir = "Assets/Resources/Data";

    /// Tạo 2 file vùng biển nếu chưa có (chỉ khi bấm menu – không tự chạy khi mở Unity).
    internal static void EnsureSets(out SeaZoneSet beach, out SeaZoneSet ice)
    {
        beach = EnsureSet("SeaZones_Beach", 0, ("Nước nông", 750), ("Biển khơi", 2400), ("Biển sâu", 4500), ("Vực thẳm", 7500));
        ice = EnsureSet("SeaZones_Ice", 7500, ("Vịnh Băng", 750), ("Biển Tuyết", 2500), ("Vực Giá", 5500));
    }

    [MenuItem("BienDao/Đưa vào scene/Vùng biển (khung lái thuyền)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        EnsureSets(out var beach, out var ice);

        var map = Object.FindAnyObjectByType<IslandMap>(FindObjectsInactive.Include);
        if (map == null) { EditorUtility.DisplayDialog("Không thấy World", "Scene đang mở không có World (IslandMap). Mở Beach.unity hoặc Ice.unity rồi chạy lại.", "OK"); return; }

        var sea = map.transform.Find("Sea");
        if (sea == null)
        {
            sea = new GameObject("Sea").transform;
            Undo.RegisterCreatedObjectUndo(sea.gameObject, "Vùng biển");
            sea.SetParent(map.transform, false);
        }
        var area = map.sea != null ? map.sea : sea.GetComponentInChildren<SeaArea>(true);
        bool made = area == null;
        if (made)
        {
            var go = new GameObject("SeaArea");
            Undo.RegisterCreatedObjectUndo(go, "Vùng biển");
            go.transform.SetParent(sea, false);
            area = go.AddComponent<SeaArea>();      // số mặc định = hình thang đang dùng
        }
        Undo.RecordObject(area, "Vùng biển");
        if (area.zones == null) area.zones = map.island == IslandId.Ice ? ice : beach;
        Undo.RecordObject(map, "Vùng biển");
        map.sea = area;

        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        EditorSceneManager.SaveScene(map.gameObject.scene);
        Selection.activeGameObject = area.gameObject;
        Debug.Log("[BienDao] Vùng biển " + map.island + ": " + (made ? "đã đặt " : "đã có ") + "World/Sea/SeaArea. Chọn nó để thấy viền + kéo tay cầm trong Scene view "
                  + "(nhấn F khi chuột ở Scene view để nhìn trọn). Tên + mép vùng: " + Dir + "/" + area.zones.name + ".asset.");
    }

    [MenuItem("BienDao/Dữ liệu/Mở vùng biển Đảo Dừa")]
    static void OpenBeach() => Ping(Dir + "/SeaZones_Beach.asset");

    [MenuItem("BienDao/Dữ liệu/Mở vùng biển Đảo Băng")]
    static void OpenIce() => Ping(Dir + "/SeaZones_Ice.asset");

    static void Ping(string path)
    {
        var a = AssetDatabase.LoadAssetAtPath<SeaZoneSet>(path);
        if (a == null) { EditorUtility.DisplayDialog("Chưa có", "Chạy BienDao/Đưa vào scene/Vùng biển (khung lái thuyền) trước.", "OK"); return; }
        Selection.activeObject = a;
        EditorGUIUtility.PingObject(a);
    }

    static SeaZoneSet EnsureSet(string file, int offset, params (string name, int meters)[] zones)
    {
        string path = Dir + "/" + file + ".asset";
        var s = AssetDatabase.LoadAssetAtPath<SeaZoneSet>(path);
        if (s != null) return s;
        s = ScriptableObject.CreateInstance<SeaZoneSet>();
        s.meterOffset = offset;
        s.zones = new SeaZoneSet.Zone[zones.Length];
        for (int i = 0; i < zones.Length; i++) s.zones[i] = new SeaZoneSet.Zone { name = zones[i].name, meters = zones[i].meters };
        AssetDatabase.CreateAsset(s, path);
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Đã tạo " + path);
        return s;
    }
}
