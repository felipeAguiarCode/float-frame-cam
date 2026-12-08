// Compile with fxc /nologo /T ps_2_0 /E main /Fo CameraTone.ps CameraTone.hlsl
sampler2D frame : register(s0);
float4 light : register(c0); // Exposure gain, midtones, brightness offset, contrast gain.
float4 ranges : register(c1); // Highlights, shadows, black point offset, vignette.
float2 color : register(c2); // Saturation gain and vibrance.
float3 balance : register(c3);

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    const float3 weights = float3(0.2126, 0.7152, 0.0722);
    float4 source = tex2D(frame, uv);
    float3 rgb = source.rgb / max(source.a, 0.001) * light.x;
    float luma = saturate(dot(rgb, weights));
    float highlights = saturate(luma * 2.2 - 1.2);
    float shadows = saturate(1 - luma * 1.85);
    float blacks = saturate(1 - luma * 3.8);
    float offset = light.y * (4 * luma * (1 - luma)) + light.z
        + ranges.x * highlights + ranges.y * shadows + ranges.z * blacks * blacks;
    rgb = saturate(((rgb + offset - 0.5) * light.w + 0.5) * balance);

    luma = dot(rgb, weights);
    float chroma = max(rgb.r, max(rgb.g, rgb.b)) - min(rgb.r, min(rgb.g, rgb.b));
    float saturation = max(0, color.x + color.y * (1 - chroma));
    rgb = saturate(lerp(luma, rgb, saturation));

    float2 radial = uv * 2 - 1;
    float rim = saturate((dot(radial, radial) - 0.16) * 0.85);
    return float4(rgb * (1 - ranges.w * rim) * source.a, source.a);
}
