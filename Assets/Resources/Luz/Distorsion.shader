// 0.99.2 — DEFORMA lo que hay detrás (onda expansiva y aire caliente).
// Lee _CameraSortingLayerTexture: la foto de todo lo dibujado hasta la capa
// "Default". Por eso estos sprites van en la capa "Distorsion", que se pinta
// después. El color del sprite manda: r = 1 onda / 0 aire caliente, g = cuánto
// ha crecido la onda (0-1), a = fuerza.
Shader "Ratms/Distorsion"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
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
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 screenUV : TEXCOORD1; float2 perU : TEXCOORD2; float2 ws : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            TEXTURE2D(_CameraSortingLayerTexture);
            SAMPLER(sampler_CameraSortingLayerTexture);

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
                o.uv = v.uv * 2 - 1;
                o.color = v.color * unity_SpriteColor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float d = length(i.uv);
                float2 off; float mask;
                if (i.color.r > 0.5)
                {
                    // Onda: un anillo que empuja la imagen hacia fuera
                    float ring = 1 - saturate(abs(d - i.color.g) / 0.16);
                    ring = ring * ring * (3 - 2 * ring);
                    off = -(i.uv / max(d, 0.001)) * ring * 0.45;
                    mask = step(d, 1) * saturate(ring * 8);
                }
                else
                {
                    // Aire caliente: tiembla hacia arriba, más fuerte en el centro
                    float t = _Time.y;
                    float s = sin(i.ws.y * 9 - t * 7 + sin(i.ws.x * 4 + t * 2) * 1.5) + 0.5 * sin(i.ws.y * 17 - t * 11 + i.ws.x * 6);
                    float soft = saturate(1 - d); soft *= soft * (3 - 2 * soft);
                    off = float2(s, 0.4 * s) * 0.045 * soft;
                    mask = saturate(soft * 6);
                }
                half3 c = SAMPLE_TEXTURE2D(_CameraSortingLayerTexture, sampler_CameraSortingLayerTexture, i.screenUV + off * i.perU * i.color.a).rgb;
                return half4(c, mask);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
