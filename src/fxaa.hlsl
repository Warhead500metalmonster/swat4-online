// FXAA: yalnizca keskin kenarlari yumusatir. c0.xy = 1/en, 1/boy
sampler2D s : register(s0);
float4 t : register(c0);
static const float3 L = float3(0.299, 0.587, 0.114);
float4 main(float2 u : TEXCOORD0) : COLOR
{
    float3 m = tex2D(s, u).rgb;
    float a = dot(tex2D(s, u + float2(-1, -1) * t.xy).rgb, L), b = dot(tex2D(s, u + float2(1, -1) * t.xy).rgb, L);
    float c = dot(tex2D(s, u + float2(-1, 1) * t.xy).rgb, L), d = dot(tex2D(s, u + float2(1, 1) * t.xy).rgb, L), o = dot(m, L);
    float en = min(o, min(min(a, b), min(c, d))), cok = max(o, max(max(a, b), max(c, d)));
    float2 y = float2((c + d) - (a + b), (a + c) - (b + d));
    float k = max((a + b + c + d) * 0.03125, 0.0078125);
    y = clamp(y / (min(abs(y.x), abs(y.y)) + k), -8, 8) * t.xy;
    float3 A = 0.5 * (tex2D(s, u - y / 6).rgb + tex2D(s, u + y / 6).rgb);
    float3 B = A * 0.5 + 0.25 * (tex2D(s, u - y * 0.5).rgb + tex2D(s, u + y * 0.5).rgb);
    float l = dot(B, L);
    float3 r = (l < en || l > cok) ? A : B;
    return float4(cok - en < max(0.04, cok * 0.125) ? m : r, 1);
}