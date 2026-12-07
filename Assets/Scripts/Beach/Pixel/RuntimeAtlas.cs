using System.Collections.Generic;
using UnityEngine;

namespace Beach.Pixel
{
    /// <summary>
    /// Atlas riêng cho một cảnh dựng SAU lúc tải game (vd. bên trong thủy cung): gom nhiều PixelCanvas vào 1 tấm texture
    /// → các sprite liền thứ tự vẽ được Unity vẽ gộp (ít draw call). Mỗi canvas được CẮT bỏ viền trong suốt trước khi xếp
    /// → quad nhỏ lại, GPU không phải tô cả màn hình cho một lớp chỉ có vài cây rong (đỡ "overdraw" trên điện thoại).
    /// Cách dùng: Add() từng canvas (giữ chỉ số) → Build() một lần → Get(chỉ số). Destroy() khi bỏ cảnh.
    /// </summary>
    public sealed class RuntimeAtlas
    {
        const int Pad = 2;
        readonly int pageW, pageH;
        readonly string name;

        struct Item { public PixelCanvas c; public int x0, y0, w, h, page, ox, oy; public float px, py; }
        readonly List<Item> items = new List<Item>();
        readonly List<Texture2D> pages = new List<Texture2D>();
        Sprite[] sprites;

        public RuntimeAtlas(string name, int pageW, int pageH) { this.name = name; this.pageW = pageW; this.pageH = pageH; }

        public int PageCount => pages.Count;

        /// Thêm canvas; pivot theo px của canvas gốc (x từ trái, y từ TRÊN xuống – như PixelCanvas.ToSprite).
        /// Trả về chỉ số để lấy sprite sau Build(). Canvas trong suốt hoàn toàn → Get() trả về null.
        public int Add(PixelCanvas c, float pivotX, float pivotY)
        {
            int x0 = c.W, y0 = c.H, x1 = -1, y1 = -1;
            var px = c.Px;                                       // hàng 0 = đáy (thứ tự texture)
            for (int r = 0; r < c.H; r++)
            {
                int row = r * c.W, y = c.H - 1 - r;
                for (int x = 0; x < c.W; x++)
                    if (px[row + x].a != 0)
                    {
                        if (x < x0) x0 = x;
                        if (x > x1) x1 = x;
                        if (y < y0) y0 = y;
                        if (y > y1) y1 = y;
                    }
            }
            var it = new Item { c = c, px = pivotX, py = pivotY, page = -1 };
            if (x1 >= 0) { it.x0 = x0; it.y0 = y0; it.w = x1 - x0 + 1; it.h = y1 - y0 + 1; }
            items.Add(it);
            return items.Count - 1;
        }

        /// Bước xếp (thuần C#, không đụng GPU – công cụ kiểm thử gọi riêng được): xếp kệ, sprite cao trước.
        /// Trả về điểm ảnh từng tấm (hàng 0 = đáy).
        public List<Color32[]> Pack()
        {
            var bufs = new List<Color32[]>();
            var order = new List<int>();
            for (int i = 0; i < items.Count; i++) if (items[i].w > 0 && items[i].w <= pageW && items[i].h <= pageH) order.Add(i);
            order.Sort((a, b) => items[b].h != items[a].h ? items[b].h.CompareTo(items[a].h) : a.CompareTo(b));

            Color32[] buf = null;
            int sx = 0, sy = 0, shelfH = 0;
            foreach (int i in order)
            {
                var it = items[i];
                int w = it.w + Pad, h = it.h + Pad;
                if (buf == null) { buf = new Color32[pageW * pageH]; bufs.Add(buf); sx = sy = shelfH = 0; }
                if (sx + w > pageW) { sx = 0; sy += shelfH; shelfH = 0; }
                if (sy + h > pageH) { buf = new Color32[pageW * pageH]; bufs.Add(buf); sx = sy = shelfH = 0; }
                // hàng r của phần cắt (đếm từ đáy) = dòng canvas y0 + h - 1 - r = hàng Px (H - 1 - dòng)
                for (int r = 0; r < it.h; r++)
                {
                    int srcRow = it.c.H - 1 - (it.y0 + it.h - 1 - r);
                    System.Array.Copy(it.c.Px, srcRow * it.c.W + it.x0, buf, (sy + r) * pageW + sx, it.w);
                }
                it.page = bufs.Count - 1; it.ox = sx; it.oy = sy;
                items[i] = it;
                sx += w;
                if (h > shelfH) shelfH = h;
            }
            return bufs;
        }

