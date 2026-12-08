using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Beach.UI;

/// Menu BienDao/Giao diện/Bảng Mua thuyền: danh sách cuộn
/// Sửa thẳng prefab UI (Assets/Prefabs/Shared/UI.prefab → UI/View/BoatShop), KHÔNG dựng lại bảng nên giữ mọi chỉnh tay:
///  - thêm Body/List (ScrollRect + RectMask2D + Image trong suốt để vuốt chỗ trống) đặt đúng chỗ các thẻ;
///  - chuyển Card0..3 vào List/Content (giữ nguyên vị trí nhìn thấy);
///  - nối BoatShopView.list. Lúc chơi, màn hình thấp (ví dụ 16:9) → bảng tự thu thấp, các thẻ cuộn bằng lăn chuột / vuốt.
/// Chạy lại không làm gì thêm nếu đã có List.
static class BoatShopScrollBuilder
{
    const string UiPrefab = "Assets/Prefabs/Shared/UI.prefab";
    const int CardH = 76, Gap = 2;

    [MenuItem("BienDao/Giao diện/Bảng Mua thuyền: danh sách cuộn")]
    static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Đang Play", "Hãy tắt Play trước.", "OK"); return; }
        var root = PrefabUtility.LoadPrefabContents(UiPrefab);
        try
        {
            var view = root.GetComponentInChildren<BoatShopView>(true);
            if (view == null || view.panel == null || view.panel.body == null) { Debug.LogError("[BienDao] UI.prefab chưa có UI/View/BoatShop."); return; }
            if (view.list != null) { Debug.Log("[BienDao] Bảng Mua thuyền đã là danh sách cuộn (Body/List)."); return; }
            if (view.cards == null || view.cards.Length == 0 || view.cards[0].border == null) { Debug.LogError("[BienDao] BoatShopView chưa có thẻ thuyền."); return; }

            var body = view.panel.body;
            var first = (RectTransform)view.cards[0].border.transform;
            Vector2 origin = first.anchoredPosition;                       // góc trên trái thẻ đầu (6, -38)
            float w = first.sizeDelta.x;
            int n = view.cards.Length;
            float contentH = n * CardH + (n - 1) * Gap;

            // ---- khung cuộn ----
            var listGo = new GameObject("List", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            var vp = (RectTransform)listGo.transform;
            vp.SetParent(body, false);
            vp.SetSiblingIndex(first.GetSiblingIndex());
            vp.anchorMin = vp.anchorMax = vp.pivot = new Vector2(0, 1);
            vp.anchoredPosition = origin;
            vp.sizeDelta = new Vector2(w, body.sizeDelta.y - view.headerHeight - view.bottomPad);
            var hit = listGo.GetComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);                              // trong suốt – chỉ để nhận vuốt ở khe giữa các thẻ
            hit.raycastTarget = true;

            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(vp, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(w, contentH);

            foreach (var c in view.cards)
            {
                if (c.border == null) continue;
                var rt = (RectTransform)c.border.transform;
                Vector2 p = rt.anchoredPosition;
                rt.SetParent(content, false);
                rt.anchoredPosition = p - origin;                          // cùng chỗ như trước, giờ tính trong Content
            }

            var sr = listGo.GetComponent<ScrollRect>();
            sr.content = content; sr.viewport = vp;
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;              // không nảy (nảy làm chữ pixel nhoè)
            sr.inertia = true; sr.decelerationRate = 0.12f;
            sr.scrollSensitivity = 5f;                                      // lăn chuột: tăng = cuộn nhanh hơn
            sr.verticalScrollbar = null; sr.horizontalScrollbar = null;

            view.list = sr;
            view.fullHeight = Mathf.RoundToInt(body.sizeDelta.y);
            EditorUtility.SetDirty(view);
            PrefabUtility.SaveAsPrefabAsset(root, UiPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[BienDao] Bảng Mua thuyền → danh sách cuộn: UI/View/BoatShop/Body/List/Content (" + n + " thẻ). Chỉnh tốc độ lăn chuột ở List → Scroll Rect → Scroll Sensitivity.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
