// 0.99.2 — Sprite que RECIBE LUZ (URP 2D). Como Sprite-Lit-Default, pero con:
//   _Floor : luz mínima (las ratas nunca se quedan negras: hay que poder verlas)
//   _Rim   : filo de luz en los bordes que miran a la luz, SIN mapas de normales:
//            el borde sale del alfa del dibujo y el lado iluminado, de comparar la
//            luz un poco por fuera y un poco por dentro. Solo para sprites sin girar
//            (el terreno), porque da por hecho que la U del dibujo es la X del mundo.
Shader "Ratms/Iluminado"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Color("Tinte", Color) = (1,1,1,1)
        _Floor("Luz minima", Range(0,1)) = 0
        _Rim("Filo de luz", Range(0,3)) = 0
        _RimPx("Grosor del filo (pixeles)", Float) = 2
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
                UNITY_SKINNED_VERTEX_INPUTS
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
                float2 lightUV    : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/LightingUtility.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Floor;
                half _Rim;
                half _RimPx;
            CBUFFER_END

            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif

            #include "Nubes.hlsl"
            half3 Light(float2 uv)
            {
                #if USE_SHAPE_LIGHT_TYPE_0
                return SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, uv).rgb;
                #else
                return half3(1, 1, 1);
                #endif
            }
            half3 LightAt(float2 ws)
            {
                float4 cs = TransformWorldToHClip(float3(ws, 0));
                return Light(ComputeScreenPos(cs / cs.w).xy);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                UNITY_SKINNED_VERTEX_COMPUTE(v);
                SetUpSpriteInstanceProperties();
                v.positionOS = UnityFlipSprite(v.positionOS, unity_SpriteProps.xy);
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                o.lightUV = ComputeScreenPos(o.positionCS / o.positionCS.w).xy;
                o.color = v.color * _Color * unity_SpriteColor;
                return o;
            }

            half Solid(float2 uv) { return step(0.5, SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a); }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 c = i.color * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (c.a <= 0.0) discard;
                half3 l = Light(i.lightUV);

                UNITY_BRANCH
                if (_Rim > 0.0)
                {
                    float w, h;
                    _MainTex.GetDimensions(w, h);
                    float2 px = _RimPx / float2(w, h);
                    // Apunta hacia donde NO hay material
                    float2 n = float2(Solid(i.uv - float2(px.x, 0)) - Solid(i.uv + float2(px.x, 0)),
                                      Solid(i.uv - float2(0, px.y)) - Solid(i.uv + float2(0, px.y)));
                    UNITY_BRANCH
                    if (dot(n, n) > 0.0)
                    {
                        n = normalize(n);
                        half3 fuera = LightAt(i.positionWS.xy + n * 0.6), dentro = LightAt(i.positionWS.xy - n * 0.6);
                        l += (max(0, fuera - dentro) * 1.8 + fuera * 0.10 * saturate(n.y)) * _Rim;
                    }
                }
                // 0.99.3: SANGRE HÚMEDA. En el terreno, lo rojo oscuro (las manchas) brilla
                // un poco donde le da la luz, a motitas, como si estuviera mojado.
                UNITY_BRANCH
                if (_Rim > 0.0 && c.r > 0.06 && c.g < c.r * 0.16 && c.b < c.r * 0.20)
                {
                    float2 g = floor(i.positionWS.xy * 32);
                    half dot1 = step(0.86, frac(sin(dot(g, float2(12.9898, 78.233))) * 43758.5453));
                    c.rgb += half3(0.42, 0.20, 0.20) * dot1 * saturate(max(l.r, max(l.g, l.b)) * 0.45);
                }
                l = max(l * Nube(i.positionWS.xy), _Floor);   // 1.0: sombras de nubes
                return half4(c.rgb * l, c.a);
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
