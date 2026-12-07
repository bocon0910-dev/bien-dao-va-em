#ifndef BEACH_WATER_INCLUDED
#define BEACH_WATER_INCLUDED

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

// =====================================================================
//  Mặt biển pixel art tính hoàn toàn trên GPU.
//  Toạ độ "map pixel": x sang phải, y hướng xuống (giống BeachLayout.cs).
//  Các công thức Shore / Wash phải khớp với BeachLayout.cs.
// =====================================================================

#define BW_MAX_RINGS 64
#define BW_MAX_DROPS 64
#define BW_MAX_SHADOWS 8
#define BW_MAX_ROCKS 48

// Biến toàn cục do WaterSurface.cs gửi lên mỗi khung hình
float  _BW_Time;            // thời gian (giây), đồng bộ với CPU
float  _BW_Tick;            // đếm 30 lần / giây – để bọt sóng nhấp nháy kiểu pixel
float4 _BW_Counts;          // x: số vòng gợn, y: số giọt nước, z: số bóng đổ, w: số đá ngầm
float4 _BW_Boat;            // xy: tâm thuyền (map px), zw: hướng mũi thuyền (cos, sin)
float4 _BW_BoatSize;        // xy: nửa dài / nửa rộng bóng thuyền
float4 _BW_Sea;             // vùng biển hình thang: x tâm, y cạnh trên, z nửa rộng trên, w nửa rộng đáy
float  _BW_SeaBot;          // y của đáy hình thang
float  _BW_Port;            // y của mốc 0 m (chỗ neo thuyền)
float  _BW_PxPerM;          // số px bản đồ cho 1 mét (BeachLayout.PxPerMeter) – các mốc vùng biển bên dưới tính bằng MÉT
float4 _BW_Dip;             // x: mốc bờ bắt đầu cong xuống bên trái, y: bên phải
float4 _BW_Moon;            // x: cột ánh trăng (map x)
float4 _BW_Ice;             // x: 1 = Đảo Băng (nước lạnh, dải băng vụn sát bờ)
float4 _BW_Rings[BW_MAX_RINGS];      // xy tâm, z bán kính, w = loại*2 + độ đậm (loại 0: gợn, 1: bọt văng)
float4 _BW_Drops[BW_MAX_DROPS];      // xy vị trí trên màn hình (đã trừ độ cao), z = 1 nếu phát sáng
float4 _BW_Shadows[BW_MAX_SHADOWS];  // xmin, ymin, xmax, ymax
float4 _BW_Rocks[BW_MAX_ROCKS];      // x, y, bán kính

// ---------------- màu (sRGB 0..1, đổi sang linear ở cuối) ----------------
// Bảng màu lấy từ Assets/Art/Water/WaterPalette.png (16×2 px) – WaterSurface.cs đọc PNG và gửi lên _BW_Pal.
// Hàng 0: 0–5 nước nông → sâu · 6 ngọn sóng · 7 bọt · 8 bọt nhạt · 9 cát ướt · 10 cát ướt Đảo Băng · 11 vệt bọt trên cát
//         12 nước sát mép biển (sóng dữ) · 13 băng trôi · 14 băng trôi (bóng) · 15 băng trôi (sáng)
// Hàng 1 (16+): 0 giọt nước phát sáng · 1 giọt nước · 2 lấp lánh sao · 3 lấp lánh cạnh · 4 bọt phát sáng · 5 sóng phát sáng · 6 vòng gợn phát sáng
float4 _BW_Pal[32];
// Độ sẫm theo vùng biển: xyz = màu nhân, w không dùng; _BW_TintRange xy = mét bắt đầu, độ dài chuyển (mét)
// 0–2 Đảo Dừa (biển khơi, biển sâu, vực thẳm) · 3 Đảo Băng (gốc) · 4–5 Đảo Băng (xa, Vực Giá)
float4 _BW_Tint[6];
float4 _BW_TintRange[6];
#define BW_Depth0 _BW_Pal[0].rgb
#define BW_Depth1 _BW_Pal[1].rgb
#define BW_Depth2 _BW_Pal[2].rgb
#define BW_Depth3 _BW_Pal[3].rgb
#define BW_Depth4 _BW_Pal[4].rgb
#define BW_Depth5 _BW_Pal[5].rgb
#define BW_Crest  _BW_Pal[6].rgb
#define BW_Foam   _BW_Pal[7].rgb
#define BW_Foam2  _BW_Pal[8].rgb
#define BW_Wet    _BW_Pal[9].rgb
float3 BW_ZoneTint(float3 col, int i, float dist) { return lerp(col, col * _BW_Tint[i].rgb, saturate((dist - _BW_TintRange[i].x) / max(_BW_TintRange[i].y, 1.0))); }

