// Lớp phát sáng trên mặt biển (không chịu ánh sáng): ánh trăng, sao phản chiếu, sinh vật phát quang, giọt nước.
// Dựa trên "Universal Render Pipeline/2D/Sprite-Unlit-Default".
Shader "Beach/WaterGlints"
{
    Properties
    {
        _MainTex("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex GlintVertex
            #pragma fragment GlintFragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color       : COLOR;
                float2 mapPos     : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #include "BeachWater.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            Varyings GlintVertex(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 ws = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.color = input.color;
                o.mapPos = float2(ws.x * 16.0, 480.0 - ws.y * 16.0);
                return o;
            }

            half4 GlintFragment(Varyings input) : SV_Target
            {
                float4 c = BW_GlintColor(BW_MapPixel(input.mapPos));
                return half4((half3)SRGBToLinear(c.rgb), (half)(c.a * input.color.a));
            }
            ENDHLSL
        }
    }
}
