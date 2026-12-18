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
};

constant spvUnsafeArray<float2, 12> _589 = spvUnsafeArray<float2, 12>({ float2(-0.3260000050067901611328125, -0.4059999883174896240234375), float2(-0.839999973773956298828125, -0.07400000095367431640625), float2(-0.69599997997283935546875, 0.4569999873638153076171875), float2(-0.20299999415874481201171875, 0.620999991893768310546875), float2(0.96200001239776611328125, -0.194999992847442626953125), float2(0.472999989986419677734375, -0.4799999892711639404296875), float2(0.518999993801116943359375, 0.767000019550323486328125), float2(0.185000002384185791015625, -0.89300000667572021484375), float2(0.507000029087066650390625, 0.064000003039836883544921875), float2(0.89600002765655517578125, 0.412000000476837158203125), float2(-0.3219999969005584716796875, -0.933000028133392333984375), float2(-0.791999995708465576171875, -0.597999989986419677734375) });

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
    float2 surfaceMode [[user(locn9), flat]];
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
    float3 _992;
    if (length2 > 9.9999996826552253889678874634872e-21)
    {
        _992 = v * rsqrt(length2);
    }
    else
    {
        _992 = fallback;
    }
    return _992;
}

static inline __attribute__((always_inline))
bool hasMap(thread const int& bit, thread float4& mapRegion)
{
    return (int(mapRegion.x) & bit) != 0;
}

static inline __attribute__((always_inline))
float2 mapUV(thread const int& bit, thread float4& mapRegion, thread float4& coord)
{
    float2 _142;
    if ((int(mapRegion.y) & bit) != 0)
    {
        _142 = coord.zw;
    }
    else
    {
        _142 = coord.xy;
    }
    return _142;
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
    float3 _1418 = local;
    float2 _1420 = _1418.xy * emissionNormal.w;
    local.x = _1420.x;
    local.y = _1420.y;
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
    bool _200 = (flags & 4) == 0;
    bool _204;
    if (_200)
    {
        _204 = backFace(mapRegion, gl_FrontFacing);
    }
    else
    {
        _204 = _200;
    }
    if (_204)
    {
        discard_fragment();
    }
    bool _209 = mode == 1;
    bool _218;
    if (_209)
    {
        _218 = base.w < mapRegion.z;
    }
    else
    {
        _218 = _209;
    }
    if (_218)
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
    float _1530;
    if (smith > 0.0)
    {
        _1530 = distribution * (0.5 / smith);
    }
    else
    {
        _1530 = 0.0;
    }
    float specular = _1530;
    float schlick = pow(1.0 - vh, 5.0);
    float3 dielectric = mix(base / float3(3.1415927410125732421875), float3(specular), float3(0.039999999105930328369140625 + (0.959999978542327880859375 * schlick)));
    float3 metal = mix(base, float3(1.0), float3(schlick)) * specular;
    return mix(dielectric, metal, float3(metallic)) * (3.1415927410125732421875 * nl);
}

