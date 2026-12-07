using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEditor.U2D.Sprites;

namespace Beach.EditorTools
{
    /// <summary>
    /// Chuyển Sprite vẽ bằng code (chỉ trong Editor) thành file PNG thật + Sprite Atlas.
    ///
    /// BẢO VỆ HÌNH SỬA TAY: mỗi lần ghi PNG, ArtBaker lưu "dấu vân tay" (MD5) của file vừa ghi vào userData của importer
    /// (nằm trong file .meta, đi theo PNG). Lần xuất sau, nếu PNG hiện tại KHÁC dấu vân tay → có người đã vẽ lại bằng
    /// Aseprite/Photoshop → GIỮ NGUYÊN file của người đó, không ghi đè, và liệt kê trong Console.
    /// Muốn ép xuất đè (bỏ bản vẽ tay): bật menu BienDao/Công cụ/Xuất hình: ghi đè cả PNG đã sửa tay.
    /// </summary>
    public static class ArtBaker
    {
        static readonly Dictionary<Sprite, Sprite> cache = new Dictionary<Sprite, Sprite>();
        static readonly List<string> keptHandEdits = new List<string>();
        const string HashTag = "bake:";
        const string OverwritePref = "BienDao.ArtBaker.OverwriteHandEdits";
        const string OverwriteMenu = "BienDao/Công cụ/Xuất hình: ghi đè cả PNG đã sửa tay";

        /// true = ghi đè cả file đã sửa tay (mặc định false). Lưu theo máy (EditorPrefs), không ảnh hưởng người khác trong team.
        public static bool OverwriteHandEdits
        {
            get => EditorPrefs.GetBool(OverwritePref, false);
            set => EditorPrefs.SetBool(OverwritePref, value);
        }

        [MenuItem(OverwriteMenu)]
        static void ToggleOverwrite() => OverwriteHandEdits = !OverwriteHandEdits;
        [MenuItem(OverwriteMenu, true)]
        static bool ToggleOverwriteCheck() { Menu.SetChecked(OverwriteMenu, OverwriteHandEdits); return true; }

        public static void ClearCache() { cache.Clear(); }

        // Không dùng StartAssetEditing vì LoadAssetAtPath không chạy trong batch.
        public static void BeginBatch() { ClearCache(); keptHandEdits.Clear(); }
        public static void EndBatch()
        {
            AssetDatabase.Refresh();
            if (keptHandEdits.Count > 0)
                Debug.Log("[BienDao] Giữ nguyên " + keptHandEdits.Count + " hình đã sửa tay (không ghi đè):\n  " + string.Join("\n  ", keptHandEdits)
                          + "\nMuốn xuất đè: bật " + OverwriteMenu + ".");
            keptHandEdits.Clear();
        }

        static string Md5(byte[] data)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
                return System.BitConverter.ToString(md5.ComputeHash(data)).Replace("-", "");
        }

        static string RecordedHash(string assetPath)
        {
            var imp = AssetImporter.GetAtPath(assetPath);
            return imp != null && imp.userData != null && imp.userData.StartsWith(HashTag) ? imp.userData.Substring(HashTag.Length) : null;
        }

        /// Ghi dấu vân tay của bản máy xuất vào .meta (chỉ khi khác, để không reimport thừa).
        static void RecordHash(string assetPath, byte[] png)
        {
            var imp = AssetImporter.GetAtPath(assetPath);
            if (imp == null) return;
            string tag = HashTag + Md5(png);
            if (imp.userData == tag) return;
            imp.userData = tag;
            imp.SaveAndReimport();
        }

        /// File đang có trên đĩa có được phép ghi đè bằng png mới không?
        /// Bằng nhau → không cần ghi. Khác: chỉ ghi khi file hiện tại đúng là bản máy xuất lần trước (dấu vân tay khớp)
        /// hoặc đang bật chế độ ghi đè. Chưa có dấu vân tay (file từ trước khi có tính năng này) mà lại khác → coi như sửa tay, giữ.
        static bool MayWrite(string assetPath, string full, byte[] png, out bool same)
        {
            same = false;
            if (!File.Exists(full)) return true;
            byte[] old = File.ReadAllBytes(full);
            if (old.Length == png.Length)
            {
                same = true;
                for (int i = 0; i < old.Length; i++) if (old[i] != png[i]) { same = false; break; }
            }
            if (same) return false;
            if (OverwriteHandEdits) return true;
            string rec = RecordedHash(assetPath);
            if (rec != null && rec == Md5(old)) return true;
            keptHandEdits.Add(assetPath);
            return false;
        }

