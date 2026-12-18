#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

// Returns the determinant of a 2x2 matrix.
static inline __attribute__((always_inline))
float spvDet2x2(float a1, float a2, float b1, float b2)
{
    return a1 * b2 - b1 * a2;
}

// Returns the inverse of a matrix, by using the algorithm of calculating the classical
// adjoint and dividing by the determinant. The contents of the matrix are changed.
static inline __attribute__((always_inline))
float3x3 spvInverse3x3(float3x3 m)
{
    float3x3 adj;	// The adjoint matrix (inverse after dividing by determinant)

    // Create the transpose of the cofactors, as the classical adjoint of the matrix.
    adj[0][0] =  spvDet2x2(m[1][1], m[1][2], m[2][1], m[2][2]);
    adj[0][1] = -spvDet2x2(m[0][1], m[0][2], m[2][1], m[2][2]);
    adj[0][2] =  spvDet2x2(m[0][1], m[0][2], m[1][1], m[1][2]);

    adj[1][0] = -spvDet2x2(m[1][0], m[1][2], m[2][0], m[2][2]);
    adj[1][1] =  spvDet2x2(m[0][0], m[0][2], m[2][0], m[2][2]);
    adj[1][2] = -spvDet2x2(m[0][0], m[0][2], m[1][0], m[1][2]);

    adj[2][0] =  spvDet2x2(m[1][0], m[1][1], m[2][0], m[2][1]);
    adj[2][1] = -spvDet2x2(m[0][0], m[0][1], m[2][0], m[2][1]);
    adj[2][2] =  spvDet2x2(m[0][0], m[0][1], m[1][0], m[1][1]);

    // Calculate the determinant as a combination of the cofactors of the first row.
    float det = (adj[0][0] * m[0][0]) + (adj[0][1] * m[1][0]) + (adj[0][2] * m[2][0]);

    // Divide the classical adjoint matrix by the determinant.
    // If determinant is zero, matrix is not invertable, so leave it unchanged.
    return (det != 0.0f) ? (adj * (1.0f / det)) : m;
}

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
    out.gl_Position = _30.viewProjection * float4(p, 1.0);
    float3 n = float3(0.0, 1.0, 0.0);
    bool _135 = orientation != 0.0;
    bool _144;
    if (_135)
    {
        _144 = dot(in.normal, in.normal) > 9.9999997473787516355514526367188e-05;
    }
    else
    {
        _144 = _135;
    }
    if (_144)
    {
        n = fast::normalize(transpose(spvInverse3x3(float3x3(model[0].xyz, model[1].xyz, model[2].xyz))) * in.normal);
    }
    out.world = p;
    out.surfaceNormal = n;
    out.surfaceMode = float4(_30.material.xy, _30.pbrTransmission.yz);
    out.camera = _30.eyeTime;
    out.sun = _30.sunExposure;
    float4 _188;
    if (shaded)
    {
        _188 = in.tint;
    }
    else
    {
        _188 = _30.flash;
    }
    out.pointSource = _188;
    out.fog = _30.haze;
    out.screenPosition = float4(out.gl_Position.xyw, _30.pbrTransmission.w);
    out.emissionNormal = _30.pbrEmissionNormal;
    out.metalRoughOcclusion = _30.pbrFactors;
    out.metalRoughOcclusion.w = _30.pbrTransmission.x;
    if (dot(n, _30.sunExposure.xyz) < 0.0)
    {
        n = -n;
    }
    out.shadowCoord = (_30.lightViewProjection * float4(p + (n * 0.02199999988079071044921875), 1.0)).xyz;
    float3 _248 = out.shadowCoord;
    float2 _253 = (_248.xy * 0.5) + float2(0.5);
    out.shadowCoord.x = _253.x;
    out.shadowCoord.y = _253.y;
    out.shadowCoord.y = 1.0 - out.shadowCoord.y;
    return out;
}
