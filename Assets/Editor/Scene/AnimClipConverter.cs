using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;
using Beach.Pixel;

/// Menu BienDao/Đưa vào scene/Hiệu ứng → Animation Clip + Particle  (chạy ở MỖI scene: Beach.unity, Ice.unity).
/// Thay các script hoạt ảnh chạy bằng Update/Time.time bằng công cụ chuẩn của Unity:
///  - FrameLoop (cỏ / dừa / lửa đèn…)  → Animation Clip (khung sprite) + Animator. MỖI BỘ SPRITE dùng chung MỘT clip;
///    lệch pha giữa các cây = 4 controller (Cycle Offset 0 / .25 / .5 / .75) gán theo pha cũ của từng cây.
///  - Flicker / FireFlicker / SineFlicker (và LightPulse trong prefab NPC) → clip đường cong Light2D.m_Intensity (+ m_Color.a của sprite) + Animator.
///  - Firefly (đom đóm)  → MỘT Particle System (thay 30 object lẻ).
///  - SnowFx (tuyết Đảo Băng) → 2 Particle System con của Main Camera (SnowFar / SnowNear).
/// File tạo ra: Assets/Animations/Fx/*.anim + *.controller (sửa tay thoải mái, chạy lại menu KHÔNG ghi đè clip/controller đã có).
/// Idempotent: component cũ bị xoá sau khi chuyển, chạy lần 2 không làm gì thêm. Mọi thông số chỉnh trong Inspector / cửa sổ Animation.
static class AnimClipConverter
{
    const string AnimDir = "Assets/Animations/Fx";
    const int PhaseBuckets = 4;      // số biến thể pha (Cycle Offset = k / 4)
    const float CurveRate = 60f;     // mẫu / giây khi "nướng" đường cong nhấp nháy
    const float CurveLen = 10f;      // độ dài một vòng nhiễu (giây); 1 giây cuối được hoà vào đầu cho liền mạch

    static int nFrame, nFlick, nFire, nSine, nPulse, nFly, nSnow;
    static readonly HashSet<string> usedNames = new HashSet<string>();

    [MenuItem("BienDao/Đưa vào scene/Hiệu ứng → Animation Clip + Particle")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        nFrame = nFlick = nFire = nSine = nPulse = nFly = nSnow = 0;
        usedNames.Clear();
        Folder(AnimDir);
        var scene = EditorSceneManager.GetActiveScene();
        Undo.IncrementCurrentGroup();
        try
        {
            ConvertFrameLoops(scene);
            ConvertFlickers(scene);
            ConvertFireFlickers(scene);
            ConvertSineFlickers(scene);
            ConvertFireflies();
            ConvertSnow();
            ConvertLightPulsePrefabs();
        }
        finally { EditorUtility.ClearProgressBar(); }
        AssetDatabase.SaveAssets();
        if (nFrame + nFlick + nFire + nSine + nFly + nSnow > 0 && !string.IsNullOrEmpty(scene.path))
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.Refresh();
        Debug.Log("[BienDao] Hiệu ứng (" + scene.name + "): FrameLoop " + nFrame + " · Flicker " + nFlick + " · FireFlicker " + nFire +
                  " · SineFlicker " + nSine + " · đom đóm " + nFly + " · tuyết " + nSnow + " · LightPulse (prefab) " + nPulse +
                  ". Clip + controller: " + AnimDir);
    }

