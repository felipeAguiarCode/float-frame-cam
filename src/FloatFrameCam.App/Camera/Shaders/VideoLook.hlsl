// Compile with fxc /nologo /T ps_2_0 /E main /Fo VideoLook.ps VideoLook.hlsl
sampler2D frame : register(s0);
float3 amounts : register(c0); // Filter blend, fisheye, vignette.
float2 aspect : register(c1);
float4 red : register(c2);
float4 green : register(c3);
float4 blue : register(c4);

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    float2 centered = uv * 2 - 1;
    float2 radial = centered * aspect;
    float warp = 1 - amounts.y / (1 + 2.5 * dot(radial, radial));
    float4 source = tex2D(frame, 0.5 + (uv - 0.5) * warp);
    float3 rgb = source.rgb / max(source.a, 0.001);
    float4 tone = float4(rgb, 1);
    float3 filtered = float3(dot(tone, red), dot(tone, green), dot(tone, blue));
    float vignette = 1 - amounts.z * saturate((dot(centered, centered) - 0.20) * 0.65);
    rgb = lerp(rgb, saturate(filtered * vignette), amounts.x);
    return float4(rgb * source.a, source.a);
}
