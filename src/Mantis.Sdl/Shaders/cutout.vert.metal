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
    float4 coord [[user(locn1)]];
    float4 baseFactor [[user(locn11)]];
    float4 mapRegion [[user(locn14)]];
    float4 gl_Position [[position]];
};

struct main0_in
{
    float3 position [[attribute(0)]];
    float4 color [[attribute(2)]];
    float2 uv [[attribute(3)]];
    float4 model_0 [[attribute(4)]];
    float4 model_1 [[attribute(5)]];
    float4 model_2 [[attribute(6)]];
    float4 model_3 [[attribute(7)]];
    float4 tint [[attribute(8)]];
    float2 uv1 [[attribute(9)]];
};

vertex main0_out main0(main0_in in [[stage_in]], constant Camera& _30 [[buffer(0)]])
{
    main0_out out = {};
    float4x4 model = {};
    model[0] = in.model_0;
    model[1] = in.model_1;
    model[2] = in.model_2;
    model[3] = in.model_3;
    float3 p = (model * float4(in.position, 1.0)).xyz;
    bool shaded = (int(_30.pbrRegion.w) & 32) != 0;
    float4 _47;
    if (shaded)
    {
        _47 = in.color;
    }
    else
    {
        _47 = in.color * in.tint;
    }
    out.albedo = _47;
    out.coord = float4(in.uv, in.uv1);
    out.baseFactor = _30.pbrBase;
    out.mapRegion = _30.pbrRegion;
    float orientation = determinant(float3x3(model[0].xyz, model[1].xyz, model[2].xyz));
    if (orientation < 0.0)
    {
        out.mapRegion.w += 8.0;
    }
    out.mapRegion.w += ((64.0 * _30.material.w) + (1024.0 * _30.material.z));
    out.gl_Position = _30.lightViewProjection * float4(p, 1.0);
    return out;
}
