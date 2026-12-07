using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// <summary>
/// Menu BienDao/Đưa vào scene/Âm thanh (thư viện + prefab):
///  1. Assets/Resources/Audio/AudioLibrary.asset – điền các mục CÒN THIẾU từ bảng mặc định bên dưới
///     (độ to từng file đã đo bằng K-weighting; giá trị này chỉ dùng lúc tạo, về sau chỉnh trong Inspector).
///  2. Prefab Assets/Prefabs/Audio/GameAudio (gắn thư viện) và gán vào BeachGame → Âm thanh.
/// AN TOÀN KHI CHẠY LẠI: mục / ô đã có thì giữ nguyên chỉnh tay; chỉ thêm Sfx mới (khi code thêm giá trị vào enum Sfx).
/// </summary>
static class AudioLibraryBuilder
{
    const string LibPath = "Assets/Resources/Audio/AudioLibrary.asset";
    const string PrefabDir = "Assets/Prefabs/Audio";
    const string PrefabPath = PrefabDir + "/GameAudio.prefab";
    const string Sfx = "Assets/Resources/Audio/Sfx/";
    const string Music = "Assets/Resources/Audio/Music/";

    // ---------- giá trị khởi tạo (đo độ to từng file → mục tiêu theo nhóm) ----------
    static readonly Dictionary<string, float> Gain = new Dictionary<string, float>
    {
        { "amb_ice", 0.519f }, { "amb_sea", 0.692f }, { "amb_shore", 0.631f }, { "bite", 0.75f }, { "boat_hit", 0.741f },
        { "cast", 0.385f }, { "catch", 0.525f }, { "catch_rare", 0.661f }, { "chest_open", 0.771f }, { "coin", 0.347f },
        { "escape", 0.55f }, { "gull_1", 0.219f }, { "gull_2", 0.282f }, { "gull_3", 0.188f }, { "harpoon_hit", 0.668f },
        { "harpoon_throw", 0.442f }, { "jerk_1", 0.465f }, { "jerk_2", 0.463f }, { "motor_loop", 0.519f }, { "oar_1", 0.193f },
        { "oar_2", 0.193f }, { "plop", 0.507f }, { "purchase", 0.495f }, { "quest", 0.479f }, { "reel_1", 0.841f },
        { "reel_2", 0.646f }, { "reel_3", 0.61f }, { "splash_big", 0.537f }, { "splash_small", 0.531f },
        { "step_sand_1", 0.275f }, { "step_sand_2", 0.214f }, { "step_sand_3", 0.245f }, { "step_sand_4", 0.309f },
        { "step_snow_1", 0.2f }, { "step_snow_2", 0.263f }, { "step_snow_3", 0.214f }, { "step_snow_4", 0.204f },
        { "step_wood_1", 0.234f }, { "step_wood_2", 0.224f }, { "step_wood_3", 0.263f }, { "step_wood_4", 0.24f },
        { "ui_click", 0.447f }, { "ui_close", 0.234f }, { "ui_open", 0.272f },
    };

    /// Sfx → tên file (kết thúc "_" = nhiều biến thể _1.._8), độ lệch cao độ, độ to / cao độ chung.
    static readonly (Beach.Sfx id, string file, float pitchVar, float vol, float pitch)[] Defaults =
    {
        (Beach.Sfx.Cast, "cast", 0f, 1f, 1f), (Beach.Sfx.Plop, "plop", 0.05f, 1f, 1f),
        (Beach.Sfx.Nibble, "plop", 0.05f, 0.35f, 1.25f),          // phao rung: tiếng "tõm" nhỏ, cao
        (Beach.Sfx.Bite, "bite", 0f, 1f, 1f), (Beach.Sfx.Reel, "reel_", 0.06f, 1f, 1f), (Beach.Sfx.Jerk, "jerk_", 0.05f, 1f, 1f),
        (Beach.Sfx.SplashSmall, "splash_small", 0.08f, 1f, 1f), (Beach.Sfx.SplashBig, "splash_big", 0f, 1f, 1f),
        (Beach.Sfx.Catch, "catch", 0f, 1f, 1f), (Beach.Sfx.CatchRare, "catch_rare", 0f, 1f, 1f), (Beach.Sfx.Escape, "escape", 0f, 1f, 1f),
        (Beach.Sfx.UiClick, "ui_click", 0.03f, 1f, 1f), (Beach.Sfx.UiOpen, "ui_open", 0f, 1f, 1f), (Beach.Sfx.UiClose, "ui_close", 0f, 1f, 1f),
        (Beach.Sfx.Coin, "coin", 0.04f, 1f, 1f), (Beach.Sfx.Purchase, "purchase", 0f, 1f, 1f), (Beach.Sfx.Quest, "quest", 0f, 1f, 1f),
        (Beach.Sfx.Oar, "oar_", 0.06f, 1f, 1f), (Beach.Sfx.HarpoonThrow, "harpoon_throw", 0f, 1f, 1f),
        (Beach.Sfx.HarpoonHit, "harpoon_hit", 0f, 1f, 1f), (Beach.Sfx.BoatHit, "boat_hit", 0f, 1f, 1f),
        (Beach.Sfx.StepSand, "step_sand_", 0.08f, 1f, 1f), (Beach.Sfx.StepWood, "step_wood_", 0.06f, 1f, 1f),
        (Beach.Sfx.StepSnow, "step_snow_", 0.08f, 1f, 1f), (Beach.Sfx.Gull, "gull_", 0.05f, 1f, 1f),
        (Beach.Sfx.ChestOpen, "chest_open", 0f, 1f, 1f),
    };

