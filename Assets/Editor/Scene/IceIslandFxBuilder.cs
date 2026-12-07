using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Beach;
using Beach.EditorTools;
using Beach.Pixel;

/// Menu BienDao/Đưa vào scene/Đảo Băng: tuyết + mảnh băng vỡ – chạy trong scene Ice:
///  1. Chưa có PNG tuyết → xuất 2 lớp hạt tuyết (code vẽ MỘT LẦN trong Editor) ra Assets/Art/IceIsland/Snow/SnowFar.png, SnowNear.png.
///     Có rồi (kể cả đã vẽ tay) → dùng nguyên.
///  2. Đặt object "Snowfall" (SnowFx) + 2 con SnowFar / SnowNear (SpriteRenderer) vào scene, nối vào BeachGame → Snow.
///  3. Mảnh băng vụn (khi thú dữ húc vỡ tảng băng): chưa có PNG → xuất 4 hình Assets/Art/IceIsland/IceChunk_0..3.png
///     (code vẽ MỘT LẦN trong Editor), gắn vào World/Sea/IceBergs → Chunk Sprites.
static class IceIslandFxBuilder
{
    const string Dir = "Assets/Art/IceIsland/Snow";

    [MenuItem("BienDao/Đưa vào scene/Đảo Băng: tuyết + mảnh băng vỡ")]
    static void Run()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var map = Object.FindAnyObjectByType<IslandMap>();
        if (map == null || map.island != IslandId.Ice) { EditorUtility.DisplayDialog("Không phải Đảo Băng", "Hãy mở scene Ice.unity rồi chạy lại.", "OK"); return; }
        var game = Object.FindAnyObjectByType<BeachGame>(FindObjectsInactive.Include);

        var far = Png(0, Dir + "/SnowFar.png");
        var near = Png(1, Dir + "/SnowNear.png");

        var fx = Object.FindAnyObjectByType<SnowFx>(FindObjectsInactive.Include);
        if (fx == null)
        {
            var go = new GameObject("Snowfall");
            Undo.RegisterCreatedObjectUndo(go, "Tuyết rơi");
            go.transform.SetParent(map.transform, false);
            fx = go.AddComponent<SnowFx>();
        }
        // tuyết đã chuyển sang Particle System (menu "Hiệu ứng → Animation Clip + Particle") → không dựng lại lớp ảnh cũ
        bool particles = fx.GetComponentInChildren<ParticleSystem>(true) != null;
        if (particles) Debug.Log("[BienDao] Tuyết đã là Particle System – giữ nguyên, chỉ làm phần mảnh băng vỡ.");
        var so = new SerializedObject(fx);
        var layers = so.FindProperty("layers");
        if (!particles) layers.arraySize = 2;
        for (int i = 0; i < (particles ? 0 : 2); i++)
        {
            string n = i == 0 ? "SnowFar" : "SnowNear";
            var t = fx.transform.Find(n);
            if (t == null) { t = new GameObject(n).transform; Undo.RegisterCreatedObjectUndo(t.gameObject, n); t.SetParent(fx.transform, false); }
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr == null) sr = Undo.AddComponent<SpriteRenderer>(t.gameObject);
            if (sr.sprite == null) sr.sprite = i == 0 ? far : near;
            sr.sharedMaterial = map.unlit;
            sr.sortingOrder = 2800 + i;
            layers.GetArrayElementAtIndex(i).objectReferenceValue = sr;
        }
        so.ApplyModifiedProperties();

        if (game != null)
        {
            var gso = new SerializedObject(game);
            gso.FindProperty("snow").objectReferenceValue = fx;
            gso.ApplyModifiedProperties();
        }
        else Debug.LogWarning("[BienDao] Scene chưa có BeachGame – nhớ kéo Snowfall vào ô Snow.");
        // mảnh băng vụn
        if (map.bergs != null)
        {
            var bso = new SerializedObject(map.bergs);
            var cs = bso.FindProperty("chunkSprites");
            cs.arraySize = 4;
            for (int k = 0; k < 4; k++)
            {
                var e = cs.GetArrayElementAtIndex(k);
                if (e.objectReferenceValue != null) continue;
                string path = "Assets/Art/IceIsland/IceChunk_" + k + ".png";
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (s == null)
                {
                    var rt = ChunkCanvas(k).ToSprite(4f, 3f);                 // code vẽ MỘT LẦN, chỉ trong Editor
                    s = ArtBaker.Bake(rt, path);
                    Object.DestroyImmediate(rt.texture);
                }
                e.objectReferenceValue = s;
            }
            bso.ApplyModifiedProperties();
            Debug.Log("[BienDao] Mảnh băng vụn: Assets/Art/IceIsland/IceChunk_0..3.png → World/Sea/IceBergs → Chunk Sprites.", map.bergs);
        }
        else Debug.LogWarning("[BienDao] IslandMap → Bergs đang trống – chưa gắn được hình mảnh băng vụn.", map);

        EditorSceneManager.MarkSceneDirty(fx.gameObject.scene);
        EditorSceneManager.SaveScene(fx.gameObject.scene);
        Selection.activeGameObject = fx.gameObject;
        Debug.Log("[BienDao] Tuyết rơi: World/Snowfall (SnowFar, SnowNear) – hình " + Dir + ", tốc độ / gió chỉnh ở component SnowFx. Đã nối BeachGame → Snow.", fx);
    }

    static Sprite Png(int layer, string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s != null) return s;                                     // đã có (có thể đã vẽ tay) → dùng nguyên
        var runtime = BeachArt.SnowLayer(layer);                     // code vẽ MỘT LẦN, chỉ trong Editor
        var baked = ArtBaker.Bake(runtime, path);
        Object.DestroyImmediate(runtime.texture);
        return baked;
    }

    /// Mảnh băng vụn nổi: 4 kiểu, ~5–8 px, mặt trên sáng, mép dưới chìm xanh.
    static PixelCanvas ChunkCanvas(int k)
    {
        var c = new PixelCanvas(8, 6);
        Color32 hi = new Color32(240, 250, 255, 255), mid = new Color32(196, 226, 244, 255), sh = new Color32(130, 182, 214, 255),
                wet = new Color32(78, 136, 178, 220), ol = new Color32(46, 92, 132, 255);
        int w = 4 + (k % 3), h = 2 + (k % 2);
        int x0 = (8 - w) / 2, y0 = 1;
        for (int y = 0; y < h + 2; y++)
            for (int x = 0; x < w + 2; x++)
            {
                int px = x0 - 1 + x, py = y0 - 1 + y;
                bool corner = (x == 0 || x == w + 1) && (y == 0 || y == h + 1);
                bool inside = x > 0 && x <= w && y > 0 && y <= h;
                if (corner) continue;
                if (!inside) { c.Set(px, py, ol); continue; }
                int ix = x - 1, iy = y - 1;
                Color32 col = iy == 0 ? (ix < w - 1 - (k & 1) ? hi : mid) : iy == h - 1 ? sh : mid;
                if (k == 3 && ix == w - 1 && iy == 0) col = sh;        // mảnh vỡ góc
                c.Set(px, py, col);
            }
        // viền nước dưới chân
        for (int x = x0; x < x0 + w; x++) c.Set(x, y0 + h + 1, wet);
        return c;
    }
}
