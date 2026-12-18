#version 450
#ifdef WEB
precision highp float;
precision highp int;
precision highp sampler2D;
#define SAMPLER(n)
#else
#define SAMPLER(n) layout(set=2, binding=n)
#endif

// Volumetric fog, smoke, light shafts and clouds. One full-screen triangle marches each view ray
// from the eye to the camera depth prepass, then blends over the world: dst * alpha + rgb.
SAMPLER(0) uniform sampler2D sceneDepth;
SAMPLER(1) uniform sampler2D shadowMap;
// RGBA32F light records, cluster ranges and light indices. See LocalLightBuffer.
SAMPLER(2) uniform sampler2D localLightData;
#ifdef WEB
uniform vec4 localLights[3];
uniform mat4 cascadeMatrices[4];
uniform vec4 cascadeSplits;
uniform vec4 cascadeTexels;
uniform vec4 cascadeDepths;
uniform vec4 cascadeView;
uniform mat4 fogMatrices[2];
uniform vec4 fogData[32];
#else
// The same block as lit.frag. Only its leading fields are read here.
layout(set=3, binding=0, std140) uniform LocalLighting {
    vec4 localLights[3];
    mat4 localMatrices[24];
    mat4 cascadeMatrices[4];
    mat4 cameraInverse;
    mat4 cameraViewProjection;
    vec4 cascadeSplits;
    vec4 cascadeTexels;
    vec4 cascadeDepths;
    vec4 cascadeView;
    vec4 cascadeSettings;
};
// Matches AtmosphereBuffer.
layout(set=3, binding=1, std140) uniform Fog {
    mat4 fogMatrices[2];
    vec4 fogData[32];
};
#endif
layout(location=0) out vec4 pixel;

// fogMatrices: inverse camera, single sun map. fogData: eye and time, sun and exposure,
// albedo and density, height, falloff, anisotropy and distance, sun scale, local scale,
// steps and linear output, ambient and volume count, cloud layer, cloud motion, then
// center and radius, albedo and density, drift for each volume.
#define EYE fogData[0]
#define SUN fogData[1]
#define FOG_COLOR fogData[2]
#define FOG_SHAPE fogData[3]
#define FOG_LIGHT fogData[4]
#define AMBIENT fogData[5]
#define CLOUD_LAYER fogData[6]
#define CLOUD_MOTION fogData[7]
const float pi = 3.141592653589793;

float hash21(vec2 p) {
    vec3 a = fract(vec3(p.xyx) * vec3(.1031,.1030,.0973));
    a += dot(a, a.yzx + 33.33);
    return fract((a.x + a.y) * a.z);
}
float noise2(vec2 p) {
    vec2 q = floor(p), f = fract(p);
    f = f*f*(3.-2.*f);
    return mix(mix(hash21(q),hash21(q+vec2(1,0)),f.x),
               mix(hash21(q+vec2(0,1)),hash21(q+vec2(1,1)),f.x),f.y);
}

// Shared with lit.frag: cloud cover over the ground plane and the sun's transmittance through it.
float cloudCover(vec2 xz, float time, vec4 layer, vec4 motion) {
    vec2 p = (xz - motion.xy * time) / motion.z;
    float n = .5 * noise2(p) + .3 * noise2(p * 2.03 + 7.1) + .2 * noise2(p * 4.11 + 2.3);
    return smoothstep(1. - layer.z - .12, 1. - layer.z + .12, n);
}
float cloudProfile(float h) { return smoothstep(0., .25, h) * smoothstep(1., .55, h); }
float cloudShadow(vec3 p, vec3 l, float time, vec4 layer, vec4 motion) {
    if (layer.y <= 0. || motion.w <= 0. || l.y <= .01) return 1.;
    float t = (layer.x + .5 * layer.y - p.y) / l.y;
    if (t <= 0.) return 1.;
    float depth = cloudCover(p.xz + l.xz * t, time, layer, motion) * layer.w * layer.y * .6 / l.y;
    return mix(1., exp(-depth), motion.w);
}

float phase(float g, float c) {
    float d = 1. + g * g - 2. * g * c;
    return (1. - g * g) / (4. * pi * d * sqrt(d));
}

// Screen-locked interleaved gradient noise. A still camera sees the same sample offsets every
// frame, so the march never flickers, and neighbors cover the gaps between steps.
float dither(vec2 p) { return fract(52.9829189 * fract(dot(p, vec2(.06711056, .00583715)))); }

