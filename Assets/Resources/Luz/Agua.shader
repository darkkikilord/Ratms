// 0.99.3 — AGUA (charcos y mar). Se pinta en la capa "Distorsion", con la foto de
// todo lo que hay detrás (_CameraSortingLayerTexture): por eso el fondo tiembla, se
// refleja lo de encima y las ratas se ven dentro del agua. Todo va a la rejilla de
// píxeles del juego (32 por unidad) para que siga siendo pixel-art.
//   Charcos: _Pools (R agua, G sangre, B profundidad) recortada con _Terrain.
//   Mar (_Sea = 1): todo lo que queda por debajo de _SurfY.
Shader "Ratms/Agua"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Pools("Charcos", 2D) = "black" {}
        _Terrain("Terreno", 2D) = "black" {}
        _Shallow("Agua clara", Color) = (0.08,0.42,0.48,1)
        _Deep("Agua honda", Color) = (0.02,0.15,0.25,1)
        _Foam("Espuma", Color) = (1,1,1,1)
        _Amb("Luz general", Vector) = (1,1,1,1)
        _Map("Mapa (x, y, ancho, alto)", Vector) = (0,0,1,1)
        _SurfY("Altura del mar", Float) = 0
        _Sea("Es el mar", Float) = 0
        _WaveT("Reloj de las olas", Float) = 0
        _Storm("Temporal", Float) = 0
        [HideInInspector] _RendererColor("RendererColor", Color) = (1,1,1,1)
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
            #pragma multi_compile_instancing

            struct Attributes { float3 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 ws : TEXCOORD0; float2 screenUV : TEXCOORD1; float2 perU : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            TEXTURE2D(_CameraSortingLayerTexture); SAMPLER(sampler_CameraSortingLayerTexture);
            TEXTURE2D(_Pools);   SAMPLER(sampler_Pools);
            TEXTURE2D(_Terrain); SAMPLER(sampler_Terrain);

            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam;
                float4 _Amb, _Map;
                float _SurfY, _Sea, _WaveT, _Storm;
            CBUFFER_END

            #define PX (1.0 / 32.0)

            float2 ScreenOf(float3 ws) { float4 cs = TransformWorldToHClip(ws); return ComputeScreenPos(cs / cs.w).xy; }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                float3 ws = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(ws);
                o.ws = ws.xy;
                o.screenUV = ScreenOf(ws);
                o.perU = ScreenOf(ws + float3(1, 1, 0)) - o.screenUV;   // cuánto mide 1 unidad en la pantalla
                return o;
            }

            half3 Scene(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, saturate(uv), 0).rgb; }
            float4 Pool(float2 ws) { return SAMPLE_TEXTURE2D_LOD(_Pools, sampler_Pools, (ws - _Map.xy) / _Map.zw, 0); }

            // Red de luz que baila en el fondo
            float Caustic(float2 p, float t)
            {
                float a = sin(p.x * 5.1 + t * 1.3 + sin(p.y * 4.3 - t) * 1.4);
                float b = sin(p.y * 6.7 - t * 1.1 + sin(p.x * 3.9 + t * 0.8) * 1.7);
                float c = 1 - abs(a + b) * 0.5;
                return smoothstep(0.80, 0.98, c);
            }

            // 0.99.23: la misma cuenta que WaterDeathZone.Lift (si cambia una, cambia la otra)
            float Crest(float x) { float s = sin(x * 0.55 + _WaveT * 0.9) * 0.5 + 0.5; return s * s * s; }
            float Lift(float x) { return (Crest(x) - 0.31) * (0.26 + 0.42 * _Storm) + sin(x * 1.7 - _WaveT * 1.5) * (0.045 + 0.05 * _Storm) + sin(x * 4.3 + _WaveT * 2.7) * 0.014; }
            float Land(float2 ws)
            {
                float2 uv = (ws - _Map.xy) / _Map.zw;
                if (any(uv < 0) || any(uv > 1)) return 0;
                float a = SAMPLE_TEXTURE2D_LOD(_Terrain, sampler_Terrain, uv, 0).a * 255;
                return (a > 0.5 && abs(a - 254) > 0.5) ? 1 : 0;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 ws = (floor(i.ws * 32) + 0.5) * PX;
                float d, blood = 0, line1, line2, shore = 0;

                UNITY_BRANCH
                if (_Sea > 0.5)
                {
                    float crest = Crest(ws.x);
                    d = _SurfY + Lift(ws.x) - ws.y;
                    clip(d);
                    // La cresta echa más espuma cuanto más alta, y la deja a churretes por detrás
                    float lace = sin(ws.x * 7.3 + _WaveT * 2.1 + sin(ws.x * 2.9) * 2) * 0.5 + 0.5;
                    line1 = step(d, PX * (1.6 + (2.5 + 5 * _Storm) * crest * (0.55 + 0.45 * lace)));
                    // Espuma pegada a la tierra, que va y viene
                    if (d < 0.6)
                    {
                        float reach = 0.10 + 0.13 * (sin(ws.y * 9 + _WaveT * 1.7 + ws.x * 3) * 0.5 + 0.5) + 0.18 * crest * (1 + _Storm);
                        float near = max(max(Land(ws + float2(reach, 0)), Land(ws - float2(reach, 0))), Land(ws - float2(0, reach * 0.7)));
                        // Pegada a la roca es una línea; más afuera, burbujas sueltas que van y vienen
                        float close = max(max(Land(ws + float2(0.07, 0)), Land(ws - float2(0.07, 0))), Land(ws - float2(0, 0.06)));
                        float froth = step(0.52 + 0.9 * d, sin(ws.x * 21 + 2.2 * sin(ws.y * 13 + _WaveT * 1.6)) * sin(ws.y * 26 - _WaveT * 1.9 + ws.x * 5) * 0.5 + 0.5 + 0.22 * crest);
                        shore = max(close, near * froth) * (1 - Land(ws)) * step(d, 0.20 + 0.40 * crest);
                    }
                    // Segunda cresta, a trozos, un poco más abajo
                    line2 = step(abs(d - 0.17 - 0.05 * sin(ws.x * 1.9 - t * 0.9)), PX * 0.6) * step(0.15, sin(ws.x * 2.3 + t * 0.6));
                }
                else
                {
                    float2 q = ws + float2(0, sin(ws.x * 4.3 + t * 1.9) * 0.012 + sin(ws.x * 9.7 - t * 2.7) * 0.008);
                    float4 p = Pool(q);
                    clip(p.r - 0.5);
                    float solid = SAMPLE_TEXTURE2D_LOD(_Terrain, sampler_Terrain, (ws - _Map.xy) / _Map.zw, 0).a * 255;
                    clip((solid < 0.5 || abs(solid - 254) < 0.5) ? 1 : -1);   // aire o adornos
                    d = max(0, p.b * 3.98 - 0.0625);
                    blood = p.g;
                    line1 = step(Pool(q + float2(0, PX * 1.5)).r, 0.5);
                    line2 = step(Pool(q + float2(0, PX * 4)).r, 0.5) * step(0.2, sin(ws.x * 3.1 + t * 0.8)) * 0.5;
                }

                half3 amb = _Amb.rgb;
                float2 off = float2(sin(ws.y * 13 + t * 2.6 + ws.x * 2.0), 0.6 * sin(ws.x * 8 - t * 2.1)) * 0.035 * saturate(d * 4);
                half3 scene = Scene(i.screenUV + off * i.perU);

                float murk = _Sea > 0.5 ? saturate(0.42 + d * 0.42) * 0.97 : saturate(0.34 + d * 0.26);
                murk = min(murk, _Sea > 0.5 ? 0.97 : 0.86);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(d * (_Sea > 0.5 ? 0.45 : 0.4)));
                // Escalones de color, como el resto del dibujo
                body *= 1 + 0.10 * (floor(saturate(d * 0.5) * 4) * -0.25 + 0.5);
                body *= amb;
                half3 through = scene * lerp(half3(1, 1, 1), saturate(_Shallow.rgb * 2.4 + 0.25), 0.55);
                half3 c = lerp(through, body, murk);

                c += _Foam.rgb * amb * Caustic(ws * 1.6, t) * (_Sea > 0.5 ? 0.11 : 0.08) * exp(-d * 0.8) * saturate(d * 5);

                // Reflejo de lo que hay justo encima
                float band = saturate(1 - d / 0.7);
                half3 mirror = Scene(i.screenUV + float2(off.x * 1.6, 2 * d + 0.03) * i.perU);
                c = lerp(c, mirror, 0.30 * band * band);

                c = lerp(c, half3(0.30, 0.006, 0.010) * amb, saturate(blood * 1.5) * 0.85);

                half3 foam = lerp(_Foam.rgb, half3(0.8, 0.25, 0.25), saturate(blood * 2)) * amb;
                c = lerp(c, foam, line1 * 0.80);
                c = lerp(c, foam, line2 * 0.38);
                c = lerp(c, foam, shore * 0.72);
                // Destellos sueltos que corren por la superficie (pasan de blanco: brillan)
                float spark = step(0.985, sin(floor(ws.x * 16) * 12.9898 + floor(t * 3) * 1.7)) * line1;
                c += foam * spark * 0.9;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
