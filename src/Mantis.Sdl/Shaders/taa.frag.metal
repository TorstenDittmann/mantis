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
    float4 blend [[user(locn0), flat]];
};

static inline __attribute__((always_inline))
float luma(thread const float3& c)
{
    return dot(c, float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
}

static inline __attribute__((always_inline))
float3 toWeighted(thread const float3& c, thread float4& blend)
{
    float3 param = c;
    return c / float3(1.0 + (luma(param) * blend.y));
}

static inline __attribute__((always_inline))
float3 toYCoCg(thread const float3& c)
{
    return float3(dot(c, float3(0.25, 0.5, 0.25)), dot(c, float3(0.5, 0.0, -0.5)), dot(c, float3(-0.25, 0.5, -0.25)));
}

static inline __attribute__((always_inline))
float3 neighbor(thread const int2& p, thread const int2& size, thread float4& blend, texture2d<float> sceneColor, sampler sceneColorSmplr)
{
    float3 param = fast::max(sceneColor.read(uint2(clamp(p, int2(0), size - int2(1))), 0).xyz, float3(0.0));
    float3 param_1 = toWeighted(param, blend);
    return toYCoCg(param_1);
}

static inline __attribute__((always_inline))
float3 history(thread const float2& uv, thread const float2& size, texture2d<float> historyColor, sampler historyColorSmplr)
{
    float2 position = uv * size;
    float2 center = floor(position - float2(0.5)) + float2(0.5);
    float2 f = position - center;
    float2 w0 = f * (float2(-0.5) + (f * (float2(1.0) - (f * 0.5))));
    float2 w1 = float2(1.0) + ((f * f) * (float2(-2.5) + (f * 1.5)));
    float2 w2 = f * (float2(0.5) + (f * (float2(2.0) - (f * 1.5))));
    float2 w3 = (f * f) * (float2(-0.5) + (f * 0.5));
    float2 w12 = w1 + w2;
    float2 t0 = (center - float2(1.0)) / size;
    float2 t3 = (center + float2(2.0)) / size;
    float2 t12 = (center + (w2 / w12)) / size;
    float3 sum = ((((historyColor.sample(historyColorSmplr, float2(t12.x, t0.y)).xyz * (w12.x * w0.y)) + (historyColor.sample(historyColorSmplr, float2(t0.x, t12.y)).xyz * (w0.x * w12.y))) + (historyColor.sample(historyColorSmplr, t12).xyz * (w12.x * w12.y))) + (historyColor.sample(historyColorSmplr, float2(t3.x, t12.y)).xyz * (w3.x * w12.y))) + (historyColor.sample(historyColorSmplr, float2(t12.x, t3.y)).xyz * (w12.x * w3.y));
    float weight = ((((w12.x * w0.y) + (w0.x * w12.y)) + (w12.x * w12.y)) + (w3.x * w12.y)) + (w12.x * w3.y);
    return fast::max(sum / float3(weight), float3(0.0));
}

static inline __attribute__((always_inline))
float3 clipToBox(thread const float3& value, thread const float3& low, thread const float3& high)
{
    float3 center = (high + low) * 0.5;
    float3 extent = ((high - low) * 0.5) + float3(9.9999997473787516355514526367188e-06);
    float3 offset = value - center;
    float3 units = abs(offset / extent);
    float largest = fast::max(units.x, fast::max(units.y, units.z));
    float3 _383;
    if (largest > 1.0)
    {
        _383 = center + (offset / float3(largest));
    }
    else
    {
        _383 = value;
    }
    return _383;
}

static inline __attribute__((always_inline))
float3 fromYCoCg(thread const float3& c)
{
    return float3((c.x + c.y) - c.z, c.x + c.z, (c.x - c.y) - c.z);
}

static inline __attribute__((always_inline))
float3 fromWeighted(thread const float3& c, thread float4& blend)
{
    float3 param = c;
    return c / float3(fast::max(1.0 - (luma(param) * blend.y), 9.9999997473787516355514526367188e-05));
}

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> sceneColor [[texture(0)]], texture2d<float> historyColor [[texture(1)]], texture2d<float> motionVectors [[texture(2)]], texture2d<float> previousMotion [[texture(3)]], sampler sceneColorSmplr [[sampler(0)]], sampler historyColorSmplr [[sampler(1)]], sampler motionVectorsSmplr [[sampler(2)]], sampler previousMotionSmplr [[sampler(3)]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int2 size = int2(sceneColor.get_width(), sceneColor.get_height());
    int2 p = int2(gl_FragCoord.xy);
    float4 current = sceneColor.read(uint2(p), 0);
    if (in.blend.z > 0.5)
    {
        out.pixel = current;
        return out;
    }
    float3 m1 = float3(0.0);
    float3 m2 = float3(0.0);
    float3 low = float3(1000000000.0);
    float3 high = float3(-1000000000.0);
    float2 pixels = float2(size) * 0.5;
    float moving = 0.0;
    float nearest = 2.0;
    int2 closest = p;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            int2 q = p + int2(x, y);
            int2 param = q;
            int2 param_1 = size;
            float3 c = neighbor(param, param_1, in.blend, sceneColor, sceneColorSmplr);
            m1 += c;
            m2 += (c * c);
            low = fast::min(low, c);
            high = fast::max(high, c);
            float4 m = motionVectors.read(uint2(clamp(q, int2(0), size - int2(1))), 0);
            bool _505 = m.w > 0.0;
            bool _511;
            if (_505)
            {
                _511 = m.w < 0.75;
            }
            else
            {
                _511 = _505;
            }
            moving = fast::max(moving, (length(m.xy * pixels) * step(0.75, m.w)) + (float(_511) * 4.0));
            bool _519 = m.w > 0.0;
            bool _526;
            if (_519)
            {
                _526 = m.z < nearest;
            }
            else
            {
                _526 = _519;
            }
            if (_526)
            {
                nearest = m.z;
                closest = clamp(q, int2(0), size - int2(1));
            }
        }
    }
    float4 motion = motionVectors.read(uint2(closest), 0);
    float2 uv = (float2(p) + float2(0.5)) / float2(size);
    float2 previous = uv - ((motion.xy * float2(0.5, -0.5)) * step(0.75, motion.w));
    float3 param_2 = fast::max(current.xyz, float3(0.0));
    float3 now = toWeighted(param_2, in.blend);
    bool _572 = motion.w > 0.0;
    bool _578;
    if (_572)
    {
        _578 = motion.w < 0.75;
    }
    else
    {
        _578 = _572;
    }
    bool _587;
    if (!_578)
    {
        _587 = any(previous < float2(0.0));
    }
    else
    {
        _587 = _578;
    }
    bool _595;
    if (!_587)
    {
        _595 = any(previous > float2(1.0));
    }
    else
    {
        _595 = _587;
    }
    if (_595)
    {
        out.pixel = current;
        return out;
    }
    float3 mean = m1 / float3(9.0);
    float3 deviation = sqrt(fast::max((m2 / float3(9.0)) - (mean * mean), float3(0.0)));
    low = fast::max(low, mean - (deviation * 1.25));
    high = fast::min(high, mean + (deviation * 1.25));
    float2 param_3 = previous;
    float2 param_4 = float2(size);
    float3 param_5 = history(param_3, param_4, historyColor, historyColorSmplr);
    float3 param_6 = toWeighted(param_5, in.blend);
    float3 raw = toYCoCg(param_6);
    float3 param_7 = raw;
    float3 param_8 = low;
    float3 param_9 = high;
    float3 past = clipToBox(param_7, param_8, param_9);
    int2 origin = int2(previous * float2(size));
    for (int ring = 0; ring < 3; ring++)
    {
        float radius = 3.0 * float(1 << ring);
        for (int k = 0; k < 16; k++)
        {
            float angle = float(k) * 0.3926990926265716552734375;
            int2 offset = int2(round(float2(cos(angle), sin(angle)) * radius));
            float4 m_1 = motionVectors.read(uint2(clamp(p + offset, int2(0), size - int2(1))), 0);
            float4 n = previousMotion.read(uint2(clamp(origin + offset, int2(0), size - int2(1))), 0);
            bool _717 = m_1.w > 0.75;
            bool _728;
            if (_717)
            {
                _728 = length(m_1.xy * pixels) >= (radius - 2.0);
            }
            else
            {
                _728 = _717;
            }
            if (_728)
            {
                moving = 1.0;
            }
            bool _733 = n.w > 0.75;
            bool _744;
            if (_733)
            {
                _744 = length(n.xy * pixels) >= (radius - 2.0);
            }
            else
            {
                _744 = _733;
            }
            if (_744)
            {
                moving = 1.0;
            }
        }
    }
    for (int y_1 = -1; y_1 <= 1; y_1++)
    {
        for (int x_1 = -1; x_1 <= 1; x_1++)
        {
            float4 m_2 = previousMotion.read(uint2(clamp(origin + int2(x_1, y_1), int2(0), size - int2(1))), 0);
            bool _792 = m_2.w > 0.0;
            bool _798;
            if (_792)
            {
                _798 = m_2.w < 0.75;
            }
            else
            {
                _798 = _792;
            }
            moving = fast::max(moving, (length(m_2.xy * pixels) * step(0.75, m_2.w)) + (float(_798) * 4.0));
        }
    }
    past = mix(raw, past, float3(mix(0.5, 1.0, fast::clamp(moving * 4.0, 0.0, 1.0))));
    float3 param_10 = now;
    float3 result = mix(toYCoCg(param_10), past, float3(in.blend.x));
    float3 param_11 = result;
    float3 param_12 = fromYCoCg(param_11);
    out.pixel = float4(fast::max(fromWeighted(param_12, in.blend), float3(0.0)), current.w);
    return out;
}
