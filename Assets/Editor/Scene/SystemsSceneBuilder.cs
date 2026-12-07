using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.UI;

/// Menu BienDao/Dựng lại (đã chạy)/Đặt các hệ thống vào scene: tạo gốc "Systems" chứa một GameObject cho mỗi hệ thống của game
/// (câu cá, thuyền, cửa hàng, cá mập…) để thấy trong Hierarchy và chỉnh thông số trong Inspector trước khi Play.
/// Component lưu ở trạng thái TẮT (ô tick trống) – BeachGame tự bật sau khi dựng xong. Đừng tick tay.
/// Hệ thống nào đã có trong scene thì giữ nguyên (không mất chỉnh tay).
static class SystemsSceneBuilder
{
    static readonly (string name, System.Type type)[] All =
    {
        ("Fishing", typeof(Beach.Fishing.FishingController)),
        ("Shop", typeof(ShopUI)),
        ("Upgrade", typeof(UpgradeUI)),
        ("Boat", typeof(Boat)),
        ("BoatShop", typeof(BoatShopUI)),
        ("Ferry", typeof(FerryUI)),
        ("Sharks", typeof(Sharks)),
        ("Tow", typeof(Tow)),
        ("Harpoon", typeof(Harpoon)),
        ("SeaHud", typeof(SeaHud)),
        ("ConfirmDialog", typeof(ConfirmDialog)),
        ("SeaLife", typeof(SeaLife)),
        ("SeaWonders", typeof(SeaWonders)),
        ("Lighthouse", typeof(Lighthouse)),
        ("InventoryUI", typeof(InventoryUI)),
        ("AlbumUI", typeof(AlbumUI)),
        ("AquariumSite", typeof(AquariumSite)),
        ("TapMove", typeof(TapMove)),
        ("Settings", typeof(SettingsUI)),
        ("Joystick", typeof(VirtualJoystick)),
        ("Quests", typeof(QuestUI)),
        ("Achievements", typeof(AchievementUI)),
        ("AquariumUI", typeof(AquariumUI)),
    };

    [MenuItem("BienDao/Dựng lại (đã chạy)/Đặt các hệ thống vào scene")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var root = GameObject.Find("Systems");
        if (root == null) { root = new GameObject("Systems"); Undo.RegisterCreatedObjectUndo(root, "Systems"); }
        int added = 0;
        foreach (var (name, type) in All)
        {
            if (Object.FindAnyObjectByType(type, FindObjectsInactive.Include) != null) continue;
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Đặt " + name);
            go.transform.SetParent(root.transform, false);
            var c = (Behaviour)go.AddComponent(type);
            c.enabled = false;      // BeachGame bật sau khi Build xong
            if (c is Beach.Fishing.FishingController)
            {
                var so = new SerializedObject(c);
                so.FindProperty("fightTuning").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Object>("Assets/Resources/Data/FightTuning.asset");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            added++;
        }
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[BienDao] Đã đặt " + added + " hệ thống vào \"Systems\" (đã có sẵn thì giữ nguyên).");
    }
}