float sunShadow(vec3 p) {
    int count = int(cascadeView.w);
    if (count == 0) {
        vec4 c = fogMatrices[1] * vec4(p, 1.);
        vec3 q = c.xyz / c.w;
        vec2 uv = q.xy * .5 + .5;
#ifndef WEB
        uv.y = 1. - uv.y;
#endif
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || q.z > 1.) return 1.;
        return step(q.z - .0015, textureLod(shadowMap, uv, 0.).r);
    }
    float depth = dot(p - EYE.xyz, cascadeView.xyz);
    for (int i = 0; i < 4; i++) {
        if (i >= count) break;
        if (depth > cascadeSplits[i]) continue;
        vec4 c = cascadeMatrices[i] * vec4(p, 1.);
        vec2 uv = c.xy * .5 + .5;
#ifndef WEB
        uv.y = 1. - uv.y;
#endif
        if (any(lessThan(uv, vec2(0.))) || any(greaterThan(uv, vec2(1.))) || c.z > 1.) return 1.;
        float z = c.z - 1.5 * cascadeTexels[i] / cascadeDepths[i];
        return step(z, textureLod(shadowMap, vec2((float(i) + uv.x) / float(count), uv.y), 0.).r);
    }
    return 1.;
}

vec4 lightTexel(int index) {
    return texelFetch(localLightData, ivec2(index & 255, index >> 8), 0);
}

// Unshadowed local lights listed for this pixel's tile and the sample's distance slice.
vec3 localScatter(vec3 p, float range, ivec2 tile, vec3 ray, float g) {
    if (localLights[0].x < .5) return vec3(0.);
    vec4 grid = localLights[1], slices = localLights[2];
    int slice = range <= slices.x ? 0 : int(floor(log(range / slices.x) * slices.y));
    if (slice >= int(grid.z)) return vec3(0.);
    int cluster = (slice * int(grid.y) + tile.y) * int(grid.x) + tile.x;
    vec4 ranges = lightTexel(int(grid.w) + cluster / 2);
    vec2 entry = (cluster & 1) == 0 ? ranges.xy : ranges.zw;
    int first = int(entry.x), count = int(entry.y);
    vec3 sum = vec3(0.);
    for (int k = 0; k < count; k++) {
        int item = first + k;
        int i = int(lightTexel(int(slices.z) + item / 4)[item & 3]);
        vec4 source = lightTexel(4 * i);
        vec4 intensity = lightTexel(4 * i + 1);
        vec3 delta = source.xyz - p;
        float d2 = dot(delta, delta), r2 = source.w * source.w;
        if (d2 <= 1e-20 || d2 >= r2) continue;
        vec3 toward = delta * inversesqrt(d2);
        float ratio = d2 / r2;
        float cutoff = max(0., 1. - ratio * ratio);
        float attenuation = cutoff * cutoff / max(d2, .01);
        if (intensity.w > .5) {
            vec4 cone = lightTexel(4 * i + 2);
            float outer = lightTexel(4 * i + 3).x;
            float angle = dot(cone.xyz, -toward);
            if (angle <= cone.w) continue;
            if (outer > cone.w) attenuation *= smoothstep(cone.w, outer, angle);
        }
        sum += intensity.rgb * attenuation * phase(g, dot(ray, toward));
    }
    return sum;
}

vec3 linearToSrgb(vec3 c) {
    c = clamp(c, 0., 1.);
    return mix(1.055 * pow(c, vec3(1. / 2.4)) - .055, 12.92 * c, lessThanEqual(c, vec3(.0031308)));
}

