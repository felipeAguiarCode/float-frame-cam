// Compile with fxc /nologo /T ps_2_0 /E main /Fo CameraDetail.ps CameraDetail.hlsl
sampler2D frame : register(s0);
float2 stepSize : register(c0);
float3 strength : register(c1); // Sharpness, definition, noise reduction.

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    const float3 weights = float3(0.2126, 0.7152, 0.0722);
    float2 dx = float2(stepSize.x, 0);
    float2 dy = float2(0, stepSize.y);
    float4 source = tex2D(frame, uv);
    float4 nearSum = tex2D(frame, saturate(uv + dx)) + tex2D(frame, saturate(uv - dx))
        + tex2D(frame, saturate(uv + dy)) + tex2D(frame, saturate(uv - dy));
    float4 farSum = tex2D(frame, saturate(uv + 3.5 * dx)) + tex2D(frame, saturate(uv - 3.5 * dx))
        + tex2D(frame, saturate(uv + 3.5 * dy)) + tex2D(frame, saturate(uv - 3.5 * dy));
    float3 rgb = source.rgb / max(source.a, 0.001);
    float3 near = nearSum.rgb / max(nearSum.a, 0.001);
    float3 wide = farSum.rgb / max(farSum.a, 0.001);

    float3 fine = rgb - near;
    float3 edge = abs(fine);
    float noiseMask = saturate(1 - max(edge.r, max(edge.g, edge.b)) * 6);
    float smoothing = strength.z * noiseMask;
    float detail = dot(fine, weights) * strength.x * (1 - smoothing)
        + dot(near - wide, weights) * strength.y;
    rgb = lerp(rgb, near, smoothing) + detail;
    return float4(saturate(rgb) * source.a, source.a);
}
