using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Beach.Pixel
{
    /// <summary>
    /// Font pixel 5x7 chữ IN HOA, hỗ trợ đủ dấu tiếng Việt (sắc, huyền, hỏi, ngã, nặng, mũ, trăng, móc, Đ).
    /// Mỗi dòng chữ cao LineH pixel: 4 hàng cho dấu phía trên + 7 hàng chữ + 2 hàng cho dấu nặng.
    /// </summary>
    public static class PixelFont
    {
        public const int Above = 4, GlyphH = 7, LineH = Above + GlyphH + 2;

        static Dictionary<char, string[]> glyphs;

        static void Init()
        {
            if (glyphs != null) return;
            glyphs = new Dictionary<char, string[]>
            {
                ['A'] = new[] { " ### ", "#   #", "#   #", "#####", "#   #", "#   #", "#   #" },
                ['B'] = new[] { "#### ", "#   #", "#   #", "#### ", "#   #", "#   #", "#### " },
                ['C'] = new[] { " ### ", "#   #", "#    ", "#    ", "#    ", "#   #", " ### " },
                ['D'] = new[] { "#### ", "#   #", "#   #", "#   #", "#   #", "#   #", "#### " },
                ['Đ'] = new[] { " ### ", " #  #", " #  #", "### #", " #  #", " #  #", " ### " },
                ['E'] = new[] { "#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#####" },
                ['F'] = new[] { "#####", "#    ", "#    ", "#### ", "#    ", "#    ", "#    " },
                ['G'] = new[] { " ### ", "#   #", "#    ", "# ###", "#   #", "#   #", " ####" },
                ['H'] = new[] { "#   #", "#   #", "#   #", "#####", "#   #", "#   #", "#   #" },
                ['I'] = new[] { "###", " # ", " # ", " # ", " # ", " # ", "###" },
                ['J'] = new[] { "  ###", "   # ", "   # ", "   # ", "   # ", "#  # ", " ##  " },
                ['K'] = new[] { "#   #", "#  # ", "# #  ", "##   ", "# #  ", "#  # ", "#   #" },
                ['L'] = new[] { "#    ", "#    ", "#    ", "#    ", "#    ", "#    ", "#####" },
                ['M'] = new[] { "#   #", "## ##", "# # #", "# # #", "#   #", "#   #", "#   #" },
                ['N'] = new[] { "#   #", "##  #", "# # #", "#  ##", "#   #", "#   #", "#   #" },
                ['O'] = new[] { " ### ", "#   #", "#   #", "#   #", "#   #", "#   #", " ### " },
                ['P'] = new[] { "#### ", "#   #", "#   #", "#### ", "#    ", "#    ", "#    " },
                ['Q'] = new[] { " ### ", "#   #", "#   #", "#   #", "# # #", "#  # ", " ## #" },
                ['R'] = new[] { "#### ", "#   #", "#   #", "#### ", "# #  ", "#  # ", "#   #" },
                ['S'] = new[] { " ####", "#    ", "#    ", " ### ", "    #", "    #", "#### " },
                ['T'] = new[] { "#####", "  #  ", "  #  ", "  #  ", "  #  ", "  #  ", "  #  " },
                ['U'] = new[] { "#   #", "#   #", "#   #", "#   #", "#   #", "#   #", " ### " },
                ['V'] = new[] { "#   #", "#   #", "#   #", "#   #", "#   #", " # # ", "  #  " },
                ['W'] = new[] { "#   #", "#   #", "#   #", "# # #", "# # #", "# # #", " # # " },
                ['X'] = new[] { "#   #", "#   #", " # # ", "  #  ", " # # ", "#   #", "#   #" },
                ['Y'] = new[] { "#   #", "#   #", " # # ", "  #  ", "  #  ", "  #  ", "  #  " },
                ['Z'] = new[] { "#####", "    #", "   # ", "  #  ", " #   ", "#    ", "#####" },
                ['0'] = new[] { " ### ", "#   #", "#  ##", "# # #", "##  #", "#   #", " ### " },
                ['1'] = new[] { " # ", "## ", " # ", " # ", " # ", " # ", "###" },
                ['2'] = new[] { " ### ", "#   #", "    #", "   # ", "  #  ", " #   ", "#####" },
                ['3'] = new[] { "#### ", "    #", "    #", " ### ", "    #", "    #", "#### " },
                ['4'] = new[] { "   # ", "  ## ", " # # ", "#  # ", "#####", "   # ", "   # " },
                ['5'] = new[] { "#####", "#    ", "#### ", "    #", "    #", "#   #", " ### " },
                ['6'] = new[] { " ### ", "#    ", "#    ", "#### ", "#   #", "#   #", " ### " },
                ['7'] = new[] { "#####", "    #", "   # ", "  #  ", "  #  ", "  #  ", "  #  " },
                ['8'] = new[] { " ### ", "#   #", "#   #", " ### ", "#   #", "#   #", " ### " },
                ['9'] = new[] { " ### ", "#   #", "#   #", " ####", "    #", "    #", " ### " },
                ['.'] = new[] { " ", " ", " ", " ", " ", " ", "#" },
                ['&'] = new[] { " ##  ", "#  # ", "# #  ", " #   ", "# # #", "#  # ", " ## #" },
                [','] = new[] { "  ", "  ", "  ", "  ", "  ", " #", "# " },
                ['!'] = new[] { "#", "#", "#", "#", "#", " ", "#" },
                ['?'] = new[] { " ### ", "#   #", "    #", "   # ", "  #  ", "     ", "  #  " },
                [':'] = new[] { " ", " ", "#", " ", " ", "#", " " },
                ['-'] = new[] { "    ", "    ", "    ", "####", "    ", "    ", "    " },
                ['–'] = new[] { "     ", "     ", "     ", "#####", "     ", "     ", "     " },
                ['…'] = new[] { "     ", "     ", "     ", "     ", "     ", "     ", "# # #" },
                ['\''] = new[] { "#", "#", " ", " ", " ", " ", " " },
                ['/'] = new[] { "    #", "    #", "   # ", "  #  ", " #   ", "#    ", "#    " },
                ['*'] = new[] { "  #  ", "  #  ", "#####", " ### ", " # # ", "#   #", "     " },
                ['+'] = new[] { "     ", "  #  ", "  #  ", "#####", "  #  ", "  #  ", "     " },
                ['→'] = new[] { "     ", "  #  ", "   # ", "#####", "   # ", "  #  ", "     " },
                ['<'] = new[] { "   #", "  # ", " #  ", "#   ", " #  ", "  # ", "   #" },
                ['>'] = new[] { "#   ", " #  ", "  # ", "   #", "  # ", " #  ", "#   " },
                ['('] = new[] { " #", "# ", "# ", "# ", "# ", "# ", " #" },
                [')'] = new[] { "# ", " #", " #", " #", " #", " #", "# " },
                ['%'] = new[] { "##   ", "##  #", "   # ", "  #  ", " #   ", "#  ##", "   ##" },
                ['×'] = new[] { "     ", "#   #", " # # ", "  #  ", " # # ", "#   #", "     " },
                ['·'] = new[] { "  ", "  ", "  ", "##", "##", "  ", "  " },
                ['Ø'] = new[] { " ####", "#  ##", "# # #", "# # #", "# # #", "##  #", "#### " },
            };
        }

        // dấu: (cột, hàng) — hàng âm là phía trên chữ, hàng >= 7 là phía dưới
        static readonly Vector2Int[] Acute = { new Vector2Int(3, -2), new Vector2Int(2, -1) };
        static readonly Vector2Int[] Grave = { new Vector2Int(1, -2), new Vector2Int(2, -1) };
        static readonly Vector2Int[] Hook = { new Vector2Int(1, -3), new Vector2Int(2, -3), new Vector2Int(3, -2), new Vector2Int(2, -1) };
        static readonly Vector2Int[] Tilde = { new Vector2Int(0, -1), new Vector2Int(1, -2), new Vector2Int(2, -1), new Vector2Int(3, -2) };
        static readonly Vector2Int[] DotBelow = { new Vector2Int(2, 8) };
        static readonly Vector2Int[] Circum = { new Vector2Int(2, -2), new Vector2Int(1, -1), new Vector2Int(3, -1) };
        static readonly Vector2Int[] Breve = { new Vector2Int(1, -2), new Vector2Int(3, -2), new Vector2Int(2, -1) };
        static readonly Vector2Int[] Diaeresis = { new Vector2Int(1, -2), new Vector2Int(3, -2) };
        static readonly Vector2Int[] Horn = { new Vector2Int(5, -1), new Vector2Int(5, 0), new Vector2Int(4, 0) };

        struct G { public string[] rows; public List<Vector2Int> marks; public int width; public bool hat; }

        static List<G> Layout(string text)
        {
            Init();
            var list = new List<G>();
            string d;
            try { d = text.ToUpperInvariant().Normalize(NormalizationForm.FormD); }
            catch { d = text.ToUpperInvariant(); }

            foreach (char ch in d)
            {
                if (ch == ' ') { list.Add(new G { rows = null, width = 3 }); continue; }
                if (IsMark(ch) && list.Count > 0)
                {
                    var g = list[list.Count - 1];
                    if (g.rows == null) continue;
                    if (g.marks == null) g.marks = new List<Vector2Int>();
                    Vector2Int[] pts = MarkPts(ch);
                    // dấu thanh đi kèm dấu mũ/trăng: dời lên trên và sang phải
                    Vector2Int off = g.hat && IsTone(ch) ? new Vector2Int(2, -1) : Vector2Int.zero;
                    if (ch == '̂' || ch == '̆') g.hat = true;
                    if (ch == '̛' && g.rows[0].Length >= 5) g.width = Mathf.Max(g.width, 6);
                    foreach (var p in pts)
                    {
                        var q = p + off;
                        if (q.y < -Above) q.y = -Above;
                        g.marks.Add(q);
                        g.width = Mathf.Max(g.width, q.x + 1);
                    }
                    list[list.Count - 1] = g;
                    continue;
                }
                if (!glyphs.TryGetValue(ch, out var rows)) rows = glyphs['?'];
                list.Add(new G { rows = rows, width = rows[0].Length });
            }
            return list;
        }

        static bool IsMark(char c) => c >= '̀' && c <= 'ͯ';
        static bool IsTone(char c) => c == '́' || c == '̀' || c == '̉' || c == '̃';

        static Vector2Int[] MarkPts(char c)
        {
            switch (c)
            {
                case '́': return Acute;
                case '̀': return Grave;
                case '̉': return Hook;
                case '̃': return Tilde;
                case '̣': return DotBelow;
                case '̂': return Circum;
                case '̆': return Breve;
                case '̛': return Horn;
                case '̈': return Diaeresis;
                default: return new Vector2Int[0];
            }
        }

        public static int Measure(string text)
        {
            int w = 0;
            var gl = Layout(text);
            for (int i = 0; i < gl.Count; i++) w += gl[i].width + (i < gl.Count - 1 ? 1 : 0);
            return w;
        }

        /// Vẽ chữ; (x, top) là góc trên-trái của dòng (tính cả vùng dấu).
        public static void Draw(PixelCanvas c, string text, int x, int top, Color32 col)
        {
            int baseY = top + Above;
            foreach (var g in Layout(text))
            {
                if (g.rows != null)
                {
                    for (int r = 0; r < g.rows.Length; r++)
                        for (int k = 0; k < g.rows[r].Length; k++)
                            if (g.rows[r][k] == '#') c.Set(x + k, baseY + r, col);
                    if (g.marks != null)
                        foreach (var m in g.marks) c.Set(x + m.x, baseY + m.y, col);
                }
                x += g.width + 1;
            }
        }

        /// Chữ có bóng đổ 1px phía dưới – dễ đọc trên nền pixel.
        public static void DrawShadowed(PixelCanvas c, string text, int x, int top, Color32 col, Color32 shadow)
        {
            Draw(c, text, x, top + 1, shadow);
            Draw(c, text, x, top, col);
        }

        /// Sprite chữ có viền tối bao quanh (dùng cho chữ nổi trên đầu nhân vật).
        public static Sprite MakeSprite(string text, Color32 col, Color32 outline)
        {
            int w = Measure(text) + 2;
            var c = new PixelCanvas(w, LineH + 2);
            Draw(c, text, 1, 1, col);
            c.Outline(outline, true);
            return c.ToSprite(Mathf.Floor(w / 2f), LineH + 1);      // neo nguyên pixel (bề ngang lẻ: không lệch nửa pixel → không nhoè khi di chuyển)
        }
    }
}
