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
    float4 bloom [[user(locn0), flat]];
    float2 texCoord [[user(locn1)]];
    float4 _step [[user(locn2), flat]];
};

static inline __attribute__((always_inline))
float3 downsample(thread const float2& uv, texture2d<float> source, sampler sourceSmplr)
{
    float2 t = float2(1.0) / float2(int2(source.get_width(), source.get_height()));
    float3 center = source.sample(sourceSmplr, uv).xyz;
    float3 inner = ((source.sample(sourceSmplr, (uv + (t * float2(-1.0)))).xyz + source.sample(sourceSmplr, (uv + (t * float2(1.0, -1.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(-1.0, 1.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(1.0)))).xyz;
    float3 corners = ((source.sample(sourceSmplr, (uv + (t * float2(-2.0)))).xyz + source.sample(sourceSmplr, (uv + (t * float2(2.0, -2.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(-2.0, 2.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(2.0)))).xyz;
    float3 edges = ((source.sample(sourceSmplr, (uv + (t * float2(0.0, -2.0)))).xyz + source.sample(sourceSmplr, (uv + (t * float2(-2.0, 0.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(2.0, 0.0)))).xyz) + source.sample(sourceSmplr, (uv + (t * float2(0.0, 2.0)))).xyz;
    return (((center * 0.125) + (inner * 0.125)) + (corners * 0.03125)) + (edges * 0.0625);
}

static inline __attribute__((always_inline))
float3 upsample(thread const float2& uv, texture2d<float> source, sampler sourceSmplr)
{
    float2 t = float2(1.0) / float2(int2(source.get_width(), source.get_height()));
    float3 sum = source.sample(sourceSmplr, uv).xyz * 4.0;
    sum += ((((source.sample(sourceSmplr, (uv + float2(t.x, 0.0))).xyz + source.sample(sourceSmplr, (uv - float2(t.x, 0.0))).xyz) + source.sample(sourceSmplr, (uv + float2(0.0, t.y))).xyz) + source.sample(sourceSmplr, (uv - float2(0.0, t.y))).xyz) * 2.0);
    sum += (((source.sample(sourceSmplr, (uv + t)).xyz + source.sample(sourceSmplr, (uv - t)).xyz) + source.sample(sourceSmplr, (uv + float2(t.x, -t.y))).xyz) + source.sample(sourceSmplr, (uv + float2(-t.x, t.y))).xyz);
    return sum / float3(16.0);
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> source [[texture(0)]], texture2d<float> detail [[texture(1)]], texture2d<float> exposureMap [[texture(2)]], sampler sourceSmplr [[sampler(0)]], sampler detailSmplr [[sampler(1)]], sampler exposureMapSmplr [[sampler(2)]])
{
    main0_out out = {};
    float3 rgb;
    if (in._step.x < 0.5)
    {
        float _285;
        if (in._step.z > 0.5)
        {
            _285 = exp2(exposureMap.read(uint2(int2(0)), 0).x);
        }
        else
        {
            _285 = 1.0;
        }
        float exposure = in._step.y * _285;
        float2 param = in.texCoord;
        rgb = fast::min(fast::max(downsample(param, source, sourceSmplr), float3(0.0)) * exposure, float3(256.0));
        float brightness = fast::max(rgb.x, fast::max(rgb.y, rgb.z));
        float knee = in.bloom.y;
        float soft = fast::clamp((brightness - in.bloom.x) + knee, 0.0, 2.0 * knee);
        soft = (soft * soft) / ((4.0 * knee) + 9.9999997473787516355514526367188e-06);
        rgb *= (fast::max(soft, brightness - in.bloom.x) / fast::max(brightness, 9.9999997473787516355514526367188e-06));
    }
    else
    {
        if (in._step.x < 1.5)
        {
            float2 param_1 = in.texCoord;
            rgb = downsample(param_1, source, sourceSmplr);
        }
        else
        {
            float2 param_2 = in.texCoord;
            rgb = mix(detail.sample(detailSmplr, in.texCoord).xyz, upsample(param_2, source, sourceSmplr), float3(mix(0.0500000007450580596923828125, 0.949999988079071044921875, in.bloom.z)));
        }
    }
    out.pixel = float4(rgb, 1.0);
    return out;
}
