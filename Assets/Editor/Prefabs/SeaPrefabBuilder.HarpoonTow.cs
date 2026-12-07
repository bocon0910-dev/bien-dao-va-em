using System.Collections.Generic;
using UnityEngine;
using Beach;

/// Prefab nhóm Lao + Kéo xác: HarpoonHeld, HarpoonShot, TowRope, SharkCarcass → gán vào Harpoon / Tow trong scene.
static partial class SeaPrefabBuilder
{
    static partial void BuildHarpoonTow(bool force, List<string> made)
    {
        var common = PredatorArtAsset.Common;
        Sprite fly = common != null && common.harpoonFly != null && common.harpoonFly.Length > 0 ? common.harpoonFly[0] : null;
        Sprite stuck0 = common != null && common.harpoonStuck != null && common.harpoonStuck.Length > 0 ? common.harpoonStuck[0] : null;
        var kind0 = PredatorArtAsset.Kind(0);

        var held = Prefab<SpriteRenderer>(Dir + "/HarpoonHeld.prefab", force, made, root => OneSprite(root, fly));
        var shot = Prefab<SpriteRenderer>(Dir + "/HarpoonShot.prefab", force, made, root => OneSprite(root, fly));
        var rope = Prefab<SpriteRenderer>(Dir + "/TowRope.prefab", force, made, root => OneSprite(root, common != null ? common.ropeDot : null));
        var carcass = Prefab<CarcassRig>(Dir + "/SharkCarcass.prefab", force, made, root =>
        {
            var r = root.AddComponent<CarcassRig>();
            r.body = Part(root, "Body", lit, 0, kind0 != null && kind0.carcass != null && kind0.carcass.Length > 1 ? kind0.carcass[1] : null, true);
            r.stuck = new SpriteRenderer[6];
            for (int i = 0; i < r.stuck.Length; i++) r.stuck[i] = Part(root, "Harpoon" + i, lit, 0, stuck0);
        });

        var harpoon = Object.FindAnyObjectByType<Harpoon>(FindObjectsInactive.Include);
        var tow = Object.FindAnyObjectByType<Tow>(FindObjectsInactive.Include);
        Assign(harpoon, "heldPrefab", held);
        Assign(harpoon, "shotPrefab", shot);
        Assign(tow, "carcassPrefab", carcass);
        Assign(tow, "ropePrefab", rope);
    }

    static void OneSprite(GameObject root, Sprite preview)
    {
        var sr = root.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = lit;
        sr.sortingOrder = 0;
        sr.sprite = preview;
        sr.enabled = false;
    }
}
