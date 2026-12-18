#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct main0_out
{
    float4 motion [[color(0)]];
};

struct main0_in
{
    float4 currentClip [[user(locn4)]];
    float4 previousClip [[user(locn5)]];
};

fragment main0_out main0(main0_in in [[stage_in]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    float2 current = in.currentClip.xy / float2(in.currentClip.w);
    float2 previous = in.previousClip.xy / float2(fast::max(in.previousClip.w, 9.9999999747524270787835121154785e-07));
    float4 _39;
    if (in.previousClip.w > 9.9999999747524270787835121154785e-07)
    {
        _39 = float4(current - previous, gl_FragCoord.z, 1.0);
    }
    else
    {
        _39 = float4(0.0, 0.0, gl_FragCoord.z, 0.5);
    }
    out.motion = _39;
    return out;
}
