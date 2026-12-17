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
};

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((powr(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], sampler sceneColorSmplr [[sampler(0)]])
{
    main0_out out = {};
    float4 original = sceneColor.sample(sceneColorSmplr, in.texCoord);
    if (in.colorScale.w > 0.0)
    {
        float3 x = fast::max(original.xyz, float3(0.0)) * in.colorScale.w;
        float3 mapped = fast::clamp((x * ((x * 2.5099999904632568359375) + float3(0.02999999932944774627685546875))) / ((x * ((x * 2.4300000667572021484375) + float3(0.589999973773956298828125))) + float3(0.14000000059604644775390625)), float3(0.0), float3(1.0));
        float3 param = mapped * in.colorScale.xyz;
        float3 _102 = linearToSrgb(param);
        out.pixel = float4(_102, original.w);
    }
    else
    {
        out.pixel = float4(original.xyz * in.colorScale.xyz, original.w);
    }
    return out;
}
