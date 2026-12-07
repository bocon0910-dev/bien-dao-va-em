using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.Fishing;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Icon trên đầu nhân vật: xuất mọi icon (thường + sáng) ra PNG trong Assets/Art/UI/Badges
/// rồi thêm con "Badge" (HeadBadge + Animator nhảy lên xuống) vào prefab Player. Sửa PNG là game đổi theo.
static class BadgeBuilder
{
    const string Dir = "Assets/Art/UI/Badges";
    const string AnimDir = "Assets/Animations/Player";
    const string PlayerPrefab = "Assets/Prefabs/Characters/Player.prefab";
    const float PPU = 16f;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Icon trên đầu nhân vật")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var unlit = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/SpriteUnlit.mat");
        if (AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab) == null || unlit == null)
        { EditorUtility.DisplayDialog("Thiếu Player", "Hãy chạy BienDao/Dựng lại (đã chạy)/Tạo prefab nhân vật (Player) trước.", "OK"); return; }

        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        var kinds = new List<HeadBadge.Kind>();
        try
        {
            void Add(string id, Sprite a, Sprite b) =>
                kinds.Add(new HeadBadge.Kind { id = id, normal = ArtBaker.Bake(a, Dir + "/" + id + "_0.png"), glow = ArtBaker.Bake(b, Dir + "/" + id + "_1.png") });
            Add("rod", FishArt.RodBadge(false), FishArt.RodBadge(true));
            for (int t = 0; t < 4; t++) Add("bag" + t, InventoryArt.BagBadge(false, t), InventoryArt.BagBadge(true, t));
            Add("shop", ShopArt.ShopBadge(false), ShopArt.ShopBadge(true));
            Add("smith", UpgradeArt.SmithBadge(false), UpgradeArt.SmithBadge(true));
            Add("boatshop", BeachArt.BoatShopBadge(false), BeachArt.BoatShopBadge(true));
            Add("ferry", BeachArt.FerryBadge(false), BeachArt.FerryBadge(true));
            Add("sail", BeachArt.SailBadge(false), BeachArt.SailBadge(true));
            Add("dock", BeachArt.DockBadge(false), BeachArt.DockBadge(true));
            Add("repair", BeachArt.RepairBadge(false), BeachArt.RepairBadge(true));
            Sprite Aq(bool enter, bool glow) => AquariumArt.Badge(enter, glow).ToSprite(AquariumArt.BadgeW / 2, AquariumArt.BadgeH - 1);
            Add("aquarium_build", Aq(false, false), Aq(false, true));
            Add("aquarium_enter", Aq(true, false), Aq(true, true));
            // nút nói chuyện (Lão Khải ở đảo hải đăng): không có khung sáng riêng → dùng chung một hình
            var talk = Lighthouse.TalkBadgeSprite(); Add("talk", talk, talk);
            ArtBaker.EnsureAtlas(Dir + "/Badges.spriteatlas", Dir);
        }
        finally { ArtBaker.EndBatch(); }

        // clip nhảy: 0 px ↔ 1 px lên, 2,5 lần/giây (như icon cũ)
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AnimDir + "/Badge_Bob.anim");
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, AnimDir + "/Badge_Bob.anim"); }
        clip.ClearCurves();
        clip.frameRate = 60f;
        var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.4f, 1f / PPU), new Keyframe(0.8f, 0f));
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Icon", typeof(Transform), "m_LocalPosition.y"), curve);
        var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, st);
        EditorUtility.SetDirty(clip);
        string ctrlPath = AnimDir + "/Badge.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.layers[0].stateMachine.AddState("Bob").motion = clip;
        }

        // thêm vào prefab Player
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefab);
        try
        {
            var old = root.transform.Find("Badge");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var badge = new GameObject("Badge");
            badge.transform.SetParent(root.transform, false);
            badge.transform.localPosition = new Vector3(0, 25f / PPU, 0);      // 25 px trên chân
            var icon = new GameObject("Icon");
            icon.transform.SetParent(badge.transform, false);
            var sr = icon.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = unlit; sr.sortingOrder = 2500; sr.sprite = kinds[0].normal;
            var hb = badge.AddComponent<HeadBadge>();
            hb.icon = sr; hb.kinds = kinds.ToArray();
            var anim = badge.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Đã xuất " + kinds.Count + " icon (Assets/Art/UI/Badges) và gắn Badge vào prefab Player.");
    }
}
