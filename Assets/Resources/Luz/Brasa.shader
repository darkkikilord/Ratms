// 0.99.5 — TIERRA AL ROJO en el borde de los cráteres. El alfa del dibujo es lo caliente
// que está cada píxel y el alfa del sprite, el calor que queda: del blanco al rojo oscuro.
Shader "Ratms/Brasa"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Color("Tinte", Color) = (1,1,1,1)
        _Boost("Brillo", Range(0,8)) = 2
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
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 ws : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Boost;
            CBUFFER_END

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.ws = TransformObjectToWorld(v.positionOS).xy;
                o.color = v.color * _Color * unity_SpriteColor;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a;
                if (t <= 0.0) discard;
                // Cada píxel se enfría a su ritmo y palpita un poco, como un ascua
                float2 p = floor(i.ws * 32.0);
                half r = frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
                half h = saturate(t * 0.55 + i.color.a * 1.35 - 0.9 - r * 0.22 + 0.05 * sin(_Time.y * 5.0 + r * 40.0));
                if (h <= 0.02) discard;
                half3 c = lerp(half3(0.30, 0.02, 0.0), half3(1.0, 0.20, 0.02), saturate(h * 2.2));
                c = lerp(c, half3(1.0, 0.62, 0.12), saturate(h * 2.2 - 0.8));
                c = lerp(c, half3(1.0, 0.95, 0.65), saturate(h * 2.6 - 1.7));
                return half4(c * lerp(0.8, _Boost, h), saturate(h * 5.0));
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
