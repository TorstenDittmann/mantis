// Wood, canvas, metal, rope and leather on ships, boats and sledges. The texture coordinates are metres.
//   tint  the colour that the picture takes on, and how much of it is metal
//   look  roughness in the hollows and on the ridges, height of the relief in metres, how much of the picture's own colour stays
//   coat  snow that lies on top, how wet it is near the waterline, brightness of the picture
//   metres  metres that the picture covers along the grain and across it
vec3 raised(vec3 n, vec3 p, float across, float down) {
    vec3 dx = dFdx(p), dy = dFdy(p), a = cross(dy, n), b = cross(n, dx);
    float det = dot(dx, a);
    return normalize(abs(det) * n - sign(det) * (across * a + down * b));
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 uv = i.uv.yx / metres.xy, across = dFdx(uv), down = dFdy(uv);
    vec4 c = texture(pic, uv);
    float fine = 1. - smoothstep(.004, .03, max(length(across), length(down)));
    vec3 n = raised(i.normal, i.position, (texture(pic, uv + across).a - c.a) * look.z * fine, (texture(pic, uv + down).a - c.a) * look.z * fine);
    float worn = noise2(i.uv * 1.3) * .6 + noise2(i.uv * 5.7) * .4;
    vec3 grey = vec3(dot(c.rgb, vec3(.3, .6, .1)));
    vec3 base = mix(grey, c.rgb, look.w) / coat.z * tint.rgb * i.color.rgb * i.instance.rgb * (.78 + .44 * worn);
    float rough = mix(look.x, look.y, c.a * .7 + worn * .3);
    float metal = tint.a * smoothstep(.25, .6, c.a + worn * .3);

    // Spray keeps everything near the waterline dark and shining.
    float wet = coat.y * smoothstep(.55, .05, i.position.y + worn * .3);
    base *= 1. - .5 * wet;
    rough = mix(rough, .22, wet);

    float snow = coat.x * smoothstep(.35, .75, i.normal.y + (c.a - .5) * .35 + (worn - .6) * .9) * (1. - wet);
    s.baseColor = mix(base, vec3(.84, .87, .92), snow);
    s.roughness = mix(rough, .85, snow);
    s.metallic = metal * (1. - snow);
    s.normal = normalize(mix(n, i.normal, snow * .7));
    s.occlusion *= i.color.a * mix(1., .55 + .45 * c.a, fine);
    s.alpha = 1.; // The last part of the vertex color is shade here, the engine takes it for transparency.
}
