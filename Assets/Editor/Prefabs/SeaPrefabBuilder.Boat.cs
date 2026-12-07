using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Beach;

/// <summary>Prefab thuyền người chơi: Assets/Prefabs/Sea/BoatRig.prefab → gán vào ô rigPrefab của Boat trong scene.</summary>
static partial class SeaPrefabBuilder
{
    static partial void BuildBoat(bool force, List<string> made)
    {
        var art = BoatArtAsset.Get;
        var rig = Prefab<BoatRig>(Dir + "/BoatRig.prefab", force, made, root =>
        {
            var r = root.AddComponent<BoatRig>();
            r.hull = Part(root, "BoatHull", lit, 0, null, true);
            r.plank = Part(root, "BoatPlank", lit, 0, null);
            r.slices = new SpriteRenderer[BeachArt.MaxSlices];
            r.glowSlices = new SpriteRenderer[BeachArt.MaxSlices];
            for (int i = 0; i < BeachArt.MaxSlices; i++)
            {
                r.slices[i] = Part(root, "BoatSlice", lit, 0, null);
                r.glowSlices[i] = Part(root, "BoatGlowSlice", unlit, 0, null);
            }
            r.rower = Part(root, "BoatRower", lit, 0, null);
            r.badge = Part(root, "BoatBadge", unlit, 2500, null);
            r.warning = Part(root, "BoatWarning", unlit, 2502, null);
            r.damage = Part(root, "BoatDamage", unlit, 2503, null);
            r.glow = Part(root, "BoatGlow", unlit, 0, null);
            r.bowWave = Part(root, "BoatBowWave", lit, 0, null);
            r.smoke = new SpriteRenderer[ShipFx.MaxSmoke];
            for (int i = 0; i < r.smoke.Length; i++) r.smoke[i] = Part(root, "BoatSmoke", lit, 0, art != null && art.smoke != null && art.smoke.Length > 0 ? art.smoke[0] : null);
            r.foam = new SpriteRenderer[ShipFx.MaxFoam];
            for (int i = 0; i < r.foam.Length; i++) r.foam[i] = Part(root, "BoatFoam", lit, BeachLayout.OrderSeaRock, art != null && art.foam != null && art.foam.Length > 0 ? art.foam[0] : null);
            Sprite side = art != null ? art.sideLightCookie : null, mast = art != null ? art.mastLightCookie : null;
            r.navLights = new[]
            {
                Light(root, "BoatLightPort", side, new Color(1f, 0.28f, 0.22f)),
                Light(root, "BoatLightStarboard", side, new Color(0.25f, 1f, 0.45f)),
                Light(root, "BoatLightMast", mast, new Color(1f, 0.88f, 0.64f)),
            };
        });
        Assign(Object.FindAnyObjectByType<Boat>(FindObjectsInactive.Include), "rigPrefab", rig);
    }

    // đèn hiệu: giống Boat.MakeLight – Sprite light, tắt sẵn, Boat bật + đặt độ sáng lúc chơi
    static Light2D Light(GameObject root, string name, Sprite cookie, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Sprite;
        l.lightCookieSprite = cookie;
        l.color = color;
        l.intensity = 0f;
        l.enabled = false;
        return l;
    }
}
