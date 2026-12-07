using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach.Fishing
{
    /// Thanh vòng cung khi kéo cá: vẽ bằng shader Assets/Art/FightArc/FightArc.shader (màu + kích thước trên FightArc.mat).
    /// Ở đây chỉ gửi TRẠNG THÁI từng khung cho shader. Hình 2 con cá nhỏ ở hai đầu = FightArcFrame.png.
    public static partial class FishArt
    {
        /// Cỡ khung (px) = cỡ FightArcFrame.png. Dùng để đặt thanh trên đầu nhân vật.
        public const int ArcW = 116, ArcH = 48;

        static readonly int pMarker = Shader.PropertyToID("_Marker"), pGreen = Shader.PropertyToID("_GreenWidth"),
                            pGreenC = Shader.PropertyToID("_GreenCenter"), pProgress = Shader.PropertyToID("_Progress"),
                            pInGreen = Shader.PropertyToID("_InGreen"), pDanger = Shader.PropertyToID("_Danger"),
                            pBlink = Shader.PropertyToID("_Blink"), pStreak = Shader.PropertyToID("_Streak"),
                            pHit = Shader.PropertyToID("_HitGlow"), pCalm = Shader.PropertyToID("_Calm"),
                            pGuide = Shader.PropertyToID("_Guide"), pBulgeN = Shader.PropertyToID("_BulgeCount"),
                            pBulges = Shader.PropertyToID("_Bulges");

        /// Gửi trạng thái thanh kéo cho shader của renderer (qua MaterialPropertyBlock: Material dùng chung không bị sửa).
        /// <param name="marker">vị trí vạch trắng 0..1 (trái → phải)</param>
        /// <param name="green">bề rộng vùng xanh (tỉ lệ thanh)</param>
        /// <param name="progress">thanh thời gian 0..1 (vòng trong): đầy = được cá, hết = sổng</param>
        /// <param name="danger">-1: sắp sổng</param>
        /// <param name="bulges">vị trí (0..1) các "cục phình" (mỗi cục = một cú giật), tối đa 4</param>
        /// <param name="hitGlow">0..1: vừa bị húc – viền thanh tỏa đỏ</param>
        /// <param name="calm">0..1: cá mệt – viền dịu xanh</param>
        /// <param name="guide">-1 tắt · 0..3 mũi tên "chạm" · 4..7 mũi tên "thả"</param>
        public static void SetFightArc(SpriteRenderer sr, MaterialPropertyBlock mpb, float marker, float green, float progress, bool inGreen,
                                       int danger, bool blink, bool streak = false, float[] bulges = null, int bulgeCount = 0,
                                       float hitGlow = 0f, float calm = 0f, int guide = -1, float greenCenter = 0.5f)
        {
            sr.GetPropertyBlock(mpb);
            mpb.SetFloat(pMarker, marker);
            mpb.SetFloat(pGreen, green);
            mpb.SetFloat(pGreenC, greenCenter);
            mpb.SetFloat(pProgress, progress);
            mpb.SetFloat(pInGreen, inGreen ? 1f : 0f);
            mpb.SetFloat(pDanger, danger);
            mpb.SetFloat(pBlink, blink ? 1f : 0f);
            mpb.SetFloat(pStreak, streak ? 1f : 0f);
            mpb.SetFloat(pHit, hitGlow);
            mpb.SetFloat(pCalm, calm);
            mpb.SetFloat(pGuide, guide);
            int n = bulges == null ? 0 : Mathf.Min(4, Mathf.Min(bulgeCount, bulges.Length));
            var b = Vector4.zero;
            for (int i = 0; i < n; i++) b[i] = bulges[i];
            mpb.SetFloat(pBulgeN, n);
            mpb.SetVector(pBulges, b);
            sr.SetPropertyBlock(mpb);
        }

#if UNITY_EDITOR
#if UNITY_EDITOR
        // Phần vẽ bằng code dưới đây CHỈ dùng trong Editor (menu BienDao/Dựng lại (đã chạy)/Xuất hình câu cá → PNG);
        // game chạy đọc PNG qua FishingArtAsset (tapRipple / moodAngry / moodSleep).
        /// Vòng sáng nở ra ở chỗ ngón tay chạm (3 khung, unlit).
        public static Sprite[] TapRipple()
        {
            var frames = new Sprite[3];
            float[] radius = { 3.5f, 6f, 8.5f };
            byte[] alpha = { 255, 200, 120 };
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(21, 21);
                float r = radius[f];
                for (int y = 0; y < 21; y++)
                    for (int x = 0; x < 21; x++)
                    {
                        float d = Mathf.Sqrt((x - 10) * (x - 10) + (y - 10) * (y - 10));
                        if (Mathf.Abs(d - r) < 0.75f) c.Set(x, y, C(255, 244, 190, alpha[f]));
                        else if (f == 0 && d < 1.5f) c.Set(x, y, C(255, 255, 255, 255));
                    }
                frames[f] = c.ToSprite(10.5f, 10.5f);
            }
            return frames;
        }

        /// Mặt tròn 15×15 tô khối: thân + bóng dưới phải + đốm sáng trên trái, viền tối.
        static void FaceDisc(PixelCanvas c, int ox, int oy, Color32 fill, Color32 shade, Color32 hi, Color32 ink)
        {
            for (int y = 0; y < 15; y++)
                for (int x = 0; x < 15; x++)
                {
                    float dx = x - 7f, dy = y - 7f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 7.3f) continue;
                    Color32 col = d > 6.3f ? ink : fill;
                    if (d <= 6.3f && dx + dy > 5.5f) col = shade;                       // bóng dưới phải
                    if (d <= 6.3f && (x - 4.5f) * (x - 4.5f) + (y - 4f) * (y - 4f) < 2.3f) col = hi;   // đốm sáng
                    c.Set(ox + x, oy + y, col);
                }
        }

        static void Dots(PixelCanvas c, int ox, int oy, Color32 col, params int[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2) c.Set(ox + xy[i], oy + xy[i + 1], col);
        }

        /// Icon MẶT GIẬN DỮ phía trên thanh kéo khi cá đang điên – 2 khung: rung lắc + đỏ bừng (nhịp đập).
        public static Sprite[] MoodAngry()
        {
            var a = MoodAngryArt(); var s = new Sprite[a.Length];
            for (int i = 0; i < a.Length; i++) s[i] = a[i].ToSprite(9.5f, 8.5f);
            return s;
        }

        /// Các khung mặt giận dạng canvas (dùng lại cho cửa sổ hướng dẫn).
        public static PixelCanvas[] MoodAngryArt()
        {
            var fr = new PixelCanvas[2];
            for (int f = 0; f < 2; f++)
            {
                var c = new PixelCanvas(19, 17);
                int ox = 2 + (f == 0 ? -1 : 1), oy = 1;                    // lắc qua lại 2 px
                Color32 fill = f == 0 ? C(232, 64, 52) : C(250, 44, 40), shade = C(170, 30, 36), hi = C(255, 150, 120);
                Color32 ink = C(56, 6, 14), brow = C(60, 8, 10);
                FaceDisc(c, ox, oy, fill, shade, hi, ink);
                // lông mày chau xuống giữa
                Dots(c, ox, oy, brow, 3, 4, 4, 4, 5, 5, 6, 6,  11, 4, 10, 4, 9, 5, 8, 6);
                // mắt trợn: trắng + con ngươi
                Dots(c, ox, oy, C(255, 255, 255), 4, 7, 5, 7, 9, 7, 10, 7);
                Dots(c, ox, oy, brow, 5, 8, 4, 8, 9, 8, 10, 8);
                // miệng mếu (cung úp) + răng nghiến
                Dots(c, ox, oy, brow, 4, 12, 5, 11, 6, 10, 7, 10, 8, 10, 9, 11, 10, 12);
                Dots(c, ox, oy, C(255, 240, 230), 6, 11, 7, 11, 8, 11);
                fr[f] = c;
            }
            return fr;
        }

        /// Icon MẶT BUỒN NGỦ phía trên thanh kéo khi cá mệt – 3 khung, chữ z nhỏ bay lên bên phải.
        public static Sprite[] MoodSleep()
        {
            var a = MoodSleepArt(); var s = new Sprite[a.Length];
            for (int i = 0; i < a.Length; i++) s[i] = a[i].ToSprite(8.5f, 11.5f);          // tâm mặt (chữ z lệch phải)
            return s;
        }

        /// Các khung mặt buồn ngủ dạng canvas (dùng lại cho cửa sổ hướng dẫn).
        public static PixelCanvas[] MoodSleepArt()
        {
            string[] zBig = { "#####", "...#.", "..#..", ".#...", "#####" };
            string[] zSm = { "####", "..#.", ".#..", "####" };
            var fr = new PixelCanvas[3];
            for (int f = 0; f < 3; f++)
            {
                var c = new PixelCanvas(24, 19);
                int ox = 1, oy = 4 + (f == 1 ? 1 : 0);                     // gà gật: đầu chúi xuống 1 px
                Color32 fill = C(250, 212, 96), shade = C(206, 156, 58), hi = C(255, 244, 180);
                Color32 ink = C(70, 44, 16), line = C(96, 60, 22);
                FaceDisc(c, ox, oy, fill, shade, hi, ink);
                // mắt nhắm (︶), mí sụp
                Dots(c, ox, oy, line, 3, 7, 4, 8, 5, 8, 6, 7,  8, 7, 9, 8, 10, 8, 11, 7);
                // miệng hé tròn nhỏ
                Dots(c, ox, oy, line, 6, 11, 8, 11, 7, 10, 7, 12);
                Dots(c, ox, oy, C(150, 70, 60), 7, 11);
                // má hồng
                Dots(c, ox, oy, C(246, 150, 110), 3, 10, 11, 10);
                // chữ z bay lên
                Color32 zc = C(176, 214, 255), zd = C(16, 24, 52);
                void Glyph(string[] g, int x, int y)
                {
                    for (int j = 0; j < g.Length; j++)
                        for (int k = 0; k < g[j].Length; k++)
                            if (g[j][k] == '#')
                            {
                                c.Set(x + k, y + j, zc);
                                if (c.Get(x + k + 1, y + j + 1).a == 0) c.Set(x + k + 1, y + j + 1, zd);
                            }
                }
                Glyph(zBig, 16, 8 - f * 2);
                if (f >= 1) Glyph(zSm, 19, 2 - (f - 1) * 2);
                fr[f] = c;
            }
            return fr;
        }
#endif
#endif
    }
}
