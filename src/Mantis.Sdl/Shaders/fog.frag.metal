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
    float4 cloudLayer;
    float4 cloudMotion;
    float4 weatherData[20];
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
float shelterCover(thread const float3& p, constant LocalLighting& v_313)
{
    int count = int(v_313.weatherData[1].w);
    float2 slant = v_313.weatherData[2].xy / float2(fast::max(v_313.weatherData[3].w, 0.001000000047497451305389404296875));
    float cover = 0.0;
    for (int i = 0; i < 8; i++)
    {
        if (i >= count)
        {
            break;
        }
        float3 lo = v_313.weatherData[4 + (2 * i)].xyz;
        float3 hi = v_313.weatherData[5 + (2 * i)].xyz;
        float h = lo.y - p.y;
        if (h < 0.0)
        {
            continue;
        }
        float2 q = p.xz - (slant * h);
        float inside = fast::min(fast::min(q.x - lo.x, hi.x - q.x), fast::min(q.y - lo.z, hi.z - q.y));
        float edge = 0.07999999821186065673828125 + (0.02999999932944774627685546875 * h);
        cover = fast::max(cover, smoothstep(-edge, edge, inside));
    }
    return cover;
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
float sunShadow(thread const float3& p, constant LocalLighting& v_313, constant Fog& v_823, texture2d<float> shadowMap, sampler shadowMapSmplr)
{
    int count = int(v_313.cascadeView.w);
    if (count == 0)
    {
        float4 c = v_823.fogMatrices[1] * float4(p, 1.0);
        float3 q = c.xyz / float3(c.w);
        float2 uv = (q.xy * 0.5) + float2(0.5);
        uv.y = 1.0 - uv.y;
        bool _854 = any(uv < float2(0.0));
        bool _861;
        if (!_854)
        {
            _861 = any(uv > float2(1.0));
        }
        else
        {
            _861 = _854;
        }
        bool _868;
        if (!_861)
        {
            _868 = q.z > 1.0;
        }
        else
        {
            _868 = _861;
        }
        if (_868)
        {
            return 1.0;
        }
        return step(q.z - 0.00150000001303851604461669921875, shadowMap.sample(shadowMapSmplr, uv, level(0.0)).x);
    }
    float depth = dot(p - v_823.fogData[0].xyz, v_313.cascadeView.xyz);
    for (int i = 0; i < 4; i++)
    {
        if (i >= count)
        {
            break;
        }
        if (depth > v_313.cascadeSplits[i])
        {
            continue;
        }
        float4 c_1 = v_313.cascadeMatrices[i] * float4(p, 1.0);
        float2 uv_1 = (c_1.xy * 0.5) + float2(0.5);
        uv_1.y = 1.0 - uv_1.y;
        bool _940 = any(uv_1 < float2(0.0));
        bool _947;
        if (!_940)
        {
            _947 = any(uv_1 > float2(1.0));
        }
        else
        {
            _947 = _940;
        }
        bool _954;
        if (!_947)
        {
            _954 = c_1.z > 1.0;
        }
        else
        {
            _954 = _947;
        }
        if (_954)
        {
            return 1.0;
        }
        float z = c_1.z - ((1.5 * v_313.cascadeTexels[i]) / v_313.cascadeDepths[i]);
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
    bool _229 = layer.y <= 0.0;
    bool _237;
    if (!_229)
    {
        _237 = motion.w <= 0.0;
    }
    else
    {
        _237 = _229;
    }
    bool _245;
    if (!_237)
    {
        _245 = l.y <= 0.00999999977648258209228515625;
    }
    else
    {
        _245 = _237;
    }
    if (_245)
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
float3 localScatter(thread const float3& p, thread const float& range, thread const int2& tile, thread const float3& ray, thread const float& g, constant LocalLighting& v_313, texture2d<float> localLightData, sampler localLightDataSmplr)
{
    if (v_313.localLights[0].x < 0.5)
    {
        return float3(0.0);
    }
    float4 grid = v_313.localLights[1];
    float4 slices = v_313.localLights[2];
    int _1022;
    if (range <= slices.x)
    {
        _1022 = 0;
    }
    else
    {
        _1022 = int(floor(log(range / slices.x) * slices.y));
    }
    int slice = _1022;
    if (slice >= int(grid.z))
    {
        return float3(0.0);
    }
    int cluster = (((slice * int(grid.y)) + tile.y) * int(grid.x)) + tile.x;
    int param = int(grid.w) + (cluster / 2);
    float4 ranges = lightTexel(param, localLightData, localLightDataSmplr);
    float2 _1074;
    if ((cluster & 1) == 0)
    {
        _1074 = ranges.xy;
    }
    else
    {
        _1074 = ranges.zw;
    }
    float2 entry = _1074;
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
float4 precipitation(thread const float3& eye, thread const float3& ray, thread const float& dist, thread const float& time, thread const float3& sky, thread const float3& sunlit, constant LocalLighting& v_313)
{
    float rain = v_313.weatherData[0].w;
    float snow = v_313.weatherData[2].z;
    float flat2 = dot(ray.xz, ray.xz);
    if (((rain + snow) <= 0.0) || (flat2 < 9.9999997473787516355514526367188e-05))
    {
        return float4(0.0);
    }
    float flatLength = sqrt(flat2);
    float angle = precise::atan2(ray.z, ray.x);
    float2 tangent = float2(-ray.z, ray.x) / float2(flatLength);
    float3 sum = float3(0.0);
    float covered = 0.0;
    for (int layer = 0; layer < 4; layer++)
    {
        float radius = 1.5 * exp2(float(layer));
        float t = radius / flatLength;
        if (t >= dist)
        {
            break;
        }
        float3 p = eye + (ray * t);
        float3 param = p;
        if (shelterCover(param, v_313) > 0.5)
        {
            continue;
        }
        float u = angle * radius;
        float seed = float(layer) * 13.69999980926513671875;
        if (rain > 0.0)
        {
            float fall = 9.0;
            float x = u + ((p.y * dot(v_313.weatherData[2].xy, tangent)) / fall);
            float y = p.y + (fall * time);
            float2 cell = floor(float2(x / 0.25, y / 2.5)) + float2(seed);
            float2 param_1 = cell;
            float h = hash21(param_1);
            if (h < rain)
            {
                float2 param_2 = cell + float2(3.099999904632568359375);
                float cx = ((floor(x / 0.25) + 0.20000000298023223876953125) + (0.60000002384185791015625 * hash21(param_2))) * 0.25;
                float2 param_3 = cell + float2(7.69999980926513671875);
                float cy = (floor(y / 2.5) + (hash21(param_3) * 0.5)) * 2.5;
                float across = abs(x - cx) / (0.0040000001899898052215576171875 + (0.00200000009499490261077880859375 * radius));
                float along = (y - cy) / 0.550000011920928955078125;
                float a = (((1.0 - smoothstep(0.4000000059604644775390625, 1.0, across)) * step(0.0, along)) * step(along, 1.0)) * 0.4000000059604644775390625;
                sum += (((sky * 0.800000011920928955078125) + (sunlit * 0.5)) * (a * (1.0 - covered)));
                covered += (a * (1.0 - covered));
            }
        }
        if (snow > 0.0)
        {
            float fall_1 = 1.39999997615814208984375;
            float x_1 = u + ((p.y * dot(v_313.weatherData[2].xy, tangent)) / fall_1);
            float y_1 = p.y + (fall_1 * time);
            float2 cell_1 = (floor(float2(x_1, y_1) / float2(0.3499999940395355224609375)) + float2(seed)) + float2(41.0);
            float2 param_4 = cell_1;
            if (hash21(param_4) < snow)
            {
                float2 param_5 = cell_1 + float2(1.2999999523162841796875);
                float2 param_6 = cell_1 + float2(9.1000003814697265625);
                float2 center = ((floor(float2(x_1, y_1) / float2(0.3499999940395355224609375)) + float2(0.20000000298023223876953125)) + (float2(hash21(param_5), hash21(param_6)) * 0.60000002384185791015625)) * 0.3499999940395355224609375;
                float2 param_7 = cell_1 + float2(4.400000095367431640625);
                center.x += (0.0599999986588954925537109375 * sin((time * 1.7000000476837158203125) + (6.280000209808349609375 * hash21(param_7))));
                float r = length(float2(x_1, y_1) - center) / (0.01200000010430812835693359375 + (0.0040000001899898052215576171875 * radius));
                float a_1 = (1.0 - smoothstep(0.5, 1.0, r)) * 0.85000002384185791015625;
                sum += ((sky + sunlit) * ((a_1 * (1.0 - covered)) * 0.89999997615814208984375));
                covered += (a_1 * (1.0 - covered));
            }
        }
    }
    return float4(sum, covered);
}

static inline __attribute__((always_inline))
float3 linearToSrgb(thread float3& c)
{
    c = fast::clamp(c, float3(0.0), float3(1.0));
    return select((pow(c, float3(0.4166666567325592041015625)) * 1.05499994754791259765625) - float3(0.054999999701976776123046875), c * 12.9200000762939453125, c <= float3(0.003130800090730190277099609375));
}

fragment main0_out main0(constant LocalLighting& v_313 [[buffer(0)]], constant Fog& v_823 [[buffer(1)]], texture2d<float> sceneDepth [[texture(0)]], texture2d<float> shadowMap [[texture(1)]], texture2d<float> localLightData [[texture(2)]], sampler sceneDepthSmplr [[sampler(0)]], sampler shadowMapSmplr [[sampler(1)]], sampler localLightDataSmplr [[sampler(2)]], float4 gl_FragCoord [[position]])
{
    main0_out out = {};
    int2 size = int2(sceneDepth.get_width(), sceneDepth.get_height());
    int2 texel = min(int2(gl_FragCoord.xy), (size - int2(1)));
    float2 ndc = ((gl_FragCoord.xy / float2(size)) * 2.0) - float2(1.0);
    ndc.y = -ndc.y;
    float d = sceneDepth.read(uint2(texel), 0).x;
    bool sky = d >= 1.0;
    float4 hit = v_823.fogMatrices[0] * float4(ndc, d, 1.0);
    float3 eye = v_823.fogData[0].xyz;
    float3 l = fast::normalize(v_823.fogData[1].xyz);
    float3 path = (hit.xyz / float3(hit.w)) - eye;
    float dist = length(path);
    bool _1334 = !(dist > 9.9999997473787516355514526367188e-06);
    bool _1342;
    if (!_1334)
    {
        _1342 = !(dist < 1000000015047466219876688855040.0);
    }
    else
    {
        _1342 = _1334;
    }
    if (_1342)
    {
        out.pixel = float4(0.0, 0.0, 0.0, 1.0);
        return out;
    }
    float3 ray = path / float3(dist);
    float time = v_823.fogData[0].w;
    float g = v_823.fogData[3].z;
    float limit = fast::min(dist, v_823.fogData[3].w);
    int steps = max(int(v_823.fogData[4].z), 1);
    float2 rows = gl_FragCoord.xy;
    rows.y = float(size.y) - rows.y;
    float dt = limit / float(steps);
    float2 param = rows;
    float offset = dither(param);
    float4 grid = v_313.localLights[1];
    int2 tile = int2(fast::clamp(floor(((ndc * 0.5) + float2(0.5)) * grid.xy), float2(0.0), fast::max(grid.xy - float2(1.0), float2(0.0))));
    int volumes = int(v_823.fogData[5].w);
    bool _1415 = v_823.fogData[6].y > 0.0;
    bool _1421;
    if (_1415)
    {
        _1421 = v_823.fogData[7].w > 0.0;
    }
    else
    {
        _1421 = _1415;
    }
    bool clouds = _1421;
    float param_1 = g;
    float param_2 = dot(ray, l);
    float sunPhase = (3.1415927410125732421875 * v_823.fogData[4].x) * phase(param_1, param_2);
    float haze = (0.01200000010430812835693359375 * v_313.weatherData[0].w) + (0.02999999932944774627685546875 * v_313.weatherData[2].z);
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
        float fog = v_823.fogData[2].w * exp((-v_823.fogData[3].y) * fast::max(p.y - v_823.fogData[3].x, 0.0));
        if (haze > 0.0)
        {
            float3 param_3 = p;
            fog += (haze * (1.0 - shelterCover(param_3, v_313)));
        }
        float extinction = fog;
        float3 albedo = v_823.fogData[2].xyz * fog;
        for (int v = 0; v < 8; v++)
        {
            if (v >= volumes)
            {
                break;
            }
            float4 sphere = v_823.fogData[8 + (3 * v)];
            float4 material = v_823.fogData[9 + (3 * v)];
            float3 local = p - sphere.xyz;
            float r2 = dot(local, local) / (sphere.w * sphere.w);
            bool _1551 = r2 >= 1.0;
            bool _1558;
            if (!_1551)
            {
                _1558 = material.w <= 0.0;
            }
            else
            {
                _1558 = _1551;
            }
            if (_1558)
            {
                continue;
            }
            float3 w = (local - (v_823.fogData[10 + (3 * v)].xyz * time)) * (3.0 / sphere.w);
            float2 param_4 = w.xz + float2(1.7000000476837158203125);
            float2 param_5 = (w.xy * 1.2999999523162841796875) + float2(4.099999904632568359375);
            float billow = 0.5 * (_noise2(param_4) + _noise2(param_5));
            float density = ((material.w * (1.0 - r2)) * (1.0 - r2)) * (0.300000011920928955078125 + (1.39999997615814208984375 * billow));
            extinction += density;
            albedo += (material.xyz * density);
        }
        if (extinction <= 1.0000000116860974230803549289703e-07)
        {
            continue;
        }
        float3 param_6 = p;
        float sun = sunShadow(param_6, v_313, v_823, shadowMap, shadowMapSmplr);
        if (clouds && (sun > 0.0))
        {
            float3 param_7 = p;
            float3 param_8 = l;
            float param_9 = time;
            float4 param_10 = v_823.fogData[6];
            float4 param_11 = v_823.fogData[7];
            sun *= cloudShadow(param_7, param_8, param_9, param_10, param_11);
        }
        float3 light = float3(sunPhase * sun) + v_823.fogData[5].xyz;
        if (v_823.fogData[4].y > 0.0)
        {
            float3 param_12 = p;
            float param_13 = t;
            int2 param_14 = tile;
            float3 param_15 = ray;
            float param_16 = g;
            light += (localScatter(param_12, param_13, param_14, param_15, param_16, v_313, localLightData, localLightDataSmplr) * v_823.fogData[4].y);
        }
        float fade = exp((-extinction) * dt);
        scattered += ((((albedo * transmittance) * light) * (1.0 - fade)) / float3(extinction));
        transmittance *= fade;
    }
    bool _1706 = sky && clouds;
    bool _1712;
    if (_1706)
    {
        _1712 = ray.y > 0.00999999977648258209228515625;
    }
    else
    {
        _1712 = _1706;
    }
    if (_1712)
    {
        float lo = (v_823.fogData[6].x - eye.y) / ray.y;
        float hi = ((v_823.fogData[6].x + v_823.fogData[6].y) - eye.y) / ray.y;
        float start = fast::max(fast::min(lo, hi), 0.0);
        float end = fast::min(fast::max(lo, hi), start + ((4.0 * v_823.fogData[6].y) / fast::max(ray.y, 0.20000000298023223876953125)));
        float horizon = smoothstep(0.00999999977648258209228515625, 0.119999997317790985107421875, ray.y);
        if ((end > start) && (horizon > 0.0))
        {
            int cloudSteps = max((steps / 2), 4);
            float ct = (end - start) / float(cloudSteps);
            float param_17 = 0.5;
            float param_18 = dot(ray, l);
            float cloudPhase = (3.1415927410125732421875 * v_823.fogData[4].x) * (0.119999997317790985107421875 + phase(param_17, param_18));
            float3 cloudLight = float3(0.0);
            float cloudTransmittance = 1.0;
            for (int k_1 = 0; k_1 < 128; k_1++)
            {
                if (k_1 >= cloudSteps)
                {
                    break;
                }
                float3 p_1 = eye + (ray * (start + ((float(k_1) + offset) * ct)));
                float h = (p_1.y - v_823.fogData[6].x) / v_823.fogData[6].y;
                float2 param_19 = p_1.xz;
                float param_20 = time;
                float4 param_21 = v_823.fogData[6];
                float4 param_22 = v_823.fogData[7];
                float cover = cloudCover(param_19, param_20, param_21, param_22);
                float param_23 = h;
                float density_1 = ((horizon * cover) * cloudProfile(param_23)) * v_823.fogData[6].w;
                if (density_1 <= 1.0000000116860974230803549289703e-07)
                {
                    continue;
                }
                float above = ((((cover * v_823.fogData[6].w) * v_823.fogData[6].y) * fast::max(1.0 - h, 0.0)) * 0.60000002384185791015625) / fast::max(l.y, 0.0500000007450580596923828125);
                float sunlit = fast::max(exp(-above), 0.300000011920928955078125 * exp((-0.25) * above)) * step(0.0, l.y);
                float3 light_1 = float3(cloudPhase * sunlit) + (v_823.fogData[5].xyz * 3.0);
                float s = exp((-density_1) * ct);
                cloudLight += ((light_1 * cloudTransmittance) * (1.0 - s));
                cloudTransmittance *= s;
            }
            scattered += (cloudLight * transmittance);
            transmittance *= cloudTransmittance;
        }
    }
    if ((v_313.weatherData[0].w + v_313.weatherData[2].z) > 0.0)
    {
        float reach = fast::min(dist, 3.0);
        float3 near = eye + (ray * reach);
        float3 sky_1 = (v_823.fogData[5].xyz * 3.1415927410125732421875) + (v_313.weatherData[3].xyz * v_313.weatherData[1].z);
        float3 param_24 = near;
        float3 sunlit_1 = float3((0.5 * sunShadow(param_24, v_313, v_823, shadowMap, shadowMapSmplr)) * fast::max(l.y, 0.0));
        if (clouds)
        {
            float3 param_25 = near;
            float3 param_26 = l;
            float param_27 = time;
            float4 param_28 = v_823.fogData[6];
            float4 param_29 = v_823.fogData[7];
            sunlit_1 *= cloudShadow(param_25, param_26, param_27, param_28, param_29);
        }
        if (v_823.fogData[4].y > 0.0)
        {
            float3 param_30 = near;
            float param_31 = reach;
            int2 param_32 = tile;
            float3 param_33 = ray;
            float param_34 = 0.0;
            sky_1 += (localScatter(param_30, param_31, param_32, param_33, param_34, v_313, localLightData, localLightDataSmplr) * (v_823.fogData[4].y * 4.0));
        }
        float3 param_35 = eye;
        float3 param_36 = ray;
        float param_37 = dist;
        float param_38 = time;
        float3 param_39 = sky_1;
        float3 param_40 = sunlit_1;
        float4 drops = precipitation(param_35, param_36, param_37, param_38, param_39, param_40, v_313);
        scattered = (scattered * (1.0 - drops.w)) + drops.xyz;
        transmittance *= (1.0 - drops.w);
    }
    float3 radiance = scattered * v_823.fogData[1].w;
    if (v_823.fogData[4].w > 0.5)
    {
        out.pixel = float4(fast::clamp(radiance, float3(0.0), float3(65504.0)), transmittance);
        return out;
    }
    float coverage = 1.0 - transmittance;
    float3 _2060;
    if (coverage > 9.9999997473787516355514526367188e-06)
    {
        float3 param_41 = radiance / float3(coverage);
        float3 _2068 = linearToSrgb(param_41);
        _2060 = _2068 * coverage;
    }
    else
    {
        _2060 = float3(0.0);
    }
    float3 display = _2060;
    out.pixel = float4(fast::max(display + float3(((offset - 0.5) / 255.0) * coverage), float3(0.0)), transmittance);
    return out;
}
