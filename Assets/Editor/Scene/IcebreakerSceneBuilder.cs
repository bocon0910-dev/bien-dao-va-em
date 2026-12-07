using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;
using Beach.UI;

/// Menu BienDao/Đưa vào scene/Tàu phá băng ở bến: đặt tàu neo cạnh bến thành object thật dưới World/Icebreaker
/// (các lát thân + lát đèn + 2 đèn; gốc giữ IcebreakerRig). FerryUI chỉ điều khiển nhấp nhô / khung hình.
/// Giá trị lấy từ FerryUI (ShipPos, màu đèn...) nên hình trên màn hình y hệt bản dựng bằng code (Đảo Dừa).
/// Chỉ tạo vật còn thiếu, chạy lại an toàn. Đảo Băng xoá cả World nên khi đó FerryUI tự dựng lại bằng code.
static class IcebreakerSceneBuilder
{
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat", UnlitPath = "Assets/Art/Materials/SpriteUnlit.mat";
    const string LampCookiePath = "Assets/Art/Lights/LightCookie26.png", DeckCookiePath = "Assets/Art/Lights/LightCookie40.png";
    const string RootPath = "World/Icebreaker";

    [MenuItem("BienDao/Đưa vào scene/Tàu phá băng ở bến")]
    internal static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var ui = Object.FindAnyObjectByType<FerryUI>(FindObjectsInactive.Include);
        if (ui == null) { EditorUtility.DisplayDialog("Thiếu hệ thống", "Scene chưa có FerryUI. Hãy dựng scene trước.", "OK"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        if (lit == null || unlit == null) { EditorUtility.DisplayDialog("Thiếu tài nguyên", "Cần SpriteLit.mat và SpriteUnlit.mat.", "OK"); return; }
        if (Islands.IsIce) Debug.LogWarning("[BienDao] Đang ở Đảo Băng: vị trí tàu lấy theo FerryUI.ShipPos (không đổi theo đảo).");

        var ship = ShipArtAsset.Load(FerryUI.ShipType, FerryUI.ShipDir).slices[FerryUI.ShipDir];
        var root = SceneRoots.Ensure(RootPath);
        var rig = root.GetComponent<IcebreakerRig>() ?? Undo.AddComponent<IcebreakerRig>(root.gameObject);
        var view = FerryView.Instance != null ? FerryView.Instance : Object.FindAnyObjectByType<FerryView>(FindObjectsInactive.Include);
        var lampCookie = view != null && view.lampCookie != null ? view.lampCookie : AssetDatabase.LoadAssetAtPath<Sprite>(LampCookiePath);
        var deckCookie = view != null && view.deckCookie != null ? view.deckCookie : AssetDatabase.LoadAssetAtPath<Sprite>(DeckCookiePath);
        if (lampCookie == null || deckCookie == null) Debug.LogWarning("[BienDao] Tàu phá băng: thiếu cookie đèn (LightCookie26/40.png) – đèn tạo ra chưa có cookie.");

        var made = 0;
        var slices = new SpriteRenderer[ship.n];
        var glows = new SpriteRenderer[ship.n];
        for (int i = 0; i < ship.n; i++)
        {
            int order = BeachLayout.Order(FerryUI.ShipPos.y + ship.y[i]);
            Vector3 pos = BeachLayout.ToWorld(new Vector2(FerryUI.ShipPos.x, FerryUI.ShipPos.y + ship.y[i]));
            slices[i] = Sr(root, "IcebreakerSlice" + i, lit, order, ship.hull[0, i], pos, ref made);
            pos.z -= 0.00003f;
            glows[i] = Sr(root, "IcebreakerGlow" + i, unlit, order, ship.glow[1, i], pos, ref made);
        }
        var lamp = Light(root, "IcebreakerLampLight", FerryUI.LampLightOffset, lampCookie, FerryUI.LampColor, FerryUI.LampIntensity, ref made);
        var deck = Light(root, "IcebreakerDeckLight", FerryUI.DeckLightOffset, deckCookie, FerryUI.DeckColor, FerryUI.DeckIntensity, ref made);

        var rs = new SerializedObject(rig);
        Arr(rs.FindProperty("slices"), slices); Arr(rs.FindProperty("glows"), glows);
        Ref(rs.FindProperty("lamp"), lamp); Ref(rs.FindProperty("deck"), deck);
        rs.ApplyModifiedProperties();
        var us = new SerializedObject(ui);
        Ref(us.FindProperty("icebreaker"), rig);
        us.ApplyModifiedProperties();

        EditorUtility.SetDirty(rig); EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        EditorSceneManager.SaveScene(ui.gameObject.scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[BienDao] Tàu phá băng ở bến: " + (made == 0 ? "không có gì thiếu" : "đã tạo " + made + " object") + " dưới " + RootPath + " và gán vào FerryUI.icebreaker.");
    }

    static SpriteRenderer Sr(Transform parent, string name, Material mat, int order, Sprite sprite, Vector3 pos, ref int made)
    {
        var t = parent.Find(name);
        if (t != null) return t.GetComponent<SpriteRenderer>() ?? Undo.AddComponent<SpriteRenderer>(t.gameObject);
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = mat; sr.sortingOrder = order; sr.sprite = sprite;
        made++;
        return sr;
    }

    static Light2D Light(Transform parent, string name, Vector2 offset, Sprite cookie, Color col, float intensity, ref int made)
    {
        var t = parent.Find(name);
        if (t != null) return t.GetComponent<Light2D>() ?? Undo.AddComponent<Light2D>(t.gameObject);
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.transform.position = BeachLayout.ToWorld(FerryUI.ShipPos + offset);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Sprite;
        l.lightCookieSprite = cookie; l.color = col; l.intensity = intensity;
        made++;
        return l;
    }

    static void Ref(SerializedProperty p, Object v) { if (p != null && v != null && p.objectReferenceValue == null) p.objectReferenceValue = v; }

    // chỉ điền mảng khi còn trống / thiếu ô (không đè chỉnh tay)
    static void Arr(SerializedProperty p, Object[] v)
    {
        bool ok = p.arraySize == v.Length;
        for (int i = 0; ok && i < v.Length; i++) ok = p.GetArrayElementAtIndex(i).objectReferenceValue != null;
        if (ok) return;
        p.arraySize = v.Length;
        for (int i = 0; i < v.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = v[i];
    }
}
