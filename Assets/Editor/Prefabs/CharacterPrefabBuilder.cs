using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Tạo prefab nhân vật (Player):
/// xuất khung hình ra PNG → tạo Animation Clip (Idle_/Walk_ 4 hướng, Walk có Animation Event OnFootstep)
/// → Animator Controller (2 Blend Tree theo FaceX/FaceY, chuyển bằng Moving, tốc độ Walk = WalkRate)
/// → prefab Player + Footprint → đặt Player vào scene đang mở (thay bản cũ nếu có).
static class CharacterPrefabBuilder
{
    const string ArtDir = "Assets/Art/Characters/Player";
    const string AnimDir = "Assets/Animations/Player";
    const string PrefabDir = "Assets/Prefabs/Characters";
    const float WalkFps = 8f, IdleFps = 1.6f;
    static readonly string[] Dir = { "Down", "Up", "Right", "Left" };
    static readonly Vector2[] DirVec = { new Vector2(0, -1), new Vector2(0, 1), new Vector2(1, 0), new Vector2(-1, 0) };

    [MenuItem("BienDao/Dựng lại (đã chạy)/Tạo prefab nhân vật (Player)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var lit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SpriteLit.mat");
        if (lit == null) { EditorUtility.DisplayDialog("Thiếu vật liệu", "Hãy chạy BienDao/Dựng lại (đã chạy)/Dựng bản đồ Đảo Dừa vào scene trước.", "OK"); return; }
        var old = Object.FindAnyObjectByType<PlayerController>();
        if (old != null && !EditorUtility.DisplayDialog("Thay Player?", "Scene đã có Player. Tạo lại prefab và thay Player trong scene?", "Thay", "Huỷ")) return;

        ArtBaker.BeginBatch();
        try
        {
            EditorUtility.DisplayProgressBar("Player", "Xuất khung hình…", 0.1f);
            Folder(ArtDir); Folder(AnimDir); Folder(PrefabDir);
            var frames = BeachArt.Character();                  // [hướng, khung]: 0–3 đi, 4–5 đứng thở
            var baked = new Sprite[4, 6];
            for (int d = 0; d < 4; d++)
                for (int f = 0; f < 6; f++)
                    baked[d, f] = ArtBaker.Bake(frames[d, f], ArtDir + "/Player_" + Dir[d] + "_" + f + ".png");
            var shadow = ArtBaker.Bake(BeachArt.BlobShadow(11, 4, 110), ArtDir + "/Shadow.png");
            var longShadow = ArtBaker.Bake(BeachArt.LongShadow(), ArtDir + "/FireShadow.png");
            var print = ArtBaker.Bake(BeachArt.Footprint(), ArtDir + "/Footprint.png");

            EditorUtility.DisplayProgressBar("Player", "Animation Clip…", 0.4f);
            var walk = new AnimationClip[4];
            var idle = new AnimationClip[4];
            for (int d = 0; d < 4; d++)
            {
                walk[d] = Clip("Walk_" + Dir[d], new[] { baked[d, 0], baked[d, 1], baked[d, 2], baked[d, 3] }, WalkFps,
                               new[] { new AnimationEvent { time = 1f / WalkFps, functionName = "OnFootstep" },
                                       new AnimationEvent { time = 3f / WalkFps, functionName = "OnFootstep" } });
                idle[d] = Clip("Idle_" + Dir[d], new[] { baked[d, 4], baked[d, 5] }, IdleFps, null);
            }

            EditorUtility.DisplayProgressBar("Player", "Animator Controller…", 0.6f);
            string ctrlPath = AnimDir + "/Player.controller";
            AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("FaceX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("FaceY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("WalkRate", AnimatorControllerParameterType.Float);
            var ps = ctrl.parameters;
            foreach (var p in ps) if (p.name == "FaceY") p.defaultFloat = -1f; else if (p.name == "WalkRate") p.defaultFloat = 1f;
            ctrl.parameters = ps;
            var idleState = ctrl.CreateBlendTreeInController("Idle", out var idleTree, 0);
            var walkState = ctrl.CreateBlendTreeInController("Walk", out var walkTree, 0);
            foreach (var (tree, clips) in new[] { (idleTree, idle), (walkTree, walk) })
            {
                tree.blendType = BlendTreeType.SimpleDirectional2D;
                tree.blendParameter = "FaceX";
                tree.blendParameterY = "FaceY";
                for (int d = 0; d < 4; d++) tree.AddChild(clips[d], DirVec[d]);
            }
            walkState.speedParameterActive = true;
            walkState.speedParameter = "WalkRate";
            var sm = ctrl.layers[0].stateMachine;
            sm.defaultState = idleState;
            var toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false; toWalk.duration = 0f; toWalk.AddCondition(AnimatorConditionMode.If, 0, "Moving");
            var toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false; toIdle.duration = 0f; toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "Moving");

            EditorUtility.DisplayProgressBar("Player", "Prefab…", 0.8f);
            // dấu chân
            var fpGo = new GameObject("Footprint");
            var fpSr = fpGo.AddComponent<SpriteRenderer>();
            fpSr.sprite = print; fpSr.sharedMaterial = lit; fpSr.sortingOrder = BeachLayout.OrderFootprint;
            var fpPrefab = PrefabUtility.SaveAsPrefabAsset(fpGo, PrefabDir + "/Footprint.prefab");
            Object.DestroyImmediate(fpGo);

            // người chơi
            var root = new GameObject("Player");
            var pc = root.AddComponent<PlayerController>();
            var anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var body = Child(root, "Body", baked[0, 4], lit, 0);
            var blob = Child(root, "Shadow", shadow, lit, BeachLayout.OrderShadow);
            var fire = Child(root, "FireShadow", longShadow, lit, BeachLayout.OrderShadow - 1);
            fire.enabled = false;
            var so = new SerializedObject(pc);
            so.FindProperty("animator").objectReferenceValue = anim;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("blobShadow").objectReferenceValue = blob;
            so.FindProperty("longShadow").objectReferenceValue = fire;
            so.FindProperty("footprintPrefab").objectReferenceValue = fpPrefab.GetComponent<SpriteRenderer>();
            so.FindProperty("walkClipFps").floatValue = WalkFps;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Player.prefab");
            Object.DestroyImmediate(root);

            // đặt vào scene: chỗ cũ nếu có, không thì cạnh lửa trại
            Vector3 at = old != null ? old.transform.position : BeachLayout.ToWorld(BeachLayout.PlayerStart);
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = at;
            Undo.RegisterCreatedObjectUndo(inst, "Đặt Player");
            EditorSceneManager.MarkSceneDirty(inst.scene);
            EditorSceneManager.SaveScene(inst.scene);
            Selection.activeGameObject = inst;
            Debug.Log("[BienDao] Đã tạo prefab Player + Animator và đặt vào scene.");
        }
        finally
        {
            ArtBaker.EndBatch();
            EditorUtility.ClearProgressBar();
        }
    }

    static SpriteRenderer Child(GameObject root, string n, Sprite s, Material m, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(root.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sharedMaterial = m; sr.sortingOrder = order;
        return sr;
    }

    /// Clip đổi sprite của con "Body": mỗi khung 1/fps giây, lặp; thêm khoá cuối để khung cuối giữ đủ thời gian.
    static AnimationClip Clip(string name, Sprite[] sprites, float fps, AnimationEvent[] events)
    {
        string path = AnimDir + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = fps;
        var binding = EditorCurveBinding.PPtrCurve("Body", typeof(SpriteRenderer), "m_Sprite");
        var keys = new List<ObjectReferenceKeyframe>();
        for (int i = 0; i < sprites.Length; i++) keys.Add(new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] });
        keys.Add(new ObjectReferenceKeyframe { time = sprites.Length / fps, value = sprites[sprites.Length - 1] });
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.ToArray());
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
        AnimationUtility.SetAnimationEvents(clip, events ?? new AnimationEvent[0]);
        EditorUtility.SetDirty(clip);
        return clip;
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
