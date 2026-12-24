// Particles of Mantis.Rendering.ParticleEmitter, simulated in closed form at the scene seconds.
// ParticleEmitter.Sample evaluates the same model on the CPU. See docs/particles.md.
//
// Columns of i.transform, written once when a particle spawns:
//   0: spawn position, spawn seconds
//   1: launch velocity, lifetime in seconds
//   2: constant acceleration (gravity plus drag times wind), age at the first contact
//   3: velocity after the contact, end color packed as three squared bytes
// i.instance: start color and size.
// drift: drag per second, opacity exponent (negative in a PuffField, whose puffs never bounce and keep their cover,
// width and height in column 3, and in i.instance.w how thick they are as seen from the eye), stretch seconds and lighting (0 glows, 1 is lit). Puffs and haze
// (puff.glsl, haze.glsl) read noise cells across a puff in place of the lighting.
// ground: unit normal and offset of the collision plane, zero without a collision.
// grow, wane: size and opacity multipliers at ages 0, 1/3, 2/3 and 1 of the lifetime.

float particleCurve(vec4 keys, float t) {
    float x = clamp(t, 0., 1.) * 3.;
    float segment = min(floor(x), 2.);
    float a = segment < .5 ? keys.x : segment < 1.5 ? keys.y : keys.z;
    float b = segment < .5 ? keys.y : segment < 1.5 ? keys.z : keys.w;
    return mix(a, b, x - segment);
}

// Distance factors of linear drag after t seconds: E = (1 - exp(-k t)) / k and F = (t - E) / k.
// Velocity v0 and acceleration a move a particle by v0 E + a F. Without drag E = t and F = t^2 / 2.
vec2 particleDrag(float k, float t) {
    float kt = k * t;
    if (kt < .01) return vec2(t * (1. - kt * (.5 - kt * (1. / 6. - kt / 24.))),
                              t * t * (.5 - kt * (1. / 6. - kt * (1. / 24. - kt / 120.))));
    float e = (1. - exp(-kt)) / k;
    return vec2(e, (t - e) / k);
}

void vertex(inout Vertex v, VertexInput i) {
    mat4 s = i.transform;
    float life = s[1].w, age = i.time - s[0].w;
    if (!(age >= 0. && age < life)) {
        // Not yet spawned or already dead: collapse to a point that covers no pixels.
        v.position = s[0].xyz;
        v.color = vec4(0.);
        return;
    }
    float k = drift.x, contact = s[2].w;
    vec3 accel = s[2].xyz, p, velocity;
    if (age < contact) {
        vec2 d = particleDrag(k, age);
        p = s[0].xyz + s[1].xyz * d.x + accel * d.y;
        velocity = s[1].xyz * exp(-k * age) + accel * d.x;
    } else {
        vec2 c = particleDrag(k, contact);
        float after = age - contact;
        vec2 d = particleDrag(k, after);
        p = s[0].xyz + s[1].xyz * c.x + accel * c.y + s[3].xyz * d.x + accel * d.y;
        velocity = s[3].xyz * exp(-k * after) + accel * d.x;
        // After the bounce the plane holds the particle up: it slides along it.
        float below = dot(ground.xyz, p) - ground.w;
        if (below < 0.) {
            p -= ground.xyz * below;
            velocity -= ground.xyz * min(dot(ground.xyz, velocity), 0.);
        }
    }
    float t = age / life;
    float size = i.instance.w * particleCurve(grow, t);
    float opacity = clamp(particleCurve(wane, t), 0., 1.);
    // A thinned emitter keeps its coverage: 1 - (1 - opacity)^(1 / detail).
    opacity = 1. - pow(1. - opacity, drift.y);
    uint packed = uint(s[3].w);
    vec3 end = vec3(uvec3(packed, packed >> 8u, packed >> 16u) & uvec3(255u)) / 255.;
    vec3 color = mix(i.instance.rgb, end * end * 16., t);
#ifdef MATERIAL_PUFF
    // PuffField gives each puff its own cover and one color.
    if (drift.y < 0.) {
        opacity = s[3].x;
        color = i.instance.rgb;
    }
#endif

    // Face the eye. Stretched particles lengthen along their motion as seen from it.
    vec3 forward = p - i.eye;
    float range = length(forward);
    forward = range > 1e-6 ? forward / range : vec3(0., 0., -1.);
    vec3 right = cross(abs(forward.y) < .999 ? vec3(0., 1., 0.) : vec3(0., 0., 1.), forward);
    right = normalize(right);
    vec3 up = cross(forward, right);
    vec3 across = velocity - dot(velocity, forward) * forward;
    float speed = length(across);
    if (drift.z > 0. && speed > 1e-4) {
        up = across / speed;
        right = cross(up, forward);
    }
    float stretch = drift.z > 0. ? min(size * 4., speed * drift.z) : 0.;
#ifdef MATERIAL_PUFF
    // A puff is a ball. Draw it where its front is, at the same size on screen, so a wall that passes through the
    // ball hides only what lies behind the wall. Fade it before the eye enters it.
    float pull = min(size * .5, range * .5), shrink = range > 1e-6 ? (range - pull) / range : 1.;
    p -= forward * pull;
    size *= shrink;
    stretch *= shrink;
    opacity *= smoothstep(.3, 1., range / max(size, 1e-6));
    float wide = size, tall = size + stretch;
    if (drift.y < 0. && s[3].y != s[3].z) {
        // Wider or higher than a ball, around a vertical axis. The more it is seen from above, the rounder it looks.
        wide = s[3].y * shrink;
        tall = length(vec2(s[3].z * length(forward.xz), s[3].y * forward.y)) * shrink;
    }
    v.position = p + right * (i.local.x * wide) + up * (i.local.y * tall);
#else
    v.position = p + right * (i.local.x * size) + up * (i.local.y * (size + stretch));
#endif
    // A rounded normal, so lit particles shade like small puffs.
    v.normal = normalize(right * i.local.x + up * i.local.y - forward * .6);
    v.color = vec4(color * opacity, opacity);
}
