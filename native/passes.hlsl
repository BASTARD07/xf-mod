// The game hands over a finished picture. DLSS wants those the way a screen shows them, so convert before and after; sharpen on the way out.
Texture2D<float4> src : register(t0); RWTexture2D<float4> dst : register(u0);
cbuffer C : register(b0) { float sharp; float3 pad; }
float3 Enc(float3 c) { c = saturate(c); return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1 / 2.4) - 0.055; }
float3 Dec(float3 c) { c = saturate(c); return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4); }
[numthreads(8, 8, 1)] void Before(uint3 p : SV_DispatchThreadID) { dst[p.xy] = float4(Enc(src[p.xy].rgb), 1); }
float3 Out(uint2 p)
{
    float3 e = src[p].rgb;
    if (sharp > 0)
    {   // contrast limited: never brighter or darker than the pixels around it can carry
        int2 size; src.GetDimensions(size.x, size.y); int2 q = p, m = size - 1;
        float3 b = src[max(q - int2(0, 1), 0)].rgb, d = src[max(q - int2(1, 0), 0)].rgb, f = src[min(q + int2(1, 0), m)].rgb, h = src[min(q + int2(0, 1), m)].rgb;
        float3 lo = min(min(b, d), min(f, h)), hi = max(max(b, d), max(f, h));
        float3 a = min(lo, e) / max(4 * hi, 1e-4), z = (1 - max(hi, e)) / min(4 * lo - 4, -1e-4); float3 l = max(-a, z);
        float lobe = max(-0.1875, min(max(l.r, max(l.g, l.b)), 0)) * sharp;
        e = (lobe * (b + d + f + h) + e) / (4 * lobe + 1);
    }
    return e;
}
[numthreads(8, 8, 1)] void After(uint3 p : SV_DispatchThreadID) { dst[p.xy] = float4(Dec(Out(p.xy)), 1); }
// The same picture the way the screen gets it, before the game puts its display on top: for frame generation.
[numthreads(8, 8, 1)] void Bare(uint3 p : SV_DispatchThreadID) { dst[p.xy] = float4(saturate(Out(p.xy)), 1); }
