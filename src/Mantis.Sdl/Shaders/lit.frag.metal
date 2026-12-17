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
    float4 albedo [[user(locn0)]];
    float2 coord [[user(locn1)]];
    float3 world [[user(locn2)]];
    float3 surfaceNormal [[user(locn3)]];
    float3 shadowCoord [[user(locn4)]];
    float4 camera [[user(locn5), flat]];
    float4 sun [[user(locn6), flat]];
    float4 pointSource [[user(locn7), flat]];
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
    float3 _520;
    if (length2 > 9.9999996826552253889678874634872e-21)
    {
        _520 = v * rsqrt(length2);
    }
    else
    {
        _520 = fallback;
    }
    return _520;
}

static inline __attribute__((always_inline))
float3 srgbToLinear(thread const float3& c)
{
    return select(powr((c + float3(0.054999999701976776123046875)) / float3(1.05499994754791259765625), float3(2.400000095367431640625)), c / float3(12.9200000762939453125), c <= float3(0.040449999272823333740234375));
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
    float3 _653 = local;
    float2 _655 = _653.xy * emissionNormal.w;
    local.x = _655.x;
    local.y = _655.y;
    float3 param = ((tangent * local.x) + ((bitangent * sign(handedness)) * local.y)) + (n * local.z);
    float3 param_1 = n;
    return unitOr(param, param_1);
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
    float _765;
    if (smith > 0.0)
    {
        _765 = distribution * (0.5 / smith);
    }
    else
    {
        _765 = 0.0;
    }
    float specular = _765;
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
    bool _161 = fade == 0.0;
    bool _168;
    if (!_161)
    {
        _168 = p.z < 0.0;
    }
    else
    {
        _168 = _161;
    }
    bool _175;
    if (!_168)
    {
        _175 = p.z > 1.0;
    }
    else
    {
        _175 = _168;
    }
    if (_175)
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
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((powr(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

static inline __attribute__((always_inline))
float4 physicalColor(texture2d<float> shadowMap, sampler shadowMapSmplr, thread float4& camera, thread float4& sun, thread float3& world, thread float2& coord, thread float4& emissionNormal, thread float4& baseFactor, thread float4& albedo, thread float3& surfaceNormal, thread float4& metalRoughOcclusion, thread float4& mapRegion, texture2d<float> atlas, sampler atlasSmplr, thread float3& shadowCoord, thread float2& surfaceMode)
{
    float4 base = baseFactor * albedo;
    float3 emission = emissionNormal.xyz;
    float3 orm = float3(1.0);
    float3 param = surfaceNormal;
    float3 param_1 = float3(0.0, 1.0, 0.0);
    float3 n = unitOr(param, param_1);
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
    float3 param_6 = camera.xyz - world;
    float3 param_7 = n;
    float3 v = unitOr(param_6, param_7);
    float3 param_8 = sun.xyz;
    float3 param_9 = float3(0.0);
    float3 l = unitOr(param_8, param_9);
    float3 param_10 = base.xyz;
    float param_11 = metallic;
    float param_12 = roughness;
    float3 param_13 = n;
    float3 param_14 = v;
    float3 param_15 = l;
    float3 param_16 = shadowCoord;
    float3 direct = directBrdf(param_10, param_11, param_12, param_13, param_14, param_15) * visibility(param_16, shadowMap, shadowMapSmplr);
    float3 ambient = ((base.xyz * 0.119999997317790985107421875) * (1.0 - metallic)) * ao;
    float3 radiance = ((direct + ambient) + emission) * sun.w;
    if (surfaceMode.y > 0.5)
    {
        return float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), base.w);
    }
    float3 param_17 = radiance;
    float3 _1003 = linearToSrgb(param_17);
    return float4(_1003, base.w);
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
float3 sky(thread const float3& dir, thread const float& light, thread float4& fog, thread float4& camera)
{
    float up = fast::max(dir.y, 0.0);
    float3 c = mix(fog.xyz, float3(0.23000000417232513427734375, 0.5299999713897705078125, 0.7400000095367431640625), float3(smoothstep(0.0, 0.540000021457672119140625, up)));
    c = mix(c, float3(0.104999996721744537353515625, 0.2750000059604644775390625, 0.519999980926513671875), float3(smoothstep(0.4600000083446502685546875, 1.0, up)));
    float halo = powr(light, 9.0);
    c += (float3(0.38999998569488525390625, 0.20499999821186065673828125, 0.0350000001490116119384765625) * halo);
    float2 st = (dir.xz * (1.64999997615814208984375 / (up + 0.085000000894069671630859375))) + float2(camera.w * 0.0089999996125698089599609375, 0.0);
    float2 param = st;
    float2 param_1 = st * 2.150000095367431640625;
    float2 param_2 = st * 5.19999980926513671875;
    float cloud = ((0.550000011920928955078125 * _noise2(param)) + (0.2899999916553497314453125 * _noise2(param_1))) + (0.1599999964237213134765625 * _noise2(param_2));
    float cover = smoothstep(0.4799999892711639404296875, 0.7200000286102294921875, cloud) * smoothstep(0.014999999664723873138427734375, 0.189999997615814208984375, up);
    float3 cloudTint = mix(float3(1.0, 0.903999984264373779296875, 0.765999972820281982421875), float3(0.606000006198883056640625, 0.6549999713897705078125, 0.732999980449676513671875), float3(smoothstep(0.540000021457672119140625, 0.75, cloud)));
    c = mix(c, cloudTint + (float3(0.2800000011920928955078125, 0.15199999511241912841796875, 0.02500000037252902984619140625) * halo), float3(cover * 0.85000002384185791015625));
    c += (float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((powr(light, 74.0) * 0.550000011920928955078125) + (0.62000000476837158203125 * powr(light, 580.0))));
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

fragment main0_out main0(main0_in in [[stage_in]], texture2d<float> atlas [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], sampler atlasSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]])
{
    main0_out out = {};
    float kind = in.surfaceMode.x;
    if (kind == 8.0)
    {
        out.pixel = physicalColor(shadowMap, shadowMapSmplr, in.camera, in.sun, in.world, in.coord, in.emissionNormal, in.baseFactor, in.albedo, in.surfaceNormal, in.metalRoughOcclusion, in.mapRegion, atlas, atlasSmplr, in.shadowCoord, in.surfaceMode);
        return out;
    }
    float3 path = in.world - in.camera.xyz;
    float dist = fast::max(0.001000000047497451305389404296875, length(path));
    float3 ray = path / float3(dist);
    float light = fast::max(0.0, dot(ray, in.sun.xyz));
    float2 ndc = in.screenPosition.xy / float2(in.screenPosition.z);
    if (kind == 7.0)
    {
        float3 param = ray;
        float param_1 = light;
        float3 param_2 = sky(param, param_1, in.fog, in.camera);
        float2 param_3 = ndc;
        float3 _1066 = grade(param_2, param_3, in.sun);
        out.pixel = float4(_1066, 1.0);
        return out;
    }
    float4 base = in.albedo * atlas.sample(atlasSmplr, in.coord);
    float3 n = fast::normalize(in.surfaceNormal);
    float3 h = fast::normalize(in.sun.xyz - ray);
    float3 rgb = base.xyz;
    float3 param_4 = in.shadowCoord;
    float shadow = visibility(param_4, shadowMap, shadowMapSmplr);
    float daylight = fast::max(0.0, dot(n, in.sun.xyz));
    float time = in.camera.w;
    float2 plane = in.world.xz + (float2(0.370999991893768310546875, 1.03299999237060546875) * in.world.y);
    float2 param_5 = floor(plane * 24.0);
    float detail = hash21(param_5) - 0.5;
    float2 param_6 = plane * 2.400000095367431640625;
    float mottling = _noise2(param_6) - 0.5;
    float local = (1.0 + (0.09399999678134918212890625 * detail)) + (0.115000002086162567138671875 * mottling);
    float flashDist = length(in.world - in.pointSource.xyz);
    float heat = in.pointSource.w / (1.0 + ((flashDist * flashDist) * 0.10999999940395355224609375));
    float3 c;
    if (kind == 2.0)
    {
        float2 p = in.world.xz;
        float2 param_7 = (p * float2(1.89999997615814208984375, 9.0)) + float2(time * 0.550000011920928955078125, time * 0.87000000476837158203125);
        float wave = _noise2(param_7);
        float swell = sin(((p.y * 5.0) + (p.x * 2.099999904632568359375)) + (time * 2.400000095367431640625));
        float3 wn = fast::normalize(float3((0.070000000298023223876953125 * swell) + (0.14000000059604644775390625 * (wave - 0.5)), 1.0, (0.20999999344348907470703125 * (wave - 0.5)) + (0.0379999987781047821044921875 * swell)));
        float3 r = reflect(ray, wn);
        float fresnel = 0.14000000059604644775390625 + (0.7799999713897705078125 * powr(1.0 - fast::clamp(dot(wn, -ray), 0.0, 1.0), 3.0));
        float glint = powr(fast::max(dot(r, in.sun.xyz), 0.0), 138.0);
        c = mix(rgb * (0.62999999523162841796875 + (wave * 0.17000000178813934326171875)), mix(in.fog.xyz, float3(0.25, 0.4900000095367431640625, 0.61000001430511474609375), float3(fast::clamp(r.y * 1.89999997615814208984375, 0.0, 1.0))), float3(fresnel));
        c = (c * (0.550000011920928955078125 + (0.449999988079071044921875 * shadow))) + ((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((glint * 2.099999904632568359375) + (0.2199999988079071044921875 * powr(light, 9.0)))) * shadow);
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
                    float2 param_8 = plane * float2(3.0, 29.0);
                    local += (0.12999999523162841796875 * (_noise2(param_8) - 0.5));
                }
                float3 ambient = mix(float3(0.3499999940395355224609375, 0.300000011920928955078125, 0.3400000035762786865234375), float3(0.670000016689300537109375, 0.773999989032745361328125, 0.9240000247955322265625), float3(0.5 + (0.5 * n.y)));
                ambient *= (0.839999973773956298828125 + (0.1599999964237213134765625 * smoothstep(0.0, 1.2999999523162841796875, in.world.y)));
                float3 direct = float3(1.03999996185302734375, 0.660000026226043701171875, 0.31400001049041748046875) * daylight;
                if (kind == 1.0)
                {
                    direct += (float3(0.3499999940395355224609375, 0.2537499964237213134765625, 0.13510000705718994140625) * powr(light, 3.5));
                    ambient *= float3(0.939999997615814208984375, 1.03999996185302734375, 0.89999997615814208984375);
                }
                ambient += ((float3(0.122000001370906829833984375, 0.114000000059604644775390625, 0.105999998748302459716796875) * fast::max(dot(-ray, n), 0.0)) * (1.0 - smoothstep(1.0, 8.0, dist)));
                c = (rgb * (ambient + (direct * shadow))) * local;
                bool _1387 = kind == 4.0;
                bool _1394;
                if (_1387)
                {
                    _1394 = n.y > 0.800000011920928955078125;
                }
                else
                {
                    _1394 = _1387;
                }
                if (_1394)
                {
                    float2 param_9 = in.world.xz * 0.540000021457672119140625;
                    float wet = smoothstep(0.310000002384185791015625, 0.63999998569488525390625, _noise2(param_9) + (mottling * 0.1599999964237213134765625));
                    float sheen = powr(1.0 - fast::min(1.0, abs(dot(n, ray))), 3.0);
                    c *= (1.0 - (0.23000000417232513427734375 * wet));
                    c += (((float3(0.23000000417232513427734375, 0.2730000019073486328125, 0.291999995708465576171875) * wet) * sheen) * (0.75 + (detail * 0.319999992847442626953125)));
                    c += (((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * shadow) * powr(fast::max(dot(n, h) + (0.02199999988079071044921875 * mottling), 0.0), 74.0)) * (0.100000001490116119384765625 + (0.63999998569488525390625 * wet)));
                }
                c += (((rgb + float3(0.2199999988079071044921875)) * heat) * float3(1.4500000476837158203125, 0.569999992847442626953125, 0.119999997317790985107421875));
                c += (((float3(0.2599999904632568359375, 0.1459999978542327880859375, 0.070000000298023223876953125) * shadow) * powr(fast::max(1.0 - abs(dot(ray, n)), 0.0), 3.0)) * light);
            }
        }
    }
    float air = 1.0 - exp(((-in.fog.w) * fast::max(0.0, dist - 3.0)) * (0.86000001430511474609375 + (0.14000000059604644775390625 * fast::clamp(1.0 - (in.world.y * 0.0500000007450580596923828125), 0.0, 1.0))));
    float3 airColor = mix(float3(0.5299999713897705078125, 0.644999980926513671875, 0.727999985218048095703125), in.fog.xyz, float3(0.2599999904632568359375 + (0.7400000095367431640625 * powr(light, 4.0))));
    c = mix(c, airColor, float3(air));
    c += ((float3(1.0, 0.72500002384185791015625, 0.3860000073909759521484375) * ((0.4199999868869781494140625 * powr(light, 38.0)) + (0.2899999916553497314453125 * powr(light, 7.0)))) * (air + 0.054999999701976776123046875));
    float3 param_10 = c;
    float2 param_11 = ndc;
    float3 _1539 = grade(param_10, param_11, in.sun);
    out.pixel = float4(_1539, base.w);
    return out;
}
