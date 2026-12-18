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

struct Occlusion
{
    float4x4 occlusionMatrices[2];
    float4 occlusionData[2];
};

constant spvUnsafeArray<float3, 16> _425 = spvUnsafeArray<float3, 16>({ float3(0.02370000071823596954345703125, 0.0, 0.100800000131130218505859375), float3(0.3021999895572662353515625, 0.110399998724460601806640625, 0.2109999954700469970703125), float3(-0.17430000007152557373046875, -0.03079999983310699462890625, 0.063100002706050872802734375), float3(-0.389699995517730712890625, -0.22579999268054962158203125, 0.528199970722198486328125), float3(0.0111999996006488800048828125, -0.12759999930858612060546875, 0.0302000008523464202880859375), float3(0.1683000028133392333984375, -0.3596999943256378173828125, 0.3440000116825103759765625), float3(-0.0634000003337860107421875, 0.2357999980449676513671875, 0.12039999663829803466796875), float3(-0.2551999986171722412109375, 0.3630000054836273193359375, 0.772700011730194091796875), float3(-0.067199997603893280029296875, 0.0615000016987323760986328125, 0.068599998950958251953125), float3(-0.4108000099658966064453125, 0.16959999501705169677734375, 0.079700000584125518798828125), float3(0.111000001430511474609375, -0.0706000030040740966796875, 0.18440000712871551513671875), float3(0.70990002155303955078125, -0.1561000049114227294921875, 0.3070000112056732177734375), float3(0.067199997603893280029296875, 0.087600000202655792236328125, 0.110600002110004425048828125), float3(0.1739999949932098388671875, 0.554799973964691162109375, 0.1714999973773956298828125), float3(-0.058600001037120819091796875, -0.11280000209808349609375, 0.2991000115871429443359375), float3(-0.11159999668598175048828125, -0.8615000247955322265625, 0.495299994945526123046875) });

struct main0_out
{
    float4 pixel [[color(0)]];
};

static inline __attribute__((always_inline))
int2 size(texture2d<float> sceneDepth, sampler sceneDepthSmplr)
{
    return int2(sceneDepth.get_width(), sceneDepth.get_height());
}

static inline __attribute__((always_inline))
float depthAt(thread const int2& p, texture2d<float> sceneDepth, sampler sceneDepthSmplr)
{
    return sceneDepth.read(uint2(clamp(p, int2(0), size(sceneDepth, sceneDepthSmplr) - int2(1))), 0).x;
}

static inline __attribute__((always_inline))
float3 positionAt(thread const int2& p, thread const float& depth, texture2d<float> sceneDepth, sampler sceneDepthSmplr, constant Occlusion& v_96)
{
    float2 uv = (float2(p) + float2(0.5)) / float2(size(sceneDepth, sceneDepthSmplr));
    float2 ndc = (uv * 2.0) - float2(1.0);
    ndc.y = -ndc.y;
    float4 h = v_96.occlusionMatrices[1] * float4(ndc, depth, 1.0);
    return h.xyz / float3(h.w);
}

static inline __attribute__((always_inline))
float blur(thread const int2& p, texture2d<float> sceneDepth, sampler sceneDepthSmplr, constant Occlusion& v_96, texture2d<float> rawOcclusion, sampler rawOcclusionSmplr)
{
    int2 param = p;
    float depth = depthAt(param, sceneDepth, sceneDepthSmplr);
    if (depth >= 1.0)
    {
        return 1.0;
    }
    float3 eye = v_96.occlusionData[1].xyz;
    int2 param_1 = p;
    float param_2 = depth;
    float reference = distance(eye, positionAt(param_1, param_2, sceneDepth, sceneDepthSmplr, v_96));
    float sum = 0.0;
    float weight = 0.0;
    for (int y = -2; y < 2; y++)
    {
        for (int x = -2; x < 2; x++)
        {
            int2 q = clamp(p + int2(x, y), int2(0), size(sceneDepth, sceneDepthSmplr) - int2(1));
            int2 param_3 = q;
            float d = depthAt(param_3, sceneDepth, sceneDepthSmplr);
            if (d >= 1.0)
            {
                continue;
            }
            int2 param_4 = q;
            float param_5 = d;
            float range = distance(eye, positionAt(param_4, param_5, sceneDepth, sceneDepthSmplr, v_96));
            if (abs(range - reference) > ((0.0500000007450580596923828125 * reference) + 0.0199999995529651641845703125))
            {
                continue;
            }
            sum += rawOcclusion.read(uint2(q), 0).x;
            weight += 1.0;
        }
    }
    float _654;
    if (weight > 0.0)
    {
        _654 = sum / weight;
    }
    else
    {
        _654 = rawOcclusion.read(uint2(p), 0).x;
    }
    return _654;
}

