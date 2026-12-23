// The storm overhead: photographed clouds, turned around the funnel by the parent storm's rotation.
// The picture lies on a flat cloud base, so its clouds pass overhead with the right perspective.
vec3 photo(vec2 p, float h) {
    vec3 d = normalize(vec3(p.x, h, p.y));
    vec2 uv = vec2(atan(d.x, -d.z) / 6.2831853 + .5, acos(clamp(d.y, 0., 1.)) / 1.5707963);
    uv.y = clamp(uv.y, .004, .955);
    // An explicit level hides the seam of the angle.
    return textureLod(photograph, uv, 0.).rgb * 6.;
}

vec3 turned(vec2 p, vec2 axis, float h, float seconds) {
    vec2 q = p - axis;
    float r = length(q), a = -seconds * 9. / (90. + r) * exp(-r / 5200.);
    float s = sin(a), c = cos(a);
    return photo(axis + mat2(c, s, -s, c) * q, h);
}

void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition());
    float up = max(d.y, 0.), h = storm.w;
    // Bend the base down toward the horizon so that far clouds keep their size.
    vec2 p = d.xz * h / (up + .055);
    vec2 axis = vortex.xy - cameraPosition().xz;
    float phase = i.time / 26.;
    float a = fract(phase), b = fract(phase + .5);
    vec3 c = mix(turned(p, axis, h, (b - .5) * 26. + 40.), turned(p, axis, h, (a - .5) * 26. + 40.), 1. - abs(2. * a - 1.));
    float grey = dot(c, vec3(.2126, .7152, .0722));
    // Deepen the photo: hail green-blue in the shadows, and more relief in the clouds.
    float relief = pow(max(grey, .01) / 1.35, 1.75);
    vec3 col = mix(vec3(.62, .80, .92), vec3(1.02, 1.0, .96), clamp(relief, 0., 1.)) * relief;
    // A low bright gap under the anvil, on the sun's side.
    vec2 side = normalize(d.xz + 1e-5), glow = normalize(sunward.xz);
    float facing = .5 + .5 * dot(side, glow);
    float low = exp(-up * 5.2);
    col *= mix(.36, 1.45, low * (.35 + .65 * facing));
    col += vec3(.62, .60, .52) * low * low * pow(facing, 3.) * .55 * clamp(relief + .25, 0., 1.4);
    // The wall cloud turns above the funnel and shuts out the light.
    float r = length(p - axis);
    col *= mix(.34, 1., smoothstep(.6, 3.4, r / (storm.y * 3.2)));
    // Lightning lights the cloud base from inside.
    vec2 strike = bolt.xy - cameraPosition().xz;
    col += vec3(.62, .74, 1.) * bolt.w * exp(-length(p - strike) / 900.) * (.35 + relief) * 1.6;
    vec3 far = mix(hazecolor.rgb * .8, hazecolor.rgb * 1.2, facing);
    col = mix(col, far, exp(-up * 26.) * .85);
    u.color = col * sunward.w;
    u.alpha = 1.;
}
