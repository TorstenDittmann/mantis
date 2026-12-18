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

struct LocalLighting
{
    float4 localLights[3];
    float4x4 localMatrices[24];
    float4x4 cascadeMatrices[4];
    float4x4 cameraInverse;
    float4x4 cameraViewProjection;
    float4 cascadeSplits;
    float4 cascadeTexels;
    float4 cascadeDepths;
    float4 cascadeView;
    float4 cascadeSettings;
    float4 cloudLayer;
    float4 cloudMotion;
};

constant spvUnsafeArray<float2, 12> _611 = spvUnsafeArray<float2, 12>({ float2(-0.3260000050067901611328125, -0.4059999883174896240234375), float2(-0.839999973773956298828125, -0.07400000095367431640625), float2(-0.69599997997283935546875, 0.4569999873638153076171875), float2(-0.20299999415874481201171875, 0.620999991893768310546875), float2(0.96200001239776611328125, -0.194999992847442626953125), float2(0.472999989986419677734375, -0.4799999892711639404296875), float2(0.518999993801116943359375, 0.767000019550323486328125), float2(0.185000002384185791015625, -0.89300000667572021484375), float2(0.507000029087066650390625, 0.064000003039836883544921875), float2(0.89600002765655517578125, 0.412000000476837158203125), float2(-0.3219999969005584716796875, -0.933000028133392333984375), float2(-0.791999995708465576171875, -0.597999989986419677734375) });

struct main0_out
{
    float4 pixel [[color(0)]];
};

struct main0_in
{
    float4 albedo [[user(locn0)]];
    float2 coord [[user(locn1)]];
    float3 world [[user(locn2)]];
    float3 surfaceNormal [[user(locn3)]];
    float3 shadowCoord [[user(locn4)]];
    float4 camera [[user(locn5), flat]];
    float4 sun [[user(locn6), flat]];
    float4 pointSource [[user(locn7), flat]];
    float4 fog [[user(locn8), flat]];
    float4 surfaceMode [[user(locn9), flat]];
    float3 screenPosition [[user(locn10)]];
    float4 baseFactor [[user(locn11), flat]];
    float4 emissionNormal [[user(locn12), flat]];
    float4 metalRoughOcclusion [[user(locn13), flat]];
    float4 mapRegion [[user(locn14), flat]];
};

