using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.UI;
using Beach.EditorTools;

/// Menu BienDao/Đưa vào scene/Đảo Băng: 4 NPC (prefab).
/// Ice.unity chưa có NPC nên runtime phải vẽ bằng code. Tool này đặt NPC thật vào scene:
///  1. Bake PNG áo mùa đông (Bà Sương = IceMerchant, Bác Thiết = IceSmith) → Assets/Art/Characters/NPC/Ice (1 lần, có rồi thì bỏ qua).
///  2. Prefab Variant OngTu_Ice / ChuBa_Ice của prefab Đảo Dừa: chỉ đổi sprite Body + clip Idle (AnimatorOverrideController);
///     biểu tượng / MarkBob / Interactable / MapObstacle kế thừa từ prefab gốc.
///  3. Đặt OngTu_Ice, ChuBa_Ice, ChuSau, ThuyenTruong dưới "NPCs" trong Ice.unity (vai trò nào đã có thì bỏ qua).
/// Vị trí = chân (foot) mặc định trong code runtime (ShopUI.DefNpcPos, BeachLayout.SmithPos, BoatShopUI.DefSellerPos, FerryUI.DefCaptainPos);
/// vùng nói chuyện / chạm / chỗ đứng nằm sẵn trong prefab gốc (đã khớp các Def* đó).
static class IceNpcSceneBuilder
{
    const string ArtDir = "Assets/Art/Characters/NPC/Ice";
    const string AnimDir = "Assets/Animations/NPC";
    const string PrefabDir = "Assets/Prefabs/NPC";
    const float BlinkLen = 0.13f;

    class Spec
    {
        public string baseName, iceName; public SpotRole role;
        public System.Func<Sprite[]> frames;          // null = dùng prefab gốc nguyên bản (không biến thể)
        public float breath, blinkPeriod, blinkOffset;
        public Vector2 foot;
    }

    // thông số nhịp thở / chớp mắt phải bằng NpcPrefabBuilder.Specs
    static Spec[] Specs => new[]
    {
        new Spec { baseName = "OngTu", iceName = "OngTu_Ice", role = SpotRole.Shop, frames = BeachArt.IceMerchant,
                   breath = 0.7f, blinkPeriod = 3.3f, blinkOffset = 0f, foot = new Vector2(224, 255) },
        new Spec { baseName = "ChuBa", iceName = "ChuBa_Ice", role = SpotRole.Upgrade, frames = BeachArt.IceSmith,
                   breath = 0.8f, blinkPeriod = 3.7f, blinkOffset = 1.4f, foot = BeachLayout.SmithPos },
        new Spec { baseName = "ChuSau", iceName = "ChuSau", role = SpotRole.BoatSeller, foot = new Vector2(114, 128) },
        new Spec { baseName = "ThuyenTruong", iceName = "ThuyenTruong", role = SpotRole.Captain, foot = new Vector2(171, 66) },
    };

    [MenuItem("BienDao/Đưa vào scene/Đảo Băng: 4 NPC (prefab)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null || map.island != IslandId.Ice)
        {
            EditorUtility.DisplayDialog("Sai scene", "Hãy mở Assets/Scenes/Ice.unity (IslandMap.island = Ice) rồi chạy lại.", "OK");
            return;
        }

        var existing = new Dictionary<SpotRole, Interactable>();
        foreach (var it in Object.FindObjectsByType<Interactable>())
            if (it.role != SpotRole.Chest) existing[it.role] = it;

        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Ice;
        ArtBaker.BeginBatch();
        var made = new List<string>(); var skipped = new List<string>(); var notes = new List<string>();
        try
        {
            Folder(ArtDir); Folder(AnimDir); Folder(PrefabDir);
            var rootGo = GameObject.Find("NPCs");
            if (rootGo == null) { rootGo = new GameObject("NPCs"); Undo.RegisterCreatedObjectUndo(rootGo, "NPCs"); }

            foreach (var s in Specs)
            {
                if (existing.ContainsKey(s.role)) { skipped.Add(s.baseName + " (đã có)"); continue; }
                string prefabPath = PrefabDir + "/" + s.iceName + ".prefab";
                if (s.frames != null && AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
                    MakeVariant(s, prefabPath);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null) { notes.Add("Thiếu prefab " + prefabPath + " (chạy 'Tạo prefab NPC Đảo Dừa' trước)"); continue; }

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rootGo.scene);
                inst.transform.SetParent(rootGo.transform, false);
                inst.transform.position = BeachLayout.ToWorld(s.foot);
                foreach (var y in inst.GetComponentsInChildren<YSort>()) y.Apply();
                Undo.RegisterCreatedObjectUndo(inst, "Đặt " + s.iceName);
                made.Add(s.iceName + " @ map(" + s.foot.x + "," + s.foot.y + ")");
            }

            EditorSceneManager.MarkSceneDirty(rootGo.scene);
            EditorSceneManager.SaveScene(rootGo.scene);
            Selection.activeGameObject = rootGo;
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[BienDao] Đảo Băng NPC: đã đặt " + made.Count + " (" + string.Join(", ", made) + ")"
                  + (skipped.Count > 0 ? "; bỏ qua: " + string.Join(", ", skipped) : "")
                  + (notes.Count > 0 ? "; LƯU Ý: " + string.Join("; ", notes) : "")
                  + ". PNG ở " + ArtDir + ", biến thể prefab ở " + PrefabDir + ".");
    }

    /// Bake PNG (nếu chưa có) + clip Idle Băng + OverrideController + Prefab Variant.
    static void MakeVariant(Spec s, string prefabPath)
    {
        string baseName = s.baseName;
        var src = s.frames();
        var frames = new Sprite[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            string png = ArtDir + "/" + s.iceName + "_" + i + ".png";
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(png) ?? ArtBaker.Bake(src[i], png);
        }

        var clip = IdleClip(s, frames);

        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + baseName + ".prefab");
        if (basePrefab == null) return;
        var baseCtrl = basePrefab.GetComponent<Animator>().runtimeAnimatorController;
        var baseIdle = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/" + baseName + "_Idle.anim");
        string ocPath = ArtDir + "/" + s.iceName + ".overrideController";
        var oc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(ocPath);
        if (oc == null) { oc = new AnimatorOverrideController(baseCtrl); AssetDatabase.CreateAsset(oc, ocPath); }
        oc.runtimeAnimatorController = baseCtrl;
        oc[baseIdle] = clip;
        EditorUtility.SetDirty(oc);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        try
        {
            inst.GetComponent<Animator>().runtimeAnimatorController = oc;
            inst.transform.Find("Body").GetComponent<SpriteRenderer>().sprite = frames[0];
            PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);     // thể hiện của prefab gốc → lưu ra = Prefab Variant
        }
        finally { Object.DestroyImmediate(inst); }
    }

    /// Cùng cấu trúc / thời gian với NpcPrefabBuilder.IdleClip, chỉ khác sprite.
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

        string path = AnimDir + "/" + s.iceName + "_Idle.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.ClearCurves();
        clip.frameRate = 60f;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Body", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var st = AnimationUtility.GetAnimationClipSettings(clip);
        st.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, st);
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
