using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// Hình ảnh săn cá mập: 3 loài cá mập (bóng / vây / ngóc lên cắn / xác nổi bụng), lao móc bay & găm,
    /// thanh máu, tư thế ngồi trên thuyền chèo một tay ném lao.
    public static partial class BeachArt
    {
        // =====================================================================
        //  BA LOÀI CÁ MẬP: 0 thường · 1 đầu búa · 2 trắng lớn
        // =====================================================================
        public static float SharkScale(int kind) => kind == 5 ? 1.9f : kind == 4 ? 1.55f : kind == 3 ? 1.0f : kind == 2 ? 1.35f : kind == 1 ? 1.12f : 1f;
        /// Nửa chiều dài thân (px) – dây kéo xác, va chạm xác với mạn thuyền.
        public static float HuntHalfLen(int kind) => PredLength(kind) / 2f;   // nửa chiều dài thân theo hình nhìn nghiêng mới
        // =====================================================================
        //  LAO MÓC
        // =====================================================================
        public const int HarpoonDirs = 16;

#if UNITY_EDITOR
        /// Lao đang bay: [16 hướng], cán gỗ + mũi thép có ngạnh (lit).
        public static Sprite[] HarpoonFlying()
        {
            var r = new Sprite[HarpoonDirs];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), steel = C(226, 232, 242), steelSh = C(140, 150, 168), rope = C(236, 220, 180);
            for (int d = 0; d < HarpoonDirs; d++)
            {
                float a = d * Mathf.PI * 2f / HarpoonDirs;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), perp = new Vector2(-dir.y, dir.x);
                var c = new PixelCanvas(21, 21);
                Vector2 o = new Vector2(10.5f, 10.5f);
                for (int i = -9; i <= 5; i++)
                {
                    Vector2 p = o + dir * i;
                    c.Set(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), i % 3 == 0 ? woodSh : wood);
                }
                for (int i = 5; i <= 9; i++)
                {
                    Vector2 p = o + dir * i;
                    c.Set(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y), i == 9 ? steel : (i % 2 == 0 ? steel : steelSh));
                }
                foreach (int side in new[] { -1, 1 })
                {
                    Vector2 b = o + dir * 6.2f + perp * side * 1.6f;
                    c.Set(Mathf.FloorToInt(b.x), Mathf.FloorToInt(b.y), steelSh);
                }
                Vector2 t = o - dir * 9.6f;
                c.Set(Mathf.FloorToInt(t.x), Mathf.FloorToInt(t.y), rope);
                r[d] = c.ToSprite(10.5f, 10.5f);
            }
            return r;
        }

        /// Lao găm trên lưng cá mập / xác: cán nghiêng chĩa lên, chân cán chỗ găm vào. [0] nghiêng trái, [1] nghiêng phải.
        public static Sprite[] HarpoonStuck()
        {
            var r = new Sprite[2];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), rope = C(236, 220, 180), blood = C(150, 30, 40);
            for (int v = 0; v < 2; v++)
            {
                var c = new PixelCanvas(9, 10);
                for (int i = 0; i < 8; i++)
                {
                    int x = 2 + i * 5 / 8, y = 1 + i;
                    c.Set(x, y, i % 3 == 0 ? woodSh : wood);
                }
                c.Set(2, 0, rope); c.Set(1, 1, rope);
                c.Set(6, 9, blood); c.Set(7, 9, blood);
                if (v == 1) c.MirrorX();
                c.Outline(C(30, 20, 18));
                r[v] = c.ToSprite(v == 0 ? 6.5f : 2.5f, 9.5f);
            }
            return r;
        }

        /// Thanh máu nhỏ trên đầu cá mập: [0..10] nấc (unlit).
        public static Sprite[] SharkHpBar()
        {
            var r = new Sprite[11];
            for (int n = 0; n <= 10; n++)
            {
                var c = new PixelCanvas(22, 5);
                c.Rect(0, 0, 22, 5, C(14, 10, 20));
                c.Rect(1, 1, 20, 3, C(60, 26, 34));
                int fill = n * 2;
                Color32 col = n > 5 ? C(236, 82, 60) : n > 2 ? C(250, 150, 60) : C(255, 220, 90);
                c.Rect(1, 1, fill, 3, col);
                c.Rect(1, 1, fill, 1, Lerp(col, C(255, 255, 255), 0.4f));
                r[n] = c.ToSprite(11, 5);
            }
            return r;
        }

        /// Nhân vật ngồi thuyền chèo, một tay giơ lao ném: [hướng nhìn 4, khung] (0 = gồng lao trên vai, 1 = vừa phóng).
        public static Sprite[,] SeatedThrow()
        {
            var r = new Sprite[4, 2];
            Color32 wood = C(206, 160, 104), woodSh = C(150, 104, 62), steel = C(226, 232, 242);
            for (int d = 0; d < 4; d++)
                for (int f = 0; f < 2; f++)
                {
                    var c = new PixelCanvas(16, 25);
                    var face = (Facing)d;
                    bool side = face == Facing.Right || face == Facing.Left;
                    if (!side) DrawFrontBack(c, 0, 1, face == Facing.Up, false);
                    else DrawSide(c, 0, 1, false);
                    for (int y = 19; y < 25; y++)
                        for (int x = 0; x < 16; x++) c.Set(x, y, Clear);

                    if (!side)
                    {
                        // xoá tay phải, vẽ lại tay giơ lao
                        for (int y = 13; y < 20; y++) for (int x = 12; x < 14; x++) c.Set(x, y, Clear);
                        if (f == 0)
                        {
                            c.Rect(12, 9, 2, 5, COAT); c.Rect(13, 9, 1, 5, COAT_SH);
                            c.Rect(12, 8, 2, 1, SKIN);
                            // cán lao dựng đứng cạnh đầu; mũi chĩa về hướng ném
                            bool tipUp = face == Facing.Up;
                            for (int y = 0; y <= 12; y++) c.Set(14, y, (y % 3 == 0) ? woodSh : wood);
                            int ty = tipUp ? 0 : 12;
                            c.Set(14, ty, steel); c.Set(14, tipUp ? 1 : 11, steel);
                        }
                        else
                        {
                            // tay duỗi về phía trước (vừa phóng)
                            int hy = face == Facing.Up ? 10 : 15;
                            c.Rect(12, hy - 1, 2, 4, COAT); c.Rect(12, hy + 3, 2, 1, SKIN);
                        }
                    }
                    else
                    {
                        // nhìn ngang: xoá tay gần, giơ tay ra sau đầu cầm lao nằm ngang
                        for (int y = 13; y < 20; y++) for (int x = 6; x < 10; x++) if (c.Get(x, y).Equals(COAT) || c.Get(x, y).Equals(SKIN)) c.Set(x, y, COAT_SH);
                        if (f == 0)
                        {
                            c.Rect(4, 9, 2, 5, COAT); c.Rect(4, 8, 2, 1, SKIN);
                            for (int x = 0; x <= 13; x++) c.Set(x, 7 - x / 7, (x % 3 == 0) ? woodSh : wood);
                            c.Set(14, 5, steel); c.Set(15, 5, steel);
                        }
                        else
                        {
                            c.Rect(9, 13, 4, 2, COAT); c.Rect(13, 13, 2, 2, SKIN);
                        }
                    }
                    if (face == Facing.Left) c.MirrorX();
                    c.Outline(InkDark);
                    r[d, f] = c.ToSprite(8, 19);
                }
            return r;
        }
#endif
    }
}
