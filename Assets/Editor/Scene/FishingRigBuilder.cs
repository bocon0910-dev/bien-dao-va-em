using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;
using Beach.Fishing;

/// Menu BienDao/Đưa vào scene/Bộ câu cá: tạo các object hình của bộ câu cá (phao, cá, dây, vòng kéo, gợn chạm, lấp lánh, đèn...)
/// thành object thật: phần ở thế giới dưới World/FishingRig, phần bám camera dưới Main Camera/FishingHud.
/// Gán vào ô `rig` của FishingController (Systems). Chạy lại an toàn: chỉ thêm phần thiếu, không đè chỉnh tay.
/// Lưu ý: Đảo Băng xoá cả World → khi đó FishingController tự dựng bằng code (fallback).
/// Renderer đều TẮT sẵn như bản code cũ (controller bật khi cần); sprite xem trước chỉ để thấy trong Editor.
static class FishingRigBuilder
{
    const string LitPath = "Assets/Art/Materials/SpriteLit.mat", UnlitPath = "Assets/Art/Materials/SpriteUnlit.mat";
    const string RigPath = "World/FishingRig", HudName = "FishingHud";
    const int OrderUI = 2500, SparkleCount = 14, TapCount = 6;
    const float HudZ = 10f;        // z con của camera, y như code cũ đặt lúc chạy

