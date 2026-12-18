#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

struct LocalLighting
{
    float4 localLights[3];
    float4x4 localMatrices[24];
};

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
    float3 _380;
    if (length2 > 9.9999996826552253889678874634872e-21)
    {
        _380 = v * rsqrt(length2);
    }
    else
    {
        _380 = fallback;
    }
    return _380;
}

static inline __attribute__((always_inline))
bool hasMap(thread const int& bit, thread float4& mapRegion)
{
    return (int(mapRegion.x) & bit) != 0;
}

static inline __attribute__((always_inline))
float2 mapUV(thread const int& bit, thread float4& mapRegion, thread float4& coord)
{
    float2 _122;
    if ((int(mapRegion.y) & bit) != 0)
    {
        _122 = coord.zw;
    }
    else
    {
        _122 = coord.xy;
    }
    return _122;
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
    float3 _821 = local;
    float2 _823 = _821.xy * emissionNormal.w;
    local.x = _823.x;
    local.y = _823.y;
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
    bool _180 = (flags & 4) == 0;
    bool _184;
    if (_180)
    {
        _184 = backFace(mapRegion, gl_FrontFacing);
    }
    else
    {
        _184 = _180;
    }
    if (_184)
    {
        discard_fragment();
    }
    bool _189 = mode == 1;
    bool _198;
    if (_189)
    {
        _198 = base.w < mapRegion.z;
    }
    else
    {
        _198 = _189;
    }
    if (_198)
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
    float _933;
    if (smith > 0.0)
    {
        _933 = distribution * (0.5 / smith);
    }
    else
    {
        _933 = 0.0;
    }
    float specular = _933;
    float schlick = powr(1.0 - vh, 5.0);
    float3 dielectric = mix(base / float3(3.1415927410125732421875), float3(specular), float3(0.039999999105930328369140625 + (0.959999978542327880859375 * schlick)));
    float3 metal = mix(base, float3(1.0), float3(schlick)) * specular;
    return mix(dielectric, metal, float3(metallic)) * (3.1415927410125732421875 * nl);
}

