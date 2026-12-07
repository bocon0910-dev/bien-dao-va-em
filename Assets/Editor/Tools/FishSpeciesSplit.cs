using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Beach;
using Beach.Data;
using Beach.Fishing;

/// <summary>
/// Menu BienDao/Dữ liệu/Tách bảng cá thành mỗi loài một file  (CHẠY MỘT LẦN – chỉ khi bạn bấm).
///  1. Mỗi dòng của bảng cũ (FishDatabase → Bảng cũ) thành một file Assets/Data/Fish/<Tên>.asset.
///  2. Hình: cỡ LỚN NHẤT trong tấm PNG 3 cỡ cũ (Assets/Art/Fish/N_Ten.png) được tách thành PNG riêng
///     Assets/Art/Fish/Species/<Tên>.png (+ <Tên>_Glow.png nếu có lớp phát sáng) rồi gắn vào ô Hình của file loài.
///  3. FishDatabase → Species = các file mới (đúng thứ tự cũ), Legacy Order = như vậy (để đọc file lưu cũ), Bảng cũ xoá trống.
///  4. Prefab Systems: Fishing → Starter Epic / Starter Legend, Sharks → Hunted Species (6 thú săn) – chỉ điền ô trống.
/// Không xoá file cũ nào (tấm PNG 3 cỡ, FishSprites.asset) – xoá tay sau khi kiểm tra xong.
/// </summary>
static class FishSpeciesSplit
{
    const string DbPath = "Assets/Resources/Data/FishDatabase.asset";
    const string SheetAsset = "Assets/Resources/Fishing/FishSprites.asset";
    const string DataDir = "Assets/Data/Fish";
    const string ArtDir = "Assets/Art/Fish/Species";
    const string SystemsPrefab = "Assets/Prefabs/Shared/Systems.prefab";
    const int StarterEpicOld = 4, StarterLegendOld = 5;   // vị trí cũ: Cá Ngừ Vây Vàng, Cá Đèn Lồng

    [MenuItem("BienDao/Dữ liệu/Tách bảng cá thành mỗi loài một file", priority = 20)]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var db = AssetDatabase.LoadAssetAtPath<FishDatabase>(DbPath);
        if (db == null) { EditorUtility.DisplayDialog("Thiếu file", "Không thấy " + DbPath, "OK"); return; }
        if (db.oldTable == null || db.oldTable.Count == 0)
        {
            EditorUtility.DisplayDialog("Đã tách rồi", "Bảng cũ trong FishDatabase đang trống – các loài đã là file riêng trong " + DataDir + ".", "OK");
            Selection.activeObject = db;
            return;
        }
        var sheets = AssetDatabase.LoadAssetAtPath<FishSpriteAsset>(SheetAsset);
        if (!EditorUtility.DisplayDialog("Tách bảng cá",
                "Tạo " + db.oldTable.Count + " file loài cá trong " + DataDir + " và " + db.oldTable.Count + " PNG một hình trong " + ArtDir +
                ".\nFishDatabase sẽ chuyển sang danh sách các file này. File cũ không bị xoá.", "Tách", "Huỷ")) return;

        Dir(DataDir); Dir(ArtDir);
        var made = new List<FishSpeciesAsset>();
        var log = new List<string>();
        var usedNames = new HashSet<string>();
        try
        {
            AssetDatabase.StartAssetEditing();
            for (int i = 0; i < db.oldTable.Count; i++)
            {
                var e = db.oldTable[i];
                EditorUtility.DisplayProgressBar("Tách bảng cá", e.name, i / (float)db.oldTable.Count);
                // ghép hình theo TÊN loài (không theo số thứ tự – bảng và tấm hình cũ có thể lệch nhau)
                FishSpriteAsset.Entry entry = null;
                if (sheets != null) foreach (var s in sheets.species) if (s != null && s.name == e.name) { entry = s; break; }
                string fileName = FileNameFor(entry, e.name, i, usedNames);
                // PNG một hình (cỡ lớn nhất)
                string png = WriteLargest(entry != null ? entry.body : null, ArtDir + "/" + fileName + ".png");
                string glowPng = WriteLargest(entry != null ? entry.glow : null, ArtDir + "/" + fileName + "_Glow.png");
                if (png == null) log.Add("THIẾU HÌNH: " + e.name + " – kéo PNG vào ô Hình của file loài.");
                made.Add(null);
                pending.Add((i, e, fileName, png, glowPng));
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            EditorUtility.ClearProgressBar();
        }

        // nhập PNG mới đúng chuẩn pixel art, rồi tạo file loài
        AssetDatabase.Refresh();
        foreach (var (i, e, fileName, png, glowPng) in pending)
        {
            var a = ScriptableObject.CreateInstance<FishSpeciesAsset>();
            a.key = fileName.ToLowerInvariant();
            a.displayName = e.name;
            a.rarity = e.rarity; a.zone = e.zone; a.weight = e.weight;
            a.minCm = e.minCm; a.maxCm = e.maxCm; a.kgAtMax = e.kgAtMax;
            a.biteWindow = e.biteWindow; a.minPrice = e.minPrice; a.pricePerKg = e.pricePerKg;
            a.strength = e.strength; a.giant = e.giant; a.huntPrice = e.huntPrice; a.info = e.info;
            a.sprite = png != null ? ImportSprite(png) : null;
            a.glow = glowPng != null ? ImportSprite(glowPng) : null;
            string path = DataDir + "/" + fileName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) path = AssetDatabase.GenerateUniqueAssetPath(path);
            AssetDatabase.CreateAsset(a, path);
            made[i] = a;
        }
        pending.Clear();

