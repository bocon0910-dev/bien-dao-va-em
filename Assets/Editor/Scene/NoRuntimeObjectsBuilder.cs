using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Đưa các object trước đây do code tự tạo lúc chạy vào scene / prefab (nhìn thấy trong Hierarchy, chỉnh ở Inspector):
///  • Mặt biển: hai SpriteRenderer "Water" + "WaterGlints" (con của WaterSurface) + sprite 1x1 trắng WaterQuad.png.   → chạy trong MỖI scene (Beach, Ice).
///  • IslandTravel + LoadingScreen: logic đặt dưới Systems.                                                           → chạy trong MỖI scene.
///  • Dấu chân: object rỗng "Footprints" làm cha của pool dấu chân, gán vào PlayerController.                          → chạy trong MỖI scene.
///  • Album: CanvasGroup trên Content của UI.prefab (một lần).
///  • Âm thanh: các AudioSource đặt sẵn trong prefab GameAudio (một lần, sửa prefab).
/// Chạy lại an toàn: cái nào có rồi thì giữ nguyên.
/// </summary>
static class NoRuntimeObjectsBuilder
{
    const string WaterDir = "Assets/Art/Water";
    const string QuadPath = WaterDir + "/WaterQuad.png";
    const string AudioPrefab = "Assets/Prefabs/Audio/GameAudio.prefab";

    static bool PlayGuard()
    {
        if (!EditorApplication.isPlaying) return false;
        EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK");
        return true;
    }

    // ------------------------------------------------------------------ Mặt biển
    [MenuItem("BienDao/Đưa vào scene/Mặt biển → hai lớp renderer")]
    static void Water()
    {
        if (PlayGuard()) return;
        var ws = Object.FindAnyObjectByType<WaterSurface>();
        if (ws == null) { EditorUtility.DisplayDialog("Chưa có mặt biển", "Không thấy WaterSurface trong scene đang mở.", "OK"); return; }
        var quad = BakeQuad();
        var so = new SerializedObject(ws);
        var water = EnsureRenderer(ws.transform, "Water", quad, so.FindProperty("waterRenderer"));
        var glint = EnsureRenderer(ws.transform, "WaterGlints", quad, so.FindProperty("glintRenderer"));
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(ws.gameObject.scene);
        Debug.Log("[BienDao] Mặt biển: đã đặt " + water.name + " + " + glint.name + " dưới " + ws.name + " (sprite " + QuadPath + "). Nhớ lưu scene.");
    }

