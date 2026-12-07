using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// Menu BienDao/Đưa vào scene/Đèn cửa thủy cung: chỉ thêm đèn cửa (World/Aquarium/AquariumLight) nếu còn thiếu
/// rồi gán vào ô doorLight của AquariumSite – khỏi dựng lại cả thủy cung. Chạy lại an toàn, không đè chỉnh tay.
/// Vị trí / màu / cường độ lấy từ AquariumSite (đèn tắt sẵn, code bật khi đã xây) nên màn hình y hệt bản code cũ.
static class AquariumLightSceneBuilder
{
    const string CookiePath = "Assets/Art/Lights/LightCookie40.png";
    const string LightName = "AquariumLight";

    [MenuItem("BienDao/Đưa vào scene/Đèn cửa thủy cung")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var site = Object.FindAnyObjectByType<AquariumSite>(FindObjectsInactive.Include);
        if (site == null) { EditorUtility.DisplayDialog("Thiếu hệ thống", "Scene chưa có AquariumSite (Systems). Hãy dựng thủy cung trước.", "OK"); return; }
        var home = SceneRoots.Ensure(SceneRoots.AquariumPath);
        bool existed = home.Find(LightName) != null;
        var cookie = AquariumArtAsset.Instance != null ? AquariumArtAsset.Instance.doorLightCookie : null;
        var l = EnsureDoorLight(home, cookie);
        var so = new SerializedObject(site);
        var p = so.FindProperty("doorLight");
        if (p.objectReferenceValue == null) p.objectReferenceValue = l;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(site);
        EditorSceneManager.MarkSceneDirty(site.gameObject.scene);
        EditorSceneManager.SaveScene(site.gameObject.scene);
        Debug.Log("[BienDao] Đèn cửa thủy cung: " + (existed ? "đã có sẵn, chỉ gán ô doorLight." : "đã tạo " + SceneRoots.AquariumPath + "/" + LightName + " và gán vào AquariumSite."));
    }

    /// Lấy (hoặc tạo) đèn cửa dưới `home`. Cookie: ưu tiên tài nguyên thủy cung, rồi PNG có sẵn – không vẽ bằng code.
    public static Light2D EnsureDoorLight(Transform home, Sprite cookie)
    {
        var t = home.Find(LightName);
        if (t != null)
        {
            var ex = t.GetComponent<Light2D>();
            if (ex != null) return ex;
            return Undo.AddComponent<Light2D>(t.gameObject);
        }
        if (cookie == null) cookie = AssetDatabase.LoadAssetAtPath<Sprite>(CookiePath);
        if (cookie == null) Debug.LogWarning("[BienDao] Đèn cửa thủy cung: thiếu " + CookiePath + " – đèn tạo ra chưa có cookie.");
        var go = new GameObject(LightName);
        Undo.RegisterCreatedObjectUndo(go, LightName);
        go.transform.SetParent(home, false);
        go.transform.position = BeachLayout.ToWorld(AquariumSite.Base + AquariumSite.DoorLightOffset);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Sprite;
        l.lightCookieSprite = cookie;
        l.color = AquariumSite.DoorLightColor;
        l.intensity = 0f;           // chỉ bật khi đã xây (AquariumSite.Refresh)
        return l;
    }
}
