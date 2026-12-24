// Everything that people made, and the stones. A scan gives the grain, the vertex color the paint. Dust and snow gather on the truck.
// look: size of the scan in meters, its strength, roughness, metal. wear: relief, dirt, 1 for the light of a lamp, how see-through.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, own = i.color.rgb;
    vec2 uv = i.uv / look.x;
    vec4 scan = texture(grain, uv);
    vec3 paint = pow(own, vec3(1.)) * mix(vec3(1.), scan.rgb * 2., look.y);
    float away = distance(p, cameraPosition());
    float dull = noise2(i.uv * 3.1 + own.rg * 40.) * .6 + noise2(i.uv * 13. + 5.) * .4;
    paint *= mix(.86, 1.08, dull);
    s.roughness = look.z + (dull - .5) * .16;
    s.metallic = look.w;

    vec3 n = i.normal;
    vec3 a = dFdx(p), b = dFdy(p), u = cross(b, n), v = cross(n, a);
    float area = dot(a, u), relief = scan.a * wear.x * (1. - smoothstep(6., 22., away));
    n = normalize(abs(area) * n - clamp(sign(area) * (dFdx(relief) * u + dFdy(relief) * v), -.7 * abs(area), .7 * abs(area)));

    if (wear.y > 0.) {
        // How far above the axles, in the frame of the truck. Dirt climbs from below and settles on what looks up.
        float height = dot(p, plumb.xyz) - plumb.w, up = dot(i.normal, plumb.xyz);
        float cloud = noise2(i.uv * 2.3 + 3.) * .5 + noise2(i.uv * 7.7) * .3 + noise2(i.uv * 29.) * .2;
        float low = 1. - smoothstep(-.1, 1.15, height), lying = smoothstep(.35, .95, up);
        float dust = clamp(soil.x * smoothstep(.95, .15, cloud - low * .62 - lying * .55) * wear.y, 0., 1.);
        float mud = soil.y * smoothstep(.62, .74, cloud * .55 + low * .62 - .10) * step(.01, soil.y) * min(1., wear.y * 1.3);
        float rime = clamp(soil.z * smoothstep(.80, .35, cloud - low * .42 - lying * .60) * wear.y, 0., 1.);
        vec3 sandy = vec3(.50, .34, .195) * mix(.85, 1.1, dull);
        paint = mix(paint, sandy, dust * .72);
        s.roughness = mix(s.roughness, .95, dust);
        s.metallic *= 1. - dust;
        paint = mix(paint, vec3(.16, .115, .078) * mix(.7, 1.2, dull), mud * .92);
        s.roughness = mix(s.roughness, .62, mud);
        s.metallic *= 1. - mud;
        paint = mix(paint, vec3(.80, .84, .90), rime * .9);
        s.roughness = mix(s.roughness, .8, rime);
        s.metallic *= 1. - rime;
    }
    s.baseColor = paint;
    s.normal = n;
    s.alpha = 1.;
    s.emissive = own * i.instance.rgb * wear.z;
    if (wear.z > 0.) s.baseColor = own * .6;
    if (wear.w > 0.) {
        // Panes: dark from the side, a mirror at a flat angle, dusty at the rim.
        float flat_ = 1. - clamp(abs(dot(i.normal, i.view)), 0., 1.);
        s.baseColor = mix(vec3(.02, .028, .03), vec3(.42, .32, .22), .22 * soil.x * smoothstep(.35, .7, dull));
        s.alpha = mix(wear.w, 1., pow(flat_, 3.)) ;
        s.roughness = mix(.05, .3, soil.x * smoothstep(.4, .8, dull));
        s.metallic = 0.;
    }
}
