#pragma clang diagnostic ignored "-Wmissing-prototypes"
#pragma clang diagnostic ignored "-Wmissing-braces"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

template<typename T, size_t Num>
struct spvUnsafeArray
{
    T elements[Num ? Num : 1];

    thread T& operator [] (size_t pos) thread
    {
        return elements[pos];
    }
    constexpr const thread T& operator [] (size_t pos) const thread
    {
        return elements[pos];
    }

    device T& operator [] (size_t pos) device
    {
        return elements[pos];
    }
    constexpr const device T& operator [] (size_t pos) const device
    {
        return elements[pos];
    }

    constexpr const constant T& operator [] (size_t pos) const constant
    {
        return elements[pos];
    }

    threadgroup T& operator [] (size_t pos) threadgroup
    {
        return elements[pos];
    }
    constexpr const threadgroup T& operator [] (size_t pos) const threadgroup
    {
        return elements[pos];
    }
};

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
    float4 grade_0 [[user(locn4), flat]];
    float4 grade_1 [[user(locn5), flat]];
    float4 grade_2 [[user(locn6), flat]];
    float4 grade_3 [[user(locn7), flat]];
};

static inline __attribute__((always_inline))
float4 mantisTexel(thread const int2& p, texture2d<float> sceneColor, sampler sceneColorSmplr)
{
    return sceneColor.read(uint2(p), 0);
}

static inline __attribute__((always_inline))
float3 mantisBloom(thread const float2& uv, texture2d<float> bloomColor, sampler bloomColorSmplr)
{
    return bloomColor.sample(bloomColorSmplr, uv).xyz;
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float3 mantisGrade(thread const float3& original, thread const float2& uv, texture2d<float> bloomColor, sampler bloomColorSmplr, thread float4& colorScale, thread float4& glow, texture2d<float> exposureMap, sampler exposureMapSmplr, thread spvUnsafeArray<float4, 4>& grade)
{
    if (colorScale.w > 0.0)
    {
        float exposure = colorScale.w;
        if (glow.y > 0.0)
        {
            exposure *= exp2(exposureMap.read(uint2(int2(0)), 0).x);
        }
        float3 x = fast::max(original, float3(0.0)) * exposure;
        if (glow.x > 0.0)
        {
            float2 param = uv;
            x += (mantisBloom(param, bloomColor, bloomColorSmplr) * glow.x);
        }
        bool graded = grade[2].w > 0.0;
        if (graded)
        {
            x *= grade[0].xyz;
            x = pow(fast::max(x, float3(1.0000000133514319600180897396058e-10)) / float3(0.180000007152557373046875), float3(grade[0].w)) * 0.180000007152557373046875;
            float l = dot(x, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
            x = fast::max(float3(l) + ((x - float3(l)) * grade[1].w), float3(0.0));
        }
        float3 mapped = fast::clamp((x * ((x * 2.5099999904632568359375) + float3(0.02999999932944774627685546875))) / ((x * ((x * 2.4300000667572021484375) + float3(0.589999973773956298828125))) + float3(0.14000000059604644775390625)), float3(0.0), float3(1.0));
        if (graded)
        {
            mapped = fast::clamp((mapped * grade[3].xyz) + (grade[1].xyz * (float3(1.0) - mapped)), float3(0.0), float3(1.0));
            mapped = pow(mapped, float3(1.0) / grade[2].xyz);
        }
        float3 param_1 = mapped * colorScale.xyz;
        float3 _257 = linearToSrgb(param_1);
        return _257;
    }
    return original * colorScale.xyz;
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select(pow((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], texture2d<float> bloomColor [[texture(1)]], texture2d<float> exposureMap [[texture(2)]], sampler sceneColorSmplr [[sampler(0)]], sampler bloomColorSmplr [[sampler(1)]], sampler exposureMapSmplr [[sampler(2)]])
{
    main0_out out = {};
    spvUnsafeArray<float4, 4> grade = {};
    grade[0] = in.grade_0;
    grade[1] = in.grade_1;
    grade[2] = in.grade_2;
    grade[3] = in.grade_3;
    int2 size = int2(sceneColor.get_width(), sceneColor.get_height());
    int2 position = min(int2(in.texCoord * float2(size)), (size - int2(1)));
    float _286;
    if (in.lens.x < 0.0)
    {
        _286 = fast::max(float(size.y) / (-in.lens.x), 1.0);
    }
    else
    {
        _286 = fast::max(in.lens.x, 1.0);
    }
    float blockSize = _286;
    float2 block = floor((float2(position) + float2(0.5)) / float2(blockSize));
    int2 source = min(int2((block + float2(0.5)) * blockSize), (size - int2(1)));
    int2 param = source;
    float4 original = mantisTexel(param, sceneColor, sceneColorSmplr);
    float3 param_1 = original.xyz;
    float2 param_2 = (float2(source) + float2(0.5)) / float2(size);
    float3 rgb = mantisGrade(param_1, param_2, bloomColor, bloomColorSmplr, in.colorScale, in.glow, exposureMap, exposureMapSmplr, grade);
    if ((int(block.y) & 1) == 1)
    {
        rgb *= (1.0 - in.lens.y);
    }
    float2 offset = ((float2(position) + float2(0.5)) / float2(size)) - float2(0.5);
    rgb *= (1.0 - (in.lens.z * fast::min(2.0 * dot(offset, offset), 1.0)));
    float3 _382;
    if (in.lens.w > 0.0)
    {
        float3 param_3 = rgb;
        float3 _387 = srgbToLinear(param_3);
        _382 = _387;
    }
    else
    {
        _382 = rgb;
    }
    out.pixel = float4(_382, original.w);
    return out;
}
