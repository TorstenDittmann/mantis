#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Camera
{
    float4x4 viewProjection;
    float4x4 lightViewProjection;
    float4 eyeTime;
    float4 sunExposure;
    float4 flash;
    float4 haze;
    float4 material;
    float4 pbrBase;
    float4 pbrEmissionNormal;
    float4 pbrFactors;
    float4 pbrRegion;
    float4 pbrTransmission;
};

struct main0_out
{
    float4 gl_Position [[position]];
};

struct main0_in
{
    float3 position [[attribute(0)]];
    float4 model_0 [[attribute(4)]];
    float4 model_1 [[attribute(5)]];
    float4 model_2 [[attribute(6)]];
    float4 model_3 [[attribute(7)]];
};

vertex main0_out main0(main0_in in [[stage_in]], constant Camera& _27 [[buffer(0)]])
{
    main0_out out = {};
    float4x4 model = {};
    model[0] = in.model_0;
    model[1] = in.model_1;
    model[2] = in.model_2;
    model[3] = in.model_3;
    float3 p = (model * float4(in.position, 1.0)).xyz;
    if (_27.material.x == 1.0)
    {
        float wave = sin(((_27.eyeTime.w * 1.85000002384185791015625) + dot(p.xz, float2(0.829999983310699462890625, 0.4699999988079071044921875))) + (p.y * 0.61000001430511474609375));
        float _68 = p.y;
        float3 _76 = p;
        float2 _78 = _76.xz + ((float2(0.085000000894069671630859375, 0.0460000000894069671630859375) * wave) * fast::clamp((_68 * 0.180000007152557373046875) + 0.1599999964237213134765625, 0.0, 1.0));
        p.x = _78.x;
        p.z = _78.y;
    }
    out.gl_Position = _27.lightViewProjection * float4(p, 1.0);
    return out;
}
