using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Beach;
using Beach.Pixel;
using Beach.UI;
using Beach.EditorTools;
using static Beach.Pixel.Pal;

/// Menu BienDao/Thuyền buồm/Thêm hàng Thuyền buồm vào bảng Mua thuyền:
/// sửa thẳng prefab UI (Assets/Prefabs/Shared/UI.prefab → UI/View/BoatShop) – KHÔNG dựng lại cả bảng nên giữ nguyên mọi chỉnh tay:
///  - nhân đôi hàng thuyền cuối (Card2) thành Card3 (đủ chữ, nút, viền…) đặt ngay dưới, nối vào mảng Cards;
///  - kéo dài khung bảng thêm đúng một hàng (+ dời thông báo nhỏ);
///  - bake icon thuyền buồm (Assets/Art/UI/BoatShop/BoatIcon_4.png) vào Boat Icons[4] và icon "quảng cáo" (BoatAdIcon.png) vào Ad Sprite;
///  - gán Coin Sprite (hình đồng xu có sẵn) để nút đổi xu ↔ quảng cáo.
/// Chạy lại không nhân đôi thêm (đã đủ 4 hàng thì chỉ bổ sung hình còn thiếu).
/// Chạy SAU "Xuất hình thuyền" (icon vẽ từ mô hình thuyền buồm trong BeachArt.Ships).
static class BoatShopSailRowBuilder
{
    const string UiPrefab = "Assets/Prefabs/Shared/UI.prefab", ShopDir = "Assets/Art/UI/BoatShop";
    const int CardH = 76, Gap = 2;

    [MenuItem("BienDao/Thuyền buồm/Thêm hàng Thuyền buồm vào bảng Mua thuyền")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        PixelCanvas.Filter = null;
        ArtBaker.BeginBatch();
        var root = PrefabUtility.LoadPrefabContents(UiPrefab);
        try
        {
            var view = root.GetComponentInChildren<BoatShopView>(true);
            if (view == null) { Debug.LogError("[BienDao] UI.prefab chưa có UI/View/BoatShop – chạy BienDao/Dựng lại (đã chạy)/Giao diện/5. Mua thuyền + Phà trước."); return; }

            // ---- hình ----
            var icon4 = UiSceneBuilder.Bake(Crop(BeachArt.MotorBoat(4, 0f, 0)), ShopDir + "/BoatIcon_4.png");
            var ad = UiSceneBuilder.Bake(AdIcon(), ShopDir + "/BoatAdIcon.png");
            ArtBaker.EnsureAtlas(ShopDir + "/BoatShop.spriteatlas", ShopDir);

            var icons = view.boatIcons ?? new Sprite[0];
            if (icons.Length < 5) System.Array.Resize(ref icons, 5);
            icons[4] = icon4;
            view.boatIcons = icons;
            view.adSprite = ad;
            if (view.coinSprite == null && view.cards.Length > 0 && view.cards[0].coin != null) view.coinSprite = view.cards[0].coin.sprite;

            // ---- hàng thứ 4 ----
            if (view.cards.Length < 4)
            {
                var src = view.cards[view.cards.Length - 1];
                var srcRoot = src.border.transform;
                var clone = Object.Instantiate(srcRoot.gameObject, srcRoot.parent);
                clone.name = "Card" + view.cards.Length;
                var rt = (RectTransform)clone.transform;
                rt.anchoredPosition = ((RectTransform)srcRoot).anchoredPosition + new Vector2(0, -(CardH + Gap));

                var c = new BoatShopView.Card
                {
                    border = clone.GetComponent<Image>(),
                    icon = Map(src.icon, srcRoot, clone.transform), nameText = Map(src.nameText, srcRoot, clone.transform),
                    brokenText = Map(src.brokenText, srcRoot, clone.transform), hpText = Map(src.hpText, srcRoot, clone.transform),
                    speedText = Map(src.speedText, srcRoot, clone.transform), bonusText = Map(src.bonusText, srcRoot, clone.transform),
                    reachText = Map(src.reachText, srcRoot, clone.transform), equippedText = Map(src.equippedText, srcRoot, clone.transform),
                    button = Map(src.button, srcRoot, clone.transform), buttonImage = Map(src.buttonImage, srcRoot, clone.transform),
                    buttonLabel = Map(src.buttonLabel, srcRoot, clone.transform), priceText = Map(src.priceText, srcRoot, clone.transform),
                    coin = Map(src.coin, srcRoot, clone.transform)
                };
                var arr = new BoatShopView.Card[view.cards.Length + 1];
                System.Array.Copy(view.cards, arr, view.cards.Length);
                arr[arr.Length - 1] = c;
                view.cards = arr;

                // khung bảng dài thêm một hàng; thông báo nhỏ nằm trên mép trên khung nên dời lên nửa hàng
                float add = CardH + Gap;
                var body = view.panel.body;
                body.sizeDelta = new Vector2(body.sizeDelta.x, body.sizeDelta.y + add);
                if (view.toast != null) { var tr = (RectTransform)view.toast.transform; tr.anchoredPosition += new Vector2(0, add / 2f); }
            }

            view.Preview();
            EditorUtility.SetDirty(view);
            PrefabUtility.SaveAsPrefabAsset(root, UiPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Đã thêm hàng Thuyền buồm vào UI/View/BoatShop (UI.prefab): " + view.cards.Length + " hàng, icon + nút 'Xem QC'.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); ArtBaker.EndBatch(); }
    }

    /// Cùng thành phần của `src` nhưng ở bản sao: tìm theo đường dẫn tên con tính từ gốc hàng.
    static T Map<T>(T src, Transform srcRoot, Transform dstRoot) where T : Component
    {
        if (src == null) return null;
        var names = new System.Collections.Generic.List<string>();
        for (var t = src.transform; t != srcRoot; t = t.parent) names.Insert(0, t.name);
        var d = names.Count == 0 ? dstRoot : dstRoot.Find(string.Join("/", names));
        return d != null ? d.GetComponent<T>() : null;
    }

    static PixelCanvas Crop(PixelCanvas c)
    {
        int x0 = c.W, y0 = c.H, x1 = -1, y1 = -1;
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
                if (c.Opaque(x, y)) { x0 = Mathf.Min(x0, x); y0 = Mathf.Min(y0, y); x1 = Mathf.Max(x1, x); y1 = Mathf.Max(y1, y); }
        if (x1 < x0) return new PixelCanvas(1, 1);
        var r = new PixelCanvas(x1 - x0 + 1, y1 - y0 + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++) r.Set(x - x0, y - y0, c.Get(x, y));
        return r;
    }

    /// Icon "xem quảng cáo" 8×8: ô trắng + mũi tên play xanh (thay đồng xu trên nút).
    static PixelCanvas AdIcon()
    {
        string[] pat = { ".######.", "#g######", "#gg#####", "#ggg####", "#ggg####", "#gg#####", "#g######", ".######." };
        var c = new PixelCanvas(8, 8);
        Color32 white = C(250, 250, 244), green = C(40, 110, 60);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                char ch = pat[y][x];
                if (ch == '#') c.Set(x, y, white); else if (ch == 'g') c.Set(x, y, green);
            }
        return c;
    }
}
