// Clouds with a shape. Follows fog.frag and clouds.frag, which declare the noise, the camera and the settings: the
// same density fills the sky, dims the light inside a cloud and draws the map of shadows on the ground.

// Extinction at a point, and the optical depth of the cloud above it, roughly. A detail of 2 has the small heads
// and wisps, 1 only their average, for light rays and shadows, and 0 the space that they can reach.
vec2 cloudDensity(vec3 p, int detail) {
    float h = (p.y - CLOUD_LAYER.x) / CLOUD_LAYER.y;
    if (h <= 0. || h >= 1.) return vec2(0.);
    vec3 q = vec3(p.x - CLOUD_MOTION.x, p.y - CLOUD_LAYER.x, p.z - CLOUD_MOTION.y) / CLOUD_MOTION.z;
    // Where clouds stand. Two turned copies of the noise repeat at different places, so the sky does not.
    float field = .62 * textureLod(cloudNoise, vec3(q.xz * .23, .13), 0.).a
        + .38 * textureLod(cloudNoise, vec3(mat2(.8, .6, -.6, .8) * q.xz * .57, .71), 0.).a;
    float place = clamp((field - CLOUD_FIELD.x) * CLOUD_FIELD.y, 0., 1.);
    if (place <= 0.) return vec2(0.);
    // The middle of a cloud rises highest. A storm reaches the top of the layer and spreads out below it.
    float top = .25 + place * mix(.25, .75, CLOUD_SHAPE.x), y = h / top;
    if (y >= 1.) return vec2(0.);
    float spread = smoothstep(.55, 1., CLOUD_SHAPE.x) * smoothstep(.6, .85, h);
    // The base of a storm hangs in soft folds instead of ending flat.
    float fold = h - .1 * CLOUD_SHAPE.x * CLOUD_SHAPE.x * textureLod(cloudNoise, vec3(q.xz * .9, .37), 0.).r;
    float body = mix(sqrt(place), 1., spread * place) * (1. - y * y) * smoothstep(0., .05 + .12 * CLOUD_SHAPE.x * CLOUD_SHAPE.x, fold);
    if (body <= .05) return vec2(0.);
    // Clouds boil slowly as they travel. Round heads of three sizes shape them, fewer near the flat base.
    q.y -= .1 * CLOUD_SHAPE.y;
    float left = body - .7 * (1. - textureLod(cloudNoise, q * .62, 0.).r);
    if (left <= 0.) return vec2(0.);
    if (detail > 0) left -= .3 * (detail > 1 ? 1. - textureLod(cloudNoise, q * vec3(2.3, 2.7, 2.3), 0.).g : .45);
    float density = CLOUD_LAYER.w * clamp(7. * left, 0., 1.) * mix(.6 - .35 * CLOUD_SHAPE.x, 1., smoothstep(0., .3, h));
    return vec2(max(density, 0.), CLOUD_LAYER.w * CLOUD_LAYER.y * (top - h) * place);
}

// The part of a view ray inside the layer. The end does not lie behind the start for a miss.
vec2 cloudSpan(vec3 eye, vec3 ray) {
    float low = CLOUD_LAYER.x - eye.y, high = low + CLOUD_LAYER.y;
    if (abs(ray.y) < 1e-5) return low < 0. && high > 0. ? vec2(0., CLOUD_SHAPE.z) : vec2(0.);
    float a = low / ray.y, b = high / ray.y;
    return vec2(max(min(a, b), 0.), min(max(a, b), CLOUD_SHAPE.z));
}

float cloudPhase(float g, float c) {
    float d = 1. + g * g - 2. * g * c;
    return (1. - g * g) / (4. * 3.14159265 * d * sqrt(d));
}

