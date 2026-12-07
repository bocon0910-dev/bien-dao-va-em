using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// Menu BienDao/Dựng lại (đã chạy)/Đảo hải đăng vào scene: đặt hình đảo hải đăng thành object thật trong Hierarchy, dưới Offshore/LighthouseIsle
/// (ngoài khơi, dùng chung mọi đảo – xem SceneRoots): Ground, Tower, LaoKhai, Fire (FrameLoop), FireLight (Light2D + SineFlicker),
/// và LighthouseFar dưới Main Camera. Systems/Lighthouse chỉ giữ logic + ô tham chiếu tới các hình này.
/// Chỉ tạo vật còn thiếu (chạy lại an toàn, không đè chỉnh tay). Bản "dựng lại" xoá rồi tạo mới sau khi hỏi.
/// Vị trí / lớp vẽ lấy từ chính Lighthouse (static helper) nên hình trên màn hình y hệt bản code cũ.
/// Chỉ dời HÌNH: vùng va chạm / nói chuyện / bến vẫn nằm trong code Lighthouse.
static class LighthouseSceneBuilder
{
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat", UnlitPath = "Assets/Art/Materials/SpriteUnlit.mat";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Đảo hải đăng vào scene")]
    static void Build() => Run(false);

    [MenuItem("BienDao/Dựng lại (đã chạy)/Đảo hải đăng vào scene (dựng lại từ đầu)")]
    static void Rebuild() => Run(true);

    static void Run(bool rebuild)
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var sys = Object.FindAnyObjectByType<Lighthouse>(FindObjectsInactive.Include);
        if (sys == null) { EditorUtility.DisplayDialog("Thiếu hệ thống", "Scene chưa có object Lighthouse (Systems). Hãy dựng scene trước.", "OK"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        var art = OffshoreArtAsset.Isle;
        if (lit == null || unlit == null || art == null)
        { EditorUtility.DisplayDialog("Thiếu tài nguyên", "Cần SpriteLit.mat, SpriteUnlit.mat và Resources/Offshore/Lighthouse (OffshoreArtAsset đủ hình đảo).", "OK"); return; }
        if (rebuild && !EditorUtility.DisplayDialog("Dựng lại đảo hải đăng?", "Sẽ XOÁ các object Ground/Tower/LaoKhai/Fire/FireLight/LighthouseFar đã có rồi tạo mới (mất chỉnh tay). Tiếp tục?", "Dựng lại", "Huỷ"))
            return;

        var made = new List<string>();
        var so = new SerializedObject(sys);
        Undo.RegisterFullObjectHierarchyUndo(sys.gameObject, "Đảo hải đăng");
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        var isle = SceneRoots.Ensure(SceneRoots.LighthousePath);
        SceneRoots.MoveChildren(sys.transform, isle);        // bản cũ đặt hình dưới Systems/Lighthouse → chuyển sang đúng chỗ

        var ground = Sr(isle, "Ground", lit, BeachLayout.OrderSeaRock, art.isleGround, Lighthouse.GroundWorld, true, rebuild, made);
        var tower = Sr(isle, "Tower", lit, Lighthouse.TowerOrder, art.tower, Lighthouse.TowerWorld, true, rebuild, made);
        var khai = Sr(isle, "LaoKhai", lit, Lighthouse.KhaiOrder, art.khai[0], Lighthouse.KhaiWorld, true, rebuild, made);
        var fire = Sr(isle, "Fire", unlit, Lighthouse.FireOrder, art.campfire[0], Lighthouse.FireWorld, true, rebuild, made);
        if (fire.GetComponent<FrameLoop>() == null)
        {
            var loop = Undo.AddComponent<FrameLoop>(fire.gameObject);
            loop.frames = art.campfire; loop.fps = 8f; loop.pingPong = false;
        }
        var light = Light(isle, rebuild, art.fireCookie, made);

        SpriteRenderer far = null;
        if (cam == null) Debug.LogWarning("[BienDao] Không thấy Main Camera: bỏ qua LighthouseFar (chạy lại menu khi có camera).");
        else
        {
            far = Sr(cam.transform, "LighthouseFar", unlit, Lighthouse.FarIconOrder, art.lighthouseIcon[0], Vector3.zero, false, rebuild, made);
            far.transform.localPosition = new Vector3(0, 0, 10f);
        }

        // gán ô tham chiếu + khung hình vào hệ thống (chỉ ô còn trống, trừ khi dựng lại)
        so.Update();
        SetRef(so, "groundSr", ground, rebuild); SetRef(so, "towerSr", tower, rebuild); SetRef(so, "khaiSr", khai, rebuild);
        SetRef(so, "fireSr", fire, rebuild); SetRef(so, "fireLight", light, rebuild); SetRef(so, "farIcon", far, rebuild);
        SetFrames(so, "khaiFrames", art.khai, rebuild); SetFrames(so, "farFrames", art.lighthouseIcon, rebuild);
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(sys);
        EditorSceneManager.MarkSceneDirty(sys.gameObject.scene);
        EditorSceneManager.SaveScene(sys.gameObject.scene);
        Selection.activeGameObject = sys.gameObject;
        Debug.Log("[BienDao] Đảo hải đăng vào scene: " + (made.Count == 0 ? "không có gì thiếu." : "đã tạo " + string.Join(", ", made) + ".")
                  + " Lưu ý: dời object chỉ dời hình, không dời vùng đi bộ / nói chuyện.");
    }

    static SpriteRenderer Sr(Transform parent, string name, Material mat, int order, Sprite sprite, Vector3 worldPos, bool world, bool rebuild, List<string> made)
    {
        var t = parent.Find(name);
        if (t != null && rebuild) { Undo.DestroyObjectImmediate(t.gameObject); t = null; }
        if (t != null)
        {
            var ex = t.GetComponent<SpriteRenderer>();
            if (ex != null) return ex;
            return Undo.AddComponent<SpriteRenderer>(t.gameObject);
        }
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        if (world) go.transform.position = worldPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat; sr.sortingOrder = order; sr.sprite = sprite;
        sr.enabled = world;          // biểu tượng chỉ hướng: tắt sẵn, code bật khi cần
        made.Add(name);
        return sr;
    }

    static Light2D Light(Transform parent, bool rebuild, Sprite cookie, List<string> made)
    {
        var t = parent.Find("FireLight");
        if (t != null && rebuild) { Undo.DestroyObjectImmediate(t.gameObject); t = null; }
        if (t != null) return t.GetComponent<Light2D>();
        var go = new GameObject("FireLight");
        Undo.RegisterCreatedObjectUndo(go, "FireLight");
        go.transform.SetParent(parent, false);
        go.transform.position = Lighthouse.FireLightWorld;
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Sprite;
        l.lightCookieSprite = cookie;
        l.color = Lighthouse.FireLightColor;
        l.intensity = Lighthouse.FireLightIntensity;
        go.AddComponent<SineFlicker>();          // mặc định = 0,8 + 0,15 sin(13t) + 0,08 sin(31t)
        made.Add("FireLight");
        return l;
    }

    static void SetRef(SerializedObject so, string field, Object value, bool force)
    {
        var p = so.FindProperty(field);
        if (p == null || value == null) return;
        if (force || p.objectReferenceValue == null) p.objectReferenceValue = value;
    }

    static void SetFrames(SerializedObject so, string field, Sprite[] frames, bool force)
    {
        var p = so.FindProperty(field);
        if (p == null) return;
        if (!force && p.arraySize > 0) return;
        p.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }
}
