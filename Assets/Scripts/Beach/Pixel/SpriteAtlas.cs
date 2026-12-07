using System.Collections.Generic;
using UnityEngine;

namespace Beach.Pixel
{
    /// <summary>
    /// Atlas dựng lúc chạy: trong lúc BeachGame dựng cảnh (Begin → End), mọi PixelCanvas.ToSprite()
    /// được xếp chung vào vài tấm texture 2048×2048 thay vì mỗi sprite một texture riêng.
    /// Sprite cùng texture + cùng material được Unity vẽ gộp (batch) → ít draw call hơn hẳn.
    /// Sprite tạo SAU khi End (thẻ cá, chữ thông báo…) vẫn có texture riêng như cũ.
    /// </summary>
    public static class SpriteAtlas
    {
        public const int Size = 2048;
        const int Pad = 2, MaxSide = 512;

        static readonly List<Texture2D> pages = new List<Texture2D>();
        static Texture2D cur;
        static Color32[] buf;
        static int sx, sy, shelfH, packed, usedPx;

        public static bool Active { get; private set; }
        public static int PageCount => pages.Count;

        public static void Begin()
        {
            // Play lại trong editor (không reload domain): bỏ các tấm của lần chơi trước
            foreach (var p in pages) if (p != null) Object.Destroy(p);
            pages.Clear();
            Active = true;
            cur = null;
            packed = usedPx = 0;
        }

        /// Đẩy dữ liệu lên GPU, giải phóng bản sao trên RAM.
        public static void End()
        {
            Flush();
            Active = false;
            buf = null;
            Debug.Log("[Beach] Atlas: " + packed + " sprite trong " + pages.Count + " tấm " + Size + "², dùng " +
                      Mathf.RoundToInt(100f * usedPx / Mathf.Max(1, pages.Count * Size * Size)) + "% diện tích");
        }

        public static bool TryAdd(PixelCanvas c, float pivotX, float pivotY, out Sprite s)
        {
            s = null;
            if (c.W > MaxSide || c.H > MaxSide) return false;
            int w = c.W + Pad, h = c.H + Pad;
            if (cur == null) NewPage();
            if (sx + w > Size) { sx = 0; sy += shelfH; shelfH = 0; }
            if (sy + h > Size) { Flush(); NewPage(); }

            int ox = sx, oy = sy;
            // Px đã theo thứ tự hàng của texture (hàng 0 = đáy) → chép thẳng từng hàng
            for (int r = 0; r < c.H; r++)
                System.Array.Copy(c.Px, r * c.W, buf, (oy + r) * Size + ox, c.W);
            sx += w;
            if (h > shelfH) shelfH = h;
            packed++;
            usedPx += c.W * c.H;

            var pivot = new Vector2(pivotX / c.W, (c.H - pivotY) / c.H);
            s = Sprite.Create(cur, new Rect(ox, oy, c.W, c.H), pivot, BeachLayout.PPU, 0, SpriteMeshType.FullRect);
            return true;
        }

        static void NewPage()
        {
            cur = PixelCanvas.NewTexture(Size, Size);
            cur.name = "BeachAtlas" + pages.Count;
            buf = new Color32[Size * Size];
            pages.Add(cur);
            sx = sy = shelfH = 0;
        }

        static void Flush()
        {
            if (cur == null) return;
            cur.SetPixels32(buf);
            cur.Apply(false, true);
            cur = null;
        }
    }
}