// Light that the clouds between two distances send to the eye, and the share of the light behind them that passes.
vec4 marchClouds(vec3 eye, vec3 ray, vec2 span, float offset) {
    vec3 l = dot(SUN.xyz, SUN.xyz) > 1e-12 ? normalize(SUN.xyz) : vec3(0.);
    float facing = dot(ray, l);
    vec3 sun = l.y > 0. ? 3.14159265 * FOG_LIGHT.x * SUN_LIGHT * smoothstep(0., .02, l.y) : vec3(0.);
    // Steps grow with the distance, as detail shrinks on screen, and are even where the whole layer is far away. Each is a
    // share of the distance from a point behind the start.
    // A way through little cloud needs fewer: a quarter of a step is the shortest, and it dims what lies behind it by a
    // twentieth at most and is small beside the heads of a cloud.
    float reach = span.y - span.x, least = min(.2 / max(CLOUD_LAYER.w, 1e-6), .012 * CLOUD_MOTION.z);
    float steps = clamp(reach / max(least, 1e-6), 6., floor(24. + 2. * FOG_LIGHT.z));
    float ratio = clamp(span.y / max(span.x, .02 * span.y), 1.01, 50.);
    float behind = span.x - reach / (ratio - 1.), grow = pow(ratio, 1. / steps) - 1.;
    float t = span.x + offset * (span.x - behind) * grow;
    // Long steps look for clouds. Inside one they are four times shorter, from the last long step in clear air on.
    int inside = 0;
    vec3 light = vec3(0.);
    float clear = 1., far = 0.;
    // Light that has been scattered several times goes deeper and further to the side. Three rounds stand for all.
    vec3 round = vec3(.68 * cloudPhase(.78, facing) + .32 * cloudPhase(-.25, facing),
        .68 * cloudPhase(.4, facing) + .32 * cloudPhase(-.12, facing), 1. / (4. * 3.14159265));
    for (int k = 0; k < 640; k++) {
        if (t >= span.y || clear < .01) break;
        float dt = (t - behind) * grow;
        vec3 p = eye + ray * t;
        if (inside == 0) {
            if (cloudDensity(p, 0).x <= 0.) t += dt;
            else {
                inside = 8;
                t = max(t - .75 * dt, span.x + offset * .25 * dt);
            }
            continue;
        }
        dt = min(.25 * dt, span.y - t);
        t += .25 * (t - behind) * grow;
        vec2 here = cloudDensity(p, 2);
        float density = here.x;
        inside = density > 0. ? 8 : inside - 1;
        if (density <= 0.) continue;
        // The cloud between this point and the sun, with longer steps further away.
        float depth = 0., at = 0., stride = .035 * CLOUD_LAYER.y;
        if (sun.r + sun.g + sun.b > 0.) {
            // Fixed detail lets the compiler drop the fine noise from the four
            // distant samples. Keep the additions in distance order.
#define LIGHT_TAP(D) { \
                depth += cloudDensity(p + l * (at + .5 * stride), D).x * stride; \
                at += stride; stride *= 1.75; \
            }
            LIGHT_TAP(2) LIGHT_TAP(2)
            LIGHT_TAP(1) LIGHT_TAP(1) LIGHT_TAP(1) LIGHT_TAP(1)
#undef LIGHT_TAP
        }
        vec3 beam = exp(-depth * vec3(1., .3, .08)) * vec3(.8, .75, .55);
        vec3 lit = sun * dot(beam, round);
        // What passes a thick cloud from the sky falls with its depth, not exponentially. The ground lights the base.
        lit += (AMBIENT.rgb + CLOUD_FLASH.rgb) * (.3 + 1.2 / (1. + .11 * here.y));
        float pass = exp(-density * dt), share = clear * (1. - pass);
        light += share * lit;
        far += share * distance(p, eye);
        clear *= pass;
    }
    float cover = 1. - clear;
    if (cover < 1e-4) return vec4(0., 0., 0., 1.);
    // The air between hides distant clouds. What it shows instead is the sky behind them.
    float away = far / cover / CLOUD_SHAPE.z, seen = exp(-6. * away * away) * (1. - smoothstep(.75, 1., away));
    return vec4(light * seen, 1. - cover * seen);
}
