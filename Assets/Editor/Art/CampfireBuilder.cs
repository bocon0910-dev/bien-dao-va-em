using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Lửa trại → sprite sheet + hạt (cách làm chuyên nghiệp):
///  - Ngọn lửa: 8 khung × 10 khung/giây, chụp từ mô phỏng cũ làm điểm khởi đầu → 1 tấm PNG
///    (Assets/Art/CoconutIsland/Campfire/CampfireFlame.png, 8 khung xếp ngang – mở bằng Aseprite / Photoshop sửa tay,
///    lưu đè là game đổi theo) + Animation Clip "Campfire_Flame" + Animator.
///  - Tàn lửa: Particle System (đốm 1 px, đổi màu theo tuổi).
///  - Khói: Particle System dùng 8 sprite cụm khói dither (CampfireSmoke.png) chạy theo tuổi hạt.
///  - Ánh lửa: Light2D có sẵn + FireFlicker (chập chờn, chỉnh trong Inspector).
/// Mọi thông số chỉnh trong Inspector; chọn vật trong Scene view là thấy hạt chạy thử (không cần Play).
static class CampfireBuilder
{
    const string Dir = "Assets/Art/CoconutIsland/Campfire";
    const string AnimDir = "Assets/Animations/Campfire";
    const int FlameFrames = 8;
    const float FlameFps = 10f;
    const int SmokeFrames = 8, SmokeCell = 9;
    const float PPU = 16f;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Lửa trại → sprite sheet + hạt")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null) { EditorUtility.DisplayDialog("Chưa có bản đồ", "Hãy chạy BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene trước.", "OK"); return; }
        GameObject fire = map.campfire != null ? map.campfire.gameObject : Object.FindAnyObjectByType<Campfire>()?.gameObject;
        if (fire == null) { EditorUtility.DisplayDialog("Không thấy lửa trại", "Bản đồ chưa có lửa trại (CampfireFx / Campfire).", "OK"); return; }
        if (fire.GetComponent<Campfire>() != null &&
            !EditorUtility.DisplayDialog("Dựng lại lửa trại?", "Lửa trại đã là sprite sheet + hạt. Dựng lại sẽ GHI ĐÈ CampfireFlame.png (mất chỉnh tay) và đặt lại hạt. Tiếp tục?", "Dựng lại", "Huỷ"))
            return;

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(Dir); Folder(AnimDir);

            // ---- 1. ngọn lửa: sprite sheet 8 khung ----
            var cap = CampfireFx.CaptureFlames(FlameFrames, FlameFps);
            int W = CampfireFx.FlameW, H = CampfireFx.FlameH;
            var sheet = new Texture2D(W * FlameFrames, H, TextureFormat.RGBA32, false);
            sheet.SetPixels32(new Color32[sheet.width * sheet.height]);
            var rects = new Rect[FlameFrames];
            var pivots = new Vector2[FlameFrames];
            for (int i = 0; i < FlameFrames; i++)
            {
                sheet.SetPixels32(i * W, 0, W, H, cap[i]);
                rects[i] = new Rect(i * W, 0, W, H);
                pivots[i] = new Vector2(CampfireFx.FlameBaseX / (float)W, (H - CampfireFx.FlameBaseY) / (float)H);
            }
            sheet.Apply();
            var flames = ArtBaker.BakeSheet(sheet, rects, pivots, Dir + "/CampfireFlame.png", "Flame");
            Object.DestroyImmediate(sheet);

