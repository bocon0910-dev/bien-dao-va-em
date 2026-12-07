using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.UI
{
    /// Biểu tượng của từng nhiệm vụ (thẻ nhiệm vụ góc trái).
    public enum QuestIcon { Fish = 0, Coin = 1, Rod = 2, Boat = 3, Motorboat = 4, Harpoon = 5, Shark = 6, Trawler = 7, Island = 8, Check = 9 }

    /// <summary>
    /// Hình pixel cho hệ thống nhiệm vụ / hướng dẫn: icon nhiệm vụ 11×11, bàn tay chỉ (hoạt ảnh chạm),
    /// chân dung lão thuyền trưởng cho hộp thoại.
    /// Toạ độ PixelCanvas: (0,0) góc trên trái, y hướng xuống. Ánh sáng từ trên-trái.
    /// </summary>
    public static class QuestArt
    {
        /// Biểu tượng vuông IconSize×IconSize, nền trong suốt, có viền tối.
        public const int IconSize = 11;
        /// Bàn tay chỉ (ngón trỏ chỉ lên-trái). Đầu ngón trỏ nằm ở (HandTipX, HandTipY).
        public const int HandW = 14, HandH = 16, HandTipX = 1, HandTipY = 1;
#if UNITY_EDITOR
        /// Chân dung thuyền trưởng (bán thân) PortraitSize×PortraitSize.
        public const int PortraitSize = 30;
#endif

        static Color32 Ink => InventoryArt.Ink;

        /// Vẽ một bản đồ ký tự: '.' = trống, ký tự khác tra trong bảng màu (cặp ký tự, màu).
        static void Map(PixelCanvas c, string[] rows, string keys, params Color32[] cols)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    int k = keys.IndexOf(rows[y][x]);
                    if (k >= 0) c.Set(x, y, cols[k]);
                }
        }

        // =====================================================================
        //  ICON NHIỆM VỤ 11×11
        // =====================================================================
        public static PixelCanvas Icon(QuestIcon k)
        {
            var c = new PixelCanvas(IconSize, IconSize);
            switch (k)
            {
                case QuestIcon.Fish: Fish(c); break;
                case QuestIcon.Coin: Coin(c); break;
                case QuestIcon.Rod: Rod(c); break;
                case QuestIcon.Boat: Boat(c); break;
                case QuestIcon.Motorboat: Motorboat(c); break;
                case QuestIcon.Harpoon: Harpoon(c); break;
                case QuestIcon.Shark: Shark(c); break;
                case QuestIcon.Trawler: Trawler(c); break;
                case QuestIcon.Island: Island(c); break;
                default: Check(c); break;
            }
            return c;
        }

        static void Fish(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "...........",
                "....dd.....",
                "..hhhhb..d.",
                ".hehhbbbdd.",
                ".bbbbbbbd..",
                ".wwwwbbbdd.",
                "..wwwbd..d.",
                "....d......",
                "...........",
                "...........",
            }, "hbdwe", C(214, 236, 252), C(128, 176, 226), C(62, 98, 162), C(236, 244, 250), Ink);
            c.Outline(Ink);
        }

        static void Coin(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "...hhhgg...",
                "..hgggggs..",
                ".hgfffffgs.",
                ".gffhsffgs.",
                ".gffhsffgs.",
                ".gffhsffgs.",
                ".gfffffggs.",
                "..gggggss..",
                "...sssss...",
                "...........",
            }, "hgfs", C(255, 244, 170), C(250, 200, 60), C(228, 164, 44), C(176, 112, 30));
            c.Outline(Ink);
        }

        static void Rod(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "........r..",
                ".......r...",
                "......R....",
                ".....R.....",
                "...mmR.....",
                "...mMr.....",
                "..hk.......",
                ".hk........",
                ".k.........",
                "...........",
            }, "rRmMhk", C(214, 160, 96), C(160, 104, 56), C(214, 222, 236), C(120, 130, 154), C(170, 104, 58), C(104, 60, 34));
            c.Outline(Ink);
            // dây câu thả từ đầu cần (vẽ sau viền, mảnh 1px)
            Color32 line = C(236, 240, 250);
            c.Set(9, 1, line); c.Set(9, 2, line); c.Set(9, 3, line); c.Set(9, 4, line); c.Set(9, 5, line);
            c.Set(9, 6, C(200, 210, 225)); c.Set(8, 7, C(200, 210, 225)); c.Set(9, 7, C(200, 210, 225));
        }

        static void Boat(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "........aa.",
                "........aa.",
                ".......o...",
                ".h....o..h.",
                ".hhhhhhhhh.",
                ".wwwwwwwww.",
                "..ddddddd..",
                "...ddddd...",
                ".bb......b.",
                "...........",
            }, "aohwdb", C(236, 196, 132), C(196, 146, 86), C(232, 176, 108), C(182, 118, 64), C(124, 76, 44), C(90, 160, 220));
            c.Outline(Ink);
        }

        static void Motorboat(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "...........",
                "...ttttt...",
                "...wgwgg...",
                ".wwwwwwwww.",
                ".mrrrrrrr..",
                ".mswwwww...",
                "..sssss....",
                ".bb......b.",
                "...........",
                "...........",
            }, "tgwrsmb", C(226, 60, 56), C(110, 190, 236), C(250, 250, 252), C(220, 52, 52), C(176, 188, 206), C(70, 76, 96), C(90, 160, 220));
            c.Outline(Ink);
        }

        static void Harpoon(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "......hhhh.",
                ".......hss.",
                "......shss.",
                ".....r.s.s.",
                "....r......",
                "...r.......",
                "..r........",
                ".r.........",
                "...........",
                "...........",
            }, "hsr", C(236, 242, 250), C(146, 158, 182), C(176, 112, 60));
            c.Outline(Ink);
        }

        static void Shark(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                ".........d.",
                "........hg.",
                "......hhgd.",
                ".....hggd..",
                "....hgggd..",
                "...hggggd..",
                ".ffhgggdff.",
                ".bfffffffb.",
                ".BBbBBBbBB.",
                "...........",
            }, "hgdfbB", C(172, 182, 198), C(112, 122, 142), C(68, 74, 94), C(236, 248, 255), C(70, 140, 210), C(40, 90, 160));
            c.Outline(Ink);
        }

        static void Trawler(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "......m....",
                "....mmmmm..",
                ".oooo.mb...",
                ".wkkw.m.b..",
                ".wwww.m..b.",
                ".nnnnnnnnn.",
                ".nnnnnnnnn.",
                "..rrrrrrr..",
                "...........",
                "...........",
            }, "mobwknr", C(214, 222, 236), C(230, 120, 40), C(214, 222, 236), C(246, 246, 250), C(100, 180, 230), C(50, 92, 168), C(200, 52, 48));
            c.Outline(Ink);
        }

        static void Island(PixelCanvas c)
        {
            Map(c, new[]
            {
                "...........",
                "......w....",
                ".....wws...",
                "....wwwss..",
                "..w.wiiss..",
                ".wwiiiiIs..",
                ".iiiiiiIIs.",
                ".ccccccccc.",
                "..c.ccc.c..",
                "...........",
                "...........",
            }, "wsiIc", C(252, 254, 255), C(184, 214, 242), C(140, 204, 244), C(84, 146, 208), C(52, 112, 186));
            c.Outline(Ink);
        }

        static void Check(PixelCanvas c)
        {
            Color32 g = C(80, 196, 104), hi = C(150, 236, 150), sh = C(44, 132, 70), wh = C(250, 255, 250);
            c.Ellipse(5.5f, 5.5f, 4.5f, 4.5f, g);
            Map(c, new[]
            {
                "...........",
                "...hhh.....",
                "..h........",
                ".h.........",
                ".h.........",
                "...........",
                "...........",
                ".........s.",
                "........s..",
                "......ss...",
                "...........",
            }, "hs", hi, sh);
            // dấu tick trắng, có bóng tối bên dưới
            int[] tx = { 3, 4, 5, 6, 7, 8 }, ty = { 5, 6, 7, 6, 5, 4 };
            for (int i = 0; i < tx.Length; i++) { c.Set(tx[i], ty[i] + 1, sh); }
            for (int i = 0; i < tx.Length; i++) c.Set(tx[i], ty[i], wh);
            c.Set(8, 3, wh); c.Set(2, 4, wh);
            c.Outline(Ink);
        }

