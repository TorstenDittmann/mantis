//+ ../sky/snow.lib.glsl
// The standing stone of chapter 8: sandstone all round, and pictures cut into the side that has never seen the sun. They are deep, so the eye's ray goes down into
// the cut until it meets stone. UV is in metres: U around the stone from the middle of the carved side, V up from the middle of the stone.
// Vertex colour: tone, how much of the pictures there is, frost, and how open the place is. Instance colour: how much snow may lie on the pictures.
const float BROAD = 1.4, HALF = 5., DEEP = .044;
vec2 at(vec2 p) { float low = step(p.y, 0.); return vec2(.5 * (clamp(p.x / BROAD + .5, .004, .996) + low), clamp(1. - (p.y + low * HALF) / HALF, .001, .999)); }
float cloud(vec2 p) { return .55 * noise2(p) + .3 * noise2(p * 2.13 + 7.1) + .15 * noise2(p * 4.37 + 2.3); }

void surface(inout Surface s, SurfaceInput i) {
    vec3 n = normalize(i.normal), px = dFdx(i.position), py = dFdy(i.position); vec2 ux = dFdx(i.uv), uy = dFdy(i.uv); float away = distance(i.position, cameraPosition()), near = 1. - smoothstep(1.2, 4., away);
    vec3 a = cross(py, n), b = cross(n, px); float turn = dot(px, a) < 0. ? -1. : 1.; vec3 t = a * ux.x + b * uy.x, u = a * ux.y + b * uy.y; float size = turn * inversesqrt(max(max(dot(t, t), dot(u, u)), 1e-20)); t *= size; u *= size;
    vec2 uv = i.uv, part = vec2(.5 / BROAD, -1. / HALF), gx = ux * part, gy = uy * part; float carved = i.color.g, open = 1., high = 1.; vec2 tilt = vec2(0.);
    if (carved > .01) {
        vec3 eye = vec3(dot(i.view, t), dot(i.view, u), max(dot(i.view, n), .12)); vec2 way = -eye.xy / eye.z * DEEP * carved; float count = floor(mix(34., 12., clamp(eye.z, 0., 1.)) * (away < 8. ? 1. : .5)), last = 0.;
        if (away < 22.) for (float k = 1.; k <= count; k += 1.) {
            float f = k / count; if ((1. - f) - textureGrad(relief, at(uv + way * f), gx, gy).b <= 0.) { float lo = last, hi = f; for (int j = 0; j < 4; j++) { float m = .5 * (lo + hi); if ((1. - m) - textureGrad(relief, at(uv + way * m), gx, gy).b > 0.) lo = m; else hi = m; } last = .5 * (lo + hi); break; }
            last = f;
        }
        uv += way * last; vec4 c = textureGrad(relief, at(uv), gx, gy); tilt = (c.rg * 2. - 1.) * carved; high = mix(1., c.b, carved); open = mix(1., c.a, carved);
    }
    vec2 r = 1. / weave.xy; vec4 stone = textureGrad(picture, uv * r, ux * r, uy * r), fact = textureGrad(facts, uv * r, ux * r, uy * r); vec2 slope = fact.xy * 2. - 1.; vec3 color = stone.rgb;
    if (near > .01) { vec4 e = texture(picture, uv * r * 5.3 + .37), g = texture(facts, uv * r * 5.3 + .37); color *= mix(1., .55 + .9 * e.a, near); slope += (g.xy * 2. - 1.) * .5 * near; }
    float wide = cloud(uv * 1.3 + 4.), shut = open * i.color.a * mix(.5, 1., fact.a); vec3 grey = vec3(dot(color, vec3(.3, .55, .15))); color = mix(grey, color, .7) * i.color.r * (.62 + .7 * wide);
    // What stands out has been rubbed by the wind, and dust and lichen have stayed in the depth.
    color *= mix(1., mix(.86, 1.75, smoothstep(.05, .9, high)) * mix(1., .55, (1. - open) * .8), carved);
    // Hoar frost has grown where the sun never came, in the hollows first.
    float fern = cloud(uv * 13.) * .6 + .4 * cloud(uv * 43. + 9.), frost = i.color.b * mix(smoothstep(.62, .95, fern * .7 + .5 * (wide - .3)), smoothstep(.30, .78, (1. - open) * 1.25 + .9 * (fern - .5) + .55 * (wide - .52)), carved); color = mix(color, vec3(.60, .67, .74) * (.55 + .5 * fern), frost * .62);
    vec3 bend = t * tilt.x + u * tilt.y + (t * slope.x - u * slope.y) * .8 * (1. - .5 * frost); s.baseColor = color; s.metallic = 0.; s.roughness = mix(clamp(fact.b, .5, 1.), .6, frost); s.occlusion *= shut; s.normal = normalize(n + bend); s.alpha = 1.;
    float lies = smoothstep(.35, .72, normalize(n + bend * .3).y) * mix(.95, i.instance.r * mix(1.25, .30, smoothstep(.1, .5, high)) * (-.15 + 2.1 * wide), step(.9, i.color.b)); snow(s, i, clamp(lies, 0., 1.), .5);
}
