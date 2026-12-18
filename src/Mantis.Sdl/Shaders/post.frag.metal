#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_out
{
    float4 pixel [[color(0)]];
};

struct main0_in
{
    float4 colorScale [[user(locn0), flat]];
    float2 texCoord [[user(locn1)]];
    float4 lens [[user(locn2), flat]];
};

static inline __attribute__((always_inline))
float4 mantisTexel(thread const int2& p, texture2d<float> sceneColor, sampler sceneColorSmplr)
{
    return sceneColor.read(uint2(p), 0);
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float3 mantisGrade(thread const float3& original, thread float4& colorScale)
{
    if (colorScale.w > 0.0)
    {
        float3 x = fast::max(original, float3(0.0)) * colorScale.w;
        float3 mapped = fast::clamp((x * ((x * 2.5099999904632568359375) + float3(0.02999999932944774627685546875))) / ((x * ((x * 2.4300000667572021484375) + float3(0.589999973773956298828125))) + float3(0.14000000059604644775390625)), float3(0.0), float3(1.0));
        float3 param = mapped * colorScale.xyz;
        float3 _133 = linearToSrgb(param);
        return _133;
    }
    return original * colorScale.xyz;
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select(pow((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], sampler sceneColorSmplr [[sampler(0)]])
{
    main0_out out = {};
    int2 size = int2(sceneColor.get_width(), sceneColor.get_height());
    int2 position = min(int2(in.texCoord * float2(size)), (size - int2(1)));
    float _166;
    if (in.lens.x < 0.0)
    {
        _166 = fast::max(float(size.y) / (-in.lens.x), 1.0);
    }
    else
    {
        _166 = fast::max(in.lens.x, 1.0);
    }
    float blockSize = _166;
    float2 block = floor((float2(position) + float2(0.5)) / float2(blockSize));
    int2 source = min(int2((block + float2(0.5)) * blockSize), (size - int2(1)));
    int2 param = source;
    float4 original = mantisTexel(param, sceneColor, sceneColorSmplr);
    float3 param_1 = original.xyz;
    float3 rgb = mantisGrade(param_1, in.colorScale);
    if ((int(block.y) & 1) == 1)
    {
        rgb *= (1.0 - in.lens.y);
    }
    float2 offset = ((float2(position) + float2(0.5)) / float2(size)) - float2(0.5);
    rgb *= (1.0 - (in.lens.z * fast::min(2.0 * dot(offset, offset), 1.0)));
    float3 _256;
    if (in.lens.w > 0.0)
    {
        float3 param_2 = rgb;
        float3 _261 = srgbToLinear(param_2);
        _256 = _261;
    }
    else
    {
        _256 = rgb;
    }
    out.pixel = float4(_256, original.w);
    return out;
}
