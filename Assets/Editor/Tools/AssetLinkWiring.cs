using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.Data;
using Beach.Fishing;
using Beach.UI;

/// <summary>
/// Menu BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống.
/// Game KHÔNG tự tìm file: mỗi file nằm trong một ô Inspector trên hệ thống phụ trách nó. Menu này điền các ô CÒN TRỐNG
/// bằng file mặc định (ô đã gán – kể cả gán file khác – giữ nguyên), rồi in bảng ô nào → file nào.
///
///   Prefab Systems (dùng chung 2 đảo):
///     Fishing      → Fish Database, Rod Database, Fight Tuning, Fishing Art
///     Boat         → Boat Database, Boat Art, Ship Art [1..3], Zones Beach, Zones Ice
///     Sharks       → Predator Art [0..5], Predator Common
///     SeaWonders   → Wonders Art · Lighthouse → Isle Art · AquariumSite → Aquarium Art
///   Prefab UI → DialogView → Portraits · Prefab LoadingCanvas → Art · Prefab GameAudio → Library
///   Scene đang mở → World/Sea/SeaArea → Zones (đúng đảo)
///   Scene đang mở → BeachGame → ô Map, Player, Main Camera, Global Light 2D, Snow, các hệ thống trong Systems,
///                   Dialog View, Loading View, Web Bridge (tạo object con nếu thiếu), Audio Prefab
/// File dữ liệu chưa có (cá, cần, thuyền, kéo cá, vùng biển) được tạo với số mặc định – chỉ khi bấm menu này.
/// </summary>
static class AssetLinkWiring
{
    const string R = "Assets/Data/";

    [MenuItem("BienDao/Công cụ/Nối file dữ liệu + hình vào hệ thống", priority = 40)]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var filled = new List<string>();
        var empty = new List<string>();

        // ---------- 1. file dữ liệu còn thiếu ----------
        Create<FishDatabase>(R + "FishDatabase.asset", filled);
        Create<RodDatabase>(R + "RodDatabase.asset", filled);
        Create<BoatDatabase>(R + "BoatDatabase.asset", filled);
        Create<FightTuning>(R + "FightTuning.asset", filled);
        Create<EconomyData>(R + "EconomyData.asset", filled);
        Create<PredatorDatabase>(R + "PredatorDatabase.asset", filled);
        Create<AchievementDatabase>(R + "AchievementDatabase.asset", filled);
        SeaAreaSceneBuilder.EnsureSets(out _, out _);

