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
    float4x4 reflectionMatrices[4];
    float4 reflectionData[12];
};

constant spvUnsafeArray<float2, 12> _744 = spvUnsafeArray<float2, 12>({ float2(-0.3260000050067901611328125, -0.4059999883174896240234375), float2(-0.839999973773956298828125, -0.07400000095367431640625), float2(-0.69599997997283935546875, 0.4569999873638153076171875), float2(-0.20299999415874481201171875, 0.620999991893768310546875), float2(0.96200001239776611328125, -0.194999992847442626953125), float2(0.472999989986419677734375, -0.4799999892711639404296875), float2(0.518999993801116943359375, 0.767000019550323486328125), float2(0.185000002384185791015625, -0.89300000667572021484375), float2(0.507000029087066650390625, 0.064000003039836883544921875), float2(0.89600002765655517578125, 0.412000000476837158203125), float2(-0.3219999969005584716796875, -0.933000028133392333984375), float2(-0.791999995708465576171875, -0.597999989986419677734375) });

struct main0_out
{
    float4 pixel [[color(0)]];
};

struct main0_in
{
    float4 albedo [[user(locn0)]];
    float4 coord [[user(locn1)]];
    float3 world [[user(locn2)]];
    float3 surfaceNormal [[user(locn3)]];
    float3 shadowCoord [[user(locn4)]];
    float4 camera [[user(locn5), flat]];
    float4 sun [[user(locn6), flat]];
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
    float3 _1310;
    if (length2 > 9.9999996826552253889678874634872e-21)
    {
        _1310 = v * rsqrt(length2);
    }
    else
    {
        _1310 = fallback;
    }
    return _1310;
}

static inline __attribute__((always_inline))
bool hasMap(thread const int& bit, thread float4& mapRegion)
{
    return (int(mapRegion.x) & bit) != 0;
}

static inline __attribute__((always_inline))
float2 mapUV(thread const int& bit, thread float4& mapRegion, thread float4& coord)
{
    float2 _222;
    if ((int(mapRegion.y) & bit) != 0)
    {
        _222 = coord.zw;
    }
    else
    {
        _222 = coord.xy;
    }
    return _222;
}

