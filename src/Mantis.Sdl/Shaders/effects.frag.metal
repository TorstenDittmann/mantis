#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct Effect
{
    float4 effectMode;
    float4 effectData[3];
    float4 effectTaps[48];
};

struct main0_out
{
    float4 pixel [[color(0)]];
};

static inline __attribute__((always_inline))
int2 topDown(thread const int& height, thread float4& gl_FragCoord)
{
    int2 p = int2(gl_FragCoord.xy);
    return p;
}

static inline __attribute__((always_inline))
float4 fetch(texture2d<float> map, sampler mapSmplr, thread int2& p)
{
    int2 size = int2(map.get_width(), map.get_height());
    p = clamp(p, int2(0), size - int2(1));
    return map.read(uint2(p), 0);
}

static inline __attribute__((always_inline))
float4 meterBlock(thread float4& gl_FragCoord, texture2d<float> effectSource, sampler effectSourceSmplr, constant Effect& v_101)
{
    int2 size = int2(effectSource.get_width(), effectSource.get_height());
    int param = int(v_101.effectMode.y);
    int2 block = topDown(param, gl_FragCoord) * int2(16);
    float sum = 0.0;
    float count = 0.0;
    for (int y = 0; y < 16; y++)
    {
        for (int x = 0; x < 16; x++)
        {
            int2 p = block + int2(x, y);
            bool _143 = p.x >= size.x;
            bool _152;
            if (!_143)
            {
                _152 = p.y >= size.y;
            }
            else
            {
                _152 = _143;
            }
            if (_152)
            {
                continue;
            }
            int2 param_1 = p;
            float4 _159 = fetch(effectSource, effectSourceSmplr, param_1);
            float l = dot(fast::max(_159.xyz, float3(0.0)), float3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
            sum += fast::clamp(log2(fast::max(l, 1.0000000031710768509710513471353e-30)), -10.0, 14.0);
            count += 1.0;
        }
    }
    float _187;
    if (count > 0.0)
    {
        _187 = sum / count;
    }
    else
    {
        _187 = 0.0;
    }
    return float4(_187, count / 256.0, 0.0, 1.0);
}

static inline __attribute__((always_inline))
float4 adapt(constant Effect& v_101, texture2d<float> effectAux, sampler effectAuxSmplr, texture2d<float> effectExtra, sampler effectExtraSmplr)
{
    int2 blocks = int2(effectAux.get_width(), effectAux.get_height());
    float sum = 0.0;
    float weight = 0.0;
    for (int y = 0; y < blocks.y; y++)
    {
        for (int x = 0; x < blocks.x; x++)
        {
            float4 m = effectAux.read(uint2(int2(x, y)), 0);
            sum += (m.x * m.y);
            weight += m.y;
        }
    }
    float mean = sum / fast::max(weight, 9.9999999747524270787835121154785e-07);
    float4 range = v_101.effectData[0];
    float target = fast::clamp((-2.4739310741424560546875) - mean, range.x, range.y);
    float previous = effectExtra.read(uint2(int2(0)), 0).x;
    float adapted = target;
    if (v_101.effectData[1].y < 0.5)
    {
        float _287;
        if (target > previous)
        {
            _287 = range.w;
        }
        else
        {
            _287 = range.z;
        }
        float rate = _287;
        adapted = previous + ((target - previous) * (1.0 - exp((-v_101.effectData[1].x) * rate)));
    }
    return float4(adapted, target, mean, 1.0);
}

static inline __attribute__((always_inline))
float viewDepth(thread const int2& p, thread const int2& size, constant Effect& v_101, texture2d<float> effectAux, sampler effectAuxSmplr)
{
    int2 param = p;
    float4 _319 = fetch(effectAux, effectAuxSmplr, param);
    float d = _319.x;
    if (d >= 1.0)
    {
        return 1000000015047466219876688855040.0;
    }
    float2 ndc = float2((((float(p.x) + 0.5) / float(size.x)) * 2.0) - 1.0, 1.0 - (((float(p.y) + 0.5) / float(size.y)) * 2.0));
    float w = dot(v_101.effectData[1], float4(ndc, d, 1.0));
    float _362;
    if (w > 0.0)
    {
        _362 = 1.0 / w;
    }
    else
    {
        _362 = 1000000015047466219876688855040.0;
    }
    return _362;
}

static inline __attribute__((always_inline))
float confusion(thread const float& depth, constant Effect& v_101)
{
    float4 focus = v_101.effectData[0];
    if (depth >= 100000001504746621987668885504.0)
    {
        return focus.z;
    }
    return focus.z * fast::min(fast::max(abs(depth - focus.x) - focus.y, 0.0) / fast::max(depth, 9.9999997473787516355514526367188e-05), 1.0);
}

static inline __attribute__((always_inline))
float4 focus(thread float4& gl_FragCoord, texture2d<float> effectSource, sampler effectSourceSmplr, constant Effect& v_101, texture2d<float> effectAux, sampler effectAuxSmplr)
{
    int2 size = int2(effectSource.get_width(), effectSource.get_height());
    int param = size.y;
    int2 p = topDown(param, gl_FragCoord);
    int2 param_1 = p;
    int2 param_2 = size;
    float depth = viewDepth(param_1, param_2, v_101, effectAux, effectAuxSmplr);
    float param_3 = depth;
    float blur = confusion(param_3, v_101);
    int2 param_4 = p;
    float4 _423 = fetch(effectSource, effectSourceSmplr, param_4);
    float4 center = _423;
    float3 color = center.xyz;
    float total = 1.0;
    float soft = fast::max(0.5, v_101.effectData[0].z / 16.0);
    for (int i = 0; i < 48; i++)
    {
        float4 tap = v_101.effectTaps[i];
        int2 q = clamp(p + int2(tap.xy), int2(0), size - int2(1));
        int2 param_5 = q;
        int2 param_6 = size;
        float d = viewDepth(param_5, param_6, v_101, effectAux, effectAuxSmplr);
        float param_7 = d;
        float b = confusion(param_7, v_101);
        if (d > depth)
        {
            b = fast::min(b, 2.0 * blur);
        }
        float m = smoothstep(tap.z - soft, tap.z + soft, b);
        int2 param_8 = q;
        float4 _495 = fetch(effectSource, effectSourceSmplr, param_8);
        color += mix(color / float3(total), _495.xyz, float3(m));
        total += 1.0;
    }
    return float4(color / float3(total), center.w);
}

static inline __attribute__((always_inline))
float2 streak(thread const float4& motion, thread const int2& size, constant Effect& v_101)
{
    if (motion.w < 0.75)
    {
        return float2(0.0);
    }
    float2 v = (motion.xy * float2(0.5 * float(size.x), (-0.5) * float(size.y))) * (0.5 * v_101.effectData[0].x);
    float l = length(v);
    float2 _551;
    if (l > v_101.effectData[0].y)
    {
        _551 = v * (v_101.effectData[0].y / l);
    }
    else
    {
        _551 = v;
    }
    return _551;
}

static inline __attribute__((always_inline))
float4 blurTile(thread float4& gl_FragCoord, constant Effect& v_101, texture2d<float> effectAux, sampler effectAuxSmplr)
{
    int2 size = int2(effectAux.get_width(), effectAux.get_height());
    int param = int(v_101.effectMode.y);
    int2 tile = topDown(param, gl_FragCoord) * int2(32);
    float2 best = float2(0.0);
    float longest = 0.0;
    for (int y = 0; y < 32; y++)
    {
        for (int x = 0; x < 32; x++)
        {
            int2 p = tile + int2(x, y);
            bool _606 = p.x >= size.x;
            bool _615;
            if (!_606)
            {
                _615 = p.y >= size.y;
            }
            else
            {
                _615 = _606;
            }
            if (_615)
            {
                continue;
            }
            int2 param_1 = p;
            float4 _622 = fetch(effectAux, effectAuxSmplr, param_1);
            float4 param_2 = _622;
            int2 param_3 = size;
            float2 v = streak(param_2, param_3, v_101);
            float l = dot(v, v);
            if (l > longest)
            {
                longest = l;
                best = v;
            }
        }
    }
    return float4(best, 0.0, 1.0);
}

static inline __attribute__((always_inline))
float cone(thread const float& gap, thread const float& speed)
{
    return fast::clamp(1.0 - (gap / speed), 0.0, 1.0);
}

static inline __attribute__((always_inline))
float cylinder(thread const float& gap, thread const float& speed)
{
    return 1.0 - smoothstep(0.949999988079071044921875 * speed, 1.0499999523162841796875 * speed, gap);
}

static inline __attribute__((always_inline))
float4 blurGather(thread float4& gl_FragCoord, texture2d<float> effectSource, sampler effectSourceSmplr, constant Effect& v_101, texture2d<float> effectAux, sampler effectAuxSmplr, texture2d<float> effectExtra, sampler effectExtraSmplr)
{
    int2 size = int2(effectSource.get_width(), effectSource.get_height());
    int param = size.y;
    int2 p = topDown(param, gl_FragCoord);
    int2 tile = p / int2(32);
    float2 dominant = float2(0.0);
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            int2 t = tile + int2(x, y);
            bool _706 = any(t < int2(0));
            bool _716;
            if (!_706)
            {
                _716 = any(t >= int2(effectExtra.get_width(), effectExtra.get_height()));
            }
            else
            {
                _716 = _706;
            }
            if (_716)
            {
                continue;
            }
            int2 param_1 = t;
            float4 _723 = fetch(effectExtra, effectExtraSmplr, param_1);
            float2 v = _723.xy;
            if (dot(v, v) > dot(dominant, dominant))
            {
                dominant = v;
            }
        }
    }
    int2 param_2 = p;
    float4 _742 = fetch(effectSource, effectSourceSmplr, param_2);
    float4 center = _742;
    float reach = length(dominant);
    if (reach < 0.5)
    {
        return center;
    }
    int2 param_3 = p;
    float4 _755 = fetch(effectAux, effectAuxSmplr, param_3);
    float4 motion = _755;
    float4 param_4 = motion;
    int2 param_5 = size;
    float speed = fast::max(length(streak(param_4, param_5, v_101)), 0.5);
    float _768;
    if (motion.w > 0.0)
    {
        _768 = motion.z;
    }
    else
    {
        _768 = 1.0;
    }
    float depth = _768;
    float total = 1.0 / speed;
    float3 sum = center.xyz * total;
    float _829;
    for (int i = 0; i < 16; i++)
    {
        float t_1 = (-1.0) + (((2.0 * float(i)) + 1.0) / 16.0);
        int2 q = clamp(p + int2(floor((dominant * t_1) + float2(0.5))), int2(0), size - int2(1));
        int2 param_6 = q;
        float4 _816 = fetch(effectAux, effectAuxSmplr, param_6);
        float4 m = _816;
        float4 param_7 = m;
        int2 param_8 = size;
        float s = fast::max(length(streak(param_7, param_8, v_101)), 0.5);
        if (m.w > 0.0)
        {
            _829 = m.z;
        }
        else
        {
            _829 = 1.0;
        }
        float d = _829;
        float gap = abs(t_1) * reach;
        float front = float(d < depth);
        float back = float(d > depth);
        float param_9 = gap;
        float param_10 = s;
        float param_11 = gap;
        float param_12 = speed;
        float param_13 = gap;
        float param_14 = s;
        float param_15 = gap;
        float param_16 = speed;
        float w = ((front * cone(param_9, param_10)) + (back * cone(param_11, param_12))) + ((cylinder(param_13, param_14) * cylinder(param_15, param_16)) * 2.0);
        int2 param_17 = q;
        float4 _882 = fetch(effectSource, effectSourceSmplr, param_17);
        sum += (_882.xyz * w);
        total += w;
    }
    return float4(sum / float3(total), center.w);
}

