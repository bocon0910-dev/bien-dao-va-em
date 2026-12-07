using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Menu BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển: tạo prefab cho những vật SINH RA LÚC CHƠI ngoài khơi
/// (Assets/Prefabs/Sea/*.prefab) rồi kéo sẵn vào ô tương ứng của hệ thống trong scene.
///
///  • "Tạo (giữ prefab đã chỉnh)": prefab nào đã có thì GIỮ NGUYÊN, chỉ tạo cái còn thiếu và gán lại vào scene.
///    → chỉnh tay trong prefab (đổi vật liệu, thứ tự vẽ, thêm lao găm…) không bao giờ bị mất. Đây là lệnh dùng hằng ngày.
///  • "Tạo lại từ đầu (ghi đè)": xoá chỉnh tay, dựng lại theo mặc định – chỉ dùng khi muốn làm lại.
///
/// Muốn thêm một loại vật mới: viết một hàm Build…(force) theo mẫu BuildShark rồi gọi trong Run().
/// </summary>
static partial class SeaPrefabBuilder
{
    const string Dir = "Assets/Prefabs/Sea";
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat";
    const string UnlitPath = "Assets/Art/Materials/SpriteUnlit.mat";

    static Material lit, unlit;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển/Tạo (giữ prefab đã chỉnh)")]
    static void BuildKeep() => Run(false);

    [MenuItem("BienDao/Dựng lại (đã chạy)/Prefab vật ngoài biển/Tạo lại từ đầu (ghi đè)")]
    static void BuildForce()
    {
        if (EditorUtility.DisplayDialog("Ghi đè prefab?",
                "Mọi chỉnh tay trong các prefab ở " + Dir + " sẽ mất và dựng lại theo mặc định.", "Ghi đè", "Huỷ"))
            Run(true);
    }

    static void Run(bool force)
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        if (lit == null || unlit == null)
        { EditorUtility.DisplayDialog("Thiếu vật liệu", "Không thấy " + LitPath + " / " + UnlitPath + ".", "OK"); return; }
        EnsureFolder(Dir);

        var made = new List<string>();
        var sharks = Object.FindAnyObjectByType<Sharks>(FindObjectsInactive.Include);
        BuildShark(force, sharks, made);
        BuildHarpoonTow(force, made);       // SeaPrefabBuilder.HarpoonTow.cs
        BuildWonders(force, made);          // SeaPrefabBuilder.Wonders.cs  (kỳ quan, phao, băng trôi)
        BuildBoat(force, made);             // SeaPrefabBuilder.Boat.cs

        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BienDao] Prefab ngoài biển: " + (made.Count > 0 ? "tạo mới " + string.Join(", ", made) : "không có gì mới (giữ bản đã chỉnh)")
                  + ". Đã gán vào hệ thống trong scene.");
    }

    // =====================================================================
    //  CÁ MẬP / THÚ SĂN
    // =====================================================================
    static void BuildShark(bool force, Sharks system, List<string> made)
    {
        var common = PredatorArtAsset.Common;
        var kind0 = PredatorArtAsset.Kind(0);

        var rig = Prefab<SharkRig>(Dir + "/Shark.prefab", force, made, root =>
        {
            var r = root.AddComponent<SharkRig>();
            // hình đặt sẵn chỉ để NHÌN THẤY khi mở prefab – lúc chơi Sharks thay hình theo loài / khung
            Sprite swim = kind0 != null ? kind0.Swim()[1, 0] : null;
            Sprite surf = kind0 != null ? kind0.Surf()[1, 0] : null;
            r.shadow = Part(root, "Shadow", lit, BeachLayout.OrderWaterFx + 2, swim);
            r.fin = Part(root, "Fin", lit, 0, surf);
            r.lunge = Part(root, "Lunge", lit, 0, kind0 != null && kind0.bite != null && kind0.bite.Length > 0 ? kind0.bite[0] : null);
            r.hp = Part(root, "Hp", unlit, 2490, common != null && common.hpBar != null ? common.hpBar[10] : null);
            r.extra = Part(root, "Extra", lit, 0, null);
            r.stuck = new SpriteRenderer[6];
            for (int i = 0; i < r.stuck.Length; i++)
                r.stuck[i] = Part(root, "Harpoon" + i, lit, 0, common != null && common.harpoonStuck != null ? common.harpoonStuck[i % 2] : null);
        });

        var arrow = Prefab<SpriteRenderer>(Dir + "/SharkArrow.prefab", force, made, root =>
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = unlit;
            sr.sortingOrder = 3152;
            sr.sprite = common != null && common.arrows != null ? common.arrows[0] : null;
            sr.enabled = false;
        });

        Assign(system, "sharkPrefab", rig);
        Assign(system, "arrowPrefab", arrow);
    }

    // mỗi nhóm vật viết trong file riêng (partial) – chưa có file thì lệnh gọi tự bỏ qua
    static partial void BuildHarpoonTow(bool force, List<string> made);
    static partial void BuildWonders(bool force, List<string> made);
    static partial void BuildBoat(bool force, List<string> made);

    // =====================================================================
    //  CÔNG CỤ CHUNG
    // =====================================================================
    /// Tạo prefab ở path bằng hàm fill (gốc rỗng → fill thêm component/con). Đã có và !force → giữ nguyên.
    static T Prefab<T>(string path, bool force, List<string> made, System.Action<GameObject> fill) where T : Component
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null && !force) return existing.GetComponent<T>();
        var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
        try
        {
            fill(root);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            made.Add(saved.name);
            return saved.GetComponent<T>();
        }
        finally { Object.DestroyImmediate(root); }
    }

    /// Một lớp hình con. visible = bật sẵn (lớp hiện ngay khi vật xuất hiện), còn lại tắt chờ hệ thống bật.
    static SpriteRenderer Part(GameObject root, string name, Material m, int order, Sprite preview, bool visible = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = m;
        sr.sortingOrder = order;
        sr.sprite = preview;
        sr.enabled = visible;
        return sr;
    }

    static void Assign(Object system, string field, Object value)
    {
        if (system == null) { Debug.LogWarning("[BienDao] Chưa có hệ thống trong scene để gán " + field + " – chạy BienDao/Dựng lại (đã chạy)/Đặt các hệ thống vào scene."); return; }
        var so = new SerializedObject(system);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError("[BienDao] " + system.GetType().Name + " không có ô " + field); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        EnsureFolder(path.Substring(0, i));
        AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
    }
}
