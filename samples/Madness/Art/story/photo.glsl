// A photograph of 1931 on paper with a white border: plates that see blue as white and red as black, a lens that is soft at the corners, grain, dust and scratches.
// tone.x is how much the hand shook, tone.y a number of its own, tone.z the frost on it.
float hash2(vec2 p) { return fract(sin(dot(mod(p, 289.), vec2(12.9898, 78.233))) * 43758.5453); }
float light(vec2 p) { return dot(texture(plate, clamp(p, .004, .996)).rgb, vec3(.10, .48, .42)); }
void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv, cm = uv * vec2(7., 4.83); float seed = tone.y, edge = min(min(cm.x, 7. - cm.x), min(cm.y, 4.83 - cm.y));
    vec3 paper = mix(vec3(.66, .59, .45), vec3(.76, .71, .59), noise2(cm * 1.3 + seed)) * (.95 + .08 * noise2(cm * 40.)); paper *= mix(vec3(.74, .62, .46), vec3(1.), smoothstep(.0, .16, edge + .05 * noise2(cm * 5.)));
    const float rim = .26; vec2 p = (cm - rim) / (vec2(7., 4.83) - 2. * rim), c = p - .5; float inside = smoothstep(-.012, .012, edge - rim);
    // The hand shakes along one line, and the lens loses the corners.
    float way = seed * 2.4, blur = .0010 + .010 * dot(c, c) , sum = 0., weight = 0.; for (int k = -5; k <= 5; k++) { float t = float(k) / 5., w = 1.1 - abs(t); vec2 at = p + vec2(cos(way), sin(way) * 1.45) * t * tone.x * .035 + vec2(sin(float(k) * 2.4), cos(float(k) * 2.4)) * blur; sum += light(at) * w; weight += w; }
    float l = pow(max(sum / weight, 0.), .4545); l = smoothstep(.10, .94, l) * .82 + l * .12; l *= 1. - .85 * dot(c, c); l += (noise2(p * vec2(900., 620.)) * .6 + noise2(p * vec2(410., 280.)) * .4 - .5) * .13 * (1.15 - l);
    // Dust on the plate stays white, and a scratch goes down where the slide was pulled.
    vec2 q = p * vec2(23., 16.), cell = floor(q); float speck = step(.965, hash2(cell + seed)) * smoothstep(.07, .03, length(fract(q) - .25 - .5 * vec2(hash2(cell + 3.), hash2(cell + 8.)))); float hair = smoothstep(.0011, .0004, abs(p.x - .73 + .012 * noise2(vec2(p.y * 6., seed)))) * step(.45, noise2(vec2(p.y * 9., seed * 3.))); l = max(l, max(speck, hair * .7) * .85);
    vec3 print = mix(vec3(.030, .024, .020), vec3(.70, .635, .505), clamp(l, 0., 1.)); print = mix(print, vec3(.42, .36, .27), .18 * smoothstep(.55, .0, edge - rim));
    vec3 all = mix(paper, print, inside); float ice = smoothstep(tone.z * 1.5, tone.z * 1.5 - .5, edge + .7 * noise2(cm * 2.1) + .3 * noise2(cm * 9.)) * step(.001, tone.z); all = mix(all, vec3(.80, .85, .90), ice * (.3 + .5 * noise2(cm * 40.)));
    s.baseColor = all; s.roughness = mix(.62, .38, inside) + .3 * ice; s.metallic = 0.;
}
