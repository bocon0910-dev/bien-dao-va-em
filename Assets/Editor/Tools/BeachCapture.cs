using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Công cụ chụp ảnh màn chơi để kiểm tra hình ảnh (chạy được cả ở batchmode):
///   Unity.exe -batchmode -projectPath . -executeMethod BeachCapture.Run -captureOut "thư_mục"
/// Mở scene Beach, vào Play, dịch nhân vật tới vài chỗ rồi chụp khung hình 180x320.
/// </summary>
[InitializeOnLoad]
public static class BeachCapture
{
    const string Key = "BeachCapture.Out";
    static readonly Vector2[] Spots =
    {
        new Vector2(112, 372),   // giữa bãi (lửa trại)
        new Vector2(176, 62),    // đầu bến chính – sát mép trên bản đồ
        new Vector2(226, 134),   // hiên nhà bè
        new Vector2(8, 300),     // sát mép trái bãi
    };

    static int frame, shot;

    static BeachCapture()
    {
        if (!string.IsNullOrEmpty(SessionState.GetString(Key, "")))
            EditorApplication.update += Tick;
    }

    public static void Run()
    {
        string outDir = "Temp/BeachCapture";
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-captureOut") outDir = args[i + 1];
        Directory.CreateDirectory(outDir);

        foreach (var n in new[] { "Beach/WaterLit", "Beach/WaterGlints" })
        {
            var s = Shader.Find(n);
            Debug.Log($"[BeachCapture] shader {n}: {(s == null ? "KHÔNG TÌM THẤY" : s.isSupported ? "OK" : "KHÔNG HỖ TRỢ")}");
        }

        SessionState.SetString(Key, outDir);
        EditorSceneManager.OpenScene("Assets/Scenes/Beach.unity");
        frame = 0; shot = 0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        frame++;
        var player = UnityEngine.Object.FindAnyObjectByType<Beach.PlayerController>();
        if (player == null || frame < 20) return;

        int local = frame - 20 - shot * 40;
        if (local == 0)
        {
            typeof(Beach.PlayerController).GetField("pos", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, Spots[shot]);
        }
        else if (local == 4)
        {
            var follow = Camera.main.GetComponent<Beach.CameraFollow>();
            follow.SnapToTarget();
        }
        else if (local == 30)
        {
            Capture(SessionState.GetString(Key, "Temp/BeachCapture"), shot);
            shot++;
            if (shot >= Spots.Length)
            {
                SessionState.EraseString(Key);
                EditorApplication.update -= Tick;
                Debug.Log("[BeachCapture] xong");
                EditorApplication.Exit(0);
            }
        }
    }

    static void Capture(string outDir, int index)
    {
        var cam = Camera.main;
        var ppc = cam.GetComponent<PixelPerfectCamera>();
        if (ppc != null) ppc.enabled = false;
        float oldSize = cam.orthographicSize;
        cam.orthographicSize = Beach.BeachLayout.RefH / 2f / Beach.BeachLayout.PPU;

        var rt = new RenderTexture(Beach.BeachLayout.RefW, Beach.BeachLayout.RefH, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        cam.targetTexture = null;
        RenderTexture.active = null;
        cam.orthographicSize = oldSize;
        if (ppc != null) ppc.enabled = true;

        // phóng to x3 để dễ xem
        const int S = 3;
        var big = new Texture2D(tex.width * S, tex.height * S, TextureFormat.RGB24, false);
        var src = tex.GetPixels32();
        var dst = new Color32[big.width * big.height];
        for (int y = 0; y < big.height; y++)
            for (int x = 0; x < big.width; x++)
                dst[y * big.width + x] = src[(y / S) * tex.width + x / S];
        big.SetPixels32(dst);
        string path = Path.Combine(outDir, $"shot{index}.png");
        File.WriteAllBytes(path, big.EncodeToPNG());
        Debug.Log("[BeachCapture] đã lưu " + path);
        UnityEngine.Object.DestroyImmediate(rt);
    }
}