static inline __attribute__((always_inline))
float visibility(thread const float3& p, texture2d<float> shadowMap, sampler shadowMapSmplr)
{
    float2 edge = fast::min(p.xy, float2(1.0) - p.xy);
    float fade = smoothstep(0.0, 0.064999997615814208984375, fast::min(edge.x, edge.y));
    bool _250 = fade == 0.0;
    bool _257;
    if (!_250)
    {
        _257 = p.z < 0.0;
    }
    else
    {
        _257 = _250;
    }
    bool _264;
    if (!_257)
    {
        _264 = p.z > 1.0;
    }
    else
    {
        _264 = _257;
    }
    if (_264)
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
float cascadeVisibility(thread const int& i, thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_360)
{
    float texel = v_360.cascadeTexels[i];
    float count = v_360.cascadeView.w;
    float size = float(int2(shadowMap.get_width(), shadowMap.get_height()).y);
    float radius = fast::max(v_360.cascadeSettings.y / (texel * size), 1.5 / size);
    float4x4 m = v_360.cascadeMatrices[i];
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
    float2 _469;
    if (abs(det) > 9.9999998245167004418121337039338e-15)
    {
        _469 = float2((ex.z * uy.y) - (ey.z * ux.y), (ey.z * ux.x) - (ex.z * uy.x)) / float2(det);
    }
    else
    {
        _469 = float2(0.0);
    }
    float2 slope = _469;
    float limit = (((4.0 * radius) * texel) * size) / v_360.cascadeDepths[i];
    float z = (c.z - ((0.60000002384185791015625 * texel) / v_360.cascadeDepths[i])) - fast::min(length(slope) / size, limit);
    float2 lo = float2(0.5 / size);
    float2 hi = float2(1.0) - lo;
    float v = 0.0;
    for (int k = 0; k < 12; k++)
    {
        float2 offset = _589[k] * radius;
        float2 q = fast::clamp(uv + offset, lo, hi);
        float plane = z + fast::clamp(dot(slope, offset), -limit, limit);
        v += step(plane, shadowMap.sample(shadowMapSmplr, float2((float(i) + q.x) / count, q.y), level(0.0)).x);
    }
    return v / 12.0;
}

static inline __attribute__((always_inline))
float cascadedVisibility(thread const float3& p, thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_360, thread float4& camera)
{
    float depth = dot(p - camera.xyz, v_360.cascadeView.xyz);
    int count = int(v_360.cascadeView.w);
    float previous = v_360.cascadeSettings.w;
    float _702;
    float _722;
    for (int i = 0; i < 4; i++)
    {
        if (i >= count)
        {
            break;
        }
        float split = v_360.cascadeSplits[i];
        if (depth <= split)
        {
            int param = i;
            float3 param_1 = p;
            float3 param_2 = n;
            float3 param_3 = dpdx;
            float3 param_4 = dpdy;
            float v = cascadeVisibility(param, param_1, param_2, param_3, param_4, shadowMap, shadowMapSmplr, v_360);
            float band = (split - previous) * v_360.cascadeSettings.x;
            if (band > 0.0)
            {
                _702 = smoothstep(split - band, split, depth);
            }
            else
            {
                _702 = 0.0;
            }
            float f = _702;
            if (f > 0.0)
            {
                if ((i + 1) < count)
                {
                    int param_5 = i + 1;
                    float3 param_6 = p;
                    float3 param_7 = n;
                    float3 param_8 = dpdx;
                    float3 param_9 = dpdy;
                    _722 = cascadeVisibility(param_5, param_6, param_7, param_8, param_9, shadowMap, shadowMapSmplr, v_360);
                }
                else
                {
                    _722 = 1.0;
                }
                v = mix(v, _722, f);
            }
            return v;
        }
        previous = split;
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float contactShadow(thread const float3& p, thread const float3& n, thread const float3& l, constant LocalLighting& v_360, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr)
{
    float reach = v_360.cascadeSettings.z;
    bool _752 = reach <= 0.0;
    bool _760;
    if (!_752)
    {
        _760 = dot(n, l) <= 0.0;
    }
    else
    {
        _760 = _752;
    }
    if (_760)
    {
        return 1.0;
    }
    float3 start = p + (n * (0.0199999995529651641845703125 * reach));
    for (int k = 1; k <= 8; k++)
    {
        float3 q = start + (l * ((reach * float(k)) / 8.0));
        float4 clip = v_360.cameraViewProjection * float4(q, 1.0);
        if (clip.w <= 0.0)
        {
            break;
        }
        float3 ndc = clip.xyz / float3(clip.w);
        bool _818 = any(abs(ndc.xy) > float2(1.0));
        bool _825;
        if (!_818)
        {
            _825 = ndc.z < 0.0;
        }
        else
        {
            _825 = _818;
        }
        bool _832;
        if (!_825)
        {
            _832 = ndc.z > 1.0;
        }
        else
        {
            _832 = _825;
        }
        if (_832)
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
        float4 hit = v_360.cameraInverse * float4(ndc.xy, d, 1.0);
        float _870 = hit.w;
        float4 _871 = hit;
        float3 _874 = _871.xyz / float3(_870);
        hit.x = _874.x;
        hit.y = _874.y;
        hit.z = _874.z;
        float gap = distance(camera.xyz, q) - distance(camera.xyz, hit.xyz);
        if ((gap > (0.00999999977648258209228515625 * reach)) && (gap < reach))
        {
            return float(k - 1) / 8.0;
        }
    }
    return 1.0;
}

static inline __attribute__((always_inline))
float sunVisibility(thread const float3& n, thread const float3& dpdx, thread const float3& dpdy, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_360, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& shadowCoord, thread float4& sun, thread float3& world)
{
    if (v_360.cascadeView.w < 0.5)
    {
        float3 param = shadowCoord;
        return visibility(param, shadowMap, shadowMapSmplr);
    }
    float3 l = fast::normalize(sun.xyz);
    float3 _933;
    if (dot(n, l) < 0.0)
    {
        _933 = -n;
    }
    else
    {
        _933 = n;
    }
    float3 b = _933;
    float3 param_1 = world;
    float3 param_2 = b;
    float3 param_3 = dpdx;
    float3 param_4 = dpdy;
    float3 param_5 = world;
    float3 param_6 = b;
    float3 param_7 = l;
    return cascadedVisibility(param_1, param_2, param_3, param_4, shadowMap, shadowMapSmplr, v_360, camera) * contactShadow(param_5, param_6, param_7, v_360, camera, sceneDepth, sceneDepthSmplr);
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
    bool _1011 = a.x >= a.y;
    bool _1019;
    if (_1011)
    {
        _1019 = a.x >= a.z;
    }
    else
    {
        _1019 = _1011;
    }
    if (_1019)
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
float localVisibility(thread const int& slot, thread const bool& spot, thread const float3& position, thread const float3& l, thread const float& distanceToLight, thread const float& outerCos, constant LocalLighting& v_360, thread float3& world, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal)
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
    int _1127;
    if (spot)
    {
        _1127 = 0;
    }
    else
    {
        float3 param_2 = receiver - position;
        _1127 = pointFace(param_2);
    }
    int face = _1127;
    float4 clip = v_360.localMatrices[(6 * slot) + face] * float4(receiver, 1.0);
    if (clip.w <= 0.0)
    {
        return 1.0;
    }
    float3 p = clip.xyz / float3(clip.w);
    bool _1165 = p.z < 0.0;
    bool _1172;
    if (!_1165)
    {
        _1172 = p.z > 1.0;
    }
    else
    {
        _1172 = _1165;
    }
    bool _1183;
    if (!_1172)
    {
        _1183 = any(abs(p.xy) > float2(1.000010013580322265625));
    }
    else
    {
        _1183 = _1172;
    }
    if (_1183)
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
float2 environmentFace(thread const float3& direction, thread const float& pitch, constant LocalLighting& v_360)
{
    float c = v_360.localLights[0].z;
    float s = v_360.localLights[0].w;
    float3 d = float3((c * direction.x) - (s * direction.z), direction.y, (s * direction.x) + (c * direction.z));
    float3 param = d;
    int face = pointFace(param);
    float2 st;
    if (face < 2)
    {
        float _1625;
        if (face == 0)
        {
            _1625 = -d.z;
        }
        else
        {
            _1625 = d.z;
        }
        st = float2(_1625, -d.y) / float2(abs(d.x));
    }
    else
    {
        if (face < 4)
        {
            float _1653;
            if (face == 2)
            {
                _1653 = d.z;
            }
            else
            {
                _1653 = -d.z;
            }
            st = float2(d.x, _1653) / float2(abs(d.y));
        }
        else
        {
            float _1672;
            if (face == 4)
            {
                _1672 = d.x;
            }
            else
            {
                _1672 = -d.x;
            }
            st = float2(_1672, -d.y) / float2(abs(d.z));
        }
    }
    float2 param_1 = (st * 0.5) + float2(0.5);
    float param_2 = pitch;
    return float2(float(face), 0.0) + innerTile(param_1, param_2);
}

static inline __attribute__((always_inline))
float3 indirectLight(thread const float3& base, thread const float& metallic, thread const float& roughness, thread const float& ao, thread const float3& n, thread const float3& v, constant LocalLighting& v_360, texture2d<float> environmentMap, sampler environmentMapSmplr)
{
    float intensity = v_360.localLights[0].y;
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
    float2 diffuse = environmentFace(param, param_1, v_360);
    float3 irradianceOverPi = environmentMap.sample(environmentMapSmplr, ((diffuse + float2(0.0, 6.0)) / float2(6.0, 8.0)), level(0.0)).xyz;
    float3 param_2 = reflect(-v, n);
    float param_3 = pitch;
    float2 reflection = environmentFace(param_2, param_3, v_360);
    float row = roughness * 5.0;
    float2 lo = reflection + float2(0.0, floor(row));
    float2 hi = reflection + float2(0.0, ceil(row));
    float3 prefiltered = mix(environmentMap.sample(environmentMapSmplr, (lo / float2(6.0, 8.0)), level(0.0)).xyz, environmentMap.sample(environmentMapSmplr, (hi / float2(6.0, 8.0)), level(0.0)).xyz, float3(fract(row)));
    float2 param_4 = float2(fast::clamp(dot(n, v), 0.0, 1.0), roughness);
    float param_5 = pitch;
    float2 lut = innerTile(param_4, param_5);
    float2 ab = environmentMap.sample(environmentMapSmplr, ((lut + float2(0.0, 7.0)) / float2(6.0, 8.0)), level(0.0)).xy;
    float3 f0 = mix(float3(0.039999999105930328369140625), base, float3(metallic));
    float3 f = (f0 * ab.x) + float3(ab.y);
    return ((prefiltered * f) + (((irradianceOverPi * base) * (1.0 - metallic)) * (float3(1.0) - f))) * (ao * intensity);
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float4 physicalColor(thread float4& mapRegion, thread float4& coord, thread bool& gl_FrontFacing, thread float4& baseFactor, thread float4& albedo, texture2d<float> baseMap, sampler baseMapSmplr, texture2d<float> shadowMap, sampler shadowMapSmplr, constant LocalLighting& v_360, thread float4& camera, texture2d<float> sceneDepth, sampler sceneDepthSmplr, thread float3& shadowCoord, thread float4& sun, thread float3& world, texture2d<float> localLightData, sampler localLightDataSmplr, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal, thread float4& emissionNormal, texture2d<float> environmentMap, sampler environmentMapSmplr, texture2d<float> normalMap, sampler normalMapSmplr, texture2d<float> metalRoughMap, sampler metalRoughMapSmplr, texture2d<float> occlusionMap, sampler occlusionMapSmplr, texture2d<float> emissiveMap, sampler emissiveMapSmplr, thread float4& metalRoughOcclusion, thread float3& screenPosition, thread float2& surfaceMode)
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
        float2 _1907 = metalRoughMap.sample(metalRoughMapSmplr, mapUV(param_7, mapRegion, coord)).yz;
        orm.y = _1907.x;
        orm.z = _1907.y;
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
    float4 _1936 = mappedBase(mapRegion, coord, gl_FrontFacing, baseFactor, albedo, baseMap, baseMapSmplr);
    float4 base = _1936;
    if (backFace(mapRegion, gl_FrontFacing))
    {
        n = -n;
    }
    float metallic = fast::clamp(metalRoughOcclusion.x * orm.z, 0.0, 1.0);
    float roughness = fast::clamp(metalRoughOcclusion.y * orm.y, 0.04500000178813934326171875, 1.0);
    float ao = mix(1.0, orm.x, metalRoughOcclusion.z);
    float3 param_12 = camera.xyz - world;
    float3 param_13 = n;
    float3 v = unitOr(param_12, param_13);
    float3 param_14 = sun.xyz;
    float3 param_15 = float3(0.0);
    float3 l = unitOr(param_14, param_15);
    float3 param_16 = base.xyz;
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
    float3 direct = directBrdf(param_16, param_17, param_18, param_19, param_20, param_21) * sunVisibility(param_24, param_25, param_26, shadowMap, shadowMapSmplr, v_360, camera, sceneDepth, sceneDepthSmplr, shadowCoord, sun, world);
    int first = 0;
    int count = 0;
    if (v_360.localLights[0].x > 0.5)
    {
        float4 grid = v_360.localLights[1];
        float4 slices = v_360.localLights[2];
        float2 ndc = screenPosition.xy / float2(screenPosition.z);
        int2 tile = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), grid.xy - float2(1.0)));
        float range = length(world - camera.xyz);
        int _2054;
        if (range <= slices.x)
        {
            _2054 = 0;
        }
        else
        {
            _2054 = int(floor(log(range / slices.x) * slices.y));
        }
        int slice = _2054;
        if (slice < int(grid.z))
        {
            int cluster = (((slice * int(grid.y)) + tile.y) * int(grid.x)) + tile.x;
            int param_27 = int(grid.w) + (cluster / 2);
            float4 ranges = lightTexel(param_27, localLightData, localLightDataSmplr);
            float2 _2105;
            if ((cluster & 1) == 0)
            {
                _2105 = ranges.xy;
            }
            else
            {
                _2105 = ranges.zw;
            }
            float2 entry = _2105;
            first = int(entry.x);
            count = int(entry.y);
        }
    }
    for (int k = 0; k < count; k++)
    {
        int item = first + k;
        int param_28 = int(v_360.localLights[2].z) + (item / 4);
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
            attenuation *= localVisibility(param_33, param_34, param_35, param_36, param_37, param_38, v_360, world, localShadowMap, localShadowMapSmplr, surfaceNormal);
        }
        float3 param_39 = base.xyz;
        float param_40 = metallic;
        float param_41 = roughness;
        float3 param_42 = n;
        float3 param_43 = v;
        float3 param_44 = toward;
        direct += ((directBrdf(param_39, param_40, param_41, param_42, param_43, param_44) * intensity.xyz) * (attenuation / 3.1415927410125732421875));
    }
    float3 param_45 = base.xyz;
    float param_46 = metallic;
    float param_47 = roughness;
    float param_48 = ao;
    float3 param_49 = n;
    float3 param_50 = v;
    float3 ambient = indirectLight(param_45, param_46, param_47, param_48, param_49, param_50, v_360, environmentMap, environmentMapSmplr);
    float3 radiance = ((direct + ambient) + emission) * sun.w;
    if (surfaceMode.y > 0.5)
    {
        return float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), base.w);
    }
    float3 param_51 = radiance;
    float3 _2360 = linearToSrgb(param_51);
    return float4(_2360, base.w);
}