            // ---- 2. khói: 8 cụm dither từ nhỏ dày → to thưa (như khói cũ) ----
            var smokeSheet = new Texture2D(SmokeCell * SmokeFrames, SmokeCell, TextureFormat.RGBA32, false);
            smokeSheet.SetPixels32(new Color32[smokeSheet.width * smokeSheet.height]);
            var srects = new Rect[SmokeFrames];
            var spiv = new Vector2[SmokeFrames];
            Color32 smokeCol = new Color32(132, 134, 152, 120);
            for (int i = 0; i < SmokeFrames; i++)
            {
                float k = (i + 0.5f) / SmokeFrames;
                float density = Mathf.Max(0.35f, Mathf.Clamp01(k * 6f)) * (1f - k * 0.85f);
                int r = 1 + Mathf.RoundToInt(k * 3f);
                int c = SmokeCell / 2;
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r) continue;
                        int x = c + dx, y = c + dy;
                        if (density * 0.85f < Noise.Bayer(x + i * 3, y)) continue;
                        smokeSheet.SetPixel(i * SmokeCell + x, y, smokeCol);
                    }
                srects[i] = new Rect(i * SmokeCell, 0, SmokeCell, SmokeCell);
                spiv[i] = new Vector2(0.5f, 0.5f);
            }
            smokeSheet.Apply();
            var smoke = ArtBaker.BakeSheet(smokeSheet, srects, spiv, Dir + "/CampfireSmoke.png", "Smoke");
            Object.DestroyImmediate(smokeSheet);

            // ---- 3. dựng trong scene ----
            Undo.RegisterFullObjectHierarchyUndo(fire, "Lửa trại");
            foreach (var n in new[] { "Flames", "Smoke", "Embers" })
            {
                var t = fire.transform.Find(n);
                if (t != null) Undo.DestroyObjectImmediate(t.gameObject);
            }
            var oldFx = fire.GetComponent<CampfireFx>();
            if (oldFx != null) Undo.DestroyObjectImmediate(oldFx);
            if (fire.GetComponent<Campfire>() == null) Undo.AddComponent<Campfire>(fire);

            // ngọn lửa (phát sáng, vẽ trên củi)
            var fl = Child(fire, "Flames");
            var fsr = fl.AddComponent<SpriteRenderer>();
            fsr.sprite = flames[0]; fsr.sharedMaterial = map.unlit;
            var ys = fl.AddComponent<YSort>(); ys.sortOffset = 6; ys.orderAdd = 1; ys.Apply();

            // tàn lửa: đốm 1 px bay lên, vàng → cam → đỏ thẫm rồi tắt
            var em = Child(fire, "Embers");
            em.transform.localPosition = new Vector3(0, 6f / PPU, 0);
            var eps = em.AddComponent<ParticleSystem>();
            SetupEmbers(eps, map.unlit, BeachLayout.Order(BeachLayout.ToMap(fire.transform.position).y + 6) + 2);

            // khói: bốc lên từ trên ngọn lửa, trôi sang phải
            var sm = Child(fire, "Smoke");
            sm.transform.localPosition = new Vector3(0, 20f / PPU, 0);
            var sps = sm.AddComponent<ParticleSystem>();
            SetupSmoke(sps, map.lit, smoke);

            // hoạt ảnh ngọn lửa
            var clip = FlameClip(flames);
            var anim = fire.GetComponent<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(fire);
            anim.runtimeAnimatorController = FlameController(clip);
            anim.cullingMode = AnimatorCullingMode.CullCompletely;

            // ánh lửa chập chờn
            if (map.fireLight != null)
            {
                var ff = map.fireLight.GetComponent<FireFlicker>();
                if (ff == null) ff = Undo.AddComponent<FireFlicker>(map.fireLight.gameObject);
                ff.baseIntensity = map.fireLight.intensity;
            }

            Undo.RecordObject(map, "Lửa trại");
            map.campfire = null;           // không còn mô phỏng bằng code
            EditorUtility.SetDirty(map);
            ArtBaker.EnsureAtlas("Assets/Art/CoconutIsland/CoconutIsland.spriteatlas", "Assets/Art/CoconutIsland");
            EditorSceneManager.MarkSceneDirty(fire.scene);
            EditorSceneManager.SaveScene(fire.scene);
            Selection.activeGameObject = fire;
            Debug.Log("[BienDao] Lửa trại: CampfireFlame.png (8 khung) + Animator, tàn lửa + khói = Particle System, ánh lửa = FireFlicker.");
        }
        finally
        {
            ArtBaker.EndBatch();
        }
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
