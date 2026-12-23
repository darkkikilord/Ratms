// 0.99.3 — TORNADO. Un solo rectángulo: el embudo se calcula aquí, píxel a píxel, como
// tres cilindros de viento uno dentro de otro que giran a distinta velocidad (el
// arcoseno del ancho hace que parezca que da la vuelta). Arriba se abre en una nube
// que gira y abajo levanta una falda de polvo. Los bordes van tramados (matriz de
// Bayer) para que sea pixel-art y no un degradado liso.
Shader "Ratms/Tornado"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Light("Polvo claro", Color) = (0.72,0.66,0.56,1)
        _Dark("Polvo oscuro", Color) = (0.24,0.21,0.19,1)
        _Amb("Luz general", Vector) = (1,1,1,1)
        _Shape("x, base, alto, aparicion", Vector) = (0,0,20,1)
        _Flash("Relampago (altura, fuerza)", Vector) = (0,0,0,0)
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
            struct Varyings { float4 positionCS : SV_POSITION; float2 ws : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            CBUFFER_START(UnityPerMaterial)
                half4 _Light, _Dark;
                float4 _Amb, _Shape, _Flash;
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
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float Fbm(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.1 + 17.3) * 0.29 + Noise(p * 4.3 + 5.1) * 0.16; }

            float Bayer(float2 p)
            {
                int2 q = int2(fmod(abs(p), 4));
                const float m[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
                return (m[q.y * 4 + q.x] + 0.5) / 16;
            }

            // Iguales que HalfWidth y Sway de TornadoFx.cs (la chatarra gira por fuera)
            float HalfWidth(float k) { return 1.0 + 2.3 * k + 5.0 * k * k * k; }
            float Sway(float k, float t) { return sin(t * 0.9 + k * 4.2) * (0.25 + 1.5 * k) + sin(t * 2.1 + k * 9) * 0.22 * k; }

            // Una capa del embudo: x = densidad, y = luz
            float2 Wall(float s, float k, float t, float spin, float twist, float freq, float seed)
            {
                if (abs(s) >= 1) return 0;
                float a = asin(s);
                float u = a * 0.9 + t * spin + k * twist;
                float n = Fbm(float2(u * freq, k * 15 - t * 0.7 + u * 1.3 + seed));
                float streak = Noise(float2(u * freq * 0.5 + seed, k * 46 + u * 5.0));   // vetas finas en espiral
                float body = smoothstep(0.10, 0.50, n) * 0.95 + smoothstep(0.50, 0.85, streak) * 0.45;
                float edge = sqrt(1 - s * s);
                return float2(saturate(body) * smoothstep(0, 0.35, edge), 0.30 + 0.38 * edge - 0.34 * s + (n - 0.5) * 1.25 + (streak - 0.5) * 0.35);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 cell = floor(i.ws * 20);
                float2 ws = (cell + 0.5) / 20;                      // píxeles un poco más gordos: está al fondo
                float k = (ws.y - _Shape.y) / _Shape.z;
                clip(k); clip(1 - k);
                float dx = ws.x - _Shape.x - Sway(k, t);
                float w = HalfWidth(k) * (1 + 0.10 * (Noise(float2(k * 13 - t * 2.3, 3)) - 0.5) * 2);
                float s = dx / w;

                float2 a = Wall(s, k, t, 1.9, 3.0, 2.3, 0);         // fuera
                float2 b = Wall(s / 0.72, k, t, 3.0, 4.5, 2.0, 31);  // en medio
                float2 c = Wall(s / 0.40, k, t, 4.6, 6.0, 1.7, 67);  // corazón

                half3 col = lerp(_Dark.rgb, _Light.rgb, saturate(c.y * 0.55));
                float dens = c.x * 0.95;
                col = lerp(col, lerp(_Dark.rgb, _Light.rgb, saturate(b.y * 0.8)), b.x * 0.85); dens = 1 - (1 - dens) * (1 - b.x * 0.85);
                col = lerp(col, lerp(_Dark.rgb, _Light.rgb * 1.12, saturate(a.y)), a.x * 0.80); dens = 1 - (1 - dens) * (1 - a.x * 0.80);

                // Falda de polvo: nubes que ruedan alrededor del pie
                float foot = exp(-k * 13);
                float roll = Fbm(float2(dx * 0.75 - t * 2.6 * sign(dx + 0.001), ws.y * 1.1 - t * 0.9));
                float skirt = smoothstep(0.30, 0.75, roll + foot * 0.25) * foot * saturate(1.25 - abs(dx) / 5.5);
                col = lerp(col, lerp(_Dark.rgb, _Light.rgb, roll * 1.25), skirt * 0.8);
                dens = 1 - (1 - dens) * (1 - skirt);

                // Nube de arriba: gira y se come el embudo
                float top = smoothstep(0.70, 0.97, k);
                float cloud = Fbm(float2(dx * 0.32 + t * 0.55, ws.y * 0.55 - t * 0.10));
                float cap = smoothstep(0.30, 0.62, cloud + top * 0.30) * top * saturate(1.6 - abs(dx) / 8.5);
                col = lerp(col, lerp(_Dark.rgb * 0.85, _Light.rgb * 0.8, saturate(cloud * 1.3 - 0.2)), cap);
                dens = 1 - (1 - dens) * (1 - cap * 0.95);
                dens *= smoothstep(1.0, 0.90, k);

                // Luz general a escalones y relámpago por dentro
                float lum = dot(col, half3(0.3, 0.6, 0.1));
                col *= (floor(lum * 14 + Bayer(cell) * 0.9) / 14 + 0.02) / max(lum, 0.02);
                col *= _Amb.rgb;
                float bolt = _Flash.y * exp(-abs(k - _Flash.x) * 7) * saturate(1.3 - abs(s));
                col += half3(0.75, 0.85, 1.1) * bolt * (0.35 + 0.65 * b.x);

                dens *= _Shape.w;
                float al = saturate(floor(dens * 5 + Bayer(cell)) / 5);
                clip(al - 0.02);
                return half4(col, al * 0.94);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
