using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using Beach;

/// <summary>
/// Menu BienDao/Đưa vào scene/Âm thanh (thư viện + prefab):
///  1. Assets/Data/Audio/AudioLibrary.asset – thêm mục CÒN THIẾU cho mỗi giá trị enum Sfx:
///     container = Assets/Data/Audio/Containers/Sfx_&lt;Tên&gt;.asset (nếu có), nhóm Mixer = Sfx.
///  2. Prefab Assets/Prefabs/Audio/GameAudio (gắn thư viện) và gán vào BeachGame → Âm thanh.
/// AN TOÀN KHI CHẠY LẠI: mục / ô đã có thì giữ nguyên chỉnh tay.
/// Độ to, cao độ, biến thể: chỉnh trong từng Audio Random Container; mức nhóm, hạ nhạc, Snapshot: trong cửa sổ Audio Mixer.
/// </summary>
static class AudioLibraryBuilder
{
    const string LibPath = "Assets/Data/Audio/AudioLibrary.asset";
    const string PrefabDir = "Assets/Prefabs/Audio";
    const string PrefabPath = PrefabDir + "/GameAudio.prefab";
    const string Containers = "Assets/Data/Audio/Containers/";
    const string Music = "Assets/Data/Audio/Music/";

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
            lib.tracks = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(Music + "music_1.ogg"), AssetDatabase.LoadAssetAtPath<AudioClip>(Music + "music_2.ogg") };
            made.Add("2 bài nhạc");
        }
        AudioMixerGroup sfxGroup = null;
        if (lib.mixer != null) { var g = lib.mixer.FindMatchingGroups("Master/Sfx"); if (g.Length > 0) sfxGroup = g[0]; }
        var list = new List<AudioLibrary.SfxEntry>(lib.effects ?? new AudioLibrary.SfxEntry[0]);
        int added = 0;
        foreach (Beach.Sfx id in Enum.GetValues(typeof(Beach.Sfx)))
        {
            if (lib.Find(id) != null) continue;
            var sound = AssetDatabase.LoadAssetAtPath<AudioResource>(Containers + "Sfx_" + id + ".asset");
            if (sound == null) Debug.LogWarning("[BienDao] Chưa có container " + Containers + "Sfx_" + id + ".asset – tạo bằng Create → Audio → Audio Random Container rồi kéo vào AudioLibrary.");
            list.Add(new AudioLibrary.SfxEntry { id = id, name = id.ToString(), sound = sound, output = sfxGroup });
            added++;
        }
        lib.effects = list.ToArray();
        if (added > 0) made.Add(added + " hiệu ứng");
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
        Debug.Log("[BienDao] Âm thanh: " + (made.Count > 0 ? "đã tạo / bổ sung " + string.Join(", ", made) : "đủ cả rồi, không đổi gì") + ".");
    }
}
