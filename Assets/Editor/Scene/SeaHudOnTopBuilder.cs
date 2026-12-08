using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Menu BienDao/Đưa vào scene/Màn tối (SeaHud) lên trên cùng UI.
/// Lỗi: trong scene, các nút/panel bị gỡ khỏi prefab UI rồi thêm lại (AlbumButton, Inventory, Album, Shop...) nằm SAU SeaHud
/// trong View, nên khi tàu/phà chuyển đảo, màn tối (SeaHud/ScreenFade) bị các nút đó vẽ đè lên.
/// Menu này đặt SeaHud làm con CUỐI của View (vẽ trên cùng) – chạy ở Beach.unity và Ice.unity. Chạy lại an toàn.
static class SeaHudOnTopBuilder
{
    [MenuItem("BienDao/Đưa vào scene/Màn tối (SeaHud) lên trên cùng UI")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var view = Object.FindAnyObjectByType<Beach.UI.SeaHudView>(FindObjectsInactive.Include);
        if (view == null) { EditorUtility.DisplayDialog("Thiếu SeaHud", "Không thấy SeaHudView trong scene (UI/View/SeaHud).", "OK"); return; }
        var t = view.transform;
        var parent = t.parent;
        if (parent == null) return;
        if (t.GetSiblingIndex() == parent.childCount - 1) { Debug.Log("[BienDao] SeaHud đã ở trên cùng UI."); return; }
        Undo.SetTransformParent(t, parent, "SeaHud lên trên cùng");
        t.SetAsLastSibling();
        EditorUtility.SetDirty(parent);
        var scene = t.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BienDao] Đã đặt " + parent.name + "/" + t.name + " làm con cuối (vẽ trên cùng). Đã lưu " + scene.name + ".");
    }
}
