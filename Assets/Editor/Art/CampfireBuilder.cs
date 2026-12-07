using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// Menu BienDao/Đưa vào scene/Lửa trại (PNG + Animator + hạt) – dùng cho MỌI đảo (chạy trong scene đang mở):
///  - Ngọn lửa: tấm PNG 8 khung Assets/Art/CoconutIsland/Campfire/CampfireFlame.png (sửa tay bằng Aseprite / Photoshop,
///    lưu đè là game đổi theo) + Animation Clip "Campfire_Flame" + Animator "Campfire.controller".
///  - Tàn lửa: Particle System (đốm 1 px, đổi màu theo tuổi). Khói: Particle System chạy 8 khung CampfireSmoke.png.
///  - Ánh lửa: Light2D của bản đồ (IslandMap → Fire Light) + FireFlicker.
/// Không vẽ gì bằng code: chỉ đặt object dùng các file có sẵn. Mọi thông số chỉnh trong Inspector.
/// Lửa trại kiểu cũ (component CampfireFx – mô phỏng bằng code) được chuyển sang kiểu này.
static class CampfireBuilder
{
    const string Dir = "Assets/Art/CoconutIsland/Campfire";
    const string AnimDir = "Assets/Animations/Campfire";
    const float FlameFps = 10f;
    const int SmokeCell = 9;
    const float PPU = 16f;

    [MenuItem("BienDao/Đưa vào scene/Lửa trại (PNG + Animator + hạt)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null) { EditorUtility.DisplayDialog("Chưa có bản đồ", "Scene đang mở chưa có World (IslandMap).", "OK"); return; }
        GameObject fire = null;
        var old = Object.FindAnyObjectByType<CampfireFx>(FindObjectsInactive.Include);
        if (old != null) fire = old.gameObject;
        else { var c = Object.FindAnyObjectByType<Campfire>(FindObjectsInactive.Include); if (c != null) fire = c.gameObject; }
        if (fire == null) { EditorUtility.DisplayDialog("Không thấy lửa trại", "Bản đồ chưa có object lửa trại (component Campfire / CampfireFx).", "OK"); return; }
        if (old == null && fire.transform.Find("Flames") != null)
        {
            EditorUtility.DisplayDialog("Đã có", "Lửa trại trong scene này đã là PNG + Animator + hạt.", "OK");
            Selection.activeGameObject = fire;
            return;
        }

        var flames = Frames(Dir + "/CampfireFlame.png");
        var smoke = Frames(Dir + "/CampfireSmoke.png");
        if (flames.Length == 0 || smoke.Length == 0)
        {
            EditorUtility.DisplayDialog("Thiếu hình", "Không thấy " + Dir + "/CampfireFlame.png hoặc CampfireSmoke.png (cắt nhiều khung).", "OK");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(fire, "Lửa trại");
        foreach (var n in new[] { "Flames", "Smoke", "Embers" })
        {
            var t = fire.transform.Find(n);
            if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
        }
        if (old != null) Undo.DestroyObjectImmediate(old);
        if (fire.GetComponent<Campfire>() == null) Undo.AddComponent<Campfire>(fire);

        // ngọn lửa (phát sáng, vẽ trên củi)
        var fl = Child(fire, "Flames");
        var fsr = fl.AddComponent<SpriteRenderer>();
        fsr.sprite = flames[0]; fsr.sharedMaterial = map.unlit;
        var ys = fl.AddComponent<YSort>(); ys.sortOffset = 6; ys.orderAdd = 1; ys.Apply();

        // tàn lửa: đốm 1 px bay lên, vàng → cam → đỏ thẫm rồi tắt
        var em = Child(fire, "Embers");
        em.transform.localPosition = new Vector3(0, 6f / PPU, 0);
        SetupEmbers(em.AddComponent<ParticleSystem>(), map.unlit, BeachLayout.Order(BeachLayout.ToMap(fire.transform.position).y + 6) + 2);

        // khói: bốc lên từ trên ngọn lửa, trôi sang phải
        var sm = Child(fire, "Smoke");
        sm.transform.localPosition = new Vector3(0, 20f / PPU, 0);
        SetupSmoke(sm.AddComponent<ParticleSystem>(), map.lit, smoke);

        // hoạt ảnh ngọn lửa (clip + controller có sẵn thì dùng lại, giữ chỉnh tay)
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/Campfire_Flame.anim");
        if (clip == null) { Folder(AnimDir); clip = FlameClip(flames); }
        var anim = fire.GetComponent<Animator>();
        if (anim == null) anim = Undo.AddComponent<Animator>(fire);
        anim.runtimeAnimatorController = FlameController(clip);
        anim.cullingMode = AnimatorCullingMode.CullCompletely;

        // ánh lửa chập chờn
        if (map.fireLight != null)
        {
            var ff = map.fireLight.GetComponent<FireFlicker>();
            if (ff == null) { ff = Undo.AddComponent<FireFlicker>(map.fireLight.gameObject); ff.baseIntensity = map.fireLight.intensity; }
        }
        else Debug.LogWarning("[BienDao] IslandMap → Fire Light đang trống – ánh lửa sẽ không chập chờn.", map);

        EditorSceneManager.MarkSceneDirty(fire.scene);
        EditorSceneManager.SaveScene(fire.scene);
        Selection.activeGameObject = fire;
        Debug.Log("[BienDao] Lửa trại (" + fire.scene.name + "): CampfireFlame.png + Animator, tàn lửa + khói = Particle System, ánh lửa = FireFlicker.", fire);
    }

    /// Các khung đã cắt trong một tấm PNG, theo thứ tự tên (Flame_0, Flame_1…).
    static Sprite[] Frames(string path)
    {
        var list = new List<Sprite>();
        foreach (var o in AssetDatabase.LoadAllAssetRepresentationsAtPath(path)) if (o is Sprite s) list.Add(s);
        list.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));
        return list.ToArray();
    }

