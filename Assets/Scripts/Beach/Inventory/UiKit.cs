using UnityEngine;
using Beach.Pixel;

namespace Beach.UI
{
    /// Tiện ích chung cho các bảng UI pixel gắn trên camera.
    public static class UiKit
    {
        /// Khung hình mà một bảng UI đã xử lý input – các hệ thống khác bỏ qua input ở khung hình này.
        public static int ConsumedFrame = -1;
        public static bool Consumed => ConsumedFrame == Time.frameCount;
        public static void Consume() => ConsumedFrame = Time.frameCount;

        /// Như bấm phím hành động (E/Space) đúng một khung hình: nhân vật vừa tự đi tới NPC / rương / thuyền đã chạm
        /// → hệ thống nào đang "ở gần" thì tự mở. TapMove đặt cho khung kế tiếp.
        public static int AutoActionFrame = -1;
        public static bool AutoAction => AutoActionFrame == Time.frameCount;

        /// Một tấm sprite có texture cố định, vẽ lại bằng PixelCanvas khi nội dung đổi.
        public class Surface
        {
            public readonly SpriteRenderer Sr;
            readonly Texture2D tex;
            public readonly int W, H;

            public Surface(string name, int w, int h, Transform parent, Material m, int order)
            {
                ProceduralAudit.Note("tạo bảng vẽ \"" + name + "\"");
                W = w; H = h;
                tex = PixelCanvas.NewTexture(w, h);
                tex.SetPixels32(new Color32[w * h]);
                tex.Apply(false);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                Sr = go.AddComponent<SpriteRenderer>();
                Sr.sprite = PixelCanvas.MakeSprite(tex, w / 2f, h / 2f);
                Sr.sharedMaterial = m;
                Sr.sortingOrder = order;
                Sr.enabled = false;
            }

            public void Draw(PixelCanvas c)
            {
                tex.SetPixels32(c.Px);
                tex.Apply(false);
            }

            /// Đặt tâm sprite tại (cx, cy) px so với tâm màn hình, y hướng xuống.
            public void Place(float cx, float cy) =>
                Sr.transform.localPosition = new Vector3(BeachLayout.Snap(Mathf.Round(cx) / BeachLayout.PPU), BeachLayout.Snap(-Mathf.Round(cy) / BeachLayout.PPU), 10);
        }

        public static SpriteRenderer NewSr(string n, Transform parent, Material m, int order)
        {
            ProceduralAudit.Note("tạo object \"" + n + "\"");
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            sr.enabled = false;
            return sr;
        }

        /// Toạ độ màn hình thật → px so với tâm màn hình game (y hướng xuống).
        public static Vector2 ScreenPx(Camera cam, Vector2 s)
        {
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(s.x, s.y, -cam.transform.position.z));
            Vector3 d = w - cam.transform.position;
            return new Vector2(d.x * BeachLayout.PPU, -d.y * BeachLayout.PPU);
        }

        /// Toạ độ map → px so với tâm màn hình.
        public static Vector2 MapToScreenPx(Camera cam, Vector2 map) => map - BeachLayout.ToMap(cam.transform.position);

        public static bool In(Vector2 p, RectInt r, int pad = 0) =>
            p.x >= r.x - pad && p.x < r.x + r.width + pad && p.y >= r.y - pad && p.y < r.y + r.height + pad;

        /// Nửa chiều cao màn hình game (px).
        public static float HalfH(Camera cam) => cam.orthographicSize * BeachLayout.PPU;

        /// Mép trên của hàng HUD (px so với tâm màn hình, y hướng xuống): chừa tai thỏ / thanh trạng thái
        /// của điện thoại (Screen.safeArea) + một khoảng đệm cho khỏi sát mép.
        public static float HudTop(Camera cam)
        {
            float halfH = HalfH(cam);
            float inset = 0f;
            if (Screen.height > 0)
            {
                var safe = Screen.safeArea;
                inset = Mathf.Max(0f, Screen.height - safe.yMax) / Screen.height * halfH * 2f;
            }
            return Mathf.Round(-halfH + inset + 12f);
        }

        /// Bố cục cột phải: nút balo (cao 36) → nút album ngay dưới. Thanh máu thuyền, bảng vùng biển ở giữa / dưới.
        public const float AlbumGap = 2f;