    [MenuItem("BienDao/Đưa vào scene/Bộ câu cá")]
    internal static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var ctrl = Object.FindAnyObjectByType<FishingController>(FindObjectsInactive.Include);
        if (ctrl == null) { EditorUtility.DisplayDialog("Thiếu hệ thống", "Scene chưa có FishingController. Hãy dựng scene trước.", "OK"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>(LitPath);
        var unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
        if (lit == null || unlit == null) { EditorUtility.DisplayDialog("Thiếu tài nguyên", "Cần SpriteLit.mat và SpriteUnlit.mat trong Assets/Art/Materials.", "OK"); return; }
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null) { EditorUtility.DisplayDialog("Thiếu camera", "Scene chưa có Main Camera.", "OK"); return; }

        var art = FishingArtAsset.Get;      // có thể null: khi đó chỉ không có sprite xem trước
        var made = new System.Collections.Generic.List<string>();
        int bobberOrder = BeachLayout.OrderBobber;

        var root = SceneRoots.Ensure(RigPath);
        var rig = root.GetComponent<FishingRig>();
        if (rig == null) { rig = Undo.AddComponent<FishingRig>(root.gameObject); made.Add("FishingRig"); }
        var hud = cam.transform.Find(HudName);
        if (hud == null)
        {
            var g = new GameObject(HudName);
            Undo.RegisterCreatedObjectUndo(g, HudName);
            g.transform.SetParent(cam.transform, false);
            hud = g.transform; made.Add(HudName);
        }

        Undo.RecordObject(rig, "Bộ câu cá");
        rig.badge = Sr(rig.badge, root, "RodBadge", unlit, OrderUI, art != null ? art.rodBadge : null, made);
        rig.bubble = Sr(rig.bubble, root, "Bubble", unlit, OrderUI + 1, art != null ? art.alert : null, made);
        rig.floatText = Sr(rig.floatText, root, "FloatText", unlit, OrderUI + 2, null, made);
        rig.bobber = Sr(rig.bobber, root, "Bobber", lit, bobberOrder, art != null ? art.bobber : null, made);
        rig.bobberGlow = Sr(rig.bobberGlow, root, "BobberGlow", unlit, bobberOrder + 1, art != null ? art.bobberGlow : null, made);
        rig.fishShadow = Sr(rig.fishShadow, root, "FishShadow", lit, bobberOrder - 1, null, made);
        rig.caughtFish = Sr(rig.caughtFish, root, "CaughtFish", lit, 0, null, made);
        rig.caughtFishGlow = Sr(rig.caughtFishGlow, root, "CaughtFishGlow", unlit, 0, null, made);
        rig.rodAndLine = Sr(rig.rodAndLine, root, "RodAndLine", lit, 0, null, made);      // sprite = texture động, gán lúc chạy
        rig.fightArc = Sr(rig.fightArc, root, "FightArc", unlit, OrderUI, null, made);     // như trên
        rig.fightMood = Sr(rig.fightMood, root, "FightMood", unlit, OrderUI,
                           art != null && art.moodAngry != null && art.moodAngry.Length > 0 ? art.moodAngry[0] : null, made);

        rig.sparkles = Arr(rig.sparkles, SparkleCount, i => Sr(null, root, "Sparkle " + (i + 1), unlit, 0,
                           art != null && art.sparkle != null && art.sparkle.Length > 0 ? art.sparkle[0] : null, made));

        rig.bobberLight = Lit(rig.bobberLight, root, "BobberLight", art != null ? art.bobberLightCookie : null, new Color(1f, 0.3f, 0.3f), made);
        rig.catchSpotlight = Lit(rig.catchSpotlight, root, "CatchSpotlight", art != null ? art.showLightCookie : null, new Color(1f, 0.94f, 0.82f), made);

        // bám camera: localPosition do code đặt mỗi khung, ở đây chỉ để z = 10 như bản cũ
        rig.tapHint = Hud(rig.tapHint, hud, "TapHint", unlit, 3150, null, made);
        rig.tapRipples = Arr(rig.tapRipples, TapCount, i => Hud(null, hud, "TapRipple " + (i + 1), unlit, 3160,
                             art != null && art.tapRipple != null && art.tapRipple.Length > 0 ? art.tapRipple[0] : null, made));
        rig.catchCard = Hud(rig.catchCard, hud, "CatchCard", unlit, 3200, null, made);

        var so = new SerializedObject(ctrl);
        var p = so.FindProperty("rig");
        if (p != null && p.objectReferenceValue == null) { p.objectReferenceValue = rig; so.ApplyModifiedProperties(); made.Add("gán FishingController.rig"); }

        EditorUtility.SetDirty(rig);
        EditorUtility.SetDirty(ctrl);
        var scene = ctrl.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[BienDao] Bộ câu cá: " + (made.Count == 0 ? "không có gì thiếu." : "đã tạo " + string.Join(", ", made))
                  + " (hình ở " + RigPath + ", phần bám camera ở Main Camera/" + HudName + ").");
    }

    // ---- helper ----

    static SpriteRenderer Sr(SpriteRenderer have, Transform parent, string name, Material mat, int order, Sprite preview, System.Collections.Generic.List<string> made)
    {
        if (have != null) return have;
        var t = parent.Find(name);
        GameObject go;
        if (t != null) go = t.gameObject;
        else
        {
            go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, name);
            go.transform.SetParent(parent, false);
            made.Add(name);
        }
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null)
        {
            sr = Undo.AddComponent<SpriteRenderer>(go);
            sr.sharedMaterial = mat; sr.sortingOrder = order; sr.sprite = preview;
            sr.enabled = false;
        }
        return sr;
    }

    static SpriteRenderer Hud(SpriteRenderer have, Transform hud, string name, Material mat, int order, Sprite preview, System.Collections.Generic.List<string> made)
    {
        bool isNew = have == null && hud.Find(name) == null;
        var sr = Sr(have, hud, name, mat, order, preview, made);
        if (isNew) sr.transform.localPosition = new Vector3(0, 0, HudZ);
        return sr;
    }

    static Light2D Lit(Light2D have, Transform parent, string name, Sprite cookie, Color c, System.Collections.Generic.List<string> made)
    {
        if (have != null) return have;
        var t = parent.Find(name);
        if (t != null && t.GetComponent<Light2D>() != null) return t.GetComponent<Light2D>();
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        var l = Undo.AddComponent<Light2D>(go);
        l.lightType = Light2D.LightType.Sprite;
        l.lightCookieSprite = cookie;
        l.color = c;
        l.intensity = 0f;       // controller bật dần khi cần; không tắt component để Light2D giữ mesh
        made.Add(name);
        return l;
    }

    /// Mảng đủ n phần tử: ô nào trống thì tạo thêm (không đè ô đã có).
    static SpriteRenderer[] Arr(SpriteRenderer[] have, int n, System.Func<int, SpriteRenderer> make)
    {
        var r = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
            r[i] = have != null && i < have.Length && have[i] != null ? have[i] : make(i);
        return r;
    }
}
