using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;

/// Menu BienDao/Dựng lại (đã chạy)/Mặt biển → bảng màu + vật liệu:
///  - Assets/Art/Water/WaterPalette.png (16×2 px, màu = màu cũ trong shader) – mở bằng Aseprite tô lại là cả biển đổi theo.
///    KHÔNG ghi đè nếu file đã có (giữ chỉnh tay); muốn về mặc định thì xoá file rồi chạy lại.
///  - Assets/Art/Water/Water.mat (Beach/WaterLit) + WaterGlints.mat (Beach/WaterGlints).
///  - Gán cả ba vào WaterSurface của bản đồ trong scene.
static class WaterBuilder
{
    const string Dir = "Assets/Art/Water";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Mặt biển → bảng màu + vật liệu")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null || map.water == null) { EditorUtility.DisplayDialog("Chưa có bản đồ", "Không thấy WaterSurface trong bản đồ (World).", "OK"); return; }
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art", "Water");

        string palPath = Dir + "/WaterPalette.png";
        string full = Path.Combine(Application.dataPath, palPath.Substring("Assets/".Length));
        if (!File.Exists(full))
        {
            var tex = new Texture2D(16, 2, TextureFormat.RGBA32, false);
            var px = new Color32[32];
            // ảnh vẽ từ trên xuống: hàng 0 của bảng = hàng TRÊN của PNG (y = 1 trong texture)
            for (int i = 0; i < 32; i++)
            {
                int row = i / 16, x = i % 16;
                px[(1 - row) * 16 + x] = WaterSurface.DefaultPalette[i];
            }
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(full, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(palPath, ImportAssetOptions.ForceUpdate);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(palPath);
        imp.textureType = TextureImporterType.Default;
        imp.isReadable = true;                       // WaterSurface đọc từng ô màu
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.sRGBTexture = true;
        imp.SaveAndReimport();
        var palette = AssetDatabase.LoadAssetAtPath<Texture2D>(palPath);

        var water = Mat(Dir + "/Water.mat", "Beach/WaterLit");
        var glint = Mat(Dir + "/WaterGlints.mat", "Beach/WaterGlints");

        var so = new SerializedObject(map.water);
        so.FindProperty("palette").objectReferenceValue = palette;
        so.FindProperty("waterMaterial").objectReferenceValue = water;
        so.FindProperty("glintMaterial").objectReferenceValue = glint;
        so.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        EditorSceneManager.SaveScene(map.gameObject.scene);
        Selection.activeObject = map.water.gameObject;
        EditorGUIUtility.PingObject(palette);
        Debug.Log("[BienDao] Mặt biển: WaterPalette.png + Water.mat + WaterGlints.mat, đã gán vào " + map.water.name + ".");
    }

    static Material Mat(string path, string shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        var sh = Shader.Find(shader);
        if (sh == null) { Debug.LogError("[BienDao] Không thấy shader " + shader); return null; }
        m = new Material(sh);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
