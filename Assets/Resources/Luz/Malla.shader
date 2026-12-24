// 1.0 — Malla de colores que RECIBE LUZ (hierba, nieve). Sin textura: el color va en cada vértice.
Shader "Ratms/Malla"
{
    Properties { _Floor("Luz minima", Range(0,1)) = 0 }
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
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 lightUV : TEXCOORD0; float2 ws : TEXCOORD1; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"
            #include "Nubes.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Floor;
            CBUFFER_END
            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.lightUV = ComputeScreenPos(o.positionCS / o.positionCS.w).xy;
                o.ws = ws.xy;
                // Los colores de vértice llegan en sRGB y el juego trabaja en lineal
                o.color = half4(SRGBToLinear(v.color.rgb), v.color.a);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 l = half3(1, 1, 1);
                #if USE_SHAPE_LIGHT_TYPE_0
                l = SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, i.lightUV).rgb;
                #endif
                l = max(l * Nube(i.ws), _Floor);
                return half4(i.color.rgb * l, i.color.a);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
