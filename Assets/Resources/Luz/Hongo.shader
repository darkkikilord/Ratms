// 0.99.7 — EL HONGO DE LA MOAB: bola de fuego, sombrero que se enrosca, tallo, anillo de vapor y
// ola de polvo en UN solo dibujo, para que no se vean bolas sueltas. Va detrás del terreno: sale
// del cráter de verdad. Medidas en radios de la explosión; _T son los segundos que lleva.
Shader "Ratms/Hongo"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _At("Centro (x, y), radio, duracion", Vector) = (0,0,5,13)
        _T("Tiempo", Float) = 0
        _Lean("Viento", Float) = 0
        _Smoke("Humo", Color) = (0.52,0.46,0.42,1)
        _Dust("Polvo", Color) = (0.62,0.50,0.34,1)
        _Amb("Luz general", Vector) = (1,1,1,1)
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
            CBUFFER_START(UnityPerMaterial)
                float4 _At, _Amb;
                half4 _Smoke, _Dust;
                float _T, _Lean;
            CBUFFER_END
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
            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 17.3) * 0.29 + Noise(p * 4.3 + 5.1) * 0.16; }

            // Coliflor: bolas de humo apretadas. xy = hacia dónde mira la superficie, z = altura
            float3 Puff(float2 p)
            {
                float2 c = floor(p);
                float3 best = float3(0, 0, 0);
                for (int y = -1; y <= 1; y++)
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 g = c + float2(x, y);
                        float a = Hash(g), b = Hash(g + 7.7);
                        float2 d = (p - g - 0.5 - (float2(a, b) - 0.5) * 0.8) / (0.72 + 0.38 * Hash(g + 3.1));
                        float h = 1.0 - dot(d, d);
                        if (h > best.z) best = float3(d, h);
                    }
                best.z = sqrt(best.z);
                return best;
            }
            float3 Billow(float2 p, float seed)
            {
                p += (float2(Noise(p * 1.7 + seed), Noise(p * 1.7 + seed + 31.0)) - 0.5) * 0.22;
                float3 a = Puff(p + seed), b = Puff(p * 2.1 + seed * 1.7 + 11.0), c = Puff(p * 4.6 + seed + 23.0);
                return a * float3(0.85, 0.85, 0.58) + b * float3(0.42, 0.42, 0.29) + c * float3(0.20, 0.20, 0.13);
            }

            float Ease(float t) { t = saturate(t); return 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t); }

            // p: posición / radio, con el origen en la explosión. t: segundos. Devuelve color y opacidad (premultiplicado no).
            float4 Mushroom(float2 p, float t, float life, float3 smokeCol, float3 dustCol, float3 amb)
            {
                float up = Ease(t / 4.2);
                float age = saturate(t / life);
                float gone = smoothstep(0.55, 1.0, age);              // se deshace a trozos
                float2 c = float2(0.0, lerp(0.30, 1.95, up));          // centro del sombrero
                float W = lerp(0.30, 1.32, Ease(t / 3.4)) + 0.16 * age;
                float Hc = lerp(0.30, 0.66, Ease(t / 2.6)) + 0.05 * age;
                float roll = 2.6 * Ease(t / 5.0) + t * 0.10;
                float cool = saturate(t / 4.4);
                float ball = saturate(1.0 - t / 1.1);

                float inside = -1.0, heat = 0.0, dust = 0.0, shade0 = 1.0;
                float3 n = float3(0, 0, 1);

                // --- Oleada de polvo a ras de suelo
                {
                    float R = 0.55 + 2.7 * Ease(t / 4.6);
                    float x = abs(p.x), k = x / R;
                    float hgt = (0.10 + 0.30 * smoothstep(0.30, 0.86, k)) * sqrt(saturate((1.0 - k) * 5.5)) * (1.0 - 0.45 * age) * smoothstep(0.0, 0.5, t);
                    float s = min(min(hgt - (p.y + 0.10), (R - x) * 0.8 + 0.04), p.y + 0.45 + 0.9 * smoothstep(0.75, 1.0, x));
                    float3 b = Billow(float2((x - R) * 2.9 + t * 0.25, p.y * 3.4 - t * 0.10), 40.0 + step(0.0, p.x) * 9.0);
                    s += (b.z - 0.62) * 0.26 - smoothstep(2.2, 7.5, t) * 0.62 * Fbm(p * 4.0 + 2.0);
                    if (s > 0.0) { inside = s; n = float3(b.x * sign(p.x + 0.0001), b.y + 0.25, b.z); dust = 1.0; heat = 0.55 * (1.0 - saturate(t / 1.3)); shade0 = 0.92; }
                }
                // --- Tallo
                {
                    float y = saturate(p.y / max(c.y, 0.05));
                    float w = lerp(0.30, 0.205, smoothstep(0.0, 0.45, y)) + 0.20 * exp(-y * 7.0) + 0.17 * smoothstep(0.62, 1.0, y);
                    w *= Ease(t / 1.2) * (1.0 - 0.25 * age);
                    float sway = (Noise(float2(p.y * 1.3 - t * 0.35, 5.0)) - 0.5) * 0.12 * y;
                    float q = (p.x - sway) / w;
                    float s = min((1.0 - abs(q)) * w, min(p.y + 1.45, c.y - p.y));
                    float a = asin(clamp(q, -0.98, 0.98));
                    float3 b = Billow(float2(a * 0.95, p.y * 3.5 - roll * 2.6 - t * 0.18), 3.0);
                    s += (b.z - 0.66) * 0.19 - gone * (0.10 + 0.95 * Fbm(p * 4.4 + 9.0)) * (0.75 + 0.45 * y);
                    if (s > 0.0)
                    {
                        inside = s; n = float3(b.x + q * 0.75, b.y, b.z); dust = 0.45 * (1.0 - y);
                        heat = 1.25 - cool * 1.55 + (0.62 - b.z) * 0.9 * (1.0 - cool) + 0.45 * smoothstep(0.55, 1.0, y) * (1.0 - cool * 0.8);
                        shade0 = lerp(0.96, 0.60, smoothstep(0.55, 1.0, y));      // la sombra del sombrero
                    }
                }
                // --- Anillo de vapor
                {
                    float k = saturate((t - 0.9) / 2.6);
                    float2 q = float2(p.x / (0.35 + 1.15 * Ease(k)), (p.y - c.y * 0.56 - 0.04 * cos(p.x * 3.0)) / 0.085);
                    float s = 1.0 - dot(q, q);
                    float3 b = Billow(float2(p.x * 3.4 - sign(p.x) * t * 0.35, p.y * 6.0), 71.0);
                    s += (b.z - 0.7) * 0.9;
                    s = s * step(0.001, k) - smoothstep(0.45, 1.0, k) * 1.7;
                    if (s > 0.0) { inside = s * 0.10; n = float3(b.x, b.y + 0.3, b.z); dust = -1.0; heat = 0.0; shade0 = 1.0; }
                }
                // --- Sombrero: cúpula y rosquilla que se enrosca por los lados
                {
                    float2 q = (p - c) / float2(W, Hc);
                    float dome = 1.0 - length(float2(q.x, q.y > 0.0 ? q.y : q.y * 1.75));
                    float2 e = float2(abs(q.x) - 0.60, (q.y + 0.20) * 0.92);
                    float curl = 0.43 - length(e);
                    float s = max(max(dome, curl) * Hc, ball <= 0.001 ? -1.0 : (0.34 + 0.62 * Ease(t / 0.35)) * sqrt(ball) - length(p - float2(0.0, 0.18 + 0.3 * up)));
                    float2 g = float2(q.x, q.y + 0.95);
                    float rad = length(g), ang = atan2(g.x, g.y);
                    // En la rosquilla el humo gira hacia dentro
                    float turn = atan2(e.y, e.x) * sign(q.x);
                    float rim = smoothstep(0.02, 0.34, curl) * smoothstep(0.25, -0.35, q.y);
                    float3 b = Billow(float2(ang * 4.3, rad * 2.3 - roll), 17.0);
                    s += (b.z - 0.64) * 0.44 * lerp(0.5, 1.0, up) - gone * 0.95 * Fbm(p * 3.6 + 3.0);
                    if (s > 0.0)
                    {
                        inside = s; dust = 0.0;
                        float ca = cos(ang), sa = sin(ang);
                        float2 bn = float2(b.x * ca + b.y * sa, -b.x * sa + b.y * ca);
                        n = float3(bn * 1.05 + float2(q.x * 0.62, q.y * 0.75 + 0.10), b.z);
                        float under = smoothstep(0.05, -0.62, q.y);
                        heat = 1.62 - cool * 1.75 + (0.60 - b.z) * 1.5 * (1.0 - cool * 0.75) + under * 0.55 * (1.0 - cool * 0.85) - saturate(q.y) * 0.45 * cool;
                        shade0 = lerp(1.0, 0.52, under);
                    }
                }
                if (inside <= 0.0) return float4(0, 0, 0, 0);

                n = normalize(n);
                float lit = saturate(0.42 + 0.50 * dot(n.xy, float2(-0.50, 0.86)) + 0.20 * n.z);
                lit = lerp(lit, 1.0, 0.10);
                lit *= shade0 * lerp(0.80, 1.0, smoothstep(0.0, 0.10, inside));
                lit = floor(lit * 7.0 + 0.5) / 7.0;
                float3 base = dust < 0.0 ? float3(0.93, 0.92, 0.90) : lerp(smokeCol, dustCol, dust);
                float3 dark = base * float3(0.42, 0.38, 0.42), light = base * float3(1.62, 1.55, 1.42) + 0.03;
                float3 col = lerp(dark, light, lit) * amb;

                // Fuego: blanco, amarillo, naranja y rojo según se enfría; al final solo en las grietas
                heat = floor(saturate(heat) * 9.0 + 0.5) / 9.0;
                float3 fire = lerp(float3(0.42, 0.05, 0.02), float3(1.0, 0.30, 0.05), smoothstep(0.10, 0.42, heat));
                fire = lerp(fire, float3(1.35, 0.72, 0.18), smoothstep(0.42, 0.72, heat));
                fire = lerp(fire, float3(1.9, 1.65, 1.15), smoothstep(0.75, 1.0, heat));
                fire *= lerp(0.72, 1.12, lit);
                col = lerp(col, fire, smoothstep(0.02, 0.38, heat));
                return float4(col, 0.985);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = ((floor(i.ws * 32) + 0.5) / 32 - _At.xy) / _At.z;
                p.x -= _Lean * min(_T * _T, 45.0) * saturate(p.y * 0.5) * 0.01;
                float4 c = Mushroom(p, _T, _At.w, _Smoke.rgb, _Dust.rgb, _Amb.rgb);
                c.a *= 1.0 - smoothstep(0.86, 1.0, _T / _At.w);
                clip(c.a - 0.01);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