static inline __attribute__((always_inline))
float3 reconstructNormal(thread const int2& p, thread const float3& center, thread const float3& eye, texture2d<float> sceneDepth, sampler sceneDepthSmplr, constant Occlusion& v_96)
{
    int2 param = p - int2(1, 0);
    int2 param_1 = p - int2(1, 0);
    float param_2 = depthAt(param, sceneDepth, sceneDepthSmplr);
    float3 left = positionAt(param_1, param_2, sceneDepth, sceneDepthSmplr, v_96);
    int2 param_3 = p + int2(1, 0);
    int2 param_4 = p + int2(1, 0);
    float param_5 = depthAt(param_3, sceneDepth, sceneDepthSmplr);
    float3 right = positionAt(param_4, param_5, sceneDepth, sceneDepthSmplr, v_96);
    int2 param_6 = p - int2(0, 1);
    int2 param_7 = p - int2(0, 1);
    float param_8 = depthAt(param_6, sceneDepth, sceneDepthSmplr);
    float3 down = positionAt(param_7, param_8, sceneDepth, sceneDepthSmplr, v_96);
    int2 param_9 = p + int2(0, 1);
    int2 param_10 = p + int2(0, 1);
    float param_11 = depthAt(param_9, sceneDepth, sceneDepthSmplr);
    float3 up = positionAt(param_10, param_11, sceneDepth, sceneDepthSmplr, v_96);
    float3 _180;
    if (distance(right, center) < distance(center, left))
    {
        _180 = right - center;
    }
    else
    {
        _180 = center - left;
    }
    float3 dx = _180;
    float3 _199;
    if (distance(up, center) < distance(center, down))
    {
        _199 = up - center;
    }
    else
    {
        _199 = center - down;
    }
    float3 dy = _199;
    float3 n = cross(dx, dy);
    float len = length(n);
    float3 _220;
    if (len > 9.9999999600419720025001879548654e-13)
    {
        _220 = n / float3(len);
    }
    else
    {
        _220 = float3(0.0, 1.0, 0.0);
    }
    n = _220;
    float3 _237;
    if (dot(n, eye - center) < 0.0)
    {
        _237 = -n;
    }
    else
    {
        _237 = n;
    }
    return _237;
}

static inline __attribute__((always_inline))
float2 toUV(thread const float2& ndc)
{
    float2 uv = (ndc * 0.5) + float2(0.5);
    uv.y = 1.0 - uv.y;
    return uv;
}

static inline __attribute__((always_inline))
float trace(thread const int2& p, texture2d<float> sceneDepth, sampler sceneDepthSmplr, constant Occlusion& v_96)
{
    int2 param = p;
    float depth = depthAt(param, sceneDepth, sceneDepthSmplr);
    if (depth >= 1.0)
    {
        return 1.0;
    }
    float3 eye = v_96.occlusionData[1].xyz;
    int2 param_1 = p;
    float param_2 = depth;
    float3 center = positionAt(param_1, param_2, sceneDepth, sceneDepthSmplr, v_96);
    int2 param_3 = p;
    float3 param_4 = center;
    float3 param_5 = eye;
    float3 n = reconstructNormal(param_3, param_4, param_5, sceneDepth, sceneDepthSmplr, v_96);
    float angle = float((p.x & 3) + (4 * (p.y & 3))) * 0.3926990926265716552734375;
    float3 helper = select(float3(1.0, 0.0, 0.0), float3(0.0, 1.0, 0.0), bool3(abs(n.y) < 0.9900000095367431640625));
    float3 t0 = fast::normalize(cross(helper, n));
    float3 b0 = cross(n, t0);
    float3 t = (t0 * cos(angle)) + (b0 * sin(angle));
    float3 b = cross(n, t);
    float radius = v_96.occlusionData[0].x;
    int samples = int(v_96.occlusionData[0].z);
    float occluded = 0.0;
    float3 origin = center + (n * (0.0199999995529651641845703125 * radius));
    float centerDistance = distance(eye, origin);
    float _528;
    for (int i = 0; i < 16; i++)
    {
        if (i >= samples)
        {
            break;
        }
        float3 k = _425[i];
        float3 s = origin + ((((t * k.x) + (b * k.y)) + (n * k.z)) * radius);
        float4 clip = v_96.occlusionMatrices[0] * float4(s, 1.0);
        if (clip.w <= 0.0)
        {
            continue;
        }
        float3 ndc = clip.xyz / float3(clip.w);
        if (any(abs(ndc.xy) > float2(1.0)))
        {
            continue;
        }
        float2 param_6 = ndc.xy;
        int2 q = int2(floor(toUV(param_6) * float2(size(sceneDepth, sceneDepthSmplr))));
        int2 param_7 = q;
        float d = depthAt(param_7, sceneDepth, sceneDepthSmplr);
        if (d >= 1.0)
        {
            continue;
        }
        int2 param_8 = q;
        float param_9 = d;
        float3 surface = positionAt(param_8, param_9, sceneDepth, sceneDepthSmplr, v_96);
        float hidden = distance(eye, s) - distance(eye, surface);
        if (hidden > (0.0199999995529651641845703125 * radius))
        {
            float range = distance(surface, center);
            if (range <= radius)
            {
                _528 = 1.0;
            }
            else
            {
                _528 = fast::clamp(2.0 - (range / radius), 0.0, 1.0);
            }
            occluded += _528;
        }
    }
    float ao = 1.0 - (occluded / float(max(samples, 1)));
    return fast::clamp(1.0 - (v_96.occlusionData[0].y * (1.0 - ao)), 0.0, 1.0);
}

fragment main0_out main0(constant Occlusion& v_96 [[buffer(0)]], texture2d<float> sceneDepth [[texture(0)]], texture2d<float> rawOcclusion [[texture(1)]], sampler sceneDepthSmplr [[sampler(0)]], sampler rawOcclusionSmplr [[sampler(1)]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int2 p = int2(gl_FragCoord.xy);
    float _679;
    if (v_96.occlusionData[0].w > 0.5)
    {
        int2 param = p;
        _679 = blur(param, sceneDepth, sceneDepthSmplr, v_96, rawOcclusion, rawOcclusionSmplr);
    }
    else
    {
        int2 param_1 = p;
        _679 = trace(param_1, sceneDepth, sceneDepthSmplr, v_96);
    }
    float ao = _679;
    out.pixel = float4(ao, ao, ao, 1.0);
    return out;
}