    [MenuItem("BienDao/Đưa vào scene/Âm thanh (thư viện + prefab)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var made = new List<string>();

        // ---------- 1. thư viện ----------
        var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<AudioLibrary>();
            AssetDatabase.CreateAsset(lib, LibPath);
            made.Add(LibPath);
        }
        Undo.RecordObject(lib, "Thư viện âm thanh");
        if (lib.tracks == null || lib.tracks.Length == 0)
        {
            lib.tracks = new[] { Clip(Music + "music_1.ogg"), Clip(Music + "music_2.ogg") };
            made.Add("2 bài nhạc");
        }
        var list = new List<AudioLibrary.SfxEntry>(lib.effects ?? new AudioLibrary.SfxEntry[0]);
        int added = 0;
        foreach (Beach.Sfx id in Enum.GetValues(typeof(Beach.Sfx)))
        {
            if (lib.Find(id) != null) continue;
            int d = Array.FindIndex(Defaults, x => x.id == id);
            var e = new AudioLibrary.SfxEntry { id = id, name = id.ToString() };
            if (d >= 0)
            {
                e.clips = Clips(Defaults[d].file);
                e.pitchVariation = Defaults[d].pitchVar; e.volume = Defaults[d].vol; e.pitch = Defaults[d].pitch;
            }
            else e.clips = new AudioLibrary.SfxClip[0];   // Sfx mới chưa có file: kéo file vào trong Inspector
            list.Add(e); added++;
        }
        lib.effects = list.ToArray();
        if (added > 0) made.Add(added + " hiệu ứng");
        if (FillLoop(lib.shore, "amb_shore", 3f)) made.Add("sóng bờ");
        if (FillLoop(lib.sea, "amb_sea", 3f)) made.Add("biển khơi");
        if (FillLoop(lib.wind, "amb_ice", 3f)) made.Add("gió băng");
        if (FillLoop(lib.motor, "motor_loop", 0.25f)) made.Add("máy thuyền");
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();

        // ---------- 2. prefab ----------
        var prefab = AssetDatabase.LoadAssetAtPath<GameAudio>(PrefabPath);
        if (prefab == null)
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Audio");
            var go = new GameObject("GameAudio");
            var ga = go.AddComponent<GameAudio>();
            var so = new SerializedObject(ga);
            so.FindProperty("library").objectReferenceValue = lib;
            so.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath).GetComponent<GameAudio>();
            UnityEngine.Object.DestroyImmediate(go);
            made.Add(PrefabPath);
        }

        // ---------- 3. gán vào BeachGame ----------
        var game = UnityEngine.Object.FindAnyObjectByType<BeachGame>(FindObjectsInactive.Include);
        if (game != null)
        {
            var so = new SerializedObject(game);
            var p = so.FindProperty("audioPrefab");
            if (p.objectReferenceValue == null)
            {
                p.objectReferenceValue = prefab;
                so.ApplyModifiedProperties();
                EditorSceneManager.MarkSceneDirty(game.gameObject.scene);
                EditorSceneManager.SaveScene(game.gameObject.scene);
                made.Add("gán BeachGame → Âm thanh");
            }
        }
        else Debug.LogWarning("[BienDao] Không thấy BeachGame trong scene đang mở – chưa gán prefab âm thanh.");

        Selection.activeObject = lib;
        Debug.Log("[BienDao] Âm thanh: " + (made.Count > 0 ? "đã tạo / bổ sung " + string.Join(", ", made) : "đủ cả rồi, không đổi gì")
                  + ". Chỉnh mọi thông số ở " + LibPath + ".");
    }

    static AudioClip Clip(string path)
    {
        var c = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (c == null) Debug.LogWarning("[BienDao] Thiếu file âm thanh " + path);
        return c;
    }

    static AudioLibrary.SfxClip[] Clips(string file)
    {
        var r = new List<AudioLibrary.SfxClip>();
        if (file.EndsWith("_"))
        {
            for (int i = 1; i <= 8; i++)
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + file + i + ".ogg");
                if (c != null) r.Add(new AudioLibrary.SfxClip { clip = c, volume = Gain.TryGetValue(file + i, out var g) ? g : 0.5f });
            }
        }
        else
        {
            var c = Clip(Sfx + file + ".ogg");
            if (c != null) r.Add(new AudioLibrary.SfxClip { clip = c, volume = Gain.TryGetValue(file, out var g) ? g : 0.5f });
        }
        return r.ToArray();
    }

    static bool FillLoop(AudioLibrary.LoopSound s, string file, float xf)
    {
        if (s.clip != null) return false;
        s.clip = Clip(Sfx + file + ".ogg");
        s.volume = Gain.TryGetValue(file, out var g) ? g : 0.5f;
        s.crossfade = xf;
        return s.clip != null;
    }
}
