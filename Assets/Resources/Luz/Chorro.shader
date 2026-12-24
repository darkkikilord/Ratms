// 0.99.7 — Agua o lava EN EL AIRE: corta el campo de gotas (Luz/Gota) y lo pinta como un
// líquido: borde que brilla por arriba, vetas que corren con el chorro, espuma y reflejos.
Shader "Ratms/Chorro"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Field("Campo", 2D) = "black" {}
        _Shallow("Clara", Color) = (0.08,0.42,0.48,1)
        _Deep("Honda", Color) = (0.02,0.15,0.25,1)
        _Foam("Espuma", Color) = (1,1,1,1)
        _Amb("Luz general", Vector) = (1,1,1,1)
        _Rect("Zona", Vector) = (0,0,1,1)
        _Texel("Texel", Vector) = (0.001,0.001,32,0)
        _Hot("Es lava", Float) = 0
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
            struct Varyings { float4 positionCS : SV_POSITION; float2 ws : TEXCOORD0; float2 screenUV : TEXCOORD1; float2 perU : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            TEXTURE2D(_CameraSortingLayerTexture); SAMPLER(sampler_CameraSortingLayerTexture);
            TEXTURE2D(_Field); SAMPLER(sampler_Field);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Foam;
                float4 _Amb, _Rect, _Texel;
                float _Hot;
            CBUFFER_END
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
                o.perU = ScreenOf(ws + float3(1, 1, 0)) - o.screenUV;
                return o;
            }
            float4 F(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Field, sampler_Field, uv, 0); }
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 ws = (floor(i.ws * _Texel.z) + 0.5) / _Texel.z;
                float2 uv = (ws - _Rect.xy) / _Rect.zw;
                float4 f = F(uv);
                const float cut = 0.40;
                clip(f.r - cut);
                float2 e = _Texel.xy * 1.5;
                float2 g = float2(F(uv + float2(e.x, 0)).r - F(uv - float2(e.x, 0)).r, F(uv + float2(0, e.y)).r - F(uv - float2(0, e.y)).r);
                float2 n = -g / max(length(g), 0.02);
                float in01 = saturate((f.r - cut) / 0.9);
                float edge = 1 - saturate((f.r - cut) / 0.42);
                float2 vel = f.ba / f.r;
                float lone = 1 - saturate((f.r - 0.75) / 0.9);      // 1 = gota suelta: sin espuma y más azul
                float foam = f.g / f.r, speed = length(vel);
                foam = foam > 0 ? foam * lerp(1, 0.12, lone) : foam;
                // Vetas que viajan con el líquido (dos fases cruzadas para que no se estiren sin fin)
                float t = _Time.y * 3, a = frac(t), b = frac(t + 0.5);
                float2 d = vel / max(speed, 0.5), q = float2(dot(ws, d) * 2.2, dot(ws, float2(-d.y, d.x)) * 9);
                float n0 = Noise(q - float2(a * speed * 0.7, 0) + 3.1), n1 = Noise(q - float2(b * speed * 0.7, 0) + 41.7);
                float vein = lerp(n0, n1, abs(a * 2 - 1));
                float up = dot(n, float2(-0.35, 0.94));

                UNITY_BRANCH
                if (_Hot > 0.5)
                {
                    float heat = saturate(0.42 + in01 * 0.55 + (vein - 0.5) * 0.9 - edge * 0.18);
                    heat = floor(heat * 7 + 0.5) / 7;
                    half3 c = lerp(half3(0.55, 0.07, 0.02), half3(1.5, 0.42, 0.05), smoothstep(0.1, 0.5, heat));
                    c = lerp(c, half3(2.6, 1.5, 0.35), smoothstep(0.5, 0.95, heat));
                    c = lerp(c, half3(0.16, 0.05, 0.04), step(vein, 0.24) * (1 - in01) * 0.8);
                    return half4(c, 1);
                }
                half3 amb = _Amb.rgb;
                float dirty = saturate(-foam);
                half3 shallow = lerp(_Shallow.rgb, half3(0.42, 0.33, 0.16), dirty), deep = lerp(_Deep.rgb, half3(0.20, 0.15, 0.07), dirty);
                half3 white = lerp(_Foam.rgb, half3(0.80, 0.72, 0.52), dirty);
                half3 scene = SAMPLE_TEXTURE2D_LOD(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, saturate(i.screenUV - n * edge * 0.10 * i.perU), 0).rgb;
                half3 body = lerp(shallow * 1.55 + 0.05, lerp(shallow, deep, 0.35), floor(in01 * 4 + 0.5) / 4) * amb;
                half3 c = lerp(scene * lerp(half3(1, 1, 1), saturate(shallow * 2.4 + 0.3), 0.6), body, 0.50 + 0.25 * in01);
                c = lerp(c, saturate(shallow * half3(1.15, 1.75, 2.1)) * amb, lone * 0.55 * (1 - dirty));
                c = lerp(c, white * amb, smoothstep(0.62, 0.80, vein) * saturate(speed * 0.10) * 0.55 * (1 - 0.8 * lone));          // vetas
                c = lerp(c, deep * amb, saturate(-up) * edge * 0.45);                                              // panza en sombra
                c = lerp(c, white * amb, step(0.45, saturate(up) * edge) * 0.85);                                  // filo de arriba
                c = lerp(c, white * amb, saturate(foam) * (0.55 + 0.45 * step(0.45, vein)));                       // espuma
                float spark = step(0.965, Hash(floor(ws * 16) + floor(_Time.y * 14))) * step(0.1, up) * (1 - dirty);
                c += white * amb * spark * 0.9;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