// ---------------- tiện ích ----------------
float BW_Hash(float2 p, float s)
{
    float3 p3 = frac(float3(p.x, p.y, p.x) * 0.1031 + s * 0.1379);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float BW_Bayer(float2 p)
{
    float2 q = p - 4.0 * floor(p * 0.25);      // 0..3 kể cả với toạ độ âm
    int i = (int)(q.y * 4.0 + q.x);
    const float B[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
    return (B[i] + 0.5) / 16.0;
}

float BW_Shore(float x)
{
    return 205.0 + 7.0 * sin(x * 0.031 + 0.6) + 3.0 * sin(x * 0.083 + 2.0)
         + 0.5 * pow(max(0.0, _BW_Dip.x - x), 1.5) + 0.5 * pow(max(0.0, x - _BW_Dip.y), 1.5);
}

// Khoảng cách tới mép vùng biển lái thuyền được (âm = bên ngoài). Khớp BeachLayout.SeaEdgeDistance.
float BW_SeaEdge(float2 p)
{
    float span = _BW_SeaBot - _BW_Sea.y;
    float t = (_BW_SeaBot - p.y) / span;
    float halfW = lerp(_BW_Sea.w, _BW_Sea.z, t);
    float slope = (_BW_Sea.z - _BW_Sea.w) / span;
    float side = (halfW - abs(p.x - _BW_Sea.x)) / sqrt(1.0 + slope * slope);
    return min(side, p.y - _BW_Sea.y);
}

float BW_WashPhase(float x, float t) { return t * 0.85 + x * 0.012 + sin(x * 0.05) * 0.4; }

float BW_Wash(float x, float t)
{
    return 4.0 + 5.0 * sin(BW_WashPhase(x, t)) + 1.5 * sin(t * 1.9 + x * 0.07);
}

struct BWInfo
{
    bool water;     // pixel là nước (không phải cát)
    float d;        // độ sâu tương đối so với đường bờ
    float de;       // khoảng cách tới mép sóng
    float crest;    // pha vệt sóng
    bool advancing; // sóng đang tràn lên
    float bayer;
};

BWInfo BW_Info(float2 p)
{
    BWInfo w;
    float t = _BW_Time;
    float shore = BW_Shore(p.x);
    float e = shore + BW_Wash(p.x, t);
    w.water = p.y < e;
    w.d = shore - p.y;
    w.de = e - p.y;
    w.crest = sin(p.y * 0.22 - t * 1.8 + 1.4 * sin(p.x * 0.06) + p.x * 0.004);
    w.advancing = cos(BW_WashPhase(p.x, t)) > 0.0;
    w.bayer = BW_Bayer(p);
    return w;
}

// Vòng gợn: trả về 0 (không), 1 (gợn), 2 (bọt văng) tại pixel p; fade ra ngoài qua tham số.
float BW_RingAt(float2 p, out float fadeOut)
{
    fadeOut = 0;
    float hit = 0;
    int n = (int)_BW_Counts.x;
    [loop] for (int i = 0; i < BW_MAX_RINGS; i++)
    {
        if (i >= n) break;
        float4 r = _BW_Rings[i];
        float2 v = p + 0.5 - r.xy;
        v.y /= 0.55;
        float dist = length(v);
        if (abs(dist - r.z) >= 0.7) continue;
        float kind = floor(r.w * 0.5);
        float fade = r.w - kind * 2.0;
        float seg = floor((atan2(v.y, v.x) + 3.14159265) / 6.2831853 * max(6.0, r.z * 6.0));
        if (BW_Hash(float2(seg, floor(r.z * 3.0)), 40.0 + kind) > fade + 0.15) continue;
        hit = kind + 1.0;
        fadeOut = fade;
    }
    return hit;
}

// ---------------- Đảo Băng ----------------

// Băng vụn trôi: mảng tròn dẹt dày đặc sát bờ, thưa dần ra khơi; mép trên bắt sáng, mép dưới khuất.
float3 BW_IceFloat(float2 p, BWInfo w, float3 col, bool shaded)
{
    float near = saturate(1.0 - w.d / 26.0);
    float density = near * 0.45;
    if (density <= 0.0) return col;
    float2 q = p + float2(floor(sin(_BW_Time * 0.25 + p.y * 0.02) * 2.0), 0.0);
    float2 cell = floor(q / float2(11.0, 7.0));
    if (BW_Hash(cell, 60.0) >= density) return col;
    float2 c = cell * float2(11.0, 7.0) + float2(2.5 + BW_Hash(cell, 61.0) * 6.0, 2.5 + BW_Hash(cell, 62.0) * 2.0);
    float r = 1.6 + BW_Hash(cell, 63.0) * 2.4 + near * 1.2;
    float2 v = (q + 0.5 - c) * float2(1.0, 1.6);
    float d = length(v);
    if (d < r)
    {
        float3 ice = _BW_Pal[13].rgb;
        if (v.y > r * 0.45) ice = _BW_Pal[14].rgb;
        else if (v.y < -r * 0.35 && v.x < r * 0.3) ice = _BW_Pal[15].rgb;
        return shaded ? ice * 0.6 : ice;
    }
    if (d < r + 1.2 && v.y > 0.0) return col * 0.78;     // bóng nước ngay dưới mảng băng
    return col;
}

// ---------------- màu nước (albedo + alpha), chưa có ánh sáng ----------------
float4 BW_WaterColor(float2 p)
{
    BWInfo w = BW_Info(p);
    float tick = _BW_Tick;

    if (!w.water)
    {
        // cát ướt (lớp phủ trong suốt đè lên cát nền)
        float wet = saturate((BW_Shore(p.x) + 12.5 - p.y) / 11.0) + (w.bayer - 0.5) * 0.3;
        float a = wet > 0.66 ? 112.0 : wet > 0.33 ? 74.0 : wet > 0.05 ? 36.0 : 0.0;
        float3 col = _BW_Ice.x > 0.5 ? _BW_Pal[10].rgb : BW_Wet;      // đảo băng: nước tuyết tan xám xanh
        // vệt bọt còn sót khi nước rút
        if (-w.de < 2.0 && !w.advancing && BW_Hash(float2(floor(p.x * 0.5), p.y), 39.0 + floor(tick / 8.0)) > 0.55)
        {
            col = _BW_Pal[11].rgb;
            a = 150.0;
        }
        return float4(col, a / 255.0);
    }

    float dd = w.d + (w.bayer - 0.5) * 7.0;
    float3 col = dd > 150.0 ? BW_Depth5 : dd > 80.0 ? BW_Depth4 : dd > 40.0 ? BW_Depth3 : dd > 18.0 ? BW_Depth2 : dd > 6.0 ? BW_Depth1 : BW_Depth0;

    // vệt sóng chạy vào bờ
    if (w.crest > 0.93 && BW_Hash(floor(p / float2(4.0, 2.0)), 31.0) > 0.3)
        col = w.d < 16.0 ? BW_Foam2 : lerp(col, BW_Crest, 0.45);
    else if (w.crest > 0.86 && w.d < 12.0 && BW_Hash(p, 32.0 + floor(tick / 4.0)) > 0.5)
        col = lerp(col, BW_Crest, 0.5);
    if (BW_Hash(p, 33.0 + floor(tick / 5.0)) > 0.997) col = lerp(col, BW_Crest, 0.6);

    // bọt sóng ở mép
    if (w.de < 1.4) col = BW_Foam;
    else if (w.de < 3.2 && BW_Hash(p, 34.0 + floor(tick / 6.0)) > 0.4) col = BW_Foam2;

    // đá ngầm và bọt quanh đá
    int nr = (int)_BW_Counts.w;
    [loop] for (int i = 0; i < BW_MAX_ROCKS; i++)
    {
        if (i >= nr) break;
        float3 r = _BW_Rocks[i].xyz;
        float2 v = float2(p.x - r.x, (p.y - r.y) * 1.25);
        float rd = length(v);
        if (rd > r.z + 6.0) continue;
        float ring = r.z + 1.6 + sin(_BW_Time * 2.2 + atan2(v.y, v.x) * 3.0) * 0.9;
        if (rd < ring) col = BW_Hash(p, 35.0 + floor(tick / 4.0)) > 0.3 ? BW_Foam : BW_Foam2;
        else if (rd < ring + 3.0 && w.crest > 0.7) col = lerp(col, BW_Crest, 0.5);
    }

    // bóng công trình + thuyền đổ trên nước
    int ns = (int)_BW_Counts.z;
    bool shaded = false;
    [loop] for (int k = 0; k < BW_MAX_SHADOWS; k++)
    {
        if (k >= ns) break;
        float4 s = _BW_Shadows[k];
        if (p.x >= s.x && p.y >= s.y && p.x < s.z && p.y < s.w) shaded = true;
    }
    if (shaded) col *= 0.55;
    // bóng thuyền: elip dài theo hướng mũi thuyền
    float2 bv = p + 0.5 - _BW_Boat.xy - float2(1.0, 3.0);
    float2 bl = float2(bv.x * _BW_Boat.z + bv.y * _BW_Boat.w, -bv.x * _BW_Boat.w + bv.y * _BW_Boat.z);
    float2 b = float2(bl.x / max(_BW_BoatSize.x, 1.0), bl.y / max(_BW_BoatSize.y, 1.0));
    if (dot(b, b) < 1.0) col *= 0.6;

    // biển khơi: càng ra xa càng sẫm; sát mép vùng biển thì sóng dữ, nước tối, bọt trắng xoá
    float dist = (_BW_Port - p.y) / max(_BW_PxPerM, 1.0);     // số MÉT tính từ bến (bản đồ: 1 m = _BW_PxPerM px)
    if (_BW_Ice.x > 0.5)
    {
        // nước giá lạnh: xanh lam thẫm ngả chàm, càng xa càng tối; một dải băng vụn sát bờ
        col *= _BW_Tint[3].rgb;
        col = BW_ZoneTint(col, 4, dist);
        col = BW_ZoneTint(col, 5, dist);     // Vực Giá
        col = BW_IceFloat(p, w, col, shaded);
    }
    else
    {
        col = BW_ZoneTint(col, 0, dist);
        col = BW_ZoneTint(col, 1, dist);      // Biển sâu
        col = BW_ZoneTint(col, 2, dist);      // Vực thẳm: tím thẫm
    }
    float edge = BW_SeaEdge(p);
    if (edge < 70.0)
    {
        float rough = saturate(1.0 - edge / 70.0);
        float swell = sin(p.y * 0.13 + p.x * 0.05 - _BW_Time * 2.6) * 0.5 + sin(p.x * 0.11 - p.y * 0.07 + _BW_Time * 1.7) * 0.5;
        col = lerp(col, _BW_Pal[12].rgb, rough * 0.55);
        if (swell > 1.0 - rough * 0.55 && BW_Hash(floor(p / float2(3.0, 2.0)), 44.0 + floor(tick / 5.0)) > 0.35)
            col = lerp(col, BW_Foam2, 0.5 + rough * 0.4);
        else if (swell > 0.85 - rough * 0.3)
            col = lerp(col, BW_Crest, 0.35 * rough);
    }

    // gợn quanh cọc / phao, vòng bọt khi có vật rơi xuống
    float fade;
    float ring = BW_RingAt(p, fade);
    if (ring > 1.5) col = lerp(col, BW_Foam, 0.75);
    else if (ring > 0.5) col = lerp(col, BW_Crest, 0.7);

    return float4(col, 1.0);
}

// ---------------- lớp phát sáng (unlit): ánh trăng, sao, sinh vật phát quang, giọt nước ----------------
float4 BW_GlintColor(float2 p)
{
    BWInfo w = BW_Info(p);
    float tick = _BW_Tick;
    float4 fx = float4(0, 0, 0, 0);

    // giọt nước bắn (có thể bay lên trên phần cát gần mép nước)
    int nd = (int)_BW_Counts.y;
    [loop] for (int i = 0; i < BW_MAX_DROPS; i++)
    {
        if (i >= nd) break;
        float4 d = _BW_Drops[i];
        if (all(p == d.xy))
            return d.z > 0.5 ? _BW_Pal[16] : _BW_Pal[17];
    }

    if (!w.water) return fx;

    // sao phản chiếu: mỗi ô 34x34 có tối đa 1 ngôi sao
    float2 cell = floor(p / 34.0);
    if (BW_Hash(cell, 50.0) > 0.45 && w.d > 26.0)
    {
        float z = BW_Hash(cell, 51.0) * 10.0;
        float2 sp = cell * 34.0 + floor(float2(BW_Hash(cell, 52.0), BW_Hash(cell, 53.0)) * 32.0) + 1.0;
        float tw = sin(_BW_Time * (1.5 + z * 0.2) + z);
        if (tw >= 0.1)
        {
            if (all(p == sp)) fx = float4(_BW_Pal[18].rgb, (120 + tw * 135) / 255.0);
            else if (tw > 0.85 && z > 7.0 && p.y == sp.y && abs(p.x - sp.x) == 1.0) fx = _BW_Pal[19];
        }
    }

    // sinh vật phát quang: chỉ ở Đảo Dừa (nước băng giữ tối giản)
    // sinh vật phát quang khi sóng đánh vào
    if (_BW_Ice.x > 0.5) { }
    else if (w.de < 4.0 && w.advancing && BW_Hash(p, 37.0 + floor(tick / 2.0)) > 0.955)
        fx = _BW_Pal[20];
    else if (w.d < 14.0 && w.crest > 0.9 && BW_Hash(p, 38.0 + floor(tick / 3.0)) > 0.93)
        fx = _BW_Pal[21];

    // vòng bọt khi có vật rơi xuống: lấm tấm phát quang
    float fade;
    if (BW_RingAt(p, fade) > 1.5 && BW_Hash(p, 42.0) > 0.86)
        fx = float4(_BW_Pal[22].rgb, fade);

    return fx;
}

// Toạ độ map pixel (đã làm tròn) từ vị trí thế giới Unity.
float2 BW_MapPixel(float2 mapPos) { return floor(mapPos); }

#endif
