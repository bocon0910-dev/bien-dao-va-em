using UnityEngine;

namespace Beach.Pixel
{
    /// <summary>
    /// Bộ đệm pixel trên CPU, toạ độ y hướng xuống (hàng 0 = trên cùng) cho dễ vẽ tay.
    /// Xuất ra Texture2D / Sprite lọc Point để giữ nét pixel.
    /// </summary>
    public class PixelCanvas
    {
        public readonly int W, H;
        public readonly Color32[] Px;

        public PixelCanvas(int w, int h)
        {
            W = w; H = h;
            Px = new Color32[w * h];
        }

        public bool In(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public void Clear() => System.Array.Clear(Px, 0, Px.Length);
        int Idx(int x, int y) => (H - 1 - y) * W + x;

        public Color32 Get(int x, int y) => In(x, y) ? Px[Idx(x, y)] : default;
        public bool Opaque(int x, int y) => In(x, y) && Px[Idx(x, y)].a > 0;

        public void Set(int x, int y, Color32 c)
        {
            if (In(x, y)) Px[Idx(x, y)] = c;
        }

        /// Chỉ vẽ lên pixel đã có màu (dùng cho chi tiết bên trong hình).
        public void SetIfOpaque(int x, int y, Color32 c)
        {
            if (Opaque(x, y)) Px[Idx(x, y)] = c;
        }

        public void Blend(int x, int y, Color32 c)
        {
            if (!In(x, y)) return;
            int i = Idx(x, y);
            Color32 d = Px[i];
            float a = c.a / 255f;
            float da = d.a / 255f;
            float oa = a + da * (1 - a);
            if (oa <= 0) return;
            Px[i] = new Color32(
                (byte)((c.r * a + d.r * da * (1 - a)) / oa),
                (byte)((c.g * a + d.g * da * (1 - a)) / oa),
                (byte)((c.b * a + d.b * da * (1 - a)) / oa),
                (byte)(oa * 255));
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++)
                    Set(i, j, c);
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            int x0 = Mathf.FloorToInt(cx - rx), x1 = Mathf.CeilToInt(cx + rx);
            int y0 = Mathf.FloorToInt(cy - ry), y1 = Mathf.CeilToInt(cy + ry);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                }
        }

        /// Tô đa giác (quy tắc chẵn-lẻ) theo từng hàng quét, không khử răng cưa.
        public void Poly(Color32 c, params Vector2[] pts)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in pts) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            var xs = new System.Collections.Generic.List<float>();
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
            {
                float sy = y + 0.5f;
                xs.Clear();
                for (int i = 0; i < pts.Length; i++)
                {
                    Vector2 a = pts[i], b = pts[(i + 1) % pts.Length];
                    if ((a.y <= sy && b.y > sy) || (b.y <= sy && a.y > sy))
                        xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
                }
                xs.Sort();
                for (int k = 0; k + 1 < xs.Count; k += 2)
                {
                    int xa = Mathf.CeilToInt(xs[k] - 0.5f), xb = Mathf.FloorToInt(xs[k + 1] - 0.5f);
                    for (int x = xa; x <= xb; x++) Set(x, y, c);
                }
            }
        }

        /// Viền 1px quanh mọi pixel có màu – đặc trưng của pixel art chất lượng cao.
        public void Outline(Color32 c, bool diagonals = false)
        {
            var mark = new bool[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (Opaque(x, y)) continue;
                    bool n = Opaque(x - 1, y) || Opaque(x + 1, y) || Opaque(x, y - 1) || Opaque(x, y + 1);
                    if (!n && diagonals)
                        n = Opaque(x - 1, y - 1) || Opaque(x + 1, y - 1) || Opaque(x - 1, y + 1) || Opaque(x + 1, y + 1);
                    if (n) mark[y * W + x] = true;
                }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (mark[y * W + x]) Set(x, y, c);
        }

        public void MirrorX()
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W / 2; x++)
                {
                    var a = Get(x, y);
                    Set(x, y, Get(W - 1 - x, y));
                    Set(W - 1 - x, y, a);
                }
        }

        public Texture2D ToTexture()
        {
            var t = NewTexture(W, H);
            t.SetPixels32(Px);
            t.Apply(false, false);
            return t;
        }

        /// <param name="pivotX">pivot theo pixel, tính từ trái</param>
        /// <param name="pivotY">pivot theo pixel, tính từ TRÊN xuống (cùng hệ toạ độ khi vẽ)</param>
        public Sprite ToSprite(float pivotX, float pivotY)
        {
            Beach.ProceduralAudit.Note("vẽ hình " + W + "×" + H);
            if (Filter != null) Filter(this);
            if (PreviewCapture != null) { PreviewCapture(this); return null; }
            if (SpriteAtlas.Active && SpriteAtlas.TryAdd(this, pivotX, pivotY, out var s)) return s;
            return MakeSprite(ToTexture(), pivotX, pivotY);
        }

        /// Luôn tạo texture riêng (không gộp atlas) – dùng cho cookie của đèn 2D.
        public Sprite ToSpriteOwn(float pivotX, float pivotY)
        {
            Beach.ProceduralAudit.Note("vẽ hình riêng " + W + "×" + H);
            if (PreviewCapture != null) { PreviewCapture(this); return null; }
            return MakeSprite(ToTexture(), pivotX, pivotY);
        }

        /// Chỉ dùng cho công cụ xem trước art ngoài Unity: nếu gán, ToSprite() chỉ gom canvas lại.
        public static System.Action<PixelCanvas> PreviewCapture;

        /// Bộ lọc áp lên canvas ngay trước khi thành sprite (vd. phủ tuyết cả loạt đồ vật ở Đảo Băng). null = không lọc.
        public static System.Action<PixelCanvas> Filter;

        public static Texture2D NewTexture(int w, int h)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        public static Sprite MakeSprite(Texture2D t, float pivotX, float pivotY)
        {
            var pivot = new Vector2(pivotX / t.width, (t.height - pivotY) / t.height);
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, BeachLayout.PPU, 0, SpriteMeshType.FullRect);
        }
    }

    public static class Pal
    {
        public static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        public static Color32 Mul(Color32 c, float k) =>
            new Color32((byte)Mathf.Clamp(c.r * k, 0, 255), (byte)Mathf.Clamp(c.g * k, 0, 255), (byte)Mathf.Clamp(c.b * k, 0, 255), c.a);

        public static Color32 Lerp(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);
    }

    public static class Noise
    {
        public static float Hash(int x, int y, int s = 0)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        public static float Value(float x, float y, int s = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Value1(float x, int s = 0) => Value(x, 0.5f, s);

        static readonly float[] B4 =
        {
            0, 8, 2, 10,
            12, 4, 14, 6,
            3, 11, 1, 9,
            15, 7, 13, 5
        };

        /// Ngưỡng dither Bayer 4x4 trong khoảng (0,1).
        public static float Bayer(int x, int y) => (B4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;
    }
}