    static GameObject Child(GameObject parent, string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent.transform, false);
        Undo.RegisterCreatedObjectUndo(go, n);
        return go;
    }

    static void SetupEmbers(ParticleSystem ps, Material mat, int order)
    {
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.prewarm = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 3.6f);
        main.startSpeed = 0f;
        main.startSize = 1f / PPU;                      // 1 pixel
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        main.gravityModifier = 0f;
        var em = ps.emission; em.rateOverTime = 6.75f;   // như cũ: 45% × 15 lần/giây
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(6f / PPU, 0.01f, 0.01f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-7f / PPU, 7f / PPU);
        vel.y = new ParticleSystem.MinMaxCurve(22f / PPU, 48f / PPU);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 8f / PPU; noise.frequency = 0.6f; noise.scrollSpeed = 0.3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient { mode = GradientMode.Fixed };
        g.SetKeys(
            new[] { new GradientColorKey(new Color32(255, 230, 140, 255), 0.3f), new GradientColorKey(new Color32(255, 156, 60, 255), 0.7f), new GradientColorKey(new Color32(200, 70, 40, 255), 1f) },
            new[] { new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(200f / 255f, 1f) });
        col.color = g;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = order;
    }

    static void SetupSmoke(ParticleSystem ps, Material mat, Sprite[] frames)
    {
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.prewarm = true;
        main.duration = 7f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
        main.startSpeed = 0f;
        main.startSize = SmokeCell / PPU;               // 1 sprite = 9 px
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        var em = ps.emission; em.rateOverTime = 9f;      // như cũ: 60% × 15 lần/giây
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(4f / PPU, 0.01f, 0.01f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(3f / PPU, 7f / PPU);      // gió nhẹ sang phải
        vel.y = new ParticleSystem.MinMaxCurve(9f / PPU, 15f / PPU);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 4f / PPU; noise.frequency = 0.4f;
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites;
        foreach (var f in frames) tsa.AddSprite(f);
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingOrder = BeachLayout.OrderSmoke;
    }

    static AnimationClip FlameClip(Sprite[] frames)
    {
        string path = AnimDir + "/Campfire_Flame.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = FlameFps;
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < frames.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / FlameFps, value = frames[i] });
        keys.Add(new ObjectReferenceKeyframe { time = frames.Length / FlameFps, value = frames[frames.Length - 1] });
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Flames", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    static AnimatorController FlameController(AnimationClip clip)
    {
        string path = AnimDir + "/Campfire.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl != null) return ctrl;          // giữ controller cũ (có thể đã chỉnh tay); clip được cập nhật tại chỗ
        ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var st = ctrl.layers[0].stateMachine.AddState("Burn");
        st.motion = clip;
        return ctrl;
    }

    static void Folder(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
