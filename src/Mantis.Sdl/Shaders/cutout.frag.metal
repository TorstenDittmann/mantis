#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_in
{
    float4 albedo [[user(locn0)]];
    float4 coord [[user(locn1)]];
    float4 baseFactor [[user(locn11), flat]];
    float4 mapRegion [[user(locn14), flat]];
};

static inline __attribute__((always_inline))
bool hasMap(thread const int& bit, thread float4& mapRegion)
{
    return (int(mapRegion.x) & bit) != 0;
}

static inline __attribute__((always_inline))
float2 mapUV(thread const int& bit, thread float4& mapRegion, thread float4& coord)
{
    float2 _48;
    if ((int(mapRegion.y) & bit) != 0)
    {
        _48 = coord.zw;
    }
    else
    {
        _48 = coord.xy;
    }
    return _48;
}

static inline __attribute__((always_inline))
bool backFace(thread float4& mapRegion, thread bool& gl_FrontFacing)
{
    return gl_FrontFacing == ((int(mapRegion.w) & 8) != 0);
}

static inline __attribute__((always_inline))
float4 mappedBase(thread float4& mapRegion, thread float4& coord, thread bool& gl_FrontFacing, thread float4& baseFactor, thread float4& albedo, texture2d<float> baseMap, sampler baseMapSmplr)
{
    float4 base = baseFactor * albedo;
    int param = 1;
    if (hasMap(param, mapRegion))
    {
        int param_1 = 1;
        base *= baseMap.sample(baseMapSmplr, mapUV(param_1, mapRegion, coord));
    }
    int flags = int(mapRegion.w);
    int mode = flags & 3;
    bool _106 = (flags & 4) == 0;
    bool _110;
    if (_106)
    {
        _110 = backFace(mapRegion, gl_FrontFacing);
    }
    else
    {
        _110 = _106;
    }
    if (_110)
    {
        discard_fragment();
    }
    bool _115 = mode == 1;
    bool _125;
    if (_115)
    {
        _125 = base.w < mapRegion.z;
    }
    else
    {
        _125 = _115;
    }
    if (_125)
    {
        discard_fragment();
    }
    if (mode != 2)
    {
        base.w = 1.0;
    }
    return base;
}

fragment void main0(main0_in in [[stage_in]], texture2d<float> baseMap [[texture(0)]], sampler baseMapSmplr [[sampler(0)]], bool gl_FrontFacing [[front_facing]])
{
    float4 _139 = mappedBase(in.mapRegion, in.coord, gl_FrontFacing, in.baseFactor, in.albedo, baseMap, baseMapSmplr);
}
