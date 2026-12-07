#if UNITY_EDITOR
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Hình ảnh tuyến Đảo Băng: lão thuyền trưởng, icon trên đầu ông, nút gọi trên đầu người chơi.
    public static partial class BeachArt
    {
        // =====================================================================
        //  LÃO THUYỀN TRƯỞNG – mũ lông có vành che tai, râu bạc, áo dạ cổ lông, tẩu thuốc
        // =====================================================================
        public static Sprite[] Captain()
        {
            return new[] { CaptainFrame(0, false), CaptainFrame(1, false), CaptainFrame(0, true) };
        }

        static Sprite CaptainFrame(int breath, bool blink)
        {
            var c = new PixelCanvas(18, 27);
            int y0 = 4 + breath;
            Color32 skin = C(226, 172, 132), skinSh = C(186, 132, 100), eye = C(26, 20, 24);
            Color32 fur = C(150, 112, 78), furHi = C(196, 160, 116), furSh = C(108, 78, 56);
            Color32 beard = C(236, 238, 240), beardSh = C(196, 200, 210);
            Color32 coat = C(38, 52, 92), coatSh = C(26, 34, 64), coatHi = C(64, 84, 136), brass = C(240, 196, 82);
            Color32 pants = C(46, 42, 54), boot = C(34, 26, 24), pipe = C(110, 66, 40), ember = C(255, 150, 60);

            // chân + ủng
            c.Rect(6, y0 + 17, 2, 23 - (y0 + 17), pants); c.Rect(10, y0 + 17, 2, 23 - (y0 + 17), pants);
            c.Rect(5, 23, 3, 1, boot); c.Rect(10, 23, 3, 1, boot);
            // áo dạ dài, hai hàng khuy đồng, cổ lông
            c.Rect(4, y0 + 10, 10, 8, coat);
            c.Rect(12, y0 + 10, 2, 8, coatSh);
            c.Rect(4, y0 + 10, 1, 8, coatHi);
            for (int k = 0; k < 3; k++) { c.Set(7, y0 + 12 + k * 2, brass); c.Set(10, y0 + 12 + k * 2, brass); }
            c.Rect(4, y0 + 17, 10, 1, coatSh);
            c.Rect(4, y0 + 9, 10, 2, fur); c.Rect(4, y0 + 9, 10, 1, furHi);       // cổ lông
            // tay: tay phải cầm tẩu
            c.Rect(2, y0 + 10, 2, 5, coat); c.Rect(14, y0 + 10, 2, 5, coatSh);
            c.Rect(2, y0 + 15, 2, 1, skin); c.Rect(14, y0 + 15, 2, 1, skinSh);
            // mặt + râu bạc dài
            c.Rect(5, y0 + 5, 8, 3, skin);
            c.Rect(5, y0 + 5, 8, 1, skinSh);
            if (blink) { c.Set(7, y0 + 6, skinSh); c.Set(10, y0 + 6, skinSh); }
            else { c.Set(7, y0 + 6, eye); c.Set(10, y0 + 6, eye); }
            c.Rect(6, y0 + 5, 2, 1, beard); c.Rect(10, y0 + 5, 2, 1, beard);      // lông mày bạc rậm
            c.Rect(5, y0 + 7, 8, 4, beard);
            c.Rect(6, y0 + 11, 6, 1, beard);
            c.Rect(7, y0 + 12, 4, 1, beardSh);
            c.Rect(11, y0 + 8, 2, 3, beardSh);
            c.Set(8, y0 + 8, skinSh);                                               // miệng sau râu
            // tẩu thuốc chĩa sang phải, đầu tẩu cháy đỏ
            c.Set(12, y0 + 8, pipe); c.Set(13, y0 + 8, pipe); c.Rect(14, y0 + 7, 2, 2, pipe); c.Set(14, y0 + 6, ember);
            // mũ lông: chóp + vành che tai + quả bông
            c.Rect(4, y0 + 1, 10, 4, fur);
            c.Rect(5, y0, 8, 1, fur);
            c.Rect(4, y0 + 1, 10, 1, furHi);
            c.Rect(12, y0 + 1, 2, 4, furSh);
            c.Rect(3, y0 + 4, 2, 5, fur); c.Rect(13, y0 + 4, 2, 5, furSh);        // vành che tai
            c.Rect(7, y0 - 1, 4, 1, beard); c.Rect(8, y0 - 2, 2, 1, beard);        // quả bông tuyết
            for (int x = 4; x < 14; x += 2) c.Set(x, y0 + 2, Lerp(fur, furHi, 0.5f));  // vân lông
            c.Outline(C(24, 18, 28));
            return c.ToSprite(9, 25);
        }

        /// Icon con tàu phá băng nhỏ + bông tuyết nhảy trên đầu thuyền trưởng (unlit).
        public static Sprite FerryMark() => FerryMarkCanvas().ToSprite(10, 17);

        static PixelCanvas FerryMarkCanvas()
        {
            var c = new PixelCanvas(20, 18);
            Color32 red = C(220, 52, 52), white = C(250, 252, 255), ice = C(150, 220, 255), steel = C(130, 140, 160);
            // thân tàu
            c.Poly(red, new Vector2(2, 11), new Vector2(17, 11), new Vector2(15, 15), new Vector2(4, 15));
            c.Rect(3, 11, 14, 1, white);
            c.Rect(7, 7, 6, 4, white); c.Rect(8, 8, 1, 1, ice); c.Rect(10, 8, 1, 1, ice);
            c.Rect(13, 6, 2, 5, C(236, 186, 48));
            // bông tuyết trên cao
            int sx = 4, sy = 4;
            c.Set(sx, sy, white); c.Set(sx - 1, sy, ice); c.Set(sx + 1, sy, ice); c.Set(sx, sy - 1, ice); c.Set(sx, sy + 1, ice);
            c.Set(sx - 2, sy - 2, ice); c.Set(sx + 2, sy - 2, ice); c.Set(sx - 2, sy + 2, ice); c.Set(sx + 2, sy + 2, ice);
            c.Set(16, 2, white); c.Set(17, 3, ice); c.Set(15, 3, ice);
            c.Rect(1, 16, 18, 1, steel);
            c.Outline(C(14, 20, 40));
            c.Outline(C(150, 220, 255, 110));
            return c;
        }

        /// Nút gọi thuyền trưởng trên đầu người chơi.
        public static Sprite FerryBadge(bool glow) => BadgeWith((c, ox, oy) =>
        {
            var m = FerryMarkCanvas();
            for (int y = 1; y < m.H - 1; y++)
                for (int x = 1; x < m.W - 1; x++)
                {
                    var p = m.Get(x, y);
                    if (p.a > 200 && x / 2 + ox - 1 < c.W && y / 2 + oy + 2 < c.H) c.Set(ox + 1 + x * 3 / 4, oy + 1 + y * 3 / 4, p);
                }
        }, glow);
    }
}
#endif
