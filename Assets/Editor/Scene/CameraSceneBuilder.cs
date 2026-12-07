using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// <summary>
/// Menu BienDao/Dựng lại (đã chạy)/Camera + ánh sáng + viền tối: đặt vào scene đang mở
///  • Main Camera: Pixel Perfect Camera + CameraFollow (chỉnh độ bám / khung hình trong Inspector).
///  • Main Camera → Vignette: ô trắng Assets/Art/Camera/VignetteQuad.png + Material Assets/Art/Camera/Vignette.mat
///    (shader Beach/Vignette – chỉnh màu, độ tối, độ dày viền, số nấc dither ngay trên Material).
///  • Global Light 2D (màu đêm chỉnh ở BeachGame → Ánh sáng đêm, vì Đảo Dừa / Đảo Băng khác màu).
/// AN TOÀN KHI CHẠY LẠI: chỉ thêm thứ còn thiếu, không đổi thông số bạn đã chỉnh.
/// </summary>
static class CameraSceneBuilder
{
    const string Dir = "Assets/Art/Camera";
    const string QuadPath = Dir + "/VignetteQuad.png";
    const string MatPath = Dir + "/Vignette.mat";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Camera + ánh sáng + viền tối")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var added = new System.Collections.Generic.List<string>();

        // ---------- Camera ----------
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Undo.RegisterCreatedObjectUndo(go, "Main Camera");
            cam = go.AddComponent<Camera>();
            added.Add("Main Camera");
        }
        if (cam.GetComponent<PixelPerfectCamera>() == null)
        {
            // lần đầu: đặt thông số chuẩn (về sau chỉnh tay trong Inspector, menu không đụng tới nữa)
            Undo.RecordObject(cam, "Camera");
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(6, 9, 20, 255);
            cam.transform.position = new Vector3(0, 0, -10);
            var ppc = Undo.AddComponent<PixelPerfectCamera>(cam.gameObject);
            ppc.assetsPPU = BeachLayout.PPU;
            ppc.refResolutionX = BeachLayout.BaseW;
            ppc.refResolutionY = 400;                 // lúc chạy BeachGame tự đặt theo màn hình máy
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            added.Add("Pixel Perfect Camera");
        }
        if (cam.GetComponent<CameraFollow>() == null) { Undo.AddComponent<CameraFollow>(cam.gameObject); added.Add("CameraFollow"); }

        // ---------- Vignette ----------
        if (cam.GetComponentInChildren<VignetteFit>(true) == null)
        {
            var quad = EnsureQuad();
            var mat = EnsureMaterial();
            var v = new GameObject("Vignette");
            Undo.RegisterCreatedObjectUndo(v, "Vignette");
            v.transform.SetParent(cam.transform, false);
            v.transform.localPosition = new Vector3(0, 0, 10);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = quad;
            sr.sharedMaterial = mat;
            sr.sortingOrder = BeachLayout.OrderVignette;
            v.AddComponent<VignetteFit>();
            added.Add("Vignette");
        }

        // ---------- Global Light 2D ----------
        Light2D global = null;
        foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            if (l.lightType == Light2D.LightType.Global) { global = l; break; }
        if (global == null)
        {
            var go = new GameObject("Global Light 2D");
            Undo.RegisterCreatedObjectUndo(go, "Global Light 2D");
            global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            var game = Object.FindAnyObjectByType<BeachGame>();
            if (game != null) { global.color = game.ambientColor; global.intensity = game.ambientIntensity; }
            added.Add("Global Light 2D");
        }

        var scene = cam.gameObject.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeObject = cam.gameObject;
        Debug.Log("[BienDao] Camera + ánh sáng + viền tối: " + (added.Count > 0 ? "đã thêm " + string.Join(", ", added) : "đủ cả rồi, không đổi gì")
                  + ". Chỉnh viền tối ở " + MatPath + ".");
    }

    /// Ô trắng 4×4 px cho shader vẽ lên (không gộp atlas để UV phủ trọn 0..1).
    static Sprite EnsureQuad()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art", "Camera");
        string full = Path.Combine(Application.dataPath, QuadPath.Substring("Assets/".Length));
        if (!File.Exists(full))
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(QuadPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(QuadPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = BeachLayout.PPU;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(QuadPath);
    }

    static Material EnsureMaterial()
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (m != null) return m;
        var sh = Shader.Find("Beach/Vignette");
        if (sh == null) { Debug.LogError("[BienDao] Không thấy shader Beach/Vignette (Assets/Resources/Shaders/Vignette.shader)."); return null; }
        m = new Material(sh);
        AssetDatabase.CreateAsset(m, MatPath);
        return m;
    }
}