    // =====================================================================  FrameLoop → clip khung sprite
    static void ConvertFrameLoops(UnityEngine.SceneManagement.Scene scene)
    {
        var loops = UnityEngine.Object.FindObjectsByType<FrameLoop>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (loops.Length == 0) return;

        // 1) gom theo bộ sprite
        var groups = new Dictionary<string, List<FrameLoop>>();
        foreach (var l in loops)
        {
            if (l.gameObject.scene != scene) continue;
            string key = SetKey(l.frames);
            if (key == null) { Debug.LogWarning("[BienDao] FrameLoop có khung trống / sprite không phải file → bỏ qua: " + l.name, l); continue; }
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<FrameLoop>();
            list.Add(l);
        }

        int done = 0, total = 0;
        foreach (var g in groups) total += g.Value.Count;
        foreach (var g in groups)
        {
            var first = g.Value[0];
            var frames = first.frames;
            int n = frames.Length;
            bool pp = first.pingPong && n > 1;
            int period = pp ? n * 2 - 2 : n;
            float fps = 0f;
            foreach (var l in g.Value) fps += l.fps;
            fps = Mathf.Max(0.1f, Mathf.Round(fps / g.Value.Count * 10f) / 10f);   // fps trung bình của bộ (cỏ 2,5–3,5 → ~3)

            string baseName = "Frames_" + Sanitize(Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(frames[0]))) + "_" + Hash(g.Key);
            var clip = LoadClip(baseName);
            if (clip == null) clip = FramesClip(baseName, frames, fps, pp, period);

            var controllers = new AnimatorController[PhaseBuckets];
            foreach (var l in g.Value)
            {
                EditorUtility.DisplayProgressBar("Hiệu ứng → Animation Clip", "FrameLoop " + done + "/" + total, total == 0 ? 1f : (float)done / total);
                done++;
                var go = l.gameObject;
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) { Debug.LogWarning("[BienDao] FrameLoop không có SpriteRenderer → bỏ qua: " + go.name, go); continue; }
                if (!CanAnimate(go)) continue;
                if (n <= 1) { if (sr.sprite == null) sr.sprite = frames[0]; Undo.DestroyObjectImmediate(l); nFrame++; continue; }
                float norm = Mathf.Repeat(l.phase * l.fps / period, 1f);
                int k = Mathf.Min(PhaseBuckets - 1, Mathf.FloorToInt(norm * PhaseBuckets));
                if (controllers[k] == null) controllers[k] = Controller(baseName + "_p" + k, clip, k / (float)PhaseBuckets);
                if (sr.sprite == null) sr.sprite = frames[0];
                Undo.DestroyObjectImmediate(l);
                // 249 object cùng lúc: tắt hẳn Animator khi ra khỏi màn hình (rẻ cho WebGL)
                Attach(go, controllers[k], AnimatorCullingMode.CullCompletely);
                nFrame++;
            }
        }
    }

    static string SetKey(Sprite[] frames)
    {
        if (frames == null || frames.Length == 0) return null;
        var sb = new StringBuilder();
        foreach (var s in frames)
        {
            if (s == null) return null;
            string p = AssetDatabase.GetAssetPath(s);
            if (string.IsNullOrEmpty(p)) return null;
            sb.Append(p).Append('#').Append(s.name).Append('|');
        }
        return sb.ToString();
    }

    static AnimationClip FramesClip(string name, Sprite[] frames, float fps, bool pingPong, int period)
    {
        var clip = NewClip(name);
        var keys = new List<ObjectReferenceKeyframe>();
        int n = frames.Length;
        for (int k = 0; k < period; k++)
        {
            int idx = pingPong ? (k < n ? k : period - k) : k;
            keys.Add(new ObjectReferenceKeyframe { time = k / fps, value = frames[idx] });
        }
        keys.Add(new ObjectReferenceKeyframe { time = period / fps, value = frames[0] });   // mốc cuối = khung đầu → lặp liền mạch
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        Loop(clip);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    // =====================================================================  Flicker (đèn lồng / kính phát sáng)
    static void ConvertFlickers(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var f in UnityEngine.Object.FindObjectsByType<Flicker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (f.gameObject.scene != scene) continue;
            var tg = f.target; var lt = f.light2D;
            if (tg == null && lt == null) { Undo.DestroyObjectImmediate(f); nFlick++; continue; }   // cũ chẳng làm gì (không có đích)
            if (tg != null && !CanAnimate(tg.gameObject)) continue;
            if (lt != null && !CanAnimate(lt.gameObject)) continue;

            float speed = f.speed; int seed = f.seed; float mn = f.minAlpha, mx = f.maxAlpha;
            Func<float, float> k = t => Mathf.Lerp(mn, mx, Noise.Value1(t * speed, seed) * 0.75f + Noise.Value1(t * speed * 2.7f, seed + 1) * 0.25f);
            string baseName = Unique("Flicker_" + Sanitize(scene.name) + "_" + Sanitize(f.name));
            float baseI = lt != null ? lt.intensity : 0f;

            bool same = tg != null && lt != null && tg.gameObject == lt.gameObject;
            if (same)
            {
                var clip = NewClip(baseName);
                SetFloat(clip, "", typeof(SpriteRenderer), "m_Color.a", Bake(CurveLen, CurveRate, k, 1f));
                SetFloat(clip, "", typeof(Light2D), "m_Intensity", Bake(CurveLen, CurveRate, t => baseI * k(t), 1f));
                Loop(clip);
                Undo.DestroyObjectImmediate(f);
                Attach(tg.gameObject, Controller(baseName, clip, 0f), AnimatorCullingMode.AlwaysAnimate);
            }
            else
            {
                GameObject tgGo = tg != null ? tg.gameObject : null, ltGo = lt != null ? lt.gameObject : null;
                AnimationClip c1 = null, c2 = null;
                if (tg != null) { c1 = NewClip(baseName + "_Alpha"); SetFloat(c1, "", typeof(SpriteRenderer), "m_Color.a", Bake(CurveLen, CurveRate, k, 1f)); Loop(c1); }
                if (lt != null) { c2 = NewClip(baseName + "_Light"); SetFloat(c2, "", typeof(Light2D), "m_Intensity", Bake(CurveLen, CurveRate, t => baseI * k(t), 1f)); Loop(c2); }
                Undo.DestroyObjectImmediate(f);
                if (tgGo != null) Attach(tgGo, Controller(baseName + "_Alpha", c1, 0f), AnimatorCullingMode.CullCompletely);
                if (ltGo != null) Attach(ltGo, Controller(baseName + "_Light", c2, 0f), AnimatorCullingMode.AlwaysAnimate);
            }
            nFlick++;
        }
    }

    // =====================================================================  FireFlicker (ánh lửa trại)
    static void ConvertFireFlickers(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var ff in UnityEngine.Object.FindObjectsByType<FireFlicker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ff.gameObject.scene != scene) continue;
            if (!CanAnimate(ff.gameObject)) continue;
            float b = ff.baseIntensity, mn = ff.min, rg = ff.range, ss = ff.slowSpeed, fs = ff.fastSpeed, sh = ff.slowShare;
            Func<float, float> v = t => b * (mn + (Noise.Value1(t * ss, 50) * sh + Noise.Value1(t * fs, 51) * (1f - sh)) * rg);
            string baseName = Unique("FireFlicker_" + Sanitize(scene.name) + "_" + Sanitize(ff.name));
            var clip = NewClip(baseName);
            SetFloat(clip, "", typeof(Light2D), "m_Intensity", Bake(CurveLen, CurveRate, v, 1f));
            Loop(clip);
            var go = ff.gameObject;
            Undo.DestroyObjectImmediate(ff);
            Attach(go, Controller(baseName, clip, 0f), AnimatorCullingMode.AlwaysAnimate);
            nFire++;
        }
    }

    // =====================================================================  SineFlicker (lửa hải đăng)
    static void ConvertSineFlickers(UnityEngine.SceneManagement.Scene scene)
    {
        foreach (var sf in UnityEngine.Object.FindObjectsByType<SineFlicker>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (sf.gameObject.scene != scene) continue;
            if (!CanAnimate(sf.gameObject)) continue;
            float b = sf.baseIntensity;
            var waves = sf.waves ?? new SineFlicker.Wave[0];
            bool integer = true;
            foreach (var w in waves) if (Mathf.Abs(w.speed - Mathf.Round(w.speed)) > 1e-3f) integer = false;
            // tốc độ nguyên (rad/s) → chu kỳ chung đúng 2π giây, lặp hoàn toàn liền mạch; ngược lại hoà đuôi như các đèn khác
            float len = integer ? 2f * Mathf.PI : CurveLen, cross = integer ? 0f : 1f;
            Func<float, float> v = t => { float x = b; foreach (var w in waves) x += w.amplitude * Mathf.Sin(t * w.speed); return x; };
            string baseName = Unique("SineFlicker_" + Sanitize(scene.name) + "_" + Sanitize(sf.name));
            var clip = NewClip(baseName);
            SetFloat(clip, "", typeof(Light2D), "m_Intensity", Bake(len, CurveRate, v, cross));
            Loop(clip);
            var go = sf.gameObject;
            Undo.DestroyObjectImmediate(sf);
            Attach(go, Controller(baseName, clip, 0f), AnimatorCullingMode.AlwaysAnimate);
            nSine++;
        }
    }

    // =====================================================================  LightPulse (prefab NPC)
    static void ConvertLightPulsePrefabs()
    {
        string guid = null;
        foreach (var g in AssetDatabase.FindAssets("LightPulse t:MonoScript"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == "LightPulse") { guid = g; break; }
        }
        if (guid == null) return;
        foreach (var pg in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(pg);
            if (!File.ReadAllText(path).Contains(guid)) continue;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool changed = false;
                foreach (var lp in root.GetComponentsInChildren<LightPulse>(true))
                {
                    var go = lp.gameObject;
                    if (!CanAnimate(go)) continue;
                    float b = lp.baseIntensity, a = lp.amplitude, sp = lp.speed;
                    float len = sp > 1e-4f ? 2f * Mathf.PI / sp : 1f;
                    string baseName = Unique("LightPulse_" + Sanitize(Path.GetFileNameWithoutExtension(path)));
                    var clip = NewClip(baseName);
                    SetFloat(clip, "", typeof(Light2D), "m_Intensity", Bake(len, 32f / len, t => b + a * Mathf.Sin(t * sp), 0f));
                    Loop(clip);
                    UnityEngine.Object.DestroyImmediate(lp);
                    var an = go.AddComponent<Animator>();
                    an.runtimeAnimatorController = Controller(baseName, clip, 0f);
                    an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    changed = true; nPulse++;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    // =====================================================================  Firefly → Particle System
    static void ConvertFireflies()
    {
        var flies = UnityEngine.Object.FindObjectsByType<Firefly>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (flies.Length == 0) return;
        var f0 = flies[0];
        var sr0 = f0.GetComponent<SpriteRenderer>();
        var sprite = sr0 != null ? sr0.sprite : null;
        var mat = sr0 != null ? sr0.sharedMaterial : null;
        if (sprite == null || mat == null) { Debug.LogError("[BienDao] Đom đóm: object đầu không có SpriteRenderer + sprite + material → không chuyển được.", f0); return; }

        // vùng bay = hộp bao các vị trí đặt sẵn của đom đóm (± biên độ lượn cũ 14 / 8 px)
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        int order = int.MinValue, layer = sr0.sortingLayerID;
        foreach (var f in flies)
        {
            var p = f.transform.position;
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
            var sr = f.GetComponent<SpriteRenderer>();
            if (sr != null) order = Mathf.Max(order, sr.sortingOrder);
        }
        float ppu = BeachLayout.PPU;
        var size = new Vector3(maxX - minX + 28f / ppu, maxY - minY + 16f / ppu, 0.01f);
        var center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f);
        var parent = f0.transform.parent;
        int count = flies.Length;
        foreach (var f in flies) Undo.DestroyObjectImmediate(f.gameObject);

        var go = new GameObject("FireflyParticles");
        Undo.RegisterCreatedObjectUndo(go, "Đom đóm");
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = center;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true; main.prewarm = true;
        main.duration = 12f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 16f);
        main.startSpeed = 0f;
        main.startSize = sprite.bounds.size.x;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = count;
        var em = ps.emission; em.rateOverTime = count / 12.5f;      // đủ ~30 con cùng lúc
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
        // lượn chậm quanh chỗ: nhiễu ±~14 px
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.35f; noise.scrollSpeed = 0.3f; noise.damping = true;
        // nhấp nháy: sáng – tối vài lần trong đời hạt
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient { mode = GradientMode.Blend };
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] {
                new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.1f), new GradientAlphaKey(0.15f, 0.26f), new GradientAlphaKey(0.95f, 0.42f),
                new GradientAlphaKey(0.1f, 0.58f), new GradientAlphaKey(0.9f, 0.72f), new GradientAlphaKey(0.2f, 0.88f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites; tsa.AddSprite(sprite);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.sortingLayerID = layer;
        r.sortingOrder = order;
        nFly = count;
    }

    // =====================================================================  SnowFx → 2 Particle System dưới camera
    static void ConvertSnow()
    {
        var fx = UnityEngine.Object.FindAnyObjectByType<SnowFx>(FindObjectsInactive.Include);
        if (fx == null) return;
        var map = UnityEngine.Object.FindAnyObjectByType<IslandMap>();
        var game = UnityEngine.Object.FindAnyObjectByType<BeachGame>(FindObjectsInactive.Include);
        var cam = game != null ? game.MainCamera : Camera.main;
        if (map == null || map.unlit == null || cam == null) { Debug.LogError("[BienDao] Tuyết: thiếu IslandMap.unlit hoặc Main Camera trong scene.", fx); return; }

        bool allPs = true;
        for (int i = 0; i < 2; i++) { var t = fx.transform.Find(i == 0 ? "SnowFar" : "SnowNear"); if (t == null || t.GetComponent<ParticleSystem>() == null) allPs = false; }
        if (allPs && fx.transform.parent == cam.transform) return;      // đã chuyển

        if (fx.transform.parent != cam.transform) { Undo.SetTransformParent(fx.transform, cam.transform, "Tuyết theo camera"); }
        fx.transform.localPosition = Vector3.zero; fx.transform.localRotation = Quaternion.identity; fx.transform.localScale = Vector3.one;

        float h = cam.orthographicSize * 2f + 2f;                // cao vùng sinh hạt (đơn vị thế giới)
        float w = cam.orthographicSize * 4f + 2f;                // rộng (đủ cho màn ngang tới tỉ lệ 2:1)
        float area = w * h;
        float ppu = BeachLayout.PPU;
        var psArr = new ParticleSystem[2];
        for (int i = 0; i < 2; i++)
        {
            string n = i == 0 ? "SnowFar" : "SnowNear";
            var old = fx.transform.Find(n);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);   // SpriteRenderer lát gạch kiểu cũ
            var go = new GameObject(n);
            Undo.RegisterCreatedObjectUndo(go, n);
            go.transform.SetParent(fx.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -cam.transform.position.z);   // trên mặt phẳng z = 0 của thế giới
            var ps = go.AddComponent<ParticleSystem>();
            float fall = (i == 0 ? 9f : 17f) / ppu, wind = (i == 0 ? -4f * 0.6f : -4f) / ppu;
            float density = i == 0 ? 0.8f : 0.5f, life = 8f;
            int count = Mathf.Max(20, Mathf.RoundToInt(area * density));
            var main = ps.main;
            main.loop = true; main.playOnAwake = true; main.prewarm = true;
            main.duration = life;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life * 1.3f);
            main.startSpeed = 0f;
            main.startSize = (i == 0 ? 1f : 2f) / ppu;
            main.startColor = new Color(1f, 1f, 1f, i == 0 ? 0.6f : 0.95f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;     // đứng yên so với đất khi camera chạy
            main.maxParticles = Mathf.RoundToInt(count * 1.4f);
            var em = ps.emission; em.rateOverTime = count / life;
            var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(w, h, 0.01f);
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = wind; vel.y = -fall; vel.z = 0f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 2f / ppu; noise.frequency = 0.3f; noise.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;     // hiện / tắt mềm ở hai đầu đời hạt (không "bật" ra giữa màn hình)
            var g = new Gradient { mode = GradientMode.Blend };
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = map.unlit;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = 2800 + i;
            psArr[i] = ps;
        }
        var so = new SerializedObject(fx);
        var layers = so.FindProperty("layers");
        layers.arraySize = 2;
        for (int i = 0; i < 2; i++) layers.GetArrayElementAtIndex(i).objectReferenceValue = psArr[i];
        so.ApplyModifiedProperties();
        if (game != null)
        {
            var gso = new SerializedObject(game);
            gso.FindProperty("snow").objectReferenceValue = fx;
            gso.ApplyModifiedProperties();
        }
        nSnow = 1;
    }

    // =====================================================================  trợ giúp
    /// Đo đường cong mẫu: f(t) trong [0, length]; vùng `cross` giây cuối hoà dần sang f(t - length) → giá trị cuối = giá trị đầu.
    static AnimationCurve Bake(float length, float rate, Func<float, float> f, float cross)
    {
        Func<float, float> v = t =>
        {
            if (cross <= 0f || t <= length - cross) return f(t);
            float w = (t - (length - cross)) / cross;
            return Mathf.Lerp(f(t), f(t - length), w);
        };
        var c = new AnimationCurve();
        int n = Mathf.CeilToInt(length * rate);
        for (int i = 0; i < n; i++) { float t = i / rate; if (t < length - 1e-4f) c.AddKey(new Keyframe(t, v(t))); }
        c.AddKey(new Keyframe(length, v(length)));
        for (int i = 0; i < c.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Linear);
        }
        return c;
    }

    static void SetFloat(AnimationClip clip, string path, Type type, string prop, AnimationCurve curve)
        => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), curve);

    static void Loop(AnimationClip clip)
    {
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
    }

    static AnimationClip LoadClip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/" + name + ".anim");

    static AnimationClip NewClip(string name)
    {
        string path = AnimDir + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = 60f;
        return clip;
    }

    /// Controller một state "Loop" (Cycle Offset = pha). Có sẵn thì giữ nguyên (đã chỉnh tay), chỉ cập nhật clip.
    static AnimatorController Controller(string name, AnimationClip clip, float offset)
    {
        string path = AnimDir + "/" + name + ".controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl != null) return ctrl;
        ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var st = ctrl.layers[0].stateMachine.AddState("Loop");
        st.motion = clip;
        st.cycleOffset = offset;
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    /// Object đã có Animator riêng → không chồng thêm (báo, giữ script cũ).
    static bool CanAnimate(GameObject go)
    {
        var a = go.GetComponent<Animator>();
        if (a == null || a.runtimeAnimatorController == null) return true;
        Debug.LogWarning("[BienDao] " + go.name + " đã có Animator + controller → không chuyển (gộp tay clip vào controller đó).", go);
        return false;
    }

    static Animator Attach(GameObject go, RuntimeAnimatorController c, AnimatorCullingMode cull)
    {
        var a = go.GetComponent<Animator>();
        if (a == null) a = Undo.AddComponent<Animator>(go);
        a.runtimeAnimatorController = c;
        a.cullingMode = cull;
        return a;
    }

    static string Unique(string name)
    {
        string n = name; int i = 2;
        while (!usedNames.Add(n)) n = name + "_" + i++;
        return n;
    }

    static string Sanitize(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
        return sb.ToString();
    }

    static string Hash(string s)
    {
        using (var md5 = MD5.Create())
        {
            var b = md5.ComputeHash(Encoding.UTF8.GetBytes(s));
            return b[0].ToString("x2") + b[1].ToString("x2") + b[2].ToString("x2");
        }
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