void main() {
    ivec2 size = textureSize(sceneDepth, 0);
    ivec2 texel = min(ivec2(gl_FragCoord.xy), size - 1);
    vec2 ndc = (gl_FragCoord.xy / vec2(size)) * 2. - 1.;
#ifndef WEB
    ndc.y = -ndc.y;
#endif
    float d = texelFetch(sceneDepth, texel, 0).r;
    bool sky = d >= 1.;
    vec4 hit = fogMatrices[0] * vec4(ndc, d, 1.);
    vec3 eye = EYE.xyz, l = normalize(SUN.xyz);
    vec3 path = hit.xyz / hit.w - eye;
    float dist = length(path);
    if (!(dist > 1e-5) || !(dist < 1e30)) {
        pixel = vec4(0., 0., 0., 1.);
        return;
    }
    vec3 ray = path / dist;
    float time = EYE.w, g = FOG_SHAPE.z;
    float limit = min(dist, FOG_SHAPE.w);
    int steps = max(int(FOG_LIGHT.z), 1);
    // Count rows from the bottom on both hosts so SDL and WebGL march the same offsets.
    vec2 rows = gl_FragCoord.xy;
#ifndef WEB
    rows.y = float(size.y) - rows.y;
#endif
    float dt = limit / float(steps), offset = dither(rows);
    vec4 grid = localLights[1];
    ivec2 tile = ivec2(clamp(floor((.5 * ndc + .5) * grid.xy), vec2(0.), max(grid.xy - 1., vec2(0.))));
    int volumes = int(AMBIENT.w);
    bool clouds = CLOUD_LAYER.y > 0. && CLOUD_MOTION.w > 0.;
    float sunPhase = pi * FOG_LIGHT.x * phase(g, dot(ray, l));
    vec3 scattered = vec3(0.);
    float transmittance = 1.;
    for (int k = 0; k < 256; k++) {
        if (k >= steps) break;
        float t = (float(k) + offset) * dt;
        vec3 p = eye + ray * t;
        float fog = FOG_COLOR.w * exp(-FOG_SHAPE.y * max(p.y - FOG_SHAPE.x, 0.));
        float extinction = fog;
        vec3 albedo = FOG_COLOR.rgb * fog;
        for (int v = 0; v < 8; v++) {
            if (v >= volumes) break;
            vec4 sphere = fogData[8 + 3 * v], material = fogData[9 + 3 * v];
            vec3 local = p - sphere.xyz;
            float r2 = dot(local, local) / (sphere.w * sphere.w);
            if (r2 >= 1. || material.w <= 0.) continue;
            // Two crossed noise planes give billows that drift with the volume's wind.
            vec3 w = (local - fogData[10 + 3 * v].xyz * time) * (3. / sphere.w);
            float billow = .5 * (noise2(w.xz + 1.7) + noise2(w.xy * 1.3 + 4.1));
            float density = material.w * (1. - r2) * (1. - r2) * (.3 + 1.4 * billow);
            extinction += density;
            albedo += material.rgb * density;
        }
        if (extinction <= 1e-7) continue;
        float sun = sunShadow(p);
        if (clouds && sun > 0.) sun *= cloudShadow(p, l, time, CLOUD_LAYER, CLOUD_MOTION);
        vec3 light = vec3(sunPhase * sun) + AMBIENT.rgb;
        if (FOG_LIGHT.y > 0.) light += FOG_LIGHT.y * localScatter(p, t, tile, ray, g);
        float fade = exp(-extinction * dt);
        // Integrate constant in-scattering over the step against its own extinction.
        scattered += transmittance * albedo * light * (1. - fade) / extinction;
        transmittance *= fade;
    }
    if (sky && clouds && ray.y > .01) {
        // March the cloud slab behind the fog, fading toward the horizon.
        float lo = (CLOUD_LAYER.x - eye.y) / ray.y, hi = (CLOUD_LAYER.x + CLOUD_LAYER.y - eye.y) / ray.y;
        float start = max(min(lo, hi), 0.), end = min(max(lo, hi), start + 4. * CLOUD_LAYER.y / max(ray.y, .2));
        float horizon = smoothstep(.01, .12, ray.y);
        if (end > start && horizon > 0.) {
            int cloudSteps = max(steps / 2, 4);
            float ct = (end - start) / float(cloudSteps);
            float cloudPhase = pi * FOG_LIGHT.x * (.12 + phase(.5, dot(ray, l)));
            vec3 cloudLight = vec3(0.);
            float cloudTransmittance = 1.;
            for (int k = 0; k < 128; k++) {
                if (k >= cloudSteps) break;
                vec3 p = eye + ray * (start + (float(k) + offset) * ct);
                float h = (p.y - CLOUD_LAYER.x) / CLOUD_LAYER.y;
                float cover = cloudCover(p.xz, time, CLOUD_LAYER, CLOUD_MOTION);
                float density = horizon * cover * cloudProfile(h) * CLOUD_LAYER.w;
                if (density <= 1e-7) continue;
                // Sunlight crosses the rest of the slab above this sample. Keep some light to
                // stand in for multiple scattering inside thick clouds.
                float above = cover * CLOUD_LAYER.w * CLOUD_LAYER.y * max(1. - h, 0.) * .6 / max(l.y, .05);
                float sunlit = max(exp(-above), .3 * exp(-.25 * above)) * step(0., l.y);
                vec3 light = vec3(cloudPhase * sunlit) + 3. * AMBIENT.rgb;
                float s = exp(-density * ct);
                cloudLight += cloudTransmittance * light * (1. - s);
                cloudTransmittance *= s;
            }
            scattered += transmittance * cloudLight;
            transmittance *= cloudTransmittance;
        }
    }
    vec3 radiance = scattered * SUN.w;
    if (FOG_LIGHT.w > .5) {
        pixel = vec4(clamp(radiance, 0., 65504.), transmittance);
        return;
    }
    // Display-encoded worlds blend fog as a display color with coverage 1 - transmittance,
    // like the legacy haze, so a fogged pixel keeps its brightness ordering.
    // Half a code value of the same dither breaks up 8-bit bands in smooth fog gradients.
    float coverage = 1. - transmittance;
    vec3 display = coverage > 1e-5 ? linearToSrgb(radiance / coverage) * coverage : vec3(0.);
    pixel = vec4(max(display + (offset - .5) / 255. * coverage, 0.), transmittance);
}