static inline __attribute__((always_inline))
float visibility(thread const float3& p, texture2d<float> shadowMap, sampler shadowMapSmplr)
{
    float2 edge = fast::min(p.xy, float2(1.0) - p.xy);
    float fade = smoothstep(0.0, 0.064999997615814208984375, fast::min(edge.x, edge.y));
    bool _230 = fade == 0.0;
    bool _237;
    if (!_230)
    {
        _237 = p.z < 0.0;
    }
    else
    {
        _237 = _230;
    }
    bool _244;
    if (!_237)
    {
        _244 = p.z > 1.0;
    }
    else
    {
        _244 = _237;
    }
    if (_244)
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
float4 lightTexel(thread const int& index, texture2d<float> localLightData, sampler localLightDataSmplr)
{
    return localLightData.read(uint2(int2(index & 255, index >> 8)), 0);
}

static inline __attribute__((always_inline))
int pointFace(thread const float3& ray)
{
    float3 a = abs(ray);
    bool _399 = a.x >= a.y;
    bool _407;
    if (_399)
    {
        _407 = a.x >= a.z;
    }
    else
    {
        _407 = _399;
    }
    if (_407)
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
float localVisibility(thread const int& slot, thread const bool& spot, thread const float3& position, thread const float3& l, thread const float& distanceToLight, thread const float& outerCos, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal, thread float3& world, constant LocalLighting& _536)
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
    int _519;
    if (spot)
    {
        _519 = 0;
    }
    else
    {
        float3 param_2 = receiver - position;
        _519 = pointFace(param_2);
    }
    int face = _519;
    float4 clip = _536.localMatrices[(6 * slot) + face] * float4(receiver, 1.0);
    if (clip.w <= 0.0)
    {
        return 1.0;
    }
    float3 p = clip.xyz / float3(clip.w);
    bool _566 = p.z < 0.0;
    bool _573;
    if (!_566)
    {
        _573 = p.z > 1.0;
    }
    else
    {
        _573 = _566;
    }
    bool _585;
    if (!_573)
    {
        _585 = any(abs(p.xy) > float2(1.000010013580322265625));
    }
    else
    {
        _585 = _573;
    }
    if (_585)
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
float2 environmentFace(thread const float3& direction, thread const float& pitch, constant LocalLighting& _536)
{
    float c = _536.localLights[0].z;
    float s = _536.localLights[0].w;
    float3 d = float3((c * direction.x) - (s * direction.z), direction.y, (s * direction.x) + (c * direction.z));
    float3 param = d;
    int face = pointFace(param);
    float2 st;
    if (face < 2)
    {
        float _1029;
        if (face == 0)
        {
            _1029 = -d.z;
        }
        else
        {
            _1029 = d.z;
        }
        st = float2(_1029, -d.y) / float2(abs(d.x));
    }
    else
    {
        if (face < 4)
        {
            float _1057;
            if (face == 2)
            {
                _1057 = d.z;
            }
            else
            {
                _1057 = -d.z;
            }
            st = float2(d.x, _1057) / float2(abs(d.y));
        }
        else
        {
            float _1076;
            if (face == 4)
            {
                _1076 = d.x;
            }
            else
            {
                _1076 = -d.x;
            }
            st = float2(_1076, -d.y) / float2(abs(d.z));
        }
    }
    float2 param_1 = (st * 0.5) + float2(0.5);
    float param_2 = pitch;
    return float2(float(face), 0.0) + innerTile(param_1, param_2);
}

static inline __attribute__((always_inline))
float3 indirectLight(thread const float3& base, thread const float& metallic, thread const float& roughness, thread const float& ao, thread const float3& n, thread const float3& v, constant LocalLighting& _536, texture2d<float> environmentMap, sampler environmentMapSmplr)
{
    float intensity = _536.localLights[0].y;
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
    float2 diffuse = environmentFace(param, param_1, _536);
    float3 irradianceOverPi = environmentMap.sample(environmentMapSmplr, ((diffuse + float2(0.0, 6.0)) / float2(6.0, 8.0)), level(0.0)).xyz;
    float3 param_2 = reflect(-v, n);
    float param_3 = pitch;
    float2 reflection = environmentFace(param_2, param_3, _536);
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
float3 srgbToLinear(thread const float3& c)
{
    return select(powr((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
}

static inline __attribute__((always_inline))
float3 applyHaze(thread const float3& c, thread float3& world, thread float4& fog, thread float4& camera, thread float4& sun)
{
    if (fog.w <= 0.0)
    {
        return c;
    }
    float3 path = world - camera.xyz;
    float dist = length(path);
    float light = fast::max(0.0, dot(path / float3(fast::max(dist, 0.001000000047497451305389404296875)), sun.xyz));
    float air = 1.0 - exp(((-fog.w) * fast::max(0.0, dist - 3.0)) * (0.86000001430511474609375 + (0.14000000059604644775390625 * fast::clamp(1.0 - (world.y * 0.0500000007450580596923828125), 0.0, 1.0))));
    float3 airColor = mix(float3(0.5299999713897705078125, 0.644999980926513671875, 0.727999985218048095703125), fog.xyz, float3(0.2599999904632568359375 + (0.7400000095367431640625 * powr(light, 4.0))));
    airColor += (float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((0.4199999868869781494140625 * powr(light, 38.0)) + (0.2899999916553497314453125 * powr(light, 7.0))));
    float3 param = airColor;
    return mix(c, srgbToLinear(param), float3(air));
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((powr(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float4 physicalColor(thread float4& mapRegion, thread float4& coord, thread bool& gl_FrontFacing, thread float4& baseFactor, thread float4& albedo, texture2d<float> baseMap, sampler baseMapSmplr, texture2d<float> shadowMap, sampler shadowMapSmplr, texture2d<float> localLightData, sampler localLightDataSmplr, texture2d<float> localShadowMap, sampler localShadowMapSmplr, thread float3& surfaceNormal, thread float3& world, constant LocalLighting& _536, thread float4& emissionNormal, texture2d<float> environmentMap, sampler environmentMapSmplr, thread float4& fog, thread float4& camera, thread float4& sun, texture2d<float> normalMap, sampler normalMapSmplr, texture2d<float> metalRoughMap, sampler metalRoughMapSmplr, texture2d<float> occlusionMap, sampler occlusionMapSmplr, texture2d<float> emissiveMap, sampler emissiveMapSmplr, thread float4& metalRoughOcclusion, thread float3& shadowCoord, thread float3& screenPosition, thread float2& surfaceMode)
{
    float3 emission = emissionNormal.xyz;
    float3 orm = float3(1.0);
    float3 param = surfaceNormal;
    float3 param_1 = float3(0.0, 1.0, 0.0);
    float3 n = unitOr(param, param_1);
    int param_2 = 2;
    if (hasMap(param_2, mapRegion))
    {
        int param_3 = 2;
        float3 param_4 = n;
        float3 param_5 = normalMap.sample(normalMapSmplr, mapUV(param_3, mapRegion, coord)).xyz;
        n = mappedNormal(param_4, param_5, mapRegion, coord, world, emissionNormal);
    }
    int param_6 = 4;
    if (hasMap(param_6, mapRegion))
    {
        int param_7 = 4;
        float2 _1370 = metalRoughMap.sample(metalRoughMapSmplr, mapUV(param_7, mapRegion, coord)).yz;
        orm.y = _1370.x;
        orm.z = _1370.y;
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
    float4 _1400 = mappedBase(mapRegion, coord, gl_FrontFacing, baseFactor, albedo, baseMap, baseMapSmplr);
    float4 base = _1400;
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
    float3 param_22 = shadowCoord;
    float3 direct = directBrdf(param_16, param_17, param_18, param_19, param_20, param_21) * visibility(param_22, shadowMap, shadowMapSmplr);
    int first = 0;
    int count = 0;
    if (_536.localLights[0].x > 0.5)
    {
        float4 grid = _536.localLights[1];
        float4 slices = _536.localLights[2];
        float2 ndc = screenPosition.xy / float2(screenPosition.z);
        int2 tile = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), grid.xy - float2(1.0)));
        float range = length(world - camera.xyz);
        int _1513;
        if (range <= slices.x)
        {
            _1513 = 0;
        }
        else
        {
            _1513 = int(floor(log(range / slices.x) * slices.y));
        }
        int slice = _1513;
        if (slice < int(grid.z))
        {
            int cluster = (((slice * int(grid.y)) + tile.y) * int(grid.x)) + tile.x;
            int param_23 = int(grid.w) + (cluster / 2);
            float4 ranges = lightTexel(param_23, localLightData, localLightDataSmplr);
            float2 _1564;
            if ((cluster & 1) == 0)
            {
                _1564 = ranges.xy;
            }
            else
            {
                _1564 = ranges.zw;
            }
            float2 entry = _1564;
            first = int(entry.x);
            count = int(entry.y);
        }
    }
    for (int k = 0; k < count; k++)
    {
        int item = first + k;
        int param_24 = int(_536.localLights[2].z) + (item / 4);
        int i = int(lightTexel(param_24, localLightData, localLightDataSmplr)[item & 3]);
        int offset = 4 * i;
        int param_25 = offset;
        float4 source = lightTexel(param_25, localLightData, localLightDataSmplr);
        int param_26 = offset + 1;
        float4 intensity = lightTexel(param_26, localLightData, localLightDataSmplr);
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
        int param_27 = offset + 2;
        float4 cone = lightTexel(param_27, localLightData, localLightDataSmplr);
        int param_28 = offset + 3;
        float4 settings = lightTexel(param_28, localLightData, localLightDataSmplr);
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
            int param_29 = int(settings.y) - 1;
            bool param_30 = spot;
            float3 param_31 = source.xyz;
            float3 param_32 = toward;
            float param_33 = sqrt(d2);
            float param_34 = cone.w;
            attenuation *= localVisibility(param_29, param_30, param_31, param_32, param_33, param_34, localShadowMap, localShadowMapSmplr, surfaceNormal, world, _536);
        }
        float3 param_35 = base.xyz;
        float param_36 = metallic;
        float param_37 = roughness;
        float3 param_38 = n;
        float3 param_39 = v;
        float3 param_40 = toward;
        direct += ((directBrdf(param_35, param_36, param_37, param_38, param_39, param_40) * intensity.xyz) * (attenuation / 3.1415927410125732421875));
    }
    float3 param_41 = base.xyz;
    float param_42 = metallic;
    float param_43 = roughness;
    float param_44 = ao;
    float3 param_45 = n;
    float3 param_46 = v;
    float3 ambient = indirectLight(param_41, param_42, param_43, param_44, param_45, param_46, _536, environmentMap, environmentMapSmplr);
    float3 param_47 = (direct + ambient) + emission;
    float3 radiance = applyHaze(param_47, world, fog, camera, sun) * sun.w;
    if (surfaceMode.y > 0.5)
    {
        return float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), base.w);
    }
    float3 param_48 = radiance;
    float3 _1821 = linearToSrgb(param_48);
    return float4(_1821, base.w);
}

fragment main0_out main0(main0_in in [[stage_in]], constant LocalLighting& _536 [[buffer(0)]], texture2d<float> baseMap [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localShadowMap [[texture(2)]], texture2d<float> environmentMap [[texture(3)]], texture2d<float> localLightData [[texture(4)]], texture2d<float> normalMap [[texture(5)]], texture2d<float> metalRoughMap [[texture(6)]], texture2d<float> occlusionMap [[texture(7)]], texture2d<float> emissiveMap [[texture(8)]], sampler baseMapSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localShadowMapSmplr [[sampler(2)]], sampler environmentMapSmplr [[sampler(3)]], sampler localLightDataSmplr [[sampler(4)]], sampler normalMapSmplr [[sampler(5)]], sampler metalRoughMapSmplr [[sampler(6)]], sampler occlusionMapSmplr [[sampler(7)]], sampler emissiveMapSmplr [[sampler(8)]], bool gl_FrontFacing [[front_facing]])
{
    main0_out out = {};
    float4 _1832 = physicalColor(in.mapRegion, in.coord, gl_FrontFacing, in.baseFactor, in.albedo, baseMap, baseMapSmplr, shadowMap, shadowMapSmplr, localLightData, localLightDataSmplr, localShadowMap, localShadowMapSmplr, in.surfaceNormal, in.world, _536, in.emissionNormal, environmentMap, environmentMapSmplr, in.fog, in.camera, in.sun, normalMap, normalMapSmplr, metalRoughMap, metalRoughMapSmplr, occlusionMap, occlusionMapSmplr, emissiveMap, emissiveMapSmplr, in.metalRoughOcclusion, in.shadowCoord, in.screenPosition, in.surfaceMode);
    out.pixel = _1832;
    return out;
}