        public static Sprite[] BakeFrames(Sprite[] frames, string assetPathWithoutExt)
        {
            if (frames == null) return null;
            var res = new Sprite[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                res[i] = frames[i] == null ? null : Bake(frames[i], assetPathWithoutExt + "_" + i + ".png");
            return res;
        }

        public static Sprite Bake(Sprite runtimeSprite, string assetPath)
        {
            if (runtimeSprite == null) return null;
            if (cache.TryGetValue(runtimeSprite, out var cached) && cached != null) return cached;

            EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));

            // Đọc pixel trong textureRect
            Rect r = runtimeSprite.textureRect;
            int x = Mathf.RoundToInt(r.x), y = Mathf.RoundToInt(r.y);
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels(runtimeSprite.texture.GetPixels(x, y, w, h));
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string full = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
            bool fileChanged = MayWrite(assetPath, full, png, out bool same);
            if (!fileChanged && !same)
            {
                // hình đã sửa tay: giữ nguyên cả file lẫn cài đặt import (pivot…) của người vẽ
                var kept = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (kept != null) cache[runtimeSprite] = kept;
                return kept;
            }
            if (fileChanged) File.WriteAllBytes(full, png);
            if (fileChanged || AssetImporter.GetAtPath(assetPath) == null)
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            Vector2 pivot = new Vector2(runtimeSprite.pivot.x / runtimeSprite.rect.width,
                                        runtimeSprite.pivot.y / runtimeSprite.rect.height);
            ConfigureImporter(assetPath, pivot, Mathf.Max(w, h));
            RecordHash(assetPath, png);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite != null) cache[runtimeSprite] = sprite;
            return sprite;
        }

        /// Ghi một tấm atlas (nhiều sprite) ra PNG và cắt thành sprite (chế độ Multiple). Giữ nguyên ID sprite cũ theo tên
        /// để các asset đang trỏ tới không bị mất khi xuất lại. Trả về sprite theo đúng thứ tự rects.
        public static Sprite[] BakeSheet(Texture2D tex, Rect[] rects, Vector2[] pivots, string assetPath, string namePrefix)
        {
            EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            string full = Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length));
            byte[] sheetPng = tex.EncodeToPNG();
            if (!MayWrite(assetPath, full, sheetPng, out bool sheetSame) && !sheetSame)
            {
                // tấm sprite đã sửa tay: giữ nguyên file + cách cắt của người vẽ, chỉ trả về sprite theo tên
                var keptByName = new Dictionary<string, Sprite>();
                foreach (var o in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
                    if (o is Sprite sp) keptByName[sp.name] = sp;
                var kept = new Sprite[rects.Length];
                for (int i = 0; i < rects.Length; i++) keptByName.TryGetValue(namePrefix + "_" + i, out kept[i]);
                return kept;
            }
            File.WriteAllBytes(full, sheetPng);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            var imp = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 16f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = false;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteExtrude = 0;
            imp.SetTextureSettings(st);
            int max = 32;
            while (max < Mathf.Max(tex.width, tex.height) && max < 8192) max *= 2;
            var ps = imp.GetDefaultPlatformTextureSettings();
            ps.maxTextureSize = Mathf.Max(ps.maxTextureSize, max);
            imp.SetPlatformTextureSettings(ps);
            imp.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            var oldIds = new Dictionary<string, GUID>();
            foreach (var r in dp.GetSpriteRects()) oldIds[r.name] = r.spriteID;
            var list = new SpriteRect[rects.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                string n = namePrefix + "_" + i;
                list[i] = new SpriteRect
                {
                    name = n, rect = rects[i], alignment = SpriteAlignment.Custom, pivot = pivots[i],
                    border = Vector4.zero, spriteID = oldIds.TryGetValue(n, out var id) ? id : GUID.Generate(),
                };
            }
            dp.SetSpriteRects(list);
            var names = dp.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (names != null)
            {
                var pairs = new List<SpriteNameFileIdPair>();
                foreach (var r in list) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
                names.SetNameFileIdPairs(pairs);
            }
            dp.Apply();
            imp.userData = HashTag + Md5(sheetPng);         // dấu vân tay bản máy xuất (xem đầu file)
            imp.SaveAndReimport();

            var byName = new Dictionary<string, Sprite>();
            foreach (var o in AssetDatabase.LoadAllAssetRepresentationsAtPath(assetPath))
                if (o is Sprite sp) byName[sp.name] = sp;
            var res = new Sprite[rects.Length];
            for (int i = 0; i < rects.Length; i++) byName.TryGetValue(namePrefix + "_" + i, out res[i]);
            return res;
        }

        static void ConfigureImporter(string assetPath, Vector2 pivot, int maxSide)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            bool dirty = false;

            void Set<T>(T cur, T want, System.Action apply) where T : struct
            {
                if (!EqualityComparer<T>.Default.Equals(cur, want)) { apply(); dirty = true; }
            }

            Set(imp.textureType, TextureImporterType.Sprite, () => imp.textureType = TextureImporterType.Sprite);
            Set(imp.spriteImportMode, SpriteImportMode.Single, () => imp.spriteImportMode = SpriteImportMode.Single);
            Set(imp.spritePixelsPerUnit, 16f, () => imp.spritePixelsPerUnit = 16f);
            Set(imp.filterMode, FilterMode.Point, () => imp.filterMode = FilterMode.Point);
            Set(imp.textureCompression, TextureImporterCompression.Uncompressed, () => imp.textureCompression = TextureImporterCompression.Uncompressed);
            Set(imp.mipmapEnabled, false, () => imp.mipmapEnabled = false);
            Set(imp.alphaIsTransparency, true, () => imp.alphaIsTransparency = true);
            Set(imp.wrapMode, TextureWrapMode.Clamp, () => imp.wrapMode = TextureWrapMode.Clamp);
            Set(imp.npotScale, TextureImporterNPOTScale.None, () => imp.npotScale = TextureImporterNPOTScale.None);
            Set(imp.isReadable, false, () => imp.isReadable = false);

            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            if (s.spriteAlignment != (int)SpriteAlignment.Custom || (s.spritePivot - pivot).sqrMagnitude > 1e-8f
                || s.spriteMeshType != SpriteMeshType.FullRect || s.spriteExtrude != 0)
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = pivot;
                s.spriteMeshType = SpriteMeshType.FullRect;
                s.spriteExtrude = 0;
                imp.SetTextureSettings(s);
                dirty = true;
            }

            // maxTextureSize: lũy thừa 2 >= cạnh lớn nhất, 32..8192
            int max = 32;
            while (max < maxSide && max < 8192) max *= 2;
            var ps = imp.GetDefaultPlatformTextureSettings();
            if (ps.maxTextureSize < max)
            {
                ps.maxTextureSize = max;
                imp.SetPlatformTextureSettings(ps);
                dirty = true;
            }

            if (dirty) imp.SaveAndReimport();
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        // Dùng AlwaysOnAtlas + .spriteatlas V1 cổ điển cho ổn định
        // (V2 cần SpriteAtlasAsset, dễ lỗi khi tạo bằng code).
        public static SpriteAtlas EnsureAtlas(string atlasPath, string folderPath)
        {
            EnsureFolder(Path.GetDirectoryName(atlasPath).Replace('\\', '/'));
            EditorSettings.spritePackerMode = SpritePackerMode.AlwaysOnAtlas;

            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, atlasPath);
            }

            atlas.SetIncludeInBuild(true);
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = 2,
                blockOffset = 1
            });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                filterMode = FilterMode.Point,
                generateMipMaps = false,
                readable = false,
                sRGB = true
            });
            atlas.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "DefaultTexturePlatform",
                overridden = true,
                maxTextureSize = 4096,
                textureCompression = TextureImporterCompression.Uncompressed,
                format = TextureImporterFormat.RGBA32
            });

            var folder = AssetDatabase.LoadAssetAtPath<Object>(folderPath);
            if (folder != null)
            {
                var packables = atlas.GetPackables();
                bool has = false;
                foreach (var p in packables) if (p == folder) { has = true; break; }
                if (!has) atlas.Add(new Object[] { folder });
            }

            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssetIfDirty(atlas);
            return atlas;
        }
    }
}
