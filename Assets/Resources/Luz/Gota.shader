// 0.99.7 — Una gota en el "campo" de LiquidSpray: una mancha blanda que se SUMA a las demás.
// Donde se juntan muchas sale un chorro continuo (lo pinta Luz/Chorro).
//   R = cantidad · G = espuma (negativo = agua sucia) · BA = velocidad
Shader "Ratms/Gota"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Blend One One
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 _Rect;
            float _Flip;   // -1 donde las texturas empiezan por arriba (la macro de Unity no existe sin sus includes)
            struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float4 d : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float4 d : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                float2 c = (v.p.xy - _Rect.xy) / _Rect.zw * 2 - 1;
                c.y *= _Flip;
                o.cs = float4(c, 0.5, 1); o.uv = v.uv; o.d = v.d;
                return o;
            }
            float4 Frag(V i) : SV_Target
            {
                // Lágrima: con velocidad, la cola se afila (delante es +x)
                float tear = saturate(length(i.d.zw) * 0.14 - 0.15);
                float2 q = float2(i.uv.x, i.uv.y / lerp(1, lerp(0.22, 1, smoothstep(-1, 0.45, i.uv.x)), tear));
                float k = saturate(1 - dot(q, q));
                k *= k;
                return float4(1, i.d.y, i.d.zw) * (k * i.d.x);
            }
            ENDHLSL
        }
    }
}
