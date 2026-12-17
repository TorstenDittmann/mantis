#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_out
{
    float4 pixel [[color(0)]];
};

struct main0_in
{
    float4 litColor [[user(locn0)]];
    float2 texCoord [[user(locn1)]];
};

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> atlas [[texture(0)]], sampler atlasSmplr [[sampler(0)]])
{
    main0_out out = {};
    out.pixel = atlas.sample(atlasSmplr, in.texCoord) * in.litColor;
    if (out.pixel.w < 0.00999999977648258209228515625)
    {
        discard_fragment();
    }
    return out;
}