        /// Chỗ của sprite i trong atlas (sau Pack): tấm, ô (px, gốc dưới trái) và pivot chuẩn hoá như Sprite.Create.
        public bool Slot(int i, out int page, out RectInt rect, out Vector2 pivot)
        {
            var it = items[i];
            page = it.page; rect = new RectInt(it.ox, it.oy, it.w, it.h);
            pivot = it.w > 0 ? new Vector2((it.px - it.x0) / it.w, (it.h - (it.py - it.y0)) / it.h) : Vector2.zero;
            return it.w > 0 && it.page >= 0;
        }

        /// Xếp rồi đẩy lên GPU; bỏ bản sao trên RAM.
        public void Build()
        {
            foreach (var it in items)
                if (it.w > pageW || it.h > pageH) Debug.LogWarning("[Beach] " + name + ": sprite quá to " + it.w + "x" + it.h);
            var bufs = Pack();
            foreach (var buf in bufs) Flush(NewPage(), buf);

            sprites = new Sprite[items.Count];
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                it.c = null;                                     // thả canvas cho GC
                items[i] = it;
                if (!Slot(i, out int page, out var rect, out var pivot) || page >= pages.Count) continue;
                sprites[i] = Sprite.Create(pages[page], new Rect(rect.x, rect.y, rect.width, rect.height), pivot, BeachLayout.PPU, 0, SpriteMeshType.FullRect);
            }
        }

        public Sprite Get(int index) => sprites != null && index >= 0 && index < sprites.Length ? sprites[index] : null;

        Texture2D NewPage()
        {
            var t = PixelCanvas.NewTexture(pageW, pageH);
            t.name = name + pages.Count;
            pages.Add(t);
            return t;
        }

        static void Flush(Texture2D t, Color32[] buf)
        {
            t.SetPixels32(buf);
            t.Apply(false, true);                                 // không cần đọc lại trên CPU → giải phóng RAM
        }

        public void Destroy()
        {
            if (sprites != null) foreach (var s in sprites) if (s != null) Object.Destroy(s);
            foreach (var p in pages) if (p != null) Object.Destroy(p);
            sprites = null;
            pages.Clear();
            items.Clear();
        }
    }

    /// <summary>
    /// Atlas nhỏ thêm dần lúc chạy (vd. cá trong bể – đổi khi người chơi thả / vớt cá). Đầy thì Reset() rồi thêm lại.
    /// Gọi ApplyIfDirty() một lần mỗi khung hình sau khi thêm.
    /// </summary>
    public sealed class LiveAtlas
    {
        const int Pad = 2;
        readonly int size;
        readonly Texture2D tex;
        readonly Color32[] buf;
        readonly List<Sprite> made = new List<Sprite>();
        int sx, sy, shelfH;
        bool dirty;

        public LiveAtlas(string name, int size)
        {
            this.size = size;
            tex = PixelCanvas.NewTexture(size, size);
            tex.name = name;
            buf = new Color32[size * size];
        }

        public bool TryAdd(PixelCanvas c, float pivotX, float pivotY, out Sprite s)
        {
            s = null;
            int w = c.W + Pad, h = c.H + Pad;
            if (c.W > size || c.H > size) return false;
            if (sx + w > size) { sx = 0; sy += shelfH; shelfH = 0; }
            if (sy + h > size) return false;
            for (int r = 0; r < c.H; r++) System.Array.Copy(c.Px, r * c.W, buf, (sy + r) * size + sx, c.W);
            var pivot = new Vector2(pivotX / c.W, (c.H - pivotY) / c.H);
            s = Sprite.Create(tex, new Rect(sx, sy, c.W, c.H), pivot, BeachLayout.PPU, 0, SpriteMeshType.FullRect);
            made.Add(s);
            sx += w;
            if (h > shelfH) shelfH = h;
            dirty = true;
            return true;
        }

        /// Xoá hết (sprite cũ bị huỷ – nơi dùng phải tạo lại).
        public void Reset()
        {
            foreach (var s in made) if (s != null) Object.Destroy(s);
            made.Clear();
            System.Array.Clear(buf, 0, buf.Length);
            sx = sy = shelfH = 0;
            dirty = true;
        }

        public void ApplyIfDirty()
        {
            if (!dirty) return;
            tex.SetPixels32(buf);
            tex.Apply(false, false);
            dirty = false;
        }

        public void Destroy()
        {
            foreach (var s in made) if (s != null) Object.Destroy(s);
            made.Clear();
            if (tex != null) Object.Destroy(tex);
        }
    }
}
