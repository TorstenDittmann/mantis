// The waterfalls, rebuilt from the parcels the film splats into the accumulation layer, as the
// original film did. Each parcel adds charge, charge x distance, charge x aeration and charge x
// brightness. Density gives the opacity, its slope a normal, and flowing noise breaks the sheet up.
// The original sampled a wind volume texture; here 3D value noise stands in for it.
vec3 wind(vec3 p) { return noise33(p) - .5; }

// Neighbours in front of this pixel's opaque surface.
vec4 visible(vec2 uv, float receiver) {
    vec4 m = layerAt(uv);
    return m.y <= receiver * m.x ? m : vec4(0.);
}

void resolve(inout vec4 color, ResolveInput i) {
    vec4 fine = i.layer;
    // Blend each pixel with its neighbours so overlapping parcels read as one body of water.
    vec2 d = vec2(.0037, .0078);
    vec2 cross = vec2(-d.x, d.y);
    vec2 h = vec2(d.x * .65, 0.), v = vec2(0., d.y * .51);
    vec4 halo = visible(i.uv + d, i.depth) + visible(i.uv - d, i.depth)
              + visible(i.uv + cross, i.depth) + visible(i.uv - cross, i.depth);
    vec4 mid = visible(i.uv + v, i.depth) + visible(i.uv - v, i.depth)
             + visible(i.uv + h, i.depth) + visible(i.uv - h, i.depth);
    vec4 flux = fine * .21 + mid * .092 + halo * .1055;
    if (flux.x <= .002) return;

    float depth = min(i.depth, flux.y / flux.x);
    float foam = clamp(flux.z / flux.x, 0., 1.);
    float bright = flux.w / flux.x;
    vec3 point = i.eye + depth * i.ray;
    ivec2 at = ivec2(i.pixel);
    vec4 near = vec4(layerTexel(at - ivec2(1, 0)).x, layerTexel(at + ivec2(1, 0)).x,
                     layerTexel(at - ivec2(0, 1)).x, layerTexel(at + ivec2(0, 1)).x);
    // Rows count from the top here and from the bottom in the original, so flip the vertical slope.
    vec2 slope = vec2(near.x - near.y, near.w - near.z) / (.44 + flux.x);

    // Carry the structure of the breakers downstream in flight-time coordinates. Foam at a strike
    // instead follows a rising, rolling eddy.
    float clock = i.time * flow.x;
    vec3 cloud = vec3(fbm3(point * .11 + vec3(0., -.3, 0.) * clock), noise3(point * .23 + 7.1), noise3(point * .37 - 3.3));
    float impact = smoothstep(.14, .89, cloud.y + .44 * cloud.z) * smoothstep(-24., -31., point.y);
    float height = sqrt(max(0., 1.6 - point.y) * .204);
    vec3 path = vec3(point.x * .061, (height - clock) * .23, point.z * .045);
    vec3 wake = wind(path * 8.);
    vec3 roll = wind((point * .052 + vec3(.019, -.127, -.08) * clock) * 8.);
    wake = mix(wake, roll, impact);
    vec3 along = vec3(point.x * .17, (height - clock) * .89, point.z * .065) * 8.;
    vec3 tumble = (point * .145 + vec3(.11, -.52, -.24) * clock) * 8.;
    vec3 billow = mix(wind(along + wake * 1.84), wind(tumble + wake * 1.84), impact);
    vec3 curl = mix(wind(along * 3.51 + wake * 5.76 + billow * 2.08), wind(tumble * 3.51 + wake * 5.76 + billow * 2.08), impact);
    vec3 froth = mix(wind(along * 8.7 + curl * 3.36 + billow * 7.36), wind(tumble * 8.7 + curl * 3.36 + billow * 7.36), impact);
    float detail = .43 * wake.y + .74 * billow.x + .52 * curl.z + .26 * froth.y;
    float mass = flux.x * clamp(1. + detail * .99, .31, 1.88);

    // One isolated parcel has almost no opacity; dense columns hide the rock behind them.
    float alpha = 1. - exp(-mass * (.14 + 1.18 * smoothstep(.12, 1.13, mass)));
    vec3 normal = normalize(vec3(slope * .72 + billow.xy * .96 + curl.xy * .87 + froth.xy * .61, 1.));
    float scatter = dot(normal, normalize(vec3(-.54, -.77, .39)));
    float shadow = exp(-.098 * mass - .52 * cloud.x - .51 * cloud.y);
    float occlusion = .39 + .62 * shadow;
    float high = smoothstep(-29., 3., point.y);
    vec3 clear = vec3(.007, .062, .071) + vec3(.042, .135, .153) * (.5 + .5 * scatter);
    bright += .51 * wake.x + .28 * billow.y + .17 * billow.z + .64 * detail;
    vec3 bubbles = mix(vec3(.194, .321, .421), vec3(.51, .69, .782), high);
    vec3 water = mix(clear, bubbles, clamp(.036 + .91 * foam + .56 * (bright - .78) + .27 * detail, 0., 1.));
    water *= occlusion * (.37 + .68 * bright + .43 * scatter);
    water += key.rgb * key.w * high * high * (.016 + .16 * shadow) * (.16 + .83 * foam);
    water += vec3(.51, .77, .91) * .37 * pow(clamp(scatter, 0., 1.), 11.);
    water *= flow.y;
    color = vec4(water * alpha, alpha);
}