        /// Cột nút bên phải (balo → album): sát mép phải, quanh giữa màn hình, nhích lên trên một chút (tầm ngón cái).
        public const float SideColH = InventoryArt.HudH + AlbumGap + AlbumUI.BtnH;
        public const float SideColLift = 0.15f;     // nhích lên = 15% nửa chiều cao màn hình (~24 px)
        public static float SideColTop(Camera cam) => Mathf.Round(-SideColH / 2f - HalfH(cam) * SideColLift);
        /// Cả cột kể cả ô nút "Về bờ" (vuông, ngay dưới album – chỉ hiện khi đang lái thuyền).
        public const float SideColFullH = SideColH + AlbumGap + AlbumUI.BtnH;
        /// Nút cúp (thành tựu) nằm ngay TRÊN nút balo.
        public const float TrophyH = 26f;
        /// Mép trên của cả cột phải kể cả nút cúp.
        public static float SideColTopAll(Camera cam) => SideColTop(cam) - AlbumGap - TrophyH;

        /// Hàng kim cương ngay dưới ô xu (kể cả khe): mọi thứ xếp dưới hàng HUD trái (thanh máu thuyền, bảng vùng biển,
        /// thẻ nhiệm vụ…) lùi xuống chừng này.
        public const float DiamondRowH = 16f;

        /// Mép trái của cột nút (px so với tâm màn hình) – mũi tên cá mập ở mép phải né vào trong.
        public static float SideColLeft => BeachLayout.RefW / 2f - 4 - InventoryArt.HudW;

        /// Ô chữ mẹo / nhắc: chữ pixel có bóng đổ trên nền tối có khung (đọc rõ trên mọi nền – cát, nước, cầu gỗ),
        /// mỗi dòng cách 12 px nên dấu tiếng Việt không chạm dòng trên. Sprite tạo từ đây nên đặt pivot ở giữa đáy.
        public static PixelCanvas TipPanel(string[] lines, Color32 textCol)
        {
            int w = 0, n = 0;
            foreach (var l in lines) if (!string.IsNullOrEmpty(l)) { w = Mathf.Max(w, PixelFont.Measure(l)); n++; }
            int W = w + 12, H = n * 12 + 5;
            var c = new PixelCanvas(W, H);
            Color32 edge = InventoryArt.Frame, bg = new Color32(16, 20, 40, 236);
            c.Rect(1, 0, W - 2, H, edge);
            c.Rect(0, 1, W, H - 2, edge);
            c.Rect(1, 1, W - 2, H - 2, bg);
            c.Rect(2, 1, W - 4, 1, Pal.Lerp(edge, new Color32(255, 255, 255, 255), 0.25f));
            int i = 0;
            foreach (var l in lines)
            {
                if (string.IsNullOrEmpty(l)) continue;
                PixelFont.DrawShadowed(c, l, (W - PixelFont.Measure(l)) / 2, 2 + i * 12, textCol, InventoryArt.Shadow);
                i++;
            }
            return c;
        }

        /// Sprite ô chữ (TipPanel), pivot giữa đáy LÀM TRÒN về nguyên pixel: bề ngang lẻ mà neo ở x,5 thì chữ nằm lệch
        /// nửa pixel → khi chữ / camera di chuyển, nét chữ 1 px lúc mất lúc dày (nhoè trên điện thoại).
        public static Sprite TipSprite(string[] lines, Color32 textCol)
        {
            var c = TipPanel(lines, textCol);
            return c.ToSprite(Mathf.Floor(c.W / 2f), c.H);
        }

        /// Lớp phủ tối toàn màn hình phía sau bảng.
        public static SpriteRenderer Dim(Transform cam, Material m, int order)
        {
            var dc = new PixelCanvas(4, 4);
            dc.Rect(0, 0, 4, 4, new Color32(4, 6, 16, 255));
            var sr = NewSr("Dim", cam, m, order);
            sr.sprite = dc.ToSprite(2, 2);
            sr.transform.localPosition = new Vector3(0, 0, 10);
            sr.transform.localScale = new Vector3(BeachLayout.MaxViewW / 4f + 2, 140, 1);
            return sr;
        }
    }
}
