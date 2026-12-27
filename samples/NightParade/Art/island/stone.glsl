//+ lib.glsl
// Rock that has broken into large planes. Every plane has one tone: warm and light where it looks up, cold where it looks aside. Moss lies on top. Vertex color: light that reaches the place, and the number of the plane.
void surface(inout Surface s, SurfaceInput i) {
    vec3 p = i.position, n = normalize(i.normal); float wide = cloud(p.xz * .9 + p.y * .7), own = i.color.g;
    vec3 c = vec3(.158, .148, .140) * mix(vec3(.52, .52, .68), vec3(1.48, 1.28, 1.), smoothstep(-.1, .95, n.y + .35 * (own - .5))) * (.84 + .32 * fract(own * 7.3)) * mix(.88, 1.10, smoothstep(.42, .58, wide)) * i.instance.rgb;
    float lies = smoothstep(.62, .70, n.y * .82 + .45 * (cloud(p.xz * 1.3 + p.y) - .5) + .10 * own) * i.color.b;
    c = mix(c, mix(vec3(.044, .078, .030), vec3(.108, .148, .042), smoothstep(.42, .60, cloud(p.xz * 1.9 + 5.))), lies);
    s.baseColor = c * mix(vec3(.60, .60, .74), vec3(1.), i.color.r); s.roughness = .9; s.metallic = 0.; s.occlusion *= i.color.r; s.specular = .3; s.alpha = 1.;
}
