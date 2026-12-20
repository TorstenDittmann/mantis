// U wraps the bore. V runs from the rolled edge to the recessed baffle.
void surface(inout Surface s, SurfaceInput i) {
    float a = 6.283185 * i.uv.x;
    float depth = i.uv.y;
    vec2 p = vec2(cos(a),sin(a));
    float wave = noise2(p*3.6 + vec2(depth*3.+i.time*6.2,-i.time*4.3));
    float heat = smoothstep(.03,.84,depth) * (.45 + .69*wave) * i.instance.x;
    float core = smoothstep(.8,1.,depth) * (.47+.53*wave);
    s.baseColor = vec3(.018,.011,.009);
    s.emissive = heat * (vec3(4.5,.31,.018) + core * vec3(6.2,2.4,.22));
}
