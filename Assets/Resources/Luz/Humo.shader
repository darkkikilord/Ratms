// 0.99.5 — HUMO Y FUEGO de píxeles. El dibujo solo guarda la DENSIDAD (alfa). Aquí:
//   · se cuadricula al tamaño de los píxeles del terreno (32 por unidad), aunque la
//     nube crezca o gire;
//   · al apagarse (alfa de la partícula) se deshace a trozos en vez de transparentarse;
//   · la parte de arriba es más clara: tiene volumen;
//   · _Fire = 0 recibe luz (humo, polvo, bruma de sangre) y _Fire = 1 brilla solo.
Shader "Ratms/Humo"
{
    Properties
    {
        _MainTex("Dibujo", 2D) = "white" {}
        _Color("Tinte", Color) = (1,1,1,1)
        _Floor("Luz minima", Range(0,1)) = 0.1
        _Fire("Fuego (0 = humo, 1 = brilla solo)", Range(0,1)) = 0
        _Boost("Brillo del fuego", Range(0,8)) = 2.2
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
                half _Fire;
                half _Boost;
            CBUFFER_END

            #if USE_SHAPE_LIGHT_TYPE_0
            SHAPE_LIGHT(0)
            #endif

            half3 Light(float2 uv)
            {
                #if USE_SHAPE_LIGHT_TYPE_0
                return SAMPLE_TEXTURE2D(_ShapeLightTexture0, sampler_ShapeLightTexture0, uv).rgb;
                #else
                return half3(1, 1, 1);
                #endif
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

            half4 Frag(Varyings i) : SV_Target
            {
                // De metros del mundo a UV (vale con el dibujo girado y a cualquier tamaño)
                float2 ws = i.positionWS.xy, wx = ddx(ws), wy = ddy(ws), ux = ddx(i.uv), uy = ddy(i.uv);
                float det = wx.x * wy.y - wy.x * wx.y;
                det = abs(det) < 1e-12 ? 1e-12 : det;
                // Cada píxel de humo mide lo mismo que uno del terreno, mida lo que mida la nube
                float2 off = (floor(ws * 32.0) + 0.5) / 32.0 - ws;
                float2 sc = float2(off.x * wy.y - off.y * wy.x, off.y * wx.x - off.x * wx.y) / det;
                float2 uv = i.uv + ux * sc.x + uy * sc.y;
                // Un poco más arriba en el MUNDO: si ahí hay menos humo, esto es la parte de arriba
                float2 su = float2(-0.10 * wy.x, 0.10 * wx.x) / det;
                half d = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a;
                half up = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv + ux * su.x + uy * su.y, 0).a;

                // El alfa no la hace transparente: la DESHACE a trozos
                half k = saturate(i.color.a);
                half th = lerp(0.88, 0.10, sqrt(k));
                if (d < th) discard;
                half body = saturate((d - th) / max(0.05, 1.0 - th));
                half a = lerp(0.45, 0.96, saturate(k * 1.25)) * (d < th + 0.07 ? 0.6 : 1.0);

                half shade = floor(saturate(0.5 + (d - up) * 1.7) * 5.0) / 5.0;
                half3 humo = i.color.rgb * lerp(0.62, 1.28, shade) * max(Light(i.lightUV), _Floor);
                half heat = floor(saturate(body * 1.35 * lerp(0.5, 1.0, k)) * 5.0) / 5.0;
                half3 fuego = i.color.rgb * lerp(0.40, _Boost, heat) + half3(0.9, 0.62, 0.25) * heat * heat * heat * i.color.g;
                return half4(lerp(humo, fuego, _Fire), lerp(a, saturate(a * 1.3), _Fire));
            }
            ENDHLSL
        }
    }
    Fallback "Sprites/Default"
}