        Undo.RecordObject(db, "Tách bảng cá");
        db.species = new List<FishSpeciesAsset>(made);
        db.legacyOrder = new List<FishSpeciesAsset>(made);
        var hunted = new List<FishSpeciesAsset>();
        for (int i = 0; i < db.oldTable.Count; i++) if (db.oldTable[i].huntPrice > 0) hunted.Add(made[i]);
        db.oldTable = new List<FishEntry>();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();

        // ô trên prefab Systems
        WireSystems(made.Count > StarterLegendOld ? made[StarterEpicOld] : null, made.Count > StarterLegendOld ? made[StarterLegendOld] : null, hunted, log);

        Debug.Log("[BienDao] Tách bảng cá: " + made.Count + " file loài trong " + DataDir + ", hình trong " + ArtDir + "." +
                  (log.Count > 0 ? "\n  " + string.Join("\n  ", log) : ""));
        Selection.activeObject = db;
        EditorGUIUtility.PingObject(db);
    }

    static readonly List<(int, FishEntry, string, string, string)> pending = new List<(int, FishEntry, string, string, string)>();

    // ---------------------------------------------------------------------
    /// Tên file từ tấm PNG cũ ("12_Ca_Thu" → "Ca_Thu"); không có thì từ tên loài bỏ dấu.
    static string FileNameFor(FishSpriteAsset.Entry entry, string name, int i, HashSet<string> used)
    {
        string n = null;
        var s = entry != null && entry.body != null && entry.body.Length > 0 ? entry.body[0] : null;
        if (s != null)
        {
            n = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(s));
            int u = n.IndexOf('_');
            if (u > 0 && int.TryParse(n.Substring(0, u), out _)) n = n.Substring(u + 1);
        }
        if (string.IsNullOrEmpty(n)) n = Ascii(name);
        if (string.IsNullOrEmpty(n)) n = "Ca_" + i;
        string b = n; int k = 2;
        while (!used.Add(n)) n = b + "_" + k++;
        return n;
    }

    static string Ascii(string s)
    {
        string d = s.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder();
        foreach (char c in d)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            char o = c == 'đ' ? 'd' : c == 'Đ' ? 'D' : c;
            if (char.IsLetterOrDigit(o) && o < 128) sb.Append(o); else if (o == ' ' || o == '-') sb.Append('_');
        }
        return sb.ToString();
    }

    /// Cắt hình lớn nhất (theo bề ngang) trong mảng sprite ra PNG riêng. null = không có hình.
    static string WriteLargest(Sprite[] arr, string outPath)
    {
        if (arr == null) return null;
        Sprite best = null;
        foreach (var s in arr) if (s != null && (best == null || s.rect.width * s.rect.height > best.rect.width * best.rect.height)) best = s;
        if (best == null) return null;
        if (File.Exists(outPath)) return outPath;                 // đã có (có thể đã vẽ tay) → giữ nguyên
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(best)));   // đọc thẳng file PNG (không cần Read/Write)
        var r = best.rect;
        int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y), w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
        var dst = new Texture2D(w, h, TextureFormat.RGBA32, false);
        dst.SetPixels(src.GetPixels(x0, y0, w, h));
        dst.Apply();
        File.WriteAllBytes(outPath, dst.EncodeToPNG());
        Object.DestroyImmediate(src); Object.DestroyImmediate(dst);
        return outPath;
    }

    /// Chuẩn pixel art: Sprite một hình, 16 px/đơn vị, Point, không nén, không mipmap, tâm giữa.
    static Sprite ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        var st = new TextureImporterSettings(); ti.ReadTextureSettings(st);
        st.spriteAlignment = (int)SpriteAlignment.Center; st.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(st);
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void WireSystems(FishSpeciesAsset epic, FishSpeciesAsset legend, List<FishSpeciesAsset> hunted, List<string> log)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(SystemsPrefab) == null) { log.Add("không thấy " + SystemsPrefab + " – gán Starter / Hunted Species bằng tay."); return; }
        var root = PrefabUtility.LoadPrefabContents(SystemsPrefab);
        try
        {
            bool changed = false;
            var fc = root.GetComponentInChildren<FishingController>(true);
            if (fc != null)
            {
                var so = new SerializedObject(fc);
                changed |= SetIfEmpty(so.FindProperty("starterEpic"), epic, "Systems/Fishing → Starter Epic", log);
                changed |= SetIfEmpty(so.FindProperty("starterLegend"), legend, "Systems/Fishing → Starter Legend", log);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var sh = root.GetComponentInChildren<Sharks>(true);
            if (sh != null)
            {
                var so = new SerializedObject(sh);
                var p = so.FindProperty("huntedSpecies");
                if (p.arraySize < hunted.Count) p.arraySize = hunted.Count;
                for (int k = 0; k < hunted.Count; k++)
                    changed |= SetIfEmpty(p.GetArrayElementAtIndex(k), hunted[k], "Systems/Sharks → Hunted Species [" + k + "]", log);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, SystemsPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    static bool SetIfEmpty(SerializedProperty p, Object v, string where, List<string> log)
    {
        if (p == null || v == null || p.objectReferenceValue != null) return false;
        p.objectReferenceValue = v;
        log.Add(where + " = " + v.name);
        return true;
    }

    static void Dir(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Dir(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