        // ---------- 2. prefab dùng chung ----------
        EditPrefab("Assets/Prefabs/Shared/Systems.prefab", root =>
        {
            bool c = false;
            c |= Fill<FishingController>(root, "Systems/Fishing", filled, empty,
                ("fishDatabase", R + "FishDatabase.asset"), ("rodDatabase", R + "RodDatabase.asset"),
                ("fightTuning", R + "FightTuning.asset"),
                ("fishingArt", R + "Fishing/FishingArt.asset"),
                ("fightArcMaterial", "Assets/Art/FightArc/FightArc.mat"), ("fightArcFrame", "Assets/Art/FightArc/FightArcFrame.png"));
            c |= Fill<Boat>(root, "Systems/Boat", filled, empty,
                ("boatDatabase", R + "BoatDatabase.asset"), ("boatArt", R + "Boats/BoatArt.asset"),
                ("zonesBeach", SeaZoneSet.BeachFile), ("zonesIce", SeaZoneSet.IceFile));
            c |= FillArray<Boat>(root, "Systems/Boat", "shipArt", 5, i => i == 0 ? null : R + "Boats/Ship" + i + ".asset", filled, empty, true);
            c |= FillArray<Sharks>(root, "Systems/Sharks", "predatorArt", 8, i => i <= 5 ? R + "Predators/Kind" + i + ".asset" : null, filled, empty);
            c |= Fill<Sharks>(root, "Systems/Sharks", filled, empty, ("predatorCommon", R + "Predators/Common.asset"));
            c |= Fill<QuestUI>(root, "Systems/Quests", filled, empty, ("questDatabase", "Assets/Data/QuestDatabase.asset"));
            c |= Fill<Beach.UI.ShopUI>(root, "Systems/Shop", filled, empty, ("economyData", R + "EconomyData.asset"));
            c |= Fill<Sharks>(root, "Systems/Sharks", filled, empty, ("predatorData", R + "PredatorDatabase.asset"));
            c |= Fill<Beach.UI.AchievementUI>(root, "Systems/Achievements", filled, empty, ("achievementData", R + "AchievementDatabase.asset"));
            c |= Fill<Lighthouse>(root, "Systems/Lighthouse", filled, empty, ("khaiDialogue", "Assets/Data/Dialogues/LaoKhai.asset"));
            c |= Fill<SeaWonders>(root, "Systems/SeaWonders", filled, empty, ("wondersArt", R + "Offshore/Wonders.asset"));
            c |= Fill<Lighthouse>(root, "Systems/Lighthouse", filled, empty, ("isleArt", R + "Offshore/Lighthouse.asset"));
            c |= Fill<AquariumSite>(root, "Systems/AquariumSite", filled, empty, ("aquariumArt", R + "Aquarium/AquariumArt.asset"));
            return c;
        }, empty);
        EditPrefab("Assets/Prefabs/Shared/UI.prefab", root =>
            Fill<DialogView>(root, "UI/DialogView", filled, empty, ("portraits", R + "UI/Portraits.asset")), empty);
        EditPrefab("Assets/Prefabs/Shared/LoadingCanvas.prefab", root =>
            Fill<LoadingView>(root, "LoadingCanvas", filled, empty, ("art", R + "UI/LoadingArt.asset")), empty);
        EditPrefab("Assets/Prefabs/Audio/GameAudio.prefab", root =>
            Fill<GameAudio>(root, "GameAudio", filled, empty, ("library", R + "Audio/AudioLibrary.asset")), empty);

        // ---------- 3. scene đang mở: SeaArea → Zones ----------
        var map = Object.FindAnyObjectByType<IslandMap>(FindObjectsInactive.Include);
        if (map != null && map.sea != null && map.sea.zones == null)
        {
            Undo.RecordObject(map.sea, "Nối vùng biển");
            map.sea.zones = AssetDatabase.LoadAssetAtPath<SeaZoneSet>(map.island == IslandId.Ice ? SeaZoneSet.IceFile : SeaZoneSet.BeachFile);
            EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
            EditorSceneManager.SaveScene(map.gameObject.scene);
            filled.Add("World/Sea/SeaArea → Zones");
        }

        // ---------- 4. scene đang mở: BeachGame → ô hệ thống / camera / ánh sáng / nhân vật ----------
        WireBeachGame(filled, empty);