fragment main0_out main0(main0_in in [[stage_in]], constant LocalLighting& v_360 [[buffer(0)]], texture2d<float> baseMap [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localShadowMap [[texture(2)]], texture2d<float> environmentMap [[texture(3)]], texture2d<float> localLightData [[texture(4)]], texture2d<float> normalMap [[texture(5)]], texture2d<float> metalRoughMap [[texture(6)]], texture2d<float> occlusionMap [[texture(7)]], texture2d<float> emissiveMap [[texture(8)]], texture2d<float> sceneDepth [[texture(9)]], sampler baseMapSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localShadowMapSmplr [[sampler(2)]], sampler environmentMapSmplr [[sampler(3)]], sampler localLightDataSmplr [[sampler(4)]], sampler normalMapSmplr [[sampler(5)]], sampler metalRoughMapSmplr [[sampler(6)]], sampler occlusionMapSmplr [[sampler(7)]], sampler emissiveMapSmplr [[sampler(8)]], sampler sceneDepthSmplr [[sampler(9)]], bool gl_FrontFacing [[front_facing]])
{
    main0_out out = {};
    float4 _2371 = physicalColor(in.mapRegion, in.coord, gl_FrontFacing, in.baseFactor, in.albedo, baseMap, baseMapSmplr, shadowMap, shadowMapSmplr, v_360, in.camera, sceneDepth, sceneDepthSmplr, in.shadowCoord, in.sun, in.world, localLightData, localLightDataSmplr, localShadowMap, localShadowMapSmplr, in.surfaceNormal, in.emissionNormal, environmentMap, environmentMapSmplr, normalMap, normalMapSmplr, metalRoughMap, metalRoughMapSmplr, occlusionMap, occlusionMapSmplr, emissiveMap, emissiveMapSmplr, in.metalRoughOcclusion, in.screenPosition, in.surfaceMode);
    out.pixel = _2371;
    return out;
}
