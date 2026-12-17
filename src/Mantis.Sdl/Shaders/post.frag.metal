#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_out
{
    float4 pixel [[color(0)]];
};

struct main0_in
{
    float3 colorScale [[user(locn0), flat]];
    float2 texCoord [[user(locn1)]];
};

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], sampler sceneColorSmplr [[sampler(0)]])
{
    main0_out out = {};
    float4 original = sceneColor.sample(sceneColorSmplr, in.texCoord);
    out.pixel = float4(original.xyz * in.colorScale, original.w);
    return out;
}
