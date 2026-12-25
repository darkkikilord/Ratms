// 0.99.6 — TIERRA QUE CAE. Una sola malla con miles de tiras de píxeles; cada una sabe de
// dónde sale, adónde va y cuándo, y las mueve la tarjeta gráfica (ver DestructibleTerrain.Slump0996).
//   TEXCOORD1 = (dx, dy, cuándo se suelta, cuándo llega), en unidades y segundos
Shader "Ratms/Derrumbe"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _T("Tiempo", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; float4 move : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 lightUV : TEXCOORD1; };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _T;
            CBUFFER_END
            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float k = saturate((_T - v.move.z) / max(0.01, v.move.w - v.move.z));
                float3 p = v.positionOS;
                p.x += v.move.x * k;
                p.y += v.move.y * k * k;
                // Tiembla un poco justo antes de soltarse
                float near = saturate(1 - (v.move.z - _T) * 2.4) * step(_T, v.move.z);
                p.x += near * sin(_T * 90 + v.move.z * 400) * 0.02;
                // Ya ha llegado: el terreno de verdad la tapa, la quitamos de en medio
                if (_T > v.move.w + 0.2) p = float3(0, 0, 0);
                float3 ws = TransformObjectToWorld(p);
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.lightUV = ComputeScreenPos(o.positionCS / o.positionCS.w).xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (c.a <= 0.0) discard;
                half3 l = half3(1, 1, 1);
                #if USE_SHAPE_LIGHT_TYPE_0
                l = SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, i.lightUV).rgb;
                #endif
                return half4(c.rgb * l, 1);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
