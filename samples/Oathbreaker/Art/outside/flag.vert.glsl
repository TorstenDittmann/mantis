// Cloth that hangs in the wind: it leans further the longer it is, and waves run down it.
//   vertex color  y how free it hangs, .5 on a pole and less before a wall
//   uv     y metres below the seam
void vertex(inout Vertex v, VertexInput i) {
    float down = max(i.uv.y, 0.), free = i.color.y * 2., t = i.time, phase = dot(v.position.xz, vec2(.71, .43)) + i.color.z * 9.; vec3 blow = windAt(v.position, t) * .1;
    float strength = min(sqrt(length(blow.xz)), 1.05), reach = pow(min(down, 2.4), 1.6), slope = down < 2.4 ? 1.6 * pow(max(down, .01), .6) : 0.;
    vec3 n = normalize(v.normal); vec3 side = vec3(n.x, 0., n.z); float flat_ = length(side); side = flat_ > .05 ? side / flat_ : vec3(0.);
    // Two waves of different length. Both sides of the cloth have opposite normals, so the direction is made the same for both.
    side *= dot(side, vec3(.83, 0., .56)) < 0. ? -1. : 1.;
    float a = t * 5.1 - down * 4.2 + i.uv.x * 2.6 + phase, b = t * 8.3 - down * 7.7 - i.uv.x * 4.1 + phase * 1.7, amount = free * strength * min(down, 1.6);
    float wave = .085 * sin(a) + .040 * sin(b), steep = -.357 * cos(a) - .308 * cos(b);
    vec3 lean = vec3(blow.x, 0., blow.z) * .36 * free; v.position += lean * reach + side * wave * amount; v.position.y += .5 * dot(lean, lean) * reach * reach / max(down, .3);
    vec3 fall = lean * slope + side * (steep * amount + wave * free * strength); v.normal = normalize(n + vec3(0., dot(n, fall), 0.));
}
