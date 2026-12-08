// Compile with fxc /nologo /T ps_2_0 /E main /Fo ColorLut.ps ColorLut.hlsl
sampler2D frame : register(s0);
sampler2D lut : register(s1);
float4 atlas : register(c0); // Tile width, tiles per row, reciprocal width, reciprocal height.
float3 domainMin : register(c1);
float3 domainScale : register(c2);
float amount : register(c3);

float3 ReadSlice(float slice, float2 low, float2 blend)
{
    // Sample an integer slice away from the reciprocal's rounding boundary.
    float row = floor((slice + 0.5) / atlas.y);
    float column = slice - row * atlas.y;
    float2 uv = (float2(column, row) * atlas.x + low + 1.5) * atlas.zw;
    float3 a = tex2D(lut, uv).rgb;
    float3 b = tex2D(lut, uv + float2(atlas.z, 0)).rgb;
    float3 c = tex2D(lut, uv + float2(0, atlas.w)).rgb;
    float3 d = tex2D(lut, uv + atlas.zw).rgb;
    return lerp(lerp(a, b, blend.x), lerp(c, d, blend.x), blend.y);
}

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    float4 source = tex2D(frame, uv);
    float3 rgb = source.rgb / max(source.a, 0.001);
    float last = atlas.x - 3;
    float3 coordinate = saturate((rgb - domainMin) * domainScale) * last;
    float3 low = floor(coordinate);
    float3 blend = coordinate - low;
    float3 lutLow = ReadSlice(low.z, low.xy, blend.xy);
    float3 lutHigh = ReadSlice(min(last, low.z + 1), low.xy, blend.xy);
    return float4(lerp(rgb, lerp(lutLow, lutHigh, blend.z), amount) * source.a, source.a);
}
