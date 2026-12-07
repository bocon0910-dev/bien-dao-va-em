using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Xuất hình thú dữ (cá mập…): mỗi loài (cá mập thường, đầu búa, trắng, hải cẩu, Greenland, orca) một tấm atlas PNG
/// (Assets/Art/Predators/Kinds/KindN.png) + PredatorArtAsset (Assets/Resources/Predators/KindN.asset, game tải theo loài).
/// Hình dùng chung (lao, thanh máu, mũi tên, dây kéo xác, phao tiêu) → PNG lẻ Assets/Art/Predators/Parts + Resources/Predators/Common.asset.
static class PredatorArtBuilder
{
    const string KindDir = "Assets/Art/Predators/Kinds";
    const string PartDir = "Assets/Art/Predators/Parts";
    const string LightDir = "Assets/Art/Lights";
    const string DataDir = "Assets/Resources/Predators";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Xuất hình thú dữ (cá mập…)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(KindDir); Folder(PartDir); Folder(LightDir); Folder(DataDir);
            for (int k = 0; k < Sharks.Kinds; k++)
            {
                EditorUtility.DisplayProgressBar("Xuất hình thú dữ", Sharks.KindNames[k], k / 7f);
                SaveKind(k);
            }
            EditorUtility.DisplayProgressBar("Xuất hình thú dữ", "Hình dùng chung", 0.9f);
            SaveCommon();
            ArtBaker.EnsureAtlas(PartDir + "/PredatorParts.spriteatlas", PartDir);
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Đã xuất hình thú dữ: Assets/Art/Predators + Assets/Resources/Predators.");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    struct Item { public PixelCanvas c; public Vector2 pivot; }