#if UNITY_EDITOR
        // =====================================================================
        //  BÀN TAY CHỈ 14×16 – ngón trỏ chỉ lên-trái, cổ tay áo ở dưới-phải
        // =====================================================================
        /// pressed = ngón tay đang ấn xuống (khung 2 của hoạt ảnh chạm).
        public static PixelCanvas Hand(bool pressed)
        {
            var c = new PixelCanvas(HandW, HandH);
            Color32 s = C(255, 236, 214), hi = C(255, 252, 244), sh = C(232, 186, 156), line = C(214, 160, 130);
            Color32 cuff = C(78, 108, 168), cuffHi = C(120, 152, 210), cuffSh = C(46, 64, 112), gold = C(255, 214, 80);
            // khung nhả; khung ấn: cả bàn tay dịch 1px về phía đầu ngón (lên-trái), ngón ngắn lại 1px nên đầu ngón vẫn ở (HandTipX, HandTipY)
            string[] up =
            {
                "..............",
                ".hh...........",
                ".hss..........",
                "..hss.........",
                "...hss........",
                "....hssh......",
                "....hsshss....",
                "...hlssslss...",
                "..hsslssslsd..",
                "..hssslsssscC.",
                "...dssslssccC.",
                "....dssssccCC.",
                ".....ddsccCCC.",
                "......dcccCC..",
                ".......cgCC...",
                "........CC....",
            };
            var t = new PixelCanvas(HandW, HandH);
            Map(t, up, "hsldcCg", hi, s, line, sh, cuff, cuffSh, gold);
            int o = pressed ? 1 : 0;
            for (int y = 0; y < HandH; y++)
                for (int x = 0; x < HandW; x++)
                {
                    var p = t.Get(x, y);
                    if (p.a > 0 && x - o >= HandTipX && y - o >= HandTipY) c.Set(x - o, y - o, p);
                }
            if (pressed) { c.Set(HandTipX, HandTipY, hi); c.Set(HandTipX + 1, HandTipY, hi); c.Set(HandTipX, HandTipY + 1, hi); }
            c.Outline(Ink);
            if (pressed)
            {
                // tia chạm quanh đầu ngón (vẽ sau viền để không bị viền dính)
                Color32 burst = C(255, 236, 120);
                c.Set(0, 0, burst); c.Set(4, 0, burst); c.Set(0, 4, burst);
            }
            return c;
        }

        // =====================================================================
        //  CHÂN DUNG LÃO THUYỀN TRƯỞNG 30×30 – mũ lông có huy hiệu, râu bạc, áo dạ cổ lông
        // =====================================================================
        public static PixelCanvas CaptainPortrait(bool talking)
        {
            int N = PortraitSize;
            var c = new PixelCanvas(N, N);
            // nền: ô bo góc màu navy nhạt + quầng sáng sau đầu
            Color32 bg = C(34, 42, 76), bgHi = C(46, 58, 102), edge = C(52, 64, 108);
            c.Rect(1, 0, N - 2, N, bg); c.Rect(0, 1, N, N - 2, bg);
            c.Ellipse(14, 12, 11, 11, bgHi);
            for (int i = 2; i < N - 2; i++) { c.Set(i, 0, edge); c.Set(i, N - 1, edge); c.Set(0, i, edge); c.Set(N - 1, i, edge); }
            c.Set(1, 1, edge); c.Set(N - 2, 1, edge); c.Set(1, N - 2, edge); c.Set(N - 2, N - 2, edge);

            var b = Bust(talking);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = b.Get(x, y);
                    if (p.a > 0 && c.Get(x, y).a > 0) c.Set(x, y, p);
                }
            return c;
        }

        static PixelCanvas Bust(bool talking)
        {
            var c = new PixelCanvas(PortraitSize, PortraitSize);
            Color32 skin = C(226, 172, 132), skinSh = C(186, 132, 100), skinHi = C(240, 196, 160), nose = C(230, 150, 124), eye = C(26, 20, 24);
            Color32 fur = C(150, 112, 78), furHi = C(196, 160, 116), furSh = C(108, 78, 56);
            Color32 beard = C(236, 238, 240), beardSh = C(196, 200, 210), beardHi = C(255, 255, 255);
            Color32 coat = C(38, 52, 92), coatSh = C(26, 34, 64), coatHi = C(64, 84, 136), brass = C(240, 196, 82), brassSh = C(176, 124, 40);
            Color32 pipe = C(110, 66, 40), ember = C(255, 150, 60);

            // --- áo dạ + vai ---
            c.Poly(coat, new Vector2(2, 30), new Vector2(4, 25), new Vector2(9, 22), new Vector2(22, 22), new Vector2(27, 25), new Vector2(29, 30));
            c.Poly(coatSh, new Vector2(20, 22), new Vector2(22, 22), new Vector2(27, 25), new Vector2(29, 30), new Vector2(22, 30));
            c.Line(4, 25, 8, 23, coatHi); c.Line(3, 27, 3, 29, coatHi);
            c.Line(15, 24, 15, 29, coatSh);                                     // nẹp áo
            c.Set(13, 25, brass); c.Set(13, 28, brass); c.Set(18, 25, brass); c.Set(18, 28, brass);
            c.Set(13, 26, brassSh); c.Set(18, 26, brassSh); c.Set(13, 29, brassSh); c.Set(18, 29, brassSh);
            // cổ lông
            c.Rect(8, 21, 15, 3, fur); c.Rect(7, 22, 17, 2, fur);
            c.Rect(8, 21, 13, 1, furHi);
            c.Rect(20, 22, 4, 2, furSh);
            for (int x = 9; x < 22; x += 3) c.Set(x, 23, furSh);

            // --- mặt ---
            c.Ellipse(15.5f, 14, 6.5f, 6.5f, skin);
            c.Rect(19, 10, 3, 9, skinSh);                                       // má phía xa tối
            c.Rect(10, 11, 2, 3, skinHi);
            // tai trái (phía gần) bị vành mũ che, chỉ lộ dái tai
            // --- râu dài ---
            c.Poly(beard, new Vector2(9, 15), new Vector2(22, 15), new Vector2(22, 20), new Vector2(18, 25), new Vector2(15, 26), new Vector2(11, 23), new Vector2(9, 19));
            c.Poly(beardSh, new Vector2(19, 16), new Vector2(22, 15), new Vector2(22, 20), new Vector2(18, 25), new Vector2(16, 25), new Vector2(19, 21));
            c.Line(11, 19, 13, 23, beardSh); c.Line(15, 21, 15, 24, beardSh);
            c.Set(10, 16, beardHi); c.Set(11, 17, beardHi);
            // miệng (chỉ vùng này khác giữa 2 khung)
            if (talking)
            {
                c.Rect(14, 17, 4, 2, C(96, 32, 40));
                c.Rect(15, 18, 2, 1, C(200, 92, 96));
                c.Rect(14, 17, 4, 1, C(60, 20, 28));
            }
            else
            {
                c.Rect(14, 17, 4, 1, skinSh);
                c.Set(15, 18, beardSh); c.Set(16, 18, beardSh);
            }
            // ria mép rậm vểnh hai bên
            c.Rect(12, 15, 8, 2, beard);
            c.Set(11, 16, beard); c.Set(20, 16, beardSh); c.Set(10, 17, beard); c.Set(21, 17, beardSh);
            c.Rect(12, 15, 4, 1, beardHi);
            c.Rect(17, 16, 3, 1, beardSh);
            // mũi to đỏ (hướng sang phải)
            c.Rect(17, 12, 3, 3, nose); c.Set(20, 13, nose); c.Set(20, 14, skinSh);
            c.Set(17, 12, skinHi); c.Rect(18, 14, 3, 1, skinSh);
            // mắt + lông mày bạc rậm
            c.Set(13, 12, eye); c.Set(19, 12, eye);
            c.Set(13, 11, beardSh);
            c.Rect(11, 10, 4, 1, beard); c.Rect(18, 10, 3, 1, beard);
            c.Set(12, 9, beard); c.Set(20, 11, beardSh);
            // má hồng
            c.Set(12, 14, C(232, 150, 126));

            // --- mũ lông có vành che tai + huy hiệu vàng ---
            c.Rect(8, 3, 15, 6, fur);
            c.Rect(9, 2, 13, 1, fur);
            c.Rect(9, 2, 10, 1, furHi); c.Rect(8, 3, 3, 1, furHi);
            c.Rect(19, 3, 4, 6, furSh);
            for (int x = 10; x < 19; x += 2) { c.Set(x, 5, Lerp(fur, furHi, 0.5f)); c.Set(x + 1, 7, furSh); }
            // vành lông dày quanh trán
            c.Rect(7, 8, 17, 2, furHi); c.Rect(7, 9, 17, 1, fur); c.Rect(20, 8, 4, 2, furSh);
            // vành che tai (bên gần rủ dài, bên xa ngắn)
            c.Rect(7, 9, 3, 8, fur); c.Rect(7, 9, 1, 8, furHi); c.Rect(8, 16, 2, 1, furSh);
            c.Rect(22, 9, 2, 5, furSh);
            // huy hiệu mỏ neo vàng
            c.Rect(14, 4, 3, 3, brass); c.Set(15, 5, brassSh); c.Set(14, 4, C(255, 240, 160)); c.Rect(14, 6, 3, 1, brassSh);
            c.Set(15, 4, C(255, 240, 160));
            // quả bông tuyết trên đỉnh
            c.Rect(13, 0, 4, 2, beard); c.Rect(13, 0, 2, 1, beardHi); c.Set(16, 1, beardSh);
            // tẩu thuốc ngậm ở khoé miệng phía xa
            c.Set(20, 18, pipe); c.Set(21, 18, pipe); c.Set(22, 18, pipe); c.Rect(23, 16, 2, 3, pipe); c.Set(23, 16, ember); c.Set(24, 16, C(255, 210, 120));
            c.Set(23, 15, C(200, 200, 210, 150)); c.Set(24, 13, C(200, 200, 210, 110));

            c.Outline(Ink);
            return c;
        }
#endif
    }
}
