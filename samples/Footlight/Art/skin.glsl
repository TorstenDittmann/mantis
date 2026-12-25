// The storyteller's skin. Art/sitter/sitter.cs paints the pictures. The instance says how far the brow is raised and frowns,
// how much the face smiles, and the blood in the cheeks. A vertex's red is how open to the light it is, and blue is where the beard grows.

float unpack(float x) { x = 2. * x - 1.; return 1.5 * x * abs(x); }

vec3 bent(vec3 n, vec3 p, vec2 uv, vec2 slope) {
    vec3 a = dFdx(p), b = dFdy(p);
    vec2 c = dFdx(uv), d = dFdy(uv);
    vec3 u = cross(b, n) * c.x + cross(n, a) * d.x, v = cross(b, n) * c.y + cross(n, a) * d.y;
    // Each way for itself, because the picture is stretched differently along u and v.
    return normalize(n - normalize(u + 1e-12) * slope.x - normalize(v + 1e-12) * slope.y);
}

void surface(inout Surface s, SurfaceInput i) {
    vec2 p = clamp((i.uv - sheet.xy) / sheet.zw, .001, .999);
    vec3 color = texture(portrait, p).rgb, shape = texture(relief, p).rgb, fold = texture(creases, p).rgb;
    float open = i.color.r, beard = i.color.b;
    float smiles = i.instance.z * (1. - smoothstep(.05, .35, fold.b)), frowns = i.instance.y * smoothstep(.1, .4, fold.b) * (1. - smoothstep(.6, .9, fold.b)), lifts = i.instance.x * smoothstep(.65, .95, fold.b);
    float amount = smiles + frowns + lifts;
    vec2 extra = vec2(unpack(fold.r), unpack(fold.g)), slope = vec2(unpack(shape.r), unpack(shape.g)) + extra * amount * 1.5;
    // Little light reaches the bottom of a fold.
    float steep = smoothstep(.06, .7, length(extra) * amount);
    color *= mix(vec3(1.), vec3(.74, .60, .56), steep);
    // Skin between the hairs of a beard is a little darker and bluer.
    color = mix(color, color * vec3(.70, .70, .72), beard * .8);
    color = mix(color, color * vec3(1.02, .80, .76), clamp(i.instance.w, 0., 1.) * (1. - beard) * .5);
    s.normal = bent(i.normal, i.position, i.uv, slope);
    s.baseColor = color * mix(vec3(.55, .42, .40), vec3(1.), smoothstep(0., .7, open));
    s.roughness = clamp(shape.b, .12, 1.);
    s.metallic = 0.;
    s.occlusion = mix(.25, 1., open);
}
