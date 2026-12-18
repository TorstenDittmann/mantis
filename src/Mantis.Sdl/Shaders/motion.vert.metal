#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Motion
{
    float4x4 viewProjection;
    float4x4 previousViewProjection;
    float4 jitterTime;
    float4 material;
    float4 pbrBase;
    float4 pbrRegion;
};

struct main0_out
{
    float4 currentClip [[user(locn4)]];
    float4 previousClip [[user(locn5)]];
    float4 gl_Position [[position]];
};

struct main0_in
{
    float3 position [[attribute(0)]];
    float4 model_0 [[attribute(4)]];
    float4 model_1 [[attribute(5)]];
    float4 model_2 [[attribute(6)]];
    float4 model_3 [[attribute(7)]];
    float3 previousPosition [[attribute(9)]];
    float4 previousModel_0 [[attribute(10)]];
    float4 previousModel_1 [[attribute(11)]];
    float4 previousModel_2 [[attribute(12)]];
    float4 previousModel_3 [[attribute(13)]];
};

static inline __attribute__((always_inline))
float3 sway(thread float3& p, thread const float& time)
{
    float wave = sin(((time * 1.85000002384185791015625) + dot(p.xz, float2(0.829999983310699462890625, 0.4699999988079071044921875))) + (p.y * 0.61000001430511474609375));
    float _41 = p.y;
    float3 _50 = p;
    float2 _52 = _50.xz + ((float2(0.085000000894069671630859375, 0.0460000000894069671630859375) * wave) * fast::clamp((_41 * 0.180000007152557373046875) + 0.1599999964237213134765625, 0.0, 1.0));
    p.x = _52.x;
    p.z = _52.y;
    return p;
}

vertex main0_out main0(main0_in in [[stage_in]], constant Motion& _90 [[buffer(0)]])
{
    main0_out out = {};
    float4x4 model = {};
    float4x4 previousModel = {};
    model[0] = in.model_0;
    model[1] = in.model_1;
    model[2] = in.model_2;
    model[3] = in.model_3;
    previousModel[0] = in.previousModel_0;
    previousModel[1] = in.previousModel_1;
    previousModel[2] = in.previousModel_2;
    previousModel[3] = in.previousModel_3;
    float3 p = (model * float4(in.position, 1.0)).xyz;
    float3 q = (previousModel * float4(in.previousPosition, 1.0)).xyz;
    if (_90.material.x == 1.0)
    {
        float3 param = p;
        float param_1 = _90.jitterTime.z;
        float3 _106 = sway(param, param_1);
        p = _106;
        float3 param_2 = q;
        float param_3 = _90.jitterTime.w;
        float3 _113 = sway(param_2, param_3);
        q = _113;
    }
    out.currentClip = _90.viewProjection * float4(p, 1.0);
    out.previousClip = _90.previousViewProjection * float4(q, 1.0);
    if (_90.material.x == 7.0)
    {
        out.currentClip.z = out.currentClip.w;
        out.previousClip.z = out.previousClip.w;
    }
    out.gl_Position = out.currentClip;
    float4 _163 = out.gl_Position;
    float2 _165 = _163.xy + (_90.jitterTime.xy * out.currentClip.w);
    out.gl_Position.x = _165.x;
    out.gl_Position.y = _165.y;
    return out;
}
