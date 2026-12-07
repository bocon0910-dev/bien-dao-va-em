using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;
using Beach.UI;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Tạo prefab NPC Đảo Dừa:
/// ông Tư (bán cá), chú Ba (nâng cấp), chú Sáu (bán thuyền), lão thuyền trưởng (đi Đảo Băng).
/// Mỗi NPC: PNG khung hình → clip Idle (thở + chớp mắt) + clip MarkBob (biểu tượng trên đầu nhảy lên xuống)
/// → Animator 2 lớp → prefab (Interactable: vùng nói chuyện / chạm / chỗ đứng; MapObstacle nếu chặn đường)
/// → đặt vào scene dưới gốc "NPCs" (thay bản cũ cùng vai trò, giữ nguyên chỗ đã kéo).
static class NpcPrefabBuilder
{
    const string ArtDir = "Assets/Art/Characters/NPC";
    const string AnimDir = "Assets/Animations/NPC";
    const string PrefabDir = "Assets/Prefabs/NPC";
    const string LightDir = "Assets/Art/Lights";
    const float BlinkLen = 0.13f;
    static readonly int[] Hop = { 0, 1, 2, 3, 3, 2, 1, 0 };

    class Spec
    {
        public string name; public SpotRole role;
        public System.Func<Sprite[]> frames;
        public float breath, blinkPeriod, blinkOffset;
        public System.Func<Sprite> mark; public float markY; public int hopPhase;
        public int lightRadius; public Color lightColor; public float lightBase, lightAmp;
        public float sortOffset; public int orderAdd;
        public Rect talkZone; public Vector2 tapSize, stand; public float arrowLift = 30f;
        public float blockRadius;
        public Vector2 defaultFoot;
    }

    static Spec[] Specs => new[]
    {
        new Spec { name = "OngTu", role = SpotRole.Shop, frames = ShopArt.Merchant, breath = 0.7f, blinkPeriod = 3.3f, blinkOffset = 0f,
                   mark = ShopArt.DollarMark, markY = 25, hopPhase = 0, lightRadius = 18, lightColor = new Color(1f, 0.82f, 0.3f), lightBase = 0.65f, lightAmp = 0.2f,
                   talkZone = new Rect(-24, 7, 50, 32), tapSize = new Vector2(9, 30), stand = new Vector2(0, 12), blockRadius = 6,
                   defaultFoot = new Vector2(224, 255) },
        new Spec { name = "ChuBa", role = SpotRole.Upgrade, frames = BeachArt.Smith, breath = 0.8f, blinkPeriod = 3.7f, blinkOffset = 1.4f,
                   mark = UpgradeArt.UpgradeMark, markY = 17, hopPhase = 3, lightRadius = 16, lightColor = new Color(0.5f, 1f, 0.65f), lightBase = 0.5f, lightAmp = 0.15f,
                   // đứng trong ô cửa: vẽ ngay trên tường trước của nhà (chân tường HutWallY)
                   sortOffset = BeachLayout.HutWallY - BeachLayout.SmithPos.y, orderAdd = 2,
                   talkZone = new Rect(-19, 11, 38, 12), tapSize = new Vector2(11, 22), stand = new Vector2(0, 16), arrowLift = 24f,
                   defaultFoot = BeachLayout.SmithPos },
        new Spec { name = "ChuSau", role = SpotRole.BoatSeller, frames = BeachArt.BoatSeller, breath = 0.75f, blinkPeriod = 3.1f, blinkOffset = 0.7f,
                   mark = BeachArt.BoatMark, markY = 26, hopPhase = 5,
                   talkZone = new Rect(-18, -5, 28, 21), tapSize = new Vector2(8, 26), stand = new Vector2(0, 2), blockRadius = 6,
                   defaultFoot = new Vector2(114, 128) },
        new Spec { name = "ThuyenTruong", role = SpotRole.Captain, frames = BeachArt.Captain, breath = 0.9f, blinkPeriod = 3.6f, blinkOffset = 1.9f,
                   mark = BeachArt.FerryMark, markY = 29, hopPhase = 2,
                   talkZone = new Rect(-8, -10, 19, 24), tapSize = new Vector2(8, 28), stand = new Vector2(0, 8), blockRadius = 5,
                   defaultFoot = new Vector2(171, 66) },
    };