static inline __attribute__((always_inline))
float3 unitOr(thread const float3& v, thread const float3& fallback)
{
    float length2 = dot(v, v);
    float3 _1381;
    if (length2 > 9.9999996826552253889678874634872e-21)
    {
        _1381 = v * rsqrt(length2);
    }
    else
    {
        _1381 = fallback;
    }
    return _1381;
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread const float3& c)
{
    return select(pow((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

static inline __attribute__((always_inline))
float3 mappedNormal(thread const float3& n, thread const float3& sampleRGB, thread float3& world, thread float2& coord, thread float4& emissionNormal)
{
    float3 dx = dfdx(world);
    float3 dy = dfdy(world);
    float2 uvX = dfdx(coord);
    float2 uvY = dfdy(coord);
    float det = (uvX.x * uvY.y) - (uvX.y * uvY.x);
    if ((det * det) <= ((1.0000000133514319600180897396058e-10 * dot(uvX, uvX)) * dot(uvY, uvY)))
    {
        return n;
    }
    float3 du = ((dx * uvY.y) - (dy * uvX.y)) * sign(det);
    float3 dv = ((dy * uvX.x) - (dx * uvY.x)) * sign(det);
    float3 tangent = du - (n * dot(n, du));
    if (dot(tangent, tangent) <= (1.0000000133514319600180897396058e-10 * dot(du, du)))
    {
        return n;
    }
    tangent = fast::normalize(tangent);
    float3 bitangent = cross(n, tangent);
    float handedness = dot(bitangent, dv);
    if ((handedness * handedness) <= (1.0000000133514319600180897396058e-10 * dot(dv, dv)))
    {
        return n;
    }
    float3 local = (sampleRGB * 2.0) - float3(1.0);
    float3 _1931 = local;
    float2 _1933 = _1931.xy * emissionNormal.w;
    local.x = _1933.x;
    local.y = _1933.y;
    float3 param = ((tangent * local.x) + ((bitangent * sign(handedness)) * local.y)) + (n * local.z);
    float3 param_1 = n;
    return unitOr(param, param_1);
}

static inline __attribute__((always_inline))
float hash21(thread const float2& p)
{
    float3 a = fract(p.xyx * float3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
    a += float3(dot(a, a.yzx + float3(33.3300018310546875)));
    return fract((a.x + a.y) * a.z);
}

static inline __attribute__((always_inline))
float _noise2(thread const float2& p)
{
    float2 q = floor(p);
    float2 f = fract(p);
    f = (f * f) * (float2(3.0) - (f * 2.0));
    float2 param = q;
    float2 param_1 = q + float2(1.0, 0.0);
    float2 param_2 = q + float2(0.0, 1.0);
    float2 param_3 = q + float2(1.0);
    return mix(mix(hash21(param), hash21(param_1), f.x), mix(hash21(param_2), hash21(param_3), f.x), f.y);
}

static inline __attribute__((always_inline))
float cloudCover(thread const float2& xz, thread const float& time, thread const float4& layer, thread const float4& motion)
{
    float2 p = (xz - (motion.xy * time)) / float2(motion.z);
    float2 param = p;
    float2 param_1 = (p * 2.0299999713897705078125) + float2(7.099999904632568359375);
    float2 param_2 = (p * 4.110000133514404296875) + float2(2.2999999523162841796875);
    float n = ((0.5 * _noise2(param)) + (0.300000011920928955078125 * _noise2(param_1))) + (0.20000000298023223876953125 * _noise2(param_2));
    return smoothstep((1.0 - layer.z) - 0.119999997317790985107421875, (1.0 - layer.z) + 0.119999997317790985107421875, n);
}

static inline __attribute__((always_inline))
float cloudShadow(thread const float3& p, thread const float3& l, thread const float& time, thread const float4& layer, thread const float4& motion)
{
    bool _990 = layer.y <= 0.0;
    bool _997;
    if (!_990)
    {
        _997 = motion.w <= 0.0;
    }
    else
    {
        _997 = _990;
    }
    bool _1004;
    if (!_997)
    {
        _1004 = l.y <= 0.00999999977648258209228515625;
    }
    else
    {
        _1004 = _997;
    }
    if (_1004)
    {
        return 1.0;
    }
    float t = ((layer.x + (0.5 * layer.y)) - p.y) / l.y;
    if (t <= 0.0)
    {
        return 1.0;
    }
    float2 param = p.xz + (l.xz * t);
    float param_1 = time;
    float4 param_2 = layer;
    float4 param_3 = motion;
    float depth = (((cloudCover(param, param_1, param_2, param_3) * layer.w) * layer.y) * 0.60000002384185791015625) / l.y;
    return mix(1.0, exp(-depth), motion.w);
}

static inline __attribute__((always_inline))
float visibility(thread const float3& p, texture2d<float> shadowMap, sampler shadowMapSmplr)
{
    float2 edge = fast::min(p.xy, float2(1.0) - p.xy);
    float fade = smoothstep(0.0, 0.064999997615814208984375, fast::min(edge.x, edge.y));
    bool _266 = fade == 0.0;
    bool _273;
    if (!_266)
    {
        _273 = p.z < 0.0;
    }
    else
    {
        _273 = _266;
    }
    bool _280;
    if (!_273)
    {
        _280 = p.z > 1.0;
    }
    else
    {
        _280 = _273;
    }
    if (_280)
    {
        return 1.0;
    }
    float2 d = float2(0.7799999713897705078125) / float2(int2(shadowMap.get_width(), shadowMap.get_height()));
    float z = p.z - 0.00023999999393709003925323486328125;
    float v = step(z, shadowMap.sample(shadowMapSmplr, p.xy).x);
    float2 a = d * float2(0.5299999713897705078125, 1.230000019073486328125);
    float2 b = d * float2(1.230000019073486328125, -0.5299999713897705078125);
    v += (step(z, shadowMap.sample(shadowMapSmplr, (p.xy + a)).x) + step(z, shadowMap.sample(shadowMapSmplr, (p.xy - a)).x));
    v += (step(z, shadowMap.sample(shadowMapSmplr, (p.xy + b)).x) + step(z, shadowMap.sample(shadowMapSmplr, (p.xy - b)).x));
    return mix(1.0, v * 0.20000000298023223876953125, fade);
}

static inline __attribute__((always_inline))
float cascadeVisibility(thread const int& i, thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_381)
{
    float texel = v_381.cascadeTexels[i];
    float count = v_381.cascadeView.w;
    float size = float(int2(shadowMap.get_width(), shadowMap.get_height()).y);
    float radius = fast::max(v_381.cascadeSettings.y / (texel * size), 1.5 / size);
    float4x4 m = v_381.cascadeMatrices[i];
    float4 c = m * float4(p + (n * (1.39999997615814208984375 * texel)), 1.0);
    float3 ex = (m * float4(dpdx, 0.0)).xyz;
    float3 ey = (m * float4(dpdy, 0.0)).xyz;
    float2 ux = ex.xy * 0.5;
    float2 uy = ey.xy * 0.5;
    float2 uv = (c.xy * 0.5) + float2(0.5);
    uv.y = 1.0 - uv.y;
    ux.y = -ux.y;
    uy.y = -uy.y;
    float det = (ux.x * uy.y) - (ux.y * uy.x);
    float2 _492;
    if (abs(det) > 9.9999998245167004418121337039338e-15)
    {
        _492 = float2((ex.z * uy.y) - (ey.z * ux.y), (ey.z * ux.x) - (ex.z * uy.x)) / float2(det);
    }
    else
    {
        _492 = float2(0.0);
    }
    float2 slope = _492;
    float limit = (((4.0 * radius) * texel) * size) / v_381.cascadeDepths[i];
    float z = (c.z - ((0.60000002384185791015625 * texel) / v_381.cascadeDepths[i])) - fast::min(length(slope) / size, limit);
    float2 lo = float2(0.5 / size);
    float2 hi = float2(1.0) - lo;
    float v = 0.0;
    for (int k = 0; k < 12; k++)
    {
        float2 offset = _611[k] * radius;
        float2 q = fast::clamp(uv + offset, lo, hi);
        float plane = z + fast::clamp(dot(slope, offset), -limit, limit);
        v += step(plane, shadowMap.sample(shadowMapSmplr, float2((float(i) + q.x) / count, q.y), level(0.0)).x);
    }
    return v / 12.0;
}

static inline __attribute__((always_inline))
float cascadedVisibility(thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_381, thread float4& camera)
{
    float depth = dot(p - camera.xyz, v_381.cascadeView.xyz);
    int count = int(v_381.cascadeView.w);
    float previous = v_381.cascadeSettings.w;
    float _727;
    float _747;
    for (int i = 0; i < 4; i++)
    {
        if (i >= count)
        {
            break;
        }
        float split = v_381.cascadeSplits[i];
        if (depth <= split)
        {
            int param = i;
            float3 param_1 = p;
            float3 param_2 = n;
            float3 param_3 = dpdx;
            float3 param_4 = dpdy;
            float v = cascadeVisibility(param, param_1, param_2, param_3, param_4, shadowMap, shadowMapSmplr, v_381);
            float band = (split - previous) * v_381.cascadeSettings.x;
            if (band > 0.0)
            {
                _727 = smoothstep(split - band, split, depth);
            }
            else
            {
                _727 = 0.0;
            }
            float f = _727;
            if (f > 0.0)
            {
                if ((i + 1) < count)
                {
                    int param_5 = i + 1;
                    float3 param_6 = p;
                    float3 param_7 = n;
                    float3 param_8 = dpdx;
                    float3 param_9 = dpdy;
                    _747 = cascadeVisibility(param_5, param_6, param_7, param_8, param_9, shadowMap, shadowMapSmplr, v_381);
                }
                else
                {
                    _747 = 1.0;
                }
                v = mix(v, _747, f);
            }
            return v;
        }
        previous = split;
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float contactShadow(thread const float3& p, thread const float3& n, thread const float3& l, constant LocalLighting& v_381, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr)
{
    float reach = v_381.cascadeSettings.z;
    bool _777 = reach <= 0.0;
    bool _785;
    if (!_777)
    {
        _785 = dot(n, l) <= 0.0;
    }
    else
    {
        _785 = _777;
    }
    if (_785)
    {
        return 1.0;
    }
    float3 start = p + (n * (0.0199999995529651641845703125 * reach));
    for (int k = 1; k <= 8; k++)
    {
        float3 q = start + (l * ((reach * float(k)) / 8.0));
        float4 clip = v_381.cameraViewProjection * float4(q, 1.0);
        if (clip.w <= 0.0)
        {
            break;
        }
        float3 ndc = clip.xyz / float3(clip.w);
        bool _843 = any(abs(ndc.xy) > float2(1.0));
        bool _850;
        if (!_843)
        {
            _850 = ndc.z < 0.0;
        }
        else
        {
            _850 = _843;
        }
        bool _857;
        if (!_850)
        {
            _857 = ndc.z > 1.0;
        }
        else
        {
            _857 = _850;
        }
        if (_857)
        {
            break;
        }
        float2 uv = (ndc.xy * 0.5) + float2(0.5);
        uv.y = 1.0 - uv.y;
        float d = sceneDepth.sample(sceneDepthSmplr, uv, level(0.0)).x;
        if (d >= ndc.z)
        {
            continue;
        }
        float4 hit = v_381.cameraInverse * float4(ndc.xy, d, 1.0);
        float _896 = hit.w;
        float4 _897 = hit;
        float3 _900 = _897.xyz / float3(_896);
        hit.x = _900.x;
        hit.y = _900.y;
        hit.z = _900.z;
        float gap = distance(camera.xyz, q) - distance(camera.xyz, hit.xyz);
        if ((gap > (0.00999999977648258209228515625 * reach)) && (gap < reach))
        {
            return float(k - 1) / 8.0;
        }
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float sunVisibility(thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_381, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, thread float3& shadowCoord)
{
    float3 param = world;
    float3 param_1 = fast::normalize(sun.xyz);
    float param_2 = camera.w;
    float4 param_3 = v_381.cloudLayer;
    float4 param_4 = v_381.cloudMotion;
    float clouds = cloudShadow(param, param_1, param_2, param_3, param_4);
    if (v_381.cascadeView.w < 0.5)
    {
        float3 param_5 = shadowCoord;
        return visibility(param_5, shadowMap, shadowMapSmplr) * clouds;
    }
    float3 l = fast::normalize(sun.xyz);
    float3 _1104;
    if (dot(n, l) < 0.0)
    {
        _1104 = -n;
    }
    else
    {
        _1104 = n;
    }
    float3 b = _1104;
    float3 param_6 = world;
    float3 param_7 = b;
    float3 param_8 = dpdx;
    float3 param_9 = dpdy;
    float3 param_10 = world;
    float3 param_11 = b;
    float3 param_12 = l;
    return (cascadedVisibility(param_6, param_7, param_8, param_9, shadowMap, shadowMapSmplr, v_381, camera) * contactShadow(param_10, param_11, param_12, v_381, camera, sceneDepth, sceneDepthSmplr)) * clouds;
}

static inline __attribute__((always_inline))
float3 directBrdf(thread const float3& base, thread const float& metallic, thread const float& roughness, thread const float3& n, thread const float3& v, thread const float3& l)
{
    float3 param = v + l;
    float3 param_1 = n;
    float3 h = unitOr(param, param_1);
    float nl = fast::clamp(dot(n, l), 0.0, 1.0);
    float nv = fast::clamp(dot(n, v), 0.0, 1.0);
    float nh = fast::clamp(dot(n, h), 0.0, 1.0);
    float vh = fast::clamp(dot(v, h), 0.0, 1.0);
    float alpha = roughness * roughness;
    float a2 = alpha * alpha;
    float f = (1.0 - (nh * nh)) + ((a2 * nh) * nh);
    float distribution = a2 / ((3.1415927410125732421875 * f) * f);
    float smith = (nl * sqrt(((nv * nv) * (1.0 - a2)) + a2)) + (nv * sqrt(((nl * nl) * (1.0 - a2)) + a2));
    float _2043;
    if (smith > 0.0)
    {
        _2043 = distribution * (0.5 / smith);
    }
    else
    {
        _2043 = 0.0;
    }
    float specular = _2043;
    float schlick = pow(1.0 - vh, 5.0);
    float3 dielectric = mix(base / float3(3.1415927410125732421875), float3(specular), float3(0.039999999105930328369140625 + (0.959999978542327880859375 * schlick)));
    float3 metal = mix(base, float3(1.0), float3(schlick)) * specular;
    return mix(dielectric, metal, float3(metallic)) * (3.1415927410125732421875 * nl);
}

static inline __attribute__((always_inline))
float4 lightTexel(thread const int& index, texture2d<float> localLightData, sampler localLightDataSmplr)
{
    return localLightData.read(uint2(int2(index & 255, index >> 8)), 0);
}

static inline __attribute__((always_inline))
int pointFace(thread const float3& ray)
{
    float3 a = abs(ray);
    bool _1400 = a.x >= a.y;
    bool _1408;
    if (_1400)
    {
        _1408 = a.x >= a.z;
    }
    else
    {
        _1408 = _1400;
    }
    if (_1408)
    {
        return (ray.x >= 0.0) ? 0 : 1;
    }
    if (a.y >= a.z)
    {
        return (ray.y >= 0.0) ? 2 : 3;
    }
    return (ray.z >= 0.0) ? 4 : 5;
}

static inline __attribute__((always_inline))
float localVisibility(thread const int& slot, thread const bool& spot, thread const float3& position, thread const float3& l, thread const float& distanceToLight, thread const float& outerCos, constant LocalLighting& v_381, thread float3& world, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal)
{
    float2 size = float2(int2(localShadowMap.get_width(), localShadowMap.get_height()));
    float2 tile = size / float2(6.0, 4.0);
    float footprint = (2.0 * distanceToLight) / tile.x;
    if (spot)
    {
        footprint *= fast::min(1.0, sqrt(fast::max(0.0, 1.0 - (outerCos * outerCos))) / fast::max(0.001000000047497451305389404296875, outerCos));
    }
    float3 param = surfaceNormal;
    float3 param_1 = float3(0.0, 1.0, 0.0);
    float3 normal = unitOr(param, param_1);
    float nl = dot(normal, l);
    if (nl < 0.0)
    {
        normal = -normal;
    }
    float3 receiver = world + (((normal * sqrt(fast::max(0.0, 1.0 - (nl * nl)))) + (l * 0.125)) * footprint);
    int _1515;
    if (spot)
    {
        _1515 = 0;
    }
    else
    {
        float3 param_2 = receiver - position;
        _1515 = pointFace(param_2);
    }
    int face = _1515;
    float4 clip = v_381.localMatrices[(6 * slot) + face] * float4(receiver, 1.0);
    if (clip.w <= 0.0)
    {
        return 1.0;
    }
    float3 p = clip.xyz / float3(clip.w);
    bool _1553 = p.z < 0.0;
    bool _1560;
    if (!_1553)
    {
        _1560 = p.z > 1.0;
    }
    else
    {
        _1560 = _1553;
    }
    bool _1571;
    if (!_1560)
    {
        _1571 = any(abs(p.xy) > float2(1.000010013580322265625));
    }
    else
    {
        _1571 = _1560;
    }
    if (_1571)
    {
        return 1.0;
    }
    float2 uv = (p.xy * 0.5) + float2(0.5);
    uv.y = 1.0 - uv.y;
    float2 texel = (uv * tile) - float2(0.5);
    float2 first = floor(texel) + float2(0.5);
    float2 origin = tile * float2(float(face), float(slot));
    float2 lo = (origin + fast::clamp(first, float2(0.5), tile - float2(0.5))) / size;
    float2 hi = (origin + fast::clamp(first + float2(1.0), float2(0.5), tile - float2(0.5))) / size;
    float2 f = fract(texel);
    float z = p.z - 4.9999999873762135393917560577393e-07;
    float a = step(z, localShadowMap.sample(localShadowMapSmplr, lo, level(0.0)).x);
    float b = step(z, localShadowMap.sample(localShadowMapSmplr, float2(hi.x, lo.y), level(0.0)).x);
    float c = step(z, localShadowMap.sample(localShadowMapSmplr, float2(lo.x, hi.y), level(0.0)).x);
    float d = step(z, localShadowMap.sample(localShadowMapSmplr, hi, level(0.0)).x);
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

static inline __attribute__((always_inline))
float2 innerTile(thread const float2& uv, thread const float& pitch)
{
    return (float2(1.0) + (uv * (pitch - 2.0))) / float2(pitch);
}

static inline __attribute__((always_inline))
float2 environmentFace(thread const float3& direction, thread const float& pitch, constant LocalLighting& v_381)
{
    float c = v_381.localLights[0].z;
    float s = v_381.localLights[0].w;
    float3 d = float3((c * direction.x) - (s * direction.z), direction.y, (s * direction.x) + (c * direction.z));
    float3 param = d;
    int face = pointFace(param);
    float2 st;
    if (face < 2)
    {
        float _2138;
        if (face == 0)
        {
            _2138 = -d.z;
        }
        else
        {
            _2138 = d.z;
        }
        st = float2(_2138, -d.y) / float2(abs(d.x));
    }
    else
    {
        if (face < 4)
        {
            float _2166;
            if (face == 2)
            {
                _2166 = d.z;
            }
            else
            {
                _2166 = -d.z;
            }
            st = float2(d.x, _2166) / float2(abs(d.y));
        }
        else
        {
            float _2185;
            if (face == 4)
            {
                _2185 = d.x;
            }
            else
            {
                _2185 = -d.x;
            }
            st = float2(_2185, -d.y) / float2(abs(d.z));
        }
    }
    float2 param_1 = (st * 0.5) + float2(0.5);
    float param_2 = pitch;
    return float2(float(face), 0.0) + innerTile(param_1, param_2);
}

static inline __attribute__((always_inline))
float3 indirectLight(thread const float3& base, thread const float& metallic, thread const float& roughness, thread const float& ao, thread const float3& n, thread const float3& v, thread float3& reflection, constant LocalLighting& v_381, texture2d<float> environmentMap, sampler environmentMapSmplr)
{
    float intensity = v_381.localLights[0].y;
    reflection = float3(0.0);
    if (intensity < 0.0)
    {
        return ((base * 0.119999997317790985107421875) * (1.0 - metallic)) * ao;
    }
    if (intensity == 0.0)
    {
        return float3(0.0);
    }
    float pitch = float(int2(environmentMap.get_width(), environmentMap.get_height()).x) / 6.0;
    float3 param = n;
    float param_1 = pitch;
    float2 diffuse = environmentFace(param, param_1, v_381);
    float3 irradianceOverPi = environmentMap.sample(environmentMapSmplr, ((diffuse + float2(0.0, 6.0)) / float2(6.0, 8.0)), level(0.0)).xyz;
    float3 param_2 = reflect(-v, n);
    float param_3 = pitch;
    float2 mirror = environmentFace(param_2, param_3, v_381);
    float row = roughness * 5.0;
    float2 lo = mirror + float2(0.0, floor(row));
    float2 hi = mirror + float2(0.0, ceil(row));
    float3 prefiltered = mix(environmentMap.sample(environmentMapSmplr, (lo / float2(6.0, 8.0)), level(0.0)).xyz, environmentMap.sample(environmentMapSmplr, (hi / float2(6.0, 8.0)), level(0.0)).xyz, float3(fract(row)));
    float2 param_4 = float2(fast::clamp(dot(n, v), 0.0, 1.0), roughness);
    float param_5 = pitch;
    float2 lut = innerTile(param_4, param_5);
    float2 ab = environmentMap.sample(environmentMapSmplr, ((lut + float2(0.0, 7.0)) / float2(6.0, 8.0)), level(0.0)).xy;
    float3 f0 = mix(float3(0.039999999105930328369140625), base, float3(metallic));
    float3 f = (f0 * ab.x) + float3(ab.y);
    reflection = (prefiltered * (ao * intensity)) * f;
    return reflection + ((((irradianceOverPi * (ao * intensity)) * base) * (1.0 - metallic)) * (float3(1.0) - f));
}

static inline __attribute__((always_inline))
int debugView(thread float4& surfaceMode)
{
    return int(surfaceMode.w);
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
int debugDraw(thread float4& surfaceMode)
{
    return int(surfaceMode.z);
}

static inline __attribute__((always_inline))
float4 debugPixel(thread const int& view, thread const float3& base, thread const float3& n, thread const float& roughness, thread const float3& direct, thread const float3& indirect, thread const float3& reflection, thread const float& shadow, thread float4& camera, thread float3& world, thread float4& surfaceMode)
{
    float3 c = float3(0.0);
    if (view == 1)
    {
        float3 param = base;
        float3 _1704 = linearToSrgb(param);
        c = _1704;
    }
    else
    {
        if (view == 2)
        {
            c = fast::clamp((n * 0.5) + float3(0.5), float3(0.0), float3(1.0));
        }
        else
        {
            if (view == 3)
            {
                c = float3(roughness);
            }
            else
            {
                if (view == 4)
                {
                    c = float3(fast::clamp(1.0 - (log2(1.0 + distance(world, camera.xyz)) / 10.00140857696533203125), 0.0, 1.0));
                }
                else
                {
                    if (view == 5)
                    {
                        uint id = (uint(debugDraw(surfaceMode) + 1) * 10368889u) & 16777215u;
                        c = float3(float(id >> uint(16)), float((id >> uint(8)) & 255u), float(id & 255u)) / float3(255.0);
                    }
                    else
                    {
                        if (view == 6)
                        {
                            float3 param_1 = direct;
                            float3 _1777 = linearToSrgb(param_1);
                            c = _1777;
                        }
                        else
                        {
                            if (view == 7)
                            {
                                float3 param_2 = indirect;
                                float3 _1785 = linearToSrgb(param_2);
                                c = _1785;
                            }
                            else
                            {
                                if (view == 8)
                                {
                                    float3 param_3 = reflection;
                                    float3 _1793 = linearToSrgb(param_3);
                                    c = _1793;
                                }
                                else
                                {
                                    if (view == 9)
                                    {
                                        c = float3(shadow);
                                    }
                                    else
                                    {
                                        return float4(0.01568627543747425079345703125, 0.01568627543747425079345703125, 0.01568627543747425079345703125, 0.0);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    return float4(c, 1.0);
}

static inline __attribute__((always_inline))
float3 hazeColor(thread const float& light, thread float4& sun, thread float4& fog)
{
    float _2367;
    if (dot(sun.xyz, sun.xyz) > 9.9999996826552253889678874634872e-21)
    {
        _2367 = 0.7400000095367431640625 * (1.0 - pow(light, 4.0));
    }
    else
    {
        _2367 = 0.0;
    }
    float away = _2367;
    return mix(fog.xyz, float3(0.5299999713897705078125, 0.644999980926513671875, 0.727999985218048095703125), float3(away));
}

static inline __attribute__((always_inline))
float3 applyHaze(thread const float3& c, thread float4& camera, thread float3& world, thread float4& sun, thread float4& fog)
{
    if (fog.w <= 0.0)
    {
        return c;
    }
    float3 path = world - camera.xyz;
    float dist = length(path);
    float light = fast::max(0.0, dot(path / float3(fast::max(dist, 0.001000000047497451305389404296875)), sun.xyz));
    float air = 1.0 - exp(((-fog.w) * fast::max(0.0, dist - 3.0)) * (0.86000001430511474609375 + (0.14000000059604644775390625 * fast::clamp(1.0 - (world.y * 0.0500000007450580596923828125), 0.0, 1.0))));
    float param = light;
    float3 airColor = hazeColor(param, sun, fog);
    airColor += (float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((0.4199999868869781494140625 * pow(light, 38.0)) + (0.2899999916553497314453125 * pow(light, 7.0))));
    float3 param_1 = airColor;
    return mix(c, srgbToLinear(param_1), float3(air));
}

static inline __attribute__((always_inline))
float4 physicalColor(texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_381, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, thread float3& shadowCoord, thread float4& fog, texture2d<float> localLightData, sampler localLightDataSmplr, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal, thread float4& surfaceMode, thread float2& coord, thread float4& emissionNormal, texture2d<float> environmentMap, sampler environmentMapSmplr, thread float4& baseFactor, thread float4& albedo, thread float4& metalRoughOcclusion, thread float4& mapRegion, texture2d<float> atlas, sampler atlasSmplr, thread float3& screenPosition)
{
    float4 base = baseFactor * albedo;
    float3 emission = emissionNormal.xyz;
    float3 orm = float3(1.0);
    float3 param = surfaceNormal;
    float3 param_1 = float3(0.0, 1.0, 0.0);
    float3 n = unitOr(param, param_1);
    float3 dpdx = dfdx(world);
    float3 dpdy = dfdy(world);
    if (metalRoughOcclusion.w > 0.5)
    {
        float2 tile = mapRegion.zw * 0.5;
        float2 edge = float2(0.5) / float2(int2(atlas.get_width(), atlas.get_height()));
        float2 uv = mapRegion.xy + fast::clamp(coord * tile, edge, fast::max(edge, tile - edge));
        float4 colorMap = atlas.sample(atlasSmplr, uv);
        float3 param_2 = colorMap.xyz;
        base *= float4(srgbToLinear(param_2), colorMap.w);
        float3 param_3 = n;
        float3 param_4 = atlas.sample(atlasSmplr, (uv + float2(tile.x, 0.0))).xyz;
        n = mappedNormal(param_3, param_4, world, coord, emissionNormal);
        orm = atlas.sample(atlasSmplr, (uv + float2(0.0, tile.y))).xyz;
        float3 param_5 = atlas.sample(atlasSmplr, (uv + tile)).xyz;
        emission *= srgbToLinear(param_5);
    }
    float metallic = fast::clamp(metalRoughOcclusion.x * orm.z, 0.0, 1.0);
    float roughness = fast::clamp(metalRoughOcclusion.y * orm.y, 0.04500000178813934326171875, 1.0);
    float ao = mix(1.0, orm.x, metalRoughOcclusion.z);
    float3 shadedBase = base.xyz;
    float3 param_6 = camera.xyz - world;
    float3 param_7 = n;
    float3 v = unitOr(param_6, param_7);
    float3 param_8 = sun.xyz;
    float3 param_9 = float3(0.0);
    float3 l = unitOr(param_8, param_9);
    float3 param_10 = surfaceNormal;
    float3 param_11 = n;
    float3 param_12 = unitOr(param_10, param_11);
    float3 param_13 = dpdx;
    float3 param_14 = dpdy;
    float shadow = sunVisibility(param_12, param_13, param_14, shadowMap, shadowMapSmplr, v_381, camera, sceneDepth, sceneDepthSmplr, world, sun, shadowCoord);
    float3 param_15 = shadedBase;
    float param_16 = metallic;
    float param_17 = roughness;
    float3 param_18 = n;
    float3 param_19 = v;
    float3 param_20 = l;
    float3 direct = directBrdf(param_15, param_16, param_17, param_18, param_19, param_20) * shadow;
    int first = 0;
    int count = 0;
    if (v_381.localLights[0].x > 0.5)
    {
        float4 grid = v_381.localLights[1];
        float4 slices = v_381.localLights[2];
        float2 ndc = screenPosition.xy / float2(screenPosition.z);
        int2 tile_1 = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), grid.xy - float2(1.0)));
        float range = length(world - camera.xyz);
        int _2672;
        if (range <= slices.x)
        {
            _2672 = 0;
        }
        else
        {
            _2672 = int(floor(log(range / slices.x) * slices.y));
        }
        int slice = _2672;
        if (slice < int(grid.z))
        {
            int cluster = (((slice * int(grid.y)) + tile_1.y) * int(grid.x)) + tile_1.x;
            int param_21 = int(grid.w) + (cluster / 2);
            float4 ranges = lightTexel(param_21, localLightData, localLightDataSmplr);
            float2 _2723;
            if ((cluster & 1) == 0)
            {
                _2723 = ranges.xy;
            }
            else
            {
                _2723 = ranges.zw;
            }
            float2 entry = _2723;
            first = int(entry.x);
            count = int(entry.y);
        }
    }
    for (int k = 0; k < count; k++)
    {
        int item = first + k;
        int param_22 = int(v_381.localLights[2].z) + (item / 4);
        int i = int(lightTexel(param_22, localLightData, localLightDataSmplr)[item & 3]);
        int offset = 4 * i;
        int param_23 = offset;
        float4 source = lightTexel(param_23, localLightData, localLightDataSmplr);
        int param_24 = offset + 1;
        float4 intensity = lightTexel(param_24, localLightData, localLightDataSmplr);
        if (!any(intensity.xyz > float3(0.0)))
        {
            continue;
        }
        float3 delta = source.xyz - world;
        float d2 = dot(delta, delta);
        float r2 = source.w * source.w;
        if ((d2 <= 9.9999996826552253889678874634872e-21) || (d2 >= r2))
        {
            continue;
        }
        float3 toward = delta * rsqrt(d2);
        if (dot(n, toward) <= 0.0)
        {
            continue;
        }
        float ratio = d2 / r2;
        float cutoff = fast::max(0.0, 1.0 - (ratio * ratio));
        float attenuation = (cutoff * cutoff) / fast::max(d2, 9.9999997473787516355514526367188e-05);
        bool spot = intensity.w > 0.5;
        int param_25 = offset + 2;
        float4 cone = lightTexel(param_25, localLightData, localLightDataSmplr);
        int param_26 = offset + 3;
        float4 settings = lightTexel(param_26, localLightData, localLightDataSmplr);
        if (spot)
        {
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w)
            {
                continue;
            }
            if (settings.x > cone.w)
            {
                attenuation *= smoothstep(cone.w, settings.x, angle);
            }
        }
        if (settings.y > 0.5)
        {
            int param_27 = int(settings.y) - 1;
            bool param_28 = spot;
            float3 param_29 = source.xyz;
            float3 param_30 = toward;
            float param_31 = sqrt(d2);
            float param_32 = cone.w;
            attenuation *= localVisibility(param_27, param_28, param_29, param_30, param_31, param_32, v_381, world, localShadowMap, localShadowMapSmplr, surfaceNormal);
        }
        float3 param_33 = shadedBase;
        float param_34 = metallic;
        float param_35 = roughness;
        float3 param_36 = n;
        float3 param_37 = v;
        float3 param_38 = toward;
        direct += ((directBrdf(param_33, param_34, param_35, param_36, param_37, param_38) * intensity.xyz) * (attenuation / 3.1415927410125732421875));
    }
    float3 param_39 = shadedBase;
    float param_40 = metallic;
    float param_41 = roughness;
    float param_42 = ao;
    float3 param_43 = n;
    float3 param_44 = v;
    float3 param_45;
    float3 _2947 = indirectLight(param_39, param_40, param_41, param_42, param_43, param_44, param_45, v_381, environmentMap, environmentMapSmplr);
    float3 reflection = param_45;
    float3 ambient = _2947;
    int view = debugView(surfaceMode);
    if (view != 0)
    {
        int param_46 = view;
        float3 param_47 = base.xyz;
        float3 param_48 = n;
        float param_49 = roughness;
        float3 param_50 = direct * sun.w;
        float3 param_51 = (ambient - reflection) * sun.w;
        float3 param_52 = reflection * sun.w;
        float param_53 = shadow;
        return debugPixel(param_46, param_47, param_48, param_49, param_50, param_51, param_52, param_53, camera, world, surfaceMode);
    }
    float3 param_54 = (direct + ambient) + emission;
    float3 radiance = applyHaze(param_54, camera, world, sun, fog) * sun.w;
    if (surfaceMode.y > 0.5)
    {
        return float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), base.w);
    }
    float3 param_55 = radiance;
    float3 _3015 = linearToSrgb(param_55);
    return float4(_3015, base.w);
}

static inline __attribute__((always_inline))
float3 sky(thread const float3& dir, thread const float& light, thread float4& camera, thread float4& fog)
{
    float up = fast::max(dir.y, 0.0);
    float3 c = mix(fog.xyz, float3(0.23000000417232513427734375, 0.5299999713897705078125, 0.7400000095367431640625), float3(smoothstep(0.0, 0.540000021457672119140625, up)));
    c = mix(c, float3(0.104999996721744537353515625, 0.2750000059604644775390625, 0.519999980926513671875), float3(smoothstep(0.4600000083446502685546875, 1.0, up)));
    float halo = pow(light, 9.0);
    c += (float3(0.38999998569488525390625, 0.20499999821186065673828125, 0.0350000001490116119384765625) * halo);
    float2 st = (dir.xz * (1.64999997615814208984375 / (up + 0.085000000894069671630859375))) + float2(camera.w * 0.0089999996125698089599609375, 0.0);
    float2 param = st;
    float2 param_1 = st * 2.150000095367431640625;
    float2 param_2 = st * 5.19999980926513671875;
    float cloud = ((0.550000011920928955078125 * _noise2(param)) + (0.2899999916553497314453125 * _noise2(param_1))) + (0.1599999964237213134765625 * _noise2(param_2));
    float cover = smoothstep(0.4799999892711639404296875, 0.7200000286102294921875, cloud) * smoothstep(0.014999999664723873138427734375, 0.189999997615814208984375, up);
    float3 cloudTint = mix(float3(1.0, 0.903999984264373779296875, 0.765999972820281982421875), float3(0.606000006198883056640625, 0.6549999713897705078125, 0.732999980449676513671875), float3(smoothstep(0.540000021457672119140625, 0.75, cloud)));
    c = mix(c, cloudTint + (float3(0.2800000011920928955078125, 0.15199999511241912841796875, 0.02500000037252902984619140625) * halo), float3(cover * 0.85000002384185791015625));
    c += (float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((pow(light, 74.0) * 0.550000011920928955078125) + (0.62000000476837158203125 * pow(light, 580.0))));
    return c + (float3(2.0) * smoothstep(0.99965000152587890625, 0.999779999256134033203125, light));
}

static inline __attribute__((always_inline))
float3 grade(thread float3& c, thread const float2& ndc, thread float4& sun)
{
    c *= sun.w;
    float3 toe = fast::max(float3(0.0), c - float3(0.680000007152557373046875));
    c = fast::min(c, float3(0.680000007152557373046875)) + ((toe * 0.3400000035762786865234375) / (toe + float3(0.3400000035762786865234375)));
    c = ((c - float3(0.430000007152557373046875)) * 1.105000019073486328125) + float3(0.430000007152557373046875);
    c = mix(float3(dot(c, float3(0.23999999463558197021484375, 0.670000016689300537109375, 0.0900000035762786865234375))), c, float3(1.11000001430511474609375));
    c += (float3(0.01200000010430812835693359375, 0.02099999971687793731689453125, 0.0460000000894069671630859375) * (1.0 - smoothstep(0.0, 0.519999980926513671875, c.z)));
    return c * (1.0 - (0.104999996721744537353515625 * dot(ndc, ndc)));
}

fragment main0_out main0(main0_in in [[stage_in]], constant LocalLighting& v_381 [[buffer(0)]], texture2d<float> atlas [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localShadowMap [[texture(2)]], texture2d<float> environmentMap [[texture(3)]], texture2d<float> localLightData [[texture(4)]], texture2d<float> sceneDepth [[texture(5)]], sampler atlasSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localShadowMapSmplr [[sampler(2)]], sampler environmentMapSmplr [[sampler(3)]], sampler localLightDataSmplr [[sampler(4)]], sampler sceneDepthSmplr [[sampler(5)]])
{
    main0_out out = {};
    float kind = in.surfaceMode.x;
    if (kind == 8.0)
    {
        out.pixel = physicalColor(shadowMap, shadowMapSmplr, v_381, in.camera, sceneDepth, sceneDepthSmplr, in.world, in.sun, in.shadowCoord, in.fog, localLightData, localLightDataSmplr, localShadowMap, localShadowMapSmplr, in.surfaceNormal, in.surfaceMode, in.coord, in.emissionNormal, environmentMap, environmentMapSmplr, in.baseFactor, in.albedo, in.metalRoughOcclusion, in.mapRegion, atlas, atlasSmplr, in.screenPosition);
        return out;
    }
    float3 path = in.world - in.camera.xyz;
    float dist = fast::max(0.001000000047497451305389404296875, length(path));
    float3 ray = path / float3(dist);
    float light = fast::max(0.0, dot(ray, in.sun.xyz));
    float2 ndc = in.screenPosition.xy / float2(in.screenPosition.z);
    int view = debugView(in.surfaceMode);
    if (kind == 7.0)
    {
        float4 _3070;
        if (view == 0)
        {
            float3 param = ray;
            float param_1 = light;
            float3 param_2 = sky(param, param_1, in.camera, in.fog);
            float2 param_3 = ndc;
            float3 _3081 = grade(param_2, param_3, in.sun);
            _3070 = float4(_3081, 1.0);
        }
        else
        {
            float4 _3092;
            if ((view == 5) || (view > 9))
            {
                int param_4 = view;
                float3 param_5 = float3(0.0);
                float3 param_6 = float3(0.0);
                float param_7 = 1.0;
                float3 param_8 = float3(0.0);
                float3 param_9 = float3(0.0);
                float3 param_10 = float3(0.0);
                float param_11 = 1.0;
                _3092 = debugPixel(param_4, param_5, param_6, param_7, param_8, param_9, param_10, param_11, in.camera, in.world, in.surfaceMode);
            }
            else
            {
                _3092 = float4(0.0, 0.0, 0.0, 1.0);
            }
            _3070 = _3092;
        }
        out.pixel = _3070;
        return out;
    }
    float4 base = in.albedo * atlas.sample(atlasSmplr, in.coord);
    float3 n = fast::normalize(in.surfaceNormal);
    float3 h = fast::normalize(in.sun.xyz - ray);
    float3 rgb = base.xyz;
    float3 param_12 = n;
    float3 param_13 = dfdx(in.world);
    float3 param_14 = dfdy(in.world);
    float shadow = sunVisibility(param_12, param_13, param_14, shadowMap, shadowMapSmplr, v_381, in.camera, sceneDepth, sceneDepthSmplr, in.world, in.sun, in.shadowCoord);
    float daylight = fast::max(0.0, dot(n, in.sun.xyz));
    if (view != 0)
    {
        float3 skyTerm = mix(float3(0.3499999940395355224609375, 0.300000011920928955078125, 0.3400000035762786865234375), float3(0.670000016689300537109375, 0.773999989032745361328125, 0.9240000247955322265625), float3(0.5 + (0.5 * n.y)));
        float3 param_15 = rgb;
        float3 param_16 = fast::clamp(((rgb * float3(1.03999996185302734375, 0.660000026226043701171875, 0.31400001049041748046875)) * daylight) * shadow, float3(0.0), float3(1.0));
        float3 param_17 = fast::clamp(rgb * skyTerm, float3(0.0), float3(1.0));
        int param_18 = view;
        float3 param_19 = srgbToLinear(param_15);
        float3 param_20 = n;
        float param_21 = 1.0;
        float3 param_22 = srgbToLinear(param_16);
        float3 param_23 = srgbToLinear(param_17);
        float3 param_24 = float3(0.0);
        float param_25 = shadow;
        out.pixel = debugPixel(param_18, param_19, param_20, param_21, param_22, param_23, param_24, param_25, in.camera, in.world, in.surfaceMode);
        return out;
    }
    float time = in.camera.w;
    float2 plane = in.world.xz + (float2(0.370999991893768310546875, 1.03299999237060546875) * in.world.y);
    float2 param_26 = floor(plane * 24.0);
    float detail = hash21(param_26) - 0.5;
    float2 param_27 = plane * 2.400000095367431640625;
    float mottling = _noise2(param_27) - 0.5;
    float local = (1.0 + (0.09399999678134918212890625 * detail)) + (0.115000002086162567138671875 * mottling);
    float flashDist = length(in.world - in.pointSource.xyz);
    float heat = in.pointSource.w / (1.0 + ((flashDist * flashDist) * 0.10999999940395355224609375));
    float3 c;
    if (kind == 2.0)
    {
        float2 p = in.world.xz;
        float2 param_28 = (p * float2(1.89999997615814208984375, 9.0)) + float2(time * 0.550000011920928955078125, time * 0.87000000476837158203125);
        float wave = _noise2(param_28);
        float swell = sin(((p.y * 5.0) + (p.x * 2.099999904632568359375)) + (time * 2.400000095367431640625));
        float3 wn = fast::normalize(float3((0.070000000298023223876953125 * swell) + (0.14000000059604644775390625 * (wave - 0.5)), 1.0, (0.20999999344348907470703125 * (wave - 0.5)) + (0.0379999987781047821044921875 * swell)));
        float3 r = reflect(ray, wn);
        float fresnel = 0.14000000059604644775390625 + (0.7799999713897705078125 * pow(1.0 - fast::clamp(dot(wn, -ray), 0.0, 1.0), 3.0));
        float glint = pow(fast::max(dot(r, in.sun.xyz), 0.0), 138.0);
        c = mix(rgb * (0.62999999523162841796875 + (wave * 0.17000000178813934326171875)), mix(in.fog.xyz, float3(0.25, 0.4900000095367431640625, 0.61000001430511474609375), float3(fast::clamp(r.y * 1.89999997615814208984375, 0.0, 1.0))), float3(fresnel));
        c = (c * (0.550000011920928955078125 + (0.449999988079071044921875 * shadow))) + ((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((glint * 2.099999904632568359375) + (0.2199999988079071044921875 * pow(light, 9.0)))) * shadow);
    }
    else
    {
        if (kind == 3.0)
        {
            c = (rgb * 1.62999999523162841796875) + float3(0.070000000298023223876953125, 0.0439999997615814208984375, 0.008000000379979610443115234375);
        }
        else
        {
            if (kind == 5.0)
            {
                c = (rgb * (0.7599999904632568359375 + (0.23999999463558197021484375 * shadow))) + ((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * heat) * 0.930000007152557373046875);
            }
            else
            {
                if (kind == 6.0)
                {
                    float2 param_29 = plane * float2(3.0, 29.0);
                    local += (0.12999999523162841796875 * (_noise2(param_29) - 0.5));
                }
                float3 ambient = mix(float3(0.3499999940395355224609375, 0.300000011920928955078125, 0.3400000035762786865234375), float3(0.670000016689300537109375, 0.773999989032745361328125, 0.9240000247955322265625), float3(0.5 + (0.5 * n.y)));
                ambient *= (0.839999973773956298828125 + (0.1599999964237213134765625 * smoothstep(0.0, 1.2999999523162841796875, in.world.y)));
                float3 direct = float3(1.03999996185302734375, 0.660000026226043701171875, 0.31400001049041748046875) * daylight;
                if (kind == 1.0)
                {
                    direct += (float3(0.3499999940395355224609375, 0.2537499964237213134765625, 0.13510000705718994140625) * pow(light, 3.5));
                    ambient *= float3(0.939999997615814208984375, 1.03999996185302734375, 0.89999997615814208984375);
                }
                ambient += ((float3(0.122000001370906829833984375, 0.114000000059604644775390625, 0.105999998748302459716796875) * fast::max(dot(-ray, n), 0.0)) * (1.0 - smoothstep(1.0, 8.0, dist)));
                c = (rgb * (ambient + (direct * shadow))) * local;
                bool _3473 = kind == 4.0;
                bool _3480;
                if (_3473)
                {
                    _3480 = n.y > 0.800000011920928955078125;
                }
                else
                {
                    _3480 = _3473;
                }
                if (_3480)
                {
                    float2 param_30 = in.world.xz * 0.540000021457672119140625;
                    float wet = smoothstep(0.310000002384185791015625, 0.63999998569488525390625, _noise2(param_30) + (mottling * 0.1599999964237213134765625));
                    float sheen = pow(1.0 - fast::min(1.0, abs(dot(n, ray))), 3.0);
                    c *= (1.0 - (0.23000000417232513427734375 * wet));
                    c += (((float3(0.23000000417232513427734375, 0.2730000019073486328125, 0.291999995708465576171875) * wet) * sheen) * (0.75 + (detail * 0.319999992847442626953125)));
                    c += (((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * shadow) * pow(fast::max(dot(n, h) + (0.02199999988079071044921875 * mottling), 0.0), 74.0)) * (0.100000001490116119384765625 + (0.63999998569488525390625 * wet)));
                }
                c += (((rgb + float3(0.2199999988079071044921875)) * heat) * float3(1.4500000476837158203125, 0.569999992847442626953125, 0.119999997317790985107421875));
                c += (((float3(0.2599999904632568359375, 0.1459999978542327880859375, 0.070000000298023223876953125) * shadow) * pow(fast::max(1.0 - abs(dot(ray, n)), 0.0), 3.0)) * light);
            }
        }
    }
    float air = 1.0 - exp(((-in.fog.w) * fast::max(0.0, dist - 3.0)) * (0.86000001430511474609375 + (0.14000000059604644775390625 * fast::clamp(1.0 - (in.world.y * 0.0500000007450580596923828125), 0.0, 1.0))));
    float param_31 = light;
    float3 airColor = hazeColor(param_31, in.sun, in.fog);
    c = mix(c, airColor, float3(air));
    c += ((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((0.4199999868869781494140625 * pow(light, 38.0)) + (0.2899999916553497314453125 * pow(light, 7.0)))) * (air + 0.054999999701976776123046875));
    float3 param_32 = c;
    float2 param_33 = ndc;
    float3 _3613 = grade(param_32, param_33, in.sun);
    out.pixel = float4(_3613, base.w);
    return out;
}
