// 0.99.7 — LAVA QUIETA. _Pools: R lava · G calor (255 = acaba de moverse) · B profundidad.
// Placas de costra negra que derivan, con las grietas al rojo; donde se mueve o está honda, al
// rojo vivo. Los colores pasan de 1 a propósito: brillan (bloom) y no los apaga la noche.
Shader "Ratms/Lava"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Pools("Charcas", 2D) = "black" {}
        _Terrain("Terreno", 2D) = "black" {}
        _Map("Mapa (x, y, ancho, alto)", Vector) = (0,0,1,1)
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off
        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 ws : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_Pools);   SAMPLER(sampler_Pools);
            TEXTURE2D(_Terrain); SAMPLER(sampler_Terrain);
            CBUFFER_START(UnityPerMaterial)
                float4 _Map;
            CBUFFER_END
            #define PX (1.0 / 32.0)
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                float3 ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.ws = ws.xy;
                return o;
            }
            float4 Pool(float2 ws) { return SAMPLE_TEXTURE2D_LOD(_Pools, sampler_Pools, (ws - _Map.xy) / _Map.zw, 0); }
            float2 Hash2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i).x, Hash2(i + float2(1, 0)).x, f.x), lerp(Hash2(i + float2(0, 1)).x, Hash2(i + 1).x, f.x), f.y);
            }
            // Placas de costra: x = distancia a la grieta, y = una cifra por placa
            float2 Plates(float2 p, float t)
            {
                float2 c = floor(p); float a = 9, b = 9, id = 0;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 g = c + float2(x, y), h = Hash2(g);
                    float2 d = g + 0.5 + 0.38 * sin(t * (0.3 + 0.4 * h.x) + 6.28 * h) - p;
                    float l = length(d);
                    if (l < a) { b = a; a = l; id = h.x; } else if (l < b) b = l;
                }
                return float2(b - a, id);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 ws = (floor(i.ws * 32) + 0.5) * PX;
                float wob = sin(ws.x * 3.1 + t * 0.9) * 0.014 + sin(ws.x * 7.3 - t * 1.3) * 0.008;
                // Burbujas que asoman por la superficie
                float bx = floor(ws.x * 1.6), bt = frac(t * 0.35 + Hash2(float2(bx, 7)).x);
                float bu = (frac(ws.x * 1.6) - 0.3 - 0.4 * Hash2(float2(bx, floor(t * 0.35 + Hash2(float2(bx, 7)).x))).y) / 0.17;
                wob -= sqrt(saturate(1 - bu * bu)) * 0.10 * smoothstep(0.5, 0.95, bt) * step(bt, 0.96);
                float2 q = ws + float2(0, wob);
                float4 p = Pool(q);
                clip(p.r - 0.5);
                float solid = SAMPLE_TEXTURE2D_LOD(_Terrain, sampler_Terrain, (ws - _Map.xy) / _Map.zw, 0).a * 255;
                clip((solid < 0.5 || abs(solid - 254) < 0.5) ? 1 : -1);
                float d = max(0, p.b * 3.98 - 0.0625), hot = p.g;

                float2 drift = float2(t * 0.05, 0);
                float2 warp = float2(Noise(ws * 2.3 + t * 0.12), Noise(ws * 2.3 - t * 0.10 + 19)) - 0.5;
                float2 pl = Plates((ws * float2(1, 1.5) + warp * 0.35 + drift) * 2.3, t);
                float flow = Noise(ws * float2(3, 5) + warp * 2 + float2(-t * 0.35, t * 0.12)) * 0.6 + Noise(ws * 9 + t * 0.4) * 0.4;
                float pulse = 0.5 + 0.5 * sin(t * 1.3 + ws.x * 0.8 + pl.y * 6);

                // Costra: arriba y donde lleva rato quieta
                float crust = saturate(1.38 - hot * 1.35) * saturate(1.3 - d * 0.75);
                float crack = 1 - smoothstep(0.05, 0.05 + 0.20 * (0.6 + 0.4 * pulse), pl.x);
                float heat = lerp(0.30 + 0.44 * flow + hot * 0.16, max(crack * 0.92, 0.06 + 0.16 * flow), crust);
                heat -= saturate(d - 0.35) * 0.16;   // 0.99.20: por dentro, roja y honda; antes era una mancha amarilla que quemaba la vista
                heat = floor(saturate(heat) * 9 + 0.5) / 9;

                half3 c = lerp(half3(0.055, 0.030, 0.032), half3(0.50, 0.05, 0.015), smoothstep(0.08, 0.30, heat));
                c = lerp(c, half3(1.35, 0.30, 0.03), smoothstep(0.28, 0.55, heat));
                c = lerp(c, half3(1.75, 0.66, 0.08), smoothstep(0.55, 0.80, heat));
                c = lerp(c, half3(2.1, 1.15, 0.26), smoothstep(0.84, 1.0, heat));
                // La placa coge un poco de luz por el borde de arriba
                c += half3(0.10, 0.07, 0.07) * crust * step(0.10, pl.x) * step(pl.x, 0.24) * step(heat, 0.25);

                float line1 = step(Pool(q + float2(0, PX * 1.6)).r, 0.5), line2 = step(Pool(q + float2(0, PX * 3.6)).r, 0.5);
                c = lerp(c, half3(1.7, 0.55, 0.07), line2 * 0.6 * (1 - crust * 0.5));
                c = lerp(c, half3(2.1, 0.98, 0.20), line1 * (0.50 + 0.40 * hot));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
