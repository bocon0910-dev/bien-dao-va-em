using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Xuất hình ngoài khơi (kỳ quan, hải đăng): bộ xương Mosasaurus, xác tàu, rương, xoáy nước, vòng vàng, icon rương
/// → Assets/Art/Offshore/Wonders (+ Bones) + Assets/Resources/Offshore/Wonders.asset; đảo hải đăng (nền đảo, tháp, Lão Khải,
/// lửa trại, icon hải đăng, khuôn đèn) → Assets/Art/Offshore/Lighthouse + Assets/Resources/Offshore/Lighthouse.asset.
/// Chân dung Lão Khải (QuestUI.Talk nhận PixelCanvas) vẫn vẽ bằng code.
static class OffshoreArtBuilder
{
    const string Dir = "Assets/Art/Offshore";
    const string LightDir = "Assets/Art/Lights";
    const string DataDir = "Assets/Resources/Offshore";
    const int Tile = 256;      // khớp SeaWonders.Tile

    [MenuItem("BienDao/Dựng lại (đã chạy)/Xuất hình ngoài khơi (kỳ quan, hải đăng)")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(Dir + "/Wonders"); Folder(Dir + "/Bones"); Folder(Dir + "/Lighthouse"); Folder(DataDir); Folder(LightDir);
            EditorUtility.DisplayProgressBar("Ngoài khơi", "Kỳ quan…", 0.1f);
            BuildWonders();
            EditorUtility.DisplayProgressBar("Ngoài khơi", "Đảo hải đăng…", 0.8f);
            BuildLighthouse();
            ArtBaker.EnsureAtlas(Dir + "/Wonders/Wonders.spriteatlas", Dir + "/Wonders");
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Đã xuất hình ngoài khơi: Assets/Art/Offshore + Assets/Resources/Offshore.");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    static void BuildWonders()
    {
        var a = LoadOrCreate(DataDir + "/Wonders.asset");
        string d = Dir + "/Wonders";

        // bộ xương: cắt ô 256×256 như SeaWonders.BuildSkeleton, bỏ ô trống
        var b = MosaArt.Bounds;
        int nx = Mathf.CeilToInt(b.width / (float)Tile), ny = Mathf.CeilToInt(b.height / (float)Tile);
        var tiles = new List<Sprite>();
        var pos = new List<Vector2Int>();
        for (int ty = 0; ty < ny; ty++)
            for (int tx = 0; tx < nx; tx++)
            {
                EditorUtility.DisplayProgressBar("Ngoài khơi", "Bộ xương " + (ty * nx + tx + 1) + "/" + (nx * ny), 0.1f + 0.6f * (ty * nx + tx) / (float)(nx * ny));
                int ox = b.x + tx * Tile, oy = b.y + ty * Tile;
                var c = new PixelCanvas(Tile, Tile);
                MosaArt.Render(c, ox, oy);
                if (!SeaWonders.Crop(c, out var crop, out int cx, out int cy)) continue;
                tiles.Add(ArtBaker.Bake(crop.ToSprite(0f, 0f), Dir + "/Bones/Bone_" + tx + "_" + ty + ".png"));
                pos.Add(new Vector2Int(ox + cx, oy + cy));
            }
        a.boneTiles = tiles.ToArray();
        a.bonePos = pos.ToArray();

        a.wreck = ArtBaker.Bake(BeachArt.Wreck().ToSprite(BeachArt.WreckW / 2f, BeachArt.WreckH / 2f), d + "/Wreck.png");
        a.chestClosedA = ArtBaker.Bake(BeachArt.WreckChest(false, 0).ToSprite(7f, 13f), d + "/WreckChest_ClosedA.png");
        a.chestClosedB = ArtBaker.Bake(BeachArt.WreckChest(false, 1).ToSprite(7f, 13f), d + "/WreckChest_ClosedB.png");
        a.chestOpen = ArtBaker.Bake(BeachArt.WreckChest(true, 0).ToSprite(7f, 13f), d + "/WreckChest_Open.png");

        a.whirl = new Sprite[8];
        for (int i = 0; i < 8; i++)
            a.whirl[i] = ArtBaker.Bake(BeachArt.Whirlpool(i, 8, 1f).ToSprite(BeachArt.WhirlR + 2f, BeachArt.WhirlR / 2f + 2f), d + "/Whirlpool_" + i + ".png");
        a.whirlWarn = new Sprite[6];
        for (int i = 0; i < 6; i++)
            a.whirlWarn[i] = ArtBaker.Bake(BeachArt.WhirlWarn(i / 6f).ToSprite(BeachArt.WhirlR + 2f, BeachArt.WhirlR / 2f + 2f), d + "/WhirlWarn_" + i + ".png");
        a.treasureRing = new Sprite[8];
        for (int i = 0; i < 8; i++)
            a.treasureRing[i] = ArtBaker.Bake(BeachArt.TreasureRing(i, 8, 0.5f + 0.5f * Mathf.Sin(i * Mathf.PI * 2f / 8))
                                              .ToSprite(BeachArt.TreasureRX + 4f, BeachArt.TreasureRY + 4f), d + "/TreasureRing_" + i + ".png");
        a.chestIcon = new Sprite[BeachArt.IconFrames];
        for (int i = 0; i < a.chestIcon.Length; i++)
            a.chestIcon[i] = ArtBaker.Bake(BeachArt.ChestIcon(i).ToSprite(BeachArt.ChestIconW / 2f, BeachArt.ChestIconH / 2f), d + "/ChestIcon_" + i + ".png");
        EditorUtility.SetDirty(a);
    }

    static void BuildLighthouse()
    {
        var a = LoadOrCreate(DataDir + "/Lighthouse.asset");
        string d = Dir + "/Lighthouse";
        a.isleGround = ArtBaker.Bake(BeachArt.IsleGround().ToSprite(0f, 0f), d + "/IsleGround.png");
        a.tower = ArtBaker.Bake(BeachArt.Tower().ToSprite(BeachArt.TowerW / 2f, BeachArt.TowerH), d + "/Tower.png");
        a.khai = new Sprite[3];
        for (int i = 0; i < 3; i++) a.khai[i] = ArtBaker.Bake(BeachArt.Khai(i).ToSprite(BeachArt.KhaiW / 2f, BeachArt.KhaiH), d + "/Khai_" + i + ".png");
        a.campfire = new Sprite[3];
        for (int i = 0; i < 3; i++) a.campfire[i] = ArtBaker.Bake(BeachArt.Campfire(i).ToSprite(6f, 14f), d + "/Campfire_" + i + ".png");
        a.lighthouseIcon = new Sprite[BeachArt.LighthouseIconFrames];
        for (int i = 0; i < a.lighthouseIcon.Length; i++)
            a.lighthouseIcon[i] = ArtBaker.Bake(BeachArt.LighthouseIcon(i).ToSprite(BeachArt.LighthouseIconW / 2f, BeachArt.LighthouseIconH / 2f), d + "/LighthouseIcon_" + i + ".png");
        a.fireCookie = ArtBaker.Bake(BeachArt.LightCookie(28), LightDir + "/LightCookie28.png");
        EditorUtility.SetDirty(a);
    }

    static OffshoreArtAsset LoadOrCreate(string path)
    {
        var a = AssetDatabase.LoadAssetAtPath<OffshoreArtAsset>(path);
        if (a != null) return a;
        a = ScriptableObject.CreateInstance<OffshoreArtAsset>();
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
