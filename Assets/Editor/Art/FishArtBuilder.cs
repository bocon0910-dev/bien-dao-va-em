using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Fishing;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Xuất hình cá (3 cỡ mỗi loài): mỗi loài 1 PNG Assets/Art/Fish/{Id}_{Ten}.png gồm 3 hình cá (nhỏ, vừa, lớn)
/// rồi các hình glow (nếu có), cùng Assets/Resources/Fishing/FishSprites.asset. Sửa tay PNG bằng Aseprite được
/// (giữ nguyên vị trí/kích thước ô, hoặc chỉnh trong Sprite Editor).
static class FishArtBuilder
{
    const string Dir = "Assets/Art/Fish";
    const string DataDir = "Assets/Resources/Fishing";
    const string AssetPath = DataDir + "/FishSprites.asset";
    const int Pad = 2;

    [MenuItem("BienDao/Dựng lại (đã chạy)/Xuất hình cá (3 cỡ mỗi loài)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var prevIsland = Islands.Current;
        var prevFilter = PixelCanvas.Filter;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(Dir); Folder(DataDir);
            var all = FishData.All;
            var asset = AssetDatabase.LoadAssetAtPath<FishSpriteAsset>(AssetPath);
            if (asset == null) { asset = ScriptableObject.CreateInstance<FishSpriteAsset>(); AssetDatabase.CreateAsset(asset, AssetPath); }
            asset.species = new FishSpriteAsset.Entry[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Xuất hình cá", all[i].Name, i / (float)all.Length);
                asset.species[i] = BakeSpecies(all[i]);
            }
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Đã xuất hình cá: " + Dir + " + " + AssetPath);
        }
        finally
        {
            ArtBaker.EndBatch();
            PixelCanvas.Filter = prevFilter;
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    static FishSpriteAsset.Entry BakeSpecies(FishSpecies sp)
    {
        const int N = FishSpriteAsset.Sizes;
        var lens = new[]
        {
            FishData.DisplayLength(sp.MinCm),
            FishData.DisplayLength((sp.MinCm + sp.MaxCm) * 0.5f),
            FishData.DisplayLength(sp.MaxCm)
        };
        var bodies = new PixelCanvas[N];
        var glows = new PixelCanvas[N];
        for (int i = 0; i < N; i++) bodies[i] = sp.Shape(lens[i], out glows[i]);

        // thứ tự ô: 3 thân, rồi các glow có hình
        var cells = new List<PixelCanvas>(bodies);
        var glowCell = new int[N];
        for (int i = 0; i < N; i++)
        {
            glowCell[i] = -1;
            if (glows[i] != null) { glowCell[i] = cells.Count; cells.Add(glows[i]); }
        }
        int w = Pad, h = 1;
        foreach (var c in cells) { w += c.W + Pad; if (c.H > h) h = c.H; }
        h += Pad * 2;
        var tex = PixelCanvas.NewTexture(w, h);
        tex.SetPixels32(new Color32[w * h]);
        var rects = new Rect[cells.Count];
        var pivots = new Vector2[cells.Count];
        int x = Pad;
        for (int i = 0; i < cells.Count; i++)
        {
            var c = cells[i];
            tex.SetPixels32(x, Pad, c.W, c.H, c.Px);
            rects[i] = new Rect(x, Pad, c.W, c.H);
            // pivot như FishData.Sized: ToSprite(W/2, H/2) theo pixel từ trên xuống
            pivots[i] = new Vector2((c.W / 2f) / c.W, (c.H - c.H / 2f) / c.H);
            x += c.W + Pad;
        }
        tex.Apply(false, false);

        string file = Dir + "/" + sp.Id + "_" + AsciiName(sp.Name) + ".png";
        var sprites = ArtBaker.BakeSheet(tex, rects, pivots, file, sp.Id + "_" + AsciiName(sp.Name));
        Object.DestroyImmediate(tex);

        var e = new FishSpriteAsset.Entry { name = sp.Name, lengths = lens };
        for (int i = 0; i < N; i++)
        {
            e.body[i] = sprites[i];
            e.glow[i] = glowCell[i] >= 0 ? sprites[glowCell[i]] : null;
        }
        return e;
    }

    static string AsciiName(string s)
    {
        var sb = new StringBuilder();
        bool up = true;
        foreach (char ch0 in s.Normalize(NormalizationForm.FormD))
        {
            char ch = ch0;
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (ch == 'đ') ch = 'd'; else if (ch == 'Đ') ch = 'D';
            if (!char.IsLetterOrDigit(ch) || ch > 127) { if (sb.Length > 0 && sb[sb.Length - 1] != '_') sb.Append('_'); up = true; continue; }
            sb.Append(up ? char.ToUpperInvariant(ch) : ch);
            up = false;
        }
        return sb.ToString().Trim('_');
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
