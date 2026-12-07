using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Quy ước gốc Hierarchy của scene (mọi builder dùng chung để đặt đúng chỗ):
///  • World     – bản đồ RIÊNG của đảo đang đứng (cát, dừa, bến, lều, thủy cung…). Đảo Băng bỏ cả gốc này.
///  • Offshore  – vật ngoài khơi DÙNG CHUNG mọi đảo (đảo hải đăng…). Không bị bỏ khi đổi đảo.
///  • Systems   – chỉ LOGIC (component hệ thống), không chứa hình.
///  • UI / Main Camera – giao diện và thứ bám theo camera.
/// Hình nằm ở World/Offshore, hệ thống trong Systems giữ tham chiếu tới chúng qua ô Inspector
/// (vị trí đều là toạ độ thế giới nên đổi cha không đổi gì trong game).
/// </summary>
static class SceneRoots
{
    public const string AquariumPath = "World/Aquarium";
    public const string LighthousePath = "Offshore/LighthouseIsle";

    /// Lấy (hoặc tạo, đặt ở gốc toạ độ) đường dẫn gốc dạng "A/B". Có Undo.
    public static Transform Ensure(string path)
    {
        Transform parent = null;
        foreach (var name in path.Split('/'))
        {
            Transform t = parent != null ? parent.Find(name) : FindRoot(name);
            if (t == null)
            {
                var go = new GameObject(name);
                Undo.RegisterCreatedObjectUndo(go, name);
                if (parent != null) go.transform.SetParent(parent, false);
                t = go.transform;
            }
            parent = t;
        }
        return parent;
    }

    static Transform FindRoot(string name)
    {
        foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == name) return go.transform;
        return null;
    }

    /// Chuyển các con của `from` sang `to`, giữ nguyên vị trí thế giới. Trả về số object đã chuyển.
    public static int MoveChildren(Transform from, Transform to)
    {
        if (from == null || from == to) return 0;
        int n = 0;
        for (int i = from.childCount - 1; i >= 0; i--)
        {
            var c = from.GetChild(i);
            Undo.SetTransformParent(c, to, true, "Sắp xếp Hierarchy");
            c.SetAsFirstSibling();               // đi ngược nên đặt lên đầu để giữ thứ tự cũ
            n++;
        }
        return n;
    }

    /// Gộp các nhóm anh em CÙNG TÊN (bản cũ MapBuild.Group mỗi lần chạy lại tạo thêm nhóm mới): chuyển con của nhóm sau
    /// vào nhóm đầu (gộp tiếp đệ quy), rồi xoá nhóm rỗng. Chỉ gộp object "nhóm" (chỉ có Transform), không đụng vật thật.
    static int MergeDuplicates(Transform parent)
    {
        int merged = 0;
        var first = new System.Collections.Generic.Dictionary<string, Transform>();
        var touched = new System.Collections.Generic.HashSet<Transform>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var c = parent.GetChild(i);
            if (c.GetComponents<Component>().Length != 1) continue;          // có component khác ngoài Transform → không phải nhóm
            if (!first.TryGetValue(c.name, out var keep)) { first[c.name] = c; continue; }
            MoveChildrenAppend(c, keep);
            Undo.DestroyObjectImmediate(c.gameObject);
            touched.Add(keep);
            merged++; i--;
        }
        // chỉ gộp tiếp BÊN TRONG nhóm vừa gộp (vd. Sea → Rocks); nhóm khác giữ nguyên dù có con trùng tên (vd. 2 cụm đèn lồng)
        foreach (var t in touched) merged += MergeDuplicates(t);
        return merged;
    }

    static void MoveChildrenAppend(Transform from, Transform to)
    {
        while (from.childCount > 0) Undo.SetTransformParent(from.GetChild(0), to, true, "Gộp nhóm");
    }

    /// Menu dọn scene hiện có theo quy ước trên (không dựng lại gì, không đổi thông số đã chỉnh).
    [MenuItem("BienDao/Công cụ/Sắp xếp Hierarchy (World / Offshore / Systems)")]
    static void Tidy()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        int moved = 0;
        var site = Object.FindAnyObjectByType<AquariumSite>(FindObjectsInactive.Include);
        if (site != null && site.transform.childCount > 0) moved += MoveChildren(site.transform, Ensure(AquariumPath));
        var isle = Object.FindAnyObjectByType<Lighthouse>(FindObjectsInactive.Include);
        if (isle != null && isle.transform.childCount > 0) moved += MoveChildren(isle.transform, Ensure(LighthousePath));
        var world = FindRoot("World");
        int merged = world != null ? MergeDuplicates(world) : 0;
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (merged > 0) Debug.Log("[BienDao] Sắp xếp Hierarchy: đã gộp " + merged + " nhóm trùng tên trong World (vd. 3 cái \"Sea\").");
        Debug.Log("[BienDao] Sắp xếp Hierarchy: " + (moved > 0
            ? "đã chuyển " + moved + " object hình sang " + AquariumPath + " và " + LighthousePath + " (tham chiếu trong Systems giữ nguyên)."
            : "đã đúng chỗ, không đổi gì."));
    }
}
