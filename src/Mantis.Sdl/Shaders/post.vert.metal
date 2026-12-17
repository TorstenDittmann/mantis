#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Post
{
    float4 tint;
};

struct main0_out
{
    float3 colorScale [[user(locn0)]];
    float2 texCoord [[user(locn1)]];
    float4 gl_Position [[position]];
};

vertex main0_out main0(constant Post& _51 [[buffer(0)]], uint gl_VertexIndex [[vertex_id]])
{
    main0_out out = {};
    out.texCoord = float2(float(int(gl_VertexIndex) & 2), float((int(gl_VertexIndex) << 1) & 2));
    out.gl_Position = float4((out.texCoord * float2(2.0, -2.0)) + float2(-1.0, 1.0), 0.0, 1.0);
    out.colorScale = _51.tint.xyz;
    return out;
}
