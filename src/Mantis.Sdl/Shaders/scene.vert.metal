#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Camera
{
    float4x4 viewProjection;
};

struct main0_out
{
    float4 litColor [[user(locn0)]];
    float2 texCoord [[user(locn1)]];
    float4 gl_Position [[position]];
};

struct main0_in
{
    float3 position [[attribute(0)]];
    float3 normal [[attribute(1)]];
    float4 color [[attribute(2)]];
    float2 uv [[attribute(3)]];
    float4 model_0 [[attribute(4)]];
    float4 model_1 [[attribute(5)]];
    float4 model_2 [[attribute(6)]];
    float4 model_3 [[attribute(7)]];
    float4 tint [[attribute(8)]];
};

vertex main0_out main0(main0_in in [[stage_in]], constant Camera& _19 [[buffer(0)]])
{
    main0_out out = {};
    float4x4 model = {};
    model[0] = in.model_0;
    model[1] = in.model_1;
    model[2] = in.model_2;
    model[3] = in.model_3;
    out.gl_Position = (_19.viewProjection * model) * float4(in.position, 1.0);
    float light = 1.0;
    if (any(in.normal != float3(0.0)))
    {
        float3 n = fast::normalize(float3x3(model[0].xyz, model[1].xyz, model[2].xyz) * in.normal);
        light = 0.579999983310699462890625 + (0.4199999868869781494140625 * fast::max(dot(n, float3(-0.4267896115779876708984375, 0.853579223155975341796875, 0.298752725124359130859375)), 0.0));
    }
    out.litColor = (in.color * in.tint) * float4(float3(light), 1.0);
    out.texCoord = in.uv;
    return out;
}
