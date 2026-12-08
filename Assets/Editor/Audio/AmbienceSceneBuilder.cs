using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu BienDao/Đưa vào scene/Âm thanh → tiếng nền (Beach + Ice):
/// đặt object "Am thanh nen" vào scene Beach và Ice, mỗi tiếng nền là một AudioSource con (lặp, tự phát khi vào scene)
/// đi vào đúng nhóm con của Ambience trong GameMixer. Mức to nhỏ theo nơi đứng do Snapshot (Tren bo / Tren bien / Thuy cung) quyết định.
/// Hải âu (chỉ Đảo Dừa): 3 nguồn trái / giữa / phải dùng container Amb_Gull tự phát.
/// AN TOÀN KHI CHẠY LẠI: nguồn đã có (cùng tên) được đặt lại theo bảng dưới; object khác trong scene không bị đụng tới.
/// Sau khi tạo, chỉnh tay thoải mái trong Inspector – chạy lại menu sẽ ghi đè theo bảng.
/// </summary>
static class AmbienceSceneBuilder
{
    const string Mixer = "Assets/Data/Audio/GameMixer.mixer";
    const string Sfx = "Assets/Data/Audio/Sfx/";
    const string GullPath = "Assets/Data/Audio/Containers/Amb_Gull.asset";
    const string Root = "Am thanh nen";

    // tên object · tệp / container · nhóm Mixer (dưới Ambience) · lặp · độ to · trái phải
    static readonly (string name, string res, string group, bool loop, float vol, float pan)[] BeachRows =
    {
        ("Song bo", Sfx + "amb_shore.ogg", "Song bo", true, 0.63f, 0f),
        ("Bien khoi", Sfx + "amb_sea.ogg", "Bien khoi", true, 0.69f, 0f),
        ("Hai au trai", GullPath, "Hai au", false, 1f, -0.6f),
        ("Hai au giua", GullPath, "Hai au", false, 1f, 0f),
        ("Hai au phai", GullPath, "Hai au", false, 1f, 0.6f),
    };
    static readonly (string name, string res, string group, bool loop, float vol, float pan)[] IceRows =
    {
        ("Song bo", Sfx + "amb_shore.ogg", "Song bo", true, 0.28f, 0f),     // 0,63 × 0,45: sóng Đảo Băng nhỏ hơn
        ("Bien khoi", Sfx + "amb_sea.ogg", "Bien khoi", true, 0.42f, 0f),   // 0,69 × 0,6
        ("Gio", Sfx + "amb_ice.ogg", "Gio", true, 0.52f, 0f),
    };

    [MenuItem("BienDao/Đưa vào scene/Âm thanh → tiếng nền (Beach + Ice)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer);
        if (mixer == null) { Debug.LogError("[BienDao] Không thấy " + Mixer); return; }
        SetupGull();

        string back = SceneManager.GetActiveScene().path;
        Fill("Assets/Scenes/Beach.unity", BeachRows, mixer);
        Fill("Assets/Scenes/Ice.unity", IceRows, mixer);
        if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
    }

    /// Container hải âu tự phát: mỗi nguồn kêu ngẫu nhiên 15–45 giây một lần (3 nguồn → trung bình ~10 giây có một tiếng).
    static void SetupGull()
    {
        var c = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(GullPath);
        if (c == null) { Debug.LogError("[BienDao] Không thấy " + GullPath + " (nhân bản Sfx_Gull rồi đặt tên Amb_Gull)."); return; }
        var so = new SerializedObject(c);
        SetEnum(so, "m_TriggerMode", "Automatic");
        SetEnum(so, "m_AutomaticTriggerMode", "Pulse");
        SetEnum(so, "m_LoopMode", "Infinite");
        so.FindProperty("m_AutomaticTriggerTime").floatValue = 30f;
        so.FindProperty("m_AutomaticTriggerTimeRandomizationEnabled").boolValue = true;
        so.FindProperty("m_AutomaticTriggerTimeRandomizationRange").vector2Value = new Vector2(-15f, 15f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(c);
        AssetDatabase.SaveAssets();
    }

    static void SetEnum(SerializedObject so, string prop, string value)
    {
        var p = so.FindProperty(prop);
        if (p == null) { Debug.LogWarning("[BienDao] Amb_Gull: không có ô " + prop + " – đặt tay trong cửa sổ Audio Random Container."); return; }
        int i = Array.FindIndex(p.enumNames, n => string.Equals(n, value, StringComparison.OrdinalIgnoreCase));
        if (i >= 0) p.enumValueIndex = i;
        else Debug.LogWarning("[BienDao] Amb_Gull: ô " + prop + " không có giá trị '" + value + "' (có: " + string.Join(", ", p.enumNames) + ") – đặt tay.");
    }

    static void Fill(string scenePath, (string name, string res, string group, bool loop, float vol, float pan)[] rows, AudioMixer mixer)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject root = null;
        foreach (var go in scene.GetRootGameObjects()) if (go.name == Root) root = go;
        if (root == null) root = new GameObject(Root);

        foreach (var r in rows)
        {
            var t = root.transform.Find(r.name);
            var go = t != null ? t.gameObject : new GameObject(r.name);
            go.transform.SetParent(root.transform, false);
            var src = go.GetComponent<AudioSource>();
            if (src == null) src = go.AddComponent<AudioSource>();
            src.resource = AssetDatabase.LoadAssetAtPath<AudioResource>(r.res);
            if (src.resource == null) Debug.LogWarning("[BienDao] Thiếu " + r.res);
            var g = mixer.FindMatchingGroups("Master/Ambience/" + r.group);
            if (g.Length > 0) src.outputAudioMixerGroup = g[0];
            else Debug.LogWarning("[BienDao] GameMixer không có nhóm Ambience/" + r.group);
            src.playOnAwake = true;
            src.loop = r.loop;
            src.volume = r.vol;
            src.panStereo = r.pan;
            src.spatialBlend = 0f;              // tiếng 2D: không phụ thuộc vị trí camera
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[BienDao] " + scenePath + ": đã đặt " + rows.Length + " nguồn tiếng nền dưới '" + Root + "'.");
    }
}