    static void SaveKind(int k)
    {
        var items = new List<Item>();
        Vector2 pw = BeachArt.PredPivot(k, BeachArt.PredSheetSwim), ps = BeachArt.PredPivot(k, BeachArt.PredSheetSurface),
                pb = BeachArt.PredPivot(k, BeachArt.PredSheetBite), pc = BeachArt.PredPivot(k, BeachArt.PredSheetCarcass);
        int nSwim = 3 * BeachArt.PredSwimFrames, nSurf = 3 * BeachArt.PredSurfaceFrames, nBite = BeachArt.PredBiteFrames;
        for (int t = -1; t <= 1; t++)
            for (int f = 0; f < BeachArt.PredSwimFrames; f++) items.Add(new Item { c = BeachArt.PredSwimCanvas(k, f, t, Sharks.SwimDepth), pivot = pw });
        for (int t = -1; t <= 1; t++)
            for (int f = 0; f < BeachArt.PredSurfaceFrames; f++) items.Add(new Item { c = BeachArt.PredSurfaceCanvas(k, f, t), pivot = ps });
        for (int f = 0; f < nBite; f++) items.Add(new Item { c = BeachArt.PredBiteCanvas(k, f, 1f), pivot = pb });
        for (int f = 0; f < nBite; f++) items.Add(new Item { c = BeachArt.PredBiteCanvas(k, f, 0.6f), pivot = pb });
        for (int t = -1; t <= 1; t++) items.Add(new Item { c = BeachArt.PredCarcassCanvas(k, t), pivot = pc });
        if (k == Sharks.Orca)
        {
            Vector2 pr = BeachArt.PredPivot(k, BeachArt.PredSheetBreach);
            for (int f = 0; f < BeachArt.PredBreachFrames; f++) items.Add(new Item { c = BeachArt.PredBreachCanvas(f), pivot = pr });
        }

        const int W = 1024, Pad = 2;
        var pos = new Vector2Int[items.Count];
        int sx = 0, sy = 0, shelf = 0;
        for (int i = 0; i < items.Count; i++)
        {
            int w = items[i].c.W + Pad, hh = items[i].c.H + Pad;
            if (sx + w > W) { sx = 0; sy += shelf; shelf = 0; }
            pos[i] = new Vector2Int(sx, sy);
            sx += w;
            if (hh > shelf) shelf = hh;
        }
        int H = sy + shelf;
        var buf = new Color32[W * H];
        for (int i = 0; i < items.Count; i++)
        {
            var c = items[i].c;
            for (int row = 0; row < c.H; row++)
                System.Array.Copy(c.Px, row * c.W, buf, (pos[i].y + row) * W + pos[i].x, c.W);
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels32(buf);
        tex.Apply(false, false);
        var rects = new Rect[items.Count];
        var pivots = new Vector2[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            rects[i] = new Rect(pos[i].x, pos[i].y, it.c.W, it.c.H);
            pivots[i] = new Vector2(it.pivot.x / it.c.W, (it.c.H - it.pivot.y) / it.c.H);
        }
        var sp = ArtBaker.BakeSheet(tex, rects, pivots, KindDir + "/Kind" + k + ".png", "Kind" + k);
        Object.DestroyImmediate(tex);

        var a = LoadOrCreate<PredatorArtAsset>(DataDir + "/Kind" + k + ".asset");
        int o = 0;
        a.swim = Take(sp, ref o, nSwim);
        a.surf = Take(sp, ref o, nSurf);
        a.bite = Take(sp, ref o, nBite);
        a.biteLow = Take(sp, ref o, nBite);
        a.carcass = Take(sp, ref o, 3);
        a.breach = k == Sharks.Orca ? Take(sp, ref o, BeachArt.PredBreachFrames) : new Sprite[0];
        EditorUtility.SetDirty(a);
    }

    static Sprite[] Take(Sprite[] src, ref int o, int n)
    {
        var r = new Sprite[n];
        for (int i = 0; i < n; i++) r[i] = src[o + i];
        o += n;
        return r;
    }

    static void SaveCommon()
    {
        var a = LoadOrCreate<PredatorArtAsset>(DataDir + "/Common.asset");
        var fly = BeachArt.HarpoonFlying();
        a.harpoonFly = new Sprite[fly.Length];
        for (int i = 0; i < fly.Length; i++) a.harpoonFly[i] = ArtBaker.Bake(fly[i], PartDir + "/HarpoonFly_" + i + ".png");
        var stuck = BeachArt.HarpoonStuck();
        a.harpoonStuck = new Sprite[2];
        for (int i = 0; i < 2; i++) a.harpoonStuck[i] = ArtBaker.Bake(stuck[i], PartDir + "/HarpoonStuck_" + i + ".png");
        var hp = BeachArt.SharkHpBar();
        a.hpBar = new Sprite[hp.Length];
        for (int i = 0; i < hp.Length; i++) a.hpBar[i] = ArtBaker.Bake(hp[i], PartDir + "/SharkHp_" + i + ".png");
        a.arrows = new Sprite[2 * Sharks.ArrowDirs];
        for (int c = 0; c < 2; c++)
            for (int d = 0; d < Sharks.ArrowDirs; d++)
                a.arrows[c * Sharks.ArrowDirs + d] = ArtBaker.Bake(Sharks.ArrowCanvas(d, c == 1).ToSprite(Sharks.ArrowSize / 2, Sharks.ArrowSize / 2), PartDir + "/Arrow_" + (c == 1 ? "Red" : "Yellow") + "_" + d + ".png");
        a.ropeDot = ArtBaker.Bake(Tow.RopeDotCanvas().ToSprite(1, 1), PartDir + "/TowRopeDot.png");
        a.buoyBody = new Sprite[2]; a.buoyLamp = new Sprite[2];
        for (int i = 0; i < 2; i++)
        {
            var body = BeachArt.Buoy(i == 0, out var lamp);
            string n = i == 0 ? "Red" : "Green";
            a.buoyBody[i] = ArtBaker.Bake(body, PartDir + "/Buoy_" + n + ".png");
            a.buoyLamp[i] = ArtBaker.Bake(lamp, PartDir + "/BuoyLamp_" + n + ".png");
        }
        a.buoyLightCookie = ArtBaker.Bake(BeachArt.LightCookie(22), LightDir + "/LightCookie22.png");
        EditorUtility.SetDirty(a);
    }

    static T LoadOrCreate<T>(string path) where T : ScriptableObject
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(a, path);
        return a;
    }

    static void Folder(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
