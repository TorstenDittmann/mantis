#pragma clang diagnostic ignored "-Wmissing-prototypes"

#include <metal_stdlib>
#include <simd/simd.h>

using namespace metal;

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

struct Fog
{
    float4x4 fogMatrices[2];
    float4 fogData[32];
};

struct main0_out
{
    float4 pixel [[color(0)]];
};

static inline __attribute__((always_inline))
float dither(thread const float2& p)
{
    return fract(52.98291778564453125 * fract(dot(p, float2(0.067110560834407806396484375, 0.005837149918079376220703125))));
}

static inline __attribute__((always_inline))
float phase(thread const float& g, thread const float& c)
{
    float d = (1.0 + (g * g)) - ((2.0 * g) * c);
    return (1.0 - (g * g)) / ((12.56637096405029296875 * d) * sqrt(d));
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
float sunShadow(thread const float3& p, constant LocalLighting& v_333, constant Fog& v_350, texture2d<float> shadowMap, sampler shadowMapSmplr)
{
    int count = int(v_333.cascadeView.w);
    if (count == 0)
    {
        float4 c = v_350.fogMatrices[1] * float4(p, 1.0);
        float3 q = c.xyz / float3(c.w);
        float2 uv = (q.xy * 0.5) + float2(0.5);
        uv.y = 1.0 - uv.y;
        bool _382 = any(uv < float2(0.0));
        bool _389;
        if (!_382)
        {
            _389 = any(uv > float2(1.0));
        }
        else
        {
            _389 = _382;
        }
        bool _396;
        if (!_389)
        {
            _396 = q.z > 1.0;
        }
        else
        {
            _396 = _389;
        }
        if (_396)
        {
            return 1.0;
        }
        return step(q.z - 0.00150000001303851604461669921875, shadowMap.sample(shadowMapSmplr, uv, level(0.0)).x);
    }
    float depth = dot(p - v_350.fogData[0].xyz, v_333.cascadeView.xyz);
    for (int i = 0; i < 4; i++)
    {
        if (i >= count)
        {
            break;
        }
        if (depth > v_333.cascadeSplits[i])
        {
            continue;
        }
        float4 c_1 = v_333.cascadeMatrices[i] * float4(p, 1.0);
        float2 uv_1 = (c_1.xy * 0.5) + float2(0.5);
        uv_1.y = 1.0 - uv_1.y;
        bool _472 = any(uv_1 < float2(0.0));
        bool _479;
        if (!_472)
        {
            _479 = any(uv_1 > float2(1.0));
        }
        else
        {
            _479 = _472;
        }
        bool _486;
        if (!_479)
        {
            _486 = c_1.z > 1.0;
        }
        else
        {
            _486 = _479;
        }
        if (_486)
        {
            return 1.0;
        }
        float z = c_1.z - ((1.5 * v_333.cascadeTexels[i]) / v_333.cascadeDepths[i]);
        return step(z, shadowMap.sample(shadowMapSmplr, float2((float(i) + uv_1.x) / float(count), uv_1.y), level(0.0)).x);
    }
    return 1.0;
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
    bool _217 = layer.y <= 0.0;
    bool _225;
    if (!_217)
    {
        _225 = motion.w <= 0.0;
    }
    else
    {
        _225 = _217;
    }
    bool _233;
    if (!_225)
    {
        _233 = l.y <= 0.00999999977648258209228515625;
    }
    else
    {
        _233 = _225;
    }
    if (_233)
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
float4 lightTexel(thread const int& index, texture2d<float> localLightData, sampler localLightDataSmplr)
{
    return localLightData.read(uint2(int2(index & 255, index >> 8)), 0);
}

static inline __attribute__((always_inline))
float3 localScatter(thread const float3& p, thread const float& range, thread const int2& tile, thread const float3& ray, thread const float& g, constant LocalLighting& v_333, texture2d<float> localLightData, sampler localLightDataSmplr)
{
    if (v_333.localLights[0].x < 0.5)
    {
        return float3(0.0);
    }
    float4 grid = v_333.localLights[1];
    float4 slices = v_333.localLights[2];
    int _556;
    if (range <= slices.x)
    {
        _556 = 0;
    }
    else
    {
        _556 = int(floor(log(range / slices.x) * slices.y));
    }
    int slice = _556;
    if (slice >= int(grid.z))
    {
        return float3(0.0);
    }
    int cluster = (((slice * int(grid.y)) + tile.y) * int(grid.x)) + tile.x;
    int param = int(grid.w) + (cluster / 2);
    float4 ranges = lightTexel(param, localLightData, localLightDataSmplr);
    float2 _608;
    if ((cluster & 1) == 0)
    {
        _608 = ranges.xy;
    }
    else
    {
        _608 = ranges.zw;
    }
    float2 entry = _608;
    int first = int(entry.x);
    int count = int(entry.y);
    float3 sum = float3(0.0);
    for (int k = 0; k < count; k++)
    {
        int item = first + k;
        int param_1 = int(slices.z) + (item / 4);
        int i = int(lightTexel(param_1, localLightData, localLightDataSmplr)[item & 3]);
        int param_2 = 4 * i;
        float4 source = lightTexel(param_2, localLightData, localLightDataSmplr);
        int param_3 = (4 * i) + 1;
        float4 intensity = lightTexel(param_3, localLightData, localLightDataSmplr);
        float3 delta = source.xyz - p;
        float d2 = dot(delta, delta);
        float r2 = source.w * source.w;
        if ((d2 <= 9.9999996826552253889678874634872e-21) || (d2 >= r2))
        {
            continue;
        }
        float3 toward = delta * rsqrt(d2);
        float ratio = d2 / r2;
        float cutoff = fast::max(0.0, 1.0 - (ratio * ratio));
        float attenuation = (cutoff * cutoff) / fast::max(d2, 0.00999999977648258209228515625);
        if (intensity.w > 0.5)
        {
            int param_4 = (4 * i) + 2;
            float4 cone = lightTexel(param_4, localLightData, localLightDataSmplr);
            int param_5 = (4 * i) + 3;
            float outer = lightTexel(param_5, localLightData, localLightDataSmplr).x;
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w)
            {
                continue;
            }
            if (outer > cone.w)
            {
                attenuation *= smoothstep(cone.w, outer, angle);
            }
        }
        float param_6 = g;
        float param_7 = dot(ray, toward);
        sum += ((intensity.xyz * attenuation) * phase(param_6, param_7));
    }
    return sum;
}

static inline __attribute__((always_inline))
float cloudProfile(thread const float& h)
{
    return smoothstep(0.0, 0.25, h) * smoothstep(1.0, 0.550000011920928955078125, h);
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

fragment main0_out main0(constant LocalLighting& v_333 [[buffer(0)]], constant Fog& v_350 [[buffer(1)]], texture2d<float> sceneDepth [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localLightData [[texture(2)]], sampler sceneDepthSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localLightDataSmplr [[sampler(2)]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int2 size = int2(sceneDepth.get_width(), sceneDepth.get_height());
    int2 texel = min(int2(gl_FragCoord.xy), (size - int2(1)));
    float2 ndc = ((gl_FragCoord.xy / float2(size)) * 2.0) - float2(1.0);
    ndc.y = -ndc.y;
    float d = sceneDepth.read(uint2(texel), 0).x;
    bool sky = d >= 1.0;
    float4 hit = v_350.fogMatrices[0] * float4(ndc, d, 1.0);
    float3 eye = v_350.fogData[0].xyz;
    float3 l = fast::normalize(v_350.fogData[1].xyz);
    float3 path = (hit.xyz / float3(hit.w)) - eye;
    float dist = length(path);
    bool _869 = !(dist > 9.9999997473787516355514526367188e-06);
    bool _877;
    if (!_869)
    {
        _877 = !(dist < 1000000015047466219876688855040.0);
    }
    else
    {
        _877 = _869;
    }
    if (_877)
    {
        out.pixel = float4(0.0, 0.0, 0.0, 1.0);
        return out;
    }
    float3 ray = path / float3(dist);
    float time = v_350.fogData[0].w;
    float g = v_350.fogData[3].z;
    float limit = fast::min(dist, v_350.fogData[3].w);
    int steps = max(int(v_350.fogData[4].z), 1);
    float2 rows = gl_FragCoord.xy;
    rows.y = float(size.y) - rows.y;
    float dt = limit / float(steps);
    float2 param = rows;
    float offset = dither(param);
    float4 grid = v_333.localLights[1];
    int2 tile = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), fast::max(grid.xy - float2(1.0), float2(0.0))));
    int volumes = int(v_350.fogData[5].w);
    bool _950 = v_350.fogData[6].y > 0.0;
    bool _956;
    if (_950)
    {
        _956 = v_350.fogData[7].w > 0.0;
    }
    else
    {
        _956 = _950;
    }
    bool clouds = _956;
    float param_1 = g;
    float param_2 = dot(ray, l);
    float sunPhase = (3.1415927410125732421875 * v_350.fogData[4].x) * phase(param_1, param_2);
    float3 scattered = float3(0.0);
    float transmittance = 1.0;
    for (int k = 0; k < 256; k++)
    {
        if (k >= steps)
        {
            break;
        }
        float t = (float(k) + offset) * dt;
        float3 p = eye + (ray * t);
        float fog = v_350.fogData[2].w * exp((-v_350.fogData[3].y) * fast::max(p.y - v_350.fogData[3].x, 0.0));
        float extinction = fog;
        float3 albedo = v_350.fogData[2].xyz * fog;
        for (int v = 0; v < 8; v++)
        {
            if (v >= volumes)
            {
                break;
            }
            float4 sphere = v_350.fogData[8 + (3 * v)];
            float4 material = v_350.fogData[9 + (3 * v)];
            float3 local = p - sphere.xyz;
            float r2 = dot(local, local) / (sphere.w * sphere.w);
            bool _1066 = r2 >= 1.0;
            bool _1073;
            if (!_1066)
            {
                _1073 = material.w <= 0.0;
            }
            else
            {
                _1073 = _1066;
            }
            if (_1073)
            {
                continue;
            }
            float3 w = (local - (v_350.fogData[10 + (3 * v)].xyz * time)) * (3.0 / sphere.w);
            float2 param_3 = w.xz + float2(1.7000000476837158203125);
            float2 param_4 = (w.xy * 1.2999999523162841796875) + float2(4.099999904632568359375);
            float billow = 0.5 * (_noise2(param_3) + _noise2(param_4));
            float density = ((material.w * (1.0 - r2)) * (1.0 - r2)) * (0.300000011920928955078125 + (1.39999997615814208984375 * billow));
            extinction += density;
            albedo += (material.xyz * density);
        }
        if (extinction <= 1.0000000116860974230803549289703e-07)
        {
            continue;
        }
        float3 param_5 = p;
        float sun = sunShadow(param_5, v_333, v_350, shadowMap, shadowMapSmplr);
        if (clouds && (sun > 0.0))
        {
            float3 param_6 = p;
            float3 param_7 = l;
            float param_8 = time;
            float4 param_9 = v_350.fogData[6];
            float4 param_10 = v_350.fogData[7];
            sun *= cloudShadow(param_6, param_7, param_8, param_9, param_10);
        }
        float3 light = float3(sunPhase * sun) + v_350.fogData[5].xyz;
        if (v_350.fogData[4].y > 0.0)
        {
            float3 param_11 = p;
            float param_12 = t;
            int2 param_13 = tile;
            float3 param_14 = ray;
            float param_15 = g;
            light += (localScatter(param_11, param_12, param_13, param_14, param_15, v_333, localLightData, localLightDataSmplr) * v_350.fogData[4].y);
        }
        float fade = exp((-extinction) * dt);
        scattered += ((((albedo * transmittance) * light) * (1.0 - fade)) / float3(extinction));
        transmittance *= fade;
    }
    bool _1224 = sky && clouds;
    bool _1230;
    if (_1224)
    {
        _1230 = ray.y > 0.00999999977648258209228515625;
    }
    else
    {
        _1230 = _1224;
    }
    if (_1230)
    {
        float lo = (v_350.fogData[6].x - eye.y) / ray.y;
        float hi = ((v_350.fogData[6].x + v_350.fogData[6].y) - eye.y) / ray.y;
        float start = fast::max(fast::min(lo, hi), 0.0);
        float end = fast::min(fast::max(lo, hi), start + ((4.0 * v_350.fogData[6].y) / fast::max(ray.y, 0.20000000298023223876953125)));
        float horizon = smoothstep(0.00999999977648258209228515625, 0.119999997317790985107421875, ray.y);
        if ((end > start) && (horizon > 0.0))
        {
            int cloudSteps = max((steps / 2), 4);
            float ct = (end - start) / float(cloudSteps);
            float param_16 = 0.5;
            float param_17 = dot(ray, l);
            float cloudPhase = (3.1415927410125732421875 * v_350.fogData[4].x) * (0.119999997317790985107421875 + phase(param_16, param_17));
            float3 cloudLight = float3(0.0);
            float cloudTransmittance = 1.0;
            for (int k_1 = 0; k_1 < 128; k_1++)
            {
                if (k_1 >= cloudSteps)
                {
                    break;
                }
                float3 p_1 = eye + (ray * (start + ((float(k_1) + offset) * ct)));
                float h = (p_1.y - v_350.fogData[6].x) / v_350.fogData[6].y;
                float2 param_18 = p_1.xz;
                float param_19 = time;
                float4 param_20 = v_350.fogData[6];
                float4 param_21 = v_350.fogData[7];
                float cover = cloudCover(param_18, param_19, param_20, param_21);
                float param_22 = h;
                float density_1 = ((horizon * cover) * cloudProfile(param_22)) * v_350.fogData[6].w;
                if (density_1 <= 1.0000000116860974230803549289703e-07)
                {
                    continue;
                }
                float above = ((((cover * v_350.fogData[6].w) * v_350.fogData[6].y) * fast::max(1.0 - h, 0.0)) * 0.60000002384185791015625) / fast::max(l.y, 0.0500000007450580596923828125);
                float sunlit = fast::max(exp(-above), 0.300000011920928955078125 * exp((-0.25) * above)) * step(0.0, l.y);
                float3 light_1 = float3(cloudPhase * sunlit) + (v_350.fogData[5].xyz * 3.0);
                float s = exp((-density_1) * ct);
                cloudLight += ((light_1 * cloudTransmittance) * (1.0 - s));
                cloudTransmittance *= s;
            }
            scattered += (cloudLight * transmittance);
            transmittance *= cloudTransmittance;
        }
    }
    float3 radiance = scattered * v_350.fogData[1].w;
    if (v_350.fogData[4].w > 0.5)
    {
        out.pixel = float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), transmittance);
        return out;
    }
    float coverage = 1.0 - transmittance;
    float3 _1473;
    if (coverage > 9.9999997473787516355514526367188e-06)
    {
        float3 param_23 = radiance / float3(coverage);
        float3 _1481 = linearToSrgb(param_23);
        _1473 = _1481 * coverage;
    }
    else
    {
        _1473 = float3(0.0);
    }
    float3 display = _1473;
    out.pixel = float4(fast::max(display + float3(((offset - 0.5) / 255.0) * coverage), float3(0.0)), transmittance);
    return out;
}
