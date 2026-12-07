using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Menu BienDao/Đưa vào scene/Bộ xương Mosa: đặt các mảnh bộ xương Mosasaurus (kỳ quan Đảo Dừa) thành object thật
/// dưới World/MosaSkeleton – mỗi mảnh là một instance của prefab Assets/Prefabs/Sea/MosaBone (sửa prefab = sửa mọi mảnh),
/// hình + vị trí lấy từ OffshoreArtAsset (Resources/Offshore/Wonders). Gán gốc vào SeaWonders → lúc chạy không dựng gì nữa.
/// Bộ xương chỉ để ngắm (không va chạm) nên kéo / xoá / thêm mảnh thoải mái.
/// AN TOÀN KHI CHẠY LẠI: đã có mảnh thì không đụng tới (muốn dựng lại: xoá World/MosaSkeleton rồi chạy lại).
/// </summary>
static class SkeletonSceneBuilder
{
    const string Path = "World/MosaSkeleton";
    const string BonePrefab = "Assets/Prefabs/Sea/MosaBone.prefab";
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat";

    [MenuItem("BienDao/Đưa vào scene/Bộ xương Mosa")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var sys = Object.FindAnyObjectByType<SeaWonders>(FindObjectsInactive.Include);
        if (sys == null) { EditorUtility.DisplayDialog("Thiếu hệ thống", "Scene chưa có Systems/SeaWonders.", "OK"); return; }
        var art = OffshoreArtAsset.Wonders;
        if (art == null || art.boneTiles == null || art.boneTiles.Length == 0)
        { EditorUtility.DisplayDialog("Thiếu hình", "Chưa có hình bộ xương – chạy BienDao/Dựng lại (đã chạy)/Xuất hình ngoài khơi (kỳ quan, hải đăng) trước.", "OK"); return; }
        var prefab = AssetDatabase.LoadAssetAtPath<SpriteRenderer>(BonePrefab);
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);

        var root = SceneRoots.Ensure(Path);
        int made = 0;
        if (root.childCount == 0)
        {
            for (int i = 0; i < art.boneTiles.Length; i++)
            {
                SpriteRenderer sr;
                if (prefab != null) sr = ((GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, root)).GetComponent<SpriteRenderer>();
                else
                {
                    sr = new GameObject().AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(root, false);
                    sr.sharedMaterial = lit;
                    sr.sortingOrder = BeachLayout.OrderSeaRock;
                }
                Undo.RegisterCreatedObjectUndo(sr.gameObject, "Bộ xương");
                sr.name = "Bone" + i.ToString("00");
                sr.sprite = art.boneTiles[i];
                sr.enabled = true;
                sr.transform.position = BeachLayout.ToWorld(art.bonePos[i].x, art.bonePos[i].y);
                made++;
            }
        }

        var so = new SerializedObject(sys);
        var p = so.FindProperty("skeleton");
        if (p.objectReferenceValue == null) { p.objectReferenceValue = root; so.ApplyModifiedProperties(); }

        var scene = sys.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeTransform = root;
        Debug.Log("[BienDao] Bộ xương Mosa: " + (made > 0 ? "đã đặt " + made + " mảnh vào " + Path : "đã có sẵn trong " + Path + ", không đổi gì")
                  + ". Bấm F trong Scene view để bay tới.");
    }
}
