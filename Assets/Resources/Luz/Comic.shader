// 1.0 — GOLPE DE CÓMIC: tinta de las viñetas (ver ComicPen). Un solo pincel con varios modos:
//   0 tal cual · 1 tres tintas (negro, hueso y rojo) · 2 gris menos la sangre · 3 silueta lisa (y letras) · 4 alma en pena
// _C0.._C3: hasta cuatro bordes (a, b, c): solo se pinta donde a·x + b·y + c > 0 (viñetas torcidas)
Shader "Ratms/Comic"
{
    Properties { _MainTex("Dibujo", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Mode;
            float4 _C0, _C1, _C2, _C3;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            V Vert(A v) { V o; o.p = UnityObjectToClipPos(v.p); o.c = v.c; o.uv = v.uv; o.at = v.p.xy; return o; }
            float3 ToGamma(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return LinearToGammaSpace(c);
                #endif
            }
            float3 FromGamma(float3 c)
            {
                #ifdef UNITY_COLORSPACE_GAMMA
                return c;
                #else
                return GammaToLinearSpace(c);
                #endif
            }
            fixed4 Frag(V i) : SV_Target
            {
                float3 q = float3(i.at, 1);
                clip(min(min(dot(_C0.xyz, q), dot(_C1.xyz, q)), min(dot(_C2.xyz, q), dot(_C3.xyz, q))));
                float4 t = tex2D(_MainTex, i.uv);
                float a = t.a * i.c.a;
                if (_Mode > 2.5 && _Mode < 3.5) return fixed4(FromGamma(i.c.rgb), a);
                float3 c = ToGamma(t.rgb) * i.c.rgb;
                float l = dot(c, float3(0.3, 0.59, 0.11));
                if (_Mode > 0.5 && _Mode < 1.5)
                {
                    float2 k = floor(i.at / 1.5);
                    float par = fmod(abs(k.x + k.y), 2);
                    bool rojo = c.r > 0.41 && c.r > c.g * 2.1;
                    c = rojo ? float3(0.847, 0.157, 0.133) : (l > 0.5 || (l > 0.29 && par > 0.5)) ? float3(0.965, 0.925, 0.84) : float3(0.078, 0.059, 0.07);
                }
                else if (_Mode > 1.5 && _Mode < 2.5) { if (!(c.r > 0.42 && c.r > c.g * 2.2)) c = l * 0.72 * float3(1.06, 1, 0.92); }
                else if (_Mode > 3.5) c = float3(0.235, 0.39, 0.53) + l * float3(0.62, 0.58, 0.47);
                return fixed4(FromGamma(saturate(c)), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