static inline __attribute__((always_inline))
float3 mappedNormal(thread const float3& n, thread const float3& sampleRGB, thread float4& mapRegion, thread float4& coord, thread float3& world, thread float4& emissionNormal)
{
    float3 dx = dfdx(world);
    float3 dy = dfdy(world);
    int param = 2;
    float2 normalUV = mapUV(param, mapRegion, coord);
    float2 uvX = dfdx(normalUV);
    float2 uvY = dfdy(normalUV);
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
    float3 _1735 = local;
    float2 _1737 = _1735.xy * emissionNormal.w;
    local.x = _1737.x;
    local.y = _1737.y;
    float3 param_1 = ((tangent * local.x) + ((bitangent * sign(handedness)) * local.y)) + (n * local.z);
    float3 param_2 = n;
    return unitOr(param_1, param_2);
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
    bool _279 = (flags & 4) == 0;
    bool _283;
    if (_279)
    {
        _283 = backFace(mapRegion, gl_FrontFacing);
    }
    else
    {
        _283 = _279;
    }
    if (_283)
    {
        discard_fragment();
    }
    bool _288 = mode == 1;
    bool _297;
    if (_288)
    {
        _297 = base.w < mapRegion.z;
    }
    else
    {
        _297 = _288;
    }
    if (_297)
    {
        discard_fragment();
    }
    if (mode != 2)
    {
        base.w = 1.0;
    }
    return base;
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
    float _1847;
    if (smith > 0.0)
    {
        _1847 = distribution * (0.5 / smith);
    }
    else
    {
        _1847 = 0.0;
    }
    float specular = _1847;
    float schlick = pow(1.0 - vh, 5.0);
    float3 dielectric = mix(base / float3(3.1415927410125732421875), float3(specular), float3(0.039999999105930328369140625 + (0.959999978542327880859375 * schlick)));
    float3 metal = mix(base, float3(1.0), float3(schlick)) * specular;
    return mix(dielectric, metal, float3(metallic)) * (3.1415927410125732421875 * nl);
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
    bool _1119 = layer.y <= 0.0;
    bool _1126;
    if (!_1119)
    {
        _1126 = motion.w <= 0.0;
    }
    else
    {
        _1126 = _1119;
    }
    bool _1133;
    if (!_1126)
    {
        _1133 = l.y <= 0.00999999977648258209228515625;
    }
    else
    {
        _1133 = _1126;
    }
    if (_1133)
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
    bool _404 = fade == 0.0;
    bool _411;
    if (!_404)
    {
        _411 = p.z < 0.0;
    }
    else
    {
        _411 = _404;
    }
    bool _418;
    if (!_411)
    {
        _418 = p.z > 1.0;
    }
    else
    {
        _418 = _411;
    }
    if (_418)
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
float cascadeVisibility(thread const int& i, thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_517)
{
    float texel = v_517.cascadeTexels[i];
    float count = v_517.cascadeView.w;
    float size = float(int2(shadowMap.get_width(), shadowMap.get_height()).y);
    float radius = fast::max(v_517.cascadeSettings.y / (texel * size), 1.5 / size);
    float4x4 m = v_517.cascadeMatrices[i];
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
    float2 _626;
    if (abs(det) > 9.9999998245167004418121337039338e-15)
    {
        _626 = float2((ex.z * uy.y) - (ey.z * ux.y), (ey.z * ux.x) - (ex.z * uy.x)) / float2(det);
    }
    else
    {
        _626 = float2(0.0);
    }
    float2 slope = _626;
    float limit = (((4.0 * radius) * texel) * size) / v_517.cascadeDepths[i];
    float z = (c.z - ((0.60000002384185791015625 * texel) / v_517.cascadeDepths[i])) - fast::min(length(slope) / size, limit);
    float2 lo = float2(0.5 / size);
    float2 hi = float2(1.0) - lo;
    float v = 0.0;
    for (int k = 0; k < 12; k++)
    {
        float2 offset = _744[k] * radius;
        float2 q = fast::clamp(uv + offset, lo, hi);
        float plane = z + fast::clamp(dot(slope, offset), -limit, limit);
        v += step(plane, shadowMap.sample(shadowMapSmplr, float2((float(i) + q.x) / count, q.y), level(0.0)).x);
    }
    return v / 12.0;
}

static inline __attribute__((always_inline))
float cascadedVisibility(thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_517, thread float4& camera)
{
    float depth = dot(p - camera.xyz, v_517.cascadeView.xyz);
    int count = int(v_517.cascadeView.w);
    float previous = v_517.cascadeSettings.w;
    float _857;
    float _877;
    for (int i = 0; i < 4; i++)
    {
        if (i >= count)
        {
            break;
        }
        float split = v_517.cascadeSplits[i];
        if (depth <= split)
        {
            int param = i;
            float3 param_1 = p;
            float3 param_2 = n;
            float3 param_3 = dpdx;
            float3 param_4 = dpdy;
            float v = cascadeVisibility(param, param_1, param_2, param_3, param_4, shadowMap, shadowMapSmplr, v_517);
            float band = (split - previous) * v_517.cascadeSettings.x;
            if (band > 0.0)
            {
                _857 = smoothstep(split - band, split, depth);
            }
            else
            {
                _857 = 0.0;
            }
            float f = _857;
            if (f > 0.0)
            {
                if ((i + 1) < count)
                {
                    int param_5 = i + 1;
                    float3 param_6 = p;
                    float3 param_7 = n;
                    float3 param_8 = dpdx;
                    float3 param_9 = dpdy;
                    _877 = cascadeVisibility(param_5, param_6, param_7, param_8, param_9, shadowMap, shadowMapSmplr, v_517);
                }
                else
                {
                    _877 = 1.0;
                }
                v = mix(v, _877, f);
            }
            return v;
        }
        previous = split;
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float contactShadow(thread const float3& p, thread const float3& n, thread const float3& l, constant LocalLighting& v_517, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr)
{
    float reach = v_517.cascadeSettings.z;
    bool _907 = reach <= 0.0;
    bool _915;
    if (!_907)
    {
        _915 = dot(n, l) <= 0.0;
    }
    else
    {
        _915 = _907;
    }
    if (_915)
    {
        return 1.0;
    }
    float3 start = p + (n * (0.0199999995529651641845703125 * reach));
    for (int k = 1; k <= 8; k++)
    {
        float3 q = start + (l * ((reach * float(k)) / 8.0));
        float4 clip = v_517.cameraViewProjection * float4(q, 1.0);
        if (clip.w <= 0.0)
        {
            break;
        }
        float3 ndc = clip.xyz / float3(clip.w);
        bool _973 = any(abs(ndc.xy) > float2(1.0));
        bool _980;
        if (!_973)
        {
            _980 = ndc.z < 0.0;
        }
        else
        {
            _980 = _973;
        }
        bool _987;
        if (!_980)
        {
            _987 = ndc.z > 1.0;
        }
        else
        {
            _987 = _980;
        }
        if (_987)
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
        float4 hit = v_517.cameraInverse * float4(ndc.xy, d, 1.0);
        float _1025 = hit.w;
        float4 _1026 = hit;
        float3 _1029 = _1026.xyz / float3(_1025);
        hit.x = _1029.x;
        hit.y = _1029.y;
        hit.z = _1029.z;
        float gap = distance(camera.xyz, q) - distance(camera.xyz, hit.xyz);
        if ((gap > (0.00999999977648258209228515625 * reach)) && (gap < reach))
        {
            return float(k - 1) / 8.0;
        }
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float sunVisibility(thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_517, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, thread float3& shadowCoord)
{
    float3 param = world;
    float3 param_1 = fast::normalize(sun.xyz);
    float param_2 = camera.w;
    float4 param_3 = v_517.cloudLayer;
    float4 param_4 = v_517.cloudMotion;
    float clouds = cloudShadow(param, param_1, param_2, param_3, param_4);
    if (v_517.cascadeView.w < 0.5)
    {
        float3 param_5 = shadowCoord;
        return visibility(param_5, shadowMap, shadowMapSmplr) * clouds;
    }
    float3 l = fast::normalize(sun.xyz);
    float3 _1232;
    if (dot(n, l) < 0.0)
    {
        _1232 = -n;
    }
    else
    {
        _1232 = n;
    }
    float3 b = _1232;
    float3 param_6 = world;
    float3 param_7 = b;
    float3 param_8 = dpdx;
    float3 param_9 = dpdy;
    float3 param_10 = world;
    float3 param_11 = b;
    float3 param_12 = l;
    return (cascadedVisibility(param_6, param_7, param_8, param_9, shadowMap, shadowMapSmplr, v_517, camera) * contactShadow(param_10, param_11, param_12, v_517, camera, sceneDepth, sceneDepthSmplr)) * clouds;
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
    bool _1329 = a.x >= a.y;
    bool _1337;
    if (_1329)
    {
        _1337 = a.x >= a.z;
    }
    else
    {
        _1337 = _1329;
    }
    if (_1337)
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
float localVisibility(thread const int& slot, thread const bool& spot, thread const float3& position, thread const float3& l, thread const float& distanceToLight, thread const float& outerCos, constant LocalLighting& v_517, thread float3& world, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal)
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
    int _1444;
    if (spot)
    {
        _1444 = 0;
    }
    else
    {
        float3 param_2 = receiver - position;
        _1444 = pointFace(param_2);
    }
    int face = _1444;
    float4 clip = v_517.localMatrices[(6 * slot) + face] * float4(receiver, 1.0);
    if (clip.w <= 0.0)
    {
        return 1.0;
    }
    float3 p = clip.xyz / float3(clip.w);
    bool _1482 = p.z < 0.0;
    bool _1489;
    if (!_1482)
    {
        _1489 = p.z > 1.0;
    }
    else
    {
        _1489 = _1482;
    }
    bool _1500;
    if (!_1489)
    {
        _1500 = any(abs(p.xy) > float2(1.000010013580322265625));
    }
    else
    {
        _1500 = _1489;
    }
    if (_1500)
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
float2 historyUV(thread const float3& ndc)
{
    float2 uv = (ndc.xy * 0.5) + float2(0.5);
    uv.y = 1.0 - uv.y;
    return uv;
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread const float3& c)
{
    return select(pow((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

static inline __attribute__((always_inline))
float4 screenReflection(thread const float3& n, thread const float3& v, thread const float& roughness, constant LocalLighting& v_517, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, texture2d<float> previousDepth, sampler previousDepthSmplr, texture2d<float> reflectionHistory, sampler reflectionHistorySmplr, thread float4& surfaceMode)
{
    float4 settings = v_517.reflectionData[0];
    float4 history = v_517.reflectionData[1];
    bool _2234 = v_517.reflectionData[3].y < 0.5;
    bool _2241;
    if (!_2234)
    {
        _2241 = history.z < 0.5;
    }
    else
    {
        _2241 = _2234;
    }
    bool _2249;
    if (!_2241)
    {
        _2249 = roughness >= history.x;
    }
    else
    {
        _2249 = _2241;
    }
    bool _2256;
    if (!_2249)
    {
        _2256 = settings.x <= 0.0;
    }
    else
    {
        _2256 = _2249;
    }
    if (_2256)
    {
        return float4(0.0);
    }
    float3 r = reflect(-v, n);
    float reach = settings.y;
    float thickness = settings.w;
    int steps = int(settings.z);
    float eyeDistance = distance(camera.xyz, world);
    float3 start = world + (n * fast::max(0.00999999977648258209228515625, 0.00200000009499490261077880859375 * eyeDistance));
    float last = 0.0;
    float found = -1.0;
    for (int k = 1; k <= 64; k++)
    {
        if (k > steps)
        {
            break;
        }
        float f = float(k) / float(steps);
        float t = (reach * f) * f;
        float3 q = start + (r * t);
        float4 clip = v_517.reflectionMatrices[0] * float4(q, 1.0);
        if (clip.w <= 0.0)
        {
            break;
        }
        float3 ndc = clip.xyz / float3(clip.w);
        bool _2352 = any(abs(ndc.xy) > float2(1.0));
        bool _2359;
        if (!_2352)
        {
            _2359 = ndc.z > 1.0;
        }
        else
        {
            _2359 = _2352;
        }
        if (_2359)
        {
            break;
        }
        float3 param = ndc;
        float d = sceneDepth.sample(sceneDepthSmplr, historyUV(param), level(0.0)).x;
        bool _2371 = d < 1.0;
        bool _2378;
        if (_2371)
        {
            _2378 = d < ndc.z;
        }
        else
        {
            _2378 = _2371;
        }
        if (_2378)
        {
            float4 h = v_517.reflectionMatrices[1] * float4(ndc.xy, d, 1.0);
            float gap = distance(camera.xyz, q) - distance(camera.xyz, h.xyz / float3(h.w));
            if (gap < (thickness + (t - last)))
            {
                found = t;
                break;
            }
        }
        last = t;
    }
    if (found < 0.0)
    {
        return float4(0.0);
    }
    float lo = last;
    float hi = found;
    for (int k_1 = 0; k_1 < 6; k_1++)
    {
        float mid = 0.5 * (lo + hi);
        float4 clip_1 = v_517.reflectionMatrices[0] * float4(start + (r * mid), 1.0);
        float3 ndc_1 = clip_1.xyz / float3(clip_1.w);
        float3 param_1 = ndc_1;
        float d_1 = sceneDepth.sample(sceneDepthSmplr, historyUV(param_1), level(0.0)).x;
        if (d_1 < ndc_1.z)
        {
            hi = mid;
        }
        else
        {
            lo = mid;
        }
    }
    float4 clip_2 = v_517.reflectionMatrices[0] * float4(start + (r * hi), 1.0);
    float3 ndc_2 = clip_2.xyz / float3(clip_2.w);
    float3 param_2 = ndc_2;
    float2 uv = historyUV(param_2);
    float d_2 = sceneDepth.sample(sceneDepthSmplr, uv, level(0.0)).x;
    if (d_2 >= 1.0)
    {
        return float4(0.0);
    }
    float4 h_1 = v_517.reflectionMatrices[1] * float4(ndc_2.xy, d_2, 1.0);
    float3 hit = h_1.xyz / float3(h_1.w);
    float4 before = v_517.reflectionMatrices[2] * float4(hit, 1.0);
    if (before.w <= 0.0)
    {
        return float4(0.0);
    }
    float3 previous = before.xyz / float3(before.w);
    if (any(abs(previous.xy) > float2(1.0)))
    {
        return float4(0.0);
    }
    float3 param_3 = previous;
    float2 back = historyUV(param_3);
    float pd = previousDepth.sample(previousDepthSmplr, back, level(0.0)).x;
    if (pd >= 1.0)
    {
        return float4(0.0);
    }
    float4 ph = v_517.reflectionMatrices[3] * float4(previous.xy, pd, 1.0);
    float tolerance = fast::max(0.5 * thickness, 0.0199999995529651641845703125 * distance(camera.xyz, hit));
    if (distance(ph.xyz / float3(ph.w), hit) > tolerance)
    {
        return float4(0.0);
    }
    float2 size = float2(int2(reflectionHistory.get_width(), reflectionHistory.get_height()));
    float2 limit = float2(1.0) - (float2(0.5) / size);
    float3 c = reflectionHistory.sample(reflectionHistorySmplr, fast::clamp(back, float2(0.5) / size, limit), level(0.0)).xyz;
    float spread = fast::min(((roughness * roughness) * hi) / fast::max(distance(camera.xyz, hit), 0.100000001490116119384765625), 0.0500000007450580596923828125);
    if ((spread * size.y) >= 1.0)
    {
        float2 o = float2((spread * size.y) / size.x, spread);
        c += reflectionHistory.sample(reflectionHistorySmplr, fast::clamp(back + o, float2(0.5) / size, limit), level(0.0)).xyz;
        c += reflectionHistory.sample(reflectionHistorySmplr, fast::clamp(back - o, float2(0.5) / size, limit), level(0.0)).xyz;
        c += reflectionHistory.sample(reflectionHistorySmplr, fast::clamp(back + float2(o.x, -o.y), float2(0.5) / size, limit), level(0.0)).xyz;
        c += reflectionHistory.sample(reflectionHistorySmplr, fast::clamp(back + float2(-o.x, o.y), float2(0.5) / size, limit), level(0.0)).xyz;
        c *= 0.20000000298023223876953125;
    }
    if (surfaceMode.y < 0.5)
    {
        float3 param_4 = c;
        c = srgbToLinear(param_4);
    }
    c /= float3(fast::max(sun.w, 9.9999999747524270787835121154785e-07));
    float2 edge = fast::min(fast::min(uv, float2(1.0) - uv), fast::min(back, float2(1.0) - back));
    float confidence = smoothstep(0.0, 0.0599999986588954925537109375, fast::min(edge.x, edge.y));
    confidence *= (1.0 - smoothstep(0.75, 1.0, hi / reach));
    confidence *= (1.0 - smoothstep(0.699999988079071044921875 * history.x, history.x, roughness));
    confidence *= (1.0 - smoothstep(0.550000011920928955078125, 0.89999997615814208984375, dot(r, v)));
    return float4(fast::max(c, float3(0.0)), confidence * settings.x);
}

static inline __attribute__((always_inline))
float screenOcclusion(constant LocalLighting& v_517, texture2d<float> ambientOcclusion, sampler ambientOcclusionSmplr, thread float4& gl_FragCoord)
{
    if (v_517.reflectionData[3].x < 0.5)
    {
        return 1.0;
    }
    return ambientOcclusion.read(uint2(int2(gl_FragCoord.xy)), 0).x;
}

static inline __attribute__((always_inline))
float probeWeight(thread const int& i, thread const float3& p, constant LocalLighting& v_517)
{
    float4 shape = v_517.reflectionData[4 + (2 * i)];
    float4 size = v_517.reflectionData[5 + (2 * i)];
    float3 inside = size.xyz - abs(p - shape.xyz);
    float margin = fast::min(inside.x, fast::min(inside.y, inside.z));
    if (margin <= 0.0)
    {
        return 0.0;
    }
    float _2066;
    if (shape.w > 0.0)
    {
        _2066 = fast::min(margin / shape.w, 1.0);
    }
    else
    {
        _2066 = 1.0;
    }
    return _2066;
}

static inline __attribute__((always_inline))
float3 probeDirection(thread const int& i, thread const float3& p, thread const float3& r, constant LocalLighting& v_517)
{
    float3 center = v_517.reflectionData[4 + (2 * i)].xyz;
    float3 extents = v_517.reflectionData[5 + (2 * i)].xyz;
    float3 low = (center - extents) - p;
    float3 high = (center + extents) - p;
    float t = 1000000015047466219876688855040.0;
    for (int axis = 0; axis < 3; axis++)
    {
        if (abs(r[axis]) >= 9.9999999747524270787835121154785e-07)
        {
            t = fast::min(t, fast::max(low[axis] / r[axis], high[axis] / r[axis]));
        }
    }
    float3 _2144;
    if (t < 100000001504746621987668885504.0)
    {
        _2144 = (p + (r * fast::max(t, 0.0))) - center;
    }
    else
    {
        _2144 = r;
    }
    return _2144;
}

static inline __attribute__((always_inline))
float2 innerTile(thread const float2& uv, thread const float& pitch)
{
    return (float2(1.0) + (uv * (pitch - 2.0))) / float2(pitch);
}

static inline __attribute__((always_inline))
float2 cubeFace(thread const float3& d, thread const float& pitch)
{
    float3 param = d;
    int face = pointFace(param);
    float2 st;
    if (face < 2)
    {
        float _1914;
        if (face == 0)
        {
            _1914 = -d.z;
        }
        else
        {
            _1914 = d.z;
        }
        st = float2(_1914, -d.y) / float2(abs(d.x));
    }
    else
    {
        if (face < 4)
        {
            float _1942;
            if (face == 2)
            {
                _1942 = d.z;
            }
            else
            {
                _1942 = -d.z;
            }
            st = float2(d.x, _1942) / float2(abs(d.y));
        }
        else
        {
            float _1961;
            if (face == 4)
            {
                _1961 = d.x;
            }
            else
            {
                _1961 = -d.x;
            }
            st = float2(_1961, -d.y) / float2(abs(d.z));
        }
    }
    float2 param_1 = (st * 0.5) + float2(0.5);
    float param_2 = pitch;
    return float2(float(face), 0.0) + innerTile(param_1, param_2);
}

static inline __attribute__((always_inline))
float3 layerSpecular(thread const float2& face, thread const float& layer, thread const float& roughness, thread const float2& grid, texture2d<float> environmentMap, sampler environmentMapSmplr)
{
    float row = roughness * 5.0;
    float2 lo = face + float2(0.0, floor(row) + (8.0 * layer));
    float2 hi = face + float2(0.0, ceil(row) + (8.0 * layer));
    return mix(environmentMap.sample(environmentMapSmplr, (lo / grid), level(0.0)).xyz, environmentMap.sample(environmentMapSmplr, (hi / grid), level(0.0)).xyz, float3(fract(row)));
}

static inline __attribute__((always_inline))
float3 layerDiffuse(thread const float2& face, thread const float& layer, thread const float2& grid, texture2d<float> environmentMap, sampler environmentMapSmplr)
{
    return environmentMap.sample(environmentMapSmplr, ((face + float2(0.0, 6.0 + (8.0 * layer))) / grid), level(0.0)).xyz;
}

static inline __attribute__((always_inline))
float2 environmentFace(thread const float3& direction, thread const float& pitch, constant LocalLighting& v_517)
{
    float c = v_517.localLights[0].z;
    float s = v_517.localLights[0].w;
    float3 param = float3((c * direction.x) - (s * direction.z), direction.y, (s * direction.x) + (c * direction.z));
    float param_1 = pitch;
    return cubeFace(param, param_1);
}

static inline __attribute__((always_inline))
float3 indirectLight(thread const float3& base, thread const float& metallic, thread const float& roughness, thread float& ao, thread const float3& n, thread const float3& v, constant LocalLighting& v_517, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, texture2d<float> environmentMap, sampler environmentMapSmplr, texture2d<float> previousDepth, sampler previousDepthSmplr, texture2d<float> reflectionHistory, sampler reflectionHistorySmplr, thread float4& surfaceMode, texture2d<float> ambientOcclusion, sampler ambientOcclusionSmplr, thread float4& gl_FragCoord)
{
    float intensity = v_517.localLights[0].y;
    float3 param = n;
    float3 param_1 = v;
    float param_2 = roughness;
    float4 traced = screenReflection(param, param_1, param_2, v_517, camera, sceneDepth, sceneDepthSmplr, world, sun, previousDepth, previousDepthSmplr, reflectionHistory, reflectionHistorySmplr, surfaceMode);
    ao *= screenOcclusion(v_517, ambientOcclusion, ambientOcclusionSmplr, gl_FragCoord);
    if (intensity < 0.0)
    {
        float3 ambient = (base * 0.119999997317790985107421875) * (1.0 - metallic);
        if (traced.w > 0.0)
        {
            float nv = fast::clamp(dot(n, v), 0.0, 1.0);
            float4 c0 = float4(-1.0, -0.0274999998509883880615234375, -0.572000026702880859375, 0.02199999988079071044921875);
            float4 c1 = float4(1.0, 0.0425000004470348358154296875, 1.03999996185302734375, -0.039999999105930328369140625);
            float4 q = (c0 * roughness) + c1;
            float a004 = (fast::min(q.x * q.x, exp2((-9.27999973297119140625) * nv)) * q.x) + q.y;
            float2 ab = (float2(-1.03999996185302734375, 1.03999996185302734375) * a004) + q.zw;
            ambient += ((traced.xyz * traced.w) * ((mix(float3(0.039999999105930328369140625), base, float3(metallic)) * ab.x) + float3(ab.y)));
        }
        return ambient * ao;
    }
    float layers = fast::max(v_517.reflectionData[2].y, 1.0);
    float2 grid = float2(6.0, 8.0 * layers);
    float pitch = float(int2(environmentMap.get_width(), environmentMap.get_height()).x) / 6.0;
    float3 r = reflect(-v, n);
    float3 prefiltered = float3(0.0);
    float3 irradianceOverPi = float3(0.0);
    float rest = 1.0;
    int probes = int(v_517.reflectionData[2].x);
    for (int i = 0; i < 4; i++)
    {
        if ((i >= probes) || (rest <= 0.0))
        {
            break;
        }
        int param_3 = i;
        float3 param_4 = world;
        float w = fast::min(probeWeight(param_3, param_4, v_517), rest);
        if (w <= 0.0)
        {
            continue;
        }
        float scale = w * v_517.reflectionData[5 + (2 * i)].w;
        int param_5 = i;
        float3 param_6 = world;
        float3 param_7 = r;
        float3 param_8 = probeDirection(param_5, param_6, param_7, v_517);
        float param_9 = pitch;
        float2 param_10 = cubeFace(param_8, param_9);
        float param_11 = float(i + 1);
        float param_12 = roughness;
        float2 param_13 = grid;
        prefiltered += (layerSpecular(param_10, param_11, param_12, param_13, environmentMap, environmentMapSmplr) * scale);
        float3 param_14 = n;
        float param_15 = pitch;
        float2 param_16 = cubeFace(param_14, param_15);
        float param_17 = float(i + 1);
        float2 param_18 = grid;
        irradianceOverPi += (layerDiffuse(param_16, param_17, param_18, environmentMap, environmentMapSmplr) * scale);
        rest -= w;
    }
    if (rest > 0.0)
    {
        float3 param_19 = r;
        float param_20 = pitch;
        float2 param_21 = environmentFace(param_19, param_20, v_517);
        float param_22 = 0.0;
        float param_23 = roughness;
        float2 param_24 = grid;
        prefiltered += (layerSpecular(param_21, param_22, param_23, param_24, environmentMap, environmentMapSmplr) * (rest * intensity));
        float3 param_25 = n;
        float param_26 = pitch;
        float2 param_27 = environmentFace(param_25, param_26, v_517);
        float param_28 = 0.0;
        float2 param_29 = grid;
        irradianceOverPi += (layerDiffuse(param_27, param_28, param_29, environmentMap, environmentMapSmplr) * (rest * intensity));
    }
    prefiltered = mix(prefiltered, traced.xyz, float3(traced.w));
    float2 param_30 = float2(fast::clamp(dot(n, v), 0.0, 1.0), roughness);
    float param_31 = pitch;
    float2 lut = innerTile(param_30, param_31);
    float2 ab_1 = environmentMap.sample(environmentMapSmplr, ((lut + float2(0.0, 7.0)) / grid), level(0.0)).xy;
    float3 f0 = mix(float3(0.039999999105930328369140625), base, float3(metallic));
    float3 f = (f0 * ab_1.x) + float3(ab_1.y);
    return ((prefiltered * f) + (((irradianceOverPi * base) * (1.0 - metallic)) * (float3(1.0) - f))) * ao;
}

static inline __attribute__((always_inline))
float3 hazeColor(thread const float& light, thread float4& sun, thread float4& fog)
{
    float _3135;
    if (dot(sun.xyz, sun.xyz) > 9.9999996826552253889678874634872e-21)
    {
        _3135 = 0.7400000095367431640625 * (1.0 - pow(light, 4.0));
    }
    else
    {
        _3135 = 0.0;
    }
    float away = _3135;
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
float3 transmittedLight(thread const float3& n, thread const float3& v, thread const float& roughness, constant LocalLighting& v_517, thread float3& world, thread float4& surfaceMode, thread float4& gl_FragCoord, texture2d<float> refractionColor, sampler refractionColorSmplr)
{
    float2 size = float2(int2(refractionColor.get_width(), refractionColor.get_height()));
    float2 uv = gl_FragCoord.xy / size;
    if (surfaceMode.w > 0.0)
    {
        float3 ray = refract(-v, n, 1.0 / fast::max(surfaceMode.z, 1.0));
        float4 entry = v_517.cameraViewProjection * float4(world, 1.0);
        float4 exitClip = v_517.cameraViewProjection * float4(world + (ray * surfaceMode.w), 1.0);
        bool _3280 = entry.w > 0.0;
        bool _3286;
        if (_3280)
        {
            _3286 = exitClip.w > 0.0;
        }
        else
        {
            _3286 = _3280;
        }
        if (_3286)
        {
            float2 screenShift = ((exitClip.xy / float2(exitClip.w)) - (entry.xy / float2(entry.w))) * 0.5;
            screenShift.y = -screenShift.y;
            uv += screenShift;
        }
    }
    float2 limit = float2(1.0) - (float2(0.5) / size);
    float3 c = refractionColor.sample(refractionColorSmplr, fast::clamp(uv, float2(0.5) / size, limit)).xyz;
    float blurTexels = ((roughness * roughness) * 0.0199999995529651641845703125) * size.y;
    if (blurTexels >= 1.0)
    {
        float2 _step = float2(blurTexels) / size;
        c += refractionColor.sample(refractionColorSmplr, fast::clamp(uv + float2(_step.x, _step.y), float2(0.5) / size, limit)).xyz;
        c += refractionColor.sample(refractionColorSmplr, fast::clamp(uv + float2(-_step.x, _step.y), float2(0.5) / size, limit)).xyz;
        c += refractionColor.sample(refractionColorSmplr, fast::clamp(uv + float2(_step.x, -_step.y), float2(0.5) / size, limit)).xyz;
        c += refractionColor.sample(refractionColorSmplr, fast::clamp(uv - _step, float2(0.5) / size, limit)).xyz;
        c *= 0.20000000298023223876953125;
    }
    float3 _3415;
    if (surfaceMode.y > 0.5)
    {
        _3415 = c;
    }
    else
    {
        float3 param = c;
        _3415 = srgbToLinear(param);
    }
    return _3415;
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float4 physicalColor(thread float4& mapRegion, thread float4& coord, thread bool& gl_FrontFacing, thread float4& baseFactor, thread float4& albedo, texture2d<float> baseMap, sampler baseMapSmplr, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_517, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& world, thread float4& sun, thread float3& shadowCoord, texture2d<float> localLightData, sampler localLightDataSmplr, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal, thread float4& emissionNormal, texture2d<float> environmentMap, sampler environmentMapSmplr, texture2d<float> previousDepth, sampler previousDepthSmplr, texture2d<float> reflectionHistory, sampler reflectionHistorySmplr, thread float4& surfaceMode, texture2d<float> ambientOcclusion, sampler ambientOcclusionSmplr, thread float4& gl_FragCoord, thread float4& fog, texture2d<float> refractionColor, sampler refractionColorSmplr, texture2d<float> normalMap, sampler normalMapSmplr, texture2d<float> metalRoughMap, sampler metalRoughMapSmplr, texture2d<float> occlusionMap, sampler occlusionMapSmplr, texture2d<float> emissiveMap, sampler emissiveMapSmplr, thread float4& metalRoughOcclusion, thread float3& screenPosition)
{
    float3 emission = emissionNormal.xyz;
    float3 orm = float3(1.0);
    float3 param = surfaceNormal;
    float3 param_1 = float3(0.0, 1.0, 0.0);
    float3 n = unitOr(param, param_1);
    float3 dpdx = dfdx(world);
    float3 dpdy = dfdy(world);
    int param_2 = 2;
    if (hasMap(param_2, mapRegion))
    {
        int param_3 = 2;
        float3 encoded = normalMap.sample(normalMapSmplr, mapUV(param_3, mapRegion, coord)).xyz;
        if ((int(mapRegion.w) & 16) != 0)
        {
            float2 xy = (encoded.xy * 2.0) - float2(1.0);
            encoded.z = 0.5 + (0.5 * sqrt(fast::max(0.0, 1.0 - dot(xy, xy))));
        }
        float3 param_4 = n;
        float3 param_5 = encoded;
        n = mappedNormal(param_4, param_5, mapRegion, coord, world, emissionNormal);
    }
    int param_6 = 4;
    if (hasMap(param_6, mapRegion))
    {
        int param_7 = 4;
        float2 _3489 = metalRoughMap.sample(metalRoughMapSmplr, mapUV(param_7, mapRegion, coord)).yz;
        orm.y = _3489.x;
        orm.z = _3489.y;
    }
    int param_8 = 8;
    if (hasMap(param_8, mapRegion))
    {
        int param_9 = 8;
        orm.x = occlusionMap.sample(occlusionMapSmplr, mapUV(param_9, mapRegion, coord)).x;
    }
    int param_10 = 16;
    if (hasMap(param_10, mapRegion))
    {
        int param_11 = 16;
        emission *= emissiveMap.sample(emissiveMapSmplr, mapUV(param_11, mapRegion, coord)).xyz;
    }
    float4 _3518 = mappedBase(mapRegion, coord, gl_FrontFacing, baseFactor, albedo, baseMap, baseMapSmplr);
    float4 base = _3518;
    if (backFace(mapRegion, gl_FrontFacing))
    {
        n = -n;
    }
    float metallic = fast::clamp(metalRoughOcclusion.x * orm.z, 0.0, 1.0);
    float roughness = fast::clamp(metalRoughOcclusion.y * orm.y, 0.04500000178813934326171875, 1.0);
    float ao = mix(1.0, orm.x, metalRoughOcclusion.z);
    float _3550;
    if (v_517.localLights[2].w > 0.5)
    {
        _3550 = fast::clamp(metalRoughOcclusion.w, 0.0, 1.0) * (1.0 - metallic);
    }
    else
    {
        _3550 = 0.0;
    }
    float transmittedFraction = _3550;
    float3 shadedBase = base.xyz * (1.0 - transmittedFraction);
    float3 param_12 = camera.xyz - world;
    float3 param_13 = n;
    float3 v = unitOr(param_12, param_13);
    float3 param_14 = sun.xyz;
    float3 param_15 = float3(0.0);
    float3 l = unitOr(param_14, param_15);
    float3 param_16 = shadedBase;
    float param_17 = metallic;
    float param_18 = roughness;
    float3 param_19 = n;
    float3 param_20 = v;
    float3 param_21 = l;
    float3 param_22 = surfaceNormal;
    float3 param_23 = n;
    float3 param_24 = unitOr(param_22, param_23);
    float3 param_25 = dpdx;
    float3 param_26 = dpdy;
    float3 direct = directBrdf(param_16, param_17, param_18, param_19, param_20, param_21) * sunVisibility(param_24, param_25, param_26, shadowMap, shadowMapSmplr, v_517, camera, sceneDepth, sceneDepthSmplr, world, sun, shadowCoord);
    int first = 0;
    int count = 0;
    if (v_517.localLights[0].x > 0.5)
    {
        float4 grid = v_517.localLights[1];
        float4 slices = v_517.localLights[2];
        float2 ndc = screenPosition.xy / float2(screenPosition.z);
        int2 tile = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), grid.xy - float2(1.0)));
        float range = length(world - camera.xyz);
        int _3656;
        if (range <= slices.x)
        {
            _3656 = 0;
        }
        else
        {
            _3656 = int(floor(log(range / slices.x) * slices.y));
        }
        int slice = _3656;
        if (slice < int(grid.z))
        {
            int cluster = (((slice * int(grid.y)) + tile.y) * int(grid.x)) + tile.x;
            int param_27 = int(grid.w) + (cluster / 2);
            float4 ranges = lightTexel(param_27, localLightData, localLightDataSmplr);
            float2 _3707;
            if ((cluster & 1) == 0)
            {
                _3707 = ranges.xy;
            }
            else
            {
                _3707 = ranges.zw;
            }
            float2 entry = _3707;
            first = int(entry.x);
            count = int(entry.y);
        }
    }
    for (int k = 0; k < count; k++)
    {
        int item = first + k;
        int param_28 = int(v_517.localLights[2].z) + (item / 4);
        int i = int(lightTexel(param_28, localLightData, localLightDataSmplr)[item & 3]);
        int offset = 4 * i;
        int param_29 = offset;
        float4 source = lightTexel(param_29, localLightData, localLightDataSmplr);
        int param_30 = offset + 1;
        float4 intensity = lightTexel(param_30, localLightData, localLightDataSmplr);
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
        int param_31 = offset + 2;
        float4 cone = lightTexel(param_31, localLightData, localLightDataSmplr);
        int param_32 = offset + 3;
        float4 settings = lightTexel(param_32, localLightData, localLightDataSmplr);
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
            int param_33 = int(settings.y) - 1;
            bool param_34 = spot;
            float3 param_35 = source.xyz;
            float3 param_36 = toward;
            float param_37 = sqrt(d2);
            float param_38 = cone.w;
            attenuation *= localVisibility(param_33, param_34, param_35, param_36, param_37, param_38, v_517, world, localShadowMap, localShadowMapSmplr, surfaceNormal);
        }
        float3 param_39 = shadedBase;
        float param_40 = metallic;
        float param_41 = roughness;
        float3 param_42 = n;
        float3 param_43 = v;
        float3 param_44 = toward;
        direct += ((directBrdf(param_39, param_40, param_41, param_42, param_43, param_44) * intensity.xyz) * (attenuation / 3.1415927410125732421875));
    }
    float3 param_45 = shadedBase;
    float param_46 = metallic;
    float param_47 = roughness;
    float param_48 = ao;
    float3 param_49 = n;
    float3 param_50 = v;
    float3 _3929 = indirectLight(param_45, param_46, param_47, param_48, param_49, param_50, v_517, camera, sceneDepth, sceneDepthSmplr, world, sun, environmentMap, environmentMapSmplr, previousDepth, previousDepthSmplr, reflectionHistory, reflectionHistorySmplr, surfaceMode, ambientOcclusion, ambientOcclusionSmplr, gl_FragCoord);
    float3 ambient = _3929;
    float3 param_51 = (direct + ambient) + emission;
    float3 radiance = applyHaze(param_51, camera, world, sun, fog) * sun.w;
    if (transmittedFraction > 0.0)
    {
        float fresnelLoss = 0.039999999105930328369140625 + (0.959999978542327880859375 * pow(1.0 - fast::clamp(dot(n, v), 0.0, 1.0), 5.0));
        float3 param_52 = n;
        float3 param_53 = v;
        float param_54 = roughness;
        radiance += ((transmittedLight(param_52, param_53, param_54, v_517, world, surfaceMode, gl_FragCoord, refractionColor, refractionColorSmplr) * base.xyz) * (transmittedFraction * (1.0 - fresnelLoss)));
    }
    if (surfaceMode.y > 0.5)
    {
        return float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), base.w);
    }
    float3 param_55 = radiance;
    float3 _3990 = linearToSrgb(param_55);
    return float4(_3990, base.w);
}

fragment main0_out main0(main0_in in [[stage_in]], constant LocalLighting& v_517 [[buffer(0)]], texture2d<float> baseMap [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localShadowMap [[texture(2)]], texture2d<float> environmentMap [[texture(3)]], texture2d<float> localLightData [[texture(4)]], texture2d<float> normalMap [[texture(5)]], texture2d<float> metalRoughMap [[texture(6)]], texture2d<float> occlusionMap [[texture(7)]], texture2d<float> emissiveMap [[texture(8)]], texture2d<float> sceneDepth [[texture(9)]], texture2d<float> refractionColor [[texture(10)]], texture2d<float> ambientOcclusion [[texture(11)]], texture2d<float> reflectionHistory [[texture(12)]], texture2d<float> previousDepth [[texture(13)]], sampler baseMapSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localShadowMapSmplr [[sampler(2)]], sampler environmentMapSmplr [[sampler(3)]], sampler localLightDataSmplr [[sampler(4)]], sampler normalMapSmplr [[sampler(5)]], sampler metalRoughMapSmplr [[sampler(6)]], sampler occlusionMapSmplr [[sampler(7)]], sampler emissiveMapSmplr [[sampler(8)]], sampler sceneDepthSmplr [[sampler(9)]], sampler refractionColorSmplr [[sampler(10)]], sampler ambientOcclusionSmplr [[sampler(11)]], sampler reflectionHistorySmplr [[sampler(12)]], sampler previousDepthSmplr [[sampler(13)]], bool gl_FrontFacing [[front_facing]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    float4 _4001 = physicalColor(in.mapRegion, in.coord, gl_FrontFacing, in.baseFactor, in.albedo, baseMap, baseMapSmplr, shadowMap, shadowMapSmplr, v_517, in.camera, sceneDepth, sceneDepthSmplr, in.world, in.sun, in.shadowCoord, localLightData, localLightDataSmplr, localShadowMap, localShadowMapSmplr, in.surfaceNormal, in.emissionNormal, environmentMap, environmentMapSmplr, previousDepth, previousDepthSmplr, reflectionHistory, reflectionHistorySmplr, in.surfaceMode, ambientOcclusion, ambientOcclusionSmplr, gl_FragCoord, in.fog, refractionColor, refractionColorSmplr, normalMap, normalMapSmplr, metalRoughMap, metalRoughMapSmplr, occlusionMap, occlusionMapSmplr, emissiveMap, emissiveMapSmplr, in.metalRoughOcclusion, in.screenPosition);
    out.pixel = _4001;
    return out;
}
