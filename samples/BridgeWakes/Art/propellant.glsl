// Hot exhaust close to the nozzle breaks into a turbulent amber tail.
void surface(inout Surface s, SurfaceInput i) {
    float u=i.uv.y;
    float a=i.uv.x*6.283185;
    vec2 v=vec2(cos(a),sin(a));
    float n=noise2(2.6*v+vec2(u*11.-i.time*24.,u*4.3));
    float cloud=noise2(5.4*v+vec2(u*27.-30.*i.time,1.4));
    float heat=1.-u+.49*(n-.43)+.26*(cloud-.5);
    float edge=smoothstep(.015,.51,abs(dot(i.normal,i.view)));
    s.alpha=edge*smoothstep(.08,.64,heat)*(1.-smoothstep(.73,1.,u));
    s.emissive=mix(vec3(6.,.91,.072),vec3(13.,14.,19.),smoothstep(.42,.89,heat));
    s.baseColor=vec3(.16,.047,.013);
}
