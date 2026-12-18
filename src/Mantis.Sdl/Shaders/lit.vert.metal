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
    float4 albedo [[user(locn0)]];
    float2 coord [[user(locn1)]];
    float3 world [[user(locn2)]];
    float3 surfaceNormal [[user(locn3)]];
    float3 shadowCoord [[user(locn4)]];
    float4 camera [[user(locn5)]];
    float4 sun [[user(locn6)]];
    float4 pointSource [[user(locn7)]];
    float4 fog [[user(locn8)]];
    float4 surfaceMode [[user(locn9)]];
    float4 screenPosition [[user(locn10)]];
    float4 baseFactor [[user(locn11)]];
    float4 emissionNormal [[user(locn12)]];
    float4 metalRoughOcclusion [[user(locn13)]];
    float4 mapRegion [[user(locn14)]];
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
    out.gl_Position = _27.viewProjection * float4(p, 1.0);
    if (_27.material.x == 7.0)
    {
        out.gl_Position.z = out.gl_Position.w;
    }
    float3 n = float3(0.0, 1.0, 0.0);
    if (dot(in.normal, in.normal) > 9.9999997473787516355514526367188e-05)
    {
        float3x3 m = float3x3(model[0].xyz, model[1].xyz, model[2].xyz);
        float3 lengths = float3(dot(m[0], m[0]), dot(m[1], m[1]), dot(m[2], m[2]));
        n = fast::normalize(m * (in.normal / fast::max(lengths, float3(1.0000000116860974230803549289703e-07))));
    }
    out.world = p;
    out.surfaceNormal = n;
    out.albedo = in.color * in.tint;
    out.coord = in.uv;
    out.surfaceMode = _27.material;
    out.camera = _27.eyeTime;
    out.sun = _27.sunExposure;
    out.pointSource = _27.flash;
    out.fog = _27.haze;
    out.screenPosition = float4(out.gl_Position.xyw, _27.pbrTransmission.w);
    out.baseFactor = _27.pbrBase;
    out.emissionNormal = _27.pbrEmissionNormal;
    out.metalRoughOcclusion = _27.pbrFactors;
    out.mapRegion = _27.pbrRegion;
    out.shadowCoord = (_27.lightViewProjection * float4(p + (n * 0.02199999988079071044921875), 1.0)).xyz;
    float3 _235 = out.shadowCoord;
    float2 _240 = (_235.xy * 0.5) + float2(0.5);
    out.shadowCoord.x = _240.x;
    out.shadowCoord.y = _240.y;
    out.shadowCoord.y = 1.0 - out.shadowCoord.y;
    return out;
}
