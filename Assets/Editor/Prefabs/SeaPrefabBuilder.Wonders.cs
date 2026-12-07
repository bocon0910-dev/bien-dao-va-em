using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// Prefab kỳ quan (xương Mosa, xác tàu, xoáy nước, biểu tượng rương), phao đèn và mảnh băng trôi.
static partial class SeaPrefabBuilder
{
    static partial void BuildWonders(bool force, List<string> made)
    {
        var art = OffshoreArtAsset.Wonders;
        var common = PredatorArtAsset.Common;

        // ---- kỳ quan (SeaWonders) ----
        var bone = Prefab<SpriteRenderer>(Dir + "/MosaBone.prefab", force, made, root =>
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = lit; sr.sortingOrder = BeachLayout.OrderSeaRock; sr.enabled = false;
            if (art != null && art.boneTiles != null && art.boneTiles.Length > 0) sr.sprite = art.boneTiles[0];
        });
        var wreck = Prefab<WreckRig>(Dir + "/Wreck.prefab", force, made, root =>
        {
            var r = root.AddComponent<WreckRig>();
            r.wreck = Part(root, "Wreck", lit, BeachLayout.OrderSeaRock, art != null ? art.wreck : null);
            r.chest = Part(root, "WreckChest", lit, BeachLayout.OrderSeaRock + 1, art != null ? art.chestClosedA : null);
            r.ring = Part(root, "TreasureRing", unlit, BeachLayout.OrderSeaRock + 2,
                          art != null && art.treasureRing != null && art.treasureRing.Length > 0 ? art.treasureRing[0] : null);
        });
        var whirl = Prefab<SpriteRenderer>(Dir + "/Whirlpool.prefab", force, made, root =>
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = lit; sr.sortingOrder = BeachLayout.OrderSeaRock; sr.enabled = false;
            if (art != null && art.whirl != null && art.whirl.Length > 0) sr.sprite = art.whirl[0];
        });
        var chestFar = Prefab<SpriteRenderer>(Dir + "/WreckChestFar.prefab", force, made, root =>
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = unlit; sr.sortingOrder = 3141; sr.enabled = false;
            if (art != null && art.chestIcon != null && art.chestIcon.Length > 0) sr.sprite = art.chestIcon[0];
        });
        var wonders = Object.FindAnyObjectByType<SeaWonders>(FindObjectsInactive.Include);
        Assign(wonders, "bonePrefab", bone);
        Assign(wonders, "wreckPrefab", wreck);
        Assign(wonders, "whirlPrefab", whirl);
        Assign(wonders, "chestFarPrefab", chestFar);

        // ---- phao đèn (SeaLife) ----
        var buoy = Prefab<BuoyRig>(Dir + "/Buoy.prefab", force, made, root =>
        {
            var r = root.AddComponent<BuoyRig>();
            bool ok = common != null && common.buoyBody != null && common.buoyBody.Length > 0;
            r.body = Part(root, "Buoy", lit, 0, ok ? common.buoyBody[0] : null);
            r.lamp = Part(root, "BuoyLamp", unlit, 1, ok ? common.buoyLamp[0] : null);
            var lg = new GameObject("BuoyLight");
            lg.transform.SetParent(root.transform, false);
            var l = lg.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Sprite;
            if (common != null) l.lightCookieSprite = common.buoyLightCookie;
            l.color = new Color(1f, 0.35f, 0.3f);
            l.intensity = 0.8f;
            l.enabled = false;
            r.light2D = l;
        });
        Assign(Object.FindAnyObjectByType<SeaLife>(FindObjectsInactive.Include), "buoyPrefab", buoy);

        // ---- mảnh băng trôi (IceBergs) ----
        var chunk = Prefab<SpriteRenderer>(Dir + "/IceChunk.prefab", force, made, root =>
        {
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = lit; sr.sortingOrder = 0; sr.enabled = false;
        });
        var bergs = Object.FindAnyObjectByType<IceBergs>(FindObjectsInactive.Include);
        if (bergs != null) Assign(bergs, "chunkPrefab", chunk);
        else Debug.Log("[BienDao] IceBergs chưa nằm trong scene (BeachGame tạo bằng AddComponent lúc chạy đảo băng) – đã tạo "
                       + Dir + "/IceChunk.prefab nhưng chưa gán; khi đảo băng có scene riêng thì kéo vào ô chunkPrefab.");
    }
}