    [MenuItem("BienDao/Dựng lại (đã chạy)/Tạo prefab NPC Đảo Dừa")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SpriteLit.mat");
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SpriteUnlit.mat");
        if (lit == null || unlit == null) { EditorUtility.DisplayDialog("Thiếu vật liệu", "Hãy chạy BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene trước.", "OK"); return; }

        var existing = new Dictionary<SpotRole, Interactable>();
        foreach (var it in Object.FindObjectsByType<Interactable>())
            if (it.role != SpotRole.Chest) existing[it.role] = it;
        if (existing.Count > 0 && !EditorUtility.DisplayDialog("Tạo lại NPC?",
                "Scene đã có " + existing.Count + " NPC. Tạo lại prefab và thay chúng (giữ nguyên vị trí đã đặt)?", "Thay", "Huỷ"))
            return;

        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        ArtBaker.BeginBatch();
        try
        {
            Folder(ArtDir); Folder(AnimDir); Folder(PrefabDir); Folder(LightDir);
            var rootGo = GameObject.Find("NPCs");
            if (rootGo == null) { rootGo = new GameObject("NPCs"); Undo.RegisterCreatedObjectUndo(rootGo, "NPCs"); }

            var specs = Specs;
            for (int k = 0; k < specs.Length; k++)
            {
                var s = specs[k];
                EditorUtility.DisplayProgressBar("NPC", s.name, (k + 0.5f) / specs.Length);
                var prefab = MakePrefab(s, lit, unlit);
                Vector3 at = BeachLayout.ToWorld(s.defaultFoot);
                if (existing.TryGetValue(s.role, out var old)) { at = old.transform.position; Undo.DestroyObjectImmediate(old.gameObject); }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rootGo.scene);
                inst.transform.SetParent(rootGo.transform, false);
                inst.transform.position = at;
                foreach (var y in inst.GetComponentsInChildren<YSort>()) y.Apply();
                Undo.RegisterCreatedObjectUndo(inst, "Đặt " + s.name);
            }

            FixChestAndCounter();
            EditorSceneManager.MarkSceneDirty(rootGo.scene);
            EditorSceneManager.SaveScene(rootGo.scene);
            Selection.activeGameObject = rootGo;
            Debug.Log("[BienDao] Đã tạo 4 prefab NPC (Assets/Prefabs/NPC) và đặt vào scene dưới \"NPCs\".");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    static GameObject MakePrefab(Spec s, Material lit, Material unlit)
    {
        string dir = ArtDir + "/" + s.name;
        Folder(dir);
        var src = s.frames();
        var frames = new Sprite[src.Length];
        for (int i = 0; i < src.Length; i++) frames[i] = ArtBaker.Bake(src[i], dir + "/" + s.name + "_" + i + ".png");
        var markSprite = ArtBaker.Bake(s.mark(), dir + "/" + s.name + "_Mark.png");

        var idle = IdleClip(s, frames);
        var bob = BobClip(s);
        var ctrl = Controller(s, idle, bob);

        var root = new GameObject(s.name);
        var it = root.AddComponent<Interactable>();
        it.role = s.role; it.talkZone = s.talkZone; it.tapSize = s.tapSize; it.standOffset = s.stand; it.arrowLift = s.arrowLift;
        if (s.blockRadius > 0)
        {
            var ob = root.AddComponent<MapObstacle>();
            ob.shape = MapObstacle.Shape.Circle; ob.radius = s.blockRadius; ob.offset = new Vector2(0, -1);
        }
        var anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        var bsr = body.AddComponent<SpriteRenderer>();
        bsr.sprite = frames[0]; bsr.sharedMaterial = lit;
        var ys = body.AddComponent<YSort>();
        ys.sortOffset = s.sortOffset; ys.orderAdd = s.orderAdd;

        // Mark: kéo để đổi độ cao biểu tượng; Bob bên trong do clip MarkBob nhảy lên xuống
        var mark = new GameObject("Mark");
        mark.transform.SetParent(root.transform, false);
        mark.transform.localPosition = new Vector3(0, s.markY / BeachLayout.PPU, 0);
        var bobGo = new GameObject("Bob");
        bobGo.transform.SetParent(mark.transform, false);
        var msr = bobGo.AddComponent<SpriteRenderer>();
        msr.sprite = markSprite; msr.sharedMaterial = unlit; msr.sortingOrder = 2499;
        if (s.lightRadius > 0)
        {
            var lgo = new GameObject("MarkLight");
            lgo.transform.SetParent(bobGo.transform, false);
            lgo.transform.localPosition = new Vector3(0, 6f / BeachLayout.PPU, 0);
            var l = lgo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            l.lightCookieSprite = ArtBaker.Bake(BeachArt.LightCookie(s.lightRadius), LightDir + "/LightCookie" + s.lightRadius + ".png");
            l.color = s.lightColor;
            l.intensity = s.lightBase;
            var pulse = lgo.AddComponent<LightPulse>();
            pulse.baseIntensity = s.lightBase; pulse.amplitude = s.lightAmp; pulse.speed = 4f;
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + s.name + ".prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    /// Thở (2 khung luân phiên mỗi `breath` giây) + chớp mắt (khung 3, 0.13 giây) đúng như code cũ,
    /// làm tròn chu kỳ chớp mắt về bội số của nhịp thở để clip lặp liền mạch.
    static AnimationClip IdleClip(Spec s, Sprite[] frames)
    {
        int n = Mathf.Max(1, Mathf.RoundToInt(s.blinkPeriod / s.breath));
        float len = n * s.breath;
        float tb = Mathf.Repeat(-s.blinkOffset, s.blinkPeriod) / s.blinkPeriod * len;
        if (tb + BlinkLen > len) tb = len - BlinkLen;
        int FrameAt(float t) => t >= tb && t < tb + BlinkLen ? 2 : Mathf.FloorToInt(t / s.breath + 1e-4f) % 2;
        var times = new SortedSet<float> { 0f, tb, tb + BlinkLen };
        for (int i = 1; i < n; i++) times.Add(i * s.breath);
        var keys = new List<ObjectReferenceKeyframe>();
        int last = -1;
        foreach (var t in times)
        {
            int f = FrameAt(t);
            if (f == last) continue;
            keys.Add(new ObjectReferenceKeyframe { time = t, value = frames[f] });
            last = f;
        }
        keys.Add(new ObjectReferenceKeyframe { time = len, value = frames[FrameAt(len - 1e-3f)] });

        var clip = NewClip(s.name + "_Idle");
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Body", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        Loop(clip);
        return clip;
    }

    /// Biểu tượng trên đầu nhảy 0-1-2-3-3-2-1-0 px, 8 khung / giây (bước pixel, không trượt mượt).
    static AnimationClip BobClip(Spec s)
    {
        var curve = new AnimationCurve();
        for (int i = 0; i <= Hop.Length; i++) curve.AddKey(new Keyframe(i / 8f, Hop[i % Hop.Length] / (float)BeachLayout.PPU));
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
        }
        var clip = NewClip(s.name + "_MarkBob");
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Mark/Bob", typeof(Transform), "m_LocalPosition.y"), curve);
        Loop(clip);
        return clip;
    }

    static AnimatorController Controller(Spec s, AnimationClip idle, AnimationClip bob)
    {
        string path = AnimDir + "/" + s.name + ".controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        var layers = ctrl.layers;
        layers[0].name = "Body";
        ctrl.layers = layers;
        var idleState = ctrl.layers[0].stateMachine.AddState("Idle");
        idleState.motion = idle;

        var sm = new AnimatorStateMachine { name = "Mark", hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(sm, ctrl);
        ctrl.AddLayer(new AnimatorControllerLayer { name = "Mark", defaultWeight = 1f, stateMachine = sm });
        var bobState = sm.AddState("Bob");
        bobState.motion = bob;
        bobState.cycleOffset = s.hopPhase / 8f;        // lệch nhịp giữa các NPC như code cũ
        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static AnimationClip NewClip(string name)
    {
        string path = AnimDir + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = 60f;
        return clip;
    }

    static void Loop(AnimationClip clip)
    {
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
    }

    /// Hòm đồ trong bản đồ: thêm Interactable (để kéo hòm đi chỗ khác là chỗ mở balo đi theo).
    /// Quầy cá: bỏ vùng chặn tròn của ông Tư cũ gắn trên quầy (giờ nằm trên prefab ông Tư).
    static void FixChestAndCounter()
    {
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null) return;
        foreach (var t in map.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Chest" && t.GetComponent<Interactable>() == null)
            {
                var it = Undo.AddComponent<Interactable>(t.gameObject);
                it.role = SpotRole.Chest; it.tapSize = new Vector2(10, 14); it.standOffset = new Vector2(0, 9);
            }
            if (t.name == "ShopCounter")
                foreach (var ob in t.GetComponents<MapObstacle>())
                    if (ob.shape == MapObstacle.Shape.Circle) Undo.DestroyObjectImmediate(ob);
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
