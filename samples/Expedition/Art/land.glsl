// The measured mountains. Vertex colors carry how much snow lies on a place, how open it is and how high the ridge towards the
// sunrise stands over it. Scanned rock at two sizes breaks up what the survey is too coarse to see.
vec4 wall(vec3 p, vec3 w) { return texture(strata, p.zy) * w.x + texture(strata, p.xz) * w.y + texture(strata, p.xy) * w.z; }

void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position;
    float away = distance(p, cameraPosition());
    vec3 w = i.normal * i.normal;
    w /= w.x + w.y + w.z;
    vec3 q = vec3(p.x, -p.y, p.z);
    vec4 large = wall(q / 330., w), small = wall(q / 74. + .37, w);
    float high = large.a * .62 + small.a * .38;
    vec3 px = dFdx(p), py = dFdy(p), rx = cross(py, i.normal), ry = cross(i.normal, px);
    float area = dot(px, rx), relief = large.a * 34. + small.a * 9.;
    vec3 n = normalize(abs(area) * i.normal - clamp(sign(area) * (dFdx(relief) * rx + dFdy(relief) * ry), -.9 * abs(area), .9 * abs(area)));

    float broad = noise2(p.xz * .0031 + p.y * .002);
    vec3 stone = mix(large.rgb, small.rgb, .45) * mix(vec3(.50, .52, .58), vec3(.86, .78, .68), broad);
    // Snow fills what lies deep and slides off what stands out.
    float cover = smoothstep(.42, .60, i.color.r + (.52 - high) * .85 + (noise2(p.xz * .021) - .5) * .18);
    float dust = smoothstep(.35, .9, n.y + (.5 - small.a) * .5) * .35 * smoothstep(100., 700., p.y);
    vec3 snow = vec3(.76, .81, .89) * mix(.90, 1.03, small.a);
    s.baseColor = mix(stone, snow, max(cover, dust));
    n = normalize(mix(n, i.normal, cover * .72));
    // Before the sun clears the ridge in front of it, a slope only sees the sky.
    float rise = sunward.y / max(length(sunward.xz), .01), ridge = i.color.b - .25;
    float lit = smoothstep(-.018, .022, rise - ridge);
    n = normalize(n - sunward.xyz * max(dot(n, sunward.xyz) + .02, 0.) * (1. - lit));
    s.normal = n;
    s.occlusion = i.color.g * mix(mix(.55, 1., high), 1., cover * .8);
    s.roughness = .9;
    s.metallic = 0.;
}
