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
    float4 glow [[user(locn3), flat]];
};

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select(pow((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], texture2d<float> bloomColor [[texture(1)]], sampler sceneColorSmplr [[sampler(0)]], sampler bloomColorSmplr [[sampler(1)]])
{
    main0_out out = {};
    int2 size = int2(sceneColor.get_width(), sceneColor.get_height());
    int2 position = min(int2(in.texCoord * float2(size)), (size - int2(1)));
    int block = max(int(in.lens.x), 1);
    int2 source = min((((position / int2(block)) * int2(block)) + int2(block / 2)), (size - int2(1)));
    float4 original = sceneColor.read(uint2(source), 0);
    float3 rgb;
    if (in.colorScale.w > 0.0)
    {
        float3 x = fast::max(original.xyz, float3(0.0)) * in.colorScale.w;
        if (in.glow.x > 0.0)
        {
            x += (bloomColor.sample(bloomColorSmplr, ((float2(source) + float2(0.5)) / float2(size))).xyz * in.glow.x);
        }
        float3 mapped = fast::clamp((x * ((x * 2.5099999904632568359375) + float3(0.02999999932944774627685546875))) / ((x * ((x * 2.4300000667572021484375) + float3(0.589999973773956298828125))) + float3(0.14000000059604644775390625)), float3(0.0), float3(1.0));
        float3 param = mapped * in.colorScale.xyz;
        float3 _194 = linearToSrgb(param);
        rgb = _194;
    }
    else
    {
        rgb = original.xyz * in.colorScale.xyz;
    }
    if (((position.y / block) & 1) == 1)
    {
        rgb *= (1.0 - in.lens.y);
    }
    float2 offset = ((float2(position) + float2(0.5)) / float2(size)) - float2(0.5);
    rgb *= (1.0 - (in.lens.z * fast::min(2.0 * dot(offset, offset), 1.0)));
    float3 _244;
    if (in.lens.w > 0.0)
    {
        float3 param_1 = rgb;
        float3 _249 = srgbToLinear(param_1);
        _244 = _249;
    }
    else
    {
        _244 = rgb;
    }
    out.pixel = float4(_244, original.w);
    return out;
}
