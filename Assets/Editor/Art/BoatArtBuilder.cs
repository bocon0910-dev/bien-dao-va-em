using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Pixel;
using Beach.EditorTools;

/// Menu BienDao/Dựng lại (đã chạy)/Xuất hình thuyền:
///  - Tàu máy (1 thuyền máy · 2 tàu cá lớn · 3 tàu phá băng): mỗi loại 1 tấm atlas PNG (Assets/Art/Boats/Ships/ShipN.png,
///    nhiều sprite = các lát theo độ sâu, 8 hướng) + ShipArtAsset (Assets/Resources/Boats/ShipN.asset). Game tải khi cần.
///  - Thuyền chèo, người ngồi, khói, bọt, cầu ván, khuôn đèn: PNG lẻ trong Assets/Art/Boats/Parts (gom Sprite Atlas)
///    + BoatArtAsset (Assets/Resources/Boats/BoatArt.asset).
/// Muốn đổi dáng tàu: sửa thông số mô hình trong code vẽ (BeachArt.Ships) rồi bấm xuất lại – không sửa tay từng lát.
static class BoatArtBuilder
{
    const string ShipDir = "Assets/Art/Boats/Ships";
    const string PartDir = "Assets/Art/Boats/Parts";
    const string LightDir = "Assets/Art/Lights";
    const string DataDir = "Assets/Resources/Boats";

    [MenuItem("BienDao/Dựng lại (đã chạy)/Xuất hình thuyền")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var prevIsland = Islands.Current;
        Islands.Current = IslandId.Beach;
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        try
        {
            Folder(ShipDir); Folder(PartDir); Folder(LightDir); Folder(DataDir);
            for (int t = 1; t < BoatTypes.All.Length; t++)
            {
                EditorUtility.DisplayProgressBar("Xuất hình thuyền", BoatTypes.All[t].Name, t / 5f);
                int tt = t;
                BeachArt.ShipSheetBake = (tex, rects, pivots) => ArtBaker.BakeSheet(tex, rects, pivots, ShipDir + "/Ship" + tt + ".png", "Ship" + tt);
                BeachArt.ShipSet set;
                try { set = BeachArt.MotorBoatSet(t); }
                finally { BeachArt.ShipSheetBake = null; }
                SaveShip(t, set);
            }

            EditorUtility.DisplayProgressBar("Xuất hình thuyền", "Thuyền chèo + phụ kiện", 0.85f);
            SaveParts();
            ArtBaker.EnsureAtlas(PartDir + "/BoatParts.spriteatlas", PartDir);
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Đã xuất hình thuyền: Assets/Art/Boats + Assets/Resources/Boats.");
        }
        finally
        {
            ArtBaker.EndBatch();
            Islands.Current = prevIsland;
            EditorUtility.ClearProgressBar();
        }
    }

    static void SaveShip(int t, BeachArt.ShipSet set)
    {
        var a = LoadOrCreate<ShipArtAsset>(DataDir + "/Ship" + t + ".asset");
        a.type = t;
        a.dirs = new ShipArtAsset.Dir[8];
        for (int d = 0; d < 8; d++)
        {
            var sl = set.slices[d];
            if (sl == null) continue;
            int n = sl.n;
            var dir = a.dirs[d] = new ShipArtAsset.Dir { n = n, y = (float[])sl.y.Clone(), hull = new Sprite[BeachArt.ShipFrames * n], glow = new Sprite[3 * n], wave = new Sprite[4] };
            for (int f = 0; f < BeachArt.ShipFrames; f++) for (int s = 0; s < n; s++) dir.hull[f * n + s] = sl.hull[f, s];
            for (int l = 0; l < 3; l++) for (int s = 0; s < n; s++) dir.glow[l * n + s] = sl.glow[l, s];
            for (int w = 0; w < 4; w++) dir.wave[w] = set.wave[d, w];
        }
        EditorUtility.SetDirty(a);
    }

    static void SaveParts()
    {
        var a = LoadOrCreate<BoatArtAsset>(DataDir + "/BoatArt.asset");
        string[] dirName = { "Down", "Up", "Right", "Left" };

        var rows = BeachArt.Boats();
        int F = BeachArt.BoatFrames;
        a.rowBoats = new Sprite[8 * F];
        for (int d = 0; d < 8; d++)
            for (int f = 0; f < F; f++)
                a.rowBoats[d * F + f] = ArtBaker.Bake(rows[d, f], PartDir + "/RowBoat_d" + d + "_f" + f + ".png");

        var seated = BeachArt.SeatedCharacter();
        a.seated = new Sprite[4];
        for (int d = 0; d < 4; d++) a.seated[d] = ArtBaker.Bake(seated[d], PartDir + "/Seated_" + dirName[d] + ".png");

        var thr = BeachArt.SeatedThrow();
        a.seatedThrow = new Sprite[8];
        for (int d = 0; d < 4; d++)
            for (int f = 0; f < 2; f++)
                a.seatedThrow[d * 2 + f] = ArtBaker.Bake(thr[d, f], PartDir + "/SeatedThrow_" + dirName[d] + "_" + f + ".png");

        a.smoke = ArtBaker.BakeFrames(BeachArt.ShipSmoke(), PartDir + "/ShipSmoke");
        a.foam = ArtBaker.BakeFrames(BeachArt.ShipFoam(), PartDir + "/ShipFoam");
        a.sideLightCookie = ArtBaker.Bake(BeachArt.LightCookie(13), LightDir + "/LightCookie13.png");
        a.mastLightCookie = ArtBaker.Bake(BeachArt.LightCookie(30), LightDir + "/LightCookie30.png");

        a.planks = new BoatArtAsset.Plank[BoatTypes.All.Length];
        for (int t = 1; t < BoatTypes.All.Length; t++)
        {
            int len = Boat.PlankLength(t), k = Boat.PlankStageCount;
            var st = new Sprite[k];
            for (int i = 0; i < k; i++)
            {
                int l = Mathf.Max(3, Mathf.RoundToInt(len * (i + 1f) / k));
                st[i] = ArtBaker.Bake(BeachArt.GangplankH(l), PartDir + "/Gangplank_" + l + ".png");
            }
            a.planks[t] = new BoatArtAsset.Plank { stages = st };
        }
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
