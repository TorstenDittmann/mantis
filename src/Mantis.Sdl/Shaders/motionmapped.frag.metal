#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_out
{
    float4 motion [[color(0)]];
};

struct main0_in
{
    float4 albedo [[user(locn0)]];
    float4 coord [[user(locn1)]];
    float4 baseFactor [[user(locn2), flat]];
    float4 mapRegion [[user(locn3), flat]];
    float4 currentClip [[user(locn4)]];
    float4 previousClip [[user(locn5)]];
};

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> baseMap [[texture(0)]], sampler baseMapSmplr [[sampler(0)]], bool gl_FrontFacing [[front_facing]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int flags = int(in.mapRegion.w);
    int mode = flags & 3;
    bool back = gl_FrontFacing == ((flags & 8) != 0);
    if (((flags & 4) == 0) && back)
    {
        discard_fragment();
    }
    if (mode == 1)
    {
        float alpha = in.baseFactor.w * in.albedo.w;
        if ((int(in.mapRegion.x) & 1) != 0)
        {
            float2 _79;
            if ((int(in.mapRegion.y) & 1) != 0)
            {
                _79 = in.coord.zw;
            }
            else
            {
                _79 = in.coord.xy;
            }
            alpha *= baseMap.sample(baseMapSmplr, _79).w;
        }
        if (alpha < in.mapRegion.z)
        {
            discard_fragment();
        }
    }
    float2 current = in.currentClip.xy / float2(in.currentClip.w);
    float2 previous = in.previousClip.xy / float2(fast::max(in.previousClip.w, 9.9999999747524270787835121154785e-07));
    float4 _125;
    if (in.previousClip.w > 9.9999999747524270787835121154785e-07)
    {
        _125 = float4(current - previous, gl_FragCoord.z, 1.0);
    }
    else
    {
        _125 = float4(0.0, 0.0, gl_FragCoord.z, 0.5);
    }
    out.motion = _125;
    return out;
}
