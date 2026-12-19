#pragma clang diagnostic ignored "-Wmissing-prototypes"
#pragma clang diagnostic ignored "-Wmissing-braces"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

template<typename T, size_t Num>
struct spvUnsafeArray
{
    T elements[Num ? Num : 1];

    thread T& operator [] (size_t pos) thread
    {
        return elements[pos];
    }
    constexpr const thread T& operator [] (size_t pos) const thread
    {
        return elements[pos];
    }

    device T& operator [] (size_t pos) device
    {
        return elements[pos];
    }
    constexpr const device T& operator [] (size_t pos) const device
    {
        return elements[pos];
    }

    constexpr const constant T& operator [] (size_t pos) const constant
    {
        return elements[pos];
    }

    threadgroup T& operator [] (size_t pos) threadgroup
    {
        return elements[pos];
    }
    constexpr const threadgroup T& operator [] (size_t pos) const threadgroup
    {
        return elements[pos];
    }
};

struct Post
{
    float4 tint;
    float4 lens;
    float4 glow;
    float4 grade[4];
};

struct main0_out
{
    float4 colorScale [[user(locn0)]];
    float2 texCoord [[user(locn1)]];
    float4 lensParameters [[user(locn2)]];
    float4 glowParameters [[user(locn3)]];
    float4 gradeParameters_0 [[user(locn4)]];
    float4 gradeParameters_1 [[user(locn5)]];
    float4 gradeParameters_2 [[user(locn6)]];
    float4 gradeParameters_3 [[user(locn7)]];
    float4 gl_Position [[position]];
};

vertex main0_out main0(constant Post& _51 [[buffer(0)]], uint gl_VertexIndex [[vertex_id]])
{
    main0_out out = {};
    spvUnsafeArray<float4, 4> gradeParameters = {};
    out.texCoord = float2(float(int(gl_VertexIndex) & 2), float((int(gl_VertexIndex) << 1) & 2));
    out.gl_Position = float4((out.texCoord * float2(2.0, -2.0)) + float2(-1.0, 1.0), 0.0, 1.0);
    out.colorScale = _51.tint;
    out.lensParameters = _51.lens;
    out.glowParameters = _51.glow;
    for (int i = 0; i < 4; i++)
    {
        gradeParameters[i] = _51.grade[i];
    }
    out.gradeParameters_0 = gradeParameters[0];
    out.gradeParameters_1 = gradeParameters[1];
    out.gradeParameters_2 = gradeParameters[2];
    out.gradeParameters_3 = gradeParameters[3];
    return out;
}
