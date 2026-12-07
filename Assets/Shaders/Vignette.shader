// Viền tối quanh màn hình kiểu pixel art: hình bầu dục, chuyển tối bằng dither Bayer 4×4 theo từng PIXEL GAME
// (không mịn như vignette thường → hợp phong cách pixel). Mọi thông số chỉnh ngay trên Material (Assets/Art/Camera/Vignette.mat).
// _SizePx (cỡ vùng phủ, px game) do VignetteFit tự gửi theo bề ngang màn hình – không cần chỉnh tay.
Shader "Beach/Vignette"
{
    Properties
    {
        _MainTex("Sprite (ô trắng)", 2D) = "white" {}
        _VigColor("Màu viền", Color) = (0.0157, 0.0157, 0.0549, 1)
        _MaxAlpha("Độ tối tối đa ở mép", Range(0, 1)) = 0.588
        _Start("Bắt đầu tối từ (0 = tâm, 1 = mép)", Range(0, 1.5)) = 0.72
        _Width("Độ dày dải chuyển tối", Range(0.05, 2)) = 0.55
        _Steps("Số nấc dither", Range(1, 8)) = 4
        _SquashX("Hệ số bầu dục ngang", Range(0.3, 2)) = 1.1
        _SquashY("Hệ số bầu dục dọc", Range(0.3, 2)) = 0.9
        [HideInInspector] _SizePx("Cỡ vùng phủ (px game)", Vector) = (180, 440, 0, 0)
        [HideInInspector] _Color("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex VigVertex
            #pragma fragment VigFragment

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _VigColor;
                half _MaxAlpha, _Start, _Width, _Steps, _SquashX, _SquashY;
                float4 _SizePx;
                half4 _Color;
            CBUFFER_END

            // ma trận Bayer 4×4 (giống PixelCanvas.Bayer) – thứ tự bật điểm dither
            static const float Bayer4[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

            Varyings VigVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS);
                o.uv = input.uv;
                return o;
            }

            half4 VigFragment(Varyings input) : SV_Target
            {
                float2 size = max(_SizePx.xy, 1);
                float2 px = floor(input.uv * size);
                px.y = size.y - 1 - px.y;                       // y tính từ trên xuống như ảnh pixel
                float2 n = (px + 0.5) / size * 2 - 1;           // -1..1 từ tâm
                float d = sqrt(n.x * n.x * _SquashX + n.y * n.y * _SquashY);
                float a = saturate((d - _Start) / _Width);
                int i = ((int)px.y & 3) * 4 + ((int)px.x & 3);
                float b = (Bayer4[i] + 0.5) / 16.0;
                float q = floor(a * _Steps + b) / _Steps;
                return half4(_VigColor.rgb, q * _MaxAlpha);
            }
            ENDHLSL
        }
    }
}
