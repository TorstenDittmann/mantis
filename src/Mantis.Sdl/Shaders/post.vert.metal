#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Post
{
    float4 tint;
    float4 lens;
    float4 glow;
};

struct main0_out
{
    float4 colorScale [[user(locn0)]];
    float2 texCoord [[user(locn1)]];
    float4 lensParameters [[user(locn2)]];
    float4 glowParameters [[user(locn3)]];
    float4 gl_Position [[position]];
};

vertex main0_out main0(constant Post& _49 [[buffer(0)]], uint gl_VertexIndex [[vertex_id]])
{
    main0_out out = {};
    out.texCoord = float2(float(int(gl_VertexIndex) & 2), float((int(gl_VertexIndex) << 1) & 2));
    out.gl_Position = float4((out.texCoord * float2(2.0, -2.0)) + float2(-1.0, 1.0), 0.0, 1.0);
    out.colorScale = _49.tint;
    out.lensParameters = _49.lens;
    out.glowParameters = _49.glow;
    return out;
}
