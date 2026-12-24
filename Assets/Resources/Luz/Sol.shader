// 1.0 — Chorro de sol que entra por un agujero (LivingGround.Sun): se suma a lo que hay debajo,
// con vetas a lo largo del rayo y motas de polvo que flotan.
Shader "Ratms/Sol"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Rayos("Rayos", 2D) = "black" {}
        _Color("Color", Color) = (1,0.9,0.6,1)
        _Power("Fuerza", Float) = 1
        _Slant("Inclinacion", Float) = 0.4
        _Map("Mapa", Vector) = (0,0,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        Cull Off
        ZWrite Off
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 ws : TEXCOORD0; };
            TEXTURE2D(_Rayos); SAMPLER(sampler_Rayos);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float4 _Map; float _Power; float _Slant;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o; float3 ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(ws); o.ws = ws.xy; return o;
            }
            float H(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = (i.ws - _Map.xy) / _Map.zw;
                half2 r = SAMPLE_TEXTURE2D(_Rayos, sampler_Rayos, uv).rg;
                clip(r.r - 0.004);
                half k = r.r * (1 - r.g);
                float t = _Time.y, lane = i.ws.x + i.ws.y * _Slant;          // constante a lo largo de cada rayo
                half vein = 0.72 + 0.28 * sin(lane * 5.1 + t * 0.35) * sin(lane * 2.3 - t * 0.22 + 1.7);
                // Motas: una casilla, una mota que deriva despacio
                float2 g = i.ws * 5 + float2(sin(t * 0.3) * 0.6, t * 0.35); float2 id = floor(g), f = frac(g) - 0.5;
                float n = H(id); float2 c = float2(H(id + 7) - 0.5, H(id + 13) - 0.5) * 0.6;
                half mote = step(0.78, n) * smoothstep(0.13, 0.05, length(f - c)) * (0.5 + 0.5 * sin(t * (1 + n * 2) + n * 40));
                half3 col = _Color.rgb * (k * vein * 0.34 + mote * k * 0.75) * _Power;
                return half4(col, 0);
            }
            ENDHLSL
        }
    }
}