        AssetDatabase.SaveAssets();
        Debug.Log("[BienDao] Nối file vào hệ thống: " + (filled.Count > 0 ? "đã điền " + filled.Count + " ô:\n  " + string.Join("\n  ", filled) : "mọi ô đã có file, không đổi gì.")
                  + (empty.Count > 0 ? "\nCÒN TRỐNG (không có file mặc định – kéo tay):\n  " + string.Join("\n  ", empty) : ""));
        if (empty.Count > 0) Debug.LogWarning("[BienDao] Còn " + empty.Count + " ô trống – xem dòng log ngay trên.");
    }

    // ---------------------------------------------------------------------
    /// Điền các ô CÒN TRỐNG của BeachGame trong scene đang mở bằng object có trong scene (ô đã gán giữ nguyên).
    static void WireBeachGame(List<string> filled, List<string> empty)
    {
        var game = Object.FindAnyObjectByType<BeachGame>(FindObjectsInactive.Include);
        if (game == null) { empty.Add("scene đang mở chưa có BeachGame"); return; }
        var so = new SerializedObject(game);
        bool changed = false;
        void Slot<T>(string field, bool optional = false) where T : Object
        {
            var p = so.FindProperty(field);
            if (p == null) { empty.Add("BeachGame → " + field + " (không có ô này)"); return; }
            if (p.objectReferenceValue != null) return;
            T v = null;
            foreach (var o in Object.FindObjectsByType<T>(FindObjectsInactive.Include))
                if (o is Component c ? c.gameObject.scene == game.gameObject.scene : true) { v = o; break; }
            if (v == null) { if (!optional) empty.Add("BeachGame → " + Label(field) + " (scene chưa có " + typeof(T).Name + ")"); return; }
            p.objectReferenceValue = v; changed = true;
            filled.Add("BeachGame → " + Label(field) + " = " + v.name);
        }
        Slot<IslandMap>("map"); Slot<PlayerController>("player"); Slot<SnowFx>("snow", true);
        var cam = so.FindProperty("mainCamera");
        if (cam != null && cam.objectReferenceValue == null)
        {
            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                if (c.CompareTag("MainCamera")) { cam.objectReferenceValue = c; changed = true; filled.Add("BeachGame → Main Camera = " + c.name); break; }
            if (cam.objectReferenceValue == null) empty.Add("BeachGame → Main Camera (scene chưa có camera tag MainCamera)");
        }
        var gl = so.FindProperty("globalLight2D");
        if (gl != null && gl.objectReferenceValue == null)
        {
            foreach (var l in Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Include))
                if (l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global) { gl.objectReferenceValue = l; changed = true; filled.Add("BeachGame → Global Light 2D = " + l.name); break; }
            if (gl.objectReferenceValue == null) empty.Add("BeachGame → Global Light 2D (scene chưa có đèn Global)");
        }
        Slot<FishingController>("fishing"); Slot<Beach.UI.ShopUI>("shop"); Slot<Beach.UI.UpgradeUI>("upgrade"); Slot<Boat>("boat");
        Slot<Beach.UI.BoatShopUI>("boatShop"); Slot<Beach.UI.FerryUI>("ferry"); Slot<Sharks>("sharks"); Slot<Tow>("tow");
        Slot<Harpoon>("harpoon"); Slot<SeaHud>("seaHud"); Slot<Beach.UI.ConfirmDialog>("confirmDialog"); Slot<SeaLife>("seaLife");
        Slot<SeaWonders>("seaWonders"); Slot<Lighthouse>("lighthouse"); Slot<Beach.UI.InventoryUI>("inventory"); Slot<Beach.UI.AlbumUI>("album");
        Slot<AquariumSite>("aquariumSite"); Slot<Beach.UI.TapMove>("tapMove"); Slot<Beach.UI.SettingsUI>("settings");
        Slot<Beach.UI.VirtualJoystick>("joystick"); Slot<Beach.UI.QuestUI>("quests"); Slot<Beach.UI.AchievementUI>("achievements");
        Slot<Beach.UI.AquariumUI>("aquariumUi"); Slot<DialogView>("dialogView"); Slot<LoadingView>("loadingView");

        // âm thanh: prefab GameAudio
        var ap = so.FindProperty("audioPrefab");
        if (ap != null && ap.objectReferenceValue == null)
        {
            var a = AssetDatabase.LoadAssetAtPath<GameAudio>("Assets/Prefabs/Audio/GameAudio.prefab");
            if (a != null) { ap.objectReferenceValue = a; changed = true; filled.Add("BeachGame → Audio Prefab = GameAudio.prefab"); }
            else empty.Add("BeachGame → Audio Prefab (thiếu Assets/Prefabs/Audio/GameAudio.prefab)");
        }

        // WebBridge: object con tên đúng "WebBridge" dưới BeachGame (trang web gọi theo tên)
        var wb = so.FindProperty("webBridge");
        if (wb != null && wb.objectReferenceValue == null)
        {
            var t = game.transform.Find("WebBridge");
            if (t == null)
            {
                var go = new GameObject("WebBridge");
                Undo.RegisterCreatedObjectUndo(go, "WebBridge");
                go.transform.SetParent(game.transform, false);
                t = go.transform;
                filled.Add("tạo object con BeachGame/WebBridge");
            }
            var b = t.GetComponent<WebBridge>();
            if (b == null) b = Undo.AddComponent<WebBridge>(t.gameObject);
            wb.objectReferenceValue = b; changed = true;
            filled.Add("BeachGame → Web Bridge = BeachGame/WebBridge");
        }

        if (!changed) return;
        Undo.RecordObject(game, "Nối hệ thống vào BeachGame");
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
        EditorSceneManager.SaveScene(game.gameObject.scene);
    }

    static void Create<T>(string path, List<string> log) where T : ScriptableObject
    {
        if (AssetDatabase.LoadAssetAtPath<T>(path) != null) return;
        AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<T>(), path);
        log.Add("tạo file " + path + " (số mặc định)");
    }

    static void EditPrefab(string path, System.Func<GameObject, bool> edit, List<string> empty)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) { empty.Add("không thấy prefab " + path); return; }
        var root = PrefabUtility.LoadPrefabContents(path);
        try { if (edit(root)) PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static bool Fill<T>(GameObject root, string where, List<string> filled, List<string> empty, params (string field, string file)[] slots) where T : Component
    {
        var comp = root.GetComponentInChildren<T>(true);
        if (comp == null) { empty.Add(where + " (không có trong prefab)"); return false; }
        var so = new SerializedObject(comp);
        bool changed = false;
        foreach (var (field, file) in slots)
        {
            var p = so.FindProperty(field);
            if (p == null) { empty.Add(where + " → " + field + " (không có ô này)"); continue; }
            if (p.objectReferenceValue != null) continue;
            // ô kiểu Sprite: file PNG có asset chính là Texture2D → lấy Sprite bên trong
            var a = p.type == "PPtr<Sprite>" ? AssetDatabase.LoadAssetAtPath<Sprite>(file) : AssetDatabase.LoadAssetAtPath<Object>(file);
            if (a == null) { empty.Add(where + " → " + Label(field) + " (thiếu file " + file + ")"); continue; }
            p.objectReferenceValue = a; changed = true;
            filled.Add(where + " → " + Label(field) + " = " + file);
        }
        if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        return changed;
    }

    static bool FillArray<T>(GameObject root, string where, string field, int size, System.Func<int, string> fileOf,
                             List<string> filled, List<string> empty, bool overwrite = false) where T : Component
    {
        var comp = root.GetComponentInChildren<T>(true);
        if (comp == null) return false;
        var so = new SerializedObject(comp);
        var p = so.FindProperty(field);
        if (p == null || !p.isArray) { empty.Add(where + " → " + field + " (không có ô này)"); return false; }
        bool changed = false;
        if (p.arraySize < size) { p.arraySize = size; changed = true; }
        for (int i = 0; i < size; i++)
        {
            string file = fileOf(i);
            if (file == null) continue;
            var e = p.GetArrayElementAtIndex(i);
            var a = AssetDatabase.LoadAssetAtPath<Object>(file);
            // overwrite: ô gán nhầm file khác (vd. Unity nhân đôi phần tử cuối khi nới mảng → Ship Art [4] trỏ Ship3 = tàu phá băng) thì sửa lại cho đúng
            if (e.objectReferenceValue != null && (!overwrite || e.objectReferenceValue == a)) continue;
            if (a == null) { empty.Add(where + " → " + Label(field) + " [" + i + "] (thiếu file " + file + ")"); continue; }
            e.objectReferenceValue = a; changed = true;
            filled.Add(where + " → " + Label(field) + " [" + i + "] = " + file);
        }
        if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        return changed;
    }

    static string Label(string field) => ObjectNames.NicifyVariableName(field);
}
