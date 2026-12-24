#ifndef RATMS_NUBES
#define RATMS_NUBES
// 1.0 — SOMBRAS DE NUBES: lo pone SkyLife una vez por fotograma para todos los materiales.
//   _RatmsNubes = (desplazamiento en unidades, fuerza 0..1, claros de sol 0..1, escala)
float4 _RatmsNubes;
half3 Nube(float2 ws)
{
    if (_RatmsNubes.y <= 0.001) return half3(1, 1, 1);
    float x = (ws.x + ws.y * 0.45 - _RatmsNubes.x) * _RatmsNubes.w;
    float s = sin(x) + 0.55 * sin(x * 1.73 + 1.1) + 0.12 * sin(ws.y * 1.6 + x * 5.0);
    half sombra = smoothstep(0.35, 0.95, s) * _RatmsNubes.y;
    half claro = smoothstep(0.7, 1.35, -s) * _RatmsNubes.z;
    return lerp(half3(1, 1, 1), half3(0.40, 0.46, 0.64), sombra) + half3(0.16, 0.13, 0.05) * claro;
}
#endif