fragment main0_out main0(constant Effect& v_101 [[buffer(0)]], texture2d<float> effectSource [[texture(0)]], texture2d<float> effectAux [[texture(1)]], texture2d<float> effectExtra [[texture(2)]], sampler effectSourceSmplr [[sampler(0)]], sampler effectAuxSmplr [[sampler(1)]], sampler effectExtraSmplr [[sampler(2)]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int mode = int(v_101.effectMode.x);
    if (mode == 0)
    {
        out.pixel = meterBlock(gl_FragCoord, effectSource, effectSourceSmplr, v_101);
    }
    else
    {
        if (mode == 1)
        {
            out.pixel = adapt(v_101, effectAux, effectAuxSmplr, effectExtra, effectExtraSmplr);
        }
        else
        {
            if (mode == 2)
            {
                out.pixel = focus(gl_FragCoord, effectSource, effectSourceSmplr, v_101, effectAux, effectAuxSmplr);
            }
            else
            {
                if (mode == 3)
                {
                    out.pixel = blurTile(gl_FragCoord, v_101, effectAux, effectAuxSmplr);
                }
                else
                {
                    out.pixel = blurGather(gl_FragCoord, effectSource, effectSourceSmplr, v_101, effectAux, effectAuxSmplr, effectExtra, effectExtraSmplr);
                }
            }
        }
    }
    return out;
}
