// Thanh vòng cung khi kéo cá – vẽ trên GPU, giữ nét pixel (mỗi phép tính làm theo ô pixel của PNG khung).
// Mọi màu + kích thước nằm trên Material FightArc.mat: chỉnh được ngay lúc Play.
// Code (FishingController / FightArcPreview) chỉ gửi trạng thái: vị trí vạch, vùng xanh, tiến độ, cục phình… qua MaterialPropertyBlock.
// Sprite của renderer = FightArcFrame.png: quy định lưới pixel (rộng × cao) + vẽ 2 con cá nhỏ ở hai đầu (nằm trên cùng).
// Màu tính trong hệ sRGB như bản vẽ CPU cũ để giữ đúng sắc độ, đổi sang linear ở cuối.
Shader "BienDao/FightArc"
{
    Properties
    {
        [PerRendererData] _MainTex ("Khung PNG (lưới pixel + 2 con cá)", 2D) = "white" {}

        [Header(Kich thuoc px)]
        _CenterX ("Tâm vòm X", Float) = 58
        _Top ("Đỉnh vòm Y (tính từ trên)", Float) = 12
        _Radius ("Bán kính vòm", Float) = 70
        _HalfAngle ("Nửa góc vòm (độ)", Float) = 42
        _BarHalf ("Nửa độ dày thanh", Float) = 5.6
        _MarkerHalf ("Nửa chiều dài vạch trắng", Float) = 8.6
        _MeterR ("Vòng tiến độ: lùi vào trong", Float) = 10
        _BulgeLen ("Cục phình: nửa chiều dài", Float) = 5.5
        _BulgeSwell ("Cục phình: nở thêm", Float) = 3
        _YellowBand ("Dải vàng (tỉ lệ thanh)", Float) = 0.035
        _OrangeBand ("Dải cam (tỉ lệ thanh)", Float) = 0.085

        [Header(Thanh chinh)]
        _Ink ("Viền tối", Color) = (0.0627, 0.0471, 0.1020, 1)
        _GreenC ("Vùng xanh", Color) = (0.3608, 0.8863, 0.3294, 1)
        _GreenFlash ("Vùng xanh nháy (đang trúng)", Color) = (0.5882, 0.9804, 0.5098, 1)
        _YellowC ("Vàng", Color) = (0.9804, 0.8392, 0.2745, 1)
        _OrangeC ("Cam", Color) = (0.9569, 0.5490, 0.1961, 1)
        _RedC ("Đỏ (hai đầu)", Color) = (0.9098, 0.2745, 0.2353, 1)
        _HotC ("Đỏ nháy (sắp sổng)", Color) = (1, 0.6588, 0.5882, 1)
        _MarkerC ("Vạch trắng", Color) = (1, 1, 1, 1)
        _TopLight ("Mép trên sáng thêm", Range(0, 1)) = 0.25
        _BottomShade ("Mép dưới tối còn", Range(0, 1)) = 0.74

        [Header(Ca giat)]
        _HitC ("Viền khi bị húc", Color) = (1, 0.2353, 0.1804, 1)
        _HitGlowC ("Quầng đỏ khi bị húc", Color) = (1, 0.2745, 0.1961, 1)
        _CalmC ("Viền khi cá mệt", Color) = (0.4314, 0.6902, 0.9255, 1)
        _BulgeC ("Cục phình", Color) = (0.6902, 0.0706, 0.2039, 1)
        _BulgeHi ("Cục phình: mép sáng", Color) = (1, 0.3765, 0.4706, 1)
        _BulgeInk ("Cục phình: viền", Color) = (0.2196, 0, 0.0706, 1)
        _BulgeShine ("Cục phình: đốm bóng", Color) = (1, 0.8627, 0.8941, 1)

        [Header(Vong tien do)]
        _MeterLow ("Trái (sắp sổng)", Color) = (0.9098, 0.2353, 0.2039, 1)
        _MeterMid ("Giữa", Color) = (0.9804, 0.8392, 0.2745, 1)
        _MeterHigh ("Phải (được cá)", Color) = (0.3608, 0.8863, 0.3294, 1)
        _MeterShade ("Nửa dưới tối còn", Range(0, 1)) = 0.78
        _Track ("Rãnh trống", Color) = (0.1176, 0.1412, 0.2353, 0.9216)
        _TrackMid ("Vạch xuất phát", Color) = (0.4314, 0.4549, 0.5882, 0.9216)
        _HeadFlash ("Nháy khi sắp sổng", Color) = (1, 0.7843, 0.7451, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "False" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;

            CBUFFER_START(UnityPerMaterial)
                float _CenterX, _Top, _Radius, _HalfAngle, _BarHalf, _MarkerHalf, _MeterR, _BulgeLen, _BulgeSwell, _YellowBand, _OrangeBand;
                float4 _Ink, _GreenC, _GreenFlash, _YellowC, _OrangeC, _RedC, _HotC, _MarkerC;
                float _TopLight, _BottomShade;
                float4 _HitC, _HitGlowC, _CalmC, _BulgeC, _BulgeHi, _BulgeInk, _BulgeShine;
                float4 _MeterLow, _MeterMid, _MeterHigh, _Track, _TrackMid, _HeadFlash;
                float _MeterShade;
            CBUFFER_END

            // trạng thái từng khung – code gửi qua MaterialPropertyBlock (không nằm trên Material)
            float _Marker, _GreenWidth, _GreenCenter, _Progress, _InGreen, _Danger, _Blink, _Streak;
            float _HitGlow, _Calm, _Guide, _BulgeCount;
            float4 _Bulges;

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // màu Material → hệ sRGB (cách bản vẽ CPU cũ trộn màu)
            float4 G(float4 c)
            {
            #if UNITY_COLORSPACE_GAMMA
                return c;
            #else
                return float4(LinearToSRGB(c.rgb), c.a);
            #endif
            }

            static const float kBayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            float Bayer(int x, int y) { return (kBayer[(y & 3) * 4 + (x & 3)] + 0.5) / 16.0; }

            float BulgeAt(int i) { return i == 0 ? _Bulges.x : i == 1 ? _Bulges.y : i == 2 ? _Bulges.z : _Bulges.w; }

            // mũi tên hướng dẫn 3×5: bit x của hàng y
            bool Glyph(bool left, int x, int y)
            {
                if (x < 0 || x > 2 || y < 0 || y > 4) return false;
                int row = left ? (y == 0 || y == 4 ? 4 : y == 2 ? 3 : 6) : (y == 0 || y == 4 ? 1 : y == 2 ? 6 : 3);
                return ((row >> x) & 1) != 0;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw;
                int x = (int)floor(i.uv.x * size.x);
                int y = (int)(size.y - 1.0 - floor(i.uv.y * size.y));      // hàng 0 = trên cùng, như bản vẽ cũ

                float4 white = float4(1, 1, 1, 1), ink = G(_Ink);
                float halfA = radians(_HalfAngle);
                float arcLen = 2.0 * halfA * _Radius;
                float cyc = _Top + _Radius;
                bool blink = _Blink > 0.5, inGreen = _InGreen > 0.5;

                float4 rim = lerp(ink, G(_HitC), saturate(_HitGlow));
                if (_Calm > 0) rim = lerp(rim, G(_CalmC), saturate(_Calm) * 0.85);
                float g0 = _GreenCenter - _GreenWidth * 0.5, g1 = _GreenCenter + _GreenWidth * 0.5;
                float am = (_Marker * 2.0 - 1.0) * halfA;

                float dx = x + 0.5 - _CenterX, dy = y + 0.5 - cyc;
                float r = sqrt(dx * dx + dy * dy);
                float a = atan2(dx, -dy);
                float dr = r - _Radius, adr = abs(dr);
                float over = (abs(a) - halfA) * _Radius;           // px vượt quá đầu thanh
                float u = (a / halfA + 1.0) * 0.5;
                float bay = Bayer(x, y);

                float4 col = 0;
                if (over <= 1.2)
                {
                    float swell = 0;
                    [unroll] for (int k = 0; k < 4; k++)
                        if (k < (int)_BulgeCount)
                        {
                            float d = abs(u - BulgeAt(k)) * arcLen / _BulgeLen;
                            swell = max(swell, 1.0 - d * d);
                        }
                    float halfW = _BarHalf + _BulgeSwell * swell;
                    float mdist = abs(a - am) * _Radius;

                    if (mdist <= 2.4 && adr <= _MarkerHalf)                                     // vạch trắng
                        col = mdist <= 1.3 && adr <= _MarkerHalf - 1.1 ? G(_MarkerC) : ink;
                    else if (adr <= halfW)                                                      // thanh chính (+ cục phình)
                    {
                        if (adr > halfW - 1.1 || over > 0) col = swell > 0.05 ? G(_BulgeInk) : rim;
                        else
                        {
                            float b = (bay - 0.5) * 0.03;
                            float d = u < g0 ? g0 - u : u > g1 ? u - g1 : 0;
                            float4 c = d <= 0 ? G(_GreenC) : d + b < _YellowBand ? G(_YellowC) : d + b < _OrangeBand ? G(_OrangeC) : G(_RedC);
                            if (d > 0 && _Danger < 0 && blink && u < 0.5) c = G(_HotC);
                            if (d <= 0 && inGreen && blink) c = G(_GreenFlash);
                            if (swell > 0.05)
                            {
                                c = lerp(c, G(_BulgeC), saturate(swell * 2.2));
                                if (dr > halfW - 2.8 && swell > 0.3) c = G(_BulgeHi);
                                if (swell > 0.85 && dr > 0.5 && dr < 2.5) c = G(_BulgeShine);
                            }
                            else if (dr > 1.5) c = lerp(c, white, _TopLight);
                            else if (dr < -1.5) c.rgb *= _BottomShade;
                            col = c;
                        }
                    }
                    else
                    {
                        bool stop = false;
                        if (_HitGlow > 0 && over <= 0 && adr <= halfW + 2.2)                    // vừa bị húc: quầng đỏ
                        {
                            float k = _HitGlow * (1.0 - (adr - halfW) / 2.2);
                            if (k * 0.9 > bay) col = float4(G(_HitGlowC).rgb, (80.0 + 140.0 * k) / 255.0);
                            stop = dr > 0;
                        }
                        float pd = dr + _MeterR;
                        if (!stop && abs(pd) <= 2.6)                                            // vòng trong: thanh thời gian
                        {
                            if (abs(pd) > 1.6 || over > 0) col = ink;
                            else
                            {
                                float4 f = u < 0.5 ? lerp(G(_MeterLow), G(_MeterMid), u / 0.5) : lerp(G(_MeterMid), G(_MeterHigh), (u - 0.5) / 0.5);
                                if (pd < -0.6) f.rgb *= _MeterShade;
                                if (inGreen && blink) f = lerp(f, white, 0.25);
                                if (u <= _Progress && u > _Progress - 0.025) f = _Streak > 0.5 && blink ? white : lerp(f, white, 0.6);
                                if (u <= _Progress && _Progress < 0.2 && blink) f = lerp(f, G(_HeadFlash), 0.5);
                                float4 tr = abs(u - 0.5) < 0.008 ? G(_TrackMid) : G(_Track);
                                col = u <= _Progress ? f : tr;
                            }
                        }
                    }
                }

                // hướng dẫn (con cá đầu): ba mũi tên chạy từ vạch trắng – 0..3 "chạm" (sang phải), 4..7 "thả" (sang trái)
                if (_Guide >= 0)
                {
                    int guide = (int)_Guide;
                    bool left = guide >= 4;
                    int phase = guide & 3;
                    for (int k = 0; k < 3; k++)
                    {
                        float gu = left ? _Marker - 0.075 - 0.06 * k : _Marker + 0.075 + 0.06 * k;
                        if (gu > 0.97 || gu < 0.03) break;
                        float ga = (gu * 2.0 - 1.0) * halfA;
                        int x0 = (int)round(_CenterX + sin(ga) * _Radius) - 1, y0 = (int)round(cyc - cos(ga) * _Radius) - 2;
                        bool hot = phase == k;
                        int lx = x - x0, ly = y - y0;
                        if (Glyph(left, lx, ly)) col = hot ? white : float4(1, 1, 1, 150.0 / 255.0);
                        else if (Glyph(left, lx - 1, ly)) col = float4(ink.rgb, hot ? 1.0 : 170.0 / 255.0);      // bóng lệch phải
                    }
                }

                // khung PNG (2 con cá nhỏ) nằm trên cùng
                float4 frame = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (frame.a > 0) col = G(frame);

            #if !UNITY_COLORSPACE_GAMMA
                col.rgb = SRGBToLinear(col.rgb);
            #endif
                return col * i.color;
            }
            ENDHLSL
        }
    }
}