    static Sprite BakeQuad()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(WaterDir)) AssetDatabase.CreateFolder("Assets/Art", "Water");
        string full = Path.Combine(Application.dataPath, QuadPath.Substring("Assets/".Length));
        if (!File.Exists(full))
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            File.WriteAllBytes(full, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(QuadPath, ImportAssetOptions.ForceUpdate);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(QuadPath);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 1f;                 // y hệt Sprite.Create(..., pixelsPerUnit: 1) cũ
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = false;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Custom;
        st.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(st);
        imp.spritePivot = new Vector2(0f, 1f);        // pivot góc trên-trái như bản cũ
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(QuadPath);
    }

    static SpriteRenderer EnsureRenderer(Transform parent, string name, Sprite sprite, SerializedProperty slot)
    {
        var sr = slot.objectReferenceValue as SpriteRenderer;
        if (sr == null)
        {
            var t = parent.Find(name);
            if (t != null) sr = t.GetComponent<SpriteRenderer>();
        }
        if (sr == null)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Đặt " + name);
            go.transform.SetParent(parent, false);
            sr = go.AddComponent<SpriteRenderer>();
        }
        sr.sprite = sprite;
        slot.objectReferenceValue = sr;
        return sr;
    }

    // ------------------------------------------------------------------ IslandTravel + LoadingScreen
    [MenuItem("BienDao/Đưa vào scene/Đặt IslandTravel + LoadingScreen vào scene")]
    static void SystemsExtras()
    {
        if (PlayGuard()) return;
        var root = GameObject.Find("Systems");
        if (root == null) { root = new GameObject("Systems"); Undo.RegisterCreatedObjectUndo(root, "Systems"); }
        PlaceLogic<IslandTravel>(root.transform, "IslandTravel");
        PlaceLogic<LoadingScreen>(root.transform, "LoadingScreen");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("[BienDao] Systems/IslandTravel + Systems/LoadingScreen đã có. Nhớ lưu scene.");
    }

    // component logic luôn BẬT (không do BeachGame bật): chỉ làm việc khi được gọi
    static void PlaceLogic<T>(Transform root, string name) where T : Component
    {
        if (Object.FindAnyObjectByType<T>(FindObjectsInactive.Include) != null) return;
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Đặt " + name);
        go.transform.SetParent(root, false);
        go.AddComponent<T>();
    }

    // ------------------------------------------------------------------ Album: CanvasGroup trang lật
    [MenuItem("BienDao/Đưa vào scene/Album → CanvasGroup trang lật")]
    static void AlbumFlip()
    {
        if (PlayGuard()) return;
        const string path = "Assets/Prefabs/Shared/UI.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var av = root.GetComponentInChildren<Beach.UI.AlbumView>(true);
            if (av == null || av.content == null) { Debug.LogError("[BienDao] UI.prefab: không thấy AlbumView / Content."); return; }
            if (av.content.GetComponent<CanvasGroup>() == null) av.content.gameObject.AddComponent<CanvasGroup>();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Debug.Log("[BienDao] Album Content đã có CanvasGroup (bản nhân đôi khi lật trang dùng lại).");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ------------------------------------------------------------------ Dấu chân
    [MenuItem("BienDao/Đưa vào scene/Dấu chân → object Footprints")]
    static void Footprints()
    {
        if (PlayGuard()) return;
        var pc = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
        if (pc == null) { EditorUtility.DisplayDialog("Chưa có người chơi", "Không thấy PlayerController trong scene đang mở.", "OK"); return; }
        var so = new SerializedObject(pc);
        var slot = so.FindProperty("footprintHolder");
        if (slot.objectReferenceValue == null)
        {
            var go = GameObject.Find("Footprints");
            if (go == null)
            {
                go = new GameObject("Footprints");
                Undo.RegisterCreatedObjectUndo(go, "Đặt Footprints");
            }
            slot.objectReferenceValue = go.transform;     // gốc toạ độ thế giới (dấu chân đặt theo toạ độ thế giới)
            so.ApplyModifiedProperties();
        }
        EditorSceneManager.MarkSceneDirty(pc.gameObject.scene);
        Debug.Log("[BienDao] PlayerController.footprintHolder = " + ((Component)slot.objectReferenceValue).name + ". Nhớ lưu scene.");
    }

    // ------------------------------------------------------------------ Âm thanh
    [MenuItem("BienDao/Đưa vào scene/Âm thanh → nguồn phát")]
    static void Audio()
    {
        if (PlayGuard()) return;
        var root = PrefabUtility.LoadPrefabContents(AudioPrefab);
        try
        {
            var ga = root.GetComponent<GameAudio>();
            if (ga == null) { Debug.LogError("[BienDao] Prefab " + AudioPrefab + " không có GameAudio."); return; }
            var so = new SerializedObject(ga);
            var holder = root.transform.Find("Sources");
            if (holder == null)
            {
                var h = new GameObject("Sources");
                h.transform.SetParent(root.transform, false);
                holder = h.transform;
            }
            const int voices = 12;
            var sfx = so.FindProperty("sfxSources");
            if (sfx.arraySize < voices)
            {
                int from = sfx.arraySize;
                sfx.arraySize = voices;
                for (int i = from; i < voices; i++) sfx.GetArrayElementAtIndex(i).objectReferenceValue = Src(holder, "Sfx " + i.ToString("00"));
            }
            // nguồn tiếng nền cũ (nay đặt trong scene Beach / Ice): bỏ; "Motor A" cũ dùng lại làm "Motor"
            foreach (var n in new[] { "Shore A", "Shore B", "Sea A", "Sea B", "Wind A", "Wind B", "Motor B" })
            {
                var old = holder.Find(n);
                if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            var motorA = holder.Find("Motor A");
            if (motorA != null && holder.Find("Motor") == null) motorA.name = "Motor";
            var motorT = holder.Find("Motor");
            var motorP = so.FindProperty("motorSource");
            if (motorP.objectReferenceValue == null && motorT != null) motorP.objectReferenceValue = motorT.GetComponent<AudioSource>();
            Fill(so.FindProperty("musicSourceA"), holder, "Music A");
            Fill(so.FindProperty("musicSourceB"), holder, "Music B");
            Fill(motorP, holder, "Motor");
            // đầu ra: nhạc → "Bai nhac" (có -6 dB và Duck Volume), máy thuyền → "Sfx"
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>("Assets/Data/Audio/GameMixer.mixer");
            if (mixer != null)
            {
                var music = mixer.FindMatchingGroups("Master/Music/Bai nhac");
                var sfxG = mixer.FindMatchingGroups("Master/Sfx");
                foreach (var key in new[] { "musicSourceA", "musicSourceB" })
                    if (so.FindProperty(key).objectReferenceValue is AudioSource m && music.Length > 0) m.outputAudioMixerGroup = music[0];
                if (motorP.objectReferenceValue is AudioSource ms && sfxG.Length > 0) ms.outputAudioMixerGroup = sfxG[0];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, AudioPrefab);
            Debug.Log("[BienDao] GameAudio.prefab: đã đặt " + voices + " nguồn Sfx + 2 nhạc + 1 máy thuyền dưới 'Sources'. Tiếng nền và hải âu đặt trong scene.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static void Fill(SerializedProperty p, Transform holder, string name)
    {
        if (p.objectReferenceValue == null) p.objectReferenceValue = Src(holder, name);
    }

    static AudioSource Src(Transform holder, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(holder, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = false; s.spatialBlend = 0f; s.dopplerLevel = 0f;   // y hệt NewSource cũ
        return s;
    }
}
