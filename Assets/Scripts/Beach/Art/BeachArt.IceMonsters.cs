#if UNITY_EDITOR
using UnityEngine;
using Beach.Pixel;
using static Beach.Pixel.Pal;

namespace Beach
{
    /// <summary>
    /// Thú săn mồi biển băng (độ nguy hiểm tăng dần): 0 hải cẩu báo (Vịnh Băng / Biển Tuyết) · 1 cá mập Greenland · 2 cá voi sát thủ (orca).
    /// Thân nhìn từ trên vẽ theo hàm "sơn" (toạ độ thân lx dọc về mũi, ly ngang, đơn vị = px ở kích thước thật),
    /// xoay ra 8 hướng: bơi chìm (nhuộm màu nước), xác nổi bụng (màu thật). Thêm phần nhô mặt nước, cú tấn công, orca nhảy vọt,
    /// hải cẩu nằm phơi trên tảng băng. Orca dài ~81 px ≈ 3/4 tàu cá lớn (108 px).
    /// </summary>
    public static partial class BeachArt
    {
        static Color32 Shade(Color32 baseC, float ly, float half, Color32 lit, Color32 dark)
        {
            float u = ly / Mathf.Max(0.5f, half);
            return u < -0.45f ? lit : u > 0.55f ? dark : baseC;
        }

    }
}
#endif
